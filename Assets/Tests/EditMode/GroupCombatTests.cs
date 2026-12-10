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
        public void ProfessionSkillsNeedTheirPathAndTier()
        {
            var c = new Character(1, "Sineira", CharacterClass.Invoker, Race.Silvan);
            var bell = SkillCatalog.Find(60)!; var choir = SkillCatalog.Find(61)!;
            Assert.IsFalse(c.HasSkill(bell));
            Assert.IsFalse(SkillCatalog.ForClass(CharacterClass.Invoker).Contains(bell), "fora da lista da classe de base");
            c.RestoreProgress(45, 0, 0, 0);
            Prof(c, 2, 1);
            Assert.IsFalse(c.HasSkill(bell), "caminho errado");
            var d = new Character(2, "Sineira2", CharacterClass.Invoker, Race.Silvan);
            d.RestoreProgress(45, 0, 0, 0);
            Prof(d, 1, 1);
            Assert.IsTrue(d.HasSkill(bell));
            Assert.IsFalse(d.HasSkill(choir));
            Assert.Contains(60, d.SkillBar, "entra no atalho ao trocar de profissão");
            Prof2(d);
            Assert.IsTrue(d.HasSkill(choir));
        }

        private static void Prof2(Character c) => Assert.AreEqual("", c.ChangeProfession(ProfessionCatalog.IdOf(c.Class, 1, 2)));

        [Test]
        public void ChoirHealsTheWholePartyWithTheHealerBonus()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Coro INV SIL"); gs.Handle(2, "CREATE Tanque GUA HUM"); gs.Handle(3, "CREATE Longe GUA HUM");
            var h = gs.GetCharacter(1)!; var t = gs.GetCharacter(2)!; var far = gs.GetCharacter(3)!;
            gs.Handle(1, "GM LEVEL 45");
            Prof(h, 1, 2);
            Party(gs, 1, 2, "Tanque"); Party(gs, 1, 3, "Longe");
            t.X = h.X + 2; t.Z = h.Z; far.X = h.X + 30; far.Z = h.Z;
            t.Hp = 1; far.Hp = 1; h.Hp = h.MaxHp - 500 > 0 ? h.MaxHp - 500 : 1;
            int baseAmt = 20 + h.Stats.Energy / 4;
            int expected = baseAmt + baseAmt * h.ProfBonus.HealPercent / 100;
            StringAssert.StartsWith("OK", gs.Handle(1, "SKILL 61"));
            Assert.AreEqual(System.Math.Min(t.MaxHp, 1 + expected), t.Hp);
            Assert.AreEqual(1, far.Hp, "fora do alcance");
            Assert.Greater(h.ProfBonus.HealPercent, 0);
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
            gs.Handle(1, "CREATE Lider GUA"); gs.Handle(2, "CREATE Ajudante PAT"); gs.Handle(3, "CREATE Estranho GUA");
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
            Assert.AreEqual(PartyRole.Front, RoleOf(CharacterClass.EmberFist, 1));
            Assert.AreEqual(PartyRole.Healer, RoleOf(CharacterClass.Invoker, 1));
            Assert.AreEqual(PartyRole.Support, RoleOf(CharacterClass.Commander, 1));
            Assert.AreEqual(PartyRole.Damage, RoleOf(CharacterClass.Arcanist, 1));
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
            var fist = new Character(2, "Punho", CharacterClass.EmberFist, Race.Cinzan);
            fist.RestoreProgress(20, 0, 0, 0); fist.Gold = 10_000_000;
            Assert.AreEqual("", fist.ChangeProfession(ProfessionCatalog.Choices(fist).First().Id));
            Assert.AreEqual(4, fist.PointsPerLevelNow, "7 viram 4");
        }
    }
}
