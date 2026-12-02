#nullable enable
using Kezor.Core.Characters;
using Kezor.Core.World;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Ponte entre o combate e as regras de PvP do World (ADR-0015 Decisão 2). O combate pergunta a <see cref="PvpRules"/>; as
    /// regras perguntam ao canal por esta ponte (grupo, guilda, guerra, legítima defesa).
    /// Story: production/epics/cerco-ao-castelo/story-004-worldoptions-ipvprules.md
    /// </summary>
    public sealed partial class GameServer
    {
        private readonly IPvpRules _pvp;

        /// <summary>Regras de PvP deste World.</summary>
        public IPvpRules PvpRules => _pvp;

        private sealed class PvpContext : IPvpContext
        {
            private readonly GameServer _g;
            public PvpContext(GameServer g) { _g = g; }
            public MapDefinition MapOf(int mapId) => _g.MapOf(mapId);
            public bool SameParty(Character a, Character b) =>
                _g._partyOf.TryGetValue(a.Id, out var pa) && _g._partyOf.TryGetValue(b.Id, out var pb) && pa == pb;
            public bool SameGuild(Character a, Character b) => _g._guildDir.SameGuild(a.Name, b.Name);
            public bool SameAlliance(Character a, Character b) => _g._guildDir.SameAlliance(a.Name, b.Name);
            public bool AtWar(Character a, Character b) => _g._guildDir.WarBetween(a.Name, b.Name) != null;
            public bool SelfDefense(Character victim, Character killer) =>
                _g._pvpHits.TryGetValue((victim.Id, killer.Id), out var t0) && _g._time - t0 <= SelfDefenseSeconds;
            public MapDefinition Town => _g.Map;
        }
    }
}
