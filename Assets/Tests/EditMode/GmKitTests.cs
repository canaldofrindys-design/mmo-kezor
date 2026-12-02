// GM KIT (playtest do ritmo de abates, design/balance/ritmo-de-abates.md): distribui os pontos livres como o Build/Ritmo e
// equipa o melhor item de cada slot que cai até o nível + 10, refinado (+7 sem número), para medir o /ritmo num herói "da faixa".
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.Server;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class GmKitTests
    {
        const int Level = 140;
        const int DefaultRefine = 7;

        static (GameServer gs, Character c) HeroAt(int level, bool gm = true, string cls = "GUA")
        {
            var gs = new GameServer(new SystemRandom(3), options: new ServerOptions { AllowGm = gm, EventFirstDelay = 99999, AutosaveSeconds = 0 });
            StringAssert.StartsWith("OK", gs.Handle(1, $"CREATE Kit {cls}"));
            var c = gs.GetCharacter(1)!;
            if (gm) gs.Handle(1, $"GM LEVEL {level}");
            return (gs, c);
        }

        [Test]
        public void Kit_EveryClass_WieldsTheWeaponOfItsBand([Values("GUA", "ARC", "PAT", "LAM", "COM", "INV", "PUN")] string cls,
                                                             [Values(275, 350)] int level)
        {
            // Arrange: a arma da faixa do nível (a de maior nível de drop até o nível + 10) da classe
            var (gs, c) = HeroAt(level, cls: cls);
            var band = ItemDatabase.All.Where(d => d.IsWeapon && !d.Epic && d.Tier >= 4 && d.DropLevel <= level + 10 && (d.AllowedClasses & ClassDefinition.MaskOf(c.Class)) != 0)
                .OrderByDescending(d => d.DropLevel).First();

            // Act
            StringAssert.StartsWith("OK", gs.Handle(1, "GM KIT"));

            // Assert: os pontos pagam os requisitos da arma antes do resto
            Assert.AreEqual(band.Id, c.Equipment[EquipSlot.RightHand].Def.Id, $"{cls} {level} segura {band.Name}");
        }

        [Test]
        public void Kit_Bladeweaver_GetsSomeAgility_ToBeHitLessOften()
        {
            var (gs, c) = HeroAt(275, cls: "LAM");

            gs.Handle(1, "GM KIT");

            Assert.GreaterOrEqual(c.GetCombatStats().DefenseRate, 60, "a Lâmina não fica com taxa de defesa quase zero");
        }

        [Test]
        public void Kit_SpendsAllFreePoints_AndEquipsGearOfTheBandRefined()
        {
            // Arrange
            var (gs, c) = HeroAt(Level);
            int hpBefore = c.MaxHp;
            Assert.Greater(c.FreePoints, 0);

            // Act
            var r = gs.Handle(1, "GM KIT");

            // Assert
            StringAssert.StartsWith("OK", r);
            Assert.AreEqual(0, c.FreePoints, "todos os pontos distribuídos");
            Assert.IsTrue(c.Equipment.TryGetValue(EquipSlot.RightHand, out var weapon), "arma equipada");
            Assert.Greater(weapon!.Def.DropLevel, Level - 50, "arma da faixa, não a inicial");
            Assert.LessOrEqual(c.Equipment.Values.Max(i => i.Def.DropLevel), Level + 10);
            Assert.AreEqual(DefaultRefine, weapon.Level, "refino padrão");
            Assert.Greater(c.MaxHp, hpBefore * 2, "vida de herói da faixa");
            Assert.AreEqual(c.MaxHp, c.Hp, "sai de vida cheia");
            // leva a melhor poção de vida e de mana da loja que a faixa alcança (o kit inicial só tem as fracas)
            foreach (var t in new[] { PotionType.Health, PotionType.Mana })
            {
                var best = ItemDatabase.All.Where(d => d.Kind == ItemKind.Potion && d.Potion == t && d.ShopPrice > 0 && d.DropLevel <= Level + 10).OrderByDescending(d => d.PotionAmount).First();
                Assert.Greater(c.Inventory.Items().Where(e => e.item.Def == best).Sum(e => e.item.Quantity), 0, $"leva {best.Name}");
                Assert.AreEqual(best.Id, c.QuickSlots[t == PotionType.Health ? 0 : 1], $"{best.Name} no atalho");
            }
        }

        [Test]
        public void Kit_KeepsWhatWasEquippedInTheBackpack()
        {
            // Arrange
            var (gs, c) = HeroAt(Level);
            var oldWeapon = c.Equipment[EquipSlot.RightHand];

            // Act
            gs.Handle(1, "GM KIT 0");

            // Assert: o item inicial não some, vai para a mochila
            Assert.AreNotSame(oldWeapon, c.Equipment[EquipSlot.RightHand]);
            Assert.AreEqual(0, c.Equipment[EquipSlot.RightHand].Level, "GM KIT 0 = sem refino");
            Assert.IsTrue(c.Inventory.Items().Any(e => ReferenceEquals(e.item, oldWeapon)), "a arma antiga ficou na mochila");
        }

        [Test]
        public void Kit_WithoutGm_IsRefused()
        {
            var (gs, _) = HeroAt(1, gm: false);
            StringAssert.StartsWith("ERR", gs.Handle(1, "GM KIT"));
        }
    }
}
