// Story: production/epics/itens-runas-forja/story-001-criterios-que-faltam-teste.md
// Critérios testáveis de design/gdd/items-and-forge.md §8 que ainda não tinham teste. Só testes: se um falhar, é bug.
using System.Collections.Generic;
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class ItemCriteriaTests
    {
        private static List<Item> UpgradeSet(Item target)
        {
            int n = SuperiorRefineRecipe.RequiredRunes(target.Level + 1);
            var l = new List<Item> { target, new Item(ItemDatabase.VortexCrystal) };
            for (int i = 0; i < n; i++) { l.Add(new Item(ItemDatabase.RuneOfDawn)); l.Add(new Item(ItemDatabase.RuneOfEclipse)); }
            return l;
        }

        [Test]
        public void SuperiorRefineSuccessRestoresFullDurability()
        {
            var it = new Item(ItemDatabase.IronBlade, 9) { Durability = 1 };
            long gold = long.MaxValue;
            var r = new ArcaneForge(new FixedRandom(0)).Mix(UpgradeSet(it), ref gold);
            Assert.IsTrue(r.Success);
            Assert.AreEqual(10, it.Level);
            Assert.AreEqual(it.MaxDurability, it.Durability, "no sucesso a durabilidade fica cheia (já com o máximo do +10)");
        }

        [Test]
        public void SuperiorRefineNeverPassesSeventyFivePercent()
        {
            var forge = new ArcaneForge(new FixedRandom(0));
            for (int lvl = 9; lvl <= 14; lvl++)
            {
                var rate = forge.Preview(UpgradeSet(new Item(ItemDatabase.IronBlade, lvl) { Luck = true })).RatePercent;
                Assert.LessOrEqual(rate, SuperiorRefineRecipe.MaxRate, $"+{lvl}→+{lvl + 1} com Sorte");
            }
            Assert.AreEqual(75, SuperiorRefineRecipe.MaxRate);
        }

        [Test]
        public void VortexWeaponRateIsCappedAtEighty()
        {
            var items = new List<Item>
            {
                Item.Restore(ItemDatabase.IronBlade, 8, 1, true, false, 7, AscendedOption.None, 30),   // 32 + 21 + 5 = 58
                Item.Restore(ItemDatabase.IronBlade, 8, 1, true, false, 7, AscendedOption.None, 30),   // +58
                new Item(ItemDatabase.VortexCrystal), new Item(ItemDatabase.RuneOfDawn), new Item(ItemDatabase.RuneOfEclipse),
            };
            var p = new ArcaneForge(new FixedRandom(0)).Preview(items);
            Assert.IsTrue(p.Success, p.Message);
            Assert.AreEqual(VortexWeaponRecipe.MaxRate, p.RatePercent);
            Assert.AreEqual(80, VortexWeaponRecipe.MaxRate);
        }

        [Test]
        public void VortexWeaponFailureLosesAllMaterials()
        {
            var blade = new Item(ItemDatabase.IronBlade, 4);
            var items = new List<Item> { blade, new Item(ItemDatabase.VortexCrystal) };   // taxa 16
            long gold = long.MaxValue;
            var r = new ArcaneForge(new FixedRandom(99)).Mix(items, ref gold);
            Assert.IsFalse(r.Success);
            CollectionAssert.AreEquivalent(items, r.Consumed, "na falha tudo se perde");
            Assert.IsEmpty(r.Outputs);
        }

        [Test]
        public void AshWingsFailureLosesTheEquipmentAndMaterials()
        {
            var sword = new Item(ItemDatabase.StormBlade, 7);
            var feathers = new Item(ItemDatabase.EmberFeather) { Quantity = 5 };
            var dawn = new Item(ItemDatabase.RuneOfDawn);
            var mix = new List<Item> { sword, feathers, dawn };
            long gold = 5_000_000;
            var r = new ArcaneForge(new FixedRandom(99)).Mix(mix, ref gold);
            Assert.IsFalse(r.Success);
            Assert.IsTrue(r.Consumed.Contains(sword) && r.Consumed.Contains(feathers) && r.Consumed.Contains(dawn));
            Assert.IsEmpty(r.Outputs);
            Assert.AreEqual(4_000_000, gold, "o ouro é cobrado também na falha");
        }

        [Test]
        public void TierTwoWingsFailureKeepsTheWingsAndChargesGold()
        {
            var ash = new Item(ItemDatabase.AshWings, 0);
            var mix = new List<Item> { ash, new Item(ItemDatabase.EmberFeather) { Quantity = 10 }, new Item(ItemDatabase.RuneOfEclipse), new Item(ItemDatabase.VortexCrystal) };
            long gold = 10_000_000;
            var r = new ArcaneForge(new FixedRandom(99)).Mix(mix, ref gold);
            Assert.IsFalse(r.Success);
            Assert.IsFalse(r.Consumed.Contains(ash));
            Assert.AreEqual(10_000_000 - WingsRecipe.Gold[2], gold);
        }

        [Test]
        public void BrokenEquipmentDoesNotCount()
        {
            var c = new Character(90, "Teste", CharacterClass.Warden);
            var noWeapon = c.GetCombatStats().MaxDamage;
            c.Inventory.TryAdd(new Item(ItemDatabase.IronBlade, 9), out var slot);
            Assert.IsTrue(c.Equip(slot, out var err), err);
            var withWeapon = c.GetCombatStats().MaxDamage;
            Assert.Greater(withWeapon, noWeapon);
            c.Equipment[EquipSlot.RightHand].Durability = 0;
            Assert.AreEqual(noWeapon, c.GetCombatStats().MaxDamage, "durabilidade 0: o item não conta");
        }

        [Test]
        public void BelowTwentyPercentHalvesTheStats()
        {
            var it = new Item(ItemDatabase.IronBlade, 9);
            int full = it.MaxDamage;
            int atTwenty = (it.MaxDurability + 4) / 5;      // menor valor com 20% ou mais: ainda cheio
            it.Durability = atTwenty;
            Assert.AreEqual(full, it.MaxDamage);
            it.Durability = atTwenty - 1;                   // abaixo de 20%: metade
            Assert.AreEqual(full / 2, it.MaxDamage);
        }

        [Test]
        public void SecondExcellentOptionNeverRepeatsTheFirst()
        {
            var rng = new SystemRandom(2026);
            int doubles = 0;
            foreach (var def in new[] { ItemDatabase.IronBlade, ItemDatabase.LeatherArmor })
                for (int i = 0; i < 10000; i++)
                {
                    var opts = DropSystem.RollExcellent(def, rng);
                    int bits = System.Convert.ToString((int)opts, 2).Count(ch => ch == '1');
                    Assert.That(bits, Is.InRange(1, 2), "1 ou 2 opções distintas");
                    if (bits == 2) doubles++;
                }
            Assert.Greater(doubles, 0, "a 2ª opção aparece");
            Assert.Less(doubles, 60, "a 2ª opção é rara: 0,1% como no MU (esperado ~20 em 20 000)");
        }
            [Test]
        public void VitalFailureClearsTheOption()
        {
            var armor = new Item(ItemDatabase.LeatherArmor);
            for (int i = 0; i < 3; i++) RuneService.Apply(new Item(ItemDatabase.VitalRune), armor, new FixedRandom(0));
            Assert.AreEqual(3, armor.AdditionalOption);
            var r = RuneService.Apply(new Item(ItemDatabase.VitalRune), armor, new FixedRandom(99));
            Assert.IsTrue(r.Applied); Assert.IsFalse(r.Success);
            Assert.AreEqual(0, armor.AdditionalOption, "na falha a opção zera");
        }

        [Test]
        public void SuperiorRefineNeedsPlusNineAndTheExactMaterials()
        {
            var forge = new ArcaneForge(new FixedRandom(0));
            var eight = new Item(ItemDatabase.IronBlade, 8);
            var set = new List<Item> { eight, new Item(ItemDatabase.VortexCrystal), new Item(ItemDatabase.RuneOfDawn), new Item(ItemDatabase.RuneOfEclipse) };
            Assert.AreNotEqual("Refino superior", forge.Preview(set).RecipeName ?? "", "+8 não entra no refino superior");
            Assert.IsFalse(new SuperiorRefineRecipe().Matches(set));
            var nine = UpgradeSet(new Item(ItemDatabase.IronBlade, 9));
            Assert.IsTrue(new SuperiorRefineRecipe().Matches(nine));
            Assert.AreEqual(60, forge.Preview(nine).RatePercent, "+9→+10 sem Sorte: 60%");
            nine.RemoveAt(nine.Count - 1);                     // falta um Eclipse
            Assert.IsFalse(new SuperiorRefineRecipe().Matches(nine));
        }
    }
}
