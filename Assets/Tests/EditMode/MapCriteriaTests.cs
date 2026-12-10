// Story: production/epics/mapas-e-portais/story-001-portal-e-passo-na-vila.md
// Critérios testáveis de design/gdd/maps-and-events.md §8 que já valem no código atual. Só testes: se um falhar, é bug.
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.Net;
using Kezor.Core.Server;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class MapCriteriaTests
    {
        private static GameServer NewServer() =>
            new GameServer(new SystemRandom(42), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999 });

        private static void Run(GameServer gs, float seconds, float dt = 0.05f)
        {
            for (float t = 0; t < seconds; t += dt) gs.Tick(dt);
        }

        private static Character Hero(GameServer gs, int level)
        {
            gs.Handle(1, "CREATE Viajante GUA");
            if (level > 1) gs.Handle(1, $"GM LEVEL {level}");
            var c = gs.GetCharacter(1)!;
            Assert.AreEqual(level, c.Level);
            return c;
        }

        [Test]
        public void LevelNineteenIsRefusedAtTheSwampPortalWithAMessage()
        {
            var gs = NewServer();
            var c = Hero(gs, 19);
            var portal = gs.Map.Portals.First(p => p.TargetMap == MapDefinition.SwampId);
            Run(gs, 2.1f);
            gs.DrainOutbox(1);
            c.X = portal.X; c.Z = portal.Z;
            Run(gs, 0.1f);
            Assert.AreEqual(MapDefinition.ValeId, c.MapId);
            var outbox = gs.DrainOutbox(1)!;
            Assert.IsTrue(outbox.Any(l => l.Contains("exige nível 20")), "sem a mensagem de nível: " + string.Join(" | ", outbox));
        }

        [Test]
        public void LevelTwentyCrossesAndCannotGoBackBeforeTwoSeconds()
        {
            var gs = NewServer();
            var c = Hero(gs, 20);
            var portal = gs.Map.Portals.First(p => p.TargetMap == MapDefinition.SwampId);
            Run(gs, 2.1f);
            c.X = portal.X; c.Z = portal.Z;
            Run(gs, 0.1f);
            Assert.AreEqual(MapDefinition.SwampId, c.MapId);

            // pisa logo no portal de volta: nada acontece antes de 2 s
            var back = gs.MapOf(MapDefinition.SwampId).Portals.First(p => p.TargetMap == MapDefinition.ValeId);
            c.X = back.X; c.Z = back.Z;
            Run(gs, 1.8f);
            Assert.AreEqual(MapDefinition.SwampId, c.MapId, "voltou antes de 2 s");
            Run(gs, 0.4f);
            Assert.AreEqual(MapDefinition.ValeId, c.MapId, "depois de 2 s o portal de volta funciona");
        }

        /// <summary>Anda 1 s em linha reta para o leste a partir de (x, z) e devolve quantos metros andou.</summary>
        private static float WalkOneSecond(GameServer gs, Character c, float x, float z)
        {
            c.X = x; c.Z = z;
            gs.Handle(1, $"MOVE {Protocol.F(x + 30)} {Protocol.F(z)}");
            Run(gs, 1f);
            return c.X - x;
        }

        [Test]
        public void TownPaceIsCappedAndOutsideIsNormalSpeed()
        {
            var gs = NewServer();
            var c = Hero(gs, 1);
            var map = gs.Map;
            float inside = WalkOneSecond(gs, c, map.SafeX + MapDefinition.FountainRadius + 2, map.SafeZ);   // na clareira, logo a leste da Fonte
            Assert.IsTrue(map.InSafeZone(c.X, c.Z));
            Assert.That(inside, Is.LessThanOrEqualTo(GameServer.TownWalkSpeed + 0.06f));
            Assert.AreEqual(GameServer.DistanceFromRest(GameServer.TownWalkSpeed, 1f), inside, 0.2f);   // 1 s saindo parado

            float ox = map.SafeX + map.SafeRadius + 4;                      // fora da área segura, ainda antes dos portais
            Assert.IsFalse(map.InSafeZone(ox, map.SafeZ));
            float outside = WalkOneSecond(gs, c, ox, map.SafeZ);
            Assert.AreEqual(GameServer.DistanceFromRest(c.MoveSpeed, 1f), outside, 0.3f);
            Assert.AreEqual(ClassDefinition.BaseRunSpeed, c.MoveSpeed, 0.01f);
        }

        [Test]
        public void MountedHeroHasNoTownLimit()
        {
            var gs = NewServer();
            var c = Hero(gs, 60);
            var wolf = new Item(ItemDatabase.EmberWolf);
            Assert.IsTrue(c.Inventory.TryAdd(wolf, out var slot));
            Assert.IsTrue(c.Equip(slot, out var err), err);
            StringAssert.StartsWith("OK", gs.Handle(1, "MOUNT"));
            float d = WalkOneSecond(gs, c, gs.Map.SafeX + 4, gs.Map.SafeZ);
            Assert.That(d, Is.GreaterThan(GameServer.DistanceFromRest(GameServer.TownWalkSpeed, 1f) * 1.3f), "montado na vila não fica no trote");
            Assert.AreEqual(GameServer.DistanceFromRest(c.MoveSpeed, 1f), d, 0.4f);
        }
    }
}
