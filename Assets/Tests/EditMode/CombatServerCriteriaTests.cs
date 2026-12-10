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
        public void AreaSkillHitsOnlyMonstersInsideTheRadius()
        {
            var gs = NewServer();
            var a = Hero(gs, 1, CharacterClass.Warden, 200);
            a.Stats.Strength = 600; a.Stats.Energy = 400; a.Mp = a.MaxMp; a.Vigor = a.MaxVigor;
            var bystander = Hero(gs, 3, CharacterClass.Warden);

            float tx = FieldX, tz = FieldZ;
            // tira de perto os monstros que já estão no lugar
            foreach (var m in gs.Monsters.Values.Where(m => m.MapId == 1 && MathK.Dist(m.X, m.Z, tx, tz) < 12)) { m.X += 40; }
            var target = Slime(gs, tx, tz);
            var near = Slime(gs, tx + 2, tz, target);                     // dentro do raio de 3,5
            var far = Slime(gs, tx + 6, tz, target, near);                // fora
            bystander.X = tx; bystander.Z = tz + 1;
            a.X = tx - 2.5f; a.Z = tz;

            gs.DrainOutbox(1);
            StringAssert.StartsWith("OK", gs.Handle(1, $"SKILL 35 {target.Id}"));   // Fúria Rúnica, raio 3,5
            gs.Tick(0.05f);
            var hit = new HashSet<int>(gs.DrainOutbox(1)!.Where(l => l.StartsWith($"@EV HIT;{a.Id};") && l.EndsWith(";35"))
                                                        .Select(l => int.Parse(l.Split(';')[2])));
            Assert.IsTrue(hit.Contains(target.Id));
            Assert.IsTrue(hit.Contains(near.Id), "monstro dentro do raio");
            Assert.IsFalse(hit.Contains(far.Id), "monstro fora do raio");
            Assert.IsFalse(hit.Contains(bystander.Id), "herói não");
        }

    }
}
