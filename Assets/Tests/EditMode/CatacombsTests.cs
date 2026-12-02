// Story: production/epics/catacumbas-de-ossario/story-001-mapa-e-monstros.md (design/gdd/map-catacombs.md, Acceptance Criteria)
// Mapa 6 de masmorra (120–160): salões e corredores, portal leste da Escarpa, /warp CATACUMBAS, quatro monstros e o Arquiconde.
#nullable enable
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Server;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class CatacombsTests
    {
        private static GameServer NewServer() =>
            new GameServer(new SystemRandom(1), options: new ServerOptions { AllowGm = true, AutosaveSeconds = 0, EventFirstDelay = 99999 });

        [Test]
        public void Catacombs_AreADungeon_WithEveryHallReachableFromTheAtrium()
        {
            // Arrange
            var m = MapDefinition.CreateAll()[MapDefinition.CatacombsId];
            var pf = new Pathfinder(m);

            // Assert: números do GDD
            Assert.AreEqual(120, m.MinLevel);
            Assert.AreEqual(400_000, m.WarpCost);
            Assert.AreEqual("CATACUMBAS", m.WarpCode);
            Assert.AreEqual(11, m.Floors.Count);
            // fora dos retângulos é parede
            Assert.IsTrue(m.IsBlocked(35, 40), "entre o corredor sul e o átrio não há chão");
            // cada salão com monstros se alcança a pé do átrio
            foreach (var g in m.Spawns)
            {
                Assert.IsTrue(m.Floors.Any(f => f.Contains(g.X, g.Z, 0f)), $"{g.Monster.Name} nasce no chão");
                Assert.IsNotNull(pf.Find(m.RespawnX, m.RespawnZ, g.X, g.Z), $"caminho do átrio até {g.Monster.Name}");
            }
        }

        [Test]
        public void Monsters_FollowTheBandsOfTheDesign_AndTheBossIsAMapBoss()
        {
            var m = MapDefinition.CreateAll()[MapDefinition.CatacombsId];
            var defs = m.Spawns.Select(g => g.Monster).ToList();

            CollectionAssert.AreEqual(new[] { 124, 134, 144, 152, 158 }, defs.Select(d => d.Level).ToArray());
            Assert.IsTrue(defs.All(d => d.Level >= 120 && d.Level <= 160));
            var boss = MonsterCatalog.OssuaryArchcount;
            Assert.IsTrue(boss.Boss);
            Assert.AreEqual(4, boss.GuaranteedRunes);
            Assert.AreEqual(300, boss.RespawnSeconds);
            Assert.AreEqual(1, m.Spawns.Single(g => g.Monster == boss).Count);
            Assert.IsNotEmpty(boss.SpecialDrops);
            foreach (var d in defs) Assert.AreSame(d, MonsterCatalog.Get(d.Id), "registrado no catálogo");
        }

        [Test]
        public void Level134_NeedsAbout47ShroudKillsPerLevel()
        {
            // exp média por abate = BaseExpFor × 1,25 (sorteio de 1,0 a 1,5), sem grupo e taxa 1
            double perKill = GameServer.BaseExpFor(134, MonsterCatalog.WanderingShroud.Level) * 1.25;
            double kills = Character.ExpToNext(134) / perKill;
            Assert.That(kills, Is.InRange(40.0, 55.0));
        }

        [Test]
        public void EscarpaPortal_NeedsLevel120_AndLeadsToTheAtrium_AndBack()
        {
            // Arrange: herói nível 119 em cima do portal leste da Escarpa
            var gs = NewServer();
            gs.Handle(1, "CREATE Coveiro GUA");
            gs.Handle(1, "GM LEVEL 119");
            var c = gs.GetCharacter(1)!;
            var escarpa = gs.MapOf(MapDefinition.EscarpId);
            var portal = escarpa.Portals.Single(p => p.TargetMap == MapDefinition.CatacombsId);
            c.MapId = escarpa.Id; c.X = portal.X; c.Z = portal.Z;

            // Act + Assert: abaixo do 120 fica na Escarpa
            for (int i = 0; i < 30; i++) gs.Tick(0.1f);
            Assert.AreEqual(MapDefinition.EscarpId, c.MapId);

            // nível 120 entra no átrio
            gs.Handle(1, "GM LEVEL 120");
            c.X = portal.X; c.Z = portal.Z;
            for (int i = 0; i < 30; i++) gs.Tick(0.1f);
            Assert.AreEqual(MapDefinition.CatacombsId, c.MapId);
            Assert.IsFalse(gs.MapOf(c.MapId).IsBlocked(c.X, c.Z));

            // e o portal do átrio volta à Escarpa
            var back = gs.MapOf(MapDefinition.CatacombsId).Portals.Single(p => p.TargetMap == MapDefinition.EscarpId);
            Assert.AreEqual(MapDefinition.EscarpId, back.TargetMap);
            c.X = back.X; c.Z = back.Z;
            for (int i = 0; i < 30; i++) gs.Tick(0.1f);
            Assert.AreEqual(MapDefinition.EscarpId, c.MapId);
        }

        [Test]
        public void WarpCatacumbas_Costs400k_AndNeedsLevel120()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Atalho GUA");
            var c = gs.GetCharacter(1)!;
            StringAssert.Contains("CATACUMBAS", gs.Handle(1, "WARP"));
            gs.Handle(1, "GM LEVEL 119"); c.Gold = 1_000_000;
            StringAssert.StartsWith("ERR", gs.Handle(1, "WARP CATACUMBAS"));
            gs.Handle(1, "GM LEVEL 120");

            StringAssert.StartsWith("OK", gs.Handle(1, "WARP CATACUMBAS"));

            Assert.AreEqual(MapDefinition.CatacombsId, c.MapId);
            Assert.AreEqual(600_000, c.Gold);
        }
    }
}
