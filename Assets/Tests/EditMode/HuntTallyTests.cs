// Comando RITMO: abates, mortes e experiência desde que o herói entrou (design/balance/ritmo-de-abates.md, "No playtest").
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Server;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class HuntTallyTests
    {
        [Test]
        public void Describe_GivesKillsPerMinuteDeathsAndExperiencePerHour()
        {
            // Arrange: 30 abates, 1 morte e 120 000 de experiência em 10 minutos
            var t = new HuntTally();
            t.Reset(100);
            t.Kills = 30; t.Deaths = 1; t.Exp = 120_000;

            // Act
            var text = t.Describe(700);

            // Assert
            Assert.AreEqual("ritmo há 10 min: 30 abates (3,0 por minuto), 1 mortes (6,0 por hora), 120.000 de experiência (720.000 por hora)", text);
        }

        [Test]
        public void Describe_AtTheFirstInstant_DoesNotDivideByZero()
        {
            var t = new HuntTally();
            t.Reset(50);
            Assert.AreEqual("ritmo há 0 min: 0 abates (0,0 por minuto), 0 mortes (0,0 por hora), 0 de experiência (0 por hora)", t.Describe(50));
        }

        [Test]
        public void Ritmo_CountsTheKillTheDeathAndTheExperience_AndZerarStartsOver()
        {
            // Arrange: herói no Vale ao lado de um lodo
            var gs = new GameServer(new SystemRandom(5), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999, AutosaveSeconds = 0 });
            StringAssert.StartsWith("OK", gs.Handle(1, "CREATE Ana GUA"));
            var c = gs.GetCharacter(1)!;
            var slime = gs.Monsters.Values.First(m => m.Def == MonsterCatalog.MossSlime && !m.IsDead);
            StringAssert.Contains("0 abates", gs.Handle(1, "RITMO"));

            // Act: derruba o lodo e depois morre
            for (int i = 0; i < 300 && !slime.IsDead; i++) { c.X = slime.X + 1; c.Z = slime.Z; c.Hp = c.MaxHp; if (slime.Hp > 5) slime.Hp = 5; gs.Handle(1, $"ATTACK {slime.Id}"); gs.Tick(0.1f); }
            Assert.IsTrue(slime.IsDead, "o lodo caiu");
            var wolf = gs.Monsters.Values.First(m => m.Def == MonsterCatalog.AshWolf && !m.IsDead && m.MapId == c.MapId && !gs.Maps[m.MapId].InSafeZone(m.X + 1, m.Z));
            gs.Handle(1, "STOP");
            c.Hp = 1; c.X = wolf.X + 1; c.Z = wolf.Z;
            for (int i = 0; i < 600 && c.Hunt.Deaths == 0; i++) { if (c.Hp > 1) c.Hp = 1; gs.Tick(0.1f); }
            Assert.AreEqual(1, c.Hunt.Deaths, "o lobo derrubou o herói");

            // Assert
            var text = gs.Handle(1, "RITMO");
            StringAssert.Contains("1 abates", text);
            StringAssert.Contains("1 mortes", text);
            Assert.Greater(c.Hunt.Exp, 0);
            StringAssert.StartsWith("OK ritmo zerado", gs.Handle(1, "RITMO ZERAR"));
            StringAssert.Contains("0 abates", gs.Handle(1, "RITMO"));
        }
    }
}
