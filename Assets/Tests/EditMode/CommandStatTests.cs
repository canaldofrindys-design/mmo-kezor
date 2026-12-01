// Story: production/epics/classes-e-vitais/story-002-atributo-comando.md (GDD classes-and-attributes §3.4)
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Net;
using Kezor.Core.Server;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class CommandStatTests
    {
        private static GameServer NewServer() =>
            new GameServer(new SystemRandom(1), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999, AutosaveSeconds = 0 });

        [Test]
        public void OnlyTheCommanderStartsWithTwentyFiveCommand()
        {
            Assert.AreEqual(25, new Character(1, "Cmd", CharacterClass.Commander).Stats.Command);
            foreach (var cls in ClassDefinition.All.Where(d => d.Class != CharacterClass.Commander))
                Assert.AreEqual(0, new Character(1, "X", cls.Class).Stats.Command, cls.DisplayName);
        }

        [Test]
        public void AddCmdWorksForTheCommanderAndOthersGetErr()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Lider COM");
            gs.Handle(1, "GM LEVEL 10");
            var c = gs.GetCharacter(1)!;
            int free = c.FreePoints;
            StringAssert.StartsWith("OK", gs.Handle(1, "ADD CMD 5"));
            Assert.AreEqual(30, c.Stats.Command);
            Assert.AreEqual(free - 5, c.FreePoints);
            StringAssert.StartsWith("OK", gs.Handle(1, "ADD COM 1"), "COM também vale");
            Assert.AreEqual(31, c.Stats.Command);

            gs.Handle(2, "CREATE Mago ARC");
            gs.Handle(2, "GM LEVEL 10");
            var m = gs.GetCharacter(2)!;
            int mf = m.FreePoints;
            StringAssert.StartsWith("ERR", gs.Handle(2, "ADD CMD 5"));
            Assert.AreEqual(0, m.Stats.Command);
            Assert.AreEqual(mf, m.FreePoints, "não gasta pontos");
        }

        [Test]
        public void CommandCapsAtMaxStatValue()
        {
            var c = new Character(1, "Cmd", CharacterClass.Commander);
            c.RestoreProgress(400, 0, 0, 40_000);
            Assert.IsFalse(c.AddPoints(StatType.Command, Character.MaxStatValue - 25 + 1, out var err));
            StringAssert.Contains("limite", err);
            Assert.IsTrue(c.AddPoints(StatType.Command, Character.MaxStatValue - 25, out _));
            Assert.AreEqual(32_767, c.Stats.Command);
        }

        [Test]
        public void RebirthResetsCommandToTwentyFive()
        {
            var c = new Character(1, "Cmd", CharacterClass.Commander);
            c.RestoreProgress(Character.MaxLevel, 0, 0, 100);
            Assert.IsTrue(c.AddPoints(StatType.Command, 100, out _));
            c.Gold = Character.RebirthGoldCost(0);
            Assert.IsTrue(c.TryRebirth(out var err), err);
            Assert.AreEqual(25, c.Stats.Command);
        }

        [Test]
        public void CommandIsSavedWithTheCharacterAndOldSavesGetTheInitialValue()
        {
            var c = new Character(1, "Cmd", CharacterClass.Commander);
            c.RestoreProgress(50, 0, 0, 40);
            Assert.IsTrue(c.AddPoints(StatType.Command, 40, out _));
            var json = SaveData.CharacterToJson(c, includeVault: false);
            Assert.AreEqual(65, System.Convert.ToInt32(json["cmd"]));
            Assert.IsTrue(json.ContainsKey("v"), "JSON com versão");
            var back = SaveData.CharacterFromJson(json, 2);
            Assert.AreEqual(65, back.Stats.Command);

            json.Remove("cmd");                                          // save de antes do Comando
            Assert.AreEqual(25, SaveData.CharacterFromJson(json, 3).Stats.Command);
        }

        [Test]
        public void MeLineCarriesCommandForTheCharacterWindow()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Lider COM");
            gs.Handle(1, "GM LEVEL 10");
            gs.Handle(1, "ADD CMD 3");
            gs.Tick(0.2f);
            var view = new ClientState();
            foreach (var l in gs.DrainOutbox(1)!) view.Process(l);
            Assert.AreEqual(28, view.Me.Cmd);
            Assert.AreEqual(CharacterClass.Commander, view.Me.Class);
        }
    }
}
