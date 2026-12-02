#nullable enable
using System.Collections.Generic;
using Kezor.Core.Characters;
using Kezor.Core.Server.Realm;
using Kezor.Core.World;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Estruturas da Fortaleza de batalha (mapa 105) e o portal da Fortaleza comum (mapa 5), do lado do <c>World</c> (castle-siege.md §3.3;
    /// ADR-0015 Decisão 1). Só o <c>World</c> que monta o 105 tem <see cref="SiegeField"/>; o bloqueio dos portões é dele, e o
    /// <c>Pathfinder</c> do 105 é refeito quando um portão cai ou volta.
    /// Story: production/epics/cerco-ao-castelo/story-005-mapa-e-estruturas.md
    /// </summary>
    public sealed partial class GameServer
    {
        private SiegeField? _siegeField;
        private readonly List<(float X, float Z)> _siegeAttackers = new List<(float X, float Z)>();
        private float _siegeFieldClock;

        /// <summary>Estruturas do cerco deste <c>World</c> (null nos canais, que não montam o mapa 105).</summary>
        public SiegeField? SiegeField => _siegeField;

        private void InitSiegeField()
        {
            if (!_maps.TryGetValue(MapDefinition.FortressBattleId, out var map)) return;
            _siegeField = new SiegeField();
            map.ExtraBlocked = _siegeField.Blocks;
            BuildSiegeStructures(new StructureLevels(0, 0, 0, 0));
        }

        /// <summary>
        /// Monta (ou remonta, no fim da batalha) as estruturas com os níveis comprados, com vida cheia. O <c>SiegeSetup</c> das 21:00
        /// chama com os níveis do castelo (story 008).
        /// </summary>
        public void BuildSiegeStructures(StructureLevels levels)
        {
            if (_siegeField == null) return;
            foreach (var old in _siegeField.All) _monsters.Remove(old.Body.Id);
            _siegeField.Build(levels, (def, x, z) => Spawn(def, MapDefinition.FortressBattleId, x, z));
            _paths.Remove(MapDefinition.FortressBattleId);
        }

        /// <summary>Estrutura caiu: portão abre o vão (o A* do mapa é refeito); estátua conta para o escudo. Não volta até a inversão.</summary>
        private void OnStructureDestroyed(Monster m, Character killer)
        {
            var st = _siegeField?.Of(m);
            if (st == null) return;
            m.Hp = 0; m.DamageBy.Clear();
            if (st.Kind == StructureKind.Gate) _paths.Remove(m.MapId);
            string what = st.Kind == StructureKind.Gate ? $"o portão {GateName(st.Index)}" : st.Kind == StructureKind.Statue ? "uma estátua guardiã" : "uma torre de guarda";
            var text = $"{killer.Name} derrubou {what}." + (st.Kind == StructureKind.Statue && !_siegeField!.ShieldUp ? " O escudo da Torre do Selo caiu!" : "");
            foreach (var s in _sessions.Values)
                if (s.Character != null && s.Character.MapId == m.MapId) Sys(s, text);
        }

        private static string GateName(int i) => i == 0 ? "externo" : i == 1 ? "do meio" : "interno";

        /// <summary>Recuperação das estátuas, uma vez por segundo, com as posições dos atacantes vivos no mapa 105.</summary>
        private void TickSiegeField(float dt)
        {
            if (_siegeField == null) return;
            _siegeFieldClock += dt;
            if (_siegeFieldClock < 1f) return;
            float step = _siegeFieldClock; _siegeFieldClock = 0f;
            _siegeAttackers.Clear();
            foreach (var s in _sessions.Values)
            {
                var c = s.Character;
                if (c == null || c.IsDead || c.MapId != MapDefinition.FortressBattleId || !_pvp.IsSiegeAttacker(c)) continue;
                _siegeAttackers.Add((c.X, c.Z));
            }
            _siegeField.Tick(step, _siegeAttackers);
        }

        /// <summary>Ficha da estrutura no snapshot: <c>+;S;id;tipo;lado;nível</c> (lado 0 = defensor; nível = melhoria da vida).</summary>
        private string StructurePlus(Monster m)
        {
            var st = _siegeField?.Of(m);
            int kind = st == null ? 0 : (int)st.Kind;
            var lv = _siegeField?.Levels;
            int level = st == null || lv == null ? 0 : st.Kind == StructureKind.Gate ? lv.GateHp : st.Kind == StructureKind.Statue ? lv.StatueHp : 0;
            return $"+;S;{m.Id};{kind};0;{level}";
        }

        /// <summary>Portal do Vale para a Fortaleza comum: só a dona e as aliadas, fora da batalha. Null = passa.</summary>
        private string? FortressRefusal(Character c)
        {
            var owner = Castle.Owner;
            var g = GuildOf(c.Name);
            var ownerAlliance = owner == null ? null : _guildDir.Get(owner)?.Alliance;
            return FortressAccess.Check(g?.Name, g?.Alliance, owner, ownerAlliance, SiegePhaseNow);
        }
    }
}
