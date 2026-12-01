#nullable enable
// Story: production/epics/persistencia/story-003-falha-e-pendentes.md (ADR-0011, Decisões 7 e 9)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kezor.Core.Server.Persistence;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class PersistenceFailureTests
    {
        private sealed class Sink : IPersistenceReplySink
        {
            public readonly List<SaveResult> Saves = new List<SaveResult>();
            public readonly List<LoadResult> Loads = new List<LoadResult>();
            public void Deliver(int channel, SaveResult result) => Saves.Add(result);
            public void Deliver(int channel, LoadResult result) => Loads.Add(result);
        }

        /// <summary>Banco que falha com erro passageiro nas próximas N unidades de trabalho e depois aceita.</summary>
        private sealed class FlakyRepo : IRepositorySet
        {
            public readonly InMemoryRepositorySet Inner = new InMemoryRepositorySet();
            public int FailNext;
            public int Attempts;
            public IUnitOfWork Begin()
            {
                Attempts++;
                if (FailNext > 0) { FailNext--; throw new TransientPersistenceException("banco ocupado"); }
                return Inner.Begin();
            }
            public string? LoadCharacter(string name) => Inner.LoadCharacter(name);
            public IReadOnlyList<CharacterIndex> LoadCharacterList(string account) => Inner.LoadCharacterList(account);
            public string? LoadAccount(string name) => Inner.LoadAccount(name);
            public IReadOnlyList<string> LoadAllGuilds() => Inner.LoadAllGuilds();
            public string? LoadRanking() => Inner.LoadRanking();
            public string? LoadRealmState(string key) => Inner.LoadRealmState(key);
            public void Backup(string targetFile) => Inner.Backup(targetFile);
        }

        private static CharacterItem Hero(string name, long v) =>
            new CharacterItem(new CharacterSnapshot(name, $"{{\"name\":\"{name}\",\"v\":{v}}}", v), new CharacterIndex(name, "conta", 2, 30, 1, "look"));
        private static SaveBatch Batch(string owner, int session, params SnapshotItem[] items) => new SaveBatch(owner, items, 1, session);

        private DateTime _now = new DateTime(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc);
        private PersistenceOptions Options(IPendingStore? store = null) =>
            new PersistenceOptions { Now = () => _now, PendingStore = store, GiveUpAfter = TimeSpan.FromMinutes(5) };

        [Test]
        public void RetryDelayDoublesUpToThirtySeconds()
        {
            var o = new PersistenceOptions();
            var seconds = Enumerable.Range(1, 7).Select(a => o.RetryDelay(a).TotalSeconds).ToArray();
            CollectionAssert.AreEqual(new double[] { 1, 2, 4, 8, 16, 30, 30 }, seconds);
        }

        [Test]
        public void FailsTwiceThenWritesOnceWithGrowingWait()
        {
            var db = new FlakyRepo { FailNext = 2 };
            var sink = new Sink();
            var w = new PersistenceWriter(db, sink, Options());
            w.Enqueue(Batch("Ana", 7, Hero("Ana", 1)));
            w.Pump();                                            // 1ª falha
            Assert.AreEqual(1, db.Attempts);
            w.Pump();                                            // dentro da espera de 1 s: nem tenta
            Assert.AreEqual(1, db.Attempts);
            _now += TimeSpan.FromSeconds(1);
            w.Pump();                                            // 2ª falha; agora espera 2 s
            Assert.AreEqual(2, db.Attempts);
            _now += TimeSpan.FromSeconds(1.5);
            w.Pump();
            Assert.AreEqual(2, db.Attempts, "a 2ª espera é de 2 s");
            _now += TimeSpan.FromSeconds(0.5);
            Assert.AreEqual(1, w.Pump());
            Assert.AreEqual(3, db.Attempts);
            Assert.AreEqual(1, db.Inner.Commits, "gravado uma vez");
            Assert.IsTrue(sink.Saves.Single().Ok);
            Assert.AreEqual(0, w.Pending);
        }

        [Test]
        public void AWaitingBatchDoesNotHoldOtherKeysButHoldsItsOwn()
        {
            var db = new FlakyRepo { FailNext = 1 };
            var sink = new Sink();
            var w = new PersistenceWriter(db, sink, Options());
            w.Enqueue(Batch("Ana", 1, Hero("Ana", 1)));          // falha e fica esperando
            w.Pump();
            w.Enqueue(Batch("Bia", 2, Hero("Bia", 1)));          // outra chave: grava já
            w.Enqueue(Batch("Ana", 1, Hero("Ana", 2), Hero("Caio", 1)));  // mesma chave Ana: espera atrás do @1
            w.Pump();
            Assert.IsNotNull(db.Inner.LoadCharacter("bia"));
            Assert.IsNull(db.Inner.LoadCharacter("caio"), "o lote com Ana espera o @1, mesmo levando outra chave");
            Assert.AreEqual(2, w.Pending);
            _now += TimeSpan.FromSeconds(1);
            w.Pump();
            Assert.AreEqual(0, w.Pending);
            StringAssert.Contains("\"v\":2", db.Inner.LoadCharacter("ana"), "a ordem por chave foi mantida");
        }

        [Test]
        public void APermanentErrorDoesNotHoldOtherKeys()
        {
            var db = new InMemoryRepositorySet { FailOnItem = 1 };   // permanente no 1º lote
            var sink = new Sink();
            var store = new InMemoryPendingStore();
            var w = new PersistenceWriter(db, sink, Options(store));
            w.Enqueue(Batch("Ana", 1, Hero("Ana", 1)));
            w.Enqueue(Batch("Bia", 2, Hero("Bia", 1)));
            w.Pump();
            Assert.IsFalse(sink.Saves[0].Ok);
            Assert.IsTrue(sink.Saves[1].Ok);
            Assert.AreEqual(1, store.Failed.Count, "o permanente vai para pending/failed/ para análise");
            Assert.IsEmpty(store.List(), "e nunca é importado");
        }

        [Test]
        public void PastTheDeadlineTheBatchIsParkedAndOnlyItsOwnerIsWarned()
        {
            var db = new InMemoryRepositorySet();
            var sink = new Sink();
            var store = new InMemoryPendingStore();
            var w = new PersistenceWriter(db, sink, Options(store));
            w.Enqueue(Batch("Bia", 2, Hero("Bia", 1)));
            w.Pump();                                            // Bia gravada antes da queda
            db.Offline = true;
            w.Enqueue(Batch("Ana", 7, Hero("Ana", 3)));
            for (int i = 0; i < 40 && w.Pending > 0; i++) { w.Pump(); _now += TimeSpan.FromSeconds(30); }
            Assert.AreEqual(0, w.Pending, "venceu o prazo: saiu da fila");
            var warned = sink.Saves.Where(s => !s.Ok).ToList();
            Assert.AreEqual(1, warned.Count);
            Assert.AreEqual("Ana", warned[0].Owner);
            Assert.AreEqual(7, warned[0].ReplySession, "o aviso vai só para a sessão da Ana");
            Assert.AreEqual(PersistenceWriter.GaveUpMessage, warned[0].Error);
            Assert.AreEqual(1, store.List().Count);

            // Sair e entrar de novo com o banco ainda fora: lê o que ficou guardado, não um herói velho
            w.RequestLoad(new LoadRequest("char:ana", 1, 8));
            w.Pump();
            StringAssert.Contains("\"v\":3", sink.Loads.Single().Json);
        }

        [Test]
        public void ParkedBatchIsImportedOnTheNextBootAndRemoved()
        {
            var db = new InMemoryRepositorySet { Offline = true };
            var store = new InMemoryPendingStore();
            var w = new PersistenceWriter(db, new Sink(), Options(store));
            w.Enqueue(Batch("Ana", 7, Hero("Ana", 3)));
            for (int i = 0; i < 40 && w.Pending > 0; i++) { w.Pump(); _now += TimeSpan.FromSeconds(30); }
            Assert.AreEqual(1, store.List().Count);

            // próximo boot: banco de volta, gravador novo, importa antes de abrir as portas
            db.Offline = false;
            var boot = new PersistenceWriter(db, new Sink(), Options(store));
            Assert.IsTrue(boot.ImportPending());
            StringAssert.Contains("\"v\":3", db.LoadCharacter("ana"));
            Assert.IsEmpty(store.List(), "importado e apagado");
        }

        [Test]
        public void ImportWithTheDatabaseStillDownKeepsTheFiles()
        {
            var db = new InMemoryRepositorySet();
            var store = new InMemoryPendingStore();
            store.Park(Batch("Ana", 7, Hero("Ana", 3)), "teste", permanent: false);
            db.Offline = true;
            var boot = new PersistenceWriter(db, new Sink(), Options(store));
            Assert.IsFalse(boot.ImportPending());
            Assert.AreEqual(1, store.List().Count);
        }

        [Test]
        public void AnOlderParkedSnapshotIsDiscarded()
        {
            var db = new InMemoryRepositorySet();
            var store = new InMemoryPendingStore();
            var w = new PersistenceWriter(db, new Sink(), Options(store));
            db.Offline = true;
            w.Enqueue(Batch("Ana", 7, Hero("Ana", 3), Hero("Bia", 3)));   // troca entre as duas: vai para pending/
            for (int i = 0; i < 40 && w.Pending > 0; i++) { w.Pump(); _now += TimeSpan.FromSeconds(30); }
            db.Offline = false;
            w.Enqueue(Batch("Ana", 7, Hero("Ana", 4)));                   // o banco voltou: Ana @4 grava
            w.Pump();
            var left = store.List().Single();
            Assert.AreEqual("char:bia", left.Batch.Items.Single().Key, "Ana @3 saiu do pendente (ficou velho); Bia @3 continua");

            // dois pendentes da mesma chave: entram em ordem de versão e o mais novo fica
            var store2 = new InMemoryPendingStore();
            store2.Park(Batch("Caio", 1, Hero("Caio", 9)), "t", false);
            store2.Park(Batch("Caio", 1, Hero("Caio", 8)), "t", false);
            var db2 = new InMemoryRepositorySet();
            Assert.IsTrue(new PersistenceWriter(db2, new Sink(), Options(store2)).ImportPending());
            StringAssert.Contains("\"v\":9", db2.LoadCharacter("caio"));
        }

        [Test]
        public void BackupWaitsForTheBatchesBeforeIt()
        {
            var db = new FlakyRepo { FailNext = 1 };
            var w = new PersistenceWriter(db, new Sink(), Options());
            w.Enqueue(Batch("Ana", 1, Hero("Ana", 1)));
            w.Pump();                                                      // Ana esperando
            w.Enqueue(Batch("servidor", 0, new BackupItem("bkp.db")));
            w.Pump();
            Assert.AreEqual(2, w.Pending, "o backup não passa na frente de quem está esperando");
            _now += TimeSpan.FromSeconds(1);
            w.Pump();
            Assert.AreEqual(0, w.Pending);
        }

        [Test]
        public void PendingFilesRoundTripAndLiveInFailedWhenPermanent()
        {
            var dir = Path.Combine(Path.GetTempPath(), "kz_pending_" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new PendingFileStore(dir);
                var acct = new AccountItem(new AccountSnapshot("Alex", "{\"a\":1}", 4),
                    new AccountIndex("h$1", new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero)));
                var batch = new SaveBatch("Ana", new SnapshotItem[]
                {
                    Hero("Ana", 3), acct, new GuildItem(new GuildSnapshot("Lume", "{\"g\":\"x\\\"y\"}", 2)),
                    new RankingItem("{}", 5), new RealmStateItem("cerco", "{\"c\":1}", 6), new DeleteItem("char:velho", 7), new BackupItem("b.db"),
                }, 3, 9);
                store.Park(batch, "banco fora", permanent: false);
                store.Park(batch, "nome em uso", permanent: true);
                Assert.AreEqual(1, Directory.GetFiles(dir, "*.json").Length);
                Assert.AreEqual(1, Directory.GetFiles(Path.Combine(dir, "failed"), "*.json").Length);

                var back = new PendingFileStore(dir).List().Single().Batch;
                Assert.AreEqual("Ana", back.Owner); Assert.AreEqual(3, back.ReplyChannel); Assert.AreEqual(9, back.ReplySession);
                Assert.AreEqual(6, back.Items.Length, "o backup não é guardado");
                Assert.AreEqual(Hero("Ana", 3), back.Items[0]);
                Assert.AreEqual(acct, back.Items[1]);
                Assert.AreEqual(batch.Items[2], back.Items[2]);
                CollectionAssert.AreEqual(batch.Items.Take(6).Select(i => (i.Key, i.Version)), back.Items.Select(i => (i.Key, i.Version)));

                var entry = store.List().Single();
                store.Remove(entry);
                Assert.IsEmpty(store.List());
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }
    }
}
