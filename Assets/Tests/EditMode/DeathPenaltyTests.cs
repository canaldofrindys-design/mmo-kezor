using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Server;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>Morte custa experiência (Direção 2.0, progression.md "Direção 2.0").</summary>
    public class DeathPenaltyTests
    {
        [Test]
        public void PenaltyIsAPercentOfTheLevelAndNeverDropsALevel()
        {
            var c = new Character(1, "Caido", CharacterClass.Warden);
            c.RestoreProgress(50, Character.ExpToNext(50) / 2, 0, 0);
            long expected = Character.ExpToNext(50) * Character.DeathExpLossPercent / 100;
            Assert.AreEqual(expected, c.DeathExpPenalty());
            c.Karma = 1;
            Assert.AreEqual(Character.ExpToNext(50) * Character.DeathExpLossPercent * 2 / 100, c.DeathExpPenalty(), "caótico perde o dobro");
            c.Karma = 0;
            c.RestoreProgress(50, 5, 0, 0);
            Assert.AreEqual(5, c.LoseDeathExperience(), "não perde mais do que tem no nível");
            Assert.AreEqual(50, c.Level);
            Assert.AreEqual(0, c.Experience);
        }

        [Test]
        public void NewbiesAndMaxLevelLoseNothing()
        {
            var c = new Character(1, "Novato", CharacterClass.Warden);
            c.RestoreProgress(Character.DeathExpMinLevel - 1, 1000, 0, 0);
            Assert.AreEqual(0, c.DeathExpPenalty());
            c.RestoreProgress(Character.MaxLevel, 0, 0, 0);
            Assert.AreEqual(0, c.DeathExpPenalty());
        }

        [Test]
        public void DyingToAMonsterCostsExperienceOnTheServer()
        {
            var gs = new GameServer(new SystemRandom(9), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999 });
            gs.Handle(1, "CREATE Azarado GUA");
            var c = gs.GetCharacter(1)!;
            gs.Handle(1, "GM LEVEL 30");
            c.RestoreProgress(30, Character.ExpToNext(30) / 2, 0, 0);
            long before = c.Experience;
            var m = gs.Monsters.Values.First(x => x.MapId == c.MapId && !x.IsDead && !x.Def.Structure);
            c.X = m.X + 1f; c.Z = m.Z; c.Hp = 1;
            m.State = MonsterState.Chase; m.TargetId = c.Id;
            for (int i = 0; i < 400 && !gs.Map.InSafeZone(c.X, c.Z); i++) gs.Tick(0.05f);
            Assert.IsTrue(gs.Map.InSafeZone(c.X, c.Z), "caiu e despertou na vila");
            Assert.AreEqual(before - Character.ExpToNext(30) * Character.DeathExpLossPercent / 100, c.Experience);
        }
    }
}
