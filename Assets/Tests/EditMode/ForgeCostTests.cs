// Story: production/epics/itens-runas-forja/story-002-custo-por-nivel-de-drop.md
using System.Collections.Generic;
using Kezor.Core;
using Kezor.Core.Items;
using Kezor.Core.Server;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class ForgeCostTests
    {
        private static ItemDefinition Def(int dropLevel) => new ItemDefinition { Id = 90000 + dropLevel, Name = "Teste", Kind = ItemKind.Sword, Slot = EquipSlot.RightHand, MinDamage = 1, MaxDamage = 2, BaseDurability = 20, DropLevel = dropLevel };

        [Test]
        public void FactorIsOnePlusDropLevelOverFifty()
        {
            Assert.AreEqual(2_000_000, ForgeCost.Scale(2_000_000, Def(0)));
            Assert.AreEqual(3_000_000, ForgeCost.Scale(2_000_000, Def(25)));
            Assert.AreEqual(6_000_000, ForgeCost.Scale(2_000_000, Def(100)), "nível de drop 100 custa o triplo");
            Assert.AreEqual(6_000_000, ForgeCost.Scale(2_000_000, Def(999)), "item que não dropa conta como o teto");
            Assert.AreEqual(6_000_000, ForgeCost.Scale(2_000_000, Def(150)), "acima de 100 fica no teto");
        }

        private static List<Item> UpgradeSet(Item target)
        {
            int n = SuperiorRefineRecipe.RequiredRunes(target.Level + 1);
            var l = new List<Item> { target, new Item(ItemDatabase.VortexCrystal) };
            for (int i = 0; i < n; i++) { l.Add(new Item(ItemDatabase.RuneOfDawn)); l.Add(new Item(ItemDatabase.RuneOfEclipse)); }
            return l;
        }

        [Test]
        public void SuperiorRefineCostUsesTheItemFactorAndPreviewMatchesMix()
        {
            var forge = new ArcaneForge(new FixedRandom(0));
            var low = UpgradeSet(new Item(Def(0), 9));
            var high = UpgradeSet(new Item(Def(100), 9));
            Assert.AreEqual(2_000_000, forge.Preview(low).GoldCost);
            Assert.AreEqual(6_000_000, forge.Preview(high).GoldCost);
            long gold = 10_000_000;
            Assert.IsTrue(forge.Mix(high, ref gold).Success);
            Assert.AreEqual(4_000_000, gold, "a prévia mostra o mesmo que o Mix cobra");
        }

        [Test]
        public void VortexWeaponUsesTheHighestDropLevel()
        {
            var forge = new ArcaneForge(new FixedRandom(0));
            var items = new List<Item> { new Item(Def(10), 4), new Item(Def(60), 4), new Item(ItemDatabase.VortexCrystal) };   // taxa 32
            Assert.AreEqual(32, forge.Preview(items).RatePercent);
            Assert.AreEqual(10_000L * 32 * 110 / 50, forge.Preview(items).GoldCost, "fator de 60 (2,2)");
        }
            [Test]
        public void RepairCostUsesTheFactor()
        {
            var gs = new GameServer(new FixedRandom(0), options: new ServerOptions { EventFirstDelay = 99999 });
            gs.Handle(1, "CREATE Ferreiro GUA");
            var c = gs.GetCharacter(1)!;
            var weapon = c.Equipment[EquipSlot.RightHand];
            weapon.Durability = 0;
            long expected = ForgeCost.Scale(weapon.MaxDurability * (20L + weapon.Level * 15), weapon.Def);
            foreach (var it in c.Equipment.Values) if (it != weapon) it.Durability = it.MaxDurability;
            c.Gold = 10_000_000;
            StringAssert.StartsWith("OK", gs.Handle(1, "REPAIR"));
            Assert.AreEqual(10_000_000 - expected, c.Gold);
            Assert.AreEqual(weapon.MaxDurability, weapon.Durability);
            StringAssert.Contains("reparado por 0", gs.Handle(1, "REPAIR"), "item cheio custa 0");
        }
    }
}
