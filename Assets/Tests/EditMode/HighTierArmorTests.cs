// Armaduras do roteiro (design/gdd/items-high-tier.md §3.5): até a arte nova, cada classe ganha o seu conjunto mais alto (nível 65)
// de novo em cada faixa de arma (140, 210, 260 e 310), com a defesa e os requisitos escalados e a tinta da faixa.
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class HighTierArmorTests
    {
        static readonly EquipSlot[] Pieces = ArmorSets.Pieces;

        static ItemDefinition[] BandArmor(int tier, ArmorSet set) =>
            ItemDatabase.All.Where(d => d.Set == set && d.Tier == tier && d.DropLevel == ItemDatabase.HighTierDropLevel(tier)).ToArray();

        [Test]
        public void EachBand_HasTheFivePiecesOfEveryClassTopSet([Values(4, 5, 6, 7)] int tier)
        {
            foreach (var top in ItemDatabase.ClassTopSets)
            {
                var band = BandArmor(tier, top);
                CollectionAssert.AreEquivalent(Pieces, band.Select(d => d.Slot), $"{ArmorSets.Name(top)} tier {tier}");
            }
        }

        [Test]
        public void SovereignBreastplate_FollowsTheScalingFormula()
        {
            // Peitoral do Soberano: defesa 48, FOR 175, dur. 66, nível 65 → × (140 + 40) / (65 + 40) no Ossário
            var p = BandArmor(4, ArmorSet.SovereignPlate).Single(d => d.Slot == EquipSlot.Armor);

            Assert.AreEqual(82, p.Defense);
            Assert.AreEqual(300, p.ReqStrength);
            Assert.AreEqual(72, p.BaseDurability);
            Assert.AreEqual(ClassMask.Warden, p.AllowedClasses);
        }

        [Test]
        public void EveryPiece_GainsDefenseFromBandToBand()
        {
            foreach (var top in ItemDatabase.ClassTopSets)
                foreach (var slot in Pieces)
                {
                    int prev = ItemDatabase.All.Single(d => d.Set == top && d.Slot == slot && d.Tier == 0).Defense;
                    for (int tier = 4; tier <= 7; tier++)
                    {
                        var p = BandArmor(tier, top).Single(d => d.Slot == slot);
                        Assert.Greater(p.Defense, prev, p.Name);
                        prev = p.Defense;
                    }
                }
        }

        [Test]
        public void FullBandSet_ActivatesTheClassSetBonus()
        {
            // Arrange
            var c = new Character(1, "Muralha", CharacterClass.Warden);
            c.RestoreProgress(320, 0, 0, 1600);
            c.AddPoints(StatType.Strength, 800, out _);
            int defBefore = c.GetCombatStats().Defense;

            // Act
            foreach (var d in BandArmor(7, ArmorSet.SovereignPlate))
            {
                Assert.IsTrue(c.Inventory.TryAdd(new Item(d), out var slot), d.Name);
                Assert.IsTrue(c.Equip(slot, out var err), err);
            }

            // Assert
            Assert.AreEqual(ArmorSet.SovereignPlate, ArmorSets.Complete(c.Equipment));
            Assert.Greater(c.GetCombatStats().Defense, defBefore);
        }

        [Test]
        public void MarshLeech_CanDropMarshArmor_ButNothingAboveItsLevel()
        {
            var rng = new SystemRandom(9);
            bool marsh = false;
            for (int i = 0; i < 20000; i++)
                foreach (var d in DropSystem.Roll(MonsterCatalog.GloomLeech, rng).Where(d => d.Def.Set != ArmorSet.None))
                {
                    Assert.LessOrEqual(d.Def.DropLevel, MonsterCatalog.GloomLeech.Level + 5, d.Def.Name);
                    marsh |= d.Def.Tier == 6;
                }
            Assert.IsTrue(marsh, "a Sanguessuga solta peças da faixa do Pântano");
        }
    }
}
