// Story: production/epics/combate-e-skills/story-001-criterios-que-faltam-teste.md
// Critérios testáveis de fórmula de design/gdd/combat-and-skills.md §8. Só testes: se um falhar, é bug.
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Combat;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class CombatCriteriaTests
    {
        /// <summary>Combatente de teste com status fixos.</summary>
        private sealed class Dummy : ICombatant
        {
            public readonly CombatStats Stats;
            public Dummy(CombatStats s, int level = 1) { Stats = s; Level = level; Hp = MaxHp = 1_000_000; }
            public int Id => 1; public string Name => "alvo"; public int Level { get; }
            public int Hp { get; set; } public int MaxHp { get; } public bool IsDead => Hp <= 0;
            public float X => 0; public float Z => 0; public int MapId => 1;
            public CombatStats GetCombatStats() => Stats;
        }

        private static Dummy Attacker(int min, int max, int ta = 100_000, int level = 1, int surge = 0, int crit = 0, float mult = 1f) =>
            new Dummy(new CombatStats { MinDamage = min, MaxDamage = max, AttackRate = ta, Level = level, SurgeChancePercent = surge, CriticalChancePercent = crit, SkillMultiplier = mult, IsPlayer = true }, level);
        private static Dummy Target(int def = 0, int td = 0, int absorb = 0, bool player = false) =>
            new Dummy(new CombatStats { Defense = def, DefenseRate = td, DamageReductionPercent = absorb, IsPlayer = player });

        [Test]
        public void HitChanceIsOneMinusDefOverAttackOrThreePercent()
        {
            Assert.AreEqual(500, CombatResolver.HitChancePerMil(1000, 500));
            Assert.AreEqual(30, CombatResolver.HitChancePerMil(500, 500));
            Assert.AreEqual(30, CombatResolver.HitChancePerMil(400, 500));
        }

        [Test]
        public void SkillOfOneHundredOnFiftyToEightyGivesOneFiftyToTwoThirty()
        {
            var skill = new SkillDefinition { Id = 999, FlatDamage = 100, DamagePercent = 100 };
            // FixedRandom(0): acerto garantido e sorteio no mínimo; FixedRandom(99): sorteio no máximo
            var low = CombatResolver.Resolve(Attacker(50, 80), Target(), skill, new FixedRandom(0));
            Assert.AreEqual(150, low.Damage);
            int highest = 0;
            var rng = new SystemRandom(7);
            for (int i = 0; i < 2000; i++)
            {
                var r = CombatResolver.Resolve(Attacker(50, 80), Target(), skill, rng);
                Assert.That(r.Damage, Is.InRange(150, 230));
                if (r.Damage > highest) highest = r.Damage;
            }
            Assert.AreEqual(230, highest, "o máximo é 80 + 100 + 50");
        }

        [Test]
        public void SurgeIsMaxTimesOnePointTwoAndCriticalIsMax()
        {
            var basic = SkillCatalog.BasicAttack;
            var surge = CombatResolver.Resolve(Attacker(50, 80, surge: 100), Target(), basic, new FixedRandom(0));
            Assert.AreEqual(HitType.Surge, surge.Type); Assert.AreEqual(96, surge.Damage);
            var crit = CombatResolver.Resolve(Attacker(50, 80, crit: 100), Target(), basic, new FixedRandom(0));
            Assert.AreEqual(HitType.Critical, crit.Type); Assert.AreEqual(80, crit.Damage);
        }

        [Test]
        public void MonsterWithHigherDefenseRateCutsToThirtyPercentButNotInPvp()
        {
            var basic = SkillCatalog.BasicAttack;
            var pvm = CombatResolver.Resolve(Attacker(100, 100, ta: 50), Target(td: 60), basic, new FixedRandom(0));
            Assert.AreEqual(30, pvm.Damage);
            var pvp = CombatResolver.Resolve(Attacker(100, 100, ta: 50), Target(td: 60, player: true), basic, new FixedRandom(0));
            Assert.AreEqual(100, pvp.Damage, "o redutor é só contra monstro");
        }

        [Test]
        public void DamageNeverGoesBelowLevelOverTen()
        {
            var r = CombatResolver.Resolve(Attacker(5, 5, level: 100), Target(def: 500), SkillCatalog.BasicAttack, new FixedRandom(0));
            Assert.AreEqual(10, r.Damage);
            var r1 = CombatResolver.Resolve(Attacker(5, 5, level: 5), Target(def: 500), SkillCatalog.BasicAttack, new FixedRandom(0));
            Assert.AreEqual(1, r1.Damage, "mínimo 1");
        }

        [Test]
        public void AbsorptionIsCappedAtEighty()
        {
            var r = CombatResolver.Resolve(Attacker(1000, 1000), Target(absorb: 95), SkillCatalog.BasicAttack, new FixedRandom(0));
            Assert.AreEqual(200, r.Damage);
        }

        [Test]
        public void WardenComboNeedsThreeSkillsWithTwoDifferentInThreeSeconds()
        {
            var c = new ComboTracker();
            Assert.IsFalse(c.Register(1, 0.0)); Assert.IsFalse(c.Register(2, 1.0));
            Assert.IsTrue(c.Register(1, 2.0), "1-2-1 em 2 s");
            var same = new ComboTracker();
            same.Register(1, 0); same.Register(1, 0.5);
            Assert.IsFalse(same.Register(1, 1.0), "três vezes a mesma não gera");
            var slow = new ComboTracker();
            slow.Register(1, 0); slow.Register(2, 1.0);
            Assert.IsFalse(slow.Register(3, 3.5), "a primeira saiu da janela de 3 s");
            var s = new Attributes(100, 60, 30, 40);
            Assert.AreEqual((100 + 60 + 40) / 2, ComboTracker.ComboDamage(s));
        }

        [Test]
        public void EmberFlowNeedsFiveHitsOnTheSameTargetWithinOnePointFiveSeconds()
        {
            var f = new EmberFlow();
            for (int i = 0; i < 4; i++) Assert.IsFalse(f.Register(7, i * 1.0));
            Assert.IsTrue(f.Register(7, 4.0), "5º acerto");
            var gap = new EmberFlow();
            gap.Register(7, 0); gap.Register(7, 1); gap.Register(7, 2);
            gap.Register(7, 3.6);                                    // 1,6 s: zera e conta 1
            Assert.AreEqual(1, gap.Embers);
            var s = new Attributes(100, 50, 30, 10);
            Assert.AreEqual((100 + 50) * 4 / 5, EmberFlow.FlowDamage(s));
        }
    }
}
