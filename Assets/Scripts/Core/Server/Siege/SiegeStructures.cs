#nullable enable
using System;
using System.Collections.Generic;
using Kezor.Core.Server.Realm;
using Kezor.Core.World;

namespace Kezor.Core.Server
{
    /// <summary>Uma estrutura do cerco: o corpo é um <see cref="Monster"/> sem IA, sem esquiva e sem renascer.</summary>
    public sealed class SiegeStructureState
    {
        public StructureKind Kind;
        /// <summary>Posição na lista da planta (portão 0 = externo).</summary>
        public int Index;
        public Monster Body = null!;
        /// <summary>Recuperação da estátua: % da vida máxima por segundo (0–3) e a fração de vida ainda não somada.</summary>
        public int RegenPercent;
        public double RegenCarry;
        /// <summary>Dono: −1 = o castelo (lado defensor da vez); senão o lado da Pedra da Vida.</summary>
        public int Side = -1;
        public bool Destroyed => Body.IsDead;
    }

    /// <summary>
    /// Estado das estruturas do mapa de batalha (castle-siege.md §3.3; ADR-0015 Decisão 1, TR-siege-003): 3 portões em sequência, 4 estátuas
    /// (escudo da Torre do Selo), 4 torres de guarda. É da instância (o <c>World</c> 0), nunca do <see cref="MapDefinition"/> compartilhado:
    /// o mapa consulta <see cref="Blocks"/> pelo <see cref="MapDefinition.ExtraBlocked"/>, e quem derruba um portão refaz o <c>Pathfinder</c>.
    /// Vida e defesa vêm das melhorias (<see cref="SiegeUpgrades"/>); as torres usam a estátua base até o playtest.
    /// Story: production/epics/cerco-ao-castelo/story-005-mapa-e-estruturas.md
    /// </summary>
    /// <example><code>
    /// var f = new SiegeField(); f.Build(niveis, (def, x, z) => servidor.Spawn(def, 105, x, z));
    /// f.Tick(1f, atacantesVivos);              // estátua sem atacante a 15 m recupera vida
    /// bool escudo = f.ShieldUp;                // alguma estátua de pé
    /// </code></example>
    public sealed class SiegeField
    {
        /// <summary>Ids de ficha das estruturas (não estão no bestiário: o cliente as recebe como <c>+;S</c>).</summary>
        public const int GateDefId = 900, StatueDefId = 901, TowerDefId = 902;

        private readonly List<SiegeStructureState> _all = new List<SiegeStructureState>();
        private readonly Dictionary<int, SiegeStructureState> _byBody = new Dictionary<int, SiegeStructureState>();
        public IReadOnlyList<SiegeStructureState> All => _all;

        /// <summary>Níveis usados na montagem (0–3), para a ficha do cliente.</summary>
        public StructureLevels Levels { get; private set; } = new StructureLevels(0, 0, 0, 0);

        /// <summary>Ficha de combate de uma estrutura: sem IA (não anda, não ataca sozinha), sem esquiva (taxa de defesa 0), sem drop.</summary>
        /// <summary>Pedra da Vida: vida e defesa próprias (ajustar no playtest; o GDD não fixa).</summary>
        public const int StoneHp = 100_000, StoneDefense = 80;
        public const int StoneDefId = 903;

        public static MonsterDefinition Definition(StructureKind kind, int hpLevel, int defenseLevel)
        {
            if (kind == StructureKind.LifeStone)
                return new MonsterDefinition { Id = StoneDefId, Name = "Pedra da Vida", Level = 100, Hp = StoneHp, Defense = StoneDefense, DefenseRate = 0,
                                               RespawnSeconds = float.MaxValue, Aggressive = false, MoveSpeed = 0f, AggroRange = 0f, Structure = true };
            hpLevel = Math.Max(0, Math.Min(SiegeUpgrades.MaxLevel, hpLevel));
            defenseLevel = Math.Max(0, Math.Min(SiegeUpgrades.MaxLevel, defenseLevel));
            var table = kind == StructureKind.Gate ? SiegeUpgrades.Gate : SiegeUpgrades.Statue;
            long hp = kind == StructureKind.Tower ? SiegeUpgrades.Statue[0].Hp : table[hpLevel].Hp;
            int def = kind == StructureKind.Tower ? SiegeUpgrades.Statue[0].Defense : table[defenseLevel].Defense;
            return new MonsterDefinition
            {
                Id = kind == StructureKind.Gate ? GateDefId : kind == StructureKind.Statue ? StatueDefId : TowerDefId,
                Name = kind == StructureKind.Gate ? "Portão da Fortaleza" : kind == StructureKind.Statue ? "Estátua Guardiã" : "Torre de Guarda",
                Level = 100, Hp = (int)Math.Min(int.MaxValue, hp), Defense = def, DefenseRate = 0, AttackRate = 0, MinDamage = 0, MaxDamage = 0,
                RespawnSeconds = float.MaxValue, Aggressive = false, MoveSpeed = 0f, AggroRange = 0f, Scale = 1f, Structure = true,
            };
        }

        /// <summary>
        /// Monta as estruturas com os níveis comprados, todas com vida cheia. <paramref name="spawn"/> cria o corpo no mapa (o <c>World</c>
        /// dá o id). Chamar de novo (fim da batalha) substitui a lista; quem chama remove os corpos antigos.
        /// </summary>
        public void Build(StructureLevels levels, Func<MonsterDefinition, float, float, Monster> spawn)
        {
            Levels = levels;
            _all.Clear(); _byBody.Clear();
            void Add(StructureKind k, int i, float x, float z, MonsterDefinition def, int regen)
            {
                var s = new SiegeStructureState { Kind = k, Index = i, Body = spawn(def, x, z), RegenPercent = regen };
                _all.Add(s); _byBody[s.Body.Id] = s;
            }
            var gate = Definition(StructureKind.Gate, levels.GateHp, levels.GateDefense);
            var statue = Definition(StructureKind.Statue, levels.StatueHp, levels.StatueDefense);
            var tower = Definition(StructureKind.Tower, 0, 0);
            int regen = SiegeUpgrades.StatueRegenPercent[Math.Max(0, Math.Min(SiegeUpgrades.MaxLevel, levels.StatueHp))];
            for (int i = 0; i < FortressLayout.Gates.Length; i++) Add(StructureKind.Gate, i, FortressLayout.Gates[i].X, FortressLayout.Gates[i].Z, gate, 0);
            for (int i = 0; i < FortressLayout.Statues.Length; i++) Add(StructureKind.Statue, i, FortressLayout.Statues[i].X, FortressLayout.Statues[i].Z, statue, regen);
            for (int i = 0; i < FortressLayout.Towers.Length; i++) Add(StructureKind.Tower, i, FortressLayout.Towers[i].X, FortressLayout.Towers[i].Z, tower, 0);
        }

        public SiegeStructureState? Of(Monster m) => _byBody.TryGetValue(m.Id, out var s) ? s : null;

        /// <summary>Pedra da Vida colocada por um lado (story 008): entra na lista como estrutura dele.</summary>
        public SiegeStructureState AddStone(int side, Monster body)
        {
            var s = new SiegeStructureState { Kind = StructureKind.LifeStone, Index = side, Body = body, Side = side };
            _all.Add(s); _byBody[body.Id] = s;
            return s;
        }

        /// <summary>Tira uma estrutura da lista (Pedra destruída ou que some na inversão).</summary>
        public void Remove(SiegeStructureState s) { _all.Remove(s); _byBody.Remove(s.Body.Id); }

        /// <summary>Escudo da Torre do Selo: ligado enquanto houver estátua em pé.</summary>
        public bool ShieldUp
        {
            get { foreach (var s in _all) if (s.Kind == StructureKind.Statue && !s.Destroyed) return true; return false; }
        }

        public bool GateStanding(int i)
        {
            foreach (var s in _all) if (s.Kind == StructureKind.Gate && s.Index == i) return !s.Destroyed;
            return false;
        }

        /// <summary>True se um corpo em (x, z) bate num portão de pé (o vão da muralha fechado).</summary>
        public bool Blocks(float x, float z)
        {
            foreach (var s in _all)
                if (s.Kind == StructureKind.Gate && !s.Destroyed && FortressLayout.GateBox(s.Index).Contains(x, z, MapDefinition.BodyRadius)) return true;
            return false;
        }

        /// <summary>
        /// Recuperação das estátuas: % da vida máxima por segundo enquanto nenhum atacante vivo estiver a até 15 m. Estátua destruída não
        /// se cura nem volta. <paramref name="attackers"/> = posições dos heróis vivos de lado atacante no mapa.
        /// </summary>
        public void Tick(float dt, IReadOnlyList<(float X, float Z)> attackers)
        {
            if (dt <= 0) return;
            foreach (var s in _all)
            {
                if (s.Kind != StructureKind.Statue || s.Destroyed || s.RegenPercent <= 0) continue;
                var b = s.Body;
                if (b.Hp >= b.MaxHp) { s.RegenCarry = 0; continue; }
                bool blocked = false;
                foreach (var (x, z) in attackers)
                    if (MathK.Dist(x, z, b.X, b.Z) <= FortressLayout.StatueRegenBlockRadius) { blocked = true; break; }
                if (blocked) { s.RegenCarry = 0; continue; }
                s.RegenCarry += (double)b.MaxHp * s.RegenPercent / 100.0 * dt;
                int add = (int)s.RegenCarry;
                if (add <= 0) continue;
                s.RegenCarry -= add;
                b.Hp = Math.Min(b.MaxHp, b.Hp + add);
            }
        }

        /// <summary>Inversão (story 008): as estátuas voltam com vida cheia e o escudo religa. Portões ficam como estão.</summary>
        public void RestoreStatues()
        {
            foreach (var s in _all)
                if (s.Kind == StructureKind.Statue) { s.Body.Hp = s.Body.MaxHp; s.Body.DamageBy.Clear(); s.RegenCarry = 0; }
        }
    }
}
