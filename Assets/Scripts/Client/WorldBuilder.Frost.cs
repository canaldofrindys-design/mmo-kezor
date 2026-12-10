using Kezor.Core.Visual;
using UnityEngine;
using Kezor.Core.World;

namespace Kezor.Client
{
    /// <summary>
    /// Escarpa da Geada Rubra (mapa 4) e Pico da Geada Eterna (mapa 7): planalto de neve com fendas fundas (obstáculos grandes do
    /// servidor), agulhas de gelo (obstáculos pequenos), rochas e árvores mortas cobertas de geada. A Escarpa tem a marca da Fenda no
    /// centro; o Pico sobe até o cume, com o anel de rochas e o trono de gelo da Rainha (map-frost-peak.md §3.3).
    /// As posições de colisão vêm do <see cref="MapDefinition.Escarpment"/> e do <see cref="MapDefinition.FrostPeak"/>; aqui só se desenha.
    /// </summary>
    public static partial class WorldBuilder
    {
        private static bool IsPeak => _map.Id == MapDefinition.FrostPeakId;

        /// <summary>Rocha do anel do cume do Pico (penhasco, não fenda).</summary>
        private static bool IsPeakRock(Obstacle o) =>
            IsPeak && Mathf.Abs(Vector2.Distance(new Vector2(o.X, o.Z), new Vector2(MapDefinition.PeakX, MapDefinition.PeakZ)) - MapDefinition.PeakRingRadius) < 0.5f;

        private static float FrostHeight(float x, float z)
        {
            float h = (Mathf.PerlinNoise(x * 0.05f + 21.1f, z * 0.05f + 3.7f) - 0.5f) * 2.0f
                    + (Mathf.PerlinNoise(x * 0.18f + 6.3f, z * 0.18f + 8.9f) - 0.5f) * 0.45f;
            if (IsPeak)
            {   // a encosta sobe até o cume; dentro do anel, um platô
                float ds = Vector2.Distance(new Vector2(x, z), new Vector2(MapDefinition.PeakX, MapDefinition.PeakZ));
                h += 6.5f * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(1f - (ds - 10f) / 100f));
                if (ds < 10f) h = Mathf.Lerp(6.5f, h, ds / 10f);
            }
            foreach (var o in _map.Obstacles)
            {
                if (o.R < 2f || IsPeakRock(o)) continue;                 // agulhas e rochas do cume não afundam o chão
                float d = Vector2.Distance(new Vector2(x, z), new Vector2(o.X, o.Z));
                if (d < o.R + 2f) h = Mathf.Lerp(h, -3.2f, Mathf.SmoothStep(0, 1, 1f - (d - o.R * 0.55f) / (o.R * 0.45f + 2f)));
            }
            float edge = Mathf.Min(Mathf.Min(x, z), Mathf.Min(_map.Size - x, _map.Size - z));
            if (edge < 12f) h += Mathf.Pow((12f - edge) / 12f, 1.5f) * (11f + Mathf.PerlinNoise(x * 0.17f, z * 0.17f) * 8f);
            return h;
        }

        private static Color FrostColor(float x, float z, float h, float slope, float rnd, out Vector4 w)
        {
            var snow = Color.Lerp(KezorLook.Hex("#c9d4e0"), KezorLook.Hex("#dfe6ee"), rnd);
            var ice = Color.Lerp(KezorLook.Hex("#8fb0c8"), KezorLook.Hex("#a7c2d6"), rnd);
            var rock = Color.Lerp(KezorLook.Hex("#4a4f58"), KezorLook.Hex("#5d626b"), rnd);
            float rocky = Mathf.Max(Mathf.InverseLerp(4f, 8f, h), Mathf.InverseLerp(0.5f, 0.8f, slope));
            float icy = Mathf.Max(Mathf.InverseLerp(-0.8f, -2.4f, h), Smooth(0.62f, 0.78f, Mathf.PerlinNoise(x * 0.07f + 9f, z * 0.07f + 2f)) * 0.6f);
            // geada rubra: manchas avermelhadas perto da Fenda
            float rift = IsPeak ? 0f : Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, z), new Vector2(MapDefinition.RiftX, MapDefinition.RiftZ)) / 16f);
            // Pico: gelo velho azul-claro no platô do cume
            float summit = IsPeak ? Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, z), new Vector2(MapDefinition.PeakX, MapDefinition.PeakZ)) / 12f) : 0f;
            var c = Color.Lerp(snow, ice, icy);
            c = Color.Lerp(c, KezorLook.Hex("#b0707a"), rift * 0.45f);
            c = Color.Lerp(c, KezorLook.Hex(KezorPalette.PicoGeadaEterna.Gelo), summit * 0.6f);
            c = Color.Lerp(c, rock, rocky);
            w = new Vector4(0, 0, 0.25f * (1f - rocky), 0.35f + rocky * 0.65f);
            return c;
        }

        private static void BuildEscarpment(Transform parent)
        {
            BuildTerrain(parent);
            var b = new MeshBuilder();
            var rnd = new System.Random(4040);
            // modelos do Blender (kezor_pico.py) numa malha só: penhasco gelado do anel do cume e os cristais do trono e da Fenda
            var cliffPf = Env("PenhascoGelado"); var crystPeak = Env("CristalPico"); var crystRift = Env("CristalFenda");
            var peak = new StaticBatch();
            foreach (var o in _map.Obstacles)
            {
                if (IsPeakRock(o))
                {   // rocha do anel do cume: penhasco de pedra com capa de gelo
                    float ry0 = Height(o.X, o.Z) - 0.3f;
                    if (cliffPf != null)
                    {
                        float k = o.R / MapDefinition.PeakRockRadius;
                        peak.Add(cliffPf, Matrix4x4.TRS(new Vector3(o.X, ry0, o.Z), Quaternion.Euler(0, (o.X * 37f + o.Z * 11f) % 360f, 0), new Vector3(k, 1f, k)), Color.white);
                        continue;
                    }
                    var rockA = KezorLook.Hex(KezorPalette.PicoGeadaEterna.Rocha[0]); var rockB = KezorLook.Hex(KezorPalette.PicoGeadaEterna.Rocha[1]);
                    b.Ico(new Vector3(o.X, ry0 + 2.2f, o.Z), new Vector3(o.R * 0.95f, 3.2f, o.R * 0.95f), rockA, 0.22f, (int)(o.X * 7 + o.Z), rockB);
                    b.Ico(new Vector3(o.X, ry0 + 4.9f, o.Z), new Vector3(o.R * 0.6f, 1.1f, o.R * 0.6f), KezorLook.Hex(KezorPalette.PicoGeadaEterna.Gelo), 0.15f, (int)(o.X + o.Z * 5));
                    continue;
                }
                if (o.R >= 2f)
                {   // fenda: fundo escuro com brilho azul lá embaixo
                    b.Cylinder(new Vector3(o.X, -3.0f, o.Z), o.R + 1f, o.R + 1f, 0.05f, 14, KezorLook.Hex("#0c1420"));
                    b.Ring(new Vector3(o.X, -2.9f, o.Z), o.R * 0.3f, o.R * 0.55f, 14, KezorLook.Glow(KezorLook.Hex("#3f8fd0"), 0.35f));
                    continue;
                }
                // agulha de gelo: modelo do Blender (kezor_cristais.py) girado e com altura variada; sem ele, três pontas inclinadas
                float y = Height(o.X, o.Z) - 0.1f;
                if (PlacePillar("Environment/AgulhaGelo", "Agulha de gelo", parent, o, 0.85f + (float)rnd.NextDouble() * 0.35f, (float)rnd.NextDouble() * 360f))
                {
                    _lastPlaced!.transform.localPosition = new Vector3(o.X, y, o.Z);
                    continue;
                }
                for (int k = 0; k < 3; k++)
                {
                    float a = k * 2.1f + (float)rnd.NextDouble();
                    var tilt = Quaternion.Euler((float)rnd.NextDouble() * 18f - 9f, a * Mathf.Rad2Deg, (float)rnd.NextDouble() * 18f - 9f);
                    b.SetTRS(new Vector3(o.X + Mathf.Cos(a) * 0.35f, y, o.Z + Mathf.Sin(a) * 0.35f), tilt, Vector3.one);
                    b.Cylinder(Vector3.zero, 0.55f - k * 0.1f, 0, 3.6f + k * 1.1f + (float)rnd.NextDouble(), 5, k == 0 ? KezorLook.Hex(KezorPalette.Mundo.Gelo[2]) : KezorLook.Hex(KezorPalette.Efeitos.Gelo[1]));
                }
                b.ResetMatrix();
            }
            if (IsPeak) BuildPeakThrone(b, parent, crystPeak, peak);
            // marca da Fenda (só na Escarpa): anel de gelo rubro e cristais em volta do centro
            if (!IsPeak)
            {
            float ry = Height(MapDefinition.RiftX, MapDefinition.RiftZ) + 0.04f;
            b.Ring(new Vector3(MapDefinition.RiftX, ry, MapDefinition.RiftZ), 3.2f, 3.8f, 24, KezorLook.Glow(KezorLook.Hex("#ff4a5a"), 0.5f));
            b.Ring(new Vector3(MapDefinition.RiftX, ry, MapDefinition.RiftZ), 0.8f, 1.2f, 16, KezorLook.Glow(KezorLook.Hex("#ff8a8a"), 0.7f));
            for (int k = 0; k < 7; k++)
            {
                float a = k * Mathf.PI * 2 / 7f;
                float x = MapDefinition.RiftX + Mathf.Cos(a) * 9.5f, z = MapDefinition.RiftZ + Mathf.Sin(a) * 9.5f;
                if (crystRift != null) peak.Add(crystRift, Matrix4x4.TRS(new Vector3(x, Height(x, z) - 0.05f, z), Quaternion.Euler(0, k * 53f, 0), Vector3.one * 1.1f), Color.white);
                else b.Gem(new Vector3(x, Height(x, z) + 0.9f, z), 0.45f, 1.8f, KezorLook.Glow(KezorLook.Hex("#e0505e"), 0.25f));
            }
            }
            if (peak.VertexCount > 0) peak.Build(IsPeak ? "Pico (Blender)" : "Escarpa (Blender)", parent, occluder: true);
            KezorLook.MakeObject(IsPeak ? "Pico (gelo)" : "Escarpa (gelo)", b.ToMesh("frost"), parent, occluder: true);

            // pinheiros nevados, rochas, troncos caídos e montes de neve (kezor_geada.py; sem eles, árvore morta e toco com tom frio)
            var batch = new StaticBatch();
            var pine = Env("PinheiroNevado"); bool frostKit = pine != null;
            var dead = pine ?? Env("ArvoreMorta"); var rockM = Env("Pedra"); var stump = Env("TroncoCaido") ?? Env("TocoPantano");
            var snowRock = Env("PedraNevada");
            var proc = new MeshBuilder();
            for (int k = 0; k < 520; k++)
            {
                float x = (float)rnd.NextDouble() * _map.Size, z = (float)rnd.NextDouble() * _map.Size;
                if (NearPortal(x, z, 5f) || Vector2.Distance(new Vector2(x, z), new Vector2(_map.RespawnX, _map.RespawnZ)) < 6f) continue;
                if (!IsPeak && Vector2.Distance(new Vector2(x, z), new Vector2(MapDefinition.RiftX, MapDefinition.RiftZ)) < 13f) continue;
                if (IsPeak && Vector2.Distance(new Vector2(x, z), new Vector2(MapDefinition.PeakX, MapDefinition.PeakZ)) < MapDefinition.PeakRingRadius + 4f) continue;
                bool blocked = false;
                foreach (var o in _map.Obstacles) if (Vector2.Distance(new Vector2(x, z), new Vector2(o.X, o.Z)) < o.R + 1.5f) { blocked = true; break; }
                if (blocked) continue;
                bool nearSpawn = false;
                foreach (var g in _map.Spawns) if (Vector2.Distance(new Vector2(x, z), new Vector2(g.X, g.Z)) < g.Radius * 0.6f) { nearSpawn = true; break; }
                if (nearSpawn && rnd.NextDouble() < 0.8) continue;
                var p = new Vector3(x, Height(x, z) - 0.05f, z);
                var rot = Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0);
                float s = (0.7f + (float)rnd.NextDouble() * 0.8f) * 1.4f;
                double kind = rnd.NextDouble();
                var frost = Color.Lerp(new Color(0.78f, 0.86f, 0.95f), new Color(0.92f, 0.95f, 1f), (float)rnd.NextDouble());
                var kitTint = Color.Lerp(Color.white, new Color(0.9f, 0.95f, 1.02f), (float)rnd.NextDouble());   // os modelos novos já têm a cor
                if (kind < 0.25 && snowRock != null) batch.Add(snowRock, p, rot, Vector3.one * (s * 0.9f), kitTint);
                else if (kind < 0.45 && rockM != null) batch.Add(rockM, p, rot, Vector3.one * (s * 0.9f), frost);
                else if (kind < 0.75 && dead != null) batch.Add(dead, p, rot, Vector3.one * (frostKit ? s * 0.7f : s * 1.1f), frostKit ? kitTint : frost);
                else if (kind < 0.85 && stump != null) batch.Add(stump, p, rot, Vector3.one * (frostKit ? s * 0.65f : s), frostKit ? kitTint : frost);
                else
                {   // monte de neve
                    proc.Ico(p, new Vector3(1.1f, 0.45f, 1.1f) * s, KezorLook.Hex("#d5dee8"), 0.15f, k);
                }
            }
            // cabeças de colosso tombadas nas encostas (marcos; longe da fenda e do anel do cume)
            ScatterLandmarks(batch, rnd, new System.Collections.Generic.List<Vector3>(), Env("CabecaColosso"), 3, 3.5f, 12f, 38f, 1.0f, 1.35f, 0.3f,
                (x, z, c) => IsPeak ? Vector2.Distance(new Vector2(x, z), new Vector2(MapDefinition.PeakX, MapDefinition.PeakZ)) < MapDefinition.PeakRingRadius + c + 6f
                                    : Vector2.Distance(new Vector2(x, z), new Vector2(MapDefinition.RiftX, MapDefinition.RiftZ)) < 13f + c);
            batch.Build(IsPeak ? "Pico (Blender)" : "Escarpa (Blender)", parent, occluder: true);
            if (proc.VertexCount > 0) KezorLook.MakeObject(IsPeak ? "Pico (neve)" : "Escarpa (neve)", proc.ToMesh("snow"), parent, occluder: true);
            // chão do planalto (kezor_chao_aberto.py): tufos de capim com geada e montes de neve soprada, longe das fendas, das
            // agulhas, dos portais, dos paredões da borda e (no Pico) do anel do cume
            ScatterCover(parent, IsPeak ? "Pico — chão (Blender)" : "Escarpa — chão (Blender)", IsPeak ? 7171 : 4141, new[]
            {
                (Env("CapimGelado"), 520, 0.6f, 0.8f, 1.4f, 0.04f, Color.white),
                (Env("MonteNeve"), 110, 1.2f, 0.8f, 1.5f, 0.08f, Color.white),
            }, (x, z, c) =>
            {
                float edge = Mathf.Min(Mathf.Min(x, z), Mathf.Min(_map.Size - x, _map.Size - z));
                if (edge < 13f || NearPortal(x, z, 6f)) return true;
                if (IsPeak && Vector2.Distance(new Vector2(x, z), new Vector2(MapDefinition.PeakX, MapDefinition.PeakZ)) < MapDefinition.PeakRingRadius + 5f) return true;
                foreach (var o in _map.Obstacles)
                    if (Vector2.Distance(new Vector2(x, z), new Vector2(o.X, o.Z)) < o.R + (o.R >= 2f ? 3.5f : 0.8f) + c) return true;
                return false;
            });
        }

        /// <summary>Trono de gelo da Rainha no cume do Pico, com degraus e cristais de brilho azul-claro em volta.</summary>
        private static void BuildPeakThrone(MeshBuilder b, Transform parent, GameObject? crystal, StaticBatch batch)
        {
            float tx = MapDefinition.PeakX + 3.5f, tz = MapDefinition.PeakZ, y = Height(tx, tz);
            var ice = KezorLook.Hex(KezorPalette.PicoGeadaEterna.Gelo);
            var deep = KezorLook.Hex(KezorPalette.PicoGeadaEterna.Rocha[1]);
            var glow = KezorLook.Glow(KezorLook.Hex(KezorPalette.PicoGeadaEterna.Brilho), 0.4f);
            // modelo do Blender (kezor_tronos.py): leque de lascas de gelo, de frente para o oeste; sem ele, as caixas de antes
            if (!PlaceThrone("Environment/TronoGelo", "Trono da Rainha", parent, new Vector3(tx, y, tz)))
            {
                b.Box(new Vector3(tx, y + 0.25f, tz), new Vector3(4.2f, 0.5f, 5.5f), deep, ice);           // degrau
                b.Box(new Vector3(tx, y + 0.75f, tz), new Vector3(3.0f, 0.5f, 4.0f), ice);                 // assento
                b.Box(new Vector3(tx + 1.2f, y + 3.0f, tz), new Vector3(0.7f, 4.4f, 3.4f), ice);           // encosto
                for (int k = -1; k <= 1; k++)                                                               // pontas de gelo no encosto
                    b.Cone(new Vector3(tx + 1.2f, y + 5.2f, tz + k * 1.1f), 0.45f, 1.6f + (k == 0 ? 1.0f : 0f), 5, ice);
            }
            float cy = Height(MapDefinition.PeakX, MapDefinition.PeakZ) + 0.04f;
            b.Ring(new Vector3(MapDefinition.PeakX, cy, MapDefinition.PeakZ), 5.6f, 6.1f, 28, glow);
            for (int k = 0; k < 6; k++)
            {
                float a = k * Mathf.PI * 2 / 6f + 0.3f;
                float x = MapDefinition.PeakX + Mathf.Cos(a) * 8.5f, z = MapDefinition.PeakZ + Mathf.Sin(a) * 8.5f;
                if (crystal != null) batch.Add(crystal, Matrix4x4.TRS(new Vector3(x, Height(x, z) - 0.05f, z), Quaternion.Euler(0, k * 61f, 0), Vector3.one), Color.white);
                else b.Gem(new Vector3(x, Height(x, z) + 0.9f, z), 0.4f, 1.7f, glow);
            }
        }

        /// <summary>
        /// Trono de chefe feito no Blender (frente -Y, encosto em +Y, 5,5 × 4,2 m): põe no centro do degrau com a frente para o
        /// oeste, de onde o herói chega. Devolve false se o FBX faltar (o chamador desenha a versão procedural).
        /// </summary>
        private static bool PlaceThrone(string path, string label, Transform parent, Vector3 pos)
        {
            var go = ModelLibrary.Instantiate(path, label, parent);
            if (go == null) return false;
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.LookRotation(Vector3.left);
            return true;
        }

        /// <summary>Última peça posta por <see cref="PlacePillar"/> (para quem precisa acertar a altura no terreno).</summary>
        private static GameObject? _lastPlaced;

        /// <summary>
        /// Pilar de masmorra feito no Blender (raio 1,2 m) no lugar de um obstáculo do servidor: escala o raio, estica a altura por
        /// <paramref name="heightScale"/> e gira em Y para os pilares não ficarem iguais. Devolve false se o FBX faltar.
        /// </summary>
        private static bool PlacePillar(string path, string label, Transform parent, Obstacle o, float heightScale, float yaw)
        {
            var go = ModelLibrary.Instantiate(path, label, parent);
            _lastPlaced = go;
            if (go == null) return false;
            float k = o.R / 1.2f;
            go.transform.localPosition = new Vector3(o.X, 0f, o.Z);
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.transform.localScale = new Vector3(k, heightScale, k);
            return true;
        }
    }
}
