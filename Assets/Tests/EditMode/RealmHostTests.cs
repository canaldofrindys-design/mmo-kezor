// Story: production/epics/realm-e-canais/story-002-gameserver-iworld-realmhost.md (ADR-0010, ADR-0016 Decisão 17)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using Kezor.Core;
using Kezor.Core.Net;
using Kezor.Core.Server;
using Kezor.Core.Server.Realm;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>
    /// O GameServer como World do Realm: o login passa pelo Realm e a sessão guarda as linhas seguintes até a resposta
    /// (testado sem thread, com <c>Realm.Pump()</c>); e o RealmHost de verdade, com threads e TCP, que sobe e para limpo.
    /// </summary>
    public class RealmHostTests
    {
        private const string Pass = "segredo123";

        private static ServerOptions Options() => new ServerOptions
        {
            RequireAccounts = true, PasswordIterations = 1000, EventFirstDelay = 99999, AutosaveSeconds = 0, Channel = 1
        };

        /// <summary>Um World ligado a um Realm, sem threads: o teste decide quando o Realm e o World trabalham.</summary>
        private sealed class Rig
        {
            public readonly GameServer Game;
            public readonly Realm Realm;
            public Rig()
            {
                Game = new GameServer(new SystemRandom(5), options: Options());
                Realm = new RealmBuilder().AddWorld(Game).Build();
                Game.AttachRealm(Realm);
            }

            /// <summary>Realm trata a caixa e o World trata as respostas (o começo do tick).</summary>
            public void Round() { Realm.Pump(); Game.Tick(0f); }

            /// <summary>Respostas (sem as linhas @) que estão na fila da sessão.</summary>
            public List<string> Replies(int session) => (Game.DrainOutbox(session) ?? new List<string>()).Where(l => !l.StartsWith("@")).ToList();

            /// <summary>Conta nova pela sessão dada, já logada e dona no Realm.</summary>
            public void Register(int session, string account)
            {
                Assert.AreSame(GameServer.Deferred, Game.Handle(session, $"REGISTER {account} {Pass}"));
                Round();
                StringAssert.StartsWith("OK conta", Replies(session).Single());
            }
        }

        // ------------------------------------------------------------ AC-1: AUTH passa pelo Realm e segura a fila

        [Test]
        public void AuthBurst_RepliesArriveInOrderAfterTheRealm()
        {
            // Arrange: conta criada e a sessão que criou saiu
            var r = new Rig();
            r.Register(1, "alex");
            r.Game.Disconnect(1);
            r.Round();
            Assert.AreEqual(0, r.Realm.OnlineCount, "a saída liberou a conta no Realm");

            // Act: AUTH, PING e CHARS na mesma rajada
            Assert.AreSame(GameServer.Deferred, r.Game.Handle(2, $"AUTH alex {Pass}"));
            Assert.AreSame(GameServer.Deferred, r.Game.Handle(2, "PING"), "esperando o Realm, o PING fica guardado");
            Assert.AreSame(GameServer.Deferred, r.Game.Handle(2, "CHARS"));
            Assert.IsTrue(r.Game.IsWaitingRealm(2));
            Assert.IsNull(r.Game.DrainOutbox(2), "nada sai antes de o Realm responder");
            r.Round();

            // Assert
            var all = r.Game.DrainOutbox(2)!;
            var replies = all.Where(l => !l.StartsWith("@")).ToList();
            Assert.AreEqual(3, replies.Count, string.Join(" | ", all));
            StringAssert.StartsWith("OK chars", replies[0]);
            Assert.AreEqual("OK pong", replies[1]);
            StringAssert.StartsWith("OK chars", replies[2]);
            Assert.IsTrue(all.IndexOf(replies[0]) < all.FindIndex(l => l.StartsWith("@TOKEN ")), "OK do AUTH antes do @TOKEN, como antes");
            Assert.IsFalse(r.Game.IsWaitingRealm(2));
            Assert.IsTrue(r.Realm.TryGetOwner("alex", out var owner));
            Assert.AreEqual(2, owner.SessionId);
            Assert.AreEqual(1, owner.WorldId);
        }

        [Test]
        public void AuthWithWrongPassword_RepliesErrAtOnceWithoutAskingTheRealm()
        {
            var r = new Rig();
            r.Register(1, "alex");
            r.Game.Disconnect(1);
            r.Round();

            var reply = r.Game.Handle(2, "AUTH alex errada99");

            Assert.AreEqual("ERR conta ou senha incorretas", reply);
            Assert.IsFalse(r.Game.IsWaitingRealm(2));
            Assert.AreEqual("OK pong", r.Game.Handle(2, "PING"), "nada fica guardado");
            Assert.AreEqual(0, r.Realm.OnlineCount);
        }

        [Test]
        public void AuthRefusedByTheRealm_RepliesErrAndReleasesHeldLines()
        {
            var r = new Rig();
            r.Register(1, "alex");   // a sessão 1 continua dona

            Assert.AreSame(GameServer.Deferred, r.Game.Handle(2, $"AUTH alex {Pass}"));
            Assert.AreSame(GameServer.Deferred, r.Game.Handle(2, "PING"));
            r.Round();

            var replies = r.Replies(2);
            Assert.AreEqual(new[] { "ERR " + Realm.AlreadyConnected, "OK pong" }, replies.ToArray());
            Assert.IsNull(r.Game.GetSession(2)!.Account, "recusada, a sessão continua sem conta");
            Assert.IsTrue(r.Realm.TryGetOwner("alex", out var owner));
            Assert.AreEqual(1, owner.SessionId, "a primeira continua dona");
        }

        [Test]
        public void DisconnectWhileWaiting_LeavesTheAccountFree()
        {
            var r = new Rig();
            r.Register(1, "alex");
            r.Game.Disconnect(1);
            r.Round();

            Assert.AreSame(GameServer.Deferred, r.Game.Handle(2, $"AUTH alex {Pass}"));
            r.Game.Disconnect(2);   // caiu antes da resposta
            r.Round();
            r.Round();              // o World devolve a conta se o Realm chegou a fazer a sessão caída dona

            Assert.AreEqual(0, r.Realm.OnlineCount);
            Assert.AreSame(GameServer.Deferred, r.Game.Handle(3, $"AUTH alex {Pass}"));
            r.Round();
            StringAssert.StartsWith("OK chars", r.Replies(3).Single());
        }

        [Test]
        public void ResumeAfterADrop_PassesThroughTheRealm()
        {
            var r = new Rig();
            Assert.AreSame(GameServer.Deferred, r.Game.Handle(1, $"REGISTER alex {Pass}"));
            r.Realm.Pump(); r.Game.Tick(0f);
            var token = r.Game.DrainOutbox(1)!.Single(l => l.StartsWith("@TOKEN ")).Substring(7);
            r.Game.Disconnect(1);
            r.Round();

            Assert.AreSame(GameServer.Deferred, r.Game.Handle(2, $"RESUME alex {token}"));
            r.Round();

            StringAssert.StartsWith("OK chars", r.Replies(2).Single());
            Assert.IsTrue(r.Realm.TryGetOwner("alex", out var owner));
            Assert.AreEqual(2, owner.SessionId);
        }

        [Test]
        public void TooManyLinesWhileWaiting_DropsTheConnection()
        {
            var r = new Rig();
            r.Register(1, "alex");
            r.Game.Disconnect(1);
            r.Round();

            r.Game.Handle(2, $"AUTH alex {Pass}");
            for (int i = 0; i <= GameServer.MaxHeldLines; i++) r.Game.Handle(2, "PING");

            Assert.IsTrue(r.Game.TryTakeKick(out var kicked, out var reason));
            Assert.AreEqual(2, kicked);
            StringAssert.Contains("login", reason);
        }

        [Test]
        public void WithoutRealm_AuthIsAnsweredAtOnceAsBefore()
        {
            var game = new GameServer(new SystemRandom(5), options: Options());
            StringAssert.StartsWith("OK conta", game.Handle(1, $"REGISTER alex {Pass}"));
            game.Disconnect(1);

            StringAssert.StartsWith("OK chars", game.Handle(2, $"AUTH alex {Pass}"));
            Assert.IsFalse(game.HasRealm);
        }

        // ------------------------------------------------------------ AC-2/AC-4: o host de verdade (threads + TCP)

        private static RealmHost NewHost(int port, out TcpServerHost net)
        {
            var game = new GameServer(new SystemRandom(5), options: Options());
            net = new TcpServerHost(game, port, bind: IPAddress.Loopback);
            return new RealmHost(new RealmChannel(game, net) { PreciseTiming = false });
        }

        /// <summary>Conecta e espera a conexão abrir (o TcpClientConnection conecta em segundo plano).</summary>
        private static TcpClientConnection Connect(int port)
        {
            var c = new TcpClientConnection("127.0.0.1", port);
            var end = DateTime.UtcNow.AddSeconds(5);
            while (!c.Connected && c.Error == "" && DateTime.UtcNow < end) Thread.Sleep(5);
            Assert.IsTrue(c.Connected, "não conectou: " + c.Error);
            return c;
        }

        private static List<string> ReadReplies(TcpClientConnection c, int count, int maxMs = 5000)
        {
            var got = new List<string>();
            var end = DateTime.UtcNow.AddMilliseconds(maxMs);
            while (got.Count < count && DateTime.UtcNow < end)
            {
                while (c.TryReceive(out var l)) if (l.Length > 0 && l[0] != '@') got.Add(l);
                Thread.Sleep(5);
            }
            return got;
        }

        [Test]
        public void HostOverTcp_AuthBurstAnswersInOrder()
        {
            var host = NewHost(0, out var net);
            try
            {
                host.Start();
                using (var first = Connect(net.Port))
                {
                    first.Send($"REGISTER alex {Pass}");
                    StringAssert.StartsWith("OK conta", ReadReplies(first, 1).Single());
                }
                Thread.Sleep(200);   // a queda chega ao World e o Realm libera a conta

                using var c = Connect(net.Port);
                c.Send($"AUTH alex {Pass}");
                c.Send("PING");
                c.Send("CHARS");
                var replies = ReadReplies(c, 3);

                Assert.AreEqual(3, replies.Count, string.Join(" | ", replies));
                StringAssert.StartsWith("OK chars", replies[0]);
                Assert.AreEqual("OK pong", replies[1]);
                StringAssert.StartsWith("OK chars", replies[2]);
            }
            finally { host.Stop(); }
            Assert.AreEqual(0, host.AliveThreads);
        }

        [Test]
        public void LineArrivingAfterTheRealmAnswered_IsRepliedAfterTheDeferredAnswer()
        {
            // Arrange: World com Realm sem threads e a rede bombeada pelo teste, para controlar a hora de cada passo
            var r = new Rig();
            r.Register(1, "alex");
            r.Game.Disconnect(1);
            r.Round();
            var net = new TcpServerHost(r.Game, 0, bind: IPAddress.Loopback);
            net.Start();
            try
            {
                using var c = Connect(net.Port);
                c.Send($"AUTH alex {Pass}");
                var end = DateTime.UtcNow.AddSeconds(3);
                while (!r.Game.SessionIds.Any(id => r.Game.IsWaitingRealm(id)) && DateTime.UtcNow < end) { net.Pump(); Thread.Sleep(5); }

                // Act: o Realm responde e o World trata no tick; só então chega um PING novo
                r.Round();
                c.Send("PING");
                Thread.Sleep(100);
                net.Pump();
                var replies = ReadReplies(c, 2);

                // Assert: o OK do AUTH (que estava na fila da sessão) sai antes do PONG
                Assert.AreEqual(2, replies.Count, string.Join(" | ", replies));
                StringAssert.StartsWith("OK chars", replies[0]);
                Assert.AreEqual("OK pong", replies[1]);
            }
            finally { net.Dispose(); }
        }

        [Test]
        public void HostStop_IsIdempotentAndWorksBeforeStart()
        {
            var notStarted = NewHost(0, out _);
            Assert.DoesNotThrow(() => notStarted.Stop(), "Stop antes de Start volta sem erro");

            var host = NewHost(0, out _);
            host.Start();
            Assert.IsTrue(host.IsRunning);
            Assert.AreEqual(2, host.AliveThreads, "uma thread do Realm e uma do canal");

            host.Stop();
            var t0 = DateTime.UtcNow;
            Assert.DoesNotThrow(() => host.Stop());

            Assert.Less((DateTime.UtcNow - t0).TotalMilliseconds, 100, "a segunda volta na hora");
            Assert.IsFalse(host.IsRunning);
            Assert.AreEqual(0, host.AliveThreads);
        }

        [Test]
        public void HostStartedAndStoppedThreeTimes_ReusesThePortWithoutLeftoverThreads()
        {
            // como entrar e sair do Play três vezes no editor: mesma porta, um host novo a cada vez
            var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            int port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();

            for (int i = 0; i < 3; i++)
            {
                var host = NewHost(port, out var net);
                Assert.DoesNotThrow(() => host.Start(), $"rodada {i + 1}: porta em uso?");
                using (var c = Connect(net.Port))
                {
                    c.Send("PING");
                    Assert.AreEqual("OK pong", ReadReplies(c, 1).SingleOrDefault(), $"rodada {i + 1}");
                }
                host.Stop();
                Assert.AreEqual(0, host.AliveThreads, $"rodada {i + 1}: thread viva depois do Stop");
            }
        }

        [Test]
        public void HostWithPortInUse_FailsOnStartAndLeavesNothingRunning()
        {
            var busy = new TcpListener(IPAddress.Loopback, 0);
            busy.Start();
            try
            {
                var host = NewHost(((IPEndPoint)busy.LocalEndpoint).Port, out _);
                Assert.Throws<SocketException>(() => host.Start());
                Assert.AreEqual(0, host.AliveThreads);
                Assert.DoesNotThrow(() => host.Stop());
            }
            finally { busy.Stop(); }
        }
    }
}
