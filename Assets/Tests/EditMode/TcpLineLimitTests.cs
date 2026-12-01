// Story: production/epics/seguranca-login-tls/story-002-tls-no-servidor.md (ADR-0012 Decisão 4: linha com limite em bytes)
using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Kezor.Core;
using Kezor.Core.Server;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class TcpLineLimitTests
    {
        private static string? ReadLineWithin(StreamReader r, int ms)
        {
            var task = r.ReadLineAsync();
            return task.Wait(ms) ? task.Result : "<timeout>";
        }

        private static (TcpServerHost host, Thread pump, Func<bool> stop) Start(GameServer gs)
        {
            var host = new TcpServerHost(gs, 0, bind: System.Net.IPAddress.Loopback);
            host.Start();
            bool run = true;
            var t = new Thread(() => { while (run) { try { host.Pump(); } catch { } Thread.Sleep(5); } }) { IsBackground = true };
            t.Start();
            return (host, t, () => { run = false; t.Join(1000); return true; });
        }

        [Test]
        public void HugeLineWithoutNewlineDropsTheConnection()
        {
            var gs = new GameServer(new SystemRandom(1), options: new ServerOptions { EventFirstDelay = 99999 });
            var (host, _, stop) = Start(gs);
            try
            {
                using var tcp = new TcpClient("127.0.0.1", host.Port);
                var s = tcp.GetStream();
                var r = new StreamReader(s, Encoding.UTF8);
                StringAssert.Contains("Conectado", ReadLineWithin(r, 3000));
                var junk = Encoding.ASCII.GetBytes(new string('x', 100000));
                try { s.Write(junk, 0, junk.Length); } catch (IOException) { }   // o servidor pode fechar no meio
                // o servidor manda "@BYE mensagem grande demais" e fecha; como o cliente ainda está escrevendo, o fechamento pode
                // chegar como reset antes do @BYE, então aqui só se exige que a conexão feche logo
                string? line = "";
                var sw = System.Diagnostics.Stopwatch.StartNew();
                try { while ((line = ReadLineWithin(r, 3000)) != null && line != "<timeout>") { } }
                catch (AggregateException e) when (e.InnerException is IOException) { line = null; }
                Assert.IsNull(line, "a conexão fechou");
                Assert.Less(sw.Elapsed.TotalSeconds, 3.5);
                for (int i = 0; i < 100 && host.ConnectionCount > 0; i++) Thread.Sleep(10);
                Assert.AreEqual(0, host.ConnectionCount);
            }
            finally { stop(); host.Dispose(); }
        }

        [Test]
        public void LinesUpTo511CharsAndMultibyteUtf8Pass()
        {
            var gs = new GameServer(new SystemRandom(1), options: new ServerOptions { EventFirstDelay = 99999 });
            var (host, _, stop) = Start(gs);
            try
            {
                using var tcp = new TcpClient("127.0.0.1", host.Port);
                var s = tcp.GetStream();
                var r = new StreamReader(s, Encoding.UTF8);
                StringAssert.Contains("Conectado", ReadLineWithin(r, 3000));
                var w = new StreamWriter(s, new UTF8Encoding(false)) { NewLine = "\r\n", AutoFlush = true };
                w.WriteLine("PING");
                Assert.AreEqual("OK pong", ReadLineWithin(r, 3000), "\\r\\n também termina a linha");
                w.WriteLine("SAY " + new string('é', 400));   // 400 caracteres, 800 bytes
                Assert.AreNotEqual("<timeout>", ReadLineWithin(r, 3000));
                w.WriteLine("SAY " + new string('a', 507));   // 511 caracteres
                var reply = ReadLineWithin(r, 3000);
                Assert.IsFalse(reply!.StartsWith("@BYE"), reply);
                w.WriteLine("PING");
                string? l; while ((l = ReadLineWithin(r, 3000)) != null && l != "OK pong" && l != "<timeout>") { }
                Assert.AreEqual("OK pong", l, "a conexão continua aberta");
            }
            finally { stop(); host.Dispose(); }
        }
    }
}
