// Story: production/epics/itens-runas-forja/story-007-teste-arrastar-runa.md
// Regressão da Vertical Slice (2026-11-30): a runa solta em cima da arma mandava IMOVE e nunca era aplicada.
using Kezor.Core;
using Kezor.Core.Items;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class DropIntentTests
    {
        [Test]
        public void SimpleRuneOnUpgradableItemAppliesTheRune()
        {
            var eclipse = new Item(ItemDatabase.RuneOfEclipse);
            var blade = new Item(ItemDatabase.IronBlade, 6);
            Assert.AreEqual("RUNE 3 10", DropIntent.BagToBag(3, eclipse, 10, blade, 11));
            Assert.AreEqual("RUNE 3 10", DropIntent.BagToBag(3, new Item(ItemDatabase.RuneOfDawn), 10, blade, 10));
            Assert.AreEqual("RUNE 3 10", DropIntent.BagToBag(3, new Item(ItemDatabase.VitalRune), 10, new Item(ItemDatabase.LeatherArmor), 10));
        }

        [Test]
        public void OutOfRangeRuneStillGoesToTheServerWhichRefusesWithoutConsuming()
        {
            var dawn = new Item(ItemDatabase.RuneOfDawn);
            var blade = new Item(ItemDatabase.IronBlade, 6);   // Aurora só vai até +5→+6
            Assert.AreEqual("RUNE 3 10", DropIntent.BagToBag(3, dawn, 10, blade, 10));
            var r = RuneService.Apply(dawn, blade, new FixedRandom(0));
            Assert.IsFalse(r.Applied, "o servidor recusa e a runa não é consumida");
            Assert.AreEqual(6, blade.Level);
        }

        [Test]
        public void VortexCrystalAndOtherItemsJustMove()
        {
            var blade = new Item(ItemDatabase.IronBlade, 6);
            Assert.AreEqual("IMOVE 3 11", DropIntent.BagToBag(3, new Item(ItemDatabase.VortexCrystal), 10, blade, 11), "Vórtice é da Forja");
            Assert.AreEqual("IMOVE 3 11", DropIntent.BagToBag(3, new Item(ItemDatabase.IronBlade), 10, blade, 11), "item comum só move");
            Assert.AreEqual("IMOVE 3 11", DropIntent.BagToBag(3, new Item(ItemDatabase.RuneOfEclipse), -1, null, 11), "casa vazia só move");
            Assert.AreEqual("IMOVE 3 11", DropIntent.BagToBag(3, new Item(ItemDatabase.RuneOfEclipse), 10, new Item(ItemDatabase.RuneOfDawn), 11), "runa em runa só move");
        }

        [Test]
        public void RuneOnItselfOrSameAnchorJustMoves()
        {
            var eclipse = new Item(ItemDatabase.RuneOfEclipse);
            Assert.AreEqual("IMOVE 3 4", DropIntent.BagToBag(3, eclipse, 3, eclipse, 4));
        }

        [Test]
        public void SimpleRuneOnEquippedItemSendsNothingAndExplains()
        {
            Assert.IsNull(DropIntent.BagToEquip(3, new Item(ItemDatabase.RuneOfEclipse), out var hint));
            StringAssert.Contains("tire o item do corpo", hint);
            Assert.AreEqual("EQUIP 3", DropIntent.BagToEquip(3, new Item(ItemDatabase.IronBlade), out hint));
            Assert.AreEqual("", hint);
        }
    }
}
