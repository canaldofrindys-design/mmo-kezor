#nullable enable
// Story: production/epics/persistencia/story-005-sql-com-transacao.md (ADR-0011)
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Kezor.Core.Characters;
using Kezor.Core.Server;
using Kezor.Core.Server.Persistence;
using Kezor.Server.Data;
using Microsoft.Data.Sqlite;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>Transação, INSERT sem UPSERT e versão do esquema no SQLite. (O MySQL segue o mesmo código; teste com KEZOR_TEST_MYSQL.)</summary>
    public class SqlTransactionTests
    {
        private string _dir = "";
        private string DbFile => Path.Combine(_dir, "kezor.db");

        [SetUp]
        public void SetUp() { _dir = Path.Combine(Path.GetTempPath(), "kezor-sqltx-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(_dir); }

        [TearDown]
        public void TearDown() { SqliteConnection.ClearAllPools(); try { Directory.Delete(_dir, true); } catch { } }

        private SqlRepository Open() => SqlRepository.Open("sqlite:" + DbFile);

        private static CharacterItem Hero(string name, long v, string look = "") =>
            new CharacterItem(new CharacterSnapshot(name, $"{{\"name\":\"{name}\",\"v\":{v}}}", v), new CharacterIndex(name, "Conta", 4, 30 + (int)v, 1, look));

        [Test]
        public void NewDatabaseIsSchemaVersionTwoWithRealmStateAndAppearance()
        {
            var db = Open();
            Assert.AreEqual(2, db.SchemaVersion);
            IRepositorySet r = db;
            using (var u = r.Begin()) { u.Upsert(new RealmStateItem("siege:2026-W49", "{\"owner\":\"Lume\"}", 1)); u.Upsert(Hero("Ana", 1, "look-ana")); u.Commit(); }
            StringAssert.Contains("Lume", r.LoadRealmState("siege:2026-W49"));
            var list = r.LoadCharacterList("conta");
            Assert.AreEqual("look-ana", list.Single().Appearance, "a lista vem das colunas, com a aparência");
            Assert.AreEqual(31, list.Single().Level);
        }

        [Test]
        public void AnOldDatabaseWithoutSchemaVersionIsMigratedToTwo()
        {
            using (var c = new SqliteConnection("Data Source=" + DbFile))
            {
                c.Open();
                using var cmd = c.CreateCommand();
                cmd.CommandText = @"CREATE TABLE characters (name VARCHAR(16) NOT NULL PRIMARY KEY, account VARCHAR(16) NOT NULL, class INT NOT NULL,
                                    level INT NOT NULL, rebirths INT NOT NULL, updated VARCHAR(32) NOT NULL, data TEXT NOT NULL);
                                    INSERT INTO characters VALUES ('velho', 'conta', 0, 10, 0, '2026-01-01 00:00:00', '{""name"":""Velho""}');";
                cmd.ExecuteNonQuery();
            }
            SqliteConnection.ClearAllPools();
            var db = Open();
            Assert.AreEqual(2, db.SchemaVersion);
            var old = ((IRepositorySet)db).LoadCharacterList("conta").Single();
            Assert.AreEqual("velho", old.Name);
            Assert.AreEqual("", old.Appearance, "coluna nova com o padrão vazio");
            Assert.AreEqual(2, Open().SchemaVersion, "abrir de novo não migra outra vez");
        }

        [Test]
        public void ABatchIsOneTransactionAllOrNothing()
        {
            IRepositorySet r = Open();
            using (var u = r.Begin()) { u.Insert(Hero("Ana", 1)); u.Commit(); }
            var u2 = r.Begin();
            u2.Upsert(Hero("Bia", 1));
            Assert.Throws<SqliteException>(() => u2.Insert(Hero("Ana", 2)), "INSERT puro: nome repetido falha (sem UPSERT)");
            u2.Dispose();
            Assert.IsNull(r.LoadCharacter("bia"), "a Bia do mesmo lote foi desfeita");
            StringAssert.Contains("\"v\":1", r.LoadCharacter("ana"));

            using (var u3 = r.Begin()) { u3.Upsert(Hero("Bia", 2)); }                     // sem Commit
            Assert.IsNull(r.LoadCharacter("bia"));
            using (var u4 = r.Begin()) { u4.Upsert(Hero("Ana", 3)); u4.Delete(new DeleteItem("char:bia", 1)); u4.Commit(); }
            StringAssert.Contains("\"v\":3", r.LoadCharacter("ana"), "UPSERT atualiza");
        }

        [Test]
        public void ABusyDatabaseIsATransientError()
        {
            var db = Open();
            IRepositorySet r = db;
            using var holder = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = DbFile, DefaultTimeout = 1 }.ToString());
            holder.Open();
            using (var pragma = holder.CreateCommand()) { pragma.CommandText = "PRAGMA busy_timeout=0; BEGIN EXCLUSIVE;"; pragma.ExecuteNonQuery(); }
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Assert.Throws<TransientPersistenceException>(() => { using var u = r.Begin(); u.Upsert(Hero("Ana", 1)); u.Commit(); });
            Assert.Less(sw.Elapsed.TotalSeconds, 15, "espera no máximo o timeout do banco");
            using (var end = holder.CreateCommand()) { end.CommandText = "ROLLBACK"; end.ExecuteNonQuery(); }
        }

        [Test]
        public void TheWriterWorksOnTopOfSqlite()
        {
            var db = Open();
            var sink = new Sink();
            var w = new PersistenceWriter(db, sink);
            w.Enqueue(new SaveBatch("Ana", new SnapshotItem[] { Hero("Ana", 1), Hero("Bia", 1), new GuildItem(new GuildSnapshot("Lume", "{}", 1)), new RankingItem("{\"entries\":[]}", 1) }, 1, 1));
            w.Pump();
            Assert.IsTrue(sink.Last!.Ok, sink.Last.Error);
            IRepositorySet r = db;
            Assert.IsNotNull(r.LoadCharacter("bia"));
            Assert.AreEqual(1, r.LoadAllGuilds().Count);
            StringAssert.Contains("entries", r.LoadRanking());

            var bkp = Path.Combine(_dir, "bkp", "copia.db");
            r.Backup(bkp);
            Assert.IsTrue(File.Exists(bkp));
        }

        private sealed class Sink : IPersistenceReplySink
        {
            public SaveResult? Last;
            public void Deliver(int channel, SaveResult result) => Last = result;
            public void Deliver(int channel, LoadResult result) { }
        }
        [Test]
        public void SaveTogether_FailingAccountWrite_LeavesTheHeroUnsaved()
        {
            // Arrange (persistência 009 AC-1): herói gravado com 100 de ouro; a tabela de contas some para a segunda escrita falhar
            var db = Open();
            ICharacterRepository chars = db;
            var hero = new Character(1, "Heroi", CharacterClass.Arcanist) { Gold = 100, AccountName = "conta1" };
            chars.Save(hero);
            using (var c = new SqliteConnection("Data Source=" + DbFile))
            { c.Open(); using var cmd = c.CreateCommand(); cmd.CommandText = "DROP TABLE accounts"; cmd.ExecuteNonQuery(); }
            hero.Gold = 999;

            // Act
            Assert.Catch(() => db.SaveTogether(new List<Character> { hero }, new List<Account> { new Account { Name = "conta1" } }));

            // Assert: nada entrou, o herói continua com o ouro de antes
            Assert.AreEqual(100, chars.Load("Heroi")!.Gold);
        }

        [Test]
        public void SaveTogether_WritesHeroesAndAccounts()
        {
            var db = Open();
            var hero = new Character(1, "Heroi", CharacterClass.Arcanist) { Gold = 77, AccountName = "conta1" };
            var acc = new Account { Name = "conta1" }; acc.Vault.AddGold(55, out _);
            db.SaveTogether(new List<Character> { hero }, new List<Account> { acc });
            Assert.AreEqual(77, ((ICharacterRepository)db).Load("Heroi")!.Gold);
            Assert.AreEqual(55, ((IAccountRepository)db).Load("conta1")!.Vault.Gold);
        }
    }
}
