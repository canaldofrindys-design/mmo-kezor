#nullable enable
// Story: production/epics/persistencia/story-004-json-com-transacao.md (ADR-0011, Decisão 3)
using System;
using System.IO;
using System.Linq;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.Server;
using Kezor.Core.Server.Persistence;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class JsonRepositoryTests
    {
        private string _dir = "";
        private JsonFileRepository _repo = null!;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "kz_jsonrepo_" + Guid.NewGuid().ToString("N"));
            _repo = new JsonFileRepository(_dir);
        }

        [TearDown]
        public void TearDown() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

        private static CharacterItem Hero(string name, long v, string account = "conta") =>
            new CharacterItem(new CharacterSnapshot(name, $"{{\"name\":\"{name}\",\"account\":\"{account}\",\"class\":\"Ranger\",\"level\":7,\"v\":{v}}}", v),
                              new CharacterIndex(name, account, 2, 7, 0, ""));

        private string[] Leftovers() => Directory.GetFiles(_dir, "*.*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".tmp") || f.EndsWith(".bak")).ToArray();

        private void Commit(params Action<IUnitOfWork>[] ops)
        {
            using var u = ((IRepositorySet)_repo).Begin();
            foreach (var op in ops) op(u);
            u.Commit();
        }

        [Test]
        public void WritesGoToTmpAndOnlyCommitSwapsThem()
        {
            Commit(u => u.Upsert(Hero("Ana", 1)));
            StringAssert.Contains("\"v\":1", _repo.LoadCharacter("ana"));

            using (var u = ((IRepositorySet)_repo).Begin())
            {
                u.Upsert(Hero("Ana", 2));
                Assert.IsNotEmpty(Leftovers(), "a gravação foi para um .tmp");
                StringAssert.Contains("\"v\":1", _repo.LoadCharacter("ana"), "antes do Commit, o arquivo é o antigo");
            }                                                                // Dispose sem Commit
            StringAssert.Contains("\"v\":1", _repo.LoadCharacter("ana"));
            Assert.IsEmpty(Leftovers(), "sem .tmp depois do Dispose");
        }

        [Test]
        public void AFailedSwapRollsBackTheWholeBatch()
        {
            Commit(u => u.Upsert(Hero("Ana", 1)), u => u.Upsert(Hero("Bia", 1)));
            _repo.BeforeSwap = p => { if (p.EndsWith("bia.json")) throw new IOException("preso pelo antivírus"); };
            var u2 = ((IRepositorySet)_repo).Begin();
            u2.Upsert(Hero("Ana", 2));
            u2.Upsert(Hero("Bia", 2));
            var e = Assert.Throws<TransientPersistenceException>(() => u2.Commit());
            StringAssert.Contains("bia.json", e!.Message);
            u2.Dispose();
            StringAssert.Contains("\"v\":1", _repo.LoadCharacter("ana"), "a Ana já trocada voltou: tudo ou nada");
            StringAssert.Contains("\"v\":1", _repo.LoadCharacter("bia"));
            Assert.IsEmpty(Leftovers());
        }

        [Test]
        public void ALockedFileIsTriedThreeTimes()
        {
            int tries = 0;
            _repo.BeforeSwap = p => { if (++tries < 3) throw new IOException("preso"); };
            Commit(u => u.Upsert(Hero("Ana", 1)));
            Assert.AreEqual(3, tries, "na 3ª tentativa passou");

            tries = 0;
            _repo.BeforeSwap = p => { tries++; throw new IOException("preso"); };
            var u2 = ((IRepositorySet)_repo).Begin();
            u2.Upsert(Hero("Ana", 2));
            Assert.Throws<TransientPersistenceException>(() => u2.Commit());
            Assert.AreEqual(JsonFileRepository.SwapAttempts, tries);
            u2.Dispose();
        }

        [Test]
        public void InsertFailsWhenTheNameExistsAndDeleteRemoves()
        {
            Commit(u => u.Insert(Hero("Ana", 1)));
            var u2 = ((IRepositorySet)_repo).Begin();
            Assert.Throws<InvalidOperationException>(() => u2.Insert(Hero("Ana", 1)));
            u2.Dispose();
            Commit(u => u.Delete(new DeleteItem("char:ana", 2)));
            Assert.IsNull(_repo.LoadCharacter("ana"));
        }

        [Test]
        public void AllKindsRoundTripAndTheListComesFromTheFiles()
        {
            var acct = new AccountItem(new AccountSnapshot("Alex", "{\"name\":\"Alex\"}", 1), new AccountIndex("h", DateTimeOffset.UnixEpoch, null));
            Commit(u => u.Upsert(Hero("Ana", 1)), u => u.Upsert(Hero("Bia", 1)), u => u.Upsert(Hero("Caio", 1, "outra")), u => u.Upsert(acct),
                   u => u.Upsert(new GuildItem(new GuildSnapshot("Lume", "{\"name\":\"Lume\"}", 1))),
                   u => u.Upsert(new RankingItem("{\"top\":[]}", 1)), u => u.Upsert(new RealmStateItem("siege:2026-W49", "{\"a\":1}", 1)));
            IRepositorySet r = _repo;
            StringAssert.Contains("Alex", r.LoadAccount("alex"));
            StringAssert.Contains("Lume", r.LoadAllGuilds().Single());
            StringAssert.Contains("top", r.LoadRanking());
            StringAssert.Contains("\"a\":1", r.LoadRealmState("siege:2026-W49"));
            var list = r.LoadCharacterList("conta");
            CollectionAssert.AreEqual(new[] { "Ana", "Bia" }, list.Select(i => i.Name).ToArray());
            Assert.AreEqual(7, list[0].Level);
            Assert.AreEqual((int)CharacterClass.Warden, list[0].Class);

            var bkp = Path.Combine(_dir, "..", Path.GetFileName(_dir) + "_bkp");
            try
            {
                r.Backup(bkp);
                Assert.IsTrue(File.Exists(Path.Combine(bkp, "characters", "ana.json")));
                Assert.IsTrue(File.Exists(Path.Combine(bkp, "ranking.json")));
            }
            finally { if (Directory.Exists(bkp)) Directory.Delete(bkp, true); }
        }

        [Test]
        public void EveryItemFieldSurvivesSaveAndLoad()
        {
            var c = new Character(1, "Forjador", CharacterClass.Warden);
            var sword = Item.Restore(ItemDatabase.StormBlade, 11, 1, luck: true, skill: true, option: 5, AscendedOption.MaxHpPlus, durability: 0);
            var stack = Item.Restore(ItemDatabase.RuneOfDawn, 0, 7, false, false, 0, AscendedOption.None, ItemDatabase.RuneOfDawn.BaseDurability);
            for (int i = 0; i < c.Inventory.Capacity; i++) c.Inventory.Remove(i);
            Assert.IsTrue(c.Inventory.TryAdd(sword, out var s1));
            Assert.IsTrue(c.Inventory.TryAdd(stack, out var s2));
            var json = MiniJson.Write(SaveData.CharacterToJson(c, includeVault: false));
            Commit(u => u.Upsert(new CharacterItem(new CharacterSnapshot(c.Name, json, 1), new CharacterIndex(c.Name, "", 0, 1, 0, ""))));

            var back = SaveData.CharacterFromJson((System.Collections.Generic.IDictionary<string, object?>)MiniJson.Read(_repo.LoadCharacter("forjador")!)!, 2);
            var b1 = back.Inventory.Get(s1)!; var b2 = back.Inventory.Get(s2)!;
            Assert.AreEqual((sword.Def, sword.Level, sword.Luck, sword.Skill, sword.AdditionalOption, sword.Ascended, sword.Durability, sword.Quantity),
                            (b1.Def, b1.Level, b1.Luck, b1.Skill, b1.AdditionalOption, b1.Ascended, b1.Durability, b1.Quantity));
            Assert.AreEqual(0, b1.Durability, "durabilidade 0 continua 0");
            Assert.AreEqual(7, b2.Quantity, "item empilhado");
            Assert.AreEqual(stack.Def, b2.Def);
        }

        [Test]
        public void TheWriterWorksOnTopOfTheJsonRepository()
        {
            var sink = new NullSink();
            var w = new PersistenceWriter(_repo, sink);
            w.Enqueue(new SaveBatch("Ana", new SnapshotItem[] { Hero("Ana", 1), Hero("Bia", 1) }, 1, 1));
            w.Pump();
            Assert.IsNotNull(_repo.LoadCharacter("ana"));
            Assert.IsNotNull(_repo.LoadCharacter("bia"));
            Assert.IsEmpty(Leftovers());
        }

        private sealed class NullSink : IPersistenceReplySink
        {
            public void Deliver(int channel, SaveResult result) { }
            public void Deliver(int channel, LoadResult result) { }
        }
    }
}
