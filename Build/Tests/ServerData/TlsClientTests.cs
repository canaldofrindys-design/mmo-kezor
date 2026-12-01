// Story: production/epics/seguranca-login-tls/story-003-tls-no-cliente.md (ADR-0012 Decisões 2 e 3)
using System;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using Kezor.Core;
using Kezor.Core.Net;
using Kezor.Core.Server;
using Kezor.Server.Security;
using NUnit.Framework;

namespace Kezor.Tests.ServerData
{
    public class TlsClientTests
    {
        private X509Certificate2 _cert = null!;
        private TlsStreamWrapper _tls = null!;
        private TcpServerHost _host = null!;
        private Thread _pump = null!;
        private volatile bool _run;

        [SetUp]
        public void Up()
        {
            using var c = CertTool.Create("kezor-teste", DateTimeOffset.UtcNow);
            _cert = new X509Certificate2(c.Export(X509ContentType.Pfx), (string?)null, CertTool.ServerKeyFlags);
            _tls = new TlsStreamWrapper(_cert);
            _host = new TcpServerHost(new GameServer(new SystemRandom(1), options: new ServerOptions { EventFirstDelay = 99999, ServerName = "Teste", Channel = 1 }), 0, _tls);
            _host.Start();
            _run = true;
            _pump = new Thread(() => { while (_run) { try { _host.Pump(); } catch { } Thread.Sleep(5); } }) { IsBackground = true };
            _pump.Start();
        }

        [TearDown]
        public void Down() { _run = false; _pump.Join(1000); _host.Dispose(); _cert.Dispose(); }

        private static bool Wait(Func<bool> cond, int ms = 3000)
        {
            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < ms) { if (cond()) return true; Thread.Sleep(10); }
            return cond();
        }

        private static string? Next(TcpClientConnection conn, Func<string, bool> match, int ms = 3000)
        {
            string? found = null;
            Wait(() => { while (conn.TryReceive(out var l)) if (match(l)) { found = l; return true; } return false; }, ms);
            return found;
        }

        [Test]
        public void RightPinConnectsAndTalks()
        {
            using var conn = new TcpClientConnection("127.0.0.1", _host.Port, new[] { _tls.Pin });
            Assert.IsTrue(Wait(() => conn.Connected), conn.Error);
            Assert.IsNotNull(Next(conn, l => l.Contains("Conectado")));
            conn.Send("PING");
            Assert.AreEqual("OK pong", Next(conn, l => l == "OK pong"));
        }

        [Test]
        public void SecondPinInTheListAlsoWorks()
        {
            using var conn = new TcpClientConnection("127.0.0.1", _host.Port, new[] { Convert.ToBase64String(new byte[32]), _tls.Pin });
            Assert.IsTrue(Wait(() => conn.Connected), conn.Error);
        }

        [Test]
        public void WrongPinRefusesBeforeSendingAnything()
        {
            using var conn = new TcpClientConnection("127.0.0.1", _host.Port, new[] { Convert.ToBase64String(new byte[32]) });
            Assert.IsTrue(Wait(() => conn.Error != ""));
            Assert.AreEqual(ClientTls.Insecure, conn.Error);
            Assert.IsFalse(conn.Connected);
            conn.Send("AUTH alex segredo");   // não sai nada: não há stream
            Thread.Sleep(100);
            Assert.AreEqual(0, _host.ConnectionCount, "o servidor nunca registrou a conexão");
        }

        [Test]
        public void ProbeUsesTlsWithThePin()
        {
            var st = ServerStatusProbe.Probe("127.0.0.1", _host.Port, 1500, new[] { _tls.Pin });
            Assert.IsTrue(st.Online, st.Error);
            Assert.AreEqual("Teste", st.Name);
            var bad = ServerStatusProbe.Probe("127.0.0.1", _host.Port, 1500, new[] { Convert.ToBase64String(new byte[32]) });
            Assert.IsFalse(bad.Online);
            Assert.AreEqual(ClientTls.Insecure, bad.Error);
        }

        [Test]
        public void ProbeGivesUpOnASilentServerWithinTheTimeout()
        {
            var silent = new TcpListener(IPAddress.Loopback, 0);
            silent.Start();
            try
            {
                int port = ((IPEndPoint)silent.LocalEndpoint).Port;
                var sw = Stopwatch.StartNew();
                var st = ServerStatusProbe.Probe("127.0.0.1", port, 1500, new[] { _tls.Pin });
                Assert.IsFalse(st.Online);
                Assert.Less(sw.ElapsedMilliseconds, 2500, "o handshake respeita o prazo da sonda");
            }
            finally { silent.Stop(); }
        }
    }
}
