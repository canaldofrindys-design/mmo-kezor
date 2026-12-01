// Story: production/epics/persistencia/story-007-gameserver-usa-o-gravador.md (parte 2, passo 1 do plano: snapshot e versão)
using System;
using System.Collections.Generic;
using System.Linq;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.Server;
using Kezor.Core.Server.Persistence;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class SnapshotFactoryTests
    {
        private sealed class Sink : IPersistenceReplySink
        {
            public readonly List<SaveResult> Saves = new List<SaveResult>();
            public void Deliver(int channel, SaveResult result) => Saves.Add(result);
            public void Deliver(int channel, LoadResult result) { }
        }

        private static Character Hero(long gold) => new Character(1, "Ana", CharacterClass.Warden) { Gold = gold, AccountName = "alex" };

        private static long GoldIn(string json) => SaveData.CharacterFromJson((IDictionary<string, object?>)MiniJson.Read(json)!, 1).Gold;

        [Test]
        public void HeroChangesAfterTheSnapshot_SnapshotKeepsTheOldState()
        {
            // Arrange
            var f = new SnapshotFactory(() => 100);
            var c = Hero(500);

            // Act
            var item = f.Of(c);
            c.Gold = 9_999;

            // Assert
            Assert.AreEqual(500, GoldIn(item.Snap.Json));
            Assert.AreEqual("char:ana", item.Key);
            Assert.AreEqual("alex", item.Index.Account);
            Assert.AreEqual((int)CharacterClass.Warden, item.Index.Class);
        }

        [Test]
        public void SameKey_VersionAlwaysGrows_EvenWithAClockThatGoesBack()
        {
            // Arrange: relógio parado e depois voltando
            long clock = 1_000;
            var f = new SnapshotFactory(() => clock);

            // Act
            long a = f.Next("char:ana");
            long b = f.Next("CHAR:ANA");   // mesma chave, outra caixa
            clock = 10;
            long c = f.Next("char:ana");
            long other = f.Next("acct:alex");

            // Assert
            Assert.AreEqual(1_000, a);
            Assert.Greater(b, a);
            Assert.Greater(c, b);
            Assert.AreEqual(10, other, "outra chave tem a sua própria sequência");
        }

        [Test]
        public void RestartedServer_StartsAboveWhatItWroteBefore()
        {
            // Arrange: o primeiro processo gravou com o relógio em 5 000; o segundo liga depois
            var before = new SnapshotFactory(() => 5_000).Of(Hero(1));
            var after = new SnapshotFactory(() => 6_000).Of(Hero(2));

            // Assert
            Assert.Greater(after.Version, before.Version);
        }

        [Test]
        public void OlderSnapshotQueuedLater_DoesNotOverwriteTheNewer()
        {
            // Arrange: dois snapshots do mesmo herói; o mais novo entra na fila antes (ex.: autosave atrasado)
            var f = new SnapshotFactory(() => 1);
            var c = Hero(100);
            var old = f.Batch("alex", new[] { c }, Array.Empty<Account>(), 1, 0);
            c.Gold = 200;
            var acc = new Account { Name = "alex", Created = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc) };
            var newer = f.Batch("alex", new[] { c }, new[] { acc }, 1, 0);
            var db = new InMemoryRepositorySet();
            var w = new PersistenceWriter(db, new Sink());

            // Act
            w.Enqueue(newer); w.Pump();
            w.Enqueue(old); w.Pump();

            // Assert: ficou o de 200, e a conta foi junto no mesmo lote
            Assert.AreEqual(200, GoldIn(((IRepositorySet)db).LoadCharacter("ana")!));
            Assert.IsNotNull(((IRepositorySet)db).LoadAccount("alex"));
            Assert.AreEqual(2, newer.Items.Length);
            Assert.IsInstanceOf<CharacterItem>(newer.Items[0]);
            Assert.IsInstanceOf<AccountItem>(newer.Items[1]);
        }

        [Test]
        public void AccountSnapshot_CarriesHashAndBan()
        {
            var f = new SnapshotFactory(() => 1);
            var a = new Account { Name = "alex", PasswordHash = "h", Created = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc), BannedUntil = Account.PermanentBan };
            var item = f.Of(a);
            Assert.AreEqual("acct:alex", item.Key);
            Assert.AreEqual("h", item.Index.PasswordHash);
            Assert.AreEqual(new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero), item.Index.Created);
            Assert.AreEqual(new DateTimeOffset(Account.PermanentBan), item.Index.BannedUntil);
        }
    }
}
