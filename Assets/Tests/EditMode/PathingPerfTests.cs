// Achado do soak de 10 min (2 canais × 100 bots em combate, 2026-12-01): ticks de até 340 ms na entrada, todos no laço dos
// heróis. Causas: A* refeito a cada tick para destino sem caminho e IsBlocked conferindo todos os obstáculos do mapa.
// Evidência: production/qa/evidence/soak-baseline.md. ADR-0014 (orçamento do tick).
using System;
using System.Collections.Generic;
using Kezor.Core;
using Kezor.Core.Server;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class PathingPerfTests
    {
        private const float C = MapDefinition.ValeCenter;

        /// <summary>A conferência antiga, obstáculo por obstáculo (referência para o índice novo).</summary>
        private static bool BruteBlocked(MapDefinition m, float x, float z)
        {
            if (m.Floors.Count > 0)
            {
                bool inside = false;
                foreach (var f in m.Floors) if (f.Contains(x, z, MapDefinition.BodyRadius)) { inside = true; break; }
                if (!inside) return true;
            }
            if (m.HasWall)
            {
                float dx = Math.Abs(x - m.SafeX), dz = Math.Abs(z - m.SafeZ), t = m.WallHalfThickness + MapDefinition.BodyRadius;
                if (Math.Abs(dx - m.WallRadius) < t && dz < m.WallRadius + t && dz > m.GateHalfWidth) return true;
                if (Math.Abs(dz - m.WallRadius) < t && dx < m.WallRadius + t && dx > m.GateHalfWidth) return true;
            }
            if (m.RiverX0 > 0 && m.InRiver(x, z, -0.6f) && !m.OnBridge(x, z)) return true;
            foreach (var o in m.Obstacles) if (MathK.Dist(x, z, o.X, o.Z) < o.R + MapDefinition.BodyRadius) return true;
            foreach (var b in m.Boxes) if (b.Contains(x, z, MapDefinition.BodyRadius)) return true;
            return false;
        }

        [Test]
        public void IsBlockedWithTheIndex_MatchesTheOldCheckOnEveryMap()
        {
            var rng = new Random(7);
            foreach (var m in MapDefinition.CreateAll().Values)
            {
                int differ = 0;
                for (int i = 0; i < 20000; i++)
                {
                    // inclui pontos um pouco fora do mapa (o índice prende nas bordas)
                    float x = (float)(rng.NextDouble() * (m.Size + 20) - 10), z = (float)(rng.NextDouble() * (m.Size + 20) - 10);
                    if (m.IsBlocked(x, z) != BruteBlocked(m, x, z)) differ++;
                }
                Assert.AreEqual(0, differ, m.Name);
            }
        }

        [Test]
        public void IsBlocked_SeesAnObstacleAddedAfterTheFirstQuery()
        {
            var m = MapDefinition.Brasalume();
            float x = C + 150, z = C + 150;
            Assert.IsFalse(m.IsBlocked(x, z));
            m.Obstacles.Add(new Obstacle(x, z, 2f));
            Assert.IsTrue(m.IsBlocked(x, z));
        }

        [Test]
        public void PathfinderReusingItsArrays_GivesTheSameAnswerTwice()
        {
            var m = MapDefinition.Brasalume();
            var p = new Pathfinder(m);
            var a = p.Find(C - 4.85f, C - 6.47f, C + 30f, C - 40f);
            var b = p.Find(C - 4.85f, C - 6.47f, C + 30f, C - 40f);
            Assert.IsNotNull(a);
            CollectionAssert.AreEqual(a, b);
            var last = a![a.Count - 1];
            Assert.AreEqual(C + 30f, last.x, 0.001f); Assert.AreEqual(C - 40f, last.z, 0.001f);   // na rua dos portões, no terraço de baixo
        }

        [Test]
        public void MoveToAPlaceWithoutPath_RunsTheSearchOnceNotEveryTick()
        {
            // Arrange: herói na clareira; o destino cai dentro da Fonte, sem caminho (achado no soak)
            var gs = new GameServer(new SystemRandom(1), options: new ServerOptions { EventFirstDelay = 99999 });
            StringAssert.StartsWith("OK", gs.Handle(1, "CREATE Andarilho GUA"));
            var c = gs.GetCharacter(1)!;
            c.X = C - 4.85f; c.Z = C - 6.47f;
            Assert.IsTrue(MapDefinition.Brasalume().IsBlocked(C + 0.5f, C + 0.5f), "o destino do teste é bloqueado (desde o cerco 011 a busca para ao lado dele)");

            // Act
            gs.Handle(1, $"MOVE {Protocol.F(C + 0.5f)} {Protocol.F(C + 0.5f)}");
            for (int i = 0; i < 60; i++) gs.Tick(0.033f);

            // Assert: uma busca (antes: uma por tick)
            Assert.LessOrEqual(gs.PathSearches, 2);
        }

        /// <summary>Mapa da batalha com os três portões de pé (o que o <c>SiegeField</c> faz no World 0).</summary>
        private static MapDefinition ClosedFortress()
        {
            var m = MapDefinition.CreateAll()[MapDefinition.FortressBattleId];
            m.ExtraBlocked = (x, z) => { for (int i = 0; i < 3; i++) if (FortressLayout.GateBox(i).Contains(x, z, MapDefinition.BodyRadius)) return true; return false; };
            return m;
        }

        [Test]
        public void TargetBehindClosedGates_IsRefusedWithoutSearching()
        {
            // Arrange: atacante fora da muralha, defensor no pátio de dentro (achado do soak do cerco, story 011: 5 ms por busca)
            var pf = new Pathfinder(ClosedFortress());

            // Act
            var path = pf.Find(91f, 26f, 101.6f, 120.8f);

            // Assert
            Assert.IsNull(path);
            Assert.AreEqual(0, pf.LastExpanded, "outra área ligada: nenhuma célula aberta");
            Assert.AreEqual(1, pf.Unreachable);
        }

        [Test]
        public void BlockedTarget_TheGate_EndsOnTheWalkersSide()
        {
            // Arrange: o portão externo fica entre a muralha; quem vem de fora e bate nele tem de parar do lado de fora
            var pf = new Pathfinder(ClosedFortress());
            var gate = FortressLayout.Gates[0];

            // Act: vindo quase de lado (a célula livre mais perto do centro do portão é a de dentro)
            var path = pf.Find(81f, 30.7f, gate.X, gate.Z);

            // Assert
            Assert.IsNotNull(path);
            var end = path![path.Count - 1];
            Assert.Less(end.z, gate.Z, "parou do lado de fora");
            Assert.Less(MathK.Dist(end.x, end.z, gate.X, gate.Z), 5f);
            Assert.Less(pf.LastExpanded, 500, "achou perto, sem varrer o mapa");
        }
    }
}
