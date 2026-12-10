using System;
using System.Collections.Generic;

namespace Kezor.Core.World
{
    /// <summary>
    /// Brasalume v6: a capital do Vale em três terraços num morro, montada pelo caminho de chegada (design/levels/vale-capital-v6.md).
    /// Quem chega pela estrada do sul vê o Farol da Brasa emoldurado entre as torres do portão; dentro, a rua sobe pela escadaria
    /// até a Praça da Fonte (terraço do meio, com os serviços em volta) e dali ao terraço do Farol, onde fica o mirante.
    /// Coordenadas relativas à Fonte (x leste, z norte). O servidor só usa o plano (muros de arrimo e muralha viram colisão);
    /// o cliente usa <see cref="GroundHeight"/> para erguer o terreno e as peças.
    /// </summary>
    public static class CityLayout
    {
        /// <summary>Terraço de baixo (estábulos e oficinas): |x| ≤ HalfX, z de SouthZ até Edge12.</summary>
        public const float HalfX = 60f, SouthZ = -58f, Edge12 = -22f;
        /// <summary>Terraço do meio (Praça da Fonte): |x| ≤ HalfX, z de Edge12 até Edge23.</summary>
        public const float Edge23 = 22f;
        /// <summary>Terraço do Farol: |x| ≤ TopHalfX, z de Edge23 até NorthZ.</summary>
        public const float TopHalfX = 36f, NorthZ = 58f;
        /// <summary>Altura do chão de cada terraço (m).</summary>
        public const float H1 = 3f, H2 = 8f, H3 = 16f;
        /// <summary>Portões leste e oeste do terraço de baixo (z do eixo); o sul fica em x = 0.</summary>
        public const float SideGateZ = -40f;
        /// <summary>Meia largura do vão de cada portão (o Portao4 em escala 1,4).</summary>
        public const float GateHalf = 2.8f * MapDefinition.WallScale;
        /// <summary>Comprimento da rampa de fora de cada portão (sobe do chão até o terraço de baixo).</summary>
        public const float RampLength = 15f;
        /// <summary>Escadaria da praça: |x| ≤ Stair1Half, z de Stair1Z até Edge12 (sobe de H1 a H2).</summary>
        public const float Stair1Half = 5f, Stair1Z = -34f;
        /// <summary>Escadaria do Farol: |x| ≤ Stair2Half, z de Stair2Z até Edge23 (sobe de H2 a H3).</summary>
        public const float Stair2Half = 3.5f, Stair2Z = 10f;
        /// <summary>Raio da Praça da Fonte (35 m de diâmetro).</summary>
        public const float PlazaRadius = 17.5f;
        /// <summary>Farol da Brasa: centro (z) e meia medida da base quadrada.</summary>
        public const float BeaconZ = 44f, BeaconHalf = 6f;
        /// <summary>Mirante, na beira do terraço do Farol, olhando para o portão sul.</summary>
        public const float LookoutX = 22f, LookoutZ = 26f;
        /// <summary>Meia espessura da muralha de fora (Muralha4 em escala 1,4) e dos muros de arrimo.</summary>
        public const float OuterHalfThickness = 1.3f * MapDefinition.WallScale, RetainHalfThickness = 0.8f;

        /// <summary>Trecho reto de muro (relativo à Fonte): chão de baixo, topo e se é muralha de fora (Muralha4) ou muro de arrimo.</summary>
        public readonly struct WallRun
        {
            public readonly float X0, Z0, X1, Z1, Bottom, Top;
            public readonly bool Outer;
            public WallRun(float x0, float z0, float x1, float z1, float bottom, float top, bool outer)
            { X0 = x0; Z0 = z0; X1 = x1; Z1 = z1; Bottom = bottom; Top = top; Outer = outer; }
            /// <summary>Meia espessura do trecho.</summary>
            public float HalfThickness => Outer ? OuterHalfThickness : RetainHalfThickness;
        }

        /// <summary>Portões (x, z relativos e direção para fora).</summary>
        public static readonly (float X, float Z, float OutX, float OutZ)[] Gates =
        {
            (0f, SouthZ, 0f, -1f), (HalfX, SideGateZ, 1f, 0f), (-HalfX, SideGateZ, -1f, 0f),
        };

        /// <summary>Torres redondas nos cantos da muralha e dos terraços (Torre4 na escala <see cref="TowerScale"/>).</summary>
        public static readonly (float X, float Z)[] Towers =
        {
            (-HalfX, SouthZ), (HalfX, SouthZ), (-HalfX, Edge12), (HalfX, Edge12), (-HalfX, Edge23), (HalfX, Edge23), (-TopHalfX, NorthZ), (TopHalfX, NorthZ),
        };
        /// <summary>Escala do Torre4 nos cantos e raio de colisão correspondente (3,6 m por unidade de escala).</summary>
        public const float TowerScale = 1.1f, TowerRadius = 3.6f * TowerScale;

        /// <summary>Todos os muros da cidade (muralha de fora, beiras dos terraços e as laterais das escadarias).</summary>
        public static readonly WallRun[] Walls = BuildWalls();

        private static WallRun[] BuildWalls()
        {
            float g = GateHalf, top1 = H1 + 5f;
            var w = new List<WallRun>
            {
                // muralha de fora do terraço de baixo (sul, leste e oeste), com os três portões
                new WallRun(-HalfX, SouthZ, -g, SouthZ, 0f, top1, true), new WallRun(g, SouthZ, HalfX, SouthZ, 0f, top1, true),
                new WallRun(HalfX, SouthZ, HalfX, SideGateZ - g, 0f, top1, true), new WallRun(HalfX, SideGateZ + g, HalfX, Edge12, 0f, top1, true),
                new WallRun(-HalfX, SouthZ, -HalfX, SideGateZ - g, 0f, top1, true), new WallRun(-HalfX, SideGateZ + g, -HalfX, Edge12, 0f, top1, true),
                // beira do terraço do meio para fora (leste, oeste e as pontas do norte) e do terraço do Farol
                new WallRun(HalfX, Edge12, HalfX, Edge23, 0f, H2 + 1.2f, false), new WallRun(-HalfX, Edge12, -HalfX, Edge23, 0f, H2 + 1.2f, false),
                new WallRun(-HalfX, Edge23, -TopHalfX, Edge23, 0f, H2 + 1.2f, false), new WallRun(TopHalfX, Edge23, HalfX, Edge23, 0f, H2 + 1.2f, false),
                new WallRun(TopHalfX, Edge23, TopHalfX, NorthZ, 0f, H3 + 1.2f, false), new WallRun(-TopHalfX, Edge23, -TopHalfX, NorthZ, 0f, H3 + 1.2f, false),
                new WallRun(-TopHalfX, NorthZ, TopHalfX, NorthZ, 0f, H3 + 1.2f, false),
                // arrimo entre o terraço de baixo e a praça, com o vão da escadaria, e as laterais da escadaria
                new WallRun(-HalfX, Edge12, -Stair1Half, Edge12, H1, H2 + 1f, false), new WallRun(Stair1Half, Edge12, HalfX, Edge12, H1, H2 + 1f, false),
                new WallRun(-Stair1Half, Stair1Z, -Stair1Half, Edge12, H1, H2 + 1f, false), new WallRun(Stair1Half, Stair1Z, Stair1Half, Edge12, H1, H2 + 1f, false),
                // arrimo entre a praça e o terraço do Farol, com o vão da escadaria, e as laterais dela
                new WallRun(-TopHalfX, Edge23, -Stair2Half, Edge23, H2, H3 + 1f, false), new WallRun(Stair2Half, Edge23, TopHalfX, Edge23, H2, H3 + 1f, false),
                new WallRun(-Stair2Half, Stair2Z, -Stair2Half, Edge23, H2, H3 + 1f, false), new WallRun(Stair2Half, Stair2Z, Stair2Half, Edge23, H2, H3 + 1f, false),
            };
            return w.ToArray();
        }

        /// <summary>True se o ponto (relativo) está dentro da cidade ou numa das rampas dos portões.</summary>
        public static bool Inside(float dx, float dz) => OnTerraces(dx, dz) || OnRamp(dx, dz, out _);

        private static bool OnTerraces(float dx, float dz) =>
            (Math.Abs(dx) <= HalfX && dz >= SouthZ && dz < Edge23) || (Math.Abs(dx) <= TopHalfX && dz >= Edge23 && dz <= NorthZ);

        private static bool OnRamp(float dx, float dz, out float h)
        {
            h = 0f;
            if (Math.Abs(dx) <= GateHalf && dz < SouthZ && dz >= SouthZ - RampLength) { h = H1 * (1f - (SouthZ - dz) / RampLength); return true; }
            float ax = Math.Abs(dx);
            if (Math.Abs(dz - SideGateZ) <= GateHalf && ax > HalfX && ax <= HalfX + RampLength) { h = H1 * (1f - (ax - HalfX) / RampLength); return true; }
            return false;
        }

        /// <summary>
        /// Altura do chão projetada (m) num ponto relativo à Fonte: o terraço, a escadaria (rampa contínua) ou a rampa do portão.
        /// Fora da cidade devolve 0 (o cliente usa o relevo dele).
        /// </summary>
        public static float GroundHeight(float dx, float dz)
        {
            if (Math.Abs(dx) <= Stair1Half && dz >= Stair1Z && dz < Edge12) return H1 + (H2 - H1) * (dz - Stair1Z) / (Edge12 - Stair1Z);
            if (Math.Abs(dx) <= Stair2Half && dz >= Stair2Z && dz < Edge23) return H2 + (H3 - H2) * (dz - Stair2Z) / (Edge23 - Stair2Z);
            if (Math.Abs(dx) <= TopHalfX && dz >= Edge23 && dz <= NorthZ) return H3;
            if (Math.Abs(dx) <= HalfX && dz >= Edge12 && dz < Edge23) return H2;
            if (Math.Abs(dx) <= HalfX && dz >= SouthZ && dz < Edge12) return H1;
            return OnRamp(dx, dz, out float h) ? h : 0f;
        }

        /// <summary>Distância (m) de um ponto relativo até o contorno da cidade; 0 dentro dela.</summary>
        public static float OutsideDistance(float dx, float dz)
        {
            if (Inside(dx, dz)) return 0f;
            float ax = Math.Abs(dx);
            float d1x = Math.Max(0f, ax - HalfX), d1z = Math.Max(0f, Math.Max(SouthZ - dz, dz - Edge23));
            float d2x = Math.Max(0f, ax - TopHalfX), d2z = Math.Max(0f, Math.Max(Edge23 - dz, dz - NorthZ));
            return (float)Math.Min(Math.Sqrt(d1x * d1x + d1z * d1z), Math.Sqrt(d2x * d2x + d2z * d2z));
        }

        /// <summary>Retângulos de colisão de cada trecho de muro (em mundo, com a cidade centrada em cx, cz).</summary>
        public static IEnumerable<ObstacleBox> WallBoxes(float cx, float cz)
        {
            foreach (var w in Walls)
            {
                float t = w.HalfThickness;
                float x0 = Math.Min(w.X0, w.X1), x1 = Math.Max(w.X0, w.X1), z0 = Math.Min(w.Z0, w.Z1), z1 = Math.Max(w.Z0, w.Z1);
                float hx = (x1 - x0) / 2f + (x1 > x0 ? 0f : t), hz = (z1 - z0) / 2f + (z1 > z0 ? 0f : t);
                yield return new ObstacleBox(cx + (x0 + x1) / 2f, cz + (z0 + z1) / 2f, hx, hz, 0f);
            }
            // torres dos portões (as do Portao4, dos dois lados do vão)
            foreach (var (gx, gz, ox, oz) in Gates)
                foreach (var s in new[] { -1f, 1f })
                {
                    float tx = -oz, tz = ox;   // ao longo do muro
                    yield return new ObstacleBox(cx + gx + tx * s * MapDefinition.GateTowerOffset, cz + gz + tz * s * MapDefinition.GateTowerOffset,
                        Math.Abs(tx) > 0 ? MapDefinition.GateTowerHalfW : MapDefinition.GateTowerHalfD,
                        Math.Abs(tz) > 0 ? MapDefinition.GateTowerHalfW : MapDefinition.GateTowerHalfD, 0f);
                }
        }
    }
}
