using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.Server;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>Loja de compra de jogador (Direção 2.0, social-economy.md "Direção 2.0").</summary>
    public class BuyShopTests
    {
        private static (GameServer gs, Character buyer, Character seller) Town()
        {
            var gs = new GameServer(new SystemRandom(4), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999 });
            gs.Handle(1, "CREATE Compradora GUA"); gs.Handle(2, "CREATE Vendedor GUA");
            var b = gs.GetCharacter(1)!; var v = gs.GetCharacter(2)!;
            v.X = b.X + 1; v.Z = b.Z;
            b.Gold = 100_000;
            return (gs, b, v);
        }

        private static int Count(Character c, ItemDefinition d) => c.Inventory.Items().Where(x => x.item.Def == d).Sum(x => x.item.Quantity);

        [Test]
        public void SellerFillsPartOfAnOrderAndGoldMoves()
        {
            var (gs, b, v) = Town();
            var ore = ItemDatabase.BlackIronOre;
            v.Inventory.TryAdd(new Item(ore) { Quantity = 30 }, out int slot);
            StringAssert.StartsWith("OK", gs.Handle(1, $"BUYSHOP ADD {ore.Id} 20 100"));
            StringAssert.StartsWith("OK", gs.Handle(1, "BUYSHOP OPEN Compro minério"));
            StringAssert.StartsWith("ERR", gs.Handle(1, "MOVE 10 10"), "parada com a loja aberta");
            long vg = v.Gold;
            StringAssert.StartsWith("ERR", gs.Handle(2, $"BUYSHOP SELL Compradora {ore.Id} {slot} 5 90"), "preço diferente do anunciado");
            StringAssert.StartsWith("OK", gs.Handle(2, $"BUYSHOP SELL Compradora {ore.Id} {slot} 15 100"));
            Assert.AreEqual(15, Count(b, ore));
            Assert.AreEqual(15, Count(v, ore));
            Assert.AreEqual(100_000 - 1500, b.Gold);
            Assert.AreEqual(vg + 1500, v.Gold);
            StringAssert.Contains("só quer mais 5", gs.Handle(2, $"BUYSHOP SELL Compradora {ore.Id} {slot} 10 100"));
            StringAssert.StartsWith("OK", gs.Handle(2, $"BUYSHOP SELL Compradora {ore.Id} {slot} 5 100"));
            Assert.IsFalse(gs.BuyShopOfSession(1)!.Open, "pedidos completos: a loja fecha");
        }

        [Test]
        public void OrdersMustBeCoveredByGoldAndBoundItemsRefused()
        {
            var (gs, b, _) = Town();
            StringAssert.Contains("ouro", gs.Handle(1, $"BUYSHOP ADD {ItemDatabase.TannedHide.Id} 1000 1000"));
            StringAssert.StartsWith("ERR", gs.Handle(1, $"BUYSHOP ADD {ItemDatabase.LifeStone.Id} 1 10"), "item vinculado");
            StringAssert.StartsWith("ERR", gs.Handle(1, "BUYSHOP OPEN"), "sem pedidos");
        }

        [Test]
        public void CannotOpenOutsideTownOrWithSellShop()
        {
            var (gs, b, _) = Town();
            gs.Handle(1, $"BUYSHOP ADD {ItemDatabase.TannedHide.Id} 5 10");
            float x = b.X, z = b.Z;
            b.X = 5; b.Z = 5;
            StringAssert.Contains("vila", gs.Handle(1, "BUYSHOP OPEN"));
            b.X = x; b.Z = z;
            StringAssert.StartsWith("OK", gs.Handle(1, "BUYSHOP OPEN"));
            b.Inventory.TryAdd(new Item(ItemDatabase.HealthPotion), out int ps);
            gs.Handle(1, $"SHOP ADD {ps} 100");
            StringAssert.StartsWith("ERR", gs.Handle(1, "SHOP OPEN Venda"));
        }

        [Test]
        public void ShopClosesWhenBuyerGoldNoLongerCovers()
        {
            var (gs, b, v) = Town();
            gs.Handle(1, $"BUYSHOP ADD {ItemDatabase.TannedHide.Id} 10 1000");
            gs.Handle(1, "BUYSHOP OPEN");
            b.Gold = 5;
            gs.Tick(0.05f);
            Assert.IsFalse(gs.BuyShopOfSession(1)!.Open);
        }
    }
}
