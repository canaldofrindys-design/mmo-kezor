// Story: production/epics/soak-100-bots/story-002-relatorio-do-servidor.md (ADR-0014)
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Kezor.Core;
using Kezor.Core.Server;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class TrafficStatsTests
    {
        [Test]
        public void BytesAndLinesSentAreCounted()
        {
            var gs = new GameServer(new SystemRandom(1), options: new ServerOptions { EventFirstDelay = 99999 });
            using var host = new TcpServerHost(gs, 0, bind: System.Net.IPAddress.Loopback);
            host.Start();
            bool run = true;
            var pump = new Thread(() => { while (run) { try { host.Pump(); } catch { } Thread.Sleep(5); } }) { IsBackground = true };
            pump.Start();
            try
            {
                using var tcp = new TcpClient("127.0.0.1", host.Port);
                var s = tcp.GetStream();
                var r = new StreamReader(s, Encoding.UTF8);
                var w = new StreamWriter(s, new UTF8Encoding(false)) { NewLine = "\n", AutoFlush = true };
                string hello = r.ReadLine()!;                    // "@EV SYS;Conectado ao servidor Kezor."
                for (int i = 0; i < 10; i++) w.WriteLine("PING");   // abaixo do limite de flood por segundo
                for (int i = 0; i < 10; i++) Assert.AreEqual("OK pong", r.ReadLine());
                var st = host.TakeTraffic();
                long expected = Encoding.UTF8.GetByteCount(hello) + 1 + 10 * ("OK pong".Length + 1);
                Assert.AreEqual(expected, st.BytesPerSecond * st.Seconds, 0.5, "bytes = linhas UTF-8 + '\\n'");
                Assert.AreEqual(10, st.OtherLinesPerSecond * st.Seconds, 0.01);
                Assert.AreEqual(1, st.EventLinesPerSecond * st.Seconds, 0.01);
                Assert.AreEqual(1, st.Clients);
                Assert.AreEqual(expected, st.ClientAvgBytesPerSecond * st.Seconds, 0.5);
                Assert.AreEqual(0, st.DroppedSlow);
                StringAssert.Contains("KB/s", st.Describe());
                var again = host.TakeTraffic();
                Assert.AreEqual(0, again.BytesPerSecond, "TakeTraffic zera a janela");
            }
            finally { run = false; pump.Join(1000); }
        }

        [Test]
        public void ConnectionDroppedForAFullQueueIsCounted()
        {
            var gs = new GameServer(new SystemRandom(1), options: new ServerOptions { EventFirstDelay = 99999 });
            using var host = new TcpServerHost(gs, 0, bind: System.Net.IPAddress.Loopback) { MaxQueuedLines = 1 };
            host.Start();
            using var tcp = new TcpClient("127.0.0.1", host.Port);
            for (int i = 0; i < 200 && host.ConnectionCount == 0; i++) { host.Pump(); Thread.Sleep(5); }
            var w = new StreamWriter(tcp.GetStream(), new UTF8Encoding(false)) { NewLine = "\n", AutoFlush = true };
            for (int i = 0; i < 5; i++) w.WriteLine("PING");
            Thread.Sleep(100);
            host.Pump();   // as 5 respostas não cabem numa fila de 1 linha
            Assert.AreEqual(1, host.TakeTraffic().DroppedSlow);
        }
    }
}
