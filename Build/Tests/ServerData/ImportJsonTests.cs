// Story: production/epics/persistencia/story-006-importar-json-antigo.md (ADR-0011)
using System;
using System.IO;
using Kezor.Core;
using Kezor.Core.Server;
using Kezor.Server.Data;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class ImportJsonTests
    {
        private string _dir = "";

        [SetUp] public void SetUp() { _dir = Path.Combine(Path.GetTempPath(), "kezor-import-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(_dir); }

        [TearDown]
        public void TearDown()
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try { Directory.Delete(_dir, true); } catch { }
        }

        private SqlRepository Db() => SqlRepository.Open("sqlite:" + Path.Combine(_dir, "kezor.db"));

        private string JsonSaves(params string[] heroes)
        {
            var json = Path.Combine(_dir, "json");
            var gs = new GameServer(new SystemRandom(1), repo: new JsonFileRepository(json),
                                    options: new ServerOptions { EventFirstDelay = 99999, AutosaveSeconds = 0, PasswordIterations = 1000 });
            gs.Handle(1, "REGISTER antigo segredo1");
            foreach (var h in heroes) StringAssert.StartsWith("OK", gs.Handle(1, $"CREATE {h} GUA"));
            gs.Disconnect(1);
            return json;
        }

        [Test]
        public void ACorruptFileImportsNothingAndNamesTheFile()
        {
            var json = JsonSaves("Primeiro", "Segundo", "Terceiro");
            var bad = Path.Combine(json, "characters", "segundo.json");
            Assert.IsTrue(File.Exists(bad), "o save do herói está onde o teste espera");
            File.WriteAllText(bad, "{ \"name\": \"Segundo\", \"class\": ");   // cortado no meio
            var db = Db();
            var e = Assert.Throws<ImportFailedException>(() => db.ImportJson(json));
            Assert.AreEqual("characters/segundo.json", e!.FileName);
            StringAssert.Contains("segundo.json", e.Message);
            Assert.AreEqual(0, db.CountAccounts(), "nem a conta entrou");
            Assert.AreEqual(0, db.CountCharacters(), "nem os heróis bons entraram");
        }

        [Test]
        public void AnEmptyFolderImportsNothingWithoutError()
        {
            var empty = Path.Combine(_dir, "vazia");
            Directory.CreateDirectory(Path.Combine(empty, "accounts"));
            var db = Db();
            Assert.AreEqual((0, 0, 0), db.ImportJson(empty));
            Assert.AreEqual((0, 0, 0), db.ImportJson(Path.Combine(_dir, "nao-existe")));
        }

        [Test]
        public void AGoodFolderImportsEverythingInOneGo()
        {
            var json = JsonSaves("Primeiro", "Segundo", "Terceiro");
            var db = Db();
            var (na, nc, _) = db.ImportJson(json);
            Assert.AreEqual(1, na); Assert.AreEqual(3, nc);
            Assert.AreEqual(3, db.CountCharacters());
        }
    }
}
