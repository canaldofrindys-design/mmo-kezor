using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Combat;
using Kezor.Core.Server;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>Combate de grupo (Direção 2.0, combate-de-grupo.md): assistir, skills de profissão, cura e provocação.</summary>
    public class GroupCombatTests
    {
        private static GameServer NewServer() =>
            new GameServer(new SystemRandom(8), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999 });

        private static void Prof(Character c, int path, int tier)
        {
            c.Gold = 100_000_000;
            for (int t = 1; t <= tier; t++) Assert.AreEqual("", c.ChangeProfession(ProfessionCatalog.IdOf(c.Class, path, t)));
        }

        private static void Party(GameServer gs, int a, int b, string bName)
        {
            StringAssert.StartsWith("OK", gs.Handle(a, $"PARTY INVITE {bName}"));
            StringAssert.StartsWith("OK", gs.Handle(b, "PARTY ACCEPT"));
        }

        [Test]
        public void TauntPullsNearbyMonstersToTheWarden()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Muralha GUA ROC");
            var c = gs.GetCharacter(1)!;
            gs.Handle(1, "GM LEVEL 25");
            Prof(c, 1, 1);
            var m = gs.Monsters.Values.First(x => x.MapId == c.MapId && !x.IsDead && !x.Def.Structure && x.OwnerId == 0);
            c.X = m.X + 2; c.Z = m.Z;
            m.State = MonsterState.Idle; m.TargetId = 0;
            StringAssert.StartsWith("OK", gs.Handle(1, "SKILL 63"));
            Assert.AreEqual(c.Id, m.TargetId);
            Assert.AreEqual(MonsterState.Chase, m.State);
            StringAssert.Contains("recarregando", gs.Handle(1, "SKILL 63"));
        }

        [Test]
        public void AssistLocksOnTheMatesTarget()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Lider GUA"); gs.Handle(2, "CREATE Ajudante GUA"); gs.Handle(3, "CREATE Estranho GUA");
            var a = gs.GetCharacter(1)!; var b = gs.GetCharacter(2)!;
            var m = gs.Monsters.Values.First(x => x.MapId == a.MapId && !x.IsDead && !x.Def.Structure && x.OwnerId == 0);
            a.X = m.X + 1.5f; a.Z = m.Z; b.X = m.X + 3; b.Z = m.Z;
            StringAssert.StartsWith("ERR", gs.Handle(2, "ASSIST Lider"), "fora do grupo");
            Party(gs, 1, 2, "Ajudante");
            StringAssert.Contains("não está atacando", gs.Handle(2, "ASSIST Lider"));
            StringAssert.StartsWith("OK", gs.Handle(1, $"ATTACK {m.Id}"));
            Assert.AreEqual($"OK alvo {m.Id}", gs.Handle(2, "ASSIST Lider"));
        }

        [Test]
        public void KeyRolesComeFromTheFirstPathOfTheirClasses()
        {
            PartyRole RoleOf(CharacterClass c, int path) => ProfessionCatalog.All.First(p => p.Class == c && p.Path == path && p.Tier == 1).PartyRole;
            Assert.AreEqual(PartyRole.Front, RoleOf(CharacterClass.Warden, 1));
            Assert.AreEqual(PartyRole.Damage, RoleOf(CharacterClass.Warden, 2));
            foreach (var p in ProfessionCatalog.All)   // o papel é do caminho: segue igual nos três ofícios
                Assert.AreEqual(RoleOf(p.Class, p.Path), p.PartyRole, p.Name);
        }

        [Test]
        public void RoleBonusCountsDistinctKeyRolesWithThreeOrMoreMembers()
        {
            var full = new[] { PartyRole.Front, PartyRole.Healer, PartyRole.Support, PartyRole.Damage, PartyRole.Damage };
            Assert.AreEqual(3 * Kezor.Core.Server.Party.RoleBonusPerKeyRole, Kezor.Core.Server.Party.RoleBonusPercent(full, 5));
            Assert.AreEqual(Kezor.Core.Server.Party.RoleBonusPerKeyRole, Kezor.Core.Server.Party.RoleBonusPercent(new[] { PartyRole.Front, PartyRole.Front, PartyRole.Damage }, 3), "dois tanques contam um papel");
            Assert.AreEqual(0, Kezor.Core.Server.Party.RoleBonusPercent(new[] { PartyRole.Damage, PartyRole.Damage, PartyRole.None }, 3), "sem papel-chave, sem bônus");
            Assert.AreEqual(0, Kezor.Core.Server.Party.RoleBonusPercent(new[] { PartyRole.Front, PartyRole.Healer }, 2), "dupla não ganha bônus de papéis");
        }

        [Test]
        public void PointsPerLevelDropAfterTheFirstProfession()
        {
            var c = new Character(1, "Muro", CharacterClass.Warden, Race.Human);
            Assert.AreEqual(c.Def.PointsPerLevel, c.PointsPerLevelNow);
            c.RestoreProgress(20, 0, 0, 0); c.Gold = 10_000_000;
            Assert.AreEqual("", c.ChangeProfession(ProfessionCatalog.Choices(c).First().Id));
            Assert.AreEqual(3, c.PointsPerLevelNow, "5 pontos viram 3 depois do 1º ofício");
            int before = c.FreePoints;
            c.GainExperience(Character.ExpToNext(c.Level));
            Assert.AreEqual(before + 3, c.FreePoints);
        }
    }
}
