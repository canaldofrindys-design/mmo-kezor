// Story: production/epics/dunas-de-sal-rubro/story-001-mapa-e-monstros.md (design/gdd/map-salt-dunes.md, Acceptance Criteria)
// Mapa 8 aberto (200–250): deserto de sal com o Templo de Sal no leste, portal atrás do cume do Pico, /warp DUNAS, quatro monstros e o Tirano.
#nullable enable
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Server;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class SaltDunesTests
    {
        private static GameServer NewServer() =>
            new GameServer(new SystemRandom(1), options: new ServerOptions { AllowGm = true, AutosaveSeconds = 0, EventFirstDelay = 99999 });

        [Test]
        public void Dunes_HaveTheNumbersOfTheDesign_AndEveryCampIsReachable()
        {
            // Arrange
            var m = MapDefinition.CreateAll()[MapDefinition.SaltDunesId];
            var pf = new Pathfinder(m);

            // Assert
            Assert.AreEqual(200, m.MinLevel);
            Assert.AreEqual(900_000, m.WarpCost);
            Assert.AreEqual("DUNAS", m.WarpCode);
            Assert.AreEqual(160f, m.Size);
            foreach (var g in m.Spawns)
            {
                Assert.IsFalse(m.IsBlocked(g.X, g.Z), $"{g.Monster.Name} nasce em chão livre");
                Assert.IsNotNull(pf.Find(m.RespawnX, m.RespawnZ, g.X, g.Z), $"caminho da chegada até {g.Monster.Name}");
            }
        }

        [Test]
        public void Temple_HasFourWalls_WithAPassageInTheMiddleOfEachSide()
        {
            // Arrange
            var m = MapDefinition.CreateAll()[MapDefinition.SaltDunesId];
            float cx = MapDefinition.TempleX, cz = MapDefinition.TempleZ, h = MapDefinition.TempleHalf;

            // Assert: 8 trechos de muralha; o meio de cada lado é passagem, e um passo ao lado dela é muro
            Assert.AreEqual(8, m.Boxes.Count);
            foreach (var (x, z, sx, sz) in new[] { (cx, cz - h, 1f, 0f), (cx, cz + h, 1f, 0f), (cx - h, cz, 0f, 1f), (cx + h, cz, 0f, 1f) })
            {
                Assert.IsFalse(m.IsBlocked(x, z), $"passagem em ({x}, {z})");
                Assert.IsTrue(m.IsBlocked(x + sx * 5f, z + sz * 5f), $"muro ao lado da passagem ({x}, {z})");
            }
            // os cantos são fechados (só se entra pelas passagens)
            Assert.IsTrue(m.IsBlocked(cx - h, cz - h));
            Assert.IsTrue(m.IsBlocked(cx + h, cz + h));
        }

        [Test]
        public void Monsters_FollowTheBandsOfTheDesign_AndTheTyrantIsAMapBoss()
        {
            var m = MapDefinition.CreateAll()[MapDefinition.SaltDunesId];
            var defs = m.Spawns.Select(g => g.Monster).Distinct().ToList();

            CollectionAssert.AreEqual(new[] { 206, 218, 230, 242, 248 }, defs.Select(d => d.Level).ToArray());
            var boss = MonsterCatalog.CrimsonSaltTyrant;
            Assert.IsTrue(boss.Boss);
            Assert.AreEqual(4, boss.GuaranteedRunes);
            Assert.AreEqual(300, boss.RespawnSeconds);
            var spawn = m.Spawns.Single(g => g.Monster == boss);
            Assert.AreEqual(1, spawn.Count);
            Assert.AreEqual(0f, MathK.Dist(spawn.X, spawn.Z, MapDefinition.TempleX, MapDefinition.TempleZ), 0.01f, "no centro do templo");
            foreach (var d in defs) Assert.AreSame(d, MonsterCatalog.Get(d.Id), "registrado no catálogo");
        }

        [TestCase(206)]
        [TestCase(230)]
        [TestCase(242)]
        public void HeroOfTheMonsterLevel_NeedsAbout45KillsPerLevel(int level)
        {
            double perKill = GameServer.BaseExpFor(level, level) * 1.25;
            double kills = Character.ExpToNext(level) / perKill;
            Assert.That(kills, Is.InRange(40.0, 55.0));
        }

        [Test]
        public void PeakPortal_StaysOutOfTheQueenAggro_AndTheArrivalIsFree()
        {
            var peak = MapDefinition.CreateAll()[MapDefinition.FrostPeakId];
            var dunes = MapDefinition.CreateAll()[MapDefinition.SaltDunesId];
            var queen = peak.Spawns.Single(g => g.Monster == MonsterCatalog.EternalFrostQueen);
            var toDunes = peak.Portals.Single(p => p.TargetMap == MapDefinition.SaltDunesId);
            var back = dunes.Portals.Single(p => p.TargetMap == MapDefinition.FrostPeakId);
            float reach = MonsterCatalog.EternalFrostQueen.AggroRange + queen.Radius;

            Assert.Greater(MathK.Dist(toDunes.X, toDunes.Z, queen.X, queen.Z), reach);
            Assert.Greater(MathK.Dist(back.TargetX, back.TargetZ, queen.X, queen.Z), reach);
            Assert.IsFalse(peak.IsBlocked(back.TargetX, back.TargetZ));
            Assert.IsFalse(peak.IsBlocked(toDunes.X, toDunes.Z));
            Assert.Greater(MathK.Dist(back.TargetX, back.TargetZ, toDunes.X, toDunes.Z), toDunes.Radius);
            // o portal do Pico se alcança a pé da chegada do Pico (passa pelo cume ou contorna o anel)
            Assert.IsNotNull(new Pathfinder(peak).Find(peak.RespawnX, peak.RespawnZ, toDunes.X, toDunes.Z));
        }

        [Test]
        public void PeakPortal_NeedsLevel200_AndLeadsToTheDunes_AndBack()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Beduino GUA");
            gs.Handle(1, "GM LEVEL 199");
            var c = gs.GetCharacter(1)!;
            var peak = gs.MapOf(MapDefinition.FrostPeakId);
            var portal = peak.Portals.Single(p => p.TargetMap == MapDefinition.SaltDunesId);
            c.MapId = peak.Id; c.X = portal.X; c.Z = portal.Z;

            for (int i = 0; i < 30; i++) gs.Tick(0.1f);
            Assert.AreEqual(MapDefinition.FrostPeakId, c.MapId);

            gs.Handle(1, "GM LEVEL 200");
            c.X = portal.X; c.Z = portal.Z;
            for (int i = 0; i < 30; i++) gs.Tick(0.1f);
            Assert.AreEqual(MapDefinition.SaltDunesId, c.MapId);
            Assert.IsFalse(gs.MapOf(c.MapId).IsBlocked(c.X, c.Z));

            var back = gs.MapOf(MapDefinition.SaltDunesId).Portals.Single(p => p.TargetMap == MapDefinition.FrostPeakId);
            c.X = back.X; c.Z = back.Z;
            for (int i = 0; i < 30; i++) gs.Tick(0.1f);
            Assert.AreEqual(MapDefinition.FrostPeakId, c.MapId);
        }

        [Test]
        public void WarpDunas_Costs900k_AndNeedsLevel200()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Atalho GUA");
            var c = gs.GetCharacter(1)!;
            gs.Handle(1, "GM LEVEL 199"); c.Gold = 1_000_000;
            StringAssert.StartsWith("ERR", gs.Handle(1, "WARP DUNAS"));
            gs.Handle(1, "GM LEVEL 200");

            StringAssert.StartsWith("OK", gs.Handle(1, "WARP DUNAS"));

            Assert.AreEqual(MapDefinition.SaltDunesId, c.MapId);
            Assert.AreEqual(100_000, c.Gold);
        }

        [Test]
        public void RoadmapMonsters_InformativeExperience_MatchesTheFormula()
        {
            // o campo Experience é só informativo (a exp vem de BaseExpFor), mas não pode mentir para quem lê a tabela
            foreach (var d in MonsterCatalog.All.Where(d => d.Level >= 120))
                Assert.AreEqual(GameServer.BaseExpFor(d.Level, d.Level), d.Experience, 1.0, d.Name);
        }
    }
}
