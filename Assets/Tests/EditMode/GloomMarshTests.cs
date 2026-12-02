// Story: production/epics/pantano-lugubre/story-001-mapa-e-monstros.md (design/gdd/map-gloom-marsh.md, Acceptance Criteria)
// Mapa 9 aberto (250–300): brejo escuro com a ilha do Afogador no leste, portal atrás do Templo de Sal, /warp LUGUBRE.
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
    public class GloomMarshTests
    {
        private static GameServer NewServer() =>
            new GameServer(new SystemRandom(1), options: new ServerOptions { AllowGm = true, AutosaveSeconds = 0, EventFirstDelay = 99999 });

        [Test]
        public void Marsh_HasTheNumbersOfTheDesign_AndEveryCampIsReachable()
        {
            // Arrange
            var m = MapDefinition.CreateAll()[MapDefinition.GloomMarshId];
            var pf = new Pathfinder(m);

            // Assert
            Assert.AreEqual(250, m.MinLevel);
            Assert.AreEqual(1_400_000, m.WarpCost);
            Assert.AreEqual("LUGUBRE", m.WarpCode);
            Assert.AreEqual(170f, m.Size);
            foreach (var g in m.Spawns)
            {
                Assert.IsFalse(m.IsBlocked(g.X, g.Z), $"{g.Monster.Name} nasce em chão livre");
                Assert.IsNotNull(pf.Find(m.RespawnX, m.RespawnZ, g.X, g.Z), $"caminho da chegada até {g.Monster.Name}");
            }
        }

        [Test]
        public void IsleRing_IsClosed_ExceptAtTheTwoPassages()
        {
            // Arrange: pontos no anel a cada 15°
            var m = MapDefinition.CreateAll()[MapDefinition.GloomMarshId];
            Assert.AreEqual(10, m.Obstacles.Count(o => Math.Abs(MathK.Dist(o.X, o.Z, MapDefinition.IsleX, MapDefinition.IsleZ) - MapDefinition.IsleRingRadius) < 0.01f));

            for (int deg = 0; deg < 360; deg += 15)
            {
                double a = deg * Math.PI / 180;
                float x = MapDefinition.IsleX + MapDefinition.IsleRingRadius * (float)Math.Cos(a), z = MapDefinition.IsleZ + MapDefinition.IsleRingRadius * (float)Math.Sin(a);
                bool passage = MapDefinition.IslePassages.Contains(deg);
                // Assert: livre só no meio das passagens; entre duas poças vizinhas o anel é fechado
                Assert.AreEqual(!passage, m.IsBlocked(x, z), $"anel em {deg}°");
            }
        }

        [Test]
        public void Monsters_FollowTheBandsOfTheDesign_AndTheDrownerIsAMapBoss()
        {
            var m = MapDefinition.CreateAll()[MapDefinition.GloomMarshId];
            var defs = m.Spawns.Select(g => g.Monster).Distinct().ToList();

            CollectionAssert.AreEqual(new[] { 256, 268, 280, 292, 298 }, defs.Select(d => d.Level).ToArray());
            var boss = MonsterCatalog.AncientDrowner;
            Assert.IsTrue(boss.Boss);
            Assert.AreEqual(4, boss.GuaranteedRunes);
            Assert.AreEqual(300, boss.RespawnSeconds);
            var spawn = m.Spawns.Single(g => g.Monster == boss);
            Assert.AreEqual(1, spawn.Count);
            Assert.AreEqual(0f, MathK.Dist(spawn.X, spawn.Z, MapDefinition.IsleX, MapDefinition.IsleZ), 0.01f, "no meio da ilha");
            foreach (var d in defs) Assert.AreSame(d, MonsterCatalog.Get(d.Id), "registrado no catálogo");
        }

        // até o 256 o ritmo é o dos mapas anteriores (~44 abates); depois, a parcela 1000·(N−247)·(N−256)² da curva do MU
        // (progression.md) deixa cada nível mais lento de propósito, e a fórmula de exp por abate não compensa.
        [TestCase(256, 40.0, 55.0)]
        [TestCase(280, 80.0, 90.0)]
        [TestCase(292, 115.0, 130.0)]
        public void HeroOfTheMonsterLevel_KillsPerLevel_FollowTheMuCurve(int level, double min, double max)
        {
            double perKill = GameServer.BaseExpFor(level, level) * 1.25;
            double kills = Character.ExpToNext(level) / perKill;
            Assert.That(kills, Is.InRange(min, max));
        }

        [Test]
        public void DunesPortal_StaysOutOfTheTyrantAggro_AndIsReachable()
        {
            var dunes = MapDefinition.CreateAll()[MapDefinition.SaltDunesId];
            var marsh = MapDefinition.CreateAll()[MapDefinition.GloomMarshId];
            var boss = dunes.Spawns.Single(g => g.Monster == MonsterCatalog.CrimsonSaltTyrant);
            var toMarsh = dunes.Portals.Single(p => p.TargetMap == MapDefinition.GloomMarshId);
            var back = marsh.Portals.Single(p => p.TargetMap == MapDefinition.SaltDunesId);
            float reach = MonsterCatalog.CrimsonSaltTyrant.AggroRange + boss.Radius;

            Assert.Greater(MathK.Dist(toMarsh.X, toMarsh.Z, boss.X, boss.Z), reach);
            Assert.Greater(MathK.Dist(back.TargetX, back.TargetZ, boss.X, boss.Z), reach);
            Assert.IsFalse(dunes.IsBlocked(back.TargetX, back.TargetZ));
            Assert.Greater(MathK.Dist(back.TargetX, back.TargetZ, toMarsh.X, toMarsh.Z), toMarsh.Radius);
            Assert.IsNotNull(new Pathfinder(dunes).Find(dunes.RespawnX, dunes.RespawnZ, toMarsh.X, toMarsh.Z), "a pé, contornando o templo");
        }

        [Test]
        public void DunesPortal_NeedsLevel250_AndLeadsToTheMarsh_AndBack()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Brejeiro GUA");
            gs.Handle(1, "GM LEVEL 249");
            var c = gs.GetCharacter(1)!;
            var dunes = gs.MapOf(MapDefinition.SaltDunesId);
            var portal = dunes.Portals.Single(p => p.TargetMap == MapDefinition.GloomMarshId);
            c.MapId = dunes.Id; c.X = portal.X; c.Z = portal.Z;

            for (int i = 0; i < 30; i++) gs.Tick(0.1f);
            Assert.AreEqual(MapDefinition.SaltDunesId, c.MapId);

            gs.Handle(1, "GM LEVEL 250");
            c.X = portal.X; c.Z = portal.Z;
            for (int i = 0; i < 30; i++) gs.Tick(0.1f);
            Assert.AreEqual(MapDefinition.GloomMarshId, c.MapId);
            Assert.IsFalse(gs.MapOf(c.MapId).IsBlocked(c.X, c.Z));

            var back = gs.MapOf(MapDefinition.GloomMarshId).Portals.Single(p => p.TargetMap == MapDefinition.SaltDunesId);
            c.X = back.X; c.Z = back.Z;
            for (int i = 0; i < 30; i++) gs.Tick(0.1f);
            Assert.AreEqual(MapDefinition.SaltDunesId, c.MapId);
        }

        [Test]
        public void WarpLugubre_Costs1400k_AndNeedsLevel250()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Atalho GUA");
            var c = gs.GetCharacter(1)!;
            gs.Handle(1, "GM LEVEL 249"); c.Gold = 2_000_000;
            StringAssert.StartsWith("ERR", gs.Handle(1, "WARP LUGUBRE"));
            gs.Handle(1, "GM LEVEL 250");

            StringAssert.StartsWith("OK", gs.Handle(1, "WARP LUGUBRE"));

            Assert.AreEqual(MapDefinition.GloomMarshId, c.MapId);
            Assert.AreEqual(600_000, c.Gold);
        }
    }
}
