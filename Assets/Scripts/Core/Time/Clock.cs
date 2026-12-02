#nullable enable
using System;
using System.Threading;

namespace Kezor.Core.Time
{
    // ADR-0013 (relógio do servidor e agenda). Story: production/epics/mapas-e-portais/story-002-eventos-com-horario-fixo.md

    /// <summary>Relógio de parede, sempre em UTC. Só a agenda (eventos do dia, cerco) e as datas que vão para o banco usam.</summary>
    public interface IClock { DateTimeOffset UtcNow { get; } }

    public sealed class SystemClock : IClock
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    }

    /// <summary>Relógio de teste: anda só quando mandam. Pode voltar (para testar acerto de NTP).</summary>
    public sealed class FakeClock : IClock
    {
        private long _utcTicks;

        public FakeClock(DateTimeOffset startUtc) { _utcTicks = startUtc.UtcTicks; }

        public DateTimeOffset UtcNow => new DateTimeOffset(Interlocked.Read(ref _utcTicks), TimeSpan.Zero);
        public void Advance(TimeSpan by) => Interlocked.Add(ref _utcTicks, by.Ticks);
        public void Set(DateTimeOffset utc) => Interlocked.Exchange(ref _utcTicks, utc.UtcTicks);
    }

    /// <summary>
    /// Relógio de parede adiantado ou atrasado por um valor fixo: anda junto com o relógio real. Só para teste no servidor dedicado
    /// (<c>--relogio</c>), para ver o cerco ou um evento sem esperar a hora deles.
    /// <example><code>
    /// var clk = OffsetClock.StartingAt(new DateTime(2026, 12, 5, 20, 58, 0), ServerZone.Resolve(), new SystemClock());
    /// var options = new ServerOptions { Clock = clk };   // agora é sábado 20:58 em Brasília
    /// </code></example>
    /// </summary>
    public sealed class OffsetClock : IClock
    {
        private readonly IClock _real;
        public OffsetClock(TimeSpan offset, IClock real) { Offset = offset; _real = real; }

        /// <summary>Quanto este relógio está à frente do real.</summary>
        public TimeSpan Offset { get; }

        public DateTimeOffset UtcNow => _real.UtcNow + Offset;

        /// <summary>Relógio que marca agora a hora local <paramref name="local"/> do fuso e anda junto com <paramref name="real"/>.</summary>
        public static OffsetClock StartingAt(DateTime local, TimeZoneInfo zone, IClock real)
        {
            var utc = ServerZone.ToUtc(zone, local) ?? throw new ArgumentException("essa hora não existe no fuso do servidor");
            return new OffsetClock(utc - real.UtcNow, real);
        }
    }

    /// <summary>O fuso do servidor (Brasília). Nenhum outro código converte para hora local.</summary>
    public static class ServerZone
    {
        private static TimeZoneInfo? _cached;

        /// <summary>IANA (America/Sao_Paulo) → Windows (E. South America Standard Time) → −03:00 fixo, com aviso no log.</summary>
        public static TimeZoneInfo Resolve(Action<string>? log = null)
        {
            var z = _cached;
            if (z == null)
            {
                z = ResolveFrom(log, "America/Sao_Paulo", "E. South America Standard Time");
                _cached = z;
            }
            log?.Invoke($"[Kezor] fuso do servidor: {z.Id} ({z.BaseUtcOffset})");
            return z;
        }

        /// <summary>O primeiro fuso que existir entre <paramref name="ids"/>; nenhum → −03:00 fixo, com aviso no log. Sem cache.</summary>
        public static TimeZoneInfo ResolveFrom(Action<string>? log, params string[] ids)
        {
            foreach (var id in ids) if (TryFind(id) is TimeZoneInfo found) return found;
            log?.Invoke($"[Kezor] fuso {(ids.Length > 0 ? ids[0] : "?")} não encontrado; usando −03:00 fixo");
            return TimeZoneInfo.CreateCustomTimeZone("Kezor-0300", TimeSpan.FromHours(-3), "Brasília (fixo −03:00)", "Brasília (fixo −03:00)");
        }

        private static TimeZoneInfo? TryFind(string id)
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (Exception) { return null; }
        }

        /// <summary>Hora local do fuso para um instante UTC.</summary>
        public static DateTime ToLocal(TimeZoneInfo zone, DateTimeOffset utc) =>
            DateTime.SpecifyKind(TimeZoneInfo.ConvertTime(utc, zone).DateTime, DateTimeKind.Unspecified);

        /// <summary>Instante UTC de uma hora local do fuso; null se a hora não existe (pulo de horário de verão).</summary>
        public static DateTimeOffset? ToUtc(TimeZoneInfo zone, DateTime local)
        {
            local = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
            if (zone.IsInvalidTime(local)) return null;
            var offset = zone.GetUtcOffset(local);
            return new DateTimeOffset(local, offset).ToUniversalTime();
        }
    }
}
