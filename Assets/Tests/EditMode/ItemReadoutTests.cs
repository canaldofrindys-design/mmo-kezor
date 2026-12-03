// Sinal sem cor na dica de item (accessibility-requirements.md, audit de cor): raridade com nome, comparação com seta e
// requisito que falta com "✗". Quem não distingue verde de vermelho lê o mesmo que os outros.
using Kezor.Core.Items;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class ItemReadoutTests
    {
        private static ItemDefinition Def(ItemKind kind, int tier = 0, bool epic = false) =>
            new ItemDefinition { Id = 99001, Name = "Teste", Kind = kind, Tier = tier, Epic = epic };

        [Test]
        public void CommonItem_HasNoRarityName()
            => Assert.AreEqual("", ItemReadout.RarityName(new Item(Def(ItemKind.Sword), 3)));

        [Test]
        public void RefinedSevenOrMore_IsNamedRefinado()
        {
            Assert.AreEqual("", ItemReadout.RarityName(new Item(Def(ItemKind.Sword), 6)));
            Assert.AreEqual("Refinado", ItemReadout.RarityName(new Item(Def(ItemKind.Sword), 7)));
        }

        [Test]
        public void JewelOrBandItem_IsNamedRaro()
        {
            Assert.AreEqual("Raro", ItemReadout.RarityName(new Item(Def(ItemKind.Ring), 0)));
            Assert.AreEqual("Raro", ItemReadout.RarityName(new Item(Def(ItemKind.Armor, tier: 1), 0)));
        }

        [Test]
        public void AscendedWinsOverEpicAndRefined()
        {
            var it = new Item(Def(ItemKind.Sword, epic: true), 9) { Ascended = AscendedOption.SurgeChance };
            Assert.AreEqual("Ascendente", ItemReadout.RarityName(it));
            Assert.AreEqual("Épico", ItemReadout.RarityName(new Item(Def(ItemKind.Sword, epic: true), 9)));
        }

        [Test]
        public void Delta_BetterGetsUpArrow_WorseGetsDownArrow_EqualIsEmpty()
        {
            Assert.AreEqual("▲ +20", ItemReadout.Delta(120, 100));
            Assert.AreEqual("▼ -5%", ItemReadout.Delta(10, 15, "%"));
            Assert.AreEqual("", ItemReadout.Delta(7, 7));
        }

        [Test]
        public void Requirement_MissingGetsMark_MetHasNone_ZeroIsEmpty()
        {
            Assert.AreEqual("✗ Nível 50", ItemReadout.Requirement("Nível", 50, 40));
            Assert.AreEqual("Força 80", ItemReadout.Requirement("Força", 80, 80));
            Assert.AreEqual("", ItemReadout.Requirement("Energia", 0, 10));
        }
    }
}
