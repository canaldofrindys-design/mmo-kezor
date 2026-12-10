using UnityEngine;
using Kezor.Core.World;

namespace Kezor.Client
{
    /// <summary>
    /// Monta o mapa atual de forma procedural e determinística (mesma seed = mesmo mapa em todos os clientes):
    /// Vale de Brasalume (clareira da Fonte, estradas, florestas), Pântano de Turfa Negra (charco, poças, juncos) e
    /// Cripta de Vidro Negro (salões e corredores com paredes e cristais). Colisão e posições vêm do MapDefinition.
    /// </summary>
    public static partial class WorldBuilder
    {
        public static float TownWallRadius => _map.HasWall ? _map.WallRadius : 45f;
        /// <summary>Árvores e pedras do bosque (modelos v2 já em tamanho real): 3–5× a altura do herói.</summary>
        public const float TreeScale = 1.25f;
        private static MapDefinition _map = MapDefinition.Get(MapDefinition.ValeId);
        public static MapDefinition Current => _map;

        public static float Height(float x, float z)
        {
            if (_map.Id == MapDefinition.SwampId || _map.Id == MapDefinition.GloomMarshId) return SwampHeight(x, z);
            if (_map.Floors.Count > 0 || _map.ArtId == MapDefinition.FortressId) return 0f;   // masmorras (Cripta, Catacumbas) e Fortaleza: chão plano
            if (_map.Id == MapDefinition.EscarpId || _map.Id == MapDefinition.FrostPeakId) return FrostHeight(x, z);
            if (_map.Id == MapDefinition.SaltDunesId) return DunesHeight(x, z);
            if (_map.Id == MapDefinition.VigilId) return VigilHeight(x, z);
            if (_map.Id == MapDefinition.ArenaId) return ArenaHeight(x, z);
            float h = (Mathf.PerlinNoise(x * 0.045f + 11.3f, z * 0.045f + 7.1f) - 0.5f) * 3.2f
                    + (Mathf.PerlinNoise(x * 0.16f + 3.7f, z * 0.16f + 1.9f) - 0.5f) * 0.7f;
            float dTown = TownDist(x, z);
            h *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(TownWallRadius + 4f, TownWallRadius + 14f, dTown));
            if (IsRoad(x, z)) h *= 0.35f;
            float edge = Mathf.Min(Mathf.Min(x, z), Mathf.Min(_map.Size - x, _map.Size - z));
            if (edge < 10f) h += Mathf.Pow((10f - edge) / 10f, 1.6f) * (9f + Mathf.PerlinNoise(x * 0.2f, z * 0.2f) * 6f);
            if (_map.RiverX0 > 0) h = RiverShape(x, z, h);
            return h;
        }

        /// <summary>Distância "quadrada" ao centro da cidade (a muralha v4 é quadrada); nos mapas sem muralha, a distância comum.</summary>
        public static float TownDist(float x, float z) =>
            _map.HasWall ? _map.TownDistance(x, z) : Vector2.Distance(new Vector2(x, z), new Vector2(_map.SafeX, _map.SafeZ));

        public static bool IsRoad(float x, float z)
        {
            if (_map.Id != MapDefinition.ValeId) return false;
            if (_map.HasWall && TownDist(x, z) < TownWallRadius + 1f) return _map.IsTownStreet(x, z) || Mathf.Abs(TownDist(x, z) - TownWallRadius) < 1.5f;
            if (_map.OnBridge(x, z)) return true;
            return Mathf.Abs(x - _map.RoadCenterX(z)) < RoadHalf || Mathf.Abs(z - _map.RoadCenterZ(x)) < RoadHalf;
        }

        /// <summary>
        /// Chão livre para a fauna do cliente (AmbientFauna). No Vale: longe da muralha, da borda, dos portais, das clareiras
        /// góticas e dos obstáculos do servidor (com <paramref name="avoidRoad"/>, fora das estradas também). Nas Dunas: fora do
        /// que bloqueia o caminho. Nos outros mapas, nunca.
        /// </summary>
        public static bool IsWildGround(float x, float z, float clear, bool avoidRoad = true)
        {
            if (_map.Floors.Count > 0)   // masmorras: dentro dos salões e corredores, longe dos portais e dos pilares
                return !_map.IsBlocked(x, z) && !NearPortal(x, z, 5f) && !NearObstacle(x, z, clear);
            if (_map.Id == MapDefinition.SaltDunesId || _map.Id == MapDefinition.FrostPeakId || _map.Id == MapDefinition.EscarpId)
            {   // dunas, pico e escarpa: longe da borda, dos portais, dos poços de sal, das colunas e das muralhas do templo
                float e = Mathf.Min(Mathf.Min(x, z), Mathf.Min(_map.Size - x, _map.Size - z));
                return e >= 12f && !NearPortal(x, z, 8f) && !_map.IsBlocked(x, z) && !NearObstacle(x, z, clear);
            }
            if (_map.Id != MapDefinition.ValeId) return false;
            if (TownDist(x, z) < TownWallRadius + 14f) return false;
            float edge = Mathf.Min(Mathf.Min(x, z), Mathf.Min(_map.Size - x, _map.Size - z));
            if (edge < 14f) return false;
            if (avoidRoad && IsRoad(x, z)) return false;
            if (_map.InRiver(x, z, clear + 3f)) return false;
            return !NearPortal(x, z, 8f) && !InGothicClearing(x, z) && !NearObstacle(x, z, clear);
        }

        /// <summary>Prefab do Blender (Resources/Models/Environment) com malhas legíveis, ou null → usa o procedural.</summary>
        private static GameObject? Env(string name)
        {
            var pf = ModelLibrary.Prefab("Environment/" + name);
            if (pf == null) return null;
            if (!ModelLibrary.IsReadable(pf)) { Debug.LogWarning($"[Kezor] {name}.fbx sem Read/Write; usando o procedural."); return null; }
            return pf;
        }

        private static Transform? FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) { var r = FindDeep(c, name); if (r != null) return r; }
            return null;
        }

        public static GameObject Build() => Build(MapDefinition.Get(MapDefinition.ValeId));

        public static GameObject Build(MapDefinition map)
        {
            _map = map;
            LocalLights.Clear();
            var root = new GameObject("Mundo — " + map.Name);
            bool gothicDone = false;
            switch (map.ArtId)
            {
                case MapDefinition.FortressId: BuildFortress(root.transform); break;
                case MapDefinition.SwampId:
                case MapDefinition.GloomMarshId: BuildSwamp(root.transform); break;
                case MapDefinition.CryptId: BuildCrypt(root.transform, DungeonLook.Crypt); break;
                case MapDefinition.CatacombsId: BuildCrypt(root.transform, DungeonLook.Catacombs); break;
                case MapDefinition.BrokenCitadelId: BuildCrypt(root.transform, DungeonLook.Citadel); break;
                case MapDefinition.EscarpId:
                case MapDefinition.FrostPeakId: BuildEscarpment(root.transform); break;
                case MapDefinition.SaltDunesId: BuildDunes(root.transform); break;
                case MapDefinition.VigilId: BuildVigil(root.transform); break;
                case MapDefinition.ArenaId: BuildArena(root.transform); break;
                default:
                    BuildTerrain(root.transform);
                    BuildTown(root.transform);
                    BuildRiver(root.transform);
                    BuildGothic(root.transform);      // antes do bosque: as clareiras dos cemitérios e ruínas ficam sem árvore
                    BuildNature(root.transform);
                    BuildValeLandmarks(root.transform);
                    BuildVaultChest(root.transform);
                    BuildCraftBench(root.transform);
                    gothicDone = true;
                    break;
            }
            if (!gothicDone) BuildGothic(root.transform);   // camada gótica: cemitérios, ruínas, lampiões, névoa e feixes de luar
            BuildPortals(root.transform);
            if (map.Floors.Count == 0 && map.Id != MapDefinition.EscarpId && map.Id != MapDefinition.FrostPeakId && map.Id != MapDefinition.SaltDunesId && map.Id != MapDefinition.GloomMarshId && map.Id != MapDefinition.VigilId && map.Id != MapDefinition.ArenaId && map.ArtId != MapDefinition.FortressId) GroundScatter.Build(root.transform, map);   // grama, flores, pedrinhas, poças
            AmbientFx.Build(root.transform, map);                                            // vagalumes, poeira
            CrowFlock.Build(root.transform, map);                                            // corvos rodeando cemitérios, pântanos e a Fortaleza
            AmbientFauna.Build(root.transform, map);                                         // cervos e coelhos pastando no Bosque Cinzento
            BatSwarm.Build(root.transform, map);                                             // morcegos nos salões da Cripta e das Catacumbas
            if (map.Id == MapDefinition.ValeId) TownAmbience.Build(root.transform, map);    // fonte, forja, mercado, grilos, coruja
            return root;
        }

        /// <summary>
        /// Centro do Vale (clareira da Fonte, 2026-12-10): a cidade saiu inteira até a nova direção de arte ser decidida. Fica só o
        /// piso de lajes em volta da Fonte da Brasa, onde o herói desperta, com a gema girando.
        /// </summary>
        private static void BuildTown(Transform parent)
        {
            float cx = _map.SafeX, cz = _map.SafeZ;
            // ---- praça: piso de lajes (malha própria) e a Fonte da Brasa com a gema girando
            var pisoPf = Env("Praca4");
            if (pisoPf != null)
            {
                var piso = new StaticBatch();
                float ps = MapDefinition.PlazaRadius / 15f;   // o piso Praca4 tem 15 m de raio
                piso.Add(pisoPf, Matrix4x4.TRS(new Vector3(cx, 0.01f, cz), Quaternion.identity, new Vector3(ps, 1f, ps)), Color.white);
                piso.Build("Praça da Fonte (piso)", parent, occluder: false);
            }
            var fonte = ModelLibrary.Instantiate("Environment/Fonte4", "Fonte da Brasa", parent);
            if (fonte != null)
            {
                fonte.transform.localPosition = new Vector3(cx, 0, cz);
                fonte.transform.localScale = Vector3.one * MapDefinition.FountainScale;
                var gem = FindDeep(fonte.transform, "Gem");
                if (gem != null) gem.gameObject.AddComponent<Spinner>();
            }
            float fs = MapDefinition.FountainScale;
            LocalLights.Add(new Vector3(cx, 6.8f * fs, cz), new Color(1f, 0.6f, 0.25f), 13f * fs);
            AmbientFx.Embers(parent, new Vector3(cx, 6.2f * fs, cz), 0.3f * fs, 7f * fs);
        }

        private static void BuildNature(Transform parent)
        {
            var rnd = new System.Random(4242);
            int nc = Mathf.CeilToInt(_map.Size / 40f);
            var chunks = new MeshBuilder[nc, nc];
            var batches = new StaticBatch[nc, nc];
            for (int i = 0; i < nc; i++) for (int j = 0; j < nc; j++) { chunks[i, j] = new MeshBuilder(); batches[i, j] = new StaticBatch(); }
            var rockPfs = new[] { Env("Pedra2A") ?? Env("Pedra"), Env("Pedra2B") ?? Env("Pedra") };
            var pinePfs = new[] { Env("Pinheiro2A") ?? Env("Pinheiro"), Env("Pinheiro2B") ?? Env("Pinheiro") };
            var leafPfs = new[] { Env("Arvore2A") ?? Env("ArvoreCopa"), Env("Arvore2B") ?? Env("ArvoreCopa") };
            var deadPf = Env("ArvoreMorta");
            var trunk = KezorLook.Hex("#4a3627");
            // mundo aberto: no Vale grande a mata vem em manchas (Perlin) com campinas abertas entre elas
            bool open = _map.Size > 400f;
            int count = Mathf.RoundToInt(700f * (_map.Size * _map.Size) / (160f * 160f) * (open ? 0.75f : 1f));
            for (int k = 0; k < count; k++)
            {
                float x = (float)rnd.NextDouble() * _map.Size, z = (float)rnd.NextDouble() * _map.Size;
                float dTown = Vector2.Distance(new Vector2(x, z), new Vector2(_map.SafeX, _map.SafeZ));
                if (TownDist(x, z) < TownWallRadius + 8f || IsRoad(x, z) || IsRoad(x + 1.5f, z + 1.5f) || IsRoad(x - 1.5f, z - 1.5f) || NearPortal(x, z, 6f)) continue;
                if (InGothicClearing(x, z)) continue;
                if (_map.InRiver(x, z, 4f)) continue;
                if (open && Mathf.PerlinNoise(x * 0.011f + 5.3f, z * 0.011f + 2.9f) < 0.42f && rnd.NextDouble() < 0.88) continue;   // campina
                bool nearSpawn = false;
                foreach (var g in _map.Spawns) if (Vector2.Distance(new Vector2(x, z), new Vector2(g.X, g.Z)) < g.Radius * 0.6f) { nearSpawn = true; break; }
                if (nearSpawn && rnd.NextDouble() < 0.8) continue;
                int ci = Mathf.Clamp((int)(x / 40), 0, nc - 1), cj = Mathf.Clamp((int)(z / 40), 0, nc - 1);
                var rockPf = rockPfs[k & 1]; var pinePf = pinePfs[k & 1]; var leafPf = leafPfs[(k >> 1) & 1];
                var b = chunks[ci, cj];
                var sb = batches[ci, cj];
                float y = Height(x, z);
                var p = new Vector3(x, y - 0.1f, z);
                float s = (0.7f + (float)rnd.NextDouble() * 0.8f) * TreeScale;
                double kind = rnd.NextDouble();
                float far = Mathf.InverseLerp(TownWallRadius + 33f, TownWallRadius + 98f + (open ? 120f : 0f), TownDist(x, z));
                var rot = Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0);
                b.SetTRS(p, rot, Vector3.one * s);
                var cool = Color.Lerp(Color.white, new Color(0.66f, 0.7f, 0.8f), far);
                if (kind < 0.12 && rockPf != null) sb.Add(rockPf, p, rot, Vector3.one * (s * 0.8f), Color.white);
                else if (kind >= 0.12 && kind < 0.55 + far * 0.25 && pinePf != null) sb.Add(pinePf, p, rot, Vector3.one * s, cool);
                else if (!(kind < 0.55 + far * 0.25) && far > 0.6 && kind > 0.9 && deadPf != null) { rnd.NextDouble(); sb.Add(deadPf, p, rot, Vector3.one * s, Color.white); }
                else if (!(kind < 0.55 + far * 0.25) && !(far > 0.6 && kind > 0.9) && leafPf != null) sb.Add(leafPf, p, rot, Vector3.one * s, cool);
                else if (kind < 0.12)
                {   // pedra
                    b.Ico(new Vector3(0, 0.3f, 0), new Vector3(0.9f, 0.6f, 0.8f), KezorLook.Hex("#6e6a64"), 0.25f, k, KezorLook.Hex("#5c5853"));
                }
                else if (kind < 0.55 + far * 0.25)
                {   // pinheiro
                    var g1 = Color.Lerp(KezorLook.Hex("#2f5a3a"), KezorLook.Hex("#1f3d2c"), far);
                    var g2 = g1 * 1.15f; g2.a = 1;
                    b.Cylinder(Vector3.zero, 0.22f, 0.16f, 1.0f, 5, trunk);
                    b.Cone(new Vector3(0, 0.8f, 0), 1.5f, 2.0f, 6, g1);
                    b.Cone(new Vector3(0, 1.9f, 0), 1.15f, 1.8f, 6, g2);
                    b.Cone(new Vector3(0, 2.9f, 0), 0.75f, 1.5f, 6, g1);
                }
                else if (far > 0.6 && kind > 0.9)
                {   // árvore morta
                    b.Cylinder(Vector3.zero, 0.25f, 0.1f, 3.2f, 5, KezorLook.Hex("#3a312a"));
                    b.SetTRS(p + Vector3.up * 2f * s, Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 50f), Vector3.one * s);
                    b.Cylinder(Vector3.zero, 0.1f, 0.03f, 1.3f, 4, KezorLook.Hex("#3a312a"));
                }
                else
                {   // árvore de copa
                    var leaf = Color.Lerp(KezorLook.Hex("#5b7d34"), KezorLook.Hex("#3c5a2e"), far);
                    b.Cylinder(Vector3.zero, 0.25f, 0.18f, 1.6f, 5, trunk);
                    b.Ico(new Vector3(0, 2.3f, 0), new Vector3(1.4f, 1.2f, 1.4f), leaf, 0.2f, k, leaf * 0.85f);
                }
            }
            for (int i = 0; i < nc; i++) for (int j = 0; j < nc; j++)
                {
                    if (chunks[i, j].VertexCount > 0) KezorLook.MakeObject($"Natureza {i},{j}", chunks[i, j].ToMesh("nature"), parent, occluder: true);
                    batches[i, j].Build($"Natureza (Blender) {i},{j}", parent, occluder: true);
                }
        }

        /// <summary>
        /// Marcos das estradas e da mata do Vale (kezor_vale.py): marcos de pedra a cada ~38 m dos dois lados das estradas, um
        /// altarzinho de beira de estrada no lugar de cada terceiro marco, uma placa de encruzilhada em cada saída da vila e
        /// acampamentos abandonados no meio do mato, mais arbustos de sub-bosque pelo campo. Só visuais (sem colisão no servidor). Sem os modelos, nada é desenhado.
        /// </summary>
        private static void BuildValeLandmarks(Transform parent)
        {
            if (_map.Id != MapDefinition.ValeId) return;
            var stone = Env("MarcoEstrada"); var shrine = Env("SantuarioBeira"); var sign = Env("PlacaEncruzilhada"); var camp = Env("AcampamentoAbandonado");
            if (stone == null && shrine == null && sign == null && camp == null && Env("Arbusto") == null) return;
            var batch = new StaticBatch();
            var rnd = new System.Random(4343);
            float cx = _map.SafeX, cz = _map.SafeZ;
            // centro da estrada: a vertical serpenteia em x (sen z), a horizontal em z (sen x), como em IsRoad
            Vector2 RoadAt(bool vertical, float t) => vertical ? new Vector2(cx + Mathf.Sin(t * 0.11f) * 1.5f, t) : new Vector2(t, cz + Mathf.Sin(t * 0.09f) * 1.5f);
            void Put(GameObject? pf, Vector2 at, Vector2 faceTo, float scale)
            {
                if (pf == null || NearPortal(at.x, at.y, 4f) || InGothicClearing(at.x, at.y) || _map.InRiver(at.x, at.y, 3f)) return;
                var dir = faceTo - at;
                var rot = Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.y)) * Quaternion.Euler(0, (float)rnd.NextDouble() * 16f - 8f, 0);   // frente (+Z) para a estrada
                batch.Add(pf, new Vector3(at.x, Height(at.x, at.y) - 0.05f, at.y), rot, Vector3.one * scale, Color.white);
            }
            float start = TownWallRadius + 16f;
            foreach (bool vertical in new[] { true, false })
                foreach (float sgn in new[] { -1f, 1f })
                {
                    float c0 = vertical ? cz : cx;
                    // placa na saída da vila, à direita de quem sai
                    var exit = RoadAt(vertical, c0 + sgn * (TownWallRadius + 7f));
                    var side0 = vertical ? new Vector2(sgn * -3.9f, 0) : new Vector2(0, sgn * 3.9f);
                    Put(sign, exit + side0, exit, 1f);
                    int i = 0;
                    for (float d = start; ; d += 38f, i++)
                    {
                        float t = c0 + sgn * d;
                        if (t < 14f || t > _map.Size - 14f) break;
                        var c = RoadAt(vertical, t);
                        float side = (i & 1) == 0 ? 1f : -1f;
                        var off = vertical ? new Vector2(side * 4.3f, 0) : new Vector2(0, side * 4.3f);
                        if (i % 3 == 2) Put(shrine ?? stone, c + off * 1.2f, c, 1f);
                        else Put(stone, c + off, c, 0.9f + (float)rnd.NextDouble() * 0.25f);
                    }
                }
            // acampamentos: longe da vila, das estradas e das clareiras góticas
            ScatterLandmarks(batch, rnd, new System.Collections.Generic.List<Vector3>(), camp, 4, 3f, 18f, 150f, 0.95f, 1.1f, 0.05f,
                (x, z, c) => TownDist(x, z) < TownWallRadius + 30f || InGothicClearing(x, z)
                             || Mathf.Abs(x - cx - Mathf.Sin(z * 0.11f) * 1.5f) < c + 8f || Mathf.Abs(z - cz - Mathf.Sin(x * 0.09f) * 1.5f) < c + 8f);
            // sub-bosque: arbustos (o mesmo modelo dos canteiros da vila) espalhados pelo campo, mais densos longe da vila
            var bush = Env("Arbusto");
            if (bush != null)
            {
                var brnd = new System.Random(4444);
                int want = Mathf.RoundToInt(320f * (_map.Size * _map.Size) / (340f * 340f));
                for (int k = 0; k < want; k++)
                {
                    float x = (float)brnd.NextDouble() * _map.Size, z = (float)brnd.NextDouble() * _map.Size;
                    float far = Mathf.InverseLerp(TownWallRadius + 10f, TownWallRadius + 60f, TownDist(x, z));
                    if (far <= 0f || brnd.NextDouble() > 0.35 + far * 0.65) continue;
                    if (IsRoad(x, z) || IsRoad(x + 1.2f, z + 1.2f) || IsRoad(x - 1.2f, z - 1.2f) || NearPortal(x, z, 5f) || InGothicClearing(x, z) || _map.InRiver(x, z, 2f)) continue;
                    float sc = 0.8f + (float)brnd.NextDouble() * 0.7f;
                    var tint = Color.Lerp(Color.white, new Color(0.8f, 0.9f, 0.75f), (float)brnd.NextDouble());
                    batch.Add(bush, new Vector3(x, Height(x, z) - 0.08f, z), Quaternion.Euler(0, (float)brnd.NextDouble() * 360f, 0), Vector3.one * sc, tint);
                }
            }
            batch.Build("Vale — marcos de estrada e acampamentos (Blender)", parent, occluder: true);
            BuildValeForestFloor(parent);
        }

        /// <summary>
        /// Espalha miudezas de chão (modelos do Blender) pelo mapa em lotes de 40 m, para o recorte de câmera descartar o que não
        /// aparece. tries é para um mapa de 150 × 150 m (escala com a área). blocked(x, z, folga) recusa um ponto. Só visual.
        /// </summary>
        private static void ScatterCover(Transform parent, string label, int seed,
            (GameObject? pf, int tries, float clear, float sMin, float sMax, float sink, Color tint)[] kinds, System.Func<float, float, float, bool> blocked)
        {
            int nc = Mathf.CeilToInt(_map.Size / 40f);
            var cells = new StaticBatch[nc, nc];
            for (int i = 0; i < nc; i++) for (int j = 0; j < nc; j++) cells[i, j] = new StaticBatch();
            var rnd = new System.Random(seed);
            float area = (_map.Size * _map.Size) / (150f * 150f);
            foreach (var (pf, tries, clear, sMin, sMax, sink, tint) in kinds)
            {
                if (pf == null) continue;
                int want = Mathf.RoundToInt(tries * area);
                for (int k = 0; k < want; k++)
                {
                    float x = (float)rnd.NextDouble() * _map.Size, z = (float)rnd.NextDouble() * _map.Size;
                    float yaw = (float)rnd.NextDouble() * 360f, s = Mathf.Lerp(sMin, sMax, (float)rnd.NextDouble()), shade = (float)rnd.NextDouble();
                    if (blocked(x, z, clear)) continue;
                    int ci = Mathf.Clamp((int)(x / 40f), 0, nc - 1), cj = Mathf.Clamp((int)(z / 40f), 0, nc - 1);
                    cells[ci, cj].Add(pf, new Vector3(x, Height(x, z) - sink, z), Quaternion.Euler(0, yaw, 0), Vector3.one * s,
                                      Color.Lerp(tint, tint * 0.85f, shade));
                }
            }
            for (int i = 0; i < nc; i++) for (int j = 0; j < nc; j++)
                if (cells[i, j].VertexCount > 0) cells[i, j].Build($"{label} {i},{j}", parent);
        }

        /// <summary>
        /// Chão do Bosque Cinzento (kezor_bosque.py): samambaias (mais densas no fundo do bosque), moitas de flores do campo (no cinturão
        /// de campo logo depois da muralha), tocos e troncos caídos com musgo. Fora das estradas, dos portais, das clareiras góticas e dos
        /// obstáculos do servidor; em lotes de 40 m para o recorte de câmera descartar o que não aparece. Só visual (sem colisão).
        /// </summary>
        private static void BuildValeForestFloor(Transform parent)
        {
            var fern = Env("Samambaia"); var flowers = Env("FloresCampo"); var stump = Env("TocoMusgo"); var log = Env("TroncoMusgo");
            if (fern == null && flowers == null && stump == null && log == null) return;
            int nc = Mathf.CeilToInt(_map.Size / 40f);
            var cells = new StaticBatch[nc, nc];
            for (int i = 0; i < nc; i++) for (int j = 0; j < nc; j++) cells[i, j] = new StaticBatch();
            var rnd = new System.Random(5555);
            float area = (_map.Size * _map.Size) / (340f * 340f);
            // (modelo, quantas tentativas, raio livre, densidade (0 perto da vila .. 1 no fundo) -> chance, escala mín./máx., afundar)
            var kinds = new (GameObject? pf, int tries, float clear, System.Func<float, float> chance, float sMin, float sMax, float sink)[]
            {
                (fern, 420, 0.8f, far => 0.15f + far * 0.85f, 0.8f, 1.35f, 0.03f),
                (flowers, 300, 0.6f, far => far < 0.05f ? 0f : Mathf.Clamp01(1.2f - far * 1.4f), 0.85f, 1.3f, 0.02f),
                (stump, 70, 1.0f, far => 0.3f + far * 0.7f, 0.85f, 1.25f, 0.05f),
                (log, 40, 2.2f, far => 0.25f + far * 0.75f, 0.9f, 1.15f, 0.1f),
            };
            foreach (var (pf, tries, clear, chance, sMin, sMax, sink) in kinds)
            {
                if (pf == null) continue;
                int want = Mathf.RoundToInt(tries * area);
                for (int k = 0; k < want; k++)
                {
                    float x = (float)rnd.NextDouble() * _map.Size, z = (float)rnd.NextDouble() * _map.Size;
                    float yaw = (float)rnd.NextDouble() * 360f, s = Mathf.Lerp(sMin, sMax, (float)rnd.NextDouble()), roll = (float)rnd.NextDouble();
                    float far = Mathf.InverseLerp(TownWallRadius + 8f, TownWallRadius + 110f, TownDist(x, z));
                    if (TownDist(x, z) < TownWallRadius + 8f || roll > chance(far)) continue;
                    if (x < 8f || z < 8f || x > _map.Size - 8f || z > _map.Size - 8f) continue;
                    if (IsRoad(x, z) || IsRoad(x + clear, z + clear) || IsRoad(x - clear, z - clear) || IsRoad(x + clear, z - clear) || IsRoad(x - clear, z + clear)) continue;
                    if (NearPortal(x, z, 5f) || InGothicClearing(x, z) || NearObstacle(x, z, clear) || _map.InRiver(x, z, clear + 1.5f)) continue;
                    int ci = Mathf.Clamp((int)(x / 40f), 0, nc - 1), cj = Mathf.Clamp((int)(z / 40f), 0, nc - 1);
                    var tint = Color.Lerp(Color.white, new Color(0.82f, 0.9f, 0.8f), (float)rnd.NextDouble() * 0.6f + far * 0.4f);
                    var q = Quaternion.Euler(0, yaw, 0);
                    var along = q * Vector3.right * (1.8f * s);   // tronco: deitado no X do modelo, apoiado no ponto mais baixo
                    float y = pf == log ? Mathf.Min(Height(x - along.x, z - along.z), Height(x + along.x, z + along.z), Height(x, z)) : Height(x, z);
                    cells[ci, cj].Add(pf, new Vector3(x, y - sink, z), q, Vector3.one * s, tint);
                }
            }
            for (int i = 0; i < nc; i++) for (int j = 0; j < nc; j++)
                if (cells[i, j].VertexCount > 0) cells[i, j].Build($"Vale — chão do bosque (Blender) {i},{j}", parent);
        }
    }
}
