using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>Itens do roteiro 120–400 (design/gdd/items-high-tier.md): armas por faixa, joias e drops dos chefes.</summary>
    public class HighTierItemTests
    {
        private static readonly ClassMask[] Classes =
        { ClassMask.Warden, ClassMask.Arcanist, ClassMask.Ranger, ClassMask.Bladeweaver, ClassMask.Commander, ClassMask.Invoker, ClassMask.EmberFist };

        private static ItemDefinition WeaponOf(int tier, ClassMask cls)
            => ItemDatabase.All.Single(d => d.IsWeapon && d.Tier == tier && d.AllowedClasses == cls && !d.Epic);

        [TestCase(4, 140)]
        [TestCase(5, 210)]
        [TestCase(6, 260)]
        [TestCase(7, 310)]
        public void EachBand_HasOneWeaponPerClass_AtTheBandDropLevel(int tier, int dropLevel)
        {
            var weapons = ItemDatabase.All.Where(d => d.IsWeapon && d.Tier == tier).ToList();

            Assert.AreEqual(7, weapons.Count);
            foreach (var cls in Classes) Assert.AreEqual(1, weapons.Count(w => w.AllowedClasses == cls), cls.ToString());
            Assert.IsTrue(weapons.All(w => w.DropLevel == dropLevel && w.DropLevel == ItemDatabase.HighTierDropLevel(tier)));
        }

        [Test]
        public void OssuaryGreatsword_FollowsTheScalingFormula()
        {
            var w = ItemDatabase.OssuaryGreatsword;   // 64–86, FOR 150, dur 70 × (140 + 40) / (78 + 40)

            Assert.AreEqual(97, w.MinDamage);
            Assert.AreEqual(131, w.MaxDamage);
            Assert.AreEqual(228, w.ReqStrength);
            Assert.AreEqual(76, w.BaseDurability);
            Assert.AreEqual(ItemKind.Sword, w.Kind);
        }

        [Test]
        public void MagicWeapons_GainMagicPowerPerBand()
        {
            Assert.AreEqual(70, ItemDatabase.FuneralCandleStaff.MagicPowerPercent);   // 58 + 12
            Assert.AreEqual(94, ItemDatabase.LamenterStaff.MagicPowerPercent);        // 58 + 36
            Assert.AreEqual(106, ItemDatabase.BrokenKingStaff.MagicPowerPercent);     // 58 + 48
            Assert.AreEqual(66, ItemDatabase.FacelessJudgeBlade.MagicPowerPercent);   // 34 + 4 × 8 (espada do Lâmina)
            Assert.AreEqual(0, ItemDatabase.RuptureGreatsword.MagicPowerPercent);
        }

        [Test]
        public void EveryClass_DamageGrowsFromBandToBand()
        {
            foreach (var cls in Classes)
            {
                var t3 = ItemDatabase.All.Single(d => d.IsWeapon && d.Tier == 3 && d.AllowedClasses == cls);
                int prev = t3.MaxDamage;
                for (int tier = 4; tier <= 7; tier++)
                {
                    var w = WeaponOf(tier, cls);
                    Assert.Greater(w.MaxDamage, prev, w.Name);
                    Assert.AreEqual(t3.Kind, w.Kind, w.Name);
                    prev = w.MaxDamage;
                }
            }
        }

        [TestCase(55, 4)]   // Arquiconde de Ossário
        [TestCase(56, 4)]   // Rainha da Geada Eterna
        [TestCase(57, 5)]   // Tirano de Sal Rubro
        [TestCase(58, 6)]   // Afogador Ancestral (faixa do Pântano Lúgubre)
        [TestCase(59, 7)]   // Rei Partido
        public void RoadmapBoss_SpecialDropComesFromItsBand(int bossId, int tier)
        {
            var boss = MonsterCatalog.Get(bossId)!;
            var weapons = boss.SpecialDrops.Select(id => ItemDatabase.Get(id)!).Where(d => d.IsWeapon).ToList();

            Assert.AreEqual(7, weapons.Count);
            Assert.IsTrue(weapons.All(w => w.Tier == tier), boss.Name);
            Assert.LessOrEqual(weapons[0].DropLevel, boss.Level + 5);
        }

        [Test]
        public void BrokenKing_IsTheOnlySourceOfTheSeal()
        {
            Assert.AreEqual(999, ItemDatabase.BrokenKingSeal.DropLevel);
            Assert.Contains(ItemDatabase.BrokenKingSeal.Id, MonsterCatalog.BrokenKing.SpecialDrops);
            Assert.AreEqual(1, new[] { 52, 53, 55, 56, 57, 58, 59 }.Count(id => MonsterCatalog.Get(id)!.SpecialDrops.Contains(610)));
        }

        [Test]
        public void CommonMonster_NeverDropsABandAboveItsLevel()
        {
            var rng = new SystemRandom(11);
            var warden = MonsterCatalog.BoneWarden;   // nível 124: a faixa do Ossário (140) ainda não cai

            for (int i = 0; i < 3000; i++)
                foreach (var d in DropSystem.Roll(warden, rng).Where(d => d.Def.IsWeapon || d.Def.IsJewel))
                    Assert.LessOrEqual(d.Def.DropLevel, warden.Level + 5, d.Def.Name);
        }

        [Test]
        public void MarshCommons_DropTheMarshBand_ButTheDunesDoNot()
        {
            // Arrange: a Sanguessuga (256) é o primeiro comum do Pântano; a Vidente das Areias (242) é o último das Dunas.
            var rng = new SystemRandom(5);
            bool leechDropped = false;

            // Act
            for (int i = 0; i < 20000 && !leechDropped; i++)
                leechDropped = DropSystem.Roll(MonsterCatalog.GloomLeech, rng).Any(d => d.Def.IsWeapon && d.Def.Tier == 6);
            for (int i = 0; i < 3000; i++)
                foreach (var d in DropSystem.Roll(MonsterCatalog.SandSeer, rng).Where(d => d.Def.IsWeapon))
                    Assert.Less(d.Def.Tier, 6, d.Def.Name);

            // Assert
            Assert.IsTrue(leechDropped, "a Sanguessuga solta a faixa do Pântano");
        }

        [Test]
        public void LevelThreeHundredWarden_CanWieldTheRuptureGreatsword_ButALevelOneHundredCannot()
        {
            var item = new Item(ItemDatabase.RuptureGreatsword);
            var veteran = new Character(1, "Veterano", CharacterClass.Warden);
            veteran.RestoreProgress(300, 0, 0, 1500);
            var rookie = new Character(2, "Novato", CharacterClass.Warden);
            rookie.RestoreProgress(100, 0, 0, 0);

            Assert.IsTrue(veteran.AddPoints(StatType.Strength, item.RequiredStrength, out var e), e);
            Assert.IsTrue(veteran.CanEquip(item, out var err), err);
            Assert.IsFalse(rookie.CanEquip(item, out _));
        }

        [Test]
        public void GuardianShields_FollowTheBands_AndGrowInDefense()
        {
            var shields = new[] { ItemDatabase.OssuaryPavise, ItemDatabase.CrimsonSaltShield, ItemDatabase.GloomMarshShield, ItemDatabase.BrokenBulwark };

            CollectionAssert.AreEqual(new[] { 140, 210, 260, 310 }, shields.Select(s => s.DropLevel).ToArray());
            CollectionAssert.AreEqual(new[] { 32, 44, 52, 60 }, shields.Select(s => s.Defense).ToArray());
            Assert.IsTrue(shields.All(s => s.Kind == ItemKind.Shield && s.AllowedClasses == ClassMask.Warden));
            Assert.Greater(shields[0].Defense, ItemDatabase.WardenShield.Defense);
        }
    }
}
