// Aviso da morte (player-journey.md, momento "A primeira morte no Vale": "Fui longe demais, entendi"): quem cai para um monstro
// fica sabendo qual foi e o nível dele; se o monstro estava bem acima, o aviso diz isso. Só informação, nenhuma regra muda.
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Server;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class DeathNoteTests
    {
        [Test]
        public void MonsterOfTheHeroLevel_NamesTheMonsterAndItsLevel_WithoutTheWarning()
        {
            var text = DeathNote.Text(heroLevel: 8, MonsterCatalog.All.First(m => m.Level == 8 && !m.Boss));
            StringAssert.Contains("nível 8", text);
            StringAssert.Contains("despertou na vila", text);
            StringAssert.DoesNotContain("acima de você", text);
        }

        [Test]
        public void MonsterFiveLevelsAbove_AddsHowManyLevelsAbove()
        {
            var golem = MonsterCatalog.All.First(m => m.Level == 35 && !m.Boss);
            var text = DeathNote.Text(heroLevel: 12, golem);
            StringAssert.Contains(golem.Name, text);
            StringAssert.Contains("23 níveis acima de você", text);
            StringAssert.DoesNotContain("acima de você", DeathNote.Text(heroLevel: 31, golem), "4 acima ainda é caça normal");
        }

        [Test]
        public void NoMonster_KeepsTheOldMessage()
        {
            Assert.AreEqual("Você caiu em combate e despertou na vila.", DeathNote.Text(heroLevel: 10, null));
        }

        [Test]
        public void HeroKilledByAMonsterInTheVale_GetsTheNoteWithTheMonsterName()
        {
            // Arrange: herói nível 1 com 1 de vida ao lado do Golem (35), fora da área segura
            var gs = new GameServer(new SystemRandom(7), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999, AutosaveSeconds = 0 });
            gs.Handle(1, "CREATE Novato GUA");
            var c = gs.GetCharacter(1)!;
            var golem = gs.Monsters.Values.First(m => m.MapId == 1 && m.Def.Level == 35 && !m.Def.Boss);
            c.X = golem.X + 1; c.Z = golem.Z; c.Hp = 1;
            golem.State = MonsterState.Chase; golem.TargetId = c.Id;
            gs.DrainOutbox(1);

            // Act
            for (int i = 0; i < 100 && c.Hunt.Deaths == 0; i++) gs.Tick(0.1f);

            // Assert
            Assert.AreEqual(1, c.Hunt.Deaths);
            var note = gs.DrainOutbox(1)!.FirstOrDefault(l => l.StartsWith("@EV SYS;Você caiu"));
            Assert.IsNotNull(note);
            StringAssert.Contains(golem.Def.Name, note);
            StringAssert.Contains("34 níveis acima de você", note);
        }
    }
}
