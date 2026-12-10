#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Kezor.Core.Characters;
using Kezor.Core.Server.Realm;
using Kezor.Core.World;

namespace Kezor.Core.Server
{
    /// <summary>O que a batalha do cerco pergunta e pede ao <see cref="GameServer"/> (além do <see cref="IPvpContext"/>).</summary>
    public interface ISiegeHost : IPvpContext
    {
        DateTimeOffset UtcNow { get; }
        /// <summary>Guilda do herói pela cópia do canal (null = sem guilda).</summary>
        string? GuildNameOf(Character c);
        /// <summary>Cargo do herói na guilda dele (null = sem guilda).</summary>
        GuildRank? RankOf(Character c);
        /// <summary>Heróis no mapa (vivos ou não).</summary>
        IEnumerable<Character> HeroesOn(int mapId);
        /// <summary>Põe o herói em outro ponto do mesmo mapa (sem portal).</summary>
        void Place(Character c, float x, float z);
        /// <summary>Aviso a todos no mapa da batalha.</summary>
        void Notice(string text);
        /// <summary>Anúncio ao servidor inteiro (selo e fim).</summary>
        void Announce(string text, string guild, string leader);
        Monster SpawnStructure(MonsterDefinition def, float x, float z);
        void RemoveStructure(Monster m);
    }

    /// <summary>Resultado da batalha: a guilda com o selo no fim (ou a dona antiga) e o registro.</summary>
    public sealed record SiegeOutcome(string? Owner, string? SealedBy, string Log);

    /// <summary>
    /// Regras da batalha do cerco (castle-siege.md §3.4–3.6; ADR-0015 Decisão 2): lado = aliança; ninguém atinge o próprio lado; área
    /// contra outro lado × 0,4; sem PK; abates não contam na guerra; renasce no ponto do lado (ou na Pedra da Vida firmada). O selo
    /// (só com o escudo desligado, um por vez, 30 s com os dois pedestais laterais do mesmo lado) inverte os lados. Às 21:10 o selo
    /// do tick vale antes do fim do tempo.
    /// Story: production/epics/cerco-ao-castelo/story-008-batalha-selo-inversao.md
    /// </summary>
    /// <example><code>
    /// var b = new SiegeBattle(host, field); b.Setup(setup);   // 21:00
    /// b.Tick(dt);                                             // escudo, selo, Pedra da Vida; no fim, b.Outcome
    /// b.TryStartSeal(lider, out var erro);
    /// </code></example>
    public sealed class SiegeBattle : IPvpRules
    {
        public const double SealSeconds = 30, StoneFirmSeconds = 60, StoneHealInterval = 3;
        public const float AreaScale = 0.4f, StoneHealRadius = 3f, SealMoveTolerance = 0.3f;
        /// <summary>Cura da Pedra da Vida firmada a cada intervalo: % da vida, mana e vigor máximos (ajustar no playtest).</summary>
        public const int StoneHealPercent = 10;
        public const int Map = MapDefinition.FortressBattleId;

        private readonly ISiegeHost _host;
        private readonly SiegeField _field;
        private readonly Dictionary<string, int> _sideOfGuild = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _log = new List<string>();
        private SiegeSetup? _setup;

        private sealed class Seal { public Character Sealer = null!; public int Side; public DateTimeOffset Start; public float X, Z; }
        private Seal? _seal;

        private sealed class Stone { public SiegeStructureState State = null!; public DateTimeOffset Placed, NextHeal; public bool Firm; }
        private readonly Dictionary<int, Stone> _stones = new Dictionary<int, Stone>();

        public SiegeBattle(ISiegeHost host, SiegeField field) { _host = host; _field = field; }

        public bool Running => _setup != null && Outcome == null;
        public SiegeSetup? Setup => _setup;
        /// <summary>Lado que defende agora (−1 = ninguém: primeiro cerco antes do primeiro selo).</summary>
        public int DefenderSide { get; private set; } = -1;
        /// <summary>Guilda principal do lado que selou por último (null = ninguém selou).</summary>
        public string? SealedBy { get; private set; }
        public SiegeOutcome? Outcome { get; private set; }
        /// <summary>Abates por lado (placar).</summary>
        public readonly Dictionary<int, int> Kills = new Dictionary<int, int>();
        /// <summary>Selo em andamento: lado e segundos passados (null = nenhum).</summary>
        public (int Side, double Seconds)? SealProgress => _seal == null ? null : (_seal.Side, (_host.UtcNow - _seal.Start).TotalSeconds);
        public IReadOnlyList<string> Log => _log;

        /// <summary>21:00: lados, listas e seladores; estruturas montadas pelo dono com os níveis.</summary>
        public void Start(SiegeSetup setup)
        {
            _setup = setup; Outcome = null; SealedBy = null; _seal = null; _stones.Clear(); Kills.Clear(); _log.Clear();
            _sideOfGuild.Clear();
            foreach (var s in setup.Sides) { foreach (var g in s.Guilds) _sideOfGuild[g] = s.SideId; Kills[s.SideId] = 0; }
            DefenderSide = setup.OwnerGuild != null && setup.Sides.Any(s => s.SideId == 0 && s.Guilds.Length > 0) ? 0 : -1;
            AddLog($"início: dona {setup.OwnerGuild ?? "nenhuma"}, lados {string.Join(" | ", setup.Sides.Select(s => $"{s.SideId}={s.MainGuild}"))}");
        }

        private void AddLog(string text) => _log.Add($"{_host.UtcNow:HH:mm:ss} {text}");

        public SiegeSide? SideInfo(int side) => _setup?.Sides.FirstOrDefault(s => s.SideId == side);

        /// <summary>Lado do herói (−1 = nenhum: fora da batalha ou sem guilda inscrita).</summary>
        public int SideOf(Character c)
        {
            if (_setup == null || c.MapId != Map) return -1;
            var g = _host.GuildNameOf(c);
            return g != null && _sideOfGuild.TryGetValue(g, out var s) ? s : -1;
        }

        // ------------------------------------------------------------ IPvpRules
        public string CanAttack(Character a, Character b)
        {
            if (a == b) return "não pode atacar a si mesmo";
            if (a.MapId != b.MapId) return "alvo em outro mapa";
            if (!Running) return "a batalha não começou";
            int sa = SideOf(a), sb = SideOf(b);
            if (sa < 0 || sb < 0) return "fora da batalha";
            return sa == sb ? "não pode atacar o seu lado" : "";
        }

        public float AreaDamageScale(Character a, Character b) => CanAttack(a, b) == "" ? AreaScale : 0f;

        public bool CountsAsPk(Character killer, Character victim) => false;

        /// <summary>Na batalha do cerco não há bandeira de combate.</summary>
        public bool FlagsAttacker(Character attacker, Character target) => false;

        /// <summary>Abates na Fortaleza durante o cerco não contam numa guerra por abates (castle-siege.md §3.6).</summary>
        public bool CountsForWar(Character killer, Character victim) => false;

        /// <summary>Na Fortaleza durante a batalha o PK não perde item (party-and-pk.md §3.7).</summary>
        public bool CanLoseItem(Character dead, Character? killer) => false;

        public (int MapId, float X, float Z) RespawnPoint(Character dead)
        {
            int side = SideOf(dead);
            if (side >= 0 && _stones.TryGetValue(side, out var st) && st.Firm && !st.State.Destroyed) return (Map, st.State.Body.X, st.State.Body.Z);
            var (x, z) = SpawnOf(side);
            return (Map, x, z);
        }

        /// <summary>Ponto de renascer do lado: o defensor dentro da muralha; cada atacante no seu ponto de fora (ordem dos lados).</summary>
        public (float X, float Z) SpawnOf(int side)
        {
            if (side >= 0 && side == DefenderSide) return FortressLayout.DefenderRespawn;
            var attackers = (_setup?.Sides ?? Array.Empty<SiegeSide>()).Where(s => s.SideId != DefenderSide).Select(s => s.SideId).OrderBy(s => s).ToList();
            int i = Math.Max(0, attackers.IndexOf(side));
            return FortressLayout.AttackerRespawns[Math.Min(i, FortressLayout.AttackerRespawns.Length - 1)];
        }

        public string CanAttackStructure(Character a, SiegeStructureState s)
        {
            if (!Running) return "a batalha não começou";
            int side = SideOf(a);
            if (side < 0) return "fora da batalha";
            if (s.Kind == StructureKind.LifeStone) return s.Side == side ? "é a Pedra da Vida do seu lado" : "";
            return side == DefenderSide ? "não pode atacar as estruturas do seu lado" : "";
        }

        public bool IsSiegeAttacker(Character c) { int s = SideOf(c); return s >= 0 && s != DefenderSide; }

        /// <summary>Abate na batalha: soma no placar; selador morto derruba o selo na hora.</summary>
        public void OnPlayerKilled(Character victim, Character? killer)
        {
            if (killer != null && SideOf(killer) is int ks && ks >= 0) Kills[ks] = (Kills.TryGetValue(ks, out var k) ? k : 0) + 1;
            if (_seal != null && _seal.Sealer == victim) FailSeal("o selador caiu");
        }

        /// <summary>Herói saiu da batalha (queda, desconexão): o selo dele falha na hora.</summary>
        public void OnHeroLeft(Character c)
        {
            if (_seal != null && _seal.Sealer == c) FailSeal("o selador saiu da batalha");
        }

        /// <summary>Líder da guilda principal do lado: leva a coroa na cor do lado (castle-siege.md §3.4).</summary>
        public bool IsSideLeader(Character c)
        {
            var info = SideInfo(SideOf(c));
            return info != null && string.Equals(_host.GuildNameOf(c), info.MainGuild, StringComparison.OrdinalIgnoreCase) && _host.RankOf(c) == GuildRank.Leader;
        }

        // ------------------------------------------------------------ selo
        /// <summary>Pode selar: está numa lista de seladores do lado (sem seladores na lista, o líder da guilda principal).</summary>
        private bool IsSealer(Character c, SiegeSide side)
        {
            if (side.Sealers.Length > 0) return side.Sealers.Contains(c.Name, StringComparer.OrdinalIgnoreCase);
            return string.Equals(_host.GuildNameOf(c), side.MainGuild, StringComparison.OrdinalIgnoreCase) && _host.RankOf(c) == GuildRank.Leader;
        }

        public bool TryStartSeal(Character c, out string error)
        {
            error = "";
            if (!Running) { error = "a batalha não está acontecendo"; return false; }
            int side = SideOf(c);
            var info = SideInfo(side);
            if (info == null || c.IsDead) { error = "você não está na batalha"; return false; }
            if (side == DefenderSide) { error = "o seu lado já tem o selo"; return false; }
            if (!IsSealer(c, info)) { error = "só o líder da guilda principal ou o oficial marcado selam"; return false; }
            if (_field.ShieldUp) { error = "o escudo da Torre do Selo está ligado: derrube as 4 estátuas"; return false; }
            if (_seal != null) { error = "já há um selo em andamento"; return false; }
            if (MathK.Dist(c.X, c.Z, FortressLayout.SealPedestal.X, FortressLayout.SealPedestal.Z) > FortressLayout.PedestalRadius) { error = "suba no pedestal do selo"; return false; }
            if (!SidePedestalsHeld(side, c)) { error = "os dois pedestais laterais precisam de alguém do seu lado"; return false; }
            _seal = new Seal { Sealer = c, Side = side, Start = _host.UtcNow, X = c.X, Z = c.Z };
            AddLog($"selo começou: {c.Name} ({info.MainGuild})");
            _host.Notice($"{c.Name}, de {info.MainGuild}, começou o selo! (30 s)");
            return true;
        }

        private bool SidePedestalsHeld(int side, Character sealer)
        {
            foreach (var (px, pz) in FortressLayout.SidePedestals)
            {
                bool held = false;
                foreach (var h in _host.HeroesOn(Map))
                    if (h != sealer && !h.IsDead && SideOf(h) == side && MathK.Dist(h.X, h.Z, px, pz) <= FortressLayout.PedestalRadius) { held = true; break; }
                if (!held) return false;
            }
            return true;
        }

        private void FailSeal(string why)
        {
            if (_seal == null) return;
            AddLog($"selo falhou: {_seal.Sealer.Name} ({why})");
            _host.Notice($"O selo de {_seal.Sealer.Name} falhou: {why}.");
            _seal = null;
        }

        private void CheckSeal()
        {
            if (_seal == null) return;
            var c = _seal.Sealer;
            if (c.IsDead) { FailSeal("o selador caiu"); return; }
            if (c.MapId != Map) { FailSeal("o selador saiu da batalha"); return; }
            if (MathK.Dist(c.X, c.Z, _seal.X, _seal.Z) > SealMoveTolerance) { FailSeal("o selador se mexeu"); return; }
            if (!SidePedestalsHeld(_seal.Side, c)) { FailSeal("um pedestal lateral ficou vazio"); return; }
            if ((_host.UtcNow - _seal.Start).TotalSeconds >= SealSeconds) CompleteSeal();
        }

        /// <summary>Selo concluído: inversão (§3.5 passo 5).</summary>
        private void CompleteSeal()
        {
            var seal = _seal!; _seal = null;
            var info = SideInfo(seal.Side)!;
            DefenderSide = seal.Side;
            SealedBy = info.MainGuild;
            _field.RestoreStatues();
            if (_stones.TryGetValue(seal.Side, out var own)) { _field.Remove(own.State); _host.RemoveStructure(own.State.Body); _stones.Remove(seal.Side); }
            foreach (var h in _host.HeroesOn(Map).ToList())
            {
                if (h.IsDead || !FortressLayout.InShield(h.X, h.Z)) continue;
                int s = SideOf(h);
                if (s == DefenderSide) continue;
                var (_, x, z) = RespawnPoint(h);
                _host.Place(h, x, z);
            }
            AddLog($"selo concluído: {seal.Sealer.Name} ({info.MainGuild}) vira dona provisória");
            _host.Announce($"{info.MainGuild} selou a Fortaleza de Cinzarrubra! ({seal.Sealer.Name})", info.MainGuild, seal.Sealer.Name);
        }

        // ------------------------------------------------------------ Pedra da Vida
        /// <summary>Só o líder da principal de um lado atacante ou um oficial da guilda dele; uma por lado; tira a pedra do inventário quem chama.</summary>
        public bool CanPlaceStone(Character c, out string error)
        {
            error = "";
            if (!Running) { error = "a batalha não está acontecendo"; return false; }
            int side = SideOf(c);
            var info = SideInfo(side);
            if (info == null || c.IsDead) { error = "você não está na batalha"; return false; }
            if (side == DefenderSide) { error = "só lados atacantes colocam a Pedra da Vida"; return false; }
            var rank = _host.RankOf(c);
            if (!string.Equals(_host.GuildNameOf(c), info.MainGuild, StringComparison.OrdinalIgnoreCase) || rank == null || rank == GuildRank.Member)
            { error = "só o líder da guilda principal ou um oficial dela colocam a Pedra da Vida"; return false; }
            if (_stones.ContainsKey(side)) { error = "o seu lado já tem uma Pedra da Vida"; return false; }
            if (FortressLayout.InShield(c.X, c.Z)) { error = "não dá para colocar a pedra na Torre do Selo"; return false; }
            return true;
        }

        public void PlaceStone(Character c)
        {
            int side = SideOf(c);
            var body = _host.SpawnStructure(SiegeField.Definition(StructureKind.LifeStone, 0, 0), c.X, c.Z);
            var st = _field.AddStone(side, body);
            _stones[side] = new Stone { State = st, Placed = _host.UtcNow };
            AddLog($"Pedra da Vida colocada: {c.Name} (lado {side})");
            _host.Notice($"{c.Name} colocou uma Pedra da Vida: ela firma em 60 s.");
        }

        /// <summary>Pedra destruída: sai da lista (o ponto de renascer volta ao do lado).</summary>
        public void OnStoneDestroyed(SiegeStructureState s)
        {
            if (_stones.TryGetValue(s.Side, out var st) && st.State == s) _stones.Remove(s.Side);
            _field.Remove(s);
            _host.RemoveStructure(s.Body);
            AddLog($"Pedra da Vida do lado {s.Side} destruída");
        }

        public bool StoneFirm(int side) => _stones.TryGetValue(side, out var s) && s.Firm;

        private void TickStones(float dt)
        {
            foreach (var st in _stones.Values)
            {
                if (st.State.Destroyed) continue;
                if (!st.Firm && (_host.UtcNow - st.Placed).TotalSeconds >= StoneFirmSeconds)
                {
                    st.Firm = true; st.NextHeal = _host.UtcNow;
                    _host.Notice($"A Pedra da Vida de {SideInfo(st.State.Side)?.MainGuild} firmou.");
                }
                if (!st.Firm || _host.UtcNow < st.NextHeal) continue;
                st.NextHeal = _host.UtcNow.AddSeconds(StoneHealInterval);
                var b = st.State.Body;
                foreach (var h in _host.HeroesOn(Map))
                {
                    if (h.IsDead || SideOf(h) != st.State.Side || MathK.Dist(h.X, h.Z, b.X, b.Z) > StoneHealRadius) continue;
                    h.Hp = Math.Min(h.MaxHp, h.Hp + Math.Max(1, h.MaxHp * StoneHealPercent / 100));
                    h.Mp = Math.Min(h.MaxMp, h.Mp + Math.Max(1, h.MaxMp * StoneHealPercent / 100));
                    h.Vigor = Math.Min(h.MaxVigor, h.Vigor + Math.Max(1, h.MaxVigor * StoneHealPercent / 100));
                }
            }
        }

        // ------------------------------------------------------------ laço
        /// <summary>
        /// Um tick da batalha: escudo (quem não defende sai da Torre do Selo enquanto houver estátua), selo, Pedra da Vida e, no
        /// instante do fim, o resultado (o selo deste tick vale antes do fim).
        /// </summary>
        public void Tick(float dt)
        {
            if (!Running) return;
            if (_field.ShieldUp)
                foreach (var h in _host.HeroesOn(Map))
                {
                    if (h.IsDead || !FortressLayout.InShield(h.X, h.Z) || SideOf(h) == DefenderSide) continue;
                    PushOutOfShield(h);
                }
            CheckSeal();
            TickStones(dt);
            if (_host.UtcNow >= _setup!.BattleEndUtc) Finish();
        }

        private void PushOutOfShield(Character h)
        {
            float dx = h.X - FortressLayout.Center, dz = h.Z - FortressLayout.Center, d = (float)Math.Sqrt(dx * dx + dz * dz);
            if (d < 0.01f) { dx = 0; dz = -1; d = 1; }
            float r = FortressLayout.ShieldRadius + 0.5f;
            _host.Place(h, FortressLayout.Center + dx / d * r, FortressLayout.Center + dz / d * r);
        }

        private void Finish()
        {
            if (_seal != null) FailSeal("o tempo acabou");
            string? owner = SealedBy ?? _setup!.OwnerGuild;
            AddLog(SealedBy != null ? $"fim: {SealedBy} é a Senhora da Fortaleza" : $"fim: ninguém selou, {owner ?? "ninguém"} continua");
            Outcome = new SiegeOutcome(owner, SealedBy, string.Join("\n", _log));
            _host.Announce(owner != null ? $"Fim do cerco: {owner} é a Senhora da Fortaleza de Cinzarrubra!" : "Fim do cerco: a Fortaleza segue sem dono.", owner ?? "", "");
        }
    }
}
