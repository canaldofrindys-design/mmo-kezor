// Story: production/epics/classes-e-vitais/story-001-criterios-que-faltam-teste.md
// Critérios testáveis de design/gdd/classes-and-attributes.md §8. Só testes: se um falhar, é bug.
using System;
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Server;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class ClassCriteriaTests
    {
        private static readonly CharacterClass[] All = (CharacterClass[])Enum.GetValues(typeof(CharacterClass));

        [Test]
        public void WardenAndArcanistStartingVitals()
        {
            var w = new Character(1, "Guardiao", CharacterClass.Warden);
            Assert.AreEqual(25, w.Stats.Vitality); Assert.AreEqual(10, w.Stats.Energy);
            Assert.AreEqual(112, w.MaxHp); Assert.AreEqual(20, w.MaxMp);
            var a = new Character(2, "Arcanista", CharacterClass.Arcanist);
            Assert.AreEqual(15, a.Stats.Vitality); Assert.AreEqual(30, a.Stats.Energy);
            Assert.AreEqual(61, a.MaxHp); Assert.AreEqual(62, a.MaxMp);
        }

        [TestCaseSource(nameof(All))]
        public void EachLevelGivesTheClassPoints(CharacterClass cls)
        {
            var c = new Character(3, "Nivel", cls);
            int per = ClassDefinition.Get(cls).PointsPerLevel;
            Assert.That(per, Is.EqualTo(5).Or.EqualTo(7));
            for (int lvl = 2; lvl <= 6; lvl++)
            {
                int before = c.FreePoints;
                c.GainExperience(Character.ExpToNext(c.Level));
                Assert.AreEqual(lvl, c.Level);
                Assert.AreEqual(before + per, c.FreePoints, $"nível {lvl}");
            }
        }

        [Test]
        public void AddPointsRefusesBadAmountsAndChangesNothing()
        {
            var c = new Character(4, "Pontos", CharacterClass.Warden);
            c.RestoreProgress(c.Level, 0, 0, 10);
            int str = c.Stats.Strength;
            Assert.IsFalse(c.AddPoints(StatType.Strength, 0, out _));
            Assert.IsFalse(c.AddPoints(StatType.Strength, -3, out _));
            Assert.IsFalse(c.AddPoints(StatType.Strength, 11, out _));
            c.RestoreProgress(c.Level, 0, 0, 40_000);
            Assert.IsFalse(c.AddPoints(StatType.Strength, Character.MaxStatValue - str + 1, out var err));
            StringAssert.Contains("limite", err);
            Assert.AreEqual(str, c.Stats.Strength);
            Assert.AreEqual(40_000, c.FreePoints);
            Assert.IsTrue(c.AddPoints(StatType.Strength, Character.MaxStatValue - str, out _), "até 32 767 pode");
        }

        [Test]
        public void ThereIsNoCommandToRemovePoints()
        {
            var gs = new GameServer(new SystemRandom(1), options: new ServerOptions { EventFirstDelay = 99999 });
            gs.Handle(1, "CREATE Tira GUA");
            var c = gs.GetCharacter(1)!;
            c.RestoreProgress(c.Level, 0, 0, 5);
            int str = c.Stats.Strength;
            StringAssert.StartsWith("ERR", gs.Handle(1, "ADD STR -5"));
            foreach (var cmd in new[] { "SUB STR 1", "REMOVE STR 1", "RESETSTATS", "UNADD STR 1" })
                StringAssert.StartsWith("ERR", gs.Handle(1, cmd), cmd);
            Assert.AreEqual(str, c.Stats.Strength);
            Assert.AreEqual(5, c.FreePoints);
        }

        [Test]
        public void PlayerHitOfOneHundredWithFullShieldTakesNinetyFromShield()
        {
            var c = new Character(5, "Escudo", CharacterClass.Warden);
            c.Shield = c.MaxShield;
            Assume.That(c.MaxShield, Is.GreaterThanOrEqualTo(90));
            float before = c.Shield;
            Assert.AreEqual(10, c.AbsorbShield(100, fromPlayer: true));
            Assert.AreEqual(before - 90, c.Shield, 0.001);
            Assert.AreEqual(100, c.AbsorbShield(100, fromPlayer: false), "monstro não passa pelo SD");
        }

        [Test]
        public void ShieldRechargesOnlyInTheSafeZoneAfterSixSeconds()
        {
            var c = new Character(6, "Recarga", CharacterClass.Warden);
            c.Shield = c.MaxShield;
            c.AbsorbShield(100, true);
            float hit = c.Shield;
            c.InSafeZone = true;
            c.TickVitals(5.9f);
            Assert.AreEqual(hit, c.Shield, 0.001, "antes de 6 s não recarrega");
            c.TickVitals(0.1f);
            c.TickVitals(1f);
            Assert.AreEqual(Math.Min(c.MaxShield, hit + c.MaxShield * 0.10f), c.Shield, 0.01, "10% do máximo por segundo");
            var out_ = new Character(7, "Fora", CharacterClass.Warden);
            out_.Shield = 0; out_.InSafeZone = false;
            out_.TickVitals(20f);
            Assert.AreEqual(0f, out_.Shield, "fora da zona segura não recarrega");
        }

        [Test]
        public void ManaRecoversThreePointSevenPercentEveryThreeSeconds()
        {
            var c = new Character(8, "Mana", CharacterClass.Arcanist);
            for (int i = 0; i < 40; i++) c.GainExperience(Character.ExpToNext(c.Level));
            int max = c.MaxMp;
            c.Mp = 0;
            c.TickVitals(2.9f);
            Assert.AreEqual(0, c.Mp, "antes de 3 s nada");
            c.TickVitals(0.1f);
            Assert.AreEqual(Math.Max(1, (int)(max * 0.037f)), c.Mp);
            var low = new Character(9, "Pouca", CharacterClass.Warden);   // 20 de mana: 3,7% < 1
            low.Mp = 0;
            low.TickVitals(3f);
            Assert.AreEqual(1, low.Mp, "mínimo 1");
        }

        [TestCaseSource(nameof(All))]
        public void EveryClassRunsAtTheSameBaseSpeed(CharacterClass cls) =>
            Assert.AreEqual(ClassDefinition.BaseRunSpeed, new Character(10, "Passo", cls).MoveSpeed, 0.0001f);

        [Test]
        public void DeadHeroHasNoShieldAndNoRecharge()
        {
            var c = new Character(11, "Caido", CharacterClass.Warden);
            c.Shield = c.MaxShield;
            c.Hp = 0;
            c.InSafeZone = true;
            c.TickVitals(1f);
            Assert.AreEqual(0f, c.Shield);
            c.TickVitals(20f);
            Assert.AreEqual(0f, c.Shield);
        }
    }
}
