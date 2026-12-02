#nullable enable
using System;
using Kezor.Core.Time;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Imposto da Fortaleza (castle-siege.md §3.7; ADR-0016 Decisão 6): a dona escolhe 0–10% sobre a loja da Tália e a Forja Arcana
    /// do Bram; a diferença vai para o cofre dela. Baú, Hadrik e o Capitão são isentos; na batalha não há imposto. A taxa só muda de
    /// 2 h depois do cerco até o próximo; a nova dona começa em 0%.
    /// Story: production/epics/cerco-ao-castelo/story-009-imposto.md
    /// </summary>
    /// <example><code>
    /// long imposto = SiegeTax.Of(preco, taxaAgora);   // cobrado por cima do preço
    /// </code></example>
    public static class SiegeTax
    {
        public const int MaxPercent = 10;
        /// <summary>Depois do início da batalha (21:00), a taxa fica parada por 2 h 10 min (os 10 min da batalha e mais 2 h).</summary>
        public static readonly TimeSpan FrozenAfterBattleStart = TimeSpan.FromMinutes(130);

        /// <summary>Imposto sobre um preço (arredonda para baixo).</summary>
        public static long Of(long price, int ratePercent) => ratePercent <= 0 || price <= 0 ? 0 : price * ratePercent / 100;

        /// <summary>A taxa pode mudar agora (fora de sábado 21:00 a 23:10).</summary>
        public static bool CanChange(SiegeCalendar cal, DateTimeOffset utc)
        {
            var b = cal.BattleStart(utc);
            return utc < b || utc >= b + FrozenAfterBattleStart;
        }

        /// <summary>SIEGE TAX n (no dono do castelo): só o líder da dona, fora da janela travada.</summary>
        public static string Set(GuildService svc, CastleState castle, string hero, int rate, bool canChange)
        {
            var g = svc.GuildOf(hero);
            if (g == null || castle.Owner == null || !string.Equals(g.Name, castle.Owner, StringComparison.OrdinalIgnoreCase)) return "ERR só a guilda dona da Fortaleza escolhe o imposto";
            if (g.RankOf(hero) != GuildRank.Leader) return "ERR só o líder da dona escolhe o imposto";
            if (rate < 0 || rate > MaxPercent) return $"ERR o imposto vai de 0 a {MaxPercent}%";
            if (!canChange) return "ERR o imposto só muda 2 h depois do cerco";
            castle.TaxPercent = rate;
            return $"OK imposto da Fortaleza em {rate}% na loja da Tália e na Forja Arcana";
        }
    }
}
