// Story: production/epics/pico-da-geada-eterna/story-001-mapa-e-monstros.md (design/gdd/map-frost-peak.md, Acceptance Criteria)
// Mapa 7 aberto (160–200): encosta gelada até o cume, portal no Salão do Trono das Catacumbas, /warp PICO, quatro monstros e a Rainha.
#nullable enable
using System;
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Server;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class FrostPeakTests
    {
        private static GameServer NewServer() =>
            new GameServer(new SystemRandom(1), options: new ServerOptions { AllowGm = true, AutosaveSeconds = 0, EventFirstDelay = 99999 });

        [Test]
        public void Peak_HasTheNumbersOfTheDesign_AndEveryCampIsReachable()
        {
            // Arrange
            var m = MapDefinition.CreateAll()[MapDefinition.FrostPeakId];
            var pf = new Pathfinder(m);

            // Assert
            Assert.AreEqual(160, m.MinLevel);
            Assert.AreEqual(600_000, m.WarpCost);
            Assert.AreEqual("PICO", m.WarpCode);
            Assert.AreEqual(0, m.Floors.Count, "mapa aberto, não masmorra");
            foreach (var g in m.Spawns)
            {
                Assert.IsFalse(m.IsBlocked(g.X, g.Z), $"{g.Monster.Name} nasce em chão livre");
                Assert.IsNotNull(pf.Find(m.RespawnX, m.RespawnZ, g.X, g.Z), $"caminho da chegada até {g.Monster.Name}");
            }
        }

        [Test]
        public void SummitRing_HasEightRocks_WithAWalkablePassageBetweenEachPair()
        {
            // Arrange
            var m = MapDefinition.CreateAll()[MapDefinition.FrostPeakId];
            var rocks = m.Obstacles.Where(o => Math.Abs(MathK.Dist(o.X, o.Z, MapDefinition.PeakX, MapDefinition.PeakZ) - MapDefinition.PeakRingRadius) < 0.01f).ToList();

            // Assert: 8 rochas e o meio de cada passagem é chão livre (dá para entrar no cume por qualquer lado)
            Assert.AreEqual(8, rocks.Count);
            for (int k = 0; k < 8; k++)
            {
                double a = 45 * k * Math.PI / 180;
                float x = MapDefinition.PeakX + MapDefinition.PeakRingRadius * (float)Math.Cos(a), z = MapDefinition.PeakZ + MapDefinition.PeakRingRadius * (float)Math.Sin(a);
                Assert.IsFalse(m.IsBlocked(x, z), $"passagem {k * 45}°");
            }
            // e a rocha bloqueia mesmo
            Assert.IsTrue(m.IsBlocked(rocks[0].X, rocks[0].Z));
        }

        [Test]
        public void Monsters_FollowTheBandsOfTheDesign_AndTheQueenIsAMapBoss()
        {
            var m = MapDefinition.CreateAll()[MapDefinition.FrostPeakId];
            var defs = m.Spawns.Select(g => g.Monster).Distinct().ToList();

            CollectionAssert.AreEqual(new[] { 164, 174, 184, 194, 198 }, defs.Select(d => d.Level).ToArray());
            var queen = MonsterCatalog.EternalFrostQueen;
            Assert.IsTrue(queen.Boss);
            Assert.AreEqual(4, queen.GuaranteedRunes);
            Assert.AreEqual(300, queen.RespawnSeconds);
            Assert.AreEqual(1, m.Spawns.Single(g => g.Monster == queen).Count);
            Assert.AreEqual(0f, MathK.Dist(m.Spawns.Single(g => g.Monster == queen).X, m.Spawns.Single(g => g.Monster == queen).Z, MapDefinition.PeakX, MapDefinition.PeakZ), 0.01f, "no cume");
            foreach (var d in defs) Assert.AreSame(d, MonsterCatalog.Get(d.Id), "registrado no catálogo");
        }

        [TestCase(164)]
        [TestCase(184)]
        [TestCase(194)]
        public void HeroOfTheMonsterLevel_NeedsAbout46KillsPerLevel(int level)
        {
            // exp média por abate = BaseExpFor × 1,25 (sorteio de 1,0 a 1,5), sem grupo e taxa 1
            double perKill = GameServer.BaseExpFor(level, level) * 1.25;
            double kills = Character.ExpToNext(level) / perKill;
            Assert.That(kills, Is.InRange(40.0, 55.0));
        }

        [Test]
        public void ThronePortal_StaysOutOfTheArchcountAggro()
        {
            // quem volta do Pico chega no Salão do Trono: não pode cair no aggro do Arquiconde parado no lugar dele
            var cat = MapDefinition.CreateAll()[MapDefinition.CatacombsId];
            var peak = MapDefinition.CreateAll()[MapDefinition.FrostPeakId];
            var boss = cat.Spawns.Single(g => g.Monster == MonsterCatalog.OssuaryArchcount);
            var toPeak = cat.Portals.Single(p => p.TargetMap == MapDefinition.FrostPeakId);
            var back = peak.Portals.Single(p => p.TargetMap == MapDefinition.CatacombsId);

            Assert.Greater(MathK.Dist(back.TargetX, back.TargetZ, boss.X, boss.Z), MonsterCatalog.OssuaryArchcount.AggroRange + boss.Radius);
            Assert.Greater(MathK.Dist(toPeak.X, toPeak.Z, boss.X, boss.Z), MonsterCatalog.OssuaryArchcount.AggroRange + boss.Radius);
            Assert.IsFalse(cat.IsBlocked(back.TargetX, back.TargetZ));
            Assert.Greater(MathK.Dist(back.TargetX, back.TargetZ, toPeak.X, toPeak.Z), toPeak.Radius, "a chegada não cai em cima do portal de ida");
        }

        [Test]
        public void CatacombsPortal_NeedsLevel160_AndLeadsToThePeak_AndBack()
        {
            // Arrange: herói nível 159 em cima do portal do Salão do Trono
            var gs = NewServer();
            gs.Handle(1, "CREATE Alpinista GUA");
            gs.Handle(1, "GM LEVEL 159");
            var c = gs.GetCharacter(1)!;
            var cat = gs.MapOf(MapDefinition.CatacombsId);
            var portal = cat.Portals.Single(p => p.TargetMap == MapDefinition.FrostPeakId);
            c.MapId = cat.Id; c.X = portal.X; c.Z = portal.Z;

            // Act + Assert: abaixo do 160 fica nas Catacumbas
            for (int i = 0; i < 30; i++) gs.Tick(0.1f);
            Assert.AreEqual(MapDefinition.CatacombsId, c.MapId);

            gs.Handle(1, "GM LEVEL 160");
            c.X = portal.X; c.Z = portal.Z;
            for (int i = 0; i < 30; i++) gs.Tick(0.1f);
            Assert.AreEqual(MapDefinition.FrostPeakId, c.MapId);
            Assert.IsFalse(gs.MapOf(c.MapId).IsBlocked(c.X, c.Z));

            var back = gs.MapOf(MapDefinition.FrostPeakId).Portals.Single(p => p.TargetMap == MapDefinition.CatacombsId);
            c.X = back.X; c.Z = back.Z;
            for (int i = 0; i < 30; i++) gs.Tick(0.1f);
            Assert.AreEqual(MapDefinition.CatacombsId, c.MapId);
        }

        [Test]
        public void WarpPico_Costs600k_AndNeedsLevel160()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Atalho GUA");
            var c = gs.GetCharacter(1)!;
            StringAssert.Contains("PICO", gs.Handle(1, "WARP"));
            gs.Handle(1, "GM LEVEL 159"); c.Gold = 1_000_000;
            StringAssert.StartsWith("ERR", gs.Handle(1, "WARP PICO"));
            gs.Handle(1, "GM LEVEL 160");

            StringAssert.StartsWith("OK", gs.Handle(1, "WARP PICO"));

            Assert.AreEqual(MapDefinition.FrostPeakId, c.MapId);
            Assert.AreEqual(400_000, c.Gold);
        }
    }
}
