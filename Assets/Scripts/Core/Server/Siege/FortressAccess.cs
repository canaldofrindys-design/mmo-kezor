#nullable enable
using System;
using Kezor.Core.Time;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Quem passa pelo portal do Vale para a Fortaleza comum (mapa 5; castle-siege.md §3.3 e §3.6): fora da batalha, só a guilda dona e
    /// as aliadas dela. Na batalha (sábado 21:00–21:10) a Fortaleza comum fica fechada; a entrada na instância é da story 007.
    /// Story: production/epics/cerco-ao-castelo/story-005-mapa-e-estruturas.md
    /// </summary>
    /// <example><code>
    /// var err = FortressAccess.Check("Lobos", "Lobos", dona: "Lobos", aliancaDaDona: "Lobos", SiegePhase.Closed);   // null: entra
    /// </code></example>
    public static class FortressAccess
    {
        public const string NoOwnerText = "ERR a Fortaleza não tem dono: só se entra nela no cerco";
        public const string NotOwnerText = "ERR só a guilda dona da Fortaleza e as aliadas dela entram";
        public const string BattleText = "ERR a Fortaleza está em batalha (sábado 21:00 a 21:10)";

        /// <summary>Null se pode entrar; senão o texto da recusa.</summary>
        public static string? Check(string? heroGuild, string? heroAlliance, string? owner, string? ownerAlliance, SiegePhase phase)
        {
            if (phase == SiegePhase.Battle) return BattleText;
            if (string.IsNullOrEmpty(owner)) return NoOwnerText;
            if (heroGuild == null) return NotOwnerText;
            if (Same(heroGuild, owner)) return null;
            if (heroAlliance != null && (Same(heroAlliance, owner) || Same(heroAlliance, ownerAlliance))) return null;
            return NotOwnerText;
        }

        private static bool Same(string? a, string? b) => a != null && b != null && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
