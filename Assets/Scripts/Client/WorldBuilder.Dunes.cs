using Kezor.Core.Visual;
using UnityEngine;
using Kezor.Core.World;

namespace Kezor.Client
{
    /// <summary>
    /// Dunas de Sal Rubro (mapa 8; design/gdd/map-salt-dunes.md §3.3): dunas em ondas (só visual, o servidor é plano), areia
    /// avermelhada com crosta de sal, poços de sal (obstáculos grandes), colunas de cristal de sal (pequenos) e as ruínas do Templo
    /// de Sal no leste (as caixas do servidor). As posições de colisão vêm do <see cref="MapDefinition.SaltDunes"/>; aqui só se desenha.
    /// </summary>
    public static partial class WorldBuilder
    {
        private static float DunesHeight(float x, float z)
        {
            // cristas de duna levemente tortas, correndo de norte a sul, e ondulação miúda do vento
            float ridge = Mathf.Sin(x * 0.11f + Mathf.PerlinNoise(x * 0.03f, z * 0.03f) * 4f);
            float h = (ridge * 0.5f + 0.5f) * 2.2f * Mathf.PerlinNoise(x * 0.025f + 4.4f, z * 0.025f + 1.7f)
                    + (Mathf.PerlinNoise(x * 0.2f + 2.1f, z * 0.2f + 6.6f) - 0.5f) * 0.25f;
            // o pátio do templo é plano (lajes)
            float dt = Mathf.Max(Mathf.Abs(x - MapDefinition.TempleX), Mathf.Abs(z - MapDefinition.TempleZ));
            h *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(MapDefinition.TempleHalf + 1f, MapDefinition.TempleHalf + 8f, dt));
            foreach (var o in _map.Obstacles)
            {
                if (o.R < 2f) continue;                                  // colunas não afundam o chão
                float d = Vector2.Distance(new Vector2(x, z), new Vector2(o.X, o.Z));
                if (d < o.R + 2f) h = Mathf.Lerp(h, -2.6f, Mathf.SmoothStep(0, 1, 1f - (d - o.R * 0.55f) / (o.R * 0.45f + 2f)));
            }
            float edge = Mathf.Min(Mathf.Min(x, z), Mathf.Min(_map.Size - x, _map.Size - z));
            if (edge < 12f) h += Mathf.Pow((12f - edge) / 12f, 1.5f) * (8f + Mathf.PerlinNoise(x * 0.17f, z * 0.17f) * 6f);
            return h;
        }

        private static Color DunesColor(float x, float z, float h, float slope, float rnd, out Vector4 w)
        {
            var sand = Color.Lerp(KezorLook.Hex(KezorPalette.DunasSalRubro.Areia[0]), KezorLook.Hex(KezorPalette.DunasSalRubro.Areia[1]), rnd);
            var salt = KezorLook.Hex(KezorPalette.DunasSalRubro.Sal);
            var stone = Color.Lerp(KezorLook.Hex(KezorPalette.DunasSalRubro.Arenito[0]), KezorLook.Hex(KezorPalette.DunasSalRubro.Arenito[1]), rnd);
            // crosta de sal nas baixadas e em manchas; arenito nas bordas altas
            float crust = Mathf.Max(Mathf.InverseLerp(0.6f, -1.2f, h) * 0.8f, Smooth(0.66f, 0.8f, Mathf.PerlinNoise(x * 0.06f + 7f, z * 0.06f + 3f)) * 0.55f);
            float rocky = Mathf.Max(Mathf.InverseLerp(4f, 8f, h), Mathf.InverseLerp(0.5f, 0.8f, slope));
            float dt = Mathf.Max(Mathf.Abs(x - MapDefinition.TempleX), Mathf.Abs(z - MapDefinition.TempleZ));
            float slab = dt < MapDefinition.TempleHalf ? 1f : 0f;
            var c = Color.Lerp(sand, salt, crust);
            c = Color.Lerp(c, stone, Mathf.Max(rocky, slab * 0.85f));
            w = new Vector4(0, 0.3f * (1f - rocky), slab * 0.6f, 0.2f + rocky * 0.7f);
            return c;
        }

        private static void BuildDunes(Transform parent)
        {
            BuildTerrain(parent);
            var b = new MeshBuilder();
            var rnd = new System.Random(8080);
            var saltC = KezorLook.Hex(KezorPalette.DunasSalRubro.Sal);
            var glow = KezorLook.Glow(KezorLook.Hex(KezorPalette.DunasSalRubro.Brilho), 0.3f);
            foreach (var o in _map.Obstacles)
            {
                if (o.R >= 2f)
                {   // poço de sal: fundo escuro, anel de crosta e brilho rosado lá embaixo
                    b.Cylinder(new Vector3(o.X, -2.4f, o.Z), o.R + 1f, o.R + 1f, 0.05f, 14, KezorLook.Hex("#2a1612"));
                    b.Ring(new Vector3(o.X, -2.3f, o.Z), o.R * 0.3f, o.R * 0.55f, 14, glow);
                    continue;
                }
                // coluna de sal: modelo do Blender (kezor_cristais.py) girado e com altura variada; sem ele, cristais inclinados
                float y = Height(o.X, o.Z) - 0.1f;
                if (PlacePillar("Environment/ColunaSal", "Coluna de sal", parent, o, 0.85f + (float)rnd.NextDouble() * 0.35f, (float)rnd.NextDouble() * 360f))
                {
                    _lastPlaced!.transform.localPosition = new Vector3(o.X, y, o.Z);
                    continue;
                }
                for (int k = 0; k < 3; k++)
                {
                    float a = k * 2.1f + (float)rnd.NextDouble();
                    var tilt = Quaternion.Euler((float)rnd.NextDouble() * 14f - 7f, a * Mathf.Rad2Deg, (float)rnd.NextDouble() * 14f - 7f);
                    b.SetTRS(new Vector3(o.X + Mathf.Cos(a) * 0.35f, y, o.Z + Mathf.Sin(a) * 0.35f), tilt, Vector3.one);
                    b.Cylinder(Vector3.zero, 0.6f - k * 0.1f, 0.15f, 3.0f + k * 1.0f + (float)rnd.NextDouble(), 6, k == 0 ? saltC : Color.Lerp(saltC, KezorLook.Hex(KezorPalette.DunasSalRubro.Brilho), 0.35f));
                }
                b.ResetMatrix();
            }
            BuildSaltTemple(b, rnd, parent);
            KezorLook.MakeObject("Dunas (sal)", b.ToMesh("dunes"), parent, occluder: true);

            // pedras de arenito, arbustos secos, ossos e montes de sal (modelos do Blender; a pedra cinza ganha tom de areia)
            var batch = new StaticBatch();
            var dead = Env("ArbustoSeco") ?? Env("ArvoreMorta"); var rockM = Env("Pedra"); var stump = Env("OssosEspalhados") ?? Env("TocoPantano");
            bool desertKit = Env("ArbustoSeco") != null;
            var proc = new MeshBuilder();
            for (int k = 0; k < 420; k++)
            {
                float x = (float)rnd.NextDouble() * _map.Size, z = (float)rnd.NextDouble() * _map.Size;
                if (NearPortal(x, z, 5f) || Vector2.Distance(new Vector2(x, z), new Vector2(_map.RespawnX, _map.RespawnZ)) < 6f) continue;
                if (Mathf.Max(Mathf.Abs(x - MapDefinition.TempleX), Mathf.Abs(z - MapDefinition.TempleZ)) < MapDefinition.TempleHalf + 4f) continue;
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
                var tint = Color.Lerp(new Color(1.1f, 0.78f, 0.62f), new Color(1.2f, 0.95f, 0.85f), (float)rnd.NextDouble());
                if (kind < 0.5 && rockM != null) batch.Add(rockM, p, rot, Vector3.one * (s * 0.9f), tint);
                else if (kind < 0.68 && dead != null) batch.Add(dead, p, rot, Vector3.one * (s * 0.9f), desertKit ? Color.white : new Color(1.15f, 1.05f, 0.95f));
                else if (kind < 0.78 && stump != null) batch.Add(stump, p, rot, Vector3.one * (desertKit ? s * 0.8f : s), desertKit ? Color.white : new Color(1.15f, 1.05f, 0.95f));
                else proc.Ico(p, new Vector3(0.9f, 0.35f, 0.9f) * s, saltC, 0.2f, k);   // monte de sal
            }
            BuildDuneLandmarks(batch, rnd);
            batch.Build("Dunas (Blender)", parent, occluder: true);
            if (proc.VertexCount > 0) KezorLook.MakeObject("Dunas (montes de sal)", proc.ToMesh("salt"), parent, occluder: true);
            // capim seco de duna (kezor_chao_aberto.py) em touceiras soltas, longe dos poços de sal, das colunas, das muralhas do
            // templo, dos portais e da borda
            ScatterCover(parent, "Dunas — capim (Blender)", 8181, new[] { (Env("CapimDuna"), 380, 0.6f, 0.8f, 1.35f, 0.05f, Color.white) },
                (x, z, c) =>
                {
                    float edge = Mathf.Min(Mathf.Min(x, z), Mathf.Min(_map.Size - x, _map.Size - z));
                    if (edge < 10f || NearPortal(x, z, 6f)) return true;
                    if (_map.IsBlocked(x, z) || _map.IsBlocked(x + c + 0.8f, z) || _map.IsBlocked(x - c - 0.8f, z) || _map.IsBlocked(x, z + c + 0.8f) || _map.IsBlocked(x, z - c - 0.8f)) return true;
                    return NearObstacle(x, z, c + 2f);
                });
        }

        /// <summary>
        /// Marcos das dunas (kezor_dunas.py): ossadas de feras colossais (costelas e crânios) e marcos de arenito comidos pelo vento.
        /// As ossadas vão para as encostas perto da borda, onde não atrapalham a caça. Sem os modelos, nada é desenhado.
        /// </summary>
        private static void BuildDuneLandmarks(StaticBatch batch, System.Random rnd)
        {
            bool Temple(float x, float z, float clear) =>
                Mathf.Max(Mathf.Abs(x - MapDefinition.TempleX), Mathf.Abs(z - MapDefinition.TempleZ)) < MapDefinition.TempleHalf + clear + 4f;
            var placed = new System.Collections.Generic.List<Vector3>();
            ScatterLandmarks(batch, rnd, placed, Env("CostelasGigante"), 3, 6f, 13f, 34f, 0.95f, 1.2f, 0.25f, Temple);
            ScatterLandmarks(batch, rnd, placed, Env("CranioGigante"), 3, 3f, 13f, 40f, 0.9f, 1.25f, 0.2f, Temple);
            ScatterLandmarks(batch, rnd, placed, Env("MarcoArenito"), 9, 2f, 10f, 80f, 0.85f, 1.3f, 0.1f, Temple);
        }

        /// <summary>
        /// Espalha até <paramref name="want"/> marcos grandes só visuais: longe dos obstáculos do servidor, dos portais, da chegada,
        /// do centro dos grupos de monstros e uns dos outros, numa faixa de distância da borda do mapa (edgeMin–edgeMax), apoiados
        /// no ponto mais baixo da pegada e afundados <paramref name="sink"/> × escala. <paramref name="blocked"/>(x, z, folga) tira
        /// as áreas próprias do mapa (templo, fenda, cume...).
        /// </summary>
        private static void ScatterLandmarks(StaticBatch batch, System.Random rnd, System.Collections.Generic.List<Vector3> placed, GameObject? pf,
                                             int want, float clear, float edgeMin, float edgeMax, float sMin, float sMax, float sink,
                                             System.Func<float, float, float, bool>? blocked = null, Color? tint = null)
        {
            if (pf == null) return;
            bool Free(float x, float z)
            {
                float edge = Mathf.Min(Mathf.Min(x, z), Mathf.Min(_map.Size - x, _map.Size - z));
                if (edge < edgeMin || edge > edgeMax) return false;
                if (NearPortal(x, z, clear + 6f) || Vector2.Distance(new Vector2(x, z), new Vector2(_map.RespawnX, _map.RespawnZ)) < clear + 8f) return false;
                if (blocked != null && blocked(x, z, clear)) return false;
                foreach (var o in _map.Obstacles) if (Vector2.Distance(new Vector2(x, z), new Vector2(o.X, o.Z)) < o.R + clear + 2f) return false;
                foreach (var g in _map.Spawns) if (Vector2.Distance(new Vector2(x, z), new Vector2(g.X, g.Z)) < g.Radius * 0.5f + clear) return false;
                foreach (var q in placed) if (Vector2.Distance(new Vector2(x, z), new Vector2(q.x, q.z)) < q.y + clear + 6f) return false;
                return true;
            }
            for (int tries = 0, n = 0; tries < 400 && n < want; tries++)
            {
                float x = (float)rnd.NextDouble() * _map.Size, z = (float)rnd.NextDouble() * _map.Size;
                if (!Free(x, z)) continue;
                float sc = sMin + (float)rnd.NextDouble() * (sMax - sMin);
                float y = Mathf.Min(Height(x, z), Mathf.Min(Height(x + clear * 0.5f, z), Height(x - clear * 0.5f, z)));
                var c = tint ?? Color.white;
                batch.Add(pf, new Vector3(x, y - sink * sc, z), Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0), Vector3.one * sc,
                          Color.Lerp(c, c * new Color(1.05f, 0.95f, 0.9f), (float)rnd.NextDouble()));
                placed.Add(new Vector3(x, clear, z));
                n++;
            }
        }

        /// <summary>Templo de Sal: muralhas de arenito com o topo quebrado (as caixas do servidor), pilares nas passagens e o trono do Tirano.</summary>
        private static void BuildSaltTemple(MeshBuilder b, System.Random rnd, Transform parent)
        {
            var stoneA = KezorLook.Hex(KezorPalette.DunasSalRubro.Arenito[0]);
            var stoneB = KezorLook.Hex(KezorPalette.DunasSalRubro.Arenito[1]);
            // blocos de muro do Blender (kezor_muretas.py, 2 × 1,2 × 2 m) tingidos de arenito numa malha só; sem eles, caixas
            var wallPf = Env("BlocoMuroBaixo");
            var walls = new StaticBatch();
            var sandA = new Color(1.25f, 0.85f, 0.66f); var sandB = new Color(1.4f, 1.0f, 0.8f);
            foreach (var box in _map.Boxes)
            {
                // muralha em blocos de ~2 m com alturas diferentes (ruína)
                bool alongX = box.HX > box.HZ;
                float len = (alongX ? box.HX : box.HZ) * 2f;
                int n = Mathf.Max(1, Mathf.RoundToInt(len / 2f));
                for (int i = 0; i < n; i++)
                {
                    float t = (i + 0.5f) / n - 0.5f;
                    float h = 2.2f + (float)rnd.NextDouble() * 2.6f;
                    var c = new Vector3(box.X + (alongX ? t * len : 0), h / 2f, box.Z + (alongX ? 0 : t * len));
                    if (wallPf != null)
                    {   // comprimento do bloco em X do modelo; nas muralhas norte-sul, girado 90°
                        float thick = (alongX ? box.HZ : box.HX) * 2f;
                        var m = Matrix4x4.TRS(new Vector3(c.x, 0f, c.z), Quaternion.Euler(0, alongX ? 0f : 90f, 0), new Vector3((len / n + 0.02f) / 2f, h / 2f, thick / 1.2f));
                        walls.Add(wallPf, m, (i & 1) == 0 ? sandA : sandB);
                        continue;
                    }
                    var size = alongX ? new Vector3(len / n + 0.02f, h, box.HZ * 2f) : new Vector3(box.HX * 2f, h, len / n + 0.02f);
                    b.Box(c, size, (i & 1) == 0 ? stoneA : stoneB, stoneB);
                }
            }
            if (walls.VertexCount > 0) walls.Build("Templo de Sal — muralhas (Blender)", parent, occluder: true);
            // pilares nas quatro passagens
            float cx = MapDefinition.TempleX, cz = MapDefinition.TempleZ, half = MapDefinition.TempleHalf, g = MapDefinition.TempleGap / 2f + 0.6f;
            foreach (var (px, pz) in new[] { (cx - g, cz - half), (cx + g, cz - half), (cx - g, cz + half), (cx + g, cz + half),
                                             (cx - half, cz - g), (cx - half, cz + g), (cx + half, cz - g), (cx + half, cz + g) })
            {
                var pil = ModelLibrary.Instantiate("Environment/PilarSal", "Pilar do Templo", parent);   // kezor_cristais.py
                if (pil != null) { pil.transform.localPosition = new Vector3(px, 0f, pz); pil.transform.localRotation = Quaternion.Euler(0, (px * 13f + pz * 7f) % 360f, 0); continue; }
                b.Cylinder(new Vector3(px, 0f, pz), 0.75f, 0.6f, 5.2f, 8, stoneB, KezorLook.Hex(KezorPalette.DunasSalRubro.Sal));
            }
            // trono do Tirano: degrau, assento e encosto de sal, virado para o oeste (a chegada)
            float tx = cx + 3.5f;
            var salt = KezorLook.Hex(KezorPalette.DunasSalRubro.Sal);
            if (!PlaceThrone("Environment/TronoSal", "Trono do Tirano", parent, new Vector3(tx, 0f, cz)))   // modelo do Blender (kezor_tronos.py)
            {
                b.Box(new Vector3(tx, 0.25f, cz), new Vector3(4.2f, 0.5f, 5.5f), stoneA, stoneB);
                b.Box(new Vector3(tx, 0.75f, cz), new Vector3(3.0f, 0.5f, 4.0f), salt);
                b.Box(new Vector3(tx + 1.2f, 2.8f, cz), new Vector3(0.7f, 4.0f, 3.4f), salt);
            }
            b.Ring(new Vector3(cx, 0.04f, cz), 5.6f, 6.1f, 28, KezorLook.Glow(KezorLook.Hex(KezorPalette.DunasSalRubro.Brilho), 0.4f));
        }
    }
}
