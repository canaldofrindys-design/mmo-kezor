// Story: production/epics/seguranca-login-tls/story-002-tls-no-servidor.md (ADR-0012 Decisões 1, 2 e 4)
using System;
using System.Diagnostics;
using System.IO;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Kezor.Core;
using Kezor.Core.Server;
using Kezor.Core.Server.Security;
using Kezor.Server.Security;
using NUnit.Framework;

namespace Kezor.Tests.ServerData
{
    public class TlsHostTests
    {
        private static X509Certificate2 _cert = null!;

        [OneTimeSetUp]
        public void MakeCert()
        {
            using var c = CertTool.Create("kezor-teste", DateTimeOffset.UtcNow);
            // recarrega do PFX (como o servidor faz), para a chave privada ficar utilizável pelo SslStream
            _cert = new X509Certificate2(c.Export(X509ContentType.Pfx), (string?)null, CertTool.ServerKeyFlags);
        }

        [OneTimeTearDown]
        public void Free() => _cert.Dispose();

        private sealed class Running : IDisposable
        {
            public readonly TcpServerHost Host;
            private volatile bool _run = true;
            private readonly Thread _t;
            public Running(TcpServerHost host)
            {
                Host = host; host.Start();
                _t = new Thread(() => { while (_run) { try { host.Pump(); } catch { } Thread.Sleep(5); } }) { IsBackground = true };
                _t.Start();
            }
            public void Dispose() { _run = false; _t.Join(1000); Host.Dispose(); }
        }

        private static GameServer NewGame() => new GameServer(new SystemRandom(1), options: new ServerOptions { EventFirstDelay = 99999 });

        private static async Task<SslStream> ConnectTls(int port, string pin)
        {
            var tcp = new TcpClient();
            await tcp.ConnectAsync("127.0.0.1", port);
            var ssl = new SslStream(tcp.GetStream(), false, (_, cert, _, _) => cert != null && SpkiPin.Of(cert.GetRawCertData()) == pin);
            await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions { TargetHost = "kezor", EnabledSslProtocols = SslProtocols.Tls12 });
            return ssl;
        }

        private static string? ReadLineWithin(StreamReader r, int ms)
        {
            var task = r.ReadLineAsync();
            return task.Wait(ms) ? task.Result : "<timeout>";
        }

        [Test]
        public async Task TlsClientWithThePinTalksAsBefore()
        {
            var wrapper = new TlsStreamWrapper(_cert);
            using var run = new Running(new TcpServerHost(NewGame(), 0, wrapper));
            Assert.IsTrue(run.Host.Secure);
            using var ssl = await ConnectTls(run.Host.Port, wrapper.Pin);
            Assert.AreEqual(SslProtocols.Tls12, ssl.SslProtocol, "o cliente da Unity pede TLS 1.2");
            var r = new StreamReader(ssl, Encoding.UTF8);
            StringAssert.Contains("Conectado", ReadLineWithin(r, 3000));
            var bytes = Encoding.UTF8.GetBytes("PING\n");
            await ssl.WriteAsync(bytes, 0, bytes.Length); await ssl.FlushAsync();
            Assert.AreEqual("OK pong", ReadLineWithin(r, 3000));
        }

        [Test]
        public void WrongPinIsRejectedByTheClient()
        {
            var wrapper = new TlsStreamWrapper(_cert);
            using var run = new Running(new TcpServerHost(NewGame(), 0, wrapper));
            Assert.ThrowsAsync<AuthenticationException>(async () => await ConnectTls(run.Host.Port, Convert.ToBase64String(new byte[32])));
        }

        [Test]
        public void PlaintextClientGetsNothingReadable()
        {
            using var run = new Running(new TcpServerHost(NewGame(), 0, new TlsStreamWrapper(_cert)) { HandshakeTimeoutSeconds = 2 });
            using var tcp = new TcpClient("127.0.0.1", run.Host.Port);
            var s = tcp.GetStream();
            var b = Encoding.ASCII.GetBytes("PING\nAUTH alex segredo\n");
            s.Write(b, 0, b.Length);
            var buf = new byte[4096]; int total = 0;
            s.ReadTimeout = 4000;
            try { int n; while ((n = s.Read(buf, total, buf.Length - total)) > 0) total += n; } catch (IOException) { }
            var text = Encoding.ASCII.GetString(buf, 0, total);
            StringAssert.DoesNotContain("pong", text);
            StringAssert.DoesNotContain("Conectado", text);
            Assert.AreEqual(0, run.Host.ConnectionCount);
        }

        [Test]
        public void SilentSocketIsClosedAfterTheHandshakeTimeout()
        {
            using var run = new Running(new TcpServerHost(NewGame(), 0, new TlsStreamWrapper(_cert)) { HandshakeTimeoutSeconds = 1 });
            using var tcp = new TcpClient("127.0.0.1", run.Host.Port);
            var sw = Stopwatch.StartNew();
            var s = tcp.GetStream(); s.ReadTimeout = 5000;
            int n; try { n = s.Read(new byte[16], 0, 16); } catch (IOException) { n = 0; }
            Assert.AreEqual(0, n, "o servidor fechou sem mandar nada");
            Assert.Less(sw.Elapsed.TotalSeconds, 3.5);
            for (int i = 0; i < 100 && run.Host.HandshakingCount > 0; i++) Thread.Sleep(10);
            Assert.AreEqual(0, run.Host.HandshakingCount);
        }

        /// <summary>Embrulho que nunca termina o handshake (até o prazo) e conta quantos rodam ao mesmo tempo.</summary>
        private sealed class StuckWrapper : IStreamWrapper
        {
            public int Running, Peak;
            public bool Secure => true;
            public async Task<Stream> WrapAsync(NetworkStream raw, CancellationToken timeout)
            {
                int now = Interlocked.Increment(ref Running);
                int peak; while ((peak = Volatile.Read(ref Peak)) < now && Interlocked.CompareExchange(ref Peak, now, peak) != peak) { }
                try { await Task.Delay(Timeout.Infinite, timeout); return raw; }
                finally { Interlocked.Decrement(ref Running); }
            }
        }

        [Test]
        public void AtMost64HandshakesAtOnce()
        {
            var w = new StuckWrapper();
            using var run = new Running(new TcpServerHost(NewGame(), 0, w) { MaxConnectionsPerAddress = 0, HandshakeTimeoutSeconds = 3 });
            var socks = new TcpClient[70];
            try
            {
                for (int i = 0; i < socks.Length; i++) socks[i] = new TcpClient("127.0.0.1", run.Host.Port);
                for (int i = 0; i < 200 && run.Host.HandshakingCount < 70; i++) Thread.Sleep(10);
                Assert.AreEqual(70, run.Host.HandshakingCount, "os 70 foram aceitos e esperam");
                Thread.Sleep(200);
                Assert.AreEqual(TcpServerHost.MaxHandshakes, w.Peak, "só 64 handshakes rodam ao mesmo tempo");
            }
            finally { foreach (var s in socks) s?.Dispose(); }
        }

        [Test]
        public void SocketsInTheHandshakeCountForThePerAddressLimit()
        {
            var w = new StuckWrapper();
            using var run = new Running(new TcpServerHost(NewGame(), 0, w) { MaxConnectionsPerAddress = 3, HandshakeTimeoutSeconds = 3 });
            var socks = new TcpClient[5];
            try
            {
                for (int i = 0; i < socks.Length; i++) { socks[i] = new TcpClient("127.0.0.1", run.Host.Port); Thread.Sleep(30); }
                Thread.Sleep(200);
                Assert.AreEqual(3, run.Host.HandshakingCount, "o 4º e o 5º foram fechados sem resposta");
            }
            finally { foreach (var s in socks) s?.Dispose(); }
        }
    }
}
