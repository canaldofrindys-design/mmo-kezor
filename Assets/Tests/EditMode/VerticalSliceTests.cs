// VERTICAL SLICE - NOT FOR PRODUCTION
// Validation Question: ver prototypes/kezor-vertical-slice/PLAN.md
// Date: 2026-11-30
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.Server;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class VerticalSliceTests
    {
        private static GameServer NewServer(bool slice) => new GameServer(new SystemRandom(7), options: new ServerOptions
        {
            EventFirstDelay = 99999,
            SliceStart = slice,
            RuneDropRate = slice ? ServerOptions.SliceRuneDropRate : 1,
        });

        [Test]
        public void DefaultServerCreatesLevelOneHeroWithPlainWeapon()
        {
            var gs = NewServer(false);
            StringAssert.StartsWith("OK", gs.Handle(1, "CREATE Hero GUA"));
            var c = gs.GetCharacter(1)!;
            Assert.AreEqual(1, c.Level);
            Assert.AreEqual(0, c.Equipment[EquipSlot.RightHand].Level);
        }

        [TestCase("GUA")]
        [TestCase("ARC")]
        public void SliceServerCreatesPreparedHero(string cls)
        {
            var gs = NewServer(true);
            StringAssert.StartsWith("OK", gs.Handle(1, "CREATE Hero " + cls));
            var c = gs.GetCharacter(1)!;
            Assert.AreEqual(ServerOptions.SliceStartLevel, c.Level);
            Assert.AreEqual(ServerOptions.SliceStartWeaponLevel, c.Equipment[EquipSlot.RightHand].Level);
            Assert.AreEqual(0, c.FreePoints, "todos os pontos distribuídos");
            Assert.AreEqual(c.MaxHp, c.Hp);
            if (!c.Def.CastsMagic) Assert.IsTrue(c.Equipment.ContainsKey(EquipSlot.Helm), "conjunto de couro completo");
        }

        [Test]
        public void ForgeExplainsSimpleRunesGoThroughTheBag()
        {
            var forge = new ArcaneForge(new SystemRandom(1));
            var items = new[] { new Item(ItemDatabase.IronBlade, 6), new Item(ItemDatabase.RuneOfEclipse) };
            Assert.AreEqual(ArcaneForge.RuneByBagHint, forge.Preview(items).Message);
        }

        [Test]
        public void RuneRateMultipliesRuneDrops()
        {
            int Count(int rate)
            {
                var rng = new SystemRandom(123); int runes = 0;
                for (int i = 0; i < 20000; i++)
                    foreach (var it in DropSystem.Roll(MonsterCatalog.AshWolf, rng, rate))
                        if (it.Def == ItemDatabase.RuneOfEclipse || it.Def == ItemDatabase.RuneOfDawn || it.Def == ItemDatabase.VitalRune || it.Def == ItemDatabase.VortexCrystal) runes++;
                return runes;
            }
            int normal = Count(1), slice = Count(ServerOptions.SliceRuneDropRate);
            Assert.That(normal, Is.InRange(400, 600), "2,5% de 20000");
            Assert.That(slice, Is.InRange(2200, 2800), "12,5% de 20000");
        }
    }
}
