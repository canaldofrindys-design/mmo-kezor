using System;
using System.Collections.Generic;
using System.Linq;
using Kezor.Core.Combat;

namespace Kezor.Core.Characters
{
    /// <summary>
    /// Maestria de skills (as "skills de mestre" do MU; design/gdd/master-skills.md): depois do nível 400, cada nível de Ascensão
    /// também dá 1 ponto de Maestria, gasto em ranks (até 20) das skills que o herói conhece. A Ascensão fortalece o herói; a
    /// Maestria fortalece cada skill. O custo do rank sobe a cada 5 (1, 2, 3, 4 pontos): uma skill no máximo custa 50 pontos,
    /// então os 200 pontos dão para dominar 4 skills, ou espalhar.
    /// </summary>
    /// <example><code>
    /// int extra = SkillMastery.DamagePercent(c.Ascension.MasteryRank(skill.Id));   // +2% por rank
    /// int mana  = c.ManaCostOf(skill);                                              // −1% de mana por rank
    /// </code></example>
    public static class SkillMastery
    {
        public const int MaxRank = 20, RanksPerBand = 5;
        public const int DamagePercentPerRank = 2, ManaCutPercentPerRank = 1, BuffPercentPerRank = 3;

        /// <summary>Pontos para subir do rank <paramref name="rank"/> − 1 ao <paramref name="rank"/>: 1 (1–5), 2 (6–10), 3 (11–15), 4 (16–20).</summary>
        public static int CostOf(int rank) => rank <= 0 ? 0 : (rank - 1) / RanksPerBand + 1;
        /// <summary>Pontos gastos para chegar ao rank: 5 × (1 + … + banda) + o resto.</summary>
        public static int TotalCost(int rank) { int t = 0; for (int r = 1; r <= rank; r++) t += CostOf(r); return t; }

        public static int DamagePercent(int rank) => rank * DamagePercentPerRank;
        public static int ManaCutPercent(int rank) => rank * ManaCutPercentPerRank;
        public static int BuffPercent(int rank) => rank * BuffPercentPerRank;

        /// <summary>Skills que aceitam Maestria: todas as da classe, menos o ataque básico.</summary>
        public static bool Eligible(SkillDefinition s, CharacterClass c) => s.Id != 0 && (s.Classes & ClassDefinition.MaskOf(c)) != 0;

        /// <summary>Texto do efeito no rank (janela e INFO).</summary>
        public static string Describe(SkillDefinition s, int rank)
        {
            int r = Math.Max(1, rank);
            string mana = $"-{ManaCutPercent(r)}% de mana";
            return s.Kind switch
            {
                SkillKind.Damage => $"+{DamagePercent(r)}% de dano" + (s.DotPercent > 0 ? " e no dano por segundo" : "") + (s.SlowPercent > 0 ? $", lentidão +{BuffPercent(r)}% de tempo" : "") + ", " + mana,
                SkillKind.Summon => $"eco dura +{BuffPercent(r)}%, " + mana,
                _ => $"efeito e duração +{BuffPercent(r)}%, " + mana,
            };
        }

        /// <summary>Aplica o bônus percentual da Maestria a um valor (arredonda para baixo, sem baixar de <paramref name="v"/>).</summary>
        public static int Boost(int v, int percent) => v + v * percent / 100;
        public static float Boost(float v, int percent) => v * (1f + percent / 100f);
    }

    public sealed partial class AscensionState
    {
        /// <summary>Rank de Maestria por skill (id da skill → rank 1..20).</summary>
        public readonly Dictionary<int, int> Mastery = new Dictionary<int, int>();

        public int MasteryRank(int skillId) => Mastery.TryGetValue(skillId, out var r) ? r : 0;
        public int MasterySpent => Mastery.Values.Sum(SkillMastery.TotalCost);
        /// <summary>Um ponto de Maestria por nível de Ascensão (separado dos pontos da Árvore).</summary>
        public int MasteryPoints => Math.Max(0, Level - MasterySpent);

        public bool CanLearnMastery(Character c, SkillDefinition s, out string error)
        {
            error = "";
            if (!Unlocked) { error = $"a Maestria libera junto com a Ascensão, no nível {AscensionTree.UnlockLevel}"; return false; }
            if (!SkillMastery.Eligible(s, c.Class)) { error = "essa skill não é da sua classe"; return false; }
            if (!c.HasSkill(s)) { error = $"aprenda {s.Name} antes de dominá-la"; return false; }
            int next = MasteryRank(s.Id) + 1;
            if (next > SkillMastery.MaxRank) { error = $"{s.Name} já está no rank máximo"; return false; }
            int cost = SkillMastery.CostOf(next);
            if (MasteryPoints < cost) { error = $"o rank {next} pede {cost} ponto(s) de Maestria"; return false; }
            return true;
        }

        public bool LearnMastery(Character c, int skillId, out string error)
        {
            var s = SkillCatalog.Find(skillId);
            if (s == null) { error = "skill inexistente"; return false; }
            if (!CanLearnMastery(c, s, out error)) return false;
            Mastery[skillId] = MasteryRank(skillId) + 1;
            Touch();
            return true;
        }

        public void ResetMastery() { Mastery.Clear(); Touch(); }
    }
}
