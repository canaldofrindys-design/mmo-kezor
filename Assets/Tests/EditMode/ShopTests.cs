using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.Net;
using Kezor.Core.Server;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>Loja pessoal: abrir na vila, anunciar, comprar com validação (sem duplicar, preço trocado, mochila cheia, dono saiu).</summary>
    public class ShopTests
    {
        private static (GameServer gs, Character seller, Character buyer, int sword) Market()
        {
            var gs = new GameServer(new SystemRandom(5), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999 });
            gs.Handle(1, "CREATE Vendedor GUA");
            gs.Handle(2, "CREATE Freguesa GUA");
            var s = gs.GetCharacter(1)!; var b = gs.GetCharacter(2)!;
            s.X = MapDefinition.ValeCenter - 2; s.Z = MapDefinition.ValeCenter - 7; b.X = MapDefinition.ValeCenter - 0.5f; b.Z = MapDefinition.ValeCenter - 7;
            b.Gold = 1_000_000;
            s.Inventory.TryAdd(new Item(ItemDatabase.StormBlade, 7), out var sword);
            return (gs, s, b, sword);
        }

        private static int Count(Character c, ItemDefinition d) => Enumerable.Range(0, Character.InventorySize).Count(i => c.Inventory.Get(i)?.Def == d);

        [Test]
        public void OpenSellAndBuyOnce()
        {
            var (gs, s, b, sword) = Market();
            StringAssert.StartsWith("ERR", gs.Handle(1, "SHOP OPEN Vazia"));             // sem itens
            StringAssert.StartsWith("OK", gs.Handle(1, $"SHOP ADD {sword} 250000"));
            StringAssert.StartsWith("OK", gs.Handle(1, "SHOP OPEN Forja do Vendedor"));
            StringAssert.StartsWith("ERR", gs.Handle(1, "MOVE 70 70"));                  // parado enquanto vende
            gs.Tick(0.2f);
            var view = new ClientState();
            foreach (var l in gs.DrainOutbox(2)!) view.Process(l);
            Assert.AreEqual("Forja do Vendedor", view.Entities[s.Id].Shop, "a placa aparece para os outros");

            StringAssert.StartsWith("OK", gs.Handle(2, "SHOP VIEW Vendedor"));
            foreach (var l in gs.DrainOutbox(2)!) view.Process(l);
            Assert.AreEqual(250000, view.ShopListings.Single().price);
            Assert.AreEqual(ItemDatabase.StormBlade, view.ShopListings.Single().item.Def);

            long sg = s.Gold;
            StringAssert.StartsWith("OK", gs.Handle(2, $"SHOP BUY Vendedor {sword} 250000"));
            StringAssert.StartsWith("ERR", gs.Handle(2, $"SHOP BUY Vendedor {sword} 250000"));   // repetir não duplica
            Assert.AreEqual(1, Count(b, ItemDatabase.StormBlade));
            Assert.AreEqual(0, Count(s, ItemDatabase.StormBlade));
            Assert.AreEqual(750_000, b.Gold);
            Assert.AreEqual(sg + 250_000, s.Gold);
            Assert.IsFalse(gs.ShopOfSession(1)!.Open, "vendeu tudo: fechou");
        }

        [Test]
        public void RunePrice_ReadsFriendlyTextAndProtocol_InAFixedOrder()
        {
            Assert.IsTrue(RunePrice.TryParse("1 eclipse 2 aurora", out var a, out _));
            Assert.AreEqual("AURORA:2,ECLIPSE:1", a.ToProtocol());
            Assert.IsTrue(RunePrice.TryParse("AURORA:2,ECLIPSE:1", out var b, out _));
            Assert.AreEqual(a.ToProtocol(), b.ToProtocol());
            Assert.IsTrue(RunePrice.TryParse("3 vórtice", out var c, out _));
            Assert.AreEqual("VORTICE:3", c.ToProtocol());
            Assert.IsFalse(RunePrice.TryParse("2 ouro", out _, out _));
            Assert.IsFalse(RunePrice.TryParse($"{RunePrice.MaxPerKind + 1} vital", out _, out _));
        }

        [Test]
        public void ListingWithRunes_MovesGoldAndRunesAtOnce_AndRefusesWithoutTheRunes()
        {
            // Arrange: espada por 100 000 + 2 Auroras + 1 Eclipse
            var (gs, s, b, sword) = Market();
            StringAssert.StartsWith("OK", gs.Handle(1, $"SHOP ADD {sword} 100000 2 aurora 1 eclipse"));
            gs.Handle(1, "SHOP OPEN Troco por runas");
            var view = new ClientState();
            gs.Handle(2, "SHOP VIEW Vendedor");
            foreach (var l in gs.DrainOutbox(2)!) view.Process(l);
            Assert.AreEqual("AURORA:2,ECLIPSE:1", view.ShopRunes[sword], "a vitrine mostra as runas");
            Assert.AreEqual(ItemDatabase.StormBlade, view.ShopListings.Single().item.Def);

            // Act / Assert: sem runas não compra; preço sem as runas é recusado
            b.Inventory.TryAdd(new Item(ItemDatabase.RuneOfDawn), out _);
            StringAssert.Contains("faltam runas", gs.Handle(2, $"SHOP BUY Vendedor {sword} 100000 AURORA:2,ECLIPSE:1"));
            b.Inventory.TryAdd(new Item(ItemDatabase.RuneOfDawn), out _);
            b.Inventory.TryAdd(new Item(ItemDatabase.RuneOfEclipse), out _);
            StringAssert.Contains("preço mudou", gs.Handle(2, $"SHOP BUY Vendedor {sword} 100000"));
            long sg = s.Gold;
            StringAssert.StartsWith("OK", gs.Handle(2, $"SHOP BUY Vendedor {sword} 100000 AURORA:2,ECLIPSE:1"));

            Assert.AreEqual(1, Count(b, ItemDatabase.StormBlade));
            Assert.AreEqual(0, Count(b, ItemDatabase.RuneOfDawn) + Count(b, ItemDatabase.RuneOfEclipse));
            Assert.AreEqual(2, Count(s, ItemDatabase.RuneOfDawn));
            Assert.AreEqual(1, Count(s, ItemDatabase.RuneOfEclipse));
            Assert.AreEqual(900_000, b.Gold);
            Assert.AreEqual(sg + 100_000, s.Gold);
        }

        [Test]
        public void GoldOnline_SumsTheGoldOfEveryHeroOnline()
        {
            var (gs, s, b, _) = Market();
            s.Gold = 1_500; b.Gold = 2_500;
            var (heroes, gold) = gs.GoldOnline();
            Assert.AreEqual(2, heroes);
            Assert.AreEqual(4_000, gold);
        }

        [Test]
        public void ListedItemThatChangesIsUnlisted()
        {
            var (gs, s, b, sword) = Market();   // espada +7
            gs.Handle(1, $"SHOP ADD {sword} 250000");
            gs.Handle(1, "SHOP OPEN Bancada");
            var it = s.Inventory.Get(sword)!; it.Luck = !it.Luck;   // o item mudou no mesmo espaço (como uma runa que falha)
            StringAssert.StartsWith("ERR", gs.Handle(2, $"SHOP BUY Vendedor {sword} 250000"), "não paga pelo item que foi anunciado de outro jeito");
            Assert.AreEqual(1_000_000, b.Gold);
        }

        [Test]
        public void OpenShopCannotTrade()
        {
            var (gs, s, b, sword) = Market();
            gs.Handle(1, $"SHOP ADD {sword} 1000");
            gs.Handle(1, "SHOP OPEN Bancada");
            StringAssert.Contains("loja", gs.Handle(2, "TRADE Vendedor"), "quem está com a loja aberta não recebe pedido de troca");
            StringAssert.Contains("loja", gs.Handle(1, "TRADE Freguesa"), "nem faz pedido");
            gs.Handle(1, "SHOP CLOSE");
            StringAssert.StartsWith("OK", gs.Handle(2, "TRADE Vendedor"));
        }

        [Test]
        public void SellingValuableItemNeedsConfirmation()
        {
            var (gs, s, _, sword) = Market();   // espada +7 na vila
            long gold = s.Gold;
            StringAssert.StartsWith("ERR confirme", gs.Handle(1, $"SELL {sword}"));
            Assert.AreEqual(ItemDatabase.StormBlade, s.Inventory.Get(sword)?.Def, "sem confirmar, o item fica");
            StringAssert.StartsWith("OK", gs.Handle(1, $"SELL {sword} SIM"));
            Assert.Greater(s.Gold, gold);
            s.Inventory.TryAdd(new Item(ItemDatabase.StormBlade, 0), out var plain);
            StringAssert.StartsWith("OK", gs.Handle(1, $"SELL {plain}"), "item comum vende direto");
        }

        [Test]
        public void PriceChangeItemMovedAndFullBagAreRejected()
        {
            var (gs, s, b, sword) = Market();
            gs.Handle(1, $"SHOP ADD {sword} 1000");
            s.Inventory.TryAdd(new Item(ItemDatabase.WardenShield, 3), out var shield);
            gs.Handle(1, $"SHOP ADD {shield} 5000");
            gs.Handle(1, "SHOP OPEN Bancada");
            // o vendedor tira e põe de novo com preço maior: o comprador que viu 1000 não paga 900000
            gs.Handle(1, $"SHOP REMOVE {sword}");
            gs.Handle(1, $"SHOP ADD {sword} 900000");
            StringAssert.Contains("preço", gs.Handle(2, $"SHOP BUY Vendedor {sword} 1000"));
            Assert.AreEqual(1_000_000, b.Gold);

            // item saiu da mochila do vendedor (guardou no baú): anúncio cai, nada é duplicado
            var moved = s.Inventory.Remove(shield)!;
            s.Vault.Items.TryAdd(moved, out _);
            StringAssert.StartsWith("ERR", gs.Handle(2, $"SHOP BUY Vendedor {shield} 5000"));
            Assert.AreEqual(0, Count(b, ItemDatabase.WardenShield));

            // mochila do comprador cheia
            while (b.Inventory.TryAdd(new Item(ItemDatabase.LeatherHelm), out _)) { }
            StringAssert.Contains("cheia", gs.Handle(2, $"SHOP BUY Vendedor {sword} 900000"));
            Assert.AreEqual(1, Count(s, ItemDatabase.StormBlade));
        }

        [Test]
        public void ShopOnlyInTownAndClosesWhenOwnerLeaves()
        {
            var (gs, s, b, sword) = Market();
            gs.Handle(1, $"SHOP ADD {sword} 1000");
            s.X = 40; s.Z = 40;
            StringAssert.Contains("vila", gs.Handle(1, "SHOP OPEN Longe"));
            s.X = MapDefinition.ValeCenter - 2; s.Z = MapDefinition.ValeCenter - 7;
            gs.Handle(1, "SHOP OPEN Perto");
            b.X = MapDefinition.ValeCenter + 10;
            StringAssert.StartsWith("ERR", gs.Handle(2, "SHOP VIEW Vendedor"));          // comprador longe
            b.X = MapDefinition.ValeCenter - 0.5f;
            gs.Disconnect(1);
            gs.Tick(0.05f);
            StringAssert.StartsWith("ERR", gs.Handle(2, $"SHOP BUY Vendedor {sword} 1000"));
            Assert.AreEqual(1_000_000, b.Gold);
        }
    }
}
