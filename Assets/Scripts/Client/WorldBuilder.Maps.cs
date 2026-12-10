using System.Collections.Generic;
using Kezor.Core.Visual;
using UnityEngine;
using Kezor.Core.World;

namespace Kezor.Client
{
    /// <summary>Pântano de Turfa Negra, Cripta de Vidro Negro, portais e o baú da praça.</summary>
    public static partial class WorldBuilder
    {
        // ---------------------------------------------------------------- comum
        /// <summary>Perto de algum obstáculo do servidor (pilar, poça, coluna) com folga <paramref name="r"/>.</summary>
        private static bool NearObstacle(float x, float z, float r)
        {
            foreach (var o in _map.Obstacles) if (Vector2.Distance(new Vector2(x, z), new Vector2(o.X, o.Z)) < o.R + r) return true;
            return false;
        }

        private static bool NearPortal(float x, float z, float r)
        {
            foreach (var p in _map.Portals) if (Vector2.Distance(new Vector2(x, z), new Vector2(p.X, p.Z)) < r) return true;
            return false;
        }

        /// <summary>Cor do vórtice pelo destino do portal.</summary>
        public static Color PortalColor(int targetMap) => targetMap switch
        {
            // paleta "portais": nenhuma cor de runa (guia de arte, Princípio 2)
            MapDefinition.SwampId => KezorLook.Hex(KezorPalette.Portais.Pantano),
            MapDefinition.CryptId => KezorLook.Hex(KezorPalette.Portais.Cripta),
            MapDefinition.EscarpId => KezorLook.Hex(KezorPalette.Portais.Escarpa),
            MapDefinition.CatacombsId => KezorLook.Hex(KezorPalette.Portais.Catacumbas),
            MapDefinition.FrostPeakId => KezorLook.Hex(KezorPalette.Portais.Pico),
            MapDefinition.SaltDunesId => KezorLook.Hex(KezorPalette.Portais.Dunas),
            MapDefinition.GloomMarshId => KezorLook.Hex(KezorPalette.Portais.Lugubre),
            MapDefinition.BrokenCitadelId => KezorLook.Hex(KezorPalette.Portais.Cidadela),
            MapDefinition.VigilId => KezorLook.Hex(KezorPalette.Portais.Vigilia),
            MapDefinition.ArenaId => KezorLook.Hex(KezorPalette.Portais.Arena),
            MapDefinition.FortressId => KezorLook.Hex(KezorPalette.Portais.Fortaleza),
            _ => KezorLook.Hex(KezorPalette.Portais.Vila),
        };

        private static void BuildPortals(Transform parent)
        {
            foreach (var p in _map.Portals)
            {
                var pos = new Vector3(p.X, Height(p.X, p.Z), p.Z);
                var go = ModelLibrary.Instantiate("Environment/PortalArco", "Portal → " + p.Label, parent);
                Color col = PortalColor(p.TargetMap);
                if (go == null)
                {   // procedural: anel brilhante
                    var b = new MeshBuilder();
                    b.Ring(Vector3.zero, 1.0f, 1.3f, 16, KezorLook.Glow(col));
                    go = KezorLook.MakeObject("Portal → " + p.Label, b.ToMesh("portal"), parent);
                    go.transform.localRotation = Quaternion.Euler(90, 0, 0);
                    go.transform.localPosition = pos + Vector3.up * 1.3f;
                    continue;
                }
                go.transform.localPosition = pos;
                go.transform.localScale = Vector3.one * 1.8f;               // arco de ~5 m: maior que o herói
                LocalLights.Add(pos + Vector3.up * 2.5f, col, 9f);
                // de frente para o centro do mapa (ou para a vila)
                var center = _map.SafeRadius > 0 ? new Vector3(_map.SafeX, 0, _map.SafeZ) : new Vector3(_map.RespawnX, 0, _map.RespawnZ);
                var dir = center - pos; dir.y = 0;
                if (dir.sqrMagnitude > 0.01f) go.transform.localRotation = Quaternion.LookRotation(-dir.normalized);
                var vortex = FindDeep(go.transform, "Vortex");
                var mpb = new MaterialPropertyBlock();
                mpb.SetColor(KezorLook.TintId, col);
                if (vortex != null)
                {   // só o vórtice ganha a cor do destino (as runas do arco são brancas emissivas)
                    foreach (var r in vortex.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(mpb);
                    vortex.gameObject.AddComponent<PortalSwirl>();
                }
            }
        }

        private static void BuildVaultChest(Transform parent)
        {
            var chest = ModelLibrary.Instantiate("Environment/BauGuardia", "Baú da cidade", parent);
            var pos = new Vector3(MapDefinition.VaultChestX, 0, MapDefinition.VaultChestZ);
            if (chest == null)
            {
                var b = new MeshBuilder();
                b.Box(new Vector3(0, 0.3f, 0), new Vector3(1f, 0.6f, 0.62f), KezorLook.Hex("#5a3a22"));
                b.Box(new Vector3(0, 0.66f, 0), new Vector3(1.02f, 0.14f, 0.64f), KezorLook.Hex("#3e4148"));
                chest = KezorLook.MakeObject("Baú da cidade", b.ToMesh("chest"), parent);
            }
            chest.transform.localPosition = pos;
            chest.transform.localScale = Vector3.one * 1.3f;
            var dir = new Vector3(_map.SafeX, 0, _map.SafeZ) - pos;
            chest.transform.localRotation = Quaternion.LookRotation(dir.normalized);
        }

        /// <summary>Bancada de ofícios atrás da Mestra Oriel (Direção 2.0), com a frente virada para a vila.</summary>
        private static void BuildCraftBench(Transform parent)
        {
            var pos = new Vector3(MapDefinition.CraftBenchX, 0, MapDefinition.CraftBenchZ);
            var bench = ModelLibrary.Instantiate("Environment/BancadaOficios", "Bancada de ofícios", parent);
            if (bench == null)
            {
                var b = new MeshBuilder();
                b.Box(new Vector3(0, 0.45f, 0), new Vector3(1.9f, 0.9f, 0.9f), KezorLook.Hex("#5e4330"));
                b.Box(new Vector3(0, 1.3f, -0.42f), new Vector3(1.7f, 0.75f, 0.06f), KezorLook.Hex("#3f2c1f"));
                bench = KezorLook.MakeObject("Bancada de ofícios", b.ToMesh("bench"), parent);
            }
            bench.transform.localPosition = pos;
            var dir = new Vector3(_map.SafeX, 0, _map.SafeZ) - pos; dir.y = 0;
            if (dir.sqrMagnitude > 0.01f) bench.transform.localRotation = Quaternion.LookRotation(dir.normalized);
        }

        // ---------------------------------------------------------------- Pântano de Turfa Negra
        private static float SwampHeight(float x, float z)
        {
            float h = (Mathf.PerlinNoise(x * 0.06f + 4.1f, z * 0.06f + 9.3f) - 0.5f) * 1.2f
                    + (Mathf.PerlinNoise(x * 0.2f + 1.3f, z * 0.2f + 2.9f) - 0.5f) * 0.35f;
            foreach (var o in _map.Obstacles)
            {
                float d = Vector2.Distance(new Vector2(x, z), new Vector2(o.X, o.Z));
                if (d < o.R + 1.5f) h = Mathf.Lerp(h, -0.9f, Mathf.SmoothStep(0, 1, 1f - (d - o.R * 0.6f) / (o.R * 0.4f + 1.5f)));
            }
            float edge = Mathf.Min(Mathf.Min(x, z), Mathf.Min(_map.Size - x, _map.Size - z));
            if (edge < 10f) h += Mathf.Pow((10f - edge) / 10f, 1.6f) * (6f + Mathf.PerlinNoise(x * 0.2f, z * 0.2f) * 5f);
            return h;
        }

        /// <summary>Pântano Lúgubre (mapa 9): a mesma montagem do Pântano de Turfa Negra, com outra paleta e a ilha do Afogador.</summary>
        private static bool IsGloom => _map.Id == MapDefinition.GloomMarshId;

        private static Color SwampColor(float x, float z, float h, float rnd)
        {
            if (IsGloom)
            {
                var P = KezorPalette.PantanoLugubre.Lodo; var M = KezorPalette.PantanoLugubre.Musgo; var S = KezorPalette.PantanoLugubre.Pedra;
                if (h > 2.5f) return Color.Lerp(KezorLook.Hex(S[0]), KezorLook.Hex(S[1]), Mathf.InverseLerp(2.5f, 10f, h) + rnd * 0.1f);
                float isle = Vector2.Distance(new Vector2(x, z), new Vector2(MapDefinition.IsleX, MapDefinition.IsleZ));
                if (isle < MapDefinition.IsleRingRadius - MapDefinition.IslePoolRadius - 1f) return Color.Lerp(KezorLook.Hex(S[0]), KezorLook.Hex(S[1]), rnd * 0.6f);   // pedra afundada
                if (h < -0.4f) return Color.Lerp(KezorLook.Hex(P[0]), KezorLook.Hex(P[1]), rnd);
                return Color.Lerp(Color.Lerp(KezorLook.Hex(M[0]), KezorLook.Hex(M[1]), rnd), Color.Lerp(KezorLook.Hex(P[0]), KezorLook.Hex(P[1]), rnd), Mathf.PerlinNoise(x * 0.08f, z * 0.08f));
            }
            if (h > 2.5f) return Color.Lerp(KezorLook.Hex("#3d3a34"), KezorLook.Hex("#55524a"), Mathf.InverseLerp(2.5f, 10f, h) + rnd * 0.1f);
            if (h < -0.4f) return Color.Lerp(KezorLook.Hex("#2a2418"), KezorLook.Hex("#33291c"), rnd);       // margem de turfa
            var a = Color.Lerp(KezorLook.Hex("#3b4426"), KezorLook.Hex("#4a4f2c"), rnd);
            var b = Color.Lerp(KezorLook.Hex("#3a3324"), KezorLook.Hex("#463c28"), rnd);
            return Color.Lerp(a, b, Mathf.PerlinNoise(x * 0.08f, z * 0.08f));
        }

        private static void BuildSwamp(Transform parent)
        {
            BuildTerrain(parent);
            // poças fundas: espelho escuro um pouco abaixo do chão (o servidor bloqueia o passo nelas)
            var water = new MeshBuilder();
            var waterC = KezorLook.Hex(IsGloom ? KezorPalette.PantanoLugubre.Agua : "#16201a");
            var waterGlow = KezorLook.Glow(KezorLook.Hex(IsGloom ? KezorPalette.PantanoLugubre.Fatua : "#2f6a4a"), IsGloom ? 0.18f : 0.3f);
            foreach (var o in _map.Obstacles)
            {
                water.Cylinder(new Vector3(o.X, -0.55f, o.Z), o.R + 0.6f, o.R + 0.6f, 0.05f, 12, waterC);
                water.Ring(new Vector3(o.X, -0.48f, o.Z), o.R * 0.35f, o.R * 0.42f, 12, waterGlow);
            }
            var rnd = new System.Random(IsGloom ? 9090 : 7070);
            if (IsGloom) BuildGloomIsle(water, rnd, parent);
            KezorLook.MakeObject(IsGloom ? "Poças do Pântano Lúgubre" : "Poças de turfa", water.ToMesh("pools"), parent);

            // nas poças (kezor_brejo.py): ilhas de nenúfares boiando fora do anel de brilho e joelhos de raiz rasgando a água perto da
            // margem; no Lúgubre, poucos nenúfares e mais raízes, tudo puxado para o cinza. Lote próprio, sem colisão (a poça já bloqueia).
            var lilies = Env("NenufaresBrejo"); var knees = Env("RaizesBrejo");
            if (lilies != null || knees != null)
            {
                var pond = new StaticBatch();
                var prnd = new System.Random(IsGloom ? 9191 : 7171);
                var pondTint = IsGloom ? new Color(0.62f, 0.66f, 0.68f) : Color.white;
                foreach (var o in _map.Obstacles)
                {
                    int nl = lilies == null ? 0 : (IsGloom ? prnd.Next(2) : 1 + prnd.Next(Mathf.Clamp(Mathf.RoundToInt(o.R / 1.5f), 1, 3)));
                    for (int k = 0; k < nl; k++)
                    {
                        float a = (float)prnd.NextDouble() * Mathf.PI * 2f, rr = o.R * (0.5f + (float)prnd.NextDouble() * 0.3f);
                        float s = Mathf.Clamp(o.R * 0.35f, 0.7f, 1.3f) * (0.8f + (float)prnd.NextDouble() * 0.4f);
                        pond.Add(lilies!, new Vector3(o.X + Mathf.Cos(a) * rr, -0.49f, o.Z + Mathf.Sin(a) * rr), Quaternion.Euler(0, (float)prnd.NextDouble() * 360f, 0), Vector3.one * s, pondTint);
                    }
                    if (knees != null && o.R > 1.6f && prnd.NextDouble() < (IsGloom ? 0.8 : 0.5))
                    {
                        float a = (float)prnd.NextDouble() * Mathf.PI * 2f, rr = o.R * 0.82f;
                        pond.Add(knees, new Vector3(o.X + Mathf.Cos(a) * rr, -0.5f, o.Z + Mathf.Sin(a) * rr), Quaternion.Euler(0, (float)prnd.NextDouble() * 360f, 0), Vector3.one * (0.9f + (float)prnd.NextDouble() * 0.4f), pondTint);
                    }
                }
                if (pond.VertexCount > 0) pond.Build(IsGloom ? "Pântano Lúgubre — nenúfares e raízes (Blender)" : "Pântano — nenúfares e raízes (Blender)", parent);
            }

            var batch = new StaticBatch();
            var dead = Env("ArvoreMorta"); var stump = Env("TocoPantano"); var reed = Env("Junco"); var mush = Env("CogumeloFatuo"); var rock = Env("Pedra");
            var mangrove = Env("ArvoreMangue");   // kezor_pantano.py: metade das árvores do brejo (as outras seguem mortas)
            var proc = new MeshBuilder();
            for (int k = 0; k < 700; k++)
            {
                float x = (float)rnd.NextDouble() * _map.Size, z = (float)rnd.NextDouble() * _map.Size;
                double kind = rnd.NextDouble();
                float s = (0.7f + (float)rnd.NextDouble() * 0.7f) * 1.5f;
                var rot = Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0);
                if (NearPortal(x, z, 5f) || Vector2.Distance(new Vector2(x, z), new Vector2(_map.RespawnX, _map.RespawnZ)) < 6f) continue;
                if (IsGloom && Vector2.Distance(new Vector2(x, z), new Vector2(MapDefinition.IsleX, MapDefinition.IsleZ)) < MapDefinition.IsleRingRadius - 4f) continue;
                bool nearPool = false, inPool = false;
                foreach (var o in _map.Obstacles)
                {
                    float d = Vector2.Distance(new Vector2(x, z), new Vector2(o.X, o.Z));
                    if (d < o.R + 0.3f) inPool = true;
                    else if (d < o.R + 2.5f) nearPool = true;
                }
                if (inPool) continue;
                bool nearSpawn = false;
                foreach (var g in _map.Spawns) if (Vector2.Distance(new Vector2(x, z), new Vector2(g.X, g.Z)) < g.Radius * 0.6f) { nearSpawn = true; break; }
                if (nearSpawn && rnd.NextDouble() < 0.75) continue;
                var p = new Vector3(x, Height(x, z) - 0.05f, z);
                var tint = Color.Lerp(Color.white, new Color(0.75f, 0.85f, 0.7f), (float)rnd.NextDouble() * 0.5f);
                if (IsGloom)
                {   // Lúgubre: juncos cinzentos, mais árvores mortas e nada de cogumelo-fátuo (as luzes são as fátuas flutuando)
                    tint = Color.Lerp(new Color(0.55f, 0.6f, 0.58f), new Color(0.7f, 0.75f, 0.72f), (float)rnd.NextDouble());
                    if (nearPool && reed != null) batch.Add(reed, p, rot, Vector3.one * s, tint);
                    else if (kind < 0.2 && mangrove != null) batch.Add(mangrove, p, rot, Vector3.one * (s * 0.75f), new Color(0.62f, 0.68f, 0.64f));
                    else if (kind < 0.5 && dead != null) batch.Add(dead, p, rot, Vector3.one * (s * 1.3f), new Color(0.5f, 0.54f, 0.52f));
                    else if (kind < 0.68 && stump != null) batch.Add(stump, p, rot, Vector3.one * s, new Color(0.6f, 0.62f, 0.6f));
                    else if (kind < 0.78 && rock != null) batch.Add(rock, p, rot, Vector3.one * (s * 0.7f), new Color(0.5f, 0.55f, 0.52f));
                    else if (kind < 0.9 && reed != null) batch.Add(reed, p, rot, Vector3.one * (s * 0.8f), tint);
                    else proc.Gem(p + Vector3.up * (1.2f + (float)rnd.NextDouble() * 1.4f), 0.14f, 0.3f, KezorLook.Glow(KezorLook.Hex(KezorPalette.PantanoLugubre.Fatua), 0.2f));   // luz-fátua
                    continue;
                }
                if (nearPool && reed != null) batch.Add(reed, p, rot, Vector3.one * s, tint);
                else if (kind < 0.16 && mangrove != null) batch.Add(mangrove, p, rot, Vector3.one * (s * 0.75f), Color.white);
                else if (kind < 0.32 && dead != null) batch.Add(dead, p, rot, Vector3.one * (s * 1.2f), new Color(0.7f, 0.72f, 0.66f));
                else if (kind < 0.5 && stump != null) batch.Add(stump, p, rot, Vector3.one * s, Color.white);
                else if (kind < 0.62 && mush != null) batch.Add(mush, p, rot, Vector3.one * s, Color.white);
                else if (kind < 0.72 && rock != null) batch.Add(rock, p, rot, Vector3.one * (s * 0.7f), new Color(0.6f, 0.62f, 0.55f));
                else if (kind < 0.9 && reed != null) batch.Add(reed, p, rot, Vector3.one * (s * 0.8f), tint);
                else if (dead == null)
                {
                    proc.SetTRS(p, rot, Vector3.one * s);
                    proc.Cylinder(Vector3.zero, 0.25f, 0.1f, 3f, 5, KezorLook.Hex("#3a312a"));
                }
            }
            BuildSwampLandmarks(batch, rnd);
            batch.Build(IsGloom ? "Pântano Lúgubre (Blender)" : "Pântano (Blender)", parent, occluder: true);
            if (proc.VertexCount > 0) KezorLook.MakeObject(IsGloom ? "Pântano Lúgubre" : "Pântano", proc.ToMesh("swamp"), parent, occluder: true);
        }

        /// <summary>
        /// Marcos do brejo (kezor_pantano.py): barcos de pesca meio afundados na beira das poças grandes, com a proa para a água,
        /// e cabanas de palafita desabando longe das trilhas. No Lúgubre ficam cinzentos e longe da Ilha do Afogador.
        /// </summary>
        private static void BuildSwampLandmarks(StaticBatch batch, System.Random rnd)
        {
            var tint = IsGloom ? new Color(0.62f, 0.68f, 0.64f) : Color.white;
            bool Isle(float x, float z, float c) => IsGloom && Vector2.Distance(new Vector2(x, z), new Vector2(MapDefinition.IsleX, MapDefinition.IsleZ)) < MapDefinition.IsleRingRadius + c + 4f;
            var placed = new System.Collections.Generic.List<Vector3>();
            var boat = Env("BarcoAfundado");
            if (boat != null)
            {
                int n = 0;
                foreach (var o in _map.Obstacles)
                {
                    if (n >= 3 || o.R < 2.5f || rnd.NextDouble() < 0.4) continue;
                    float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
                    var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    float x = o.X + dir.x * (o.R + 1.4f), z = o.Z + dir.y * (o.R + 1.4f);
                    if (NearPortal(x, z, 8f) || Isle(x, z, 3f) || Vector2.Distance(new Vector2(x, z), new Vector2(_map.RespawnX, _map.RespawnZ)) < 10f) continue;
                    bool bad = false;
                    foreach (var q in _map.Obstacles) if ((q.X != o.X || q.Z != o.Z) && Vector2.Distance(new Vector2(x, z), new Vector2(q.X, q.Z)) < q.R + 2.5f) { bad = true; break; }
                    if (bad) continue;
                    // a proa (-Y no Blender, +Z no Unity) aponta para o centro da poça
                    var rot = Quaternion.LookRotation(new Vector3(-dir.x, 0f, -dir.y)) * Quaternion.Euler(0, (float)rnd.NextDouble() * 30f - 15f, 0);
                    batch.Add(boat, new Vector3(x, Height(x, z) - 0.15f, z), rot, Vector3.one, tint);
                    placed.Add(new Vector3(x, 3f, z));
                    n++;
                }
            }
            ScatterLandmarks(batch, rnd, placed, Env("PalafitaRuina"), 2, 3.5f, 12f, 60f, 0.95f, 1.1f, 0.1f, Isle, tint);
        }

        /// <summary>Ilha do Afogador: anel de pilares quebrados dentro do anel de poças e o altar com brilho verde-frio no centro.</summary>
        private static void BuildGloomIsle(MeshBuilder b, System.Random rnd, Transform parent)
        {
            float cx = MapDefinition.IsleX, cz = MapDefinition.IsleZ;
            var stone = KezorPalette.PantanoLugubre.Pedra;
            var glow = KezorLook.Glow(KezorLook.Hex(KezorPalette.PantanoLugubre.Fatua), 0.35f);
            // modelos do Blender (kezor_afogador.py): pilar afogado de 4,4 m (encurtado na altura sorteada) e o altar com o cristal
            var pillar = Env("PilarAfogado"); var altar = Env("AltarAfogador");
            var isle = new StaticBatch();
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4f + 0.2f, r = 7.5f;
                float x = cx + Mathf.Cos(a) * r, z = cz + Mathf.Sin(a) * r;
                float h = 1.2f + (float)rnd.NextDouble() * 3.2f;   // quebrados em alturas diferentes
                var at = new Vector3(x, Height(x, z) - 0.2f, z);
                if (pillar != null) isle.Add(pillar, at, Quaternion.Euler(0, k * 47f, 0), new Vector3(1f, h / 4.4f, 1f), Color.white);
                else b.Cylinder(at, 0.7f, 0.6f, h, 7, KezorLook.Hex(stone[k & 1]), KezorLook.Hex(stone[1]));
            }
            float y = Height(cx + 3f, cz);
            if (altar != null) isle.Add(altar, new Vector3(cx + 3f, y, cz), Quaternion.LookRotation(Vector3.left), Vector3.one, Color.white);
            else
            {
                b.Box(new Vector3(cx + 3f, y + 0.35f, cz), new Vector3(3.2f, 0.7f, 2.2f), KezorLook.Hex(stone[0]), KezorLook.Hex(stone[1]));   // altar
                b.Box(new Vector3(cx + 3f, y + 0.95f, cz), new Vector3(2.2f, 0.5f, 1.4f), KezorLook.Hex(stone[1]));
                b.Gem(new Vector3(cx + 3f, y + 1.7f, cz), 0.35f, 0.9f, glow);
            }
            isle.Build("Ilha do Afogador (Blender)", parent, occluder: true);
            b.Ring(new Vector3(cx, Height(cx, cz) + 0.04f, cz), 5.4f, 5.9f, 28, glow);
        }

        // ---------------------------------------------------------------- masmorras: Cripta de Vidro Negro e Catacumbas de Ossário
        /// <summary>Cores e peças de uma masmorra de salões (a mesma montagem serve à Cripta e às Catacumbas).</summary>
        private sealed class DungeonLook
        {
            public string Name = "";
            public string SlabA = "", SlabB = "", Seam = "", Wall = "", Carpet = "", Glow = "";
            public string[] Throne = new string[2];
            public bool Crystals;
            /// <summary>Colunas partidas com brasa e entulho (Cidadela) no lugar dos pilares de ossos (Catacumbas).</summary>
            public bool Ruins;
            /// <summary>Tinta das paredes do modelo do Blender (o modelo é o da Cripta).</summary>
            public Color WallTint = Color.white;
            /// <summary>Tapete do corredor do trono (x inicial, x final, z) e o trono (x).</summary>
            public float CarpetX0, CarpetX1, CarpetZ, ThroneX;
            /// <summary>Velas: luzes quentes fracas (Catacumbas).</summary>
            public (float x, float z)[] Candles = new (float, float)[0];

            public static readonly DungeonLook Crypt = new DungeonLook
            {
                Name = "Cripta", SlabA = "#3a3744", SlabB = "#2b2932", Seam = "#1e1c24", Wall = "#3a3842",
                Carpet = KezorPalette.CriptaVidroNegro.Tapete, Glow = KezorPalette.CriptaVidroNegro.Brilho, Throne = KezorPalette.CriptaVidroNegro.Trono,
                Crystals = true, CarpetX0 = 93, CarpetX1 = 113, CarpetZ = 60, ThroneX = 111.5f,
            };

            /// <summary>Catacumbas de Ossário (design/gdd/map-catacombs.md §3.3): osso velho, cera e chama fraca das velas.</summary>
            public static readonly DungeonLook Catacombs = new DungeonLook
            {
                Name = "Catacumbas", SlabA = KezorPalette.Mundo.Osso[0], SlabB = KezorPalette.CatacumbasOssario.Trono[1], Seam = KezorPalette.CatacumbasOssario.Tapete,
                Wall = KezorPalette.CatacumbasOssario.Trono[1], Carpet = KezorPalette.CatacumbasOssario.Tapete, Glow = KezorPalette.CatacumbasOssario.Brilho,
                Throne = KezorPalette.CatacumbasOssario.Trono, Crystals = false, CarpetX0 = 104, CarpetX1 = 125, CarpetZ = 65, ThroneX = 123.5f,
                Candles = new (float, float)[] { (18, 65), (56, 65), (56, 109), (56, 21), (95, 65), (119, 65) },
                WallTint = new Color(1.3f, 1.15f, 0.9f),
            };

            /// <summary>Cidadela Partida (design/gdd/map-broken-citadel.md §3.3): pedra cinza, basalto e brasa viva nas rachaduras.</summary>
            public static readonly DungeonLook Citadel = new DungeonLook
            {
                Name = "Cidadela", SlabA = KezorPalette.CidadelaPartida.Pedra[0], SlabB = KezorPalette.CidadelaPartida.Pedra[1], Seam = KezorPalette.CidadelaPartida.Basalto,
                Wall = KezorPalette.CidadelaPartida.Pedra[0], Carpet = KezorPalette.CidadelaPartida.Tapete, Glow = KezorPalette.CidadelaPartida.Brasa,
                Throne = new[] { KezorPalette.CidadelaPartida.Basalto, KezorPalette.CidadelaPartida.Pedra[0] }, Crystals = false, Ruins = true,
                CarpetX0 = 156, CarpetX1 = 175, CarpetZ = 85, ThroneX = 173.5f,
                Candles = new (float, float)[] { (18, 85), (64, 85), (64, 137), (64, 33), (113, 85), (146, 85), (170, 85) },
                WallTint = new Color(1.05f, 1.0f, 0.95f),
            };
        }

        private static bool CryptFloor(float x, float z)
        {
            foreach (var f in _map.Floors) if (f.Contains(x, z, 0f)) return true;
            return false;
        }

        private static void BuildCrypt(Transform parent, DungeonLook look)
        {
            // chão: lajes de 2 m (shader de terreno com textura de calçamento/cascalho), rejunte escuro por baixo
            var floor = new MeshBuilder();
            var seam = KezorLook.Hex(look.Seam);
            var fv = new List<Vector3>(); var fc = new List<Color>(); var fu1 = new List<Vector2>(); var fu2 = new List<Vector2>(); var ft = new List<int>();
            var frnd = new System.Random(808);
            for (int x = 0; x < (int)_map.Size; x += 2)
                for (int z = 0; z < (int)_map.Size; z += 2)
                {
                    if (!CryptFloor(x + 1, z + 1)) continue;
                    var col = Color.Lerp(KezorLook.Hex(look.SlabA), KezorLook.Hex(look.SlabB), (float)frnd.NextDouble());
                    float g = (float)frnd.NextDouble() * 0.35f;                           // lajes mais gastas (cascalho)
                    float y = -0.02f + (float)frnd.NextDouble() * 0.03f;
                    int b0 = fv.Count;
                    // laje com chanfro: topo + 4 bordas inclinadas
                    float o = 0.97f, i0 = 0.9f;
                    var top = new[] { new Vector3(x + 1 - i0, y, z + 1 - i0), new Vector3(x + 1 - i0, y, z + 1 + i0), new Vector3(x + 1 + i0, y, z + 1 + i0), new Vector3(x + 1 + i0, y, z + 1 - i0) };
                    var bot = new[] { new Vector3(x + 1 - o, y - 0.07f, z + 1 - o), new Vector3(x + 1 - o, y - 0.07f, z + 1 + o), new Vector3(x + 1 + o, y - 0.07f, z + 1 + o), new Vector3(x + 1 + o, y - 0.07f, z + 1 - o) };
                    fv.AddRange(top); fv.AddRange(bot);
                    for (int k = 0; k < 8; k++) { fc.Add(k < 4 ? col : col * 0.8f); fu1.Add(Vector2.zero); fu2.Add(new Vector2(1f - g, g)); }
                    ft.AddRange(new[] { b0, b0 + 1, b0 + 2, b0, b0 + 2, b0 + 3 });
                    for (int k = 0; k < 4; k++)
                    {
                        int a0 = b0 + k, a1 = b0 + (k + 1) % 4, c0 = b0 + 4 + k, c1 = b0 + 4 + (k + 1) % 4;
                        ft.AddRange(new[] { c0, c1, a1, c0, a1, a0 });
                    }
                    floor.Box(new Vector3(x + 1, -0.12f, z + 1), new Vector3(2f, 0.08f, 2f), seam);
                }
            if (fv.Count > 0)
            {
                var fm = new Mesh { name = "crypt slabs", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                fm.SetVertices(fv); fm.SetColors(fc); fm.SetUVs(1, fu1); fm.SetUVs(2, fu2); fm.SetTriangles(ft, 0);
                fm.RecalculateNormals(); fm.RecalculateBounds();
                var fgo = KezorLook.MakeObject(look.Name + " — lajes", fm, parent);
                fgo.GetComponent<MeshRenderer>().sharedMaterial = TerrainMaterial;
                MakeGround(fgo, fm);
            }
            // tapete rúnico até o trono
            // vidro negro: tapete escuro com filete de brilho frio (o violeta era a cor do +13, reservada aos itens)
            float cx = (look.CarpetX0 + look.CarpetX1) / 2f, cw = look.CarpetX1 - look.CarpetX0;
            floor.Box(new Vector3(cx, 0.01f, look.CarpetZ), new Vector3(cw, 0.02f, 2.4f), KezorLook.Hex(look.Carpet));
            floor.Box(new Vector3(cx, 0.02f, look.CarpetZ), new Vector3(cw, 0.02f, 0.2f), KezorLook.Glow(KezorLook.Hex(look.Glow), 0.6f));
            // velas (Catacumbas): o candelabro de ferro do kit gótico (kezor_gotico.py); sem ele, castiçal baixo com chama emissiva
            var candelabra = Env("Candelabro");
            var candleBatch = new StaticBatch();
            foreach (var (vx, vz) in look.Candles)
            {
                if (candelabra != null) candleBatch.Add(candelabra, new Vector3(vx, 0, vz), Quaternion.Euler(0, (vx * 31f + vz * 17f) % 360f, 0), Vector3.one, Color.white);
                else
                {
                    floor.Cylinder(new Vector3(vx, 0, vz), 0.18f, 0.12f, 0.9f, 6, KezorLook.Hex(look.Throne[1]));
                    floor.Gem(new Vector3(vx, 1.05f, vz), 0.07f, 0.18f, KezorLook.Glow(KezorLook.Hex(look.Glow)));
                }
                LocalLights.Add(new Vector3(vx, 1.4f, vz), KezorLook.Hex(look.Glow), 7f);
            }
            if (candleBatch.VertexCount > 0) candleBatch.Build(look.Name + " — candelabros (Blender)", parent);
            KezorLook.MakeObject(look.Name + " — chão", floor.ToMesh("dungeon floor"), parent);

            // paredes: blocos de 2 m nas bordas dos retângulos onde o lado de fora é parede (não há outro chão)
            var walls = new StaticBatch { Building = true };
            var decor = new StaticBatch();   // miudezas de salão (entulho, crânios, caixões, velas): sem a troca de material das paredes
            var wallPf = Env("ParedeCripta");
            var proc = new MeshBuilder();
            var wallCol = KezorLook.Hex(look.Wall);
            foreach (var f in _map.Floors)
            {
                void Edge(float ax, float az, float bx, float bz, float nx, float nz, float yaw)
                {
                    float len = Vector2.Distance(new Vector2(ax, az), new Vector2(bx, bz));
                    int n = Mathf.Max(1, Mathf.RoundToInt(len / 2f));
                    for (int i = 0; i < n; i++)
                    {
                        float t = (i + 0.5f) / n;
                        float x = Mathf.Lerp(ax, bx, t), z = Mathf.Lerp(az, bz, t);
                        if (CryptFloor(x + nx * 0.6f, z + nz * 0.6f)) continue;     // abertura para outro salão/corredor
                        var p = new Vector3(x + nx * 0.4f, 0, z + nz * 0.4f);
                        var rot = Quaternion.Euler(0, yaw, 0);
                        if (wallPf != null) walls.Add(wallPf, p, rot, new Vector3(len / n / 2f * 1.02f, 1.7f, 1f), look.WallTint);
                        else { proc.SetTRS(p, rot, Vector3.one); proc.Box(new Vector3(0, 1.6f, 0), new Vector3(len / n, 3.2f, 0.8f), wallCol); }
                    }
                }
                Edge(f.X0, f.Z0, f.X1, f.Z0, 0, -1, 0);      // sul
                Edge(f.X0, f.Z1, f.X1, f.Z1, 0, 1, 180);     // norte
                Edge(f.X0, f.Z0, f.X0, f.Z1, -1, 0, 90);     // oeste
                Edge(f.X1, f.Z0, f.X1, f.Z1, 1, 0, -90);     // leste
            }
            // pilares (mesmos obstáculos do servidor) e cristais junto das paredes
            var pillar = Env("PilarCripta"); var crystal = Env("CristalNegro");
            foreach (var o in _map.Obstacles)
                if (pillar != null && look.Crystals) walls.Add(pillar, new Vector3(o.X, 0, o.Z), Quaternion.identity, new Vector3(1f, 1.6f, 1f), Color.white);
            var rnd = new System.Random(5151);
            foreach (var f in _map.Floors)
            {
                float w = f.X1 - f.X0, d = f.Z1 - f.Z0;
                if (w < 12 || d < 12 || !look.Crystals) continue;   // só nos salões da Cripta
                for (int i = 0; i < 6; i++)
                {
                    bool side = rnd.NextDouble() < 0.5;
                    float x = side ? (rnd.NextDouble() < 0.5 ? f.X0 + 1.2f : f.X1 - 1.2f) : Mathf.Lerp(f.X0 + 2, f.X1 - 2, (float)rnd.NextDouble());
                    float z = side ? Mathf.Lerp(f.Z0 + 2, f.Z1 - 2, (float)rnd.NextDouble()) : (rnd.NextDouble() < 0.5 ? f.Z0 + 1.2f : f.Z1 - 1.2f);
                    if (crystal != null) walls.Add(crystal, new Vector3(x, 0, z), Quaternion.Euler(0, (float)rnd.NextDouble() * 360, 0), Vector3.one * (1.2f + (float)rnd.NextDouble() * 0.9f), Color.white);
                }
            }
            // Cripta: vigias de vidro negro de costas para as paredes compridas dos salões e montes de cacos caídos do teto
            var statue = Env("EstatuaVigia"); var shards = Env("EstilhacosVidro");
            if (look.Crystals && (statue != null || shards != null))
            {
                var crnd = new System.Random(5252);
                foreach (var f in _map.Floors)
                {
                    float w = f.X1 - f.X0, d = f.Z1 - f.Z0;
                    if (w < 12 || d < 12) continue;
                    bool alongX = w >= d;   // as estátuas ficam nas duas paredes compridas, olhando para o meio
                    if (statue != null)
                        for (int i = 0; i < 2; i++)
                        {
                            float u = Mathf.Lerp(0.3f, 0.7f, i);
                            float x = alongX ? Mathf.Lerp(f.X0, f.X1, u) : (i == 0 ? f.X0 + 1.3f : f.X1 - 1.3f);
                            float z = alongX ? (i == 0 ? f.Z0 + 1.3f : f.Z1 - 1.3f) : Mathf.Lerp(f.Z0, f.Z1, u);
                            if (!CryptFloor(x, z) || NearObstacle(x, z, 1.6f)) continue;
                            var inward = new Vector3((f.X0 + f.X1) / 2f - x, 0, (f.Z0 + f.Z1) / 2f - z);
                            if (alongX) inward.x = 0; else inward.z = 0;
                            decor.Add(statue, new Vector3(x, 0, z), Quaternion.LookRotation(inward.normalized), Vector3.one, Color.white);
                        }
                    if (shards != null)
                        for (int i = 0; i < 4; i++)
                        {
                            float x = Mathf.Lerp(f.X0 + 2.5f, f.X1 - 2.5f, (float)crnd.NextDouble()), z = Mathf.Lerp(f.Z0 + 2.5f, f.Z1 - 2.5f, (float)crnd.NextDouble());
                            if (NearObstacle(x, z, 1.5f) || Mathf.Abs(z - look.CarpetZ) < 2f) continue;   // fora do tapete do trono
                            decor.Add(shards, new Vector3(x, 0, z), Quaternion.Euler(0, (float)crnd.NextDouble() * 360f, 0), Vector3.one * (0.8f + (float)crnd.NextDouble() * 0.5f), Color.white);
                        }
                }
            }
            // trono do soberano
            var throne = new MeshBuilder();
            float tx = look.ThroneX, tz = look.CarpetZ;
            // modelo do Blender por masmorra (kezor_tronos2.py), de frente para o oeste; sem ele, as caixas e a gema de antes
            string throneModel = look.Ruins ? "Environment/TronoCidadela" : look.Crystals ? "Environment/TronoCripta" : "Environment/TronoOssario";
            if (!PlaceThrone(throneModel, "Trono do soberano", parent, new Vector3(tx, 0f, tz)))
            {
                throne.Box(new Vector3(tx, 0.3f, tz), new Vector3(2.6f, 0.6f, 4f), KezorLook.Hex(look.Throne[1]));
                throne.Box(new Vector3(tx + 1.1f, 2.0f, tz), new Vector3(0.6f, 3.4f, 2.6f), KezorLook.Hex(look.Throne[0]));
                throne.Gem(new Vector3(tx + 0.8f, 3.9f, tz), 0.4f, 0.9f, KezorLook.Glow(KezorLook.Hex(look.Glow)));
            }
            if (look.Ruins)
            {   // Cidadela: colunas partidas em alturas diferentes (os obstáculos do servidor), com uma racha de brasa, e entulho nas paredes
                var stoneA = KezorLook.Hex(look.SlabA); var stoneB = KezorLook.Hex(look.SlabB);
                var ember = KezorLook.Glow(KezorLook.Hex(look.Glow), 0.5f);
                var rrnd = new System.Random(7171);
                var rubbleRock = Env("Pedra");
                foreach (var o in _map.Obstacles)
                {
                    float h = 1.6f + (float)rrnd.NextDouble() * 3.4f;
                    if (PlacePillar("Environment/ColunaPartida", "Coluna partida", parent, o, h / 3.5f, (float)rrnd.NextDouble() * 360f)) continue;
                    throne.Cylinder(new Vector3(o.X, 0, o.Z), o.R * 0.95f, o.R * 0.85f, h, 8, stoneA, stoneB);
                    throne.Box(new Vector3(o.X + o.R * 0.8f, h * 0.5f, o.Z), new Vector3(0.08f, h * 0.7f, 0.25f), ember);   // racha de brasa
                }
                foreach (var f in _map.Floors)
                {
                    if (f.X1 - f.X0 < 12 || f.Z1 - f.Z0 < 12) continue;
                    for (int i = 0; i < 7; i++)
                    {
                        bool side = rrnd.NextDouble() < 0.5;
                        float x = side ? (rrnd.NextDouble() < 0.5 ? f.X0 + 1f : f.X1 - 1f) : Mathf.Lerp(f.X0 + 2, f.X1 - 2, (float)rrnd.NextDouble());
                        float z = side ? Mathf.Lerp(f.Z0 + 2, f.Z1 - 2, (float)rrnd.NextDouble()) : (rrnd.NextDouble() < 0.5 ? f.Z0 + 1f : f.Z1 - 1f);
                        float s = 0.6f + (float)rrnd.NextDouble() * 0.7f;
                        if (rubbleRock != null)   // entulho: a pedra do Blender com a cor das lajes
                            decor.Add(rubbleRock, new Vector3(x, -0.1f, z), Quaternion.Euler(0, (float)rrnd.NextDouble() * 360f, 0), new Vector3(1.1f, 0.6f, 0.95f) * s,
                                      ((i & 1) == 0 ? stoneA : stoneB) * 1.6f);
                        else throne.Ico(new Vector3(x, 0.25f * s, z), new Vector3(1.1f, 0.5f, 0.9f) * s, (i & 1) == 0 ? stoneA : stoneB, 0.25f, i * 31 + (int)x);
                    }
                }
            }
            else if (!look.Crystals)
            {   // Catacumbas: pilares de ossos empilhados (os obstáculos do servidor) e pilhas de crânios junto das paredes
                var bone = KezorLook.Hex(KezorPalette.Mundo.Osso[1]); var boneDark = KezorLook.Hex(KezorPalette.Mundo.Osso[0]);
                foreach (var o in _map.Obstacles)
                {
                    if (PlacePillar("Environment/PilarOssos", "Pilar de ossos", parent, o, 1f, (o.X * 37f + o.Z * 11f) % 360f)) continue;
                    throne.Cylinder(new Vector3(o.X, 0, o.Z), o.R * 0.95f, o.R * 0.8f, 3.4f, 7, boneDark);
                    for (int k = 0; k < 4; k++) throne.Box(new Vector3(o.X, 0.6f + k * 0.8f, o.Z), new Vector3(o.R * 1.9f, 0.18f, o.R * 1.9f), bone);
                }
                var brnd = new System.Random(6161);
                var skulls = Env("PilhaCranios"); var coffin = Env("Caixao"); var floorCandles = Env("VelasChao");
                foreach (var f in _map.Floors)
                {
                    if (f.X1 - f.X0 < 12 || f.Z1 - f.Z0 < 12) continue;
                    for (int i = 0; i < 8; i++)
                    {
                        bool side = brnd.NextDouble() < 0.5;
                        float x = side ? (brnd.NextDouble() < 0.5 ? f.X0 + 0.9f : f.X1 - 0.9f) : Mathf.Lerp(f.X0 + 2, f.X1 - 2, (float)brnd.NextDouble());
                        float z = side ? Mathf.Lerp(f.Z0 + 2, f.Z1 - 2, (float)brnd.NextDouble()) : (brnd.NextDouble() < 0.5 ? f.Z0 + 0.9f : f.Z1 - 0.9f);
                        float s = 0.5f + (float)brnd.NextDouble() * 0.5f;
                        // junto da parede: pilhas de crânios, caixões encostados e velas no chão (kit gótico); sem eles, caixa e gema de osso
                        bool alongZ = side;   // na parede oeste/leste o caixão corre em Z
                        double pick = brnd.NextDouble();
                        if (pick < 0.5 && skulls != null) decor.Add(skulls, new Vector3(x, 0, z), Quaternion.Euler(0, (float)brnd.NextDouble() * 360f, 0), Vector3.one * (0.8f + s * 0.4f), Color.white);
                        else if (pick < 0.75 && coffin != null) decor.Add(coffin, new Vector3(x, 0, z), Quaternion.Euler(0, (alongZ ? 0f : 90f) + (float)brnd.NextDouble() * 16f - 8f, 0), Vector3.one, Color.white);
                        else if (floorCandles != null) decor.Add(floorCandles, new Vector3(x, 0, z), Quaternion.Euler(0, (float)brnd.NextDouble() * 360f, 0), Vector3.one, Color.white);
                        else
                        {
                            throne.Box(new Vector3(x, 0.2f * s, z), new Vector3(1.2f * s, 0.4f * s, 1.0f * s), boneDark);
                            throne.Gem(new Vector3(x, 0.55f * s, z), 0.22f * s, 0.3f * s, bone);
                        }
                    }
                }
            }
            KezorLook.MakeObject("Trono", throne.ToMesh("throne"), parent);
            walls.Build(look.Name + " (Blender)", parent, occluder: true);
            if (decor.VertexCount > 0) decor.Build(look.Name + " — miudezas (Blender)", parent);
            if (proc.VertexCount > 0) KezorLook.MakeObject(look.Name + " — paredes", proc.ToMesh("dungeon walls"), parent, occluder: true);
        }
    }

    /// <summary>Vórtice do portal: gira em torno do próprio eixo e pulsa.</summary>
    public sealed class PortalSwirl : MonoBehaviour
    {
        private Vector3 _baseScale;
        private void Start() { _baseScale = transform.localScale; }
        private void Update()
        {
            transform.localRotation = Quaternion.Euler(0, 0, Time.time * 70f);
            float s = 1f + Mathf.Sin(Time.time * 2.5f) * 0.05f;
            transform.localScale = _baseScale * s;
        }
    }
}
