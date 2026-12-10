// Story: production/epics/combate-e-skills/story-002-criterios-de-servidor.md
// Critérios de servidor de design/gdd/combat-and-skills.md §8 que os testes antigos não cobriam. Só testes: se um falhar, é bug.
using System.Collections.Generic;
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Combat;
using Kezor.Core.Server;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class CombatServerCriteriaTests
    {
        private static GameServer NewServer(int seed = 3) =>
            new GameServer(new SystemRandom(seed), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999, AutosaveSeconds = 0 });

        private static Character Hero(GameServer gs, int session, CharacterClass cls, int level = 100)
        {
            gs.Handle(session, $"CREATE C{session}k{(int)cls} {ClassDefinition.Get(cls).Code}");
            gs.Handle(session, $"GM LEVEL {level}");
            gs.Handle(session, "GM SKILLS");
            return gs.GetCharacter(session)!;
        }

        // Fora da vila, perto dos lodos do oeste (mesmo lugar do teste dos ecos)
        private static readonly float FieldX = MapDefinition.ValeCenter - 150, FieldZ = MapDefinition.ValeCenter - 6;

        private static Monster Slime(GameServer gs, float x, float z, params Monster[] not)
        {
            var m = gs.Monsters.Values.First(x0 => x0.Def == MonsterCatalog.MossSlime && x0.MapId == 1 && !x0.IsDead && !x0.IsSummon && !not.Contains(x0));
            m.X = x; m.Z = z;
            return m;
        }

        [Test]
        public void WithoutManaOrAgTheSkillIsRefusedAndNothingIsSpent()
        {
            var gs = NewServer();
            var w = Hero(gs, 1, CharacterClass.Warden);                  // Ciclone de Aço: mana 10, AG 10
            w.X = FieldX; w.Z = FieldZ;
            var slime = Slime(gs, FieldX + 1.5f, FieldZ);

            w.Mp = 9; w.Vigor = w.MaxVigor; float ag = w.Vigor;
            StringAssert.Contains("mana", gs.Handle(1, $"SKILL 2 {slime.Id}"));
            Assert.AreEqual(9, w.Mp); Assert.AreEqual(ag, w.Vigor);

            w.Mp = 10; w.Vigor = 9;
            StringAssert.Contains("vigor", gs.Handle(1, $"SKILL 2 {slime.Id}"));
            Assert.AreEqual(10, w.Mp); Assert.AreEqual(9, w.Vigor, 0.001f);

            // mana exata: sai e gasta tudo
            w.Vigor = w.MaxVigor;
            StringAssert.StartsWith("OK", gs.Handle(1, $"SKILL 2 {slime.Id}"));
            gs.Tick(0.05f);
            Assert.AreEqual(0, w.Mp);
        }

        [Test]
        public void ManaGoneOnTheWayCancelsTheSkillWithoutSpending()
        {
            var gs = NewServer();
            var w = Hero(gs, 1, CharacterClass.Warden);
            w.X = FieldX; w.Z = FieldZ;
            var slime = Slime(gs, FieldX + 1.5f, FieldZ);
            w.Mp = 10; w.Vigor = w.MaxVigor;
            StringAssert.StartsWith("OK", gs.Handle(1, $"SKILL 2 {slime.Id}"));
            w.Mp = 5;                                                    // gastou antes do golpe sair
            float ag = w.Vigor;
            gs.Tick(0.05f);
            Assert.AreEqual(5, w.Mp, "não gasta mana");
            Assert.That(w.Vigor, Is.GreaterThanOrEqualTo(ag - 0.001f), "nem AG");
            Assert.IsTrue(gs.DrainOutbox(1)!.Any(l => l.Contains("Mana insuficiente")));
        }

        [Test]
        public void ALearnedSkillWhoseRequirementIsNoLongerMetDoesNotFire()
        {
            var gs = NewServer();
            var a = Hero(gs, 1, CharacterClass.Arcanist);
            a.Stats.Energy = 40;
            a.LearnSkill(36);                                            // Centelha Rubra: energia 40
            a.X = FieldX; a.Z = FieldZ;
            var slime = Slime(gs, FieldX + 3, FieldZ);
            a.Stats.Energy = 39;
            a.Mp = 50;
            StringAssert.Contains("energia 40", gs.Handle(1, $"SKILL 36 {slime.Id}"));
            Assert.AreEqual(50, a.Mp);

            // aceita com 40 e perde o requisito antes de o golpe sair: não sai
            a.Stats.Energy = 40;
            StringAssert.StartsWith("OK", gs.Handle(1, $"SKILL 36 {slime.Id}"));
            a.Stats.Energy = 39;
            gs.Tick(0.05f);
            Assert.AreEqual(50, a.Mp, "a skill não saiu nem gastou mana");
            Assert.IsFalse(gs.DrainOutbox(1)!.Any(l => l.StartsWith($"@EV HIT;{a.Id};{slime.Id};") && l.EndsWith(";36")));
        }

        [Test]
        public void TwoBannersOfTheSameKindGiveOnlyTheBiggestAndDifferentKindsAdd()
        {
            var gs = NewServer();
            var weak = Hero(gs, 1, CharacterClass.Commander);
            var strong = Hero(gs, 2, CharacterClass.Commander);
            var ally = Hero(gs, 3, CharacterClass.Ranger);
            weak.Stats.Energy = 200; strong.Stats.Energy = 400; weak.Stats.Command = 300; strong.Stats.Command = 600;
            foreach (var c in new[] { weak, strong }) { c.Stats.Strength = 200; c.Mp = c.MaxMp; c.Vigor = c.MaxVigor; }
            gs.Handle(1, $"PARTY INVITE {strong.Name}"); gs.Handle(2, "PARTY ACCEPT");
            gs.Handle(1, $"PARTY INVITE {ally.Name}"); gs.Handle(3, "PARTY ACCEPT");
            strong.X = weak.X + 1; strong.Z = weak.Z;
            ally.X = weak.X + 2; ally.Z = weak.Z;

            StringAssert.StartsWith("OK", gs.Handle(1, "SKILL 17 0"));
            StringAssert.StartsWith("OK", gs.Handle(2, "SKILL 17 0"));
            gs.Tick(0.05f);
            Assert.AreEqual(2, gs.Banners.Count);
            Assert.AreEqual(15 + (600 / 25 + 400 / 30) / 4, ally.AuraDamagePercent, "vale só o maior, não a soma");

            // tipos diferentes somam: o do vento junta velocidade ao dano
            for (int i = 0; i < 20; i++) gs.Tick(0.05f);
            weak.Mp = weak.MaxMp; weak.Vigor = weak.MaxVigor;
            StringAssert.StartsWith("OK", gs.Handle(1, "SKILL 20 0"));
            gs.Tick(0.05f);
            Assert.AreEqual(15 + (600 / 25 + 400 / 30) / 4, ally.AuraDamagePercent);
            Assert.AreEqual(20 + (300 / 25 + 200 / 30) / 10, ally.AuraSpeedPercent);
        }

        [Test]
        public void CommanderSkills_AskForTheCommandOfTheMuSkill_AndBannersGrowWithCommandUpToTheCap()
        {
            // Arrange: Comandante com energia para a Fúria, mas comando inicial (25)
            var gs = NewServer();
            var com = Hero(gs, 1, CharacterClass.Commander);
            com.Stats.Energy = 200; com.Stats.Strength = 200; com.Mp = com.MaxMp; com.Vigor = com.MaxVigor;

            // Act + Assert: Fúria pede comando 300 (Aumento de Dano Crítico) e Cerco de Ferro 70 (Grito de Fogo), como no OpenMU
            StringAssert.Contains("requer comando 300", gs.Handle(1, "SKILL 17 0"));
            Assert.AreEqual(300, SkillCatalog.Find(17)!.ReqCommand);
            Assert.AreEqual(70, SkillCatalog.Find(21)!.ReqCommand);
            Assert.AreEqual(0, SkillCatalog.Find(19)!.ReqCommand, "a Muralha é do Kezor: sem comando");
            StringAssert.Contains("comando 300", SkillCatalog.Find(17)!.RequirementText());
            com.Stats.Command = 300;
            StringAssert.StartsWith("OK", gs.Handle(1, "SKILL 17 0"));

            // tetos: com comando e energia no máximo a aura para em +50% de dano, +100 de defesa e +35% de velocidade
            Assert.AreEqual(SkillDefinition.BannerDamageCap, SkillDefinition.BannerValue(BuffKind.Damage, 15, 32767, 32767));
            Assert.AreEqual(SkillDefinition.BannerDefenseCap, SkillDefinition.BannerValue(BuffKind.Defense, 20, 32767, 32767));
            Assert.AreEqual(SkillDefinition.BannerSpeedCap, SkillDefinition.BannerValue(BuffKind.Speed, 20, 32767, 32767));
            Assert.AreEqual(36, SkillDefinition.BannerValue(BuffKind.Damage, 15, 1500, 800));
        }

        [Test]
        public void AreaSkillHitsOnlyMonstersInsideTheRadius()
        {
            var gs = NewServer();
            var a = Hero(gs, 1, CharacterClass.Arcanist, 200);
            a.Stats.Energy = 400; a.Mp = a.MaxMp;
            var inv = Hero(gs, 2, CharacterClass.Invoker);
            inv.Stats.Energy = 200; inv.Mp = inv.MaxMp;
            var bystander = Hero(gs, 3, CharacterClass.Warden);

            float tx = FieldX, tz = FieldZ;
            // tira de perto os monstros que já estão no lugar
            foreach (var m in gs.Monsters.Values.Where(m => m.MapId == 1 && MathK.Dist(m.X, m.Z, tx, tz) < 12)) { m.X += 40; }
            var target = Slime(gs, tx, tz);
            var near = Slime(gs, tx + 2, tz, target);                     // dentro do raio de 3,5
            var far = Slime(gs, tx + 6, tz, target, near);                // fora
            inv.X = tx - 3; inv.Z = tz + 3;
            StringAssert.StartsWith("OK", gs.Handle(2, "SKILL 23 0"));
            gs.Tick(0.05f);
            var echo = gs.Monsters.Values.Single(m => m.OwnerId == inv.Id);
            echo.X = tx + 1; echo.Z = tz;
            bystander.X = tx; bystander.Z = tz + 1;
            a.X = tx - 5; a.Z = tz;

            gs.DrainOutbox(1);
            StringAssert.StartsWith("OK", gs.Handle(1, $"SKILL 4 {target.Id}"));   // Chuva de Brasas, raio 3,5
            gs.Tick(0.05f);
            var hit = new HashSet<int>(gs.DrainOutbox(1)!.Where(l => l.StartsWith($"@EV HIT;{a.Id};") && l.EndsWith(";4"))
                                                        .Select(l => int.Parse(l.Split(';')[2])));
            Assert.IsTrue(hit.Contains(target.Id));
            Assert.IsTrue(hit.Contains(near.Id), "monstro dentro do raio");
            Assert.IsFalse(hit.Contains(far.Id), "monstro fora do raio");
            Assert.IsFalse(hit.Contains(echo.Id), "eco não");
            Assert.IsFalse(hit.Contains(bystander.Id), "herói não");
        }

        [Test]
        public void EchoesVanishWhenTheOwnerLeavesOrDies()
        {
            var gs = NewServer();
            var inv = Hero(gs, 1, CharacterClass.Invoker);
            inv.Stats.Energy = 200; inv.Mp = inv.MaxMp;
            inv.X = FieldX; inv.Z = FieldZ;
            StringAssert.StartsWith("OK", gs.Handle(1, "SKILL 23 0"));
            gs.Tick(0.05f);
            Assert.AreEqual(1, gs.Monsters.Values.Count(m => m.OwnerId == inv.Id));
            inv.Hp = 0;                                                  // morreu
            gs.Tick(0.05f);
            Assert.AreEqual(0, gs.Monsters.Values.Count(m => m.OwnerId == inv.Id), "some quando a dona morre");

            var inv2 = Hero(gs, 2, CharacterClass.Invoker);
            inv2.Stats.Energy = 200; inv2.Mp = inv2.MaxMp;
            inv2.X = FieldX; inv2.Z = FieldZ;
            StringAssert.StartsWith("OK", gs.Handle(2, "SKILL 23 0"));
            gs.Tick(0.05f);
            int id = inv2.Id;
            Assert.AreEqual(1, gs.Monsters.Values.Count(m => m.OwnerId == id));
            gs.Disconnect(2);                                            // saiu do jogo
            gs.Tick(0.05f);
            Assert.AreEqual(0, gs.Monsters.Values.Count(m => m.OwnerId == id), "some quando a dona sai");
        }
    }
}
