#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Kezor.Core.Characters;
using Kezor.Core.Items;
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

        private SiegeBattle? _siegeBattle;
        private bool _siegeResultSent;
        private float _siegeStateClock;

        /// <summary>Regras da batalha deste <c>World</c> (null nos canais).</summary>
        public SiegeBattle? SiegeBattle => _siegeBattle;

        /// <summary>World que monta o mapa 105 sem regras próprias: as regras são as da batalha do cerco (ADR-0015 Decisão 2).</summary>
        private IPvpRules? CreateSiegeBattle()
        {
            if (!_maps.ContainsKey(MapDefinition.FortressBattleId)) return null;
            _siegeField = new SiegeField();
            return _siegeBattle = new SiegeBattle(new SiegeHost(this), _siegeField);
        }

        private void InitSiegeField()
        {
            if (!_maps.TryGetValue(MapDefinition.FortressBattleId, out var map)) return;
            _siegeField ??= new SiegeField();
            map.ExtraBlocked = _siegeField.Blocks;
            BuildSiegeStructures(new StructureLevels(0, 0, 0, 0));
        }

        /// <summary>
        /// 21:00 (<c>SiegeSetup</c> do Realm, ou direto nos testes): monta as estruturas com os níveis comprados e começa a batalha.
        /// Manda as cores dos lados a quem está no mapa.
        /// </summary>
        public void StartSiegeBattle(SiegeSetup setup)
        {
            if (_siegeBattle == null) return;
            BuildSiegeStructures(setup.Levels);
            _siegeBattle.Start(setup);
            _siegeResultSent = false;
            var sides = SidesLine();
            foreach (var s in _sessions.Values)
                if (s.Character != null && s.Character.MapId == MapDefinition.FortressBattleId) Push(s, sides);
            LogLine("cerco: batalha começou (" + string.Join(", ", setup.Sides.Select(x => x.MainGuild)) + ")");
        }

        /// <summary><c>@SIEGE SIDES id:cor:principal|…</c> (cores 0 azul, 1 vermelha, 2 âmbar, 3 violeta).</summary>
        private string SidesLine() => "@SIEGE SIDES " + string.Join("|", (_siegeBattle?.Setup?.Sides ?? new SiegeSide[0]).Select(x => $"{x.SideId}:{x.Color}:{Protocol.Clean(x.MainGuild)}"));

        private void TickSiegeBattle(float dt)
        {
            var b = _siegeBattle;
            if (b == null || b.Setup == null) return;
            b.Tick(dt);
            _siegeStateClock += dt;
            if (_siegeStateClock >= 1f || (b.Outcome != null && !_siegeResultSent))
            {
                _siegeStateClock = 0f;
                var line = SiegeStateLine();
                foreach (var s in _sessions.Values)
                    if (s.Character != null && s.Character.MapId == MapDefinition.FortressBattleId) Push(s, line);
            }
            if (b.Outcome != null && !_siegeResultSent)
            {
                _siegeResultSent = true;
                LogLine("cerco: " + b.Outcome.Log.Replace("\n", " | "));
                _realm?.Post(new SiegeResult(WorldId, b.Outcome.Owner, b.Outcome.SealedBy, b.Outcome.Log));
                ReleaseGuests();   // depois do resultado: o Realm já sabe a dona nova quando decide para onde cada um volta
            }
        }

        /// <summary><c>@SIEGE STATE defensor;escudo;ladoDoSelo;segundosDoSelo;segundosQueFaltam;abates lado:n,…</c></summary>
        private string SiegeStateLine()
        {
            var b = _siegeBattle!;
            var seal = b.SealProgress;
            double left = b.Outcome != null ? 0 : Math.Max(0, (b.Setup!.BattleEndUtc - _opt.Clock.UtcNow).TotalSeconds);
            return string.Format(CultureInfo.InvariantCulture, "@SIEGE STATE {0};{1};{2};{3:0};{4:0};{5}", b.DefenderSide, _siegeField!.ShieldUp ? 1 : 0,
                seal?.Side ?? -1, seal?.Seconds ?? 0, left, string.Join(",", b.Kills.OrderBy(k => k.Key).Select(k => $"{k.Key}:{k.Value}")));
        }

        /// <summary>SIEGE SEAL (selo) e SIEGE STONE (Pedra da Vida), só no mapa da batalha.</summary>
        private string SiegeBattleCmd(Character c, string op)
        {
            var b = _siegeBattle;
            if (b == null || c.MapId != MapDefinition.FortressBattleId) return "ERR só na batalha do cerco";
            if (op == "SEAL") return b.TryStartSeal(c, out var err) ? "OK selo começou: fique parado 30 s no pedestal" : "ERR " + err;
            if (!b.CanPlaceStone(c, out var why)) return "ERR " + why;
            if (CountItems(c, ItemDatabase.LifeStone) < 1) return "ERR você não tem uma Pedra da Vida (feita na Forja Arcana)";
            TakeItems(c, ItemDatabase.LifeStone, 1);
            c.Inventory.Touch();
            b.PlaceStone(c);
            return "OK Pedra da Vida colocada: firma em 60 s";
        }

        private sealed class SiegeHost : ISiegeHost
        {
            private readonly GameServer _g;
            private readonly PvpContext _ctx;
            public SiegeHost(GameServer g) { _g = g; _ctx = new PvpContext(g); }
            public MapDefinition MapOf(int mapId) => _ctx.MapOf(mapId);
            public bool SameParty(Character a, Character b) => _ctx.SameParty(a, b);
            public bool SameGuild(Character a, Character b) => _ctx.SameGuild(a, b);
            public bool SameAlliance(Character a, Character b) => _ctx.SameAlliance(a, b);
            public bool AtWar(Character a, Character b) => _ctx.AtWar(a, b);
            public bool SelfDefense(Character victim, Character killer) => _ctx.SelfDefense(victim, killer);
            public MapDefinition Town => _ctx.Town;
            public DateTimeOffset UtcNow => _g._opt.Clock.UtcNow;
            public string? GuildNameOf(Character c) => _g._guildDir.GuildOf(c.Name)?.Name;
            public GuildRank? RankOf(Character c) =>
                _g._guildDir.GuildOf(c.Name) is GuildView v && v.Members.TryGetValue(c.Name, out var r) ? r : (GuildRank?)null;
            public IEnumerable<Character> HeroesOn(int mapId)
            {
                foreach (var s in _g._sessions.Values) if (s.Character != null && s.Character.MapId == mapId) yield return s.Character;
            }
            public void Place(Character c, float x, float z)
            {
                c.X = x; c.Z = z;
                var s = _g.SessionOf(c.Id);
                if (s != null) { s.ClearIntent(); s.Path = null; s.HasMove = false; }
            }
            public void Notice(string text)
            {
                foreach (var s in _g._sessions.Values)
                    if (s.Character != null && s.Character.MapId == MapDefinition.FortressBattleId) _g.Sys(s, text);
            }
            public void Announce(string text, string guild, string leader) => _g.SysRealm(text);
            public Monster SpawnStructure(MonsterDefinition def, float x, float z) => _g.Spawn(def, MapDefinition.FortressBattleId, x, z);
            public void RemoveStructure(Monster m) => _g._monsters.Remove(m.Id);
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
            if (st.Kind == StructureKind.LifeStone)
            {
                _siegeBattle?.OnStoneDestroyed(st);
                foreach (var s in _sessions.Values)
                    if (s.Character != null && s.Character.MapId == m.MapId) Sys(s, $"{killer.Name} destruiu uma Pedra da Vida.");
                return;
            }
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
            int side = st == null ? 0 : st.Side >= 0 ? st.Side : Math.Max(0, _siegeBattle?.DefenderSide ?? 0);
            var lv = _siegeField?.Levels;
            int level = st == null || lv == null ? 0 : st.Kind == StructureKind.Gate ? lv.GateHp : st.Kind == StructureKind.Statue ? lv.StatueHp : 0;
            return $"+;S;{m.Id};{kind};{side};{level}";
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
