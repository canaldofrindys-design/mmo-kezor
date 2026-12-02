// Story: production/epics/cidadela-partida/story-001-mapa-e-monstros.md (design/gdd/map-broken-citadel.md, Acceptance Criteria)
// Mapa 10 de masmorra (300–400): salões e corredores em ruínas, portal no Pântano Lúgubre, /warp CIDADELA, cinco monstros e o Rei Partido.
#nullable enable
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Server;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class BrokenCitadelTests
    {
        private static GameServer NewServer() =>
            new GameServer(new SystemRandom(1), options: new ServerOptions { AllowGm = true, AutosaveSeconds = 0, EventFirstDelay = 99999 });

        [Test]
        public void Citadel_IsADungeon_WithEveryHallReachableFromTheCourtyard()
        {
            // Arrange
            var m = MapDefinition.CreateAll()[MapDefinition.BrokenCitadelId];
            var pf = new Pathfinder(m);

            // Assert
            Assert.AreEqual(300, m.MinLevel);
            Assert.AreEqual(2_000_000, m.WarpCost);
            Assert.AreEqual("CIDADELA", m.WarpCode);
            Assert.AreEqual(13, m.Floors.Count);
            Assert.IsTrue(m.IsBlocked(90, 40), "entre o Quartel e os Juízes não há chão");
            foreach (var g in m.Spawns)
            {
                Assert.IsTrue(m.Floors.Any(f => f.Contains(g.X, g.Z, 0f)), $"{g.Monster.Name} nasce no chão");
                Assert.IsFalse(m.IsBlocked(g.X, g.Z), $"{g.Monster.Name} nasce fora das colunas");
                Assert.IsNotNull(pf.Find(m.RespawnX, m.RespawnZ, g.X, g.Z), $"caminho do pátio até {g.Monster.Name}");
            }
        }

        [Test]
        public void Monsters_FollowTheBandsOfTheDesign_AndTheKingIsAMapBoss()
        {
            var m = MapDefinition.CreateAll()[MapDefinition.BrokenCitadelId];
            var defs = m.Spawns.Select(g => g.Monster).ToList();

            CollectionAssert.AreEqual(new[] { 310, 330, 350, 370, 388, 398 }, defs.Select(d => d.Level).ToArray());
            Assert.IsTrue(defs.All(d => d.Level >= 300 && d.Level < Character.MaxLevel));
            var boss = MonsterCatalog.BrokenKing;
            Assert.IsTrue(boss.Boss);
            Assert.AreEqual(4, boss.GuaranteedRunes);
            Assert.AreEqual(300, boss.RespawnSeconds);
            Assert.AreEqual(1, m.Spawns.Single(g => g.Monster == boss).Count);
            foreach (var d in defs) Assert.AreSame(d, MonsterCatalog.Get(d.Id), "registrado no catálogo");
        }

        // a curva do MU (parcela do 256+) deixa cada nível do 300 ao 400 bem mais lento; o GDD mostra os números
        [TestCase(310, 180.0, 200.0)]
        [TestCase(350, 360.0, 390.0)]
        [TestCase(388, 545.0, 580.0)]
        public void HeroOfTheMonsterLevel_KillsPerLevel_FollowTheMuCurve(int level, double min, double max)
        {
            double perKill = GameServer.BaseExpFor(level, level) * 1.25;
            double kills = Character.ExpToNext(level) / perKill;
            Assert.That(kills, Is.InRange(min, max));
        }

        [Test]
        public void MarshPortal_StaysAwayFromTheIsle_AndIsReachable()
        {
            var marsh = MapDefinition.CreateAll()[MapDefinition.GloomMarshId];
            var boss = marsh.Spawns.Single(g => g.Monster == MonsterCatalog.AncientDrowner);
            var toCitadel = marsh.Portals.Single(p => p.TargetMap == MapDefinition.BrokenCitadelId);
            var back = MapDefinition.CreateAll()[MapDefinition.BrokenCitadelId].Portals.Single();
            float reach = MonsterCatalog.AncientDrowner.AggroRange + boss.Radius;

            Assert.Greater(MathK.Dist(toCitadel.X, toCitadel.Z, boss.X, boss.Z), reach);
            Assert.Greater(MathK.Dist(back.TargetX, back.TargetZ, boss.X, boss.Z), reach);
            Assert.IsFalse(marsh.IsBlocked(back.TargetX, back.TargetZ));
            Assert.IsFalse(marsh.IsBlocked(toCitadel.X, toCitadel.Z));
            Assert.Greater(MathK.Dist(back.TargetX, back.TargetZ, toCitadel.X, toCitadel.Z), toCitadel.Radius);
            Assert.IsNotNull(new Pathfinder(marsh).Find(marsh.RespawnX, marsh.RespawnZ, toCitadel.X, toCitadel.Z));
        }

        [Test]
        public void MarshPortal_NeedsLevel300_AndLeadsToTheCourtyard_AndBack()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Ruineiro GUA");
            gs.Handle(1, "GM LEVEL 299");
            var c = gs.GetCharacter(1)!;
            var marsh = gs.MapOf(MapDefinition.GloomMarshId);
            var portal = marsh.Portals.Single(p => p.TargetMap == MapDefinition.BrokenCitadelId);
            c.MapId = marsh.Id; c.X = portal.X; c.Z = portal.Z;

            for (int i = 0; i < 30; i++) gs.Tick(0.1f);
            Assert.AreEqual(MapDefinition.GloomMarshId, c.MapId);

            gs.Handle(1, "GM LEVEL 300");
            c.X = portal.X; c.Z = portal.Z;
            for (int i = 0; i < 30; i++) gs.Tick(0.1f);
            Assert.AreEqual(MapDefinition.BrokenCitadelId, c.MapId);
            Assert.IsFalse(gs.MapOf(c.MapId).IsBlocked(c.X, c.Z));

            var back = gs.MapOf(MapDefinition.BrokenCitadelId).Portals.Single();
            c.X = back.X; c.Z = back.Z;
            for (int i = 0; i < 30; i++) gs.Tick(0.1f);
            Assert.AreEqual(MapDefinition.GloomMarshId, c.MapId);
        }

        [Test]
        public void WarpCidadela_Costs2M_AndNeedsLevel300()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Atalho GUA");
            var c = gs.GetCharacter(1)!;
            gs.Handle(1, "GM LEVEL 299"); c.Gold = 2_500_000;
            StringAssert.StartsWith("ERR", gs.Handle(1, "WARP CIDADELA"));
            gs.Handle(1, "GM LEVEL 300");

            StringAssert.StartsWith("OK", gs.Handle(1, "WARP CIDADELA"));

            Assert.AreEqual(MapDefinition.BrokenCitadelId, c.MapId);
            Assert.AreEqual(500_000, c.Gold);
        }

        [Test]
        public void Roadmap_EveryMapLeadsToTheNext_FromTheValeToTheCitadel()
        {
            // a corrente do roteiro: Escarpa → Catacumbas → Pico → Dunas → Lúgubre → Cidadela, cada portal com o nível do mapa seguinte
            var all = MapDefinition.CreateAll();
            int[] chain = { MapDefinition.EscarpId, MapDefinition.CatacombsId, MapDefinition.FrostPeakId, MapDefinition.SaltDunesId, MapDefinition.GloomMarshId, MapDefinition.BrokenCitadelId };
            int[] bands = { 80, 120, 160, 200, 250, 300 };
            for (int i = 0; i < chain.Length; i++)
            {
                Assert.AreEqual(bands[i], all[chain[i]].MinLevel, all[chain[i]].Name);
                if (i + 1 < chain.Length) Assert.AreEqual(1, all[chain[i]].Portals.Count(p => p.TargetMap == chain[i + 1]), $"{all[chain[i]].Name} → {all[chain[i + 1]].Name}");
                if (i > 0) Assert.AreEqual(1, all[chain[i]].Portals.Count(p => p.TargetMap == chain[i - 1]), $"{all[chain[i]].Name} volta");
            }
        }
    }
}
