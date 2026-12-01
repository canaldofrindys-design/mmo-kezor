// Story: production/epics/realm-e-canais/story-006-world-que-cai.md (ADR-0010)
using System;
using System.Diagnostics;
using System.Threading;
using Kezor.Core;
using Kezor.Core.Server;
using Kezor.Core.Server.Realm;
using Kezor.Core.Server.Security;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>Um canal com erro para sozinho e solta as contas; um erro no Realm avisa o dono para desligar tudo.</summary>
    public class RealmCrashTests
    {
        private static GameServer NewWorld(int channel, InMemoryAccountRepository accounts, InMemoryCharacterRepository chars) =>
            new GameServer(new SystemRandom(channel), chars, new ServerOptions
            {
                RequireAccounts = true, PasswordIterations = 1000, EventFirstDelay = 99999, AutosaveSeconds = 0, Channel = channel
            }, accounts);

        private static bool WaitFor(Func<bool> done, int ms = 5000)
        {
            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < ms) { if (done()) return true; Thread.Sleep(5); }
            return done();
        }

        [Test]
        public void ErrorInOneChannel_StopsOnlyThatChannelAndFreesItsAccounts()
        {
            // Arrange: conta logada no canal 2 antes das threads (o pedido fica na fila do Realm)
            var accounts = new InMemoryAccountRepository();
            var chars = new InMemoryCharacterRepository();
            accounts.Save(new Account { Name = "alex", PasswordHash = PasswordHasher.Hash("segredo123", 1000) });
            var w1 = NewWorld(1, accounts, chars);
            var w2 = NewWorld(2, accounts, chars);
            bool w1Ticking = false;
            var c1 = new RealmChannel(w1) { PreciseTiming = false, OnTick = _ => w1Ticking = true };
            var c2 = new RealmChannel(w2) { PreciseTiming = false };
            // o canal 2 quebra assim que a sessão dele estiver logada (na própria thread do canal)
            c2.OnTick = _ => { if (w2.GetSession(1)?.Account != null) throw new InvalidOperationException("erro de teste"); };
            var host = new RealmHost(c1, c2);
            Assert.AreSame(GameServer.Deferred, w2.Handle(1, "AUTH alex segredo123"));

            // Act
            host.Start();
            try
            {
                Assert.IsTrue(WaitFor(() => host.StoppedChannels == 1), "o canal 2 deveria parar");
                Assert.IsTrue(WaitFor(() => host.Realm.OnlineCount == 0), "o Realm solta as contas do canal que caiu");

                // Assert: o canal 1 continua de pé
                w1Ticking = false;
                Assert.IsTrue(WaitFor(() => w1Ticking), "o canal 1 segue rodando");
                Assert.AreEqual(2, host.AliveThreads, "Realm e canal 1 vivos; a thread do canal 2 terminou");
            }
            finally { host.Stop(); }
            Assert.AreEqual(0, host.AliveThreads);
        }

        /// <summary>Worker que quebra ao ler resultados: faz o Realm.Pump lançar exceção na thread do Realm.</summary>
        private sealed class BrokenWorker : IPasswordWorker
        {
            public bool TryVerify(long requestId, int session, string ip, string password, string? storedHash) => true;
            public bool TryHash(long requestId, int session, string ip, string password) => true;
            public bool TryTake(out PasswordResult result) => throw new InvalidOperationException("erro de teste no Realm");
            public bool Disposed;
            public void Dispose() => Disposed = true;
        }

        [Test]
        public void ErrorInTheRealm_NotifiesTheOwnerWhoStopsEverything()
        {
            var accounts = new InMemoryAccountRepository();
            var chars = new InMemoryCharacterRepository();
            var worker = new BrokenWorker();
            Exception? crash = null;
            var host = new RealmHost(new[] { new RealmChannel(NewWorld(1, accounts, chars)) { PreciseTiming = false } }, worker);
            host.RealmCrashed = e => crash = e;

            host.Start();
            Assert.IsTrue(WaitFor(() => crash != null), "o dono é avisado do erro no Realm");
            host.Stop();

            StringAssert.Contains("erro de teste no Realm", crash!.Message);
            Assert.AreEqual(0, host.AliveThreads);
            Assert.IsTrue(worker.Disposed, "o Stop para o worker de senha");
        }
    }
}
