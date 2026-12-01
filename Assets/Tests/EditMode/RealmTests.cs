// Story: production/epics/realm-e-canais/story-001-realm-login-sessao-unica.md (ADR-0010)
using System.Collections.Generic;
using System.Linq;
using Kezor.Core.Server.Realm;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class RealmTests
    {
        /// <summary>World de teste: guarda as respostas que o Realm entregou.</summary>
        private sealed class FakeWorld : IWorld
        {
            public int WorldId { get; }
            public readonly List<RealmReply> Got = new List<RealmReply>();
            public FakeWorld(int id) { WorldId = id; }
            public void Deliver(RealmReply reply) => Got.Add(reply);
            public LoginReply LastLogin => Got.OfType<LoginReply>().Last();
        }

        private FakeWorld _w1 = null!, _w2 = null!;
        private Realm _realm = null!;

        [SetUp]
        public void SetUp()
        {
            _w1 = new FakeWorld(1); _w2 = new FakeWorld(2);
            _realm = new RealmBuilder().AddWorld(_w1).AddWorld(_w2).Build();
        }

        private LoginReply Login(FakeWorld w, int session, string account)
        {
            _realm.Post(new LoginRequest(w.WorldId, session, account));
            _realm.Pump();
            return w.LastLogin;
        }

        [Test]
        public void SameAccountIsRefusedOnAnotherChannel()
        {
            Assert.IsTrue(Login(_w1, 10, "alex").Ok);
            var second = Login(_w2, 20, "alex");
            Assert.IsFalse(second.Ok);
            Assert.AreEqual(Realm.AlreadyConnected, second.Error);
            Assert.AreEqual(20, second.SessionId, "a recusa volta para quem pediu");
            Assert.IsTrue(_realm.TryGetOwner("alex", out var owner));
            Assert.AreEqual(1, owner.WorldId, "o primeiro continua dono");
            Assert.AreEqual(10, owner.SessionId);
        }

        [Test]
        public void SameAccountIsRefusedOnTheSameChannelAndIgnoresCase()
        {
            Assert.IsTrue(Login(_w1, 10, "alex").Ok);
            Assert.IsFalse(Login(_w1, 11, "ALEX").Ok, "maiúsculas diferentes são a mesma conta");
            Assert.IsFalse(Login(_w1, 10, "alex").Ok, "pedido repetido da própria dona também é recusado");
        }

        [Test]
        public void LogoutOfTheOwnerFreesTheAccount()
        {
            Login(_w1, 10, "alex");
            _realm.Post(new LogoutNotice(1, 10, "alex"));
            _realm.Pump();
            Assert.IsTrue(Login(_w2, 20, "alex").Ok);
            Assert.IsTrue(_realm.TryGetOwner("alex", out var owner));
            Assert.AreEqual(2, owner.WorldId);
        }

        [Test]
        public void LogoutFromANonOwnerDoesNotFreeTheAccount()
        {
            Login(_w1, 10, "alex");
            _realm.Post(new LogoutNotice(2, 20, "alex"));
            _realm.Post(new LogoutNotice(1, 99, "alex"));
            _realm.Pump();
            Assert.IsFalse(Login(_w2, 20, "alex").Ok);
            Assert.AreEqual(1, _realm.OnlineCount);
        }

        [Test]
        public void EachBuildStartsEmpty()
        {
            Login(_w1, 10, "alex");
            var fresh = new RealmBuilder().AddWorld(_w2).Build();
            fresh.Post(new LoginRequest(2, 20, "alex"));
            fresh.Pump();
            Assert.IsTrue(_w2.LastLogin.Ok, "um Realm novo não herda a sessão do anterior");
            Assert.AreEqual(1, fresh.OnlineCount);
        }

        [Test]
        public void EmptyAccountIsRefusedAndRepeatedWorldIsRejected()
        {
            Assert.IsFalse(Login(_w1, 10, "  ").Ok);
            Assert.Throws<System.ArgumentException>(() => new RealmBuilder().AddWorld(new FakeWorld(1)).AddWorld(new FakeWorld(1)).Build());
        }

        [Test]
        public void PumpHandlesEverythingQueuedFromManyThreads()
        {
            var threads = Enumerable.Range(0, 8).Select(t => new System.Threading.Thread(() =>
            {
                for (int i = 0; i < 100; i++) _realm.Post(new LoginRequest(1, t * 1000 + i, $"conta{t}_{i}"));
            })).ToList();
            threads.ForEach(t => t.Start());
            threads.ForEach(t => t.Join());
            Assert.AreEqual(800, _realm.Pump());
            Assert.AreEqual(800, _realm.OnlineCount);
        }
    }
}
