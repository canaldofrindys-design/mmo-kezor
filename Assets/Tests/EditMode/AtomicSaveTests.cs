// Story: persistencia 009 AC-1 (sem o gravador): herói e conta do baú, e os dois lados de uma troca, gravados numa transação.
using System.Collections.Generic;
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.Server;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class AtomicSaveTests
    {
        private const string Pass = "segredo123";

        /// <summary>Banco falso que guarda heróis e contas e grava os dois juntos (como o SqlRepository).</summary>
        private sealed class AtomicRepo : ICharacterRepository, IAccountRepository, IAtomicSaver
        {
            private readonly InMemoryCharacterRepository _chars = new InMemoryCharacterRepository();
            private readonly InMemoryAccountRepository _accounts = new InMemoryAccountRepository();
            public readonly List<(string[] chars, string[] accounts)> Together = new List<(string[], string[])>();
            public int LooseCharSaves, LooseAccountSaves;
            public bool Counting;

            public Character? Load(string name) => _chars.Load(name);
            public void Save(Character c) { if (Counting) LooseCharSaves++; _chars.Save(c); }
            public void Delete(string name) => _chars.Delete(name);
            Account? IAccountRepository.Load(string name) => _accounts.Load(name);
            public void Save(Account a) { if (Counting) LooseAccountSaves++; _accounts.Save(a); }

            public void SaveTogether(IReadOnlyList<Character> characters, IReadOnlyList<Account> accounts)
            {
                if (Counting) Together.Add((characters.Select(c => c.Name).ToArray(), accounts.Select(a => a.Name).ToArray()));
                foreach (var c in characters) _chars.Save(c);
                foreach (var a in accounts) _accounts.Save(a);
            }
        }

        private static GameServer Server(AtomicRepo repo, IAccountRepository? accounts = null) =>
            new GameServer(new SystemRandom(3), repo,
                new ServerOptions { RequireAccounts = true, PasswordIterations = 1000, EventFirstDelay = 99999, AutosaveSeconds = 0 },
                accounts ?? repo);

        private static Character Enter(GameServer gs, int session, string account, string hero, string cls)
        {
            StringAssert.StartsWith("OK", gs.Handle(session, $"REGISTER {account} {Pass}"));
            StringAssert.StartsWith("OK criado", gs.Handle(session, $"CREATE {hero} {cls}"));
            StringAssert.StartsWith("OK", gs.Handle(session, $"PLAY {hero}"));
            return gs.GetCharacter(session)!;
        }

        [Test]
        public void HeroLeaving_SavesHeroAndAccountInOneTransaction()
        {
            // Arrange
            var repo = new AtomicRepo();
            var gs = Server(repo);
            Enter(gs, 1, "alex", "Ana", "GUA");
            repo.Counting = true;

            // Act
            gs.Disconnect(1);

            // Assert: uma gravação conjunta com o herói e a conta (o baú mora na conta), nenhuma solta
            Assert.AreEqual(1, repo.Together.Count);
            CollectionAssert.AreEqual(new[] { "Ana" }, repo.Together[0].chars);
            CollectionAssert.AreEqual(new[] { "alex" }, repo.Together[0].accounts);
            Assert.AreEqual(0, repo.LooseCharSaves + repo.LooseAccountSaves);
        }

        [Test]
        public void TradeConfirmed_SavesBothHeroesAndBothAccountsInOneTransaction()
        {
            // Arrange
            var repo = new AtomicRepo();
            var gs = Server(repo);
            var a = Enter(gs, 1, "alex", "Ana", "GUA");
            var b = Enter(gs, 2, "bia", "Beto", "GUA");
            a.X = 80; a.Z = 72; b.X = 81.5f; b.Z = 72;
            a.Inventory.TryAdd(new Item(ItemDatabase.ScaleArmor, 4), out var armor);
            StringAssert.StartsWith("OK", gs.Handle(1, "TRADE Beto"));
            StringAssert.StartsWith("OK", gs.Handle(2, "TRADE ACCEPT"));
            StringAssert.StartsWith("OK", gs.Handle(1, $"TRADE ADD {armor}"));
            gs.Handle(1, "TRADE LOCK"); gs.Handle(2, "TRADE LOCK");
            StringAssert.StartsWith("OK", gs.Handle(1, "TRADE CONFIRM"));
            repo.Counting = true;

            // Act
            StringAssert.StartsWith("OK", gs.Handle(2, "TRADE CONFIRM"));

            // Assert: o item sai de um lado e entra no outro na mesma transação
            Assert.AreEqual(1, repo.Together.Count);
            CollectionAssert.AreEquivalent(new[] { "Ana", "Beto" }, repo.Together[0].chars);
            CollectionAssert.AreEquivalent(new[] { "alex", "bia" }, repo.Together[0].accounts);
            Assert.AreEqual(0, repo.LooseCharSaves + repo.LooseAccountSaves);
        }

        [Test]
        public void AccountsInAnotherStore_FallsBackToSeparateSaves()
        {
            // Arrange: heróis num banco transacional, contas noutro (não dá para uma transação só)
            var repo = new AtomicRepo();
            var gs = Server(repo, new InMemoryAccountRepository());
            Enter(gs, 1, "alex", "Ana", "GUA");
            repo.Counting = true;

            // Act
            gs.Disconnect(1);

            // Assert
            Assert.AreEqual(0, repo.Together.Count);
            Assert.AreEqual(1, repo.LooseCharSaves);
        }
        [Test]
        public void TradeCancelled_SavesNothing()
        {
            // Arrange
            var repo = new AtomicRepo();
            var gs = Server(repo);
            var a = Enter(gs, 1, "alex", "Ana", "GUA");
            var b = Enter(gs, 2, "bia", "Beto", "GUA");
            a.X = 80; a.Z = 72; b.X = 81.5f; b.Z = 72;
            a.Inventory.TryAdd(new Item(ItemDatabase.ScaleArmor, 4), out var armor);
            StringAssert.StartsWith("OK", gs.Handle(1, "TRADE Beto"));
            StringAssert.StartsWith("OK", gs.Handle(2, "TRADE ACCEPT"));
            gs.Handle(1, $"TRADE ADD {armor}");
            gs.Handle(1, "TRADE LOCK"); gs.Handle(2, "TRADE LOCK");
            repo.Counting = true;

            // Act
            StringAssert.StartsWith("OK", gs.Handle(2, "TRADE CANCEL"));

            // Assert
            Assert.AreEqual(0, repo.Together.Count);
            Assert.AreEqual(0, repo.LooseCharSaves + repo.LooseAccountSaves);
        }
    }
}
