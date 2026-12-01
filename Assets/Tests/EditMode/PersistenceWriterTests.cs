// Stories: production/epics/persistencia/story-001-contratos-e-memoria.md e story-002-gravador-versoes-coalescencia.md (ADR-0011)
// (story 003: o gravador ganhou espera entre repetições; estes testes usam relógio falso)
using System;
using System.Collections.Generic;
using System.Linq;
using Kezor.Core.Server.Persistence;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class PersistenceWriterTests
    {
        private sealed class Sink : IPersistenceReplySink
        {
            public readonly List<(int ch, SaveResult r)> Saves = new List<(int, SaveResult)>();
            public readonly List<(int ch, LoadResult r)> Loads = new List<(int, LoadResult)>();
            public void Deliver(int channel, SaveResult result) => Saves.Add((channel, result));
            public void Deliver(int channel, LoadResult result) => Loads.Add((channel, result));
        }

        private static CharacterItem Hero(string name, long v, string json = null!) =>
            new CharacterItem(new CharacterSnapshot(name, json ?? $"{{\"name\":\"{name}\",\"v\":{v}}}", v), new CharacterIndex(name, "conta", 0, 1, 0, ""));
        private static AccountItem Acct(string name, long v) =>
            new AccountItem(new AccountSnapshot(name, $"{{\"acct\":\"{name}\",\"v\":{v}}}", v), new AccountIndex("hash", DateTimeOffset.UnixEpoch, null));
        private static SaveBatch Batch(params SnapshotItem[] items) => new SaveBatch("teste", items, 1, 7);

        private InMemoryRepositorySet _db = null!;
        private Sink _sink = null!;
        private PersistenceWriter _w = null!;
        private DateTime _now = new DateTime(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc);   // relógio falso (espera da story 003)

        [SetUp]
        public void SetUp()
        {
            _db = new InMemoryRepositorySet(); _sink = new Sink();
            _w = new PersistenceWriter(_db, _sink, new PersistenceOptions { Now = () => _now });
        }

        [TearDown]
        public void TearDown() => _w.DrainAndStop(TimeSpan.FromSeconds(1));

        [Test]
        public void KeysFollowTheAdr()
        {
            Assert.AreEqual("char:ana", Hero("Ana", 1).Key);
            Assert.AreEqual("acct:alex", Acct("Alex", 1).Key);
            Assert.AreEqual("ranking", new RankingItem("{}", 3).Key);
            Assert.AreEqual("realm:cerco", new RealmStateItem("cerco", "{}", 1).Key);
        }

        [Test]
        public void ABatchIsAllOrNothing()
        {
            _db.FailOnItem = 2;
            _w.Enqueue(Batch(Hero("Ana", 1), Acct("Alex", 1)));
            _w.Pump();
            Assert.IsNull(_db.LoadCharacter("ana"), "o 1º item não ficou gravado");
            Assert.IsNull(_db.LoadAccount("alex"));
            Assert.IsFalse(_sink.Saves.Single().r.Ok, "erro permanente volta para o dono");
            Assert.AreEqual(0, _w.Pending);
        }

        [Test]
        public void AnOlderSnapshotNeverOverwritesANewerOne()
        {
            _w.Enqueue(Batch(Hero("Ana", 6)));
            _w.Pump();
            _w.Enqueue(Batch(Hero("Ana", 5)));
            _w.Pump();
            StringAssert.Contains("\"v\":6", _db.LoadCharacter("ana"));
            _w.Enqueue(Batch(Hero("Ana", 6, "{\"igual\":true}")));
            _w.Pump();
            StringAssert.Contains("\"v\":6", _db.LoadCharacter("ana"), "versão igual também é pulada");
            Assert.AreEqual(6, _w.WrittenVersion("char:ana"));
        }

        [Test]
        public void SameKeysCoalesceDifferentKeysDoNot()
        {
            _db.Offline = true;                                 // segura a fila
            _w.Enqueue(Batch(Hero("Ana", 1)));                  // fica na frente (tentado e falhou)
            _w.Pump();
            _w.Enqueue(Batch(Hero("Ana", 2)));
            _w.Enqueue(Batch(Hero("Ana", 3)));                  // substitui o @2
            _w.Enqueue(Batch(Hero("Ana", 4), Acct("Alex", 1))); // chaves diferentes: não junta
            _w.Pump();
            Assert.AreEqual(3, _w.Pending, "@1 (frente), @3 e {Ana@4, Alex@1}");
            _db.Offline = false;
            _now += TimeSpan.FromSeconds(1);                    // passou a espera da 1ª repetição
            _w.Pump();
            Assert.AreEqual(0, _w.Pending);
            StringAssert.Contains("\"v\":4", _db.LoadCharacter("ana"));
            Assert.AreEqual(3, _db.Commits, "@2 nunca foi gravado");
        }

        [Test]
        public void LoadReturnsThePendingSnapshot()
        {
            _w.Enqueue(Batch(Hero("Ana", 6)));
            _w.Pump();
            _db.Offline = true;
            _w.Enqueue(Batch(Hero("Ana", 7)));                  // não grava: banco fora
            _w.RequestLoad(new LoadRequest("char:ana", 2, 9));
            _w.Pump();
            var load = _sink.Loads.Single();
            Assert.AreEqual(2, load.ch);
            Assert.IsTrue(load.r.Ok);
            StringAssert.Contains("\"v\":7", load.r.Json, "o pendente, não o gravado");
            _w.RequestLoad(new LoadRequest("char:bia", 2, 9));
            _w.Pump();
            Assert.IsFalse(_sink.Loads.Last().r.Ok, "sem pendente e com o banco fora: erro, não um herói vazio");
        }

        [Test]
        public void LoadsFromTheDatabaseAndListsCharacters()
        {
            _w.Enqueue(Batch(Hero("Ana", 1), Hero("Bia", 1)));
            _w.Pump();
            _w.RequestLoad(new LoadRequest("char:ana", 1, 1));
            _w.RequestLoad(new LoadRequest("charlist:conta", 1, 1));
            _w.Pump();
            StringAssert.Contains("Ana", _sink.Loads[0].r.Json);
            CollectionAssert.AreEqual(new[] { "Ana", "Bia" }, _sink.Loads[1].r.List!.Select(i => i.Name).ToArray());
        }

        [Test]
        public void TransientFailureIsRetriedAndOtherOwnersAreNotTold()
        {
            _db.FailOnItem = 1; _db.FailTransient = true;
            _w.Enqueue(Batch(Hero("Ana", 1)));
            _w.Pump();
            Assert.AreEqual(1, _w.Pending);
            Assert.IsEmpty(_sink.Saves, "passageiro: o dono não recebe erro");
            _now += TimeSpan.FromSeconds(1);
            _w.Pump();
            Assert.AreEqual(0, _w.Pending);
            Assert.IsTrue(_sink.Saves.Single().r.Ok);
        }

        [Test]
        public void DeleteRemovesTheCharacterAndItsIndex()
        {
            _w.Enqueue(Batch(Hero("Ana", 1)));
            _w.Enqueue(Batch(new DeleteItem("char:ana", 2)));
            _w.Pump();
            Assert.IsNull(_db.LoadCharacter("ana"));
            Assert.IsEmpty(_db.LoadCharacterList("conta"));
        }

        [Test]
        public void ThreadModeWritesAndStopIsIdempotent()
        {
            _w.Start(idleMs: 1);
            for (int i = 1; i <= 50; i++) _w.Enqueue(Batch(Hero("Ana", i)));
            Assert.IsTrue(_w.DrainAndStop(TimeSpan.FromSeconds(5)));
            Assert.IsFalse(_w.IsRunning);
            Assert.IsTrue(_w.DrainAndStop(TimeSpan.FromSeconds(1)), "segunda chamada não quebra");
            StringAssert.Contains("\"v\":50", _db.LoadCharacter("ana"));
        }

        [Test]
        public void DrainAndStopReportsLeftovers()
        {
            _db.Offline = true;
            _w.Enqueue(Batch(Hero("Ana", 1)));
            Assert.IsFalse(_w.DrainAndStop(TimeSpan.FromMilliseconds(50)));
            Assert.AreEqual(1, _w.Pending);
        }
    }
}
