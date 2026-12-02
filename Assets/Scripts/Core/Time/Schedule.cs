#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Kezor.Core.Time
{
    // ADR-0013, Decisões 3 a 5. Story: production/epics/mapas-e-portais/story-002-eventos-com-horario-fixo.md

    /// <summary>Horário local de um evento: dia da semana opcional (null = todo dia), hora e minuto.</summary>
    public readonly struct LocalSlot
    {
        public LocalSlot(DayOfWeek? day, int hour, int minute) { Day = day; Hour = hour; Minute = minute; }
        public readonly DayOfWeek? Day;
        public readonly int Hour, Minute;
    }

    public sealed record ScheduledEvent(string Id, LocalSlot[] Slots, int WarnSeconds, bool SkipDuringSiegeBattle);

    /// <summary>Um horário que caiu: <c>StartUtc</c> é sempre o início do evento; o aviso sai em <c>StartUtc − WarnSeconds</c>.</summary>
    public sealed record Occurrence(string EventId, DateTimeOffset StartUtc, bool IsWarning);

    /// <summary>Tabela de horários locais dos eventos do dia. Imutável; um por World.</summary>
    public sealed class EventSchedule
    {
        public const string Invasion = "invasion", Rift = "rift", Vigil = "vigil", Arena = "arena";

        private readonly IReadOnlyList<ScheduledEvent> _events;
        private readonly TimeZoneInfo _zone;
        private readonly SiegeCalendar _siege;

        /// <summary>Calendário do cerco usado por esta agenda (o mesmo para o Realm, ADR-0013 Decisão 4).</summary>
        public SiegeCalendar Siege => _siege;

        public EventSchedule(IReadOnlyList<ScheduledEvent> events, TimeZoneInfo zone, SiegeCalendar siege)
        {
            _events = events; _zone = zone; _siege = siege;
        }

        public IReadOnlyList<ScheduledEvent> Events => _events;

        /// <summary>GDD maps-and-events §3.9: Invasão toda hora cheia (menos na batalha do cerco), Fenda nas meias horas ímpares; Vigília
        /// nas horas pares às :45 (event-vigil.md §3.1); aviso de 30 s. Arena nas horas ímpares às :15 com 60 s de entrada (event-arena.md
        /// §3.2), pulada na batalha do cerco.</summary>
        public static EventSchedule Default(TimeZoneInfo zone, SiegeCalendar siege)
        {
            var invasion = Enumerable.Range(0, 24).Select(h => new LocalSlot(null, h, 0)).ToArray();
            var rift = Enumerable.Range(0, 12).Select(i => new LocalSlot(null, 2 * i + 1, 30)).ToArray();
            var vigil = Enumerable.Range(0, 12).Select(i => new LocalSlot(null, 2 * i, 45)).ToArray();   // event-vigil.md §3.1: horas pares, :45
            var arena = Enumerable.Range(0, 12).Select(i => new LocalSlot(null, 2 * i + 1, 15)).ToArray();   // event-arena.md §3.2: horas ímpares, :15
            return new EventSchedule(new[]
            {
                new ScheduledEvent(Invasion, invasion, 30, SkipDuringSiegeBattle: true),
                new ScheduledEvent(Rift, rift, 30, SkipDuringSiegeBattle: false),
                new ScheduledEvent(Vigil, vigil, 30, SkipDuringSiegeBattle: false),
                new ScheduledEvent(Arena, arena, 60, SkipDuringSiegeBattle: true),
            }, zone, siege);
        }

        /// <summary>Inícios de um evento cujo instante cai em [fromUtc, toUtc] (já sem os cortados pelo cerco).</summary>
        private IEnumerable<DateTimeOffset> Starts(ScheduledEvent e, DateTimeOffset fromUtc, DateTimeOffset toUtc)
        {
            var day = ServerZone.ToLocal(_zone, fromUtc).Date.AddDays(-1);
            var last = ServerZone.ToLocal(_zone, toUtc).Date.AddDays(1);
            for (; day <= last; day = day.AddDays(1))
                foreach (var s in e.Slots)
                {
                    if (s.Day.HasValue && s.Day.Value != day.DayOfWeek) continue;
                    var utc = ServerZone.ToUtc(_zone, day.AddHours(s.Hour).AddMinutes(s.Minute));
                    if (utc == null || utc.Value < fromUtc || utc.Value > toUtc) continue;
                    if (e.SkipDuringSiegeBattle && _siege.InBattle(utc.Value)) continue;
                    yield return utc.Value;
                }
        }

        /// <summary>Avisos e inícios com instante em (afterUtcExclusive, untilUtcInclusive], em ordem.</summary>
        public IReadOnlyList<Occurrence> Due(DateTimeOffset afterUtcExclusive, DateTimeOffset untilUtcInclusive)
        {
            var list = new List<(DateTimeOffset at, Occurrence o)>();
            if (untilUtcInclusive <= afterUtcExclusive) return Array.Empty<Occurrence>();
            foreach (var e in _events)
            {
                var warn = TimeSpan.FromSeconds(e.WarnSeconds);
                foreach (var start in Starts(e, afterUtcExclusive, untilUtcInclusive + warn).Distinct())
                {
                    if (start > afterUtcExclusive && start <= untilUtcInclusive) list.Add((start, new Occurrence(e.Id, start, false)));
                    var w = start - warn;
                    if (e.WarnSeconds > 0 && w > afterUtcExclusive && w <= untilUtcInclusive) list.Add((w, new Occurrence(e.Id, start, true)));
                }
            }
            return list.OrderBy(x => x.at).ThenBy(x => x.o.IsWarning ? 0 : 1).Select(x => x.o).ToList();
        }

        /// <summary>Próximo início do evento depois de agora (procura 8 dias).</summary>
        public DateTimeOffset? NextStart(string eventId, DateTimeOffset utcNow)
        {
            var e = _events.FirstOrDefault(x => x.Id == eventId);
            if (e == null) return null;
            foreach (var s in Starts(e, utcNow.AddTicks(1), utcNow.AddDays(8)).OrderBy(x => x)) return s;
            return null;
        }
    }

    /// <summary>
    /// Estado da checagem da agenda num World (só a thread dele mexe). Cada horário dispara uma vez; ligar no meio não dispara o
    /// que passou; relógio que volta não repete; pulo de mais de 120 s só dispara o último de cada (evento, aviso/início).
    /// </summary>
    public sealed class ScheduleCursor
    {
        public static readonly TimeSpan MaxCatchUp = TimeSpan.FromSeconds(120);
        private DateTimeOffset _last;

        public ScheduleCursor(DateTimeOffset startUtc) { _last = startUtc; }

        public DateTimeOffset LastChecked => _last;

        public IReadOnlyList<Occurrence> Advance(EventSchedule s, DateTimeOffset nowUtc, Action<string>? log = null)
        {
            if (nowUtc <= _last) return Array.Empty<Occurrence>();      // relógio parado ou que voltou: nada se repete
            var after = _last;
            _last = nowUtc;
            var due = s.Due(after, nowUtc);
            if (nowUtc - after > MaxCatchUp)
            {
                log?.Invoke($"[Kezor] relógio pulou {(nowUtc - after).TotalSeconds:0} s; só o último horário de cada evento da janela vale");
                due = due.Where(o => (o.IsWarning ? o.StartUtc - Warn(s, o.EventId) : o.StartUtc) >= nowUtc - MaxCatchUp)
                         .GroupBy(o => (o.EventId, o.IsWarning)).Select(g => g.Last())
                         .OrderBy(o => o.IsWarning ? o.StartUtc - Warn(s, o.EventId) : o.StartUtc).ToList();
            }
            // aviso e início do mesmo horário no mesmo passo: só o início
            var starts = new HashSet<(string, DateTimeOffset)>(due.Where(o => !o.IsWarning).Select(o => (o.EventId, o.StartUtc)));
            return due.Where(o => !o.IsWarning || !starts.Contains((o.EventId, o.StartUtc))).ToList();
        }

        private static TimeSpan Warn(EventSchedule s, string id) =>
            TimeSpan.FromSeconds(s.Events.FirstOrDefault(e => e.Id == id)?.WarnSeconds ?? 0);
    }

    public enum SiegePhase { Registration, Insignias, Closed, Preparation, Battle, Aftermath }

    /// <summary>Fases da semana do cerco (castle-siege.md §3.1), função pura do instante. Intervalos [início, fim).</summary>
    public sealed class SiegeCalendar
    {
        private readonly TimeZoneInfo _zone;

        public SiegeCalendar(TimeZoneInfo zone) { _zone = zone; }

        /// <summary>Fuso do calendário (Brasília).</summary>
        public TimeZoneInfo Zone => _zone;

        /// <summary>Nome da fase para o jogador.</summary>
        public static string PhaseName(SiegePhase p) => p switch
        {
            SiegePhase.Registration => "Inscrição", SiegePhase.Insignias => "Insígnias", SiegePhase.Preparation => "Preparação",
            SiegePhase.Battle => "Batalha", SiegePhase.Aftermath => "Fim da batalha", _ => "Fechado",
        };

        // minutos desde domingo 00:00 local
        private const int Day = 24 * 60;
        private static readonly (int start, SiegePhase phase)[] Table =
        {
            (0, SiegePhase.Registration),                        // domingo 00:00
            (2 * Day, SiegePhase.Insignias),                     // terça 00:00
            (3 * Day, SiegePhase.Closed),                        // quarta 00:00
            (4 * Day + 12 * 60, SiegePhase.Preparation),         // quinta 12:00
            (6 * Day + 21 * 60, SiegePhase.Battle),              // sábado 21:00
            (6 * Day + 21 * 60 + 10, SiegePhase.Aftermath),      // sábado 21:10
            (6 * Day + 21 * 60 + 15, SiegePhase.Closed),         // sábado 21:15 até domingo 00:00
        };

        private DateTime WeekStartLocal(DateTimeOffset utc)
        {
            var local = ServerZone.ToLocal(_zone, utc);
            return local.Date.AddDays(-(int)local.DayOfWeek);
        }

        private double MinuteOfWeek(DateTimeOffset utc) => (ServerZone.ToLocal(_zone, utc) - WeekStartLocal(utc)).TotalMinutes;

        public SiegePhase PhaseAt(DateTimeOffset utc)
        {
            double m = MinuteOfWeek(utc);
            var phase = Table[0].phase;
            foreach (var (start, p) in Table) if (m >= start) phase = p;
            return phase;
        }

        public bool LocksActive(DateTimeOffset utc)
        {
            double m = MinuteOfWeek(utc);
            return m >= 4 * Day + 12 * 60 && m < 6 * Day + 21 * 60 + 10;
        }

        /// <summary>Quinta 12:00 (local) da semana de utc: começo das travas e das listas do cerco.</summary>
        public DateTimeOffset LocksStart(DateTimeOffset utc) =>
            ServerZone.ToUtc(_zone, WeekStartLocal(utc).AddMinutes(4 * Day + 12 * 60)) ?? utc;

        /// <summary>Sábado 21:00 (local) da semana de utc (semana de domingo a sábado).</summary>
        public DateTimeOffset BattleStart(DateTimeOffset utc) =>
            ServerZone.ToUtc(_zone, WeekStartLocal(utc).AddMinutes(6 * Day + 21 * 60)) ?? utc;

        public bool InBattle(DateTimeOffset utc)
        {
            var b = BattleStart(utc);
            return utc >= b && utc < b.AddMinutes(10);
        }

        public DateTimeOffset NextChange(DateTimeOffset utc)
        {
            var week = WeekStartLocal(utc);
            double m = MinuteOfWeek(utc);
            foreach (var (start, _) in Table)
                if (start > m) return ServerZone.ToUtc(_zone, week.AddMinutes(start)) ?? utc;
            return ServerZone.ToUtc(_zone, week.AddDays(7)) ?? utc;
        }

        /// <summary>Chave da semana para o realm_state, ex. "2026-W49" (semana ISO do sábado da batalha).</summary>
        public string WeekKey(DateTimeOffset utc)
        {
            var saturday = WeekStartLocal(utc).AddDays(6);
            var (year, week) = IsoWeek(saturday);
            return $"{year}-W{week:D2}";
        }

        private static (int year, int week) IsoWeek(DateTime d)
        {
            int dow = ((int)d.DayOfWeek + 6) % 7;                  // segunda = 0
            var thursday = d.AddDays(3 - dow);
            int week = (thursday.DayOfYear - 1) / 7 + 1;
            return (thursday.Year, week);
        }
    }
}
