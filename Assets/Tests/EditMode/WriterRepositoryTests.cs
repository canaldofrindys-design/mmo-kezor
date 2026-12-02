// Story: production/epics/persistencia/story-007-gameserver-usa-o-gravador.md (AC-1: o GameServer lê e grava pelo gravador)
// e story-008-desligamento-e-backup.md (AC-1: o que o banco não gravou no prazo do desligamento vai para pending/). ADR-0011.
#nullable enable
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Kezor.Core;
using Kezor.Core.Server;
using Kezor.Core.Server.Persistence;
using Kezor.Core.Server.Realm;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class WriterRepositoryTests
    {
        private const string Pass = "segredo123";

        /// <summary>Banco em memória que anota a thread de cada chamada (leitura, unidade de trabalho e cada gravação).</summary>
        private sealed class ThreadRecordingSet : IRepositorySet
        {
            public readonly InMemoryRepositorySet Inner = new InMemoryRepositorySet();
            public readonly ConcurrentBag<int> Threads = new ConcurrentBag<int>();
            public int Calls => Threads.Count;
            /// <summary>Gancho: cada commit espera isto (banco lento).</summary>
            public int CommitDelayMs;
            /// <summary>Transações confirmadas (um lote = uma).</summary>
            public int Commits;
            private void Mark() => Threads.Add(Thread.CurrentThread.ManagedThreadId);

            public IUnitOfWork Begin() { Mark(); return new Uow(this, Inner.Begin()); }
            public string? LoadCharacter(string name) { Mark(); return Inner.LoadCharacter(name); }
            public IReadOnlyList<CharacterIndex> LoadCharacterList(string account) { Mark(); return Inner.LoadCharacterList(account); }
            public string? LoadAccount(string name) { Mark(); return Inner.LoadAccount(name); }
            public IReadOnlyList<string> LoadAllGuilds() { Mark(); return Inner.LoadAllGuilds(); }
            public string? LoadRanking() { Mark(); return Inner.LoadRanking(); }
            public string? LoadRealmState(string key) { Mark(); return Inner.LoadRealmState(key); }
            public void Backup(string targetFile) { Mark(); Inner.Backup(targetFile); }

            private sealed class Uow : IUnitOfWork
            {
                private readonly ThreadRecordingSet _o; private readonly IUnitOfWork _u;
                public Uow(ThreadRecordingSet o, IUnitOfWork u) { _o = o; _u = u; }
                public void Upsert(AccountItem a) { _o.Mark(); _u.Upsert(a); }
                public void Upsert(CharacterItem c) { _o.Mark(); _u.Upsert(c); }
                public void Insert(CharacterItem c) { _o.Mark(); _u.Insert(c); }
                public void Insert(AccountItem a) { _o.Mark(); _u.Insert(a); }
                public void Upsert(GuildItem g) { _o.Mark(); _u.Upsert(g); }
                public void Upsert(RankingItem r) { _o.Mark(); _u.Upsert(r); }
                public void Upsert(RealmStateItem s) { _o.Mark(); _u.Upsert(s); }
                public void Delete(DeleteItem d) { _o.Mark(); _u.Delete(d); }
                public void Commit() { _o.Mark(); _o.Commits++; if (_o.CommitDelayMs > 0) Thread.Sleep(_o.CommitDelayMs); _u.Commit(); }
                public void Dispose() => _u.Dispose();
            }
        }

        private sealed class NullSink : IPersistenceReplySink
        {
            public readonly ConcurrentQueue<SaveResult> Saves = new ConcurrentQueue<SaveResult>();
            public void Deliver(int channel, SaveResult result) => Saves.Enqueue(result);
            public void Deliver(int channel, LoadResult result) { }
        }

        private static ServerOptions Options() =>
            new ServerOptions { RequireAccounts = true, PasswordIterations = 1000, EventFirstDelay = 99999, AutosaveSeconds = 0, Channel = 1 };

        /// <summary>Um canal com Realm, os dois em cima do <see cref="WriterRepository"/>.</summary>
        private sealed class OneChannel
        {
            public readonly GameServer W;
            public readonly Realm Realm;
            public OneChannel(WriterRepository repo)
            {
                W = new GameServer(new SystemRandom(1), repo, Options(), repo);
                Realm = new RealmBuilder().AddWorld(W).Build();
                W.AttachRealm(Realm);
            }

            public string Ask(int session, string line)
            {
                var r = W.Handle(session, line);
                if (!ReferenceEquals(r, GameServer.Deferred)) return r;
                var sw = Stopwatch.StartNew();
                while (sw.ElapsedMilliseconds < 5000)
                {
                    Realm.Pump(); W.Tick(0f);
                    var o = W.DrainOutbox(session);
                    if (o != null) foreach (var l in o) if (!l.StartsWith("@")) return l;
                    Thread.Sleep(1);
                }
                Assert.Fail("sem resposta para " + line); return "";
            }
        }

        [Test]
        public void CastleState_IsSavedAndReadThroughTheWriter()
        {
            // Arrange: cerco story 001 (realm:cerco pelo gravador, ADR-0011)
            var db = new ThreadRecordingSet();
            var writer = new PersistenceWriter(db, new NullSink());
            writer.Start(idleMs: 1);
            var repo = new WriterRepository(writer);
            try
            {
                // Act: duas gravações e a leitura logo em seguida
                repo.SaveRealmState(CastleState.Key, MiniJson.Write(new CastleState { Owner = "Lobos", GateHp = 3 }.ToJson(), pretty: false));
                repo.SaveRealmState(CastleState.Key, MiniJson.Write(new CastleState { Owner = "Corvos", GateHp = 3 }.ToJson(), pretty: false));
                var json = repo.LoadRealmState(CastleState.Key);

                // Assert: a última vence, e fica no banco depois de esvaziar a fila
                var c = CastleState.FromJson((IDictionary<string, object?>)MiniJson.Read(json!)!);
                Assert.AreEqual("Corvos", c.Owner);
                Assert.AreEqual(3, c.GateHp);
                Assert.IsTrue(writer.DrainAndStop(TimeSpan.FromSeconds(5)));
                StringAssert.Contains("Corvos", db.Inner.LoadRealmState("cerco"));
            }
            finally { writer.DrainAndStop(TimeSpan.FromSeconds(1)); }
        }

        [Test]
        public void RegisterCreatePlaySaveAndDelete_TouchTheDatabaseOnlyFromTheWriterThread()
        {
            // Arrange: gravador na thread própria, como no servidor dedicado
            var db = new ThreadRecordingSet();
            var writer = new PersistenceWriter(db, new NullSink());
            writer.Start(idleMs: 1);
            int writerThread = -1;
            writer.RunNow(_ => writerThread = Thread.CurrentThread.ManagedThreadId);
            var t = new OneChannel(new WriterRepository(writer));
            try
            {
                // Act: o caminho inteiro de um jogador
                StringAssert.StartsWith("OK", t.Ask(1, $"REGISTER alex {Pass}"));
                StringAssert.StartsWith("OK criado", t.Ask(1, "CREATE Ana GUA"));
                StringAssert.StartsWith("OK criado", t.Ask(1, "CREATE Bia ARC"));
                StringAssert.Contains("Ana", t.Ask(1, "CHARS"));
                StringAssert.StartsWith("OK", t.Ask(1, "PLAY Ana"));
                t.W.GetCharacter(1)!.Gold = 4321;
                t.W.SaveAll();
                StringAssert.StartsWith("OK", t.Ask(1, "SELECT"));
                StringAssert.StartsWith("OK", t.Ask(1, "DELCHAR Bia Bia"));
                Assert.IsTrue(writer.DrainAndStop(TimeSpan.FromSeconds(5)));

                // Assert: o banco foi tocado, e só pela thread do gravador
                Assert.Greater(db.Calls, 0);
                CollectionAssert.AreEquivalent(new[] { writerThread }, db.Threads.Distinct().ToArray(), "só o gravador toca o banco");
                var ana = MiniJson.Read(db.Inner.LoadCharacter("ana")!) as IDictionary<string, object?>;
                Assert.AreEqual(4321L, Convert.ToInt64(ana!["gold"]));
                Assert.IsNull(db.Inner.LoadCharacter("bia"), "DELCHAR apagou pelo gravador");
            }
            finally { writer.DrainAndStop(TimeSpan.FromSeconds(1)); }
        }

        [Test]
        public void ReadRightAfterASaveStillInTheQueue_SeesTheNewestSnapshot()
        {
            // Arrange: banco lento; o save fica na fila enquanto o jogador volta a entrar
            var db = new ThreadRecordingSet { CommitDelayMs = 300 };
            var writer = new PersistenceWriter(db, new NullSink());
            writer.Start(idleMs: 1);
            var repo = new WriterRepository(writer);
            var t = new OneChannel(repo);
            try
            {
                StringAssert.StartsWith("OK", t.Ask(1, $"REGISTER alex {Pass}"));
                StringAssert.StartsWith("OK criado", t.Ask(1, "CREATE Ana GUA"));
                StringAssert.StartsWith("OK", t.Ask(1, "PLAY Ana"));

                // Act: muda o ouro, grava (vai para a fila) e lê logo em seguida
                t.W.GetCharacter(1)!.Gold = 999_999;
                t.W.SaveAll();
                var again = repo.Load("ana");

                // Assert: a leitura viu o lote pendente, não o banco velho
                Assert.AreEqual(999_999, again!.Gold);
            }
            finally { writer.DrainAndStop(TimeSpan.FromSeconds(5)); }
        }

        [Test]
        public void ShutdownWithADatabaseThatDoesNotAnswer_ParksWhatWasLeftInPending()
        {
            // Arrange: banco fora do ar; um herói gravado
            var db = new ThreadRecordingSet();
            db.Inner.Offline = true;
            var pending = new InMemoryPendingStore();
            var writer = new PersistenceWriter(db, new NullSink(), new PersistenceOptions { PendingStore = pending });
            writer.Start(idleMs: 1);
            var repo = new WriterRepository(writer);
            var c = new Kezor.Core.Characters.Character(1, "Ana", Kezor.Core.Characters.CharacterClass.Warden) { Gold = 77 };
            repo.Save(c);

            // Act: desligamento com prazo curto
            bool ok = writer.DrainAndStop(TimeSpan.FromMilliseconds(200));

            // Assert: não gravou, mas o lote está em pending/ para o próximo boot
            Assert.IsFalse(ok);
            Assert.AreEqual(0, writer.Pending);
            Assert.AreEqual(1, pending.List().Count);
            Assert.AreEqual("char:ana", pending.List()[0].Batch.Items[0].Key);
        }

        [Test]
        public void GuildsAndRanking_RoundTripThroughTheWriter()
        {
            // Arrange
            var db = new ThreadRecordingSet();
            var writer = new PersistenceWriter(db, new NullSink());
            var repo = new WriterRepository(writer);
            var g = new Guild { Name = "Cinzas" };
            g.Members["Ana"] = GuildRank.Leader;

            // Act
            repo.SaveGuild(g);
            repo.SaveRanking(new[] { new RankingEntry { Name = "Ana", Level = 50, Experience = 1234 } });
            writer.Pump();

            // Assert
            var guilds = repo.LoadAllGuilds().ToList();
            Assert.AreEqual(1, guilds.Count);
            Assert.AreEqual(GuildRank.Leader, guilds[0].Members["Ana"]);
            var rank = repo.LoadRanking().ToList();
            Assert.AreEqual(50, rank.Single().Level);
            repo.DeleteGuild("Cinzas");
            writer.Pump();
            Assert.AreEqual(0, repo.LoadAllGuilds().Count());
        }
    
        [Test]
        public void ReadOnAnIdleWriter_DoesNotWaitForTheIdleNap()
        {
            // Arrange: thread ociosa com cochilo longo (5 s). Antes, a leitura esperava o cochilo inteiro: com 30 logins no mesmo
            // tick, eram segundos de tick parado (medido com 100 bots, máx 2,9 s no 1º minuto).
            var db = new ThreadRecordingSet();
            var writer = new PersistenceWriter(db, new NullSink());
            writer.Start(idleMs: 5000);
            try
            {
                var repo = new WriterRepository(writer);
                Thread.Yield();
                var sw = Stopwatch.StartNew();

                // Act: três leituras seguidas, como no AUTH, CHARS e PLAY
                for (int i = 0; i < 3; i++) Assert.IsNull(repo.Load("Ninguem" + i));

                // Assert: acordou na hora (com folga larga para máquina lenta; antes eram ~15 s)
                Assert.Less(sw.ElapsedMilliseconds, 2500, "a leitura acorda a thread do gravador");
            }
            finally { writer.DrainAndStop(TimeSpan.FromSeconds(1)); }
        }
    
        [Test]
        public void GuildVault_GuildAndHeroGoInOneTransaction()
        {
            // Story: production/epics/guildas-compartilhadas/story-004-cofre-da-guilda.md (AC-3)
            var db = new ThreadRecordingSet();
            var writer = new PersistenceWriter(db, new NullSink());
            var repo = new WriterRepository(writer);
            var g = new Guild { Name = "Lobos", VaultGold = 5000 };
            g.Members["Ana"] = GuildRank.Leader;
            var ana = new Kezor.Core.Characters.Character(1, "Ana", Kezor.Core.Characters.CharacterClass.Warden) { Gold = 100 };

            repo.SaveGuildAndHero(g, repo.SnapshotHero(ana));
            writer.Pump();

            Assert.AreEqual(1, db.Commits, "um lote, uma transação");
            Assert.AreEqual(5000, repo.LoadAllGuilds().Single().VaultGold);
            Assert.AreEqual(100, repo.Load("Ana")!.Gold);
        }

        [Test]
        public void CastleUpgrade_GuildHeroAndCastleGoInOneTransaction()
        {
            // Story: production/epics/cerco-ao-castelo/story-006-melhorias.md (ouro do cofre, runas do herói e o nível novo juntos)
            var db = new ThreadRecordingSet();
            var writer = new PersistenceWriter(db, new NullSink());
            var repo = new WriterRepository(writer);
            var g = new Guild { Name = "Lobos", VaultGold = 4_000_000 };
            g.Members["Ana"] = GuildRank.Leader;
            var ana = new Kezor.Core.Characters.Character(1, "Ana", Kezor.Core.Characters.CharacterClass.Warden) { Gold = 100 };

            repo.SaveGuildHeroAndRealmState(g, repo.SnapshotHero(ana), CastleState.Key, MiniJson.Write(new CastleState { Owner = "Lobos", GateHp = 1 }.ToJson(), pretty: false));
            writer.Pump();

            Assert.AreEqual(1, db.Commits, "um lote, uma transação");
            Assert.AreEqual(4_000_000, repo.LoadAllGuilds().Single().VaultGold);
            StringAssert.Contains("\"gateHp\":1", db.Inner.LoadRealmState("cerco"));
        }
    }
}
