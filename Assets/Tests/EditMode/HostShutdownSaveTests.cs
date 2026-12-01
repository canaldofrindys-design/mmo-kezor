// Story: production/epics/persistencia/story-008-desligamento-e-backup.md (AC-1, parte "todos gravados", ainda sem o gravador)
using System;
using System.IO;
using Kezor.Core;
using Kezor.Core.Server;
using Kezor.Core.Server.Realm;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>
    /// Parar o host grava o estado mais novo de cada herói online, em todos os canais. Usa o repositório JSON numa pasta
    /// temporária porque o repositório em memória guarda o próprio objeto e não pegaria um save que faltou.
    /// </summary>
    public class HostShutdownSaveTests
    {
        private string _dir = "";

        [SetUp] public void SetUp() { _dir = Path.Combine(Path.GetTempPath(), "kz_shutdown_" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(_dir); }
        [TearDown] public void TearDown() { try { Directory.Delete(_dir, true); } catch { } }

        private static GameServer NewWorld(int channel, ICharacterRepository repo) =>
            new GameServer(new SystemRandom(channel), repo, new ServerOptions { EventFirstDelay = 99999, AutosaveSeconds = 0, Channel = channel });

        [Test]
        public void HostStop_SavesTheLatestStateOfEveryOnlineHeroInEveryChannel()
        {
            // Arrange: um herói em cada canal; o ouro muda depois do save da criação
            var repo = new JsonFileRepository(_dir);
            var w1 = NewWorld(1, repo);
            var w2 = NewWorld(2, repo);
            StringAssert.StartsWith("OK", w1.Handle(1, "CREATE Primeira GUA"));
            StringAssert.StartsWith("OK", w2.Handle(1, "CREATE Segundo GUA"));
            w1.GetCharacter(1)!.Gold = 12_345;
            w2.GetCharacter(1)!.Gold = 67_890;
            var host = new RealmHost(new RealmChannel(w1) { PreciseTiming = false }, new RealmChannel(w2) { PreciseTiming = false });

            // Act
            host.Start();
            host.Stop();

            // Assert: lido de novo do disco, cada herói tem o ouro de quando o host parou
            var again = new JsonFileRepository(_dir);
            Assert.AreEqual(12_345, again.Load("Primeira")!.Gold, "canal 1 gravou no desligamento");
            Assert.AreEqual(67_890, again.Load("Segundo")!.Gold, "canal 2 gravou no desligamento");
            Assert.AreEqual(0, host.AliveThreads);
        }
    }
}
