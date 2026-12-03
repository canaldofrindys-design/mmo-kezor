#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using Kezor.Core.Time;

namespace Kezor.Core.Server
{
    /// <summary>
    /// EVENTOS (ou AGENDA): o próximo horário de cada evento da agenda, na hora de Brasília, com quanto falta, e a próxima batalha do
    /// cerco. Antes o jogador só sabia do evento pelo aviso de 30 a 60 s (GDD maps-and-events §3.9, player-journey).
    /// Story: production/epics/mapas-e-portais/story-002-eventos-com-horario-fixo.md
    /// </summary>
    public sealed partial class GameServer
    {
        private static readonly (string Id, string Name)[] AgendaOrder =
        {
            (EventSchedule.Invasion, "Invasão"), (EventSchedule.Rift, "Fenda"), (EventSchedule.Vigil, "Vigília"), (EventSchedule.Arena, "Arena"),
        };

        /// <summary>"OK eventos (Brasília): Invasão 15:00 (em 46 min) | ... | Cerco sáb 21:00 (em 4 d 9 h)"; na batalha diz "agora".</summary>
        private string AgendaCmd()
        {
            var now = _opt.Clock.UtcNow;
            var zone = _schedule.Siege.Zone;
            var parts = new List<string>();
            foreach (var (id, name) in AgendaOrder)
            {
                var next = _schedule.NextStart(id, now);
                if (next == null) continue;
                parts.Add($"{name} {ServerZone.ToLocal(zone, next.Value):HH:mm} ({Until(next.Value - now)})");
            }
            var cal = _schedule.Siege;
            if (cal.InBattle(now)) parts.Add("Cerco: batalha agora");
            else
            {
                var b = cal.BattleStart(now);
                if (b <= now) b = cal.BattleStart(now.AddDays(7));
                parts.Add($"Cerco sáb {ServerZone.ToLocal(zone, b):HH:mm} ({Until(b - now)})");
            }
            return "OK eventos (hora de Brasília): " + string.Join(" | ", parts);
        }

        /// <summary>
        /// <c>@EV NEXT;Invasão;2760;15:00</c>: o evento da agenda que começa primeiro, quantos segundos faltam e a hora de Brasília
        /// (ADR-0013 Decisão 9: o cliente não calcula agenda, só conta para baixo). Vai na entrada no mundo e a cada evento que
        /// começa. Sem evento na agenda: <c>@EV NEXT;;0;</c>.
        /// </summary>
        internal string NextEventLine()
        {
            var now = _opt.Clock.UtcNow;
            string best = ""; DateTimeOffset? at = null;
            foreach (var (id, name) in AgendaOrder)
            {
                var next = _schedule.NextStart(id, now);
                if (next != null && (at == null || next.Value < at.Value)) { at = next; best = name; }
            }
            if (at == null) return "@EV NEXT;;0;";
            int secs = (int)Math.Ceiling(Math.Max(0, (at.Value - now).TotalSeconds));
            return "@EV NEXT;" + best + ";" + secs.ToString(CultureInfo.InvariantCulture) + ";" +
                   ServerZone.ToLocal(_schedule.Siege.Zone, at.Value).ToString("HH:mm", CultureInfo.InvariantCulture);
        }

        /// <summary>"em 46 min", "em 2 h 5 min" ou "em 4 d 9 h" (arredondado para cima no minuto).</summary>
        internal static string Until(TimeSpan t)
        {
            int min = (int)Math.Ceiling(Math.Max(0, t.TotalMinutes));
            if (min < 60) return "em " + min.ToString(CultureInfo.InvariantCulture) + " min";
            int h = min / 60, m = min % 60;
            if (h < 24) return m == 0 ? $"em {h} h" : $"em {h} h {m} min";
            return $"em {h / 24} d {h % 24} h";
        }
    }
}
