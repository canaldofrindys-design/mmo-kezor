// Primeiro contato (player-journey.md, "O primeiro abate fora do portão"): o herói desperta na Fonte, ao sul da praça, e o portão
// mais perto é o sul. Lá fora tem que estar o Lodo (nível 2, não ataca), não o Lobo (nível 8): o grupo de Lobos mata um herói de nível 1 de
// qualquer classe (medição de 2026-12-02 em design/balance/primeira-hora.md).
using System;
using System.Linq;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class ValeFirstContactTests
    {
        static readonly MapDefinition Vale = MapDefinition.Brasalume();

        static float Dist(float ax, float az, float bx, float bz) => MathF.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));

        static (float X, float Z) NearestGate()
        {
            float c = MapDefinition.ValeCenter, w = MapDefinition.TownWallRadius;
            var gates = new[] { (c, c + w), (c, c - w), (c + w, c), (c - w, c) };
            return gates.OrderBy(g => Dist(g.Item1, g.Item2, Vale.RespawnX, Vale.RespawnZ)).First();
        }

        [Test]
        public void GroupNearestToTheRespawnGate_IsThePassiveSlime()
        {
            var gate = NearestGate();
            var nearest = Vale.Spawns.OrderBy(g => Dist(g.X, g.Z, gate.X, gate.Z)).First();
            Assert.AreEqual(MonsterCatalog.MossSlime, nearest.Monster, $"fora do portão mais perto da Fonte está {nearest.Monster.Name}");
        }

        [Test]
        public void NoAggressiveGroup_WaitsOutsideTheRespawnGate()
        {
            // Arrange: o caminho de quem sai do portão mais perto da Fonte, até 60 m para fora
            var gate = NearestGate();
            float c = MapDefinition.ValeCenter;
            float dx = (gate.X - c) / MapDefinition.TownWallRadius, dz = (gate.Z - c) / MapDefinition.TownWallRadius;

            // Act / Assert: nenhum grupo agressivo alcança essa reta com o raio do grupo mais o aggro
            foreach (var g in Vale.Spawns.Where(g => g.Monster.Aggressive))
                for (float s = 0; s <= 60; s += 2)
                    Assert.Greater(Dist(g.X, g.Z, gate.X + dx * s, gate.Z + dz * s), g.Radius + g.Monster.AggroRange,
                        $"{g.Monster.Name} a {s} m do portão");
        }
    }
}
