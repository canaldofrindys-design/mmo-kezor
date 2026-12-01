// Story: production/epics/rede-protocolo-tick/story-003-snapshot-por-contador.md (ADR-0014 Decisões 1 e 3)
using System.Linq;
using Kezor.Core;
using Kezor.Core.Server;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class SnapshotCadenceTests
    {
        private static GameServer NewServer() =>
            new GameServer(new SystemRandom(1), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999, AutosaveSeconds = 0 });

        private static int Snapshots(GameServer gs, int session) => gs.DrainOutbox(session)?.Count(l => l.StartsWith("@S ")) ?? 0;

        [Test]
        public void OneSnapshotEveryThreeTicks()
        {
            var gs = NewServer();
            StringAssert.StartsWith("OK", gs.Handle(1, "CREATE Ritmo GUA"));
            gs.Tick(1f / 30); gs.DrainOutbox(1);
            int snaps = 0;
            for (int i = 0; i < 90; i++) { gs.Tick(1f / 30); snaps += Snapshots(gs, 1); }
            Assert.AreEqual(30, snaps, "90 ticks de 33,3 ms (3 s) = 30 snapshots = 10 Hz");
        }

        [Test]
        public void ShortTicksDoNotSkipSnapshots()
        {
            // com o acumulador antigo (soma de dt ≥ 0,1 s), 3 ticks de 33,3 ms somavam 99,9 ms e o snapshot só saía no 4º
            var gs = NewServer();
            gs.Handle(1, "CREATE Curto GUA");
            gs.Tick(1f / 30); gs.DrainOutbox(1);
            gs.Tick(1f / 30); gs.Tick(1f / 30);
            Assert.AreEqual(0, Snapshots(gs, 1));
            gs.Tick(1f / 30);
            Assert.AreEqual(1, Snapshots(gs, 1), "o 3º tick depois do último snapshot manda o próximo");
        }

        [Test]
        public void ALongTickCountsAsAtMostOneTenthOfASecond()
        {
            var gs = NewServer();
            var m = gs.Monsters.Values.First();
            m.Hp = 0; m.RespawnTimer = 0.5f;
            gs.Tick(5f);   // um tick travado de 5 s não faz o mundo pular 5 s
            Assert.IsTrue(m.IsDead, "só 0,1 s de jogo passou");
            for (int i = 0; i < 3; i++) gs.Tick(0.1f);
            Assert.IsTrue(m.IsDead, "0,4 s de jogo");
            gs.Tick(0.1f); gs.Tick(0.1f);
            Assert.IsFalse(m.IsDead, "passou de 0,5 s de jogo: renasce");
        }
    }
}
