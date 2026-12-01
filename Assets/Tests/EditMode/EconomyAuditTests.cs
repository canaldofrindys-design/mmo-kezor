// Story: persistencia 009 (conservação com queda): a conferência que soma ouro e itens do banco. ADR-0011.
using System.Collections.Generic;
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.Server;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class EconomyAuditTests
    {
        private static (GameServer gs, InMemoryAccountRepository accounts, InMemoryCharacterRepository chars) Server()
        {
            var accounts = new InMemoryAccountRepository();
            var chars = new InMemoryCharacterRepository();
            var gs = new GameServer(new SystemRandom(3), chars, new ServerOptions { RequireAccounts = true, PasswordIterations = 1000, EventFirstDelay = 99999, AutosaveSeconds = 0 }, accounts);
            return (gs, accounts, chars);
        }

        private static EconomyAudit.Totals Audit(InMemoryAccountRepository accounts, InMemoryCharacterRepository chars, params string[] names) =>
            EconomyAudit.Of(names.Select(n => accounts.Load(n)!), chars.Load);

        [Test]
        public void Audit_SumsHeroGoldVaultGoldAndEveryItem()
        {
            var a = new Account { Name = "alex" };
            a.Vault.AddGold(500, out _);
            a.Vault.Items.TryAdd(new Item(ItemDatabase.HealthPotion) { Quantity = 7 }, out _);
            var c = new Character(1, "Alex", CharacterClass.Warden) { Gold = 120 };
            c.Inventory.TryAdd(new Item(ItemDatabase.HealthPotion) { Quantity = 3 }, out _);
            c.Inventory.TryAdd(new Item(ItemDatabase.ScaleArmor, 5), out _);
            a.Characters.Add("Alex");

            var t = EconomyAudit.Of(new[] { a }, n => n == "Alex" ? c : null);

            Assert.AreEqual(620, t.TotalGold);
            Assert.AreEqual(10, t.Items[ItemDatabase.HealthPotion.Id + "+0"]);
            Assert.AreEqual(1, t.Items[ItemDatabase.ScaleArmor.Id + "+5"]);
            Assert.AreEqual(1, t.Characters);
        }

        [Test]
        public void Fingerprint_ChangesWhenAnItemLevelChanges()
        {
            var a = new Account { Name = "alex" };
            a.Vault.Items.TryAdd(new Item(ItemDatabase.ScaleArmor, 5), out _);
            var b = new Account { Name = "alex" };
            b.Vault.Items.TryAdd(new Item(ItemDatabase.ScaleArmor, 6), out _);
            Assert.AreNotEqual(EconomyAudit.Of(new[] { a }, _ => null).Fingerprint, EconomyAudit.Of(new[] { b }, _ => null).Fingerprint);
        }

        [Test]
        public void VaultMovesAndGold_KeepTheTotalsAfterSaving()
        {
            // Arrange: herói ao lado da guardiã
            var (gs, accounts, chars) = Server();
            StringAssert.StartsWith("OK", gs.Handle(1, "REGISTER alex segredo123"));
            StringAssert.StartsWith("OK", gs.Handle(1, "CREATE Alex GUA"));
            StringAssert.StartsWith("OK", gs.Handle(1, "PLAY Alex"));
            var c = gs.GetCharacter(1)!;
            var npc = gs.Map.Npcs.Single(n => n.Role == "vault");
            c.X = npc.X - 1.5f; c.Z = npc.Z;
            gs.SaveAll();
            var before = Audit(accounts, chars, "alex");
            int pot = Enumerable.Range(0, Character.InventorySize).First(i => c.Inventory.Get(i)?.Def == ItemDatabase.HealthPotion);

            // Act: guarda e retira itens e ouro várias vezes
            StringAssert.StartsWith("OK", gs.Handle(1, "VAULT"));
            for (int i = 0; i < 5; i++)
            {
                StringAssert.StartsWith("OK", gs.Handle(1, $"VPUT {pot} 4"));
                StringAssert.StartsWith("OK", gs.Handle(1, "VGOLDIN 10"));
                StringAssert.StartsWith("OK", gs.Handle(1, "VTAKE 0 2"));
            }
            gs.SaveAll();

            // Assert: mudou onde as coisas estão, não quanto existe
            var after = Audit(accounts, chars, "alex");
            Assert.AreEqual(before.Fingerprint, after.Fingerprint, before.Describe() + " | " + after.Describe());
            Assert.AreEqual(50, after.VaultGold);
        }
    }
}
