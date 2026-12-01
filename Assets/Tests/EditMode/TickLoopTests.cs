// Story: production/epics/rede-protocolo-tick/story-001-tickloop.md (ADR-0014 Decisões 1 e 2)
using Kezor.Core.Server;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class TickLoopTests
    {
        private long _now;                    // relógio falso em microssegundos
        private const long PerSecond = 1_000_000;
        private TickLoop NewLoop() { _now = 0; return new TickLoop(() => _now, PerSecond); }
        private void Advance(double ms) => _now += (long)(ms * 1000);

        /// <summary>Simula o laço de produção: espera o prazo, começa o tick e "trabalha" workMs.</summary>
        private float RunTick(TickLoop loop, double workMs)
        {
            Advance(loop.NextDelayMs());
            float dt = loop.BeginTick();
            Advance(workMs);
            loop.Mark(TickPart.Total);
            return dt;
        }

        [Test]
        public void SteadyTicksAreOneThirtiethApart()
        {
            var loop = NewLoop();
            RunTick(loop, 5);
            for (int i = 0; i < 10; i++)
            {
                float dt = RunTick(loop, 5);
                Assert.AreEqual(1.0 / 30, dt, 0.0005, "o prazo não soma o trabalho (nada de 33 ms + trabalho)");
            }
        }

        [Test]
        public void ALateTickIsNotFollowedByBackToBackTicks()
        {
            var loop = NewLoop();
            RunTick(loop, 1);
            RunTick(loop, 50);                         // estourou o prazo
            Assert.AreEqual(0, loop.NextDelayMs(), "o próximo começa na hora");
            float dt = RunTick(loop, 1);
            Assert.AreEqual(0.050, dt, 0.001);
            Assert.Greater(loop.NextDelayMs(), 10, "o seguinte espera o prazo dele: nenhum tick colado");
            for (int i = 0; i < 3; i++) Assert.AreEqual(1.0 / 30, RunTick(loop, 1), 0.017);
            Assert.AreEqual(1.0 / 30, RunTick(loop, 1), 0.0005, "volta ao ritmo de 30 Hz, na mesma fase de antes");
        }

        [Test]
        public void DelayOverOneHundredMsRestartsTheDeadline()
        {
            var loop = NewLoop();
            RunTick(loop, 1);
            Advance(200);
            float dt = loop.BeginTick();
            Assert.AreEqual(0.1f, dt, 1e-6, "dt com teto de 0,1 s");
            Assert.AreEqual(1000.0 / 30, loop.NextDelayMs(), 0.01, "o prazo recomeçou a partir de agora");
        }

        [Test]
        public void SnapshotOnExactlyOneOfThreeTicks()
        {
            var loop = NewLoop();
            int snaps = 0;
            for (int i = 0; i < 300; i++) { RunTick(loop, 2); if (loop.IsSnapshotTick) snaps++; }
            Assert.AreEqual(100, snaps);
            Assert.AreEqual(300, loop.TickCount);
        }

        [Test]
        public void PollingFromFramesKeepsThirtyHzEvenWhenFramesArriveSlightlyEarly()
        {
            // host dentro da Unity: consulta a cada frame e aceita até 4 ms antes do prazo
            var loop = NewLoop();
            int ticks = 0;
            for (int frame = 0; frame < 3000; frame++)   // 3000 frames de 32,9 ms (um pouco antes do prazo de 33,3)
            {
                if (loop.NextDelayMs() <= 4) { loop.BeginTick(); ticks++; }
                Advance(32.9);
            }
            double seconds = 3000 * 32.9 / 1000;
            Assert.AreEqual(30, ticks / seconds, 0.6, "não cai para 15 Hz quando o frame chega um pouco antes do prazo");
            loop = NewLoop(); ticks = 0;
            for (int frame = 0; frame < 14400; frame++)  // 144 FPS por 100 s
            {
                if (loop.NextDelayMs() <= 4) { loop.BeginTick(); ticks++; }
                Advance(1000.0 / 144);
            }
            Assert.AreEqual(3000, ticks, 30, "a 144 FPS continua 30 ticks/s");
        }

        [Test]
        public void StatsGiveP50P99MaxAndLateTicks()
        {
            var loop = NewLoop();
            for (int i = 0; i < 100; i++)
            {
                Advance(loop.NextDelayMs());
                loop.BeginTick();
                Advance(i == 99 ? 40 : 2); loop.Mark(TickPart.Game);
                Advance(1); loop.Mark(TickPart.Pump);
                loop.Mark(TickPart.Total);
            }
            var st = loop.TakeStats();
            Assert.AreEqual(100, st.Ticks);
            Assert.AreEqual(2, st.P50Ms[(int)TickPart.Game], 0.01);
            Assert.AreEqual(2, st.P99Ms[(int)TickPart.Game], 0.01, "99 de 100 em 2 ms");
            Assert.AreEqual(40, st.MaxMs[(int)TickPart.Game], 0.01);
            Assert.AreEqual(1, st.P50Ms[(int)TickPart.Pump], 0.01);
            Assert.AreEqual(41, st.MaxMs[(int)TickPart.Total], 0.01);
            Assert.AreEqual(0, st.Late, "o tick lento foi o último: ninguém começou atrasado");
            RunTick(loop, 1);
            Assert.AreEqual(1, loop.TakeStats().Late, "o tick depois do lento começou atrasado");
            Assert.AreEqual(0, loop.TakeStats().Ticks, "TakeStats zera a janela");
            StringAssert.Contains("p99", st.Describe());
        }
    }
}
