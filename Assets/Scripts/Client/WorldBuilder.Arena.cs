using Kezor.Core.Visual;
using UnityEngine;
using Kezor.Core.World;

namespace Kezor.Client
{
    /// <summary>
    /// Arena do Crepúsculo (mapa 12; design/gdd/event-arena.md §3.1 e §3.6): fosso redondo de areia escura com borda de pedra, cinco
    /// colunas, arquibancada em degraus no oeste (a área segura), tochas e estandartes. O anel do crepúsculo é o
    /// <see cref="ArenaTwilight"/>, que segue o raio que o servidor manda. A colisão vem de <see cref="MapDefinition.TwilightArena"/>.
    /// </summary>
    public static partial class WorldBuilder
    {
        private const float ArenaPitRadius = MapDefinition.ArenaStartRadius + 2.5f;   // borda de pedra do fosso (visual)

        private static float ArenaHeight(float x, float z)
        {
            float d = Vector2.Distance(new Vector2(x, z), new Vector2(MapDefinition.ArenaX, MapDefinition.ArenaZ));
            float h = -0.6f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ArenaPitRadius + 1f, ArenaPitRadius - 1f, d));   // fosso afundado
            float edge = Mathf.Min(Mathf.Min(x, z), Mathf.Min(_map.Size - x, _map.Size - z));
            if (edge < 7f) h += Mathf.Pow((7f - edge) / 7f, 1.5f) * 6f;                                                   // paredões de rocha
            return h + (Mathf.PerlinNoise(x * 0.25f + 3f, z * 0.25f + 1f) - 0.5f) * 0.06f;
        }

        private static Color ArenaColor(float x, float z, float h, float slope, float rnd, out Vector4 w)
        {
            var sand = Color.Lerp(KezorLook.Hex(KezorPalette.ArenaCrepusculo.Areia[0]), KezorLook.Hex(KezorPalette.ArenaCrepusculo.Areia[1]), rnd);
            var stone = Color.Lerp(KezorLook.Hex(KezorPalette.ArenaCrepusculo.Pedra[0]), KezorLook.Hex(KezorPalette.ArenaCrepusculo.Pedra[1]), rnd);
            float d = Vector2.Distance(new Vector2(x, z), new Vector2(MapDefinition.ArenaX, MapDefinition.ArenaZ));
            float pit = Mathf.InverseLerp(ArenaPitRadius + 0.5f, ArenaPitRadius - 0.5f, d);
            float rocky = Mathf.InverseLerp(0.4f, 0.8f, slope);
            var c = Color.Lerp(stone, sand, pit * (1f - rocky));
            // marcas escuras de luta no centro do fosso
            c *= 1f - 0.12f * Smooth(0.6f, 0.8f, Mathf.PerlinNoise(x * 0.2f + 9f, z * 0.2f + 4f)) * pit;
            w = new Vector4(0, 0.5f * pit, 0.6f * (1f - pit), 0.2f + rocky * 0.7f);
            return c;
        }

        private static void BuildArena(Transform parent)
        {
            BuildTerrain(parent);
            var b = new MeshBuilder();
            var rnd = new System.Random(1212);
            var stoneA = KezorLook.Hex(KezorPalette.ArenaCrepusculo.Pedra[0]);
            var stoneB = KezorLook.Hex(KezorPalette.ArenaCrepusculo.Pedra[1]);
            var torch = KezorLook.Hex(KezorPalette.ArenaCrepusculo.Tocha);
            var banner = KezorLook.Hex(KezorPalette.ArenaCrepusculo.Estandarte);
            float cx = MapDefinition.ArenaX, cz = MapDefinition.ArenaZ;

            // mureta do fosso, degraus e estandartes: modelos do Blender (kezor_muretas.py) numa malha só, tingidos para a pedra
            // da arena; sem eles, as caixas e o pano procedurais de antes
            var wallPf = Env("BlocoMureta"); var wallCrack = Env("BlocoMuretaRachado") ?? wallPf;
            var seatPf = Env("DegrauArena"); var bannerPf = Env("EstandarteArena");
            var stoneTint = new Color(0.78f, 0.7f, 0.66f);
            var batch = new StaticBatch();

            // mureta do fosso em blocos, com a passagem do oeste (para a arquibancada)
            const int blocks = 44;
            for (int i = 0; i < blocks; i++)
            {
                float a = i * Mathf.PI * 2f / blocks;
                if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 180f)) < 14f) continue;
                var p = new Vector3(cx + Mathf.Cos(a) * ArenaPitRadius, 0f, cz + Mathf.Sin(a) * ArenaPitRadius);
                float h = 1.1f + (float)rnd.NextDouble() * 0.25f;
                if (wallPf != null)   // bloco de 0,9 × 1,2 × 3,3 m com a base no chão: desce 0,3 m como a caixa e estica na altura
                    batch.Add(i % 7 == 4 ? wallCrack! : wallPf, Matrix4x4.TRS(p + Vector3.down * 0.3f, Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0), new Vector3(1f, h / 1.2f, 1f)), stoneTint);
                else
                {
                    b.SetTRS(p, Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0), Vector3.one);
                    b.Box(new Vector3(0, h / 2f - 0.3f, 0), new Vector3(0.9f, h, 3.3f), (i & 1) == 0 ? stoneA : stoneB, stoneB);
                    b.ResetMatrix();
                }
                if (i % 6 == 3)
                {   // tocha na mureta: modelo do Blender (kezor_arena.py) ou haste e cone procedurais
                    var tg = ModelLibrary.Instantiate("Environment/TochaArena", "Tocha da Arena", parent);
                    if (tg != null) tg.transform.localPosition = p + Vector3.up * 0.8f;
                    else
                    {
                        b.Cylinder(p + Vector3.up * 0.8f, 0.12f, 0.1f, 1.6f, 6, KezorLook.Hex(KezorPalette.SantuarioVigilia.Ferro));
                        b.Cone(p + Vector3.up * 2.4f, 0.25f, 0.6f, 5, KezorLook.Glow(torch, 0.8f));
                    }
                    LocalLights.Add(p + Vector3.up * 2.6f, torch, 7f);
                }
            }

            // colunas do fosso (obstáculos do servidor): modelo do Blender (raio 1,3 m, tocha na frente virada para o centro);
            // sem ele, fuste em tambores e capitel
            foreach (var o in _map.Obstacles)
            {
                float y = Height(o.X, o.Z) - 0.1f;
                var col = ModelLibrary.Instantiate("Environment/ColunaArena", "Coluna da Arena", parent);
                if (col != null)
                {
                    col.transform.localPosition = new Vector3(o.X, y, o.Z);
                    col.transform.localScale = Vector3.one * (o.R / 1.3f);
                    var toCenter = new Vector3(cx - o.X, 0, cz - o.Z);
                    if (toCenter.sqrMagnitude > 0.01f) col.transform.localRotation = Quaternion.LookRotation(toCenter.normalized);
                    LocalLights.Add(new Vector3(o.X, y + 3.2f, o.Z) + toCenter.normalized * 1.8f, torch, 6f);
                    continue;
                }
                for (int k = 0; k < 4; k++)
                    b.Cylinder(new Vector3(o.X, y + k * 1.1f, o.Z), o.R * (1f - k * 0.04f), o.R * (0.96f - k * 0.04f), 1.08f, 8, (k & 1) == 0 ? stoneA : stoneB);
                b.Box(new Vector3(o.X, y + 4.6f, o.Z), new Vector3(o.R * 2.4f, 0.4f, o.R * 2.4f), stoneB, stoneA);
            }

            // arquibancada em três degraus, em arco atrás da área segura (oeste), com estandartes
            float sx = MapDefinition.StandsX, sz = MapDefinition.StandsZ;
            for (int tier = 0; tier < 3; tier++)
            {
                float r = MapDefinition.StandsRadius + 1.2f + tier * 1.6f;
                for (int i = 0; i < 14; i++)
                {
                    float a = Mathf.Lerp(100f, 260f, i / 13f) * Mathf.Deg2Rad;
                    var p = new Vector3(sx + Mathf.Cos(a) * r, 0f, sz + Mathf.Sin(a) * r);
                    if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(_map.Portals[0].X, _map.Portals[0].Z)) < 3f) continue;
                    float h = 0.5f + tier * 0.55f;
                    if (seatPf != null)
                    {
                        batch.Add(seatPf, Matrix4x4.TRS(p, Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0), new Vector3(1f, h, 1f)), tier == 1 ? stoneTint * 0.9f : stoneTint);
                        continue;
                    }
                    b.SetTRS(p, Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0), Vector3.one);
                    b.Box(new Vector3(0, h / 2f, 0), new Vector3(1.5f, h, 2.3f), tier == 1 ? stoneB : stoneA, stoneB);
                    b.ResetMatrix();
                }
            }
            foreach (var a in new[] { 120f, 240f })
            {
                float ar = a * Mathf.Deg2Rad, r = MapDefinition.StandsRadius + 5.6f;
                var p = new Vector3(sx + Mathf.Cos(ar) * r, 0f, sz + Mathf.Sin(ar) * r);
                if (bannerPf != null)
                {   // pano de frente para o centro da arquibancada
                    var face = new Vector3(sx - p.x, 0f, sz - p.z);
                    batch.Add(bannerPf, Matrix4x4.TRS(p, Quaternion.LookRotation(face.normalized), Vector3.one), Color.white);
                    continue;
                }
                b.Cylinder(p, 0.15f, 0.12f, 5f, 6, KezorLook.Hex(KezorPalette.SantuarioVigilia.Ferro));
                b.Box(p + new Vector3(0, 3.6f, 0), new Vector3(0.1f, 2.4f, 1.3f), banner);
            }
            b.Ring(new Vector3(sx, 0.04f, sz), MapDefinition.StandsRadius - 0.25f, MapDefinition.StandsRadius, 32, KezorLook.Glow(torch, 0.25f));
            if (batch.VertexCount > 0) batch.Build("Arena — muretas e arquibancada (Blender)", parent, occluder: true);
            // suportes de armas nas pontas da arquibancada, virados para ela, e restos de luta entre a mureta e os paredões
            // (kezor_armas.py; nada dentro do fosso)
            var rack = Env("SuporteArmas"); var fallen = Env("ArmasCaidas");
            var props = new StaticBatch();
            if (rack != null)
                foreach (float deg in new[] { 72f, 288f })
                {
                    float ar = deg * Mathf.Deg2Rad, rr = MapDefinition.StandsRadius + 2.6f;
                    var p = new Vector3(sx + Mathf.Cos(ar) * rr, 0f, sz + Mathf.Sin(ar) * rr);
                    p.y = ArenaHeight(p.x, p.z);
                    props.Add(rack, p, Quaternion.LookRotation(new Vector3(sx - p.x, 0f, sz - p.z).normalized), Vector3.one, Color.white);
                }
            if (fallen != null)
                foreach (var (fx, fz) in new[] { (56f, 9f), (56f, 55f), (22f, 54f), (22f, 10f) })
                    props.Add(fallen, new Vector3(fx, ArenaHeight(fx, fz), fz), Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0), Vector3.one * 1.1f, Color.white);
            if (props.VertexCount > 0) props.Build("Arena — armas (Blender)", parent);
            KezorLook.MakeObject("Arena do Crepúsculo", b.ToMesh("arena"), parent, occluder: true);

            ArenaTwilight.Build(parent, KezorLook.Hex(KezorPalette.ArenaCrepusculo.Crepusculo));
        }
    }

    /// <summary>
    /// Anel do crepúsculo: um aro brilhante no chão do fosso que acompanha o raio do servidor (<c>@EV ARENA</c>). Só aparece durante
    /// a Arena; entre as atualizações de 1 s ele fecha suave até o valor novo. Só visual: o dano é do servidor.
    /// </summary>
    public sealed class ArenaTwilight : MonoBehaviour
    {
        private float _shown = MapDefinition.ArenaStartRadius;
        private Renderer? _renderer;

        public static void Build(Transform parent, Color color)
        {
            var b = new MeshBuilder();
            b.Ring(Vector3.zero, 0.965f, 1f, 64, KezorLook.Glow(color, 0.7f));
            b.Ring(Vector3.up * 0.01f, 1f, 1.06f, 64, KezorLook.Glow(color * 0.6f, 0.35f));   // véu do lado de fora
            var go = KezorLook.MakeObject("Crepúsculo (anel)", b.ToMesh("twilight"), parent);
            go.transform.localPosition = new Vector3(MapDefinition.ArenaX, -0.5f, MapDefinition.ArenaZ);
            var tw = go.AddComponent<ArenaTwilight>();
            tw._renderer = go.GetComponent<Renderer>();
            tw.Apply(MapDefinition.ArenaStartRadius, false);
        }

        private void Update()
        {
            var st = KezorGame.Instance != null ? KezorGame.Instance.State : null;
            bool on = st != null && st.MapId == MapDefinition.ArenaId && st.ArenaActive;
            float target = on ? Mathf.Max(1f, st!.ArenaRadius) : MapDefinition.ArenaStartRadius;
            _shown = Mathf.MoveTowards(_shown, target, Mathf.Max(0.5f, Mathf.Abs(_shown - target)) * Time.deltaTime * 1.5f);
            Apply(_shown, on);
        }

        private void Apply(float radius, bool visible)
        {
            transform.localScale = new Vector3(radius, 1f, radius);
            if (_renderer != null && _renderer.enabled != visible) _renderer.enabled = visible;
        }
    }
}
