using Kezor.Core.Visual;
using UnityEngine;
using Kezor.Core.World;

namespace Kezor.Client
{
    /// <summary>
    /// Santuário da Vigília (mapa 11; design/gdd/event-vigil.md §3.1 e §3.6): pátio plano de pedra queimada cercado por uma muralha
    /// baixa, a Pira acesa no centro, quatro braseiros e os três arcos de portão (norte, leste e sul) por onde saem as ondas. A colisão
    /// vem de <see cref="MapDefinition.VigilSanctum"/>; aqui só se desenha.
    /// </summary>
    public static partial class WorldBuilder
    {
        private const float VigilYardHalf = 34f;   // muralha baixa do pátio (só visual: a borda do mapa já fecha)

        private static float VigilHeight(float x, float z)
        {
            float h = (Mathf.PerlinNoise(x * 0.3f + 1.7f, z * 0.3f + 4.2f) - 0.5f) * 0.08f;   // lajes levemente desniveladas
            float edge = Mathf.Max(Mathf.Abs(x - MapDefinition.PyreX), Mathf.Abs(z - MapDefinition.PyreZ)) - VigilYardHalf;
            if (edge > 0) h += Mathf.Pow(edge / 6f, 1.4f) * 4f;                              // encosta de rocha atrás da muralha
            return h;
        }

        private static Color VigilColor(float x, float z, float h, float slope, float rnd, out Vector4 w)
        {
            var stone = Color.Lerp(KezorLook.Hex(KezorPalette.SantuarioVigilia.Pedra[0]), KezorLook.Hex(KezorPalette.SantuarioVigilia.Pedra[1]), rnd);
            var ash = KezorLook.Hex(KezorPalette.SantuarioVigilia.Cinza);
            float d = Vector2.Distance(new Vector2(x, z), new Vector2(MapDefinition.PyreX, MapDefinition.PyreZ));
            // cinza espalhada em volta da Pira e manchas pelo pátio; trilhas mais claras dos portões ao centro
            float soot = Mathf.Max(Mathf.InverseLerp(12f, 4f, d) * 0.7f, Smooth(0.62f, 0.78f, Mathf.PerlinNoise(x * 0.09f + 2f, z * 0.09f + 8f)) * 0.4f);
            float trail = 0f;
            foreach (var (gx, gz) in MapDefinition.VigilGates)
            {
                var a = new Vector2(gx, gz); var b = new Vector2(MapDefinition.PyreX, MapDefinition.PyreZ); var p = new Vector2(x, z);
                float t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude);
                trail = Mathf.Max(trail, Mathf.InverseLerp(2.4f, 1.2f, Vector2.Distance(p, a + (b - a) * t)));
            }
            var c = Color.Lerp(stone, ash, soot);
            c = Color.Lerp(c, stone * 1.25f, trail * 0.6f);
            w = new Vector4(0, 0.15f, 0.6f + trail * 0.3f, 0.25f + slope * 0.6f);
            return c;
        }

        private static void BuildVigil(Transform parent)
        {
            BuildTerrain(parent);
            var b = new MeshBuilder();
            var rnd = new System.Random(1145);
            var stoneA = KezorLook.Hex(KezorPalette.SantuarioVigilia.Pedra[0]);
            var stoneB = KezorLook.Hex(KezorPalette.SantuarioVigilia.Pedra[1]);
            var iron = KezorLook.Hex(KezorPalette.SantuarioVigilia.Ferro);
            var flame = KezorLook.Hex(KezorPalette.SantuarioVigilia.Chama);
            var core = KezorLook.Hex(KezorPalette.SantuarioVigilia.Nucleo);
            float cx = MapDefinition.PyreX, cz = MapDefinition.PyreZ, r = MapDefinition.PyreRadius;

            // Pira: modelo do Blender (kezor_vigilia.py) com degraus de blocos, bacia de ferro, toras e fogo; sem ele,
            // três degraus de pedra, a bacia de ferro e as chamas em cones (emissivas)
            var pyre = ModelLibrary.Instantiate("Environment/PiraVigilia", "Pira da Vigília", parent);
            if (pyre != null) pyre.transform.localPosition = new Vector3(cx, 0f, cz);
            else BuildPyreProcedural(b, rnd, cx, cz, r, stoneA, stoneB, iron, flame, core);
            b.Ring(new Vector3(cx, 0.03f, cz), r + 2.5f, r + 3.0f, 32, KezorLook.Glow(flame, 0.35f));
            LocalLights.Add(new Vector3(cx, 4f, cz), flame, 16f);


            // braseiros (os obstáculos pequenos) e a muralha baixa: modelos do Blender numa malha só (o braseiro de tripé do
            // kezor_gotico2.py e o bloco de muro do kezor_muretas.py, tingido para a pedra do santuário); sem eles, cilindros e caixas
            var brazPf = Env("BraseiroGotico"); var wallPf = Env("BlocoMuroBaixo");
            var batch = new StaticBatch();
            var wallTint = new Color(0.72f, 0.64f, 0.6f);
            foreach (var o in _map.Obstacles)
            {
                if (o.R >= 2f) continue;
                if (brazPf != null)
                {
                    float k = Mathf.Clamp(o.R / 0.8f, 0.8f, 1.4f);
                    batch.Add(brazPf, Matrix4x4.TRS(new Vector3(o.X, 0f, o.Z), Quaternion.Euler(0, (o.X * 31f + o.Z * 17f) % 360f, 0), Vector3.one * k), Color.white);
                    b.Cone(new Vector3(o.X, 1.4f * k, o.Z), o.R * 0.5f, 1.0f, 5, KezorLook.Glow(flame, 0.8f));
                    LocalLights.Add(new Vector3(o.X, 2f * k, o.Z), flame, 7f);
                    continue;
                }
                b.Cylinder(new Vector3(o.X, 0f, o.Z), o.R * 0.5f, o.R * 0.3f, 1.1f, 8, iron);
                b.Cylinder(new Vector3(o.X, 1.1f, o.Z), o.R * 0.5f, o.R * 0.9f, 0.4f, 8, iron);
                b.Cone(new Vector3(o.X, 1.45f, o.Z), o.R * 0.6f, 1.1f, 5, KezorLook.Glow(flame, 0.8f));
                LocalLights.Add(new Vector3(o.X, 2f, o.Z), flame, 7f);
            }

            // muralha baixa em blocos, com vão nos três portões e no oeste (chegada e portal)
            float half = VigilYardHalf;
            for (int side = 0; side < 4; side++)
                for (float t = -half; t < half; t += 2f)
                {
                    float x = side == 0 ? cx + t + 1f : side == 1 ? cx + t + 1f : side == 2 ? cx - half : cx + half;
                    float z = side == 0 ? cz - half : side == 1 ? cz + half : cz + t + 1f;
                    bool gap = Mathf.Abs(side < 2 ? x - cx : z - cz) < 4f;   // vão no meio de cada lado
                    if (gap) continue;
                    float h = 1.6f + (float)rnd.NextDouble() * 0.9f;
                    if (wallPf != null)
                    {   // bloco de 2 × 1,2 × 2 m: esticado na altura sorteada, girado 90° nos lados leste/oeste
                        var rot = Quaternion.Euler(0, side < 2 ? 0f : 90f, 0);
                        batch.Add(wallPf, Matrix4x4.TRS(new Vector3(x, 0f, z), rot, new Vector3(1.01f, h / 2f, 1f)), ((int)t & 2) == 0 ? wallTint : wallTint * 1.1f);
                        continue;
                    }
                    var size = side < 2 ? new Vector3(2.02f, h, 1.2f) : new Vector3(1.2f, h, 2.02f);
                    b.Box(new Vector3(x, h / 2f, z), size, ((int)t & 2) == 0 ? stoneA : stoneB, stoneB);
                }

            // arcos dos portões das ondas: modelo do Blender (vão ao longo de X, girado 90° nos portões leste/oeste); sem ele,
            // dois pilares, a viga e uma brasa no topo
            foreach (var (gx, gz) in MapDefinition.VigilGates)
            {
                bool ns = Mathf.Abs(gx - cx) < 1f;   // portão norte/sul: o vão corre em X
                float px = ns ? cx : (gx > cx ? cx + half : cx - half), pz = ns ? (gz > cz ? cz + half : cz - half) : cz;
                var off = ns ? new Vector3(3.6f, 0, 0) : new Vector3(0, 0, 3.6f);
                var basePos = new Vector3(px, 0, pz);
                var arch = ModelLibrary.Instantiate("Environment/ArcoVigilia", "Arco da Vigília", parent);
                if (arch != null)
                {
                    arch.transform.localPosition = basePos;
                    if (!ns) arch.transform.localRotation = Quaternion.Euler(0, 90, 0);
                    LocalLights.Add(basePos + Vector3.up * 6.4f, flame, 8f);
                    continue;
                }
                b.Box(basePos + off + Vector3.up * 2.6f, new Vector3(1.4f, 5.2f, 1.4f), stoneB, stoneA);
                b.Box(basePos - off + Vector3.up * 2.6f, new Vector3(1.4f, 5.2f, 1.4f), stoneB, stoneA);
                b.Box(basePos + Vector3.up * 5.6f, ns ? new Vector3(8.8f, 0.9f, 1.6f) : new Vector3(1.6f, 0.9f, 8.8f), stoneA, stoneB);
                b.Gem(basePos + Vector3.up * 6.6f, 0.45f, 1.1f, KezorLook.Glow(flame, 0.7f));
                LocalLights.Add(basePos + Vector3.up * 5f, flame, 8f);
            }
            // suportes de armas encostados na muralha do oeste, dos dois lados da chegada (de frente para o pátio), e restos de luta
            // das ondas anteriores nos cantos e junto às muralhas, fora do caminho dos portões (kezor_armas.py)
            var rack = Env("SuporteArmas"); var fallen = Env("ArmasCaidas");
            var props = new StaticBatch();
            if (rack != null)
                foreach (float dz in new[] { -9f, 9f })
                    props.Add(rack, new Vector3(cx - half + 3f, 0f, cz + dz), Quaternion.LookRotation(Vector3.right), Vector3.one, Color.white);
            if (fallen != null)
                foreach (var (fx, fz) in new[] { (-29f, -29f), (29f, -28f), (-28f, 29f), (29f, 29f), (-14f, -31f), (15f, 31f), (31f, -14f), (31f, 13f) })
                    props.Add(fallen, new Vector3(cx + fx, 0f, cz + fz), Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0), Vector3.one * 1.1f, Color.white);
            if (props.VertexCount > 0) props.Build("Santuário da Vigília — armas (Blender)", parent);
            if (batch.VertexCount > 0) batch.Build("Santuário da Vigília — muralha e braseiros (Blender)", parent, occluder: true);
            KezorLook.MakeObject("Santuário da Vigília", b.ToMesh("vigil"), parent, occluder: true);
        }

        /// <summary>Pira procedural (sem o FBX): três degraus de pedra, a bacia de ferro e as chamas em cones emissivos.</summary>
        private static void BuildPyreProcedural(MeshBuilder b, System.Random rnd, float cx, float cz, float r, Color stoneA, Color stoneB,
                                                Color iron, Color flame, Color core)
        {
            b.Cylinder(new Vector3(cx, 0f, cz), r + 1.2f, r + 1.0f, 0.35f, 16, stoneB, stoneA);
            b.Cylinder(new Vector3(cx, 0.35f, cz), r + 0.5f, r + 0.3f, 0.35f, 16, stoneA, stoneB);
            b.Cylinder(new Vector3(cx, 0.7f, cz), r, r * 0.8f, 0.9f, 14, iron);
            for (int k = 0; k < 9; k++)
            {
                float a = k * 0.7f + (float)rnd.NextDouble(), rr = k == 0 ? 0f : r * (0.25f + 0.45f * (float)rnd.NextDouble());
                float h = k == 0 ? 4.2f : 1.6f + (float)rnd.NextDouble() * 1.8f;
                b.Cone(new Vector3(cx + Mathf.Cos(a) * rr, 1.5f, cz + Mathf.Sin(a) * rr), k == 0 ? 1.3f : 0.6f, h, 6, KezorLook.Glow(k % 3 == 0 ? core : flame, 0.85f));
            }
        }
    }
}
