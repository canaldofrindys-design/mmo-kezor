// Story: production/epics/seguranca-login-tls/story-005-password-worker-no-realm.md (ADR-0012), parte 1: o worker sozinho
using System.Diagnostics;
using System.Threading;
using Kezor.Core.Server;
using Kezor.Core.Server.Security;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class PasswordWorkerTests
    {
        private static PasswordResult Wait(PasswordWorker w, int ms = 5000)
        {
            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < ms) { if (w.TryTake(out var r)) return r; Thread.Sleep(2); }
            Assert.Fail("o worker não respondeu");
            return null!;
        }

        [Test]
        public void VerifiesRightWrongAndMissingAccountTheSameWay()
        {
            using var w = new PasswordWorker(iterations: 1000);
            string stored = PasswordHasher.Hash("segredo1", 1000);
            Assert.IsTrue(w.TryVerify(1, 10, "1.1.1.1", "segredo1", stored));
            var ok = Wait(w);
            Assert.AreEqual(1, ok.RequestId); Assert.AreEqual(10, ok.Session); Assert.IsTrue(ok.Ok); Assert.IsNull(ok.NewHash);
            Assert.IsTrue(w.TryVerify(2, 10, "1.1.1.1", "errada", stored));
            Assert.IsFalse(Wait(w).Ok);
            Assert.IsTrue(w.TryVerify(3, 10, "1.1.1.1", "qualquer", null), "conta inexistente também passa pelo hash");
            var missing = Wait(w);
            Assert.AreEqual(3, missing.RequestId); Assert.IsFalse(missing.Ok, "responde igual à senha errada");
        }

        [Test]
        public void HashJobGivesAHashThatVerifies()
        {
            using var w = new PasswordWorker(iterations: 1000);
            Assert.IsTrue(w.TryHash(7, 1, "1.1.1.1", "nova-senha"));
            var r = Wait(w);
            Assert.AreEqual(PasswordJobKind.Hash, r.Kind);
            Assert.IsTrue(PasswordHasher.Verify("nova-senha", r.NewHash!));
            Assert.AreEqual(1000, PasswordWorker.IterationsOf(r.NewHash!));
        }

        [Test]
        public void RightPasswordWithFewerIterationsIsRehashed()
        {
            using var w = new PasswordWorker(iterations: 2000);
            Assert.IsTrue(w.TryVerify(1, 1, "1.1.1.1", "segredo1", PasswordHasher.Hash("segredo1", 1000)));
            var r = Wait(w);
            Assert.IsTrue(r.Ok);
            Assert.AreEqual(2000, PasswordWorker.IterationsOf(r.NewHash!), "hash refeito com as iterações novas");
            Assert.IsTrue(PasswordHasher.Verify("segredo1", r.NewHash!));
        }

        [Test]
        public void LimitsPerSessionPerIpAndTotalCountRunningJobs()
        {
            // 400 000 iterações: cada hash leva dezenas de ms, os pedidos abaixo chegam todos antes de qualquer um terminar
            using var w = new PasswordWorker(iterations: 400_000, threads: 1, perSession: 1, perIp: 2, total: 3);
            Assert.IsTrue(w.TryHash(1, 1, "a", "x"));
            Assert.IsFalse(w.TryHash(2, 1, "a", "x"), "1 por sessão");
            Assert.IsTrue(w.TryHash(3, 2, "a", "x"));
            Assert.IsFalse(w.TryHash(4, 3, "a", "x"), "2 por IP");
            Assert.IsTrue(w.TryHash(5, 4, "b", "x"));
            Assert.IsFalse(w.TryHash(6, 5, "c", "x"), "3 no total");
            Assert.AreEqual(3, w.Pending);
            for (int i = 0; i < 3; i++) Wait(w, 20000);
            Assert.AreEqual(0, w.Pending, "terminou: as vagas voltam");
            Assert.IsTrue(w.TryHash(8, 1, "a", "x"));
        }

        [Test]
        public void DisposeIsIdempotentAndDropsLateResults()
        {
            var w = new PasswordWorker(iterations: 400_000, threads: 1);
            Assert.IsTrue(w.TryHash(1, 1, "a", "x"));
            w.Dispose();
            w.Dispose();
            Assert.IsFalse(w.TryTake(out _), "o que terminou depois de parar não sai");
            Assert.IsFalse(w.TryHash(2, 2, "b", "x"), "parado não aceita pedido");
        }
    }
}
