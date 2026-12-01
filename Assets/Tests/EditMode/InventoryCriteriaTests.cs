// Story: production/epics/inventario-e-bau/story-001-criterios-que-faltam-teste.md
// Critérios testáveis de design/gdd/inventory-and-vault.md §8. Só testes: se um falhar, é bug.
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
    public class InventoryCriteriaTests
    {
        private static GameServer NewServer() => new GameServer(new SystemRandom(11), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999 });

        private static ItemDefinition Sword(int maxDamage) => new ItemDefinition { Id = 97000 + maxDamage, Name = "Espada " + maxDamage, Kind = ItemKind.Sword, Slot = EquipSlot.RightHand, MinDamage = 1, MaxDamage = maxDamage, BaseDurability = 20 };

        [Test]
        public void TwoArmorsGoToSlotZeroAndTwo()
        {
            var inv = new Inventory(64, 8);
            Assert.IsTrue(inv.TryAdd(new Item(ItemDatabase.ScaleArmor), out var a)); Assert.AreEqual(0, a);
            Assert.IsTrue(inv.TryAdd(new Item(ItemDatabase.ScaleArmor), out var b)); Assert.AreEqual(2, b);
        }

        [Test]
        public void SwordSizeChangesAtFortyMaxDamage()
        {
            Assert.AreEqual((1, 3), ItemSize.Of(Sword(39)));
            Assert.AreEqual((1, 4), ItemSize.Of(Sword(40)));
        }

        [Test]
        public void WingsInColumnSixAreRefused()
        {
            var inv = new Inventory(64, 8);
            Assert.IsFalse(inv.Fits(ItemDatabase.AshWings, 6), "3 de largura a partir da coluna 6 passaria da 7");
            Assert.IsFalse(inv.Put(6, new Item(ItemDatabase.AshWings)));
            Assert.IsTrue(inv.Fits(ItemDatabase.AshWings, 5));
        }

        [Test]
        public void PotionsStackToFiftyThenOpenANewStack()
        {
            var inv = new Inventory(64, 8);
            inv.TryAdd(new Item(ItemDatabase.HealthPotion) { Quantity = 45 }, out var p);
            Assert.IsTrue(inv.TryAdd(new Item(ItemDatabase.HealthPotion) { Quantity = 5 }, out var p2));
            Assert.AreEqual(p, p2); Assert.AreEqual(50, inv.Get(p)!.Quantity);
            Assert.IsTrue(inv.TryAdd(new Item(ItemDatabase.HealthPotion), out var p3));
            Assert.AreNotEqual(p, p3); Assert.AreEqual(1, inv.Get(p3)!.Quantity);
        }

        [Test]
        public void PickWithAFullBagSaysSoAndLeavesTheItem()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Cheia GUA");
            var c = gs.GetCharacter(1)!;
            c.Inventory.Put(0, new Item(ItemDatabase.LeatherHelm));
            Assert.IsTrue(gs.Handle(1, "DROP 0").StartsWith("OK"));
            var one = new ItemDefinition { Id = 97900, Name = "Pedra", Kind = ItemKind.Material, MaxStack = 1 };
            foreach (var (slot, _) in c.Inventory.Items().ToList()) c.Inventory.Remove(slot);   // tira o que o herói nasce com
            for (int i = 0; i < 64; i++) Assert.IsTrue(c.Inventory.Put(i, new Item(one)), $"casa {i}");
            gs.Tick(0.2f);
            var view = new ClientState();
            foreach (var l in gs.DrainOutbox(1)!) view.Process(l);
            var drop = view.Entities.Values.Single(e => e.Kind == EntityKind.Drop);
            gs.Handle(1, $"PICK {drop.Id}");
            string all = "";
            for (int i = 0; i < 40; i++) { gs.Tick(0.05f); all += string.Join("\n", gs.DrainOutbox(1) ?? new System.Collections.Generic.List<string>()); }
            StringAssert.Contains("Inventário cheio.", all);
            Assert.AreEqual(1, gs.GroundItems.Count, "o item continua no chão");
        }

        // Story 004: pilha que não cabe inteira (recomendação aplicada, igual ao OpenMU: DroppedItem.TryFillPartialStackAsync)
        private static (GameServer gs, Character c, int stackSlot) FullBagWithPotions(int inStack)
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Cheia GUA");
            var c = gs.GetCharacter(1)!;
            foreach (var (slot, _) in c.Inventory.Items().ToList()) c.Inventory.Remove(slot);
            Assert.IsTrue(c.Inventory.Put(0, new Item(ItemDatabase.HealthPotion) { Quantity = 5 }));
            Assert.IsTrue(gs.Handle(1, "DROP 0").StartsWith("OK"), "5 poções no chão");
            var one = new ItemDefinition { Id = 97901, Name = "Pedra", Kind = ItemKind.Material, MaxStack = 1 };
            Assert.IsTrue(c.Inventory.Put(0, new Item(ItemDatabase.HealthPotion) { Quantity = inStack }));
            for (int i = 1; i < 64; i++) Assert.IsTrue(c.Inventory.Put(i, new Item(one)), $"casa {i}");
            return (gs, c, 0);
        }

        private static string PickTheDrop(GameServer gs)
        {
            gs.Tick(0.2f);
            var view = new ClientState();
            foreach (var l in gs.DrainOutbox(1)!) view.Process(l);
            var drop = view.Entities.Values.Single(e => e.Kind == EntityKind.Drop);
            gs.Handle(1, $"PICK {drop.Id}");
            string all = "";
            for (int i = 0; i < 40; i++) { gs.Tick(0.05f); all += string.Join("\n", gs.DrainOutbox(1) ?? new System.Collections.Generic.List<string>()); }
            return all;
        }

        [Test]
        public void APileThatDoesNotFitTopsUpTheStackAndTheRestStaysOnTheGround()
        {
            var (gs, c, slot) = FullBagWithPotions(48);
            var all = PickTheDrop(gs);
            Assert.AreEqual(50, c.Inventory.Get(slot)!.Quantity, "a pilha vira 50");
            Assert.AreEqual(1, gs.GroundItems.Count);
            Assert.AreEqual(3, gs.GroundItems.Values.Single().Item.Quantity, "3 ficam no chão");
            StringAssert.Contains("Obteve: 2x Poção Rubra", all, "a mensagem diz quanto pegou");
        }

        [Test]
        public void NoStackWithRoomChangesNothingAndSaysFull()
        {
            var (gs, c, slot) = FullBagWithPotions(50);
            var all = PickTheDrop(gs);
            Assert.AreEqual(50, c.Inventory.Get(slot)!.Quantity);
            Assert.AreEqual(5, gs.GroundItems.Values.Single().Item.Quantity);
            StringAssert.Contains("Inventário cheio.", all);
        }

        [Test]
        public void HelmSwapsWithGlovesButNotWithArmor()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Troca GUA");
            var c = gs.GetCharacter(1)!;
            foreach (var (slot, _) in c.Inventory.Items().ToList()) c.Inventory.Remove(slot);
            c.Inventory.Put(0, new Item(ItemDatabase.LeatherHelm));
            c.Inventory.Put(2, new Item(ItemDatabase.LeatherGloves));
            c.Inventory.Put(4, new Item(ItemDatabase.ScaleArmor));
            StringAssert.StartsWith("OK troca", gs.Handle(1, "IMOVE 0 2"));
            Assert.AreEqual(ItemDatabase.LeatherHelm, c.Inventory.Get(2)!.Def);
            Assert.AreEqual(ItemDatabase.LeatherGloves, c.Inventory.Get(0)!.Def);
            Assert.AreEqual("ERR não cabe aí", gs.Handle(1, "IMOVE 2 4"));
        }

        [Test]
        public void VaultOpensWithinSixPointFiveAndClosesAtSeven()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Perto GUA");
            var c = gs.GetCharacter(1)!;
            var ilsa = gs.Map.Npcs.Single(n => n.Role == "vault");
            c.X = ilsa.X - 6.6f; c.Z = ilsa.Z;
            StringAssert.StartsWith("ERR", gs.Handle(1, "VAULT"), "6,6 m: recusado");
            c.X = ilsa.X - 6.4f;
            StringAssert.StartsWith("OK", gs.Handle(1, "VAULT"), "6,4 m: abre");
            gs.DrainOutbox(1);
            c.X = ilsa.X - 7f;
            gs.Tick(0.2f);
            var view = new ClientState();
            view.Process("@VAULT 10");
            foreach (var l in gs.DrainOutbox(1)!) view.Process(l);
            Assert.IsFalse(view.VaultOpen, "7 m: fecha");
        }

        [Test]
        public void VaultGoldStopsAtTwoBillion()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Rico GUA");
            var c = gs.GetCharacter(1)!;
            var ilsa = gs.Map.Npcs.Single(n => n.Role == "vault");
            c.X = ilsa.X - 1.5f; c.Z = ilsa.Z;
            c.Vault.RestoreGold(1_999_999_000);
            c.Gold = 10_000;
            StringAssert.StartsWith("OK", gs.Handle(1, "VGOLDIN 1000"));
            Assert.AreEqual(Vault.MaxGold, c.Vault.Gold);
            StringAssert.StartsWith("ERR", gs.Handle(1, "VGOLDIN 1"));
            Assert.AreEqual(9_000, c.Gold, "o ouro recusado fica com o herói");
        }
    }
}
