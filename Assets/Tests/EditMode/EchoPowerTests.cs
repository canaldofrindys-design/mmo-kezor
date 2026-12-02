// Força dos ecos da Invocadora (design/gdd/combat-and-skills.md §Ecos; decisão de 2026-12-02, bloco 2): com 1 + ENE/110 + nível/100
// o golpe do Eco Sombrio não passava a defesa dos monstros do próprio nível a partir do ~100 e o eco virava enfeite. Agora o nível
// pesa nível/10, e o eco de uma Invocadora da faixa fere o monstro comum mais forte que ela caça.
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Server;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class EchoPowerTests
    {
        [Test]
        public void ShadowEcho_OfABandInvoker_HitsTheStrongestCommonOfHerLevelThroughItsDefense([Values(60, 140, 225, 275, 350)] int level)
        {
            // Arrange: Invocadora do nível com os pontos de quem caça na faixa (GM KIT) e o eco invocado
            var gs = new GameServer(new SystemRandom(4), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999, AutosaveSeconds = 0 });
            gs.Handle(1, "CREATE Coral INV");
            gs.Handle(1, $"GM LEVEL {level}");
            gs.Handle(1, "GM SKILLS");
            var c = gs.GetCharacter(1)!;
            GameServer.SpendKitPoints(c, 7);
            var strongest = MonsterCatalog.All.Where(m => !m.Boss && m.RespawnSeconds > 0 && m.Level <= level + 5).OrderByDescending(m => m.Level).First();

            // Act
            StringAssert.StartsWith("OK", gs.Handle(1, "SKILL 23 0"));
            var echo = gs.Monsters.Values.Single(m => m.OwnerId == c.Id);

            // Assert: o golpe mais fraco do eco passa a defesa com folga (metade da defesa a mais)
            Assert.Greater(echo.GetCombatStats().MinDamage, strongest.Defense * 3 / 2, $"{strongest.Name} ({strongest.Level}), defesa {strongest.Defense}");
        }
    }
}
