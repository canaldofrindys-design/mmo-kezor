#nullable enable
using System;
using Kezor.Core.Time;

namespace Kezor.Core.Server
{
    /// <summary>Estruturas que a dona melhora (castle-siege.md §3.3).</summary>
    public enum SiegeStructure { Gate, Statue }

    /// <summary>O que a melhoria sobe: vida ou defesa.</summary>
    public enum SiegeStat { Hp, Defense }

    /// <summary>
    /// Melhorias de portões e estátuas (castle-siege.md §3.3; ADR-0015 Decisão 4): só a dona, só na Preparação, com o Capitão. Custam
    /// Runas da Muralha do inventário do líder e ouro do cofre da guilda. Níveis 0–3, gravados em <c>realm:cerco</c>.
    /// Story: production/epics/cerco-ao-castelo/story-006-melhorias.md
    /// </summary>
    /// <example><code>
    /// if (SiegeUpgrades.TryParse("PORTAO", "VIDA", out var st, out var stat)) { int runas = SiegeUpgrades.Runes(st, SiegeUpgrades.Level(castelo, st, stat) + 1); }
    /// </code></example>
    public static class SiegeUpgrades
    {
        public const int MaxLevel = 3;

        private static readonly int[] GateRunes = { 0, 2, 3, 4 }, StatueRunes = { 0, 3, 5, 7 };

        /// <summary>Vida e defesa por nível (0 = base). Os valores são do GDD e serão ajustados no playtest.</summary>
        public static readonly (long Hp, int Defense)[] Gate = { (500_000, 100), (800_000, 180), (1_500_000, 300), (3_000_000, 520) };
        public static readonly (long Hp, int Defense)[] Statue = { (400_000, 80), (750_000, 180), (1_300_000, 340), (2_500_000, 550) };
        /// <summary>Recuperação da estátua, % da vida máxima por segundo, pelo nível da vida.</summary>
        public static readonly int[] StatueRegenPercent = { 0, 1, 2, 3 };

        /// <summary>Runas da Muralha para chegar ao <paramref name="level"/> (1–3).</summary>
        public static int Runes(SiegeStructure s, int level) => (s == SiegeStructure.Gate ? GateRunes : StatueRunes)[Math.Max(1, Math.Min(MaxLevel, level))];

        /// <summary>Ouro do cofre por melhoria: vida 1 000 000, defesa 3 000 000.</summary>
        public static long Gold(SiegeStat stat) => stat == SiegeStat.Hp ? 1_000_000 : 3_000_000;

        public static int Level(CastleState c, SiegeStructure s, SiegeStat stat) =>
            s == SiegeStructure.Gate ? (stat == SiegeStat.Hp ? c.GateHp : c.GateDefense) : (stat == SiegeStat.Hp ? c.StatueHp : c.StatueDefense);

        public static void SetLevel(CastleState c, SiegeStructure s, SiegeStat stat, int level)
        {
            if (s == SiegeStructure.Gate) { if (stat == SiegeStat.Hp) c.GateHp = level; else c.GateDefense = level; }
            else { if (stat == SiegeStat.Hp) c.StatueHp = level; else c.StatueDefense = level; }
        }

        /// <summary>"PORTAO|PORTÃO|GATE" e "ESTATUA|ESTÁTUA|STATUE"; "VIDA|HP" e "DEFESA|DEF".</summary>
        public static bool TryParse(string? structure, string? stat, out SiegeStructure s, out SiegeStat st)
        {
            s = default; st = default;
            switch ((structure ?? "").ToUpperInvariant())
            {
                case "PORTAO": case "PORTÃO": case "GATE": s = SiegeStructure.Gate; break;
                case "ESTATUA": case "ESTÁTUA": case "STATUE": s = SiegeStructure.Statue; break;
                default: return false;
            }
            switch ((stat ?? "").ToUpperInvariant())
            {
                case "VIDA": case "HP": st = SiegeStat.Hp; return true;
                case "DEFESA": case "DEF": st = SiegeStat.Defense; return true;
                default: return false;
            }
        }

        /// <summary>Texto "PORTAO VIDA" (vai no pedido ao Realm).</summary>
        public static string Key(SiegeStructure s, SiegeStat st) => (s == SiegeStructure.Gate ? "PORTAO" : "ESTATUA") + " " + (st == SiegeStat.Hp ? "VIDA" : "DEFESA");

        public static string Name(SiegeStructure s, SiegeStat st) => (s == SiegeStructure.Gate ? "portões" : "estátuas") + " (" + (st == SiegeStat.Hp ? "vida" : "defesa") + ")";

        /// <summary>
        /// Confere e aplica (no dono do castelo): líder da dona, Preparação, nível abaixo de 3, runas certas e ouro no cofre.
        /// Sucesso: tira o ouro do cofre e sobe o nível. <paramref name="guild"/> = a guilda que pagou.
        /// </summary>
        public static string Apply(GuildService svc, CastleState castle, string hero, int runes, string? detail, SiegePhase phase, out Guild? guild)
        {
            guild = null;
            var parts = (detail ?? "").Split(' ');
            if (parts.Length != 2 || !TryParse(parts[0], parts[1], out var s, out var st)) return "ERR use SIEGE UPGRADE <PORTAO|ESTATUA> <VIDA|DEFESA>";
            var g = svc.GuildOf(hero);
            if (g == null || castle.Owner == null || !string.Equals(g.Name, castle.Owner, StringComparison.OrdinalIgnoreCase)) return "ERR só a guilda dona da Fortaleza melhora as estruturas";
            if (g.RankOf(hero) != GuildRank.Leader) return "ERR só o líder da dona melhora as estruturas";
            if (phase != SiegePhase.Preparation) return "ERR as melhorias são feitas de quinta 12:00 até sábado 20:59";
            int level = Level(castle, s, st);
            if (level >= MaxLevel) return $"ERR {Name(s, st)} já estão no nível {MaxLevel}";
            int need = Runes(s, level + 1);
            if (runes != need) return $"ERR o nível {level + 1} pede {need} Runas da Muralha";
            long gold = Gold(st);
            if (g.VaultGold < gold) return $"ERR o cofre da guilda precisa de {gold:N0} de ouro";
            g.VaultGold -= gold;
            SetLevel(castle, s, st, level + 1);
            guild = g;
            return $"OK {Name(s, st)} no nível {level + 1} ({need} Runas da Muralha e {gold:N0} de ouro do cofre)";
        }
    }
}
