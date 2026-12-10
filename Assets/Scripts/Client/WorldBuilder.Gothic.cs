using System.Collections.Generic;
using Kezor.Core.World;
using UnityEngine;

namespace Kezor.Client
{
    /// <summary>
    /// Camada gótica de todos os mapas (level design de atmosfera): cemitérios com mausoléu, grades de ferro e anjos de
    /// pedra; ruínas de arcos ogivais, muros com lanceta e colunatas partidas; forcas com gaiola; obeliscos rúnicos com
    /// brasa; lampiões de ferro nas estradas e nos portais; santuário de velas na chegada; e, nas masmorras, candelabros,
    /// estátuas, estandartes, sarcófagos e crânios junto das paredes. Tudo é só visual e determinístico (mesma seed em
    /// todos os clientes): nada é colocado onde o servidor bloqueia, em cima de portal, da chegada, do miolo de uma área
    /// de caça ou das ruas do Vale. As peças altas usam o material oclusor (viram pontilhado na frente do herói).
    /// </summary>
    public static partial class WorldBuilder
    {
        private sealed class GothicChunks
        {
            private const float Cell = 40f;
            private readonly int _n;
            private readonly MeshBuilder[,] _tall, _low;
            public readonly StaticBatch Trees = new StaticBatch();
            private readonly StaticBatch[,] _models;

            public GothicChunks(float size)
            {
                _n = Mathf.Max(1, Mathf.CeilToInt(size / Cell));
                _tall = new MeshBuilder[_n, _n]; _low = new MeshBuilder[_n, _n];
                _models = new StaticBatch[_n, _n];
                for (int i = 0; i < _n; i++) for (int j = 0; j < _n; j++) { _tall[i, j] = new MeshBuilder(); _low[i, j] = new MeshBuilder(); _models[i, j] = new StaticBatch(); }
            }

            /// <summary>
            /// Tom do mapa nas peças do Blender (feitas na pedra fria neutra): pedra quente nas criptas e fortalezas, arenito nas
            /// Dunas, geada nas terras frias. Branco = sem mudança. As partes acesas (alfa &lt; 0,5) não são tingidas.
            /// </summary>
            public Color Tint = Color.white;

            /// <summary>Peça do Blender (prefab legível) no chunk da posição da matriz; junta numa malha só por chunk.</summary>
            public void AddModel(GameObject prefab, Matrix4x4 m)
            {
                var p = (Vector3)m.GetColumn(3);
                int i = Mathf.Clamp((int)(p.x / Cell), 0, _n - 1), j = Mathf.Clamp((int)(p.z / Cell), 0, _n - 1);
                if (Tint == Color.white) { _models[i, j].Add(prefab, m, Color.white); return; }
                var t = Tint;
                _models[i, j].Add(prefab, m, Color.white, c => c.a < 128 ? c
                    : new Color32((byte)Mathf.Min(255f, c.r * t.r), (byte)Mathf.Min(255f, c.g * t.g), (byte)Mathf.Min(255f, c.b * t.b), c.a));
            }

            public MeshBuilder Get(Vector3 p, bool tall)
            {
                int i = Mathf.Clamp((int)(p.x / Cell), 0, _n - 1), j = Mathf.Clamp((int)(p.z / Cell), 0, _n - 1);
                return tall ? _tall[i, j] : _low[i, j];
            }

            public void Build(Transform parent)
            {
                for (int i = 0; i < _n; i++)
                    for (int j = 0; j < _n; j++)
                    {
                        if (_tall[i, j].VertexCount > 0) KezorLook.MakeObject($"Gótico {i},{j}", _tall[i, j].ToMesh("gothic"), parent, occluder: true);
                        if (_low[i, j].VertexCount > 0) KezorLook.MakeObject($"Gótico (chão) {i},{j}", _low[i, j].ToMesh("gothic low"), parent);
                        _models[i, j].Build($"Gótico (modelos) {i},{j}", parent, occluder: true);
                    }
                Trees.Build("Gótico (árvores mortas)", parent, occluder: true);
            }
        }

        private static readonly List<(float x, float z, float r)> _occupied = new List<(float, float, float)>();
        private static GothicChunks _gc = null!;
        private static Kit _kit = null!;
        private static readonly List<Vector3> _shafts = new List<Vector3>();

        /// <summary>Mapas com layout próprio e fechado (arena, santuário, fortaleza): só portais e poucos adereços.</summary>
        private static bool CompactLayout => _map.Id == MapDefinition.ArenaId || _map.Id == MapDefinition.VigilId || _map.ArtId == MapDefinition.FortressId;
        private static bool IsDungeon => _map.Floors.Count > 0;

        private static void BuildGothic(Transform parent)
        {
            _occupied.Clear(); _gothicLights.Clear(); _shafts.Clear(); _clearings.Clear();
            _gc = new GothicChunks(_map.Size);
            _kit = new Kit { T = GothicTheme.For(_map.ArtId), R = new System.Random(9000 + _map.Id * 131) };
            _gc.Tint = _kit.T.ModelTint();
            // lugares que nunca recebem nada: portais, chegada e o miolo das áreas de caça
            foreach (var p in _map.Portals) _occupied.Add((p.X, p.Z, 5.5f));
            _occupied.Add((_map.RespawnX, _map.RespawnZ, 6f));
            foreach (var g in _map.Spawns) _occupied.Add((g.X, g.Z, Mathf.Max(3f, g.Radius * 0.55f)));

            DressPortals(parent);
            if (IsDungeon) DressDungeon(parent);
            else if (CompactLayout) Scatter(parent, 10);
            else
            {
                if (_map.Id == MapDefinition.ValeId) DressValeRoads(parent);
                else ArrivalShrine(parent);
                int area = Mathf.RoundToInt(_map.Size * _map.Size);
                EdgeRuins(parent);
                Graveyards(parent, Mathf.Clamp(area / 7000, 2, _map.Id == MapDefinition.ValeId ? 8 : 4));
                RuinClusters(parent, Mathf.Clamp(area / 3500, 3, 12));
                Gibbets(Mathf.Clamp(area / 6000, 2, 7));
                Scatter(parent, Mathf.Clamp(area / 450, 20, 120));
            }
            _gc.Build(parent);
            GothicAtmosphere.Build(parent, _map, _gothicLights, _shafts, Height);
        }

        // ---------------------------------------------------------------- onde dá para pôr
        private static bool Free(float x, float z, float r, bool walkableOnly = true)
        {
            float m = IsDungeon ? 0.5f : 3f;
            if (x < m || z < m || x > _map.Size - m || z > _map.Size - m) return false;
            foreach (var o in _occupied) if ((x - o.x) * (x - o.x) + (z - o.z) * (z - o.z) < (r + o.r) * (r + o.r)) return false;
            if (_map.Id == MapDefinition.ValeId)
            {
                if (TownDist(x, z) < TownWallRadius + 9f + r) return false;
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f;
                    if (IsRoad(x + Mathf.Cos(a) * (r + 0.6f), z + Mathf.Sin(a) * (r + 0.6f))) return false;
                }
                if (IsRoad(x, z)) return false;
                if (_map.InRiver(x, z, r + 4f) || _map.OnBridge(x, z)) return false;
            }
            else if (_map.SafeRadius > 0 && Vector2.Distance(new Vector2(x, z), new Vector2(_map.SafeX, _map.SafeZ)) < _map.SafeRadius + r + 2f) return false;
            if (walkableOnly)
            {
                if (_map.IsBlocked(x, z)) return false;
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3f;
                    if (_map.IsBlocked(x + Mathf.Cos(a) * r, z + Mathf.Sin(a) * r)) return false;
                }
            }
            if (IsGloom && Vector2.Distance(new Vector2(x, z), new Vector2(MapDefinition.IsleX, MapDefinition.IsleZ)) < MapDefinition.IsleRingRadius + r) return false;
            return true;
        }

        /// <summary>Lugar para uma peça encostada (portal): nas masmorras basta estar no chão de um salão.</summary>
        private static bool Spot(float x, float z, float r) => IsDungeon ? CryptFloor(x, z) && Free(x, z, r, walkableOnly: false) : Free(x, z, r);

        /// <summary>Clareiras do kit gótico (cemitérios e ruínas): o bosque do Vale não planta árvore dentro delas.</summary>
        private static readonly List<(float x, float z, float r)> _clearings = new List<(float, float, float)>();
        /// <summary>Centros dos cemitérios góticos do mapa atual (as clareiras grandes), na ordem em que foram postos.</summary>
        public static IEnumerable<Vector2> GothicCemeteries()
        {
            foreach (var c in _clearings) if (c.r >= 10f) yield return new Vector2(c.x, c.z);
        }

        public static bool InGothicClearing(float x, float z)
        {
            foreach (var c in _clearings) if ((x - c.x) * (x - c.x) + (z - c.z) * (z - c.z) < c.r * c.r) return true;
            return false;
        }

        private static Vector3 Ground(float x, float z, float sink = 0.05f) => new Vector3(x, Height(x, z) - sink, z);

        private static float YawToward(float fx, float fz, float tx, float tz) => Mathf.Atan2(tx - fx, tz - fz) * Mathf.Rad2Deg;

        private static Vector2 MapCenter => _map.SafeRadius > 0 ? new Vector2(_map.SafeX, _map.SafeZ) : new Vector2(_map.Size / 2f, _map.Size / 2f);

        private static Kit Put(float x, float z, float yaw, bool tall, float r, float scale = 1f, float sink = 0.05f)
        {
            _occupied.Add((x, z, r));
            return _kit.At(_gc.Get(new Vector3(x, 0, z), tall), Ground(x, z, sink), yaw, scale);
        }

        private static bool TryPoint(float r, out float x, out float z, int tries = 40, float edgeMargin = 12f)
        {
            for (int i = 0; i < tries; i++)
            {
                x = _kit.F(edgeMargin, _map.Size - edgeMargin); z = _kit.F(edgeMargin, _map.Size - edgeMargin);
                if (Free(x, z, r)) return true;
            }
            x = z = 0; return false;
        }

        // ---------------------------------------------------------------- portais e chegada
        private static void DressPortals(Transform parent)
        {
            foreach (var p in _map.Portals)
            {
                var c = MapCenter;
                var dir = new Vector2(c.x - p.X, c.y - p.Z);
                if (dir.sqrMagnitude < 0.01f) dir = Vector2.up;
                dir.Normalize();
                var side = new Vector2(-dir.y, dir.x);
                float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                foreach (var s in new[] { -1f, 1f })
                {
                    var lp = new Vector2(p.X, p.Z) + side * (s * 3.6f) + dir * 1.2f;
                    if (Spot(lp.x, lp.y, 0.5f)) LanternPost(Put(lp.x, lp.y, yaw + (s < 0 ? 90f : -90f), true, 0.5f));
                    var bp = new Vector2(p.X, p.Z) + side * (s * 4.8f) - dir * 1.4f;
                    if (Spot(bp.x, bp.y, 0.6f)) TatteredBanner(Put(bp.x, bp.y, yaw, true, 0.6f), 3.8f);
                    if (IsDungeon) continue;
                    var f0 = new Vector2(p.X, p.Z) + side * (s * 5.6f) - dir * 0.6f;
                    var f1 = f0 + side * (s * 3.2f) - dir * 1.6f;
                    if (Free(f0.x, f0.y, 0.4f) && Free(f1.x, f1.y, 0.4f)) IronFence(_kit, _gc.Get(new Vector3(f0.x, 0, f0.y), false), Ground(f0.x, f0.y, 0.1f), Ground(f1.x, f1.y, 0.1f));
                }
                _shafts.Add(Ground(p.X, p.Z, 0f));
            }
        }

        /// <summary>Santuário da chegada: obelisco rúnico atrás do ponto de renascer, velas e braseiros dos lados.</summary>
        private static void ArrivalShrine(Transform parent)
        {
            float rx = _map.RespawnX, rz = _map.RespawnZ;
            var c = MapCenter;
            var dir = new Vector2(c.x - rx, c.y - rz).normalized;
            if (dir.sqrMagnitude < 0.1f) dir = Vector2.right;
            var back = new Vector2(rx, rz) - dir * 7.5f;
            float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
            if (Free(back.x, back.y, 1.3f)) { RuneObelisk(Put(back.x, back.y, yaw, true, 1.3f)); _shafts.Add(Ground(back.x, back.y, 0f)); }
            var side = new Vector2(-dir.y, dir.x);
            foreach (var s in new[] { -1f, 1f })
            {
                var b = back + side * (s * 3.4f) + dir * 1.0f;
                if (Free(b.x, b.y, 0.8f)) GothicBrazier(Put(b.x, b.y, yaw, true, 0.8f), parent);
                var cc = back + side * (s * 1.7f) + dir * 1.6f;
                if (Free(cc.x, cc.y, 0.6f)) CandleCluster(Put(cc.x, cc.y, yaw + _kit.F(-20, 20), false, 0.6f), parent);
                var st = back + side * (s * 5.6f) - dir * 0.6f;
                if (Free(st.x, st.y, 1.0f)) MournerStatue(Put(st.x, st.y, yaw, true, 1.0f), wings: false);
            }
        }

        // ---------------------------------------------------------------- Vale: estradas de fora da muralha
        private static void DressValeRoads(Transform parent)
        {
            float c = _map.SafeX, W = TownWallRadius;
            for (int g = 0; g < 4; g++)
            {
                float nx = g == 0 ? 1 : g == 2 ? -1 : 0, nz = g == 1 ? 1 : g == 3 ? -1 : 0;
                float tx = -nz, tz = nx;
                for (float d = W + 14f, i = 0; d < _map.Size / 2f - 16f; d += 17f, i++)
                    foreach (var s in new[] { -1f, 1f })
                    {
                        // a estrada ondula (IsRoad): acha a beirada de verdade andando para fora do eixo
                        float bx = c + nx * d, bz = c + nz * d;
                        float off = 3.0f;
                        while (off < 7f && IsRoad(bx + tx * s * off, bz + tz * s * off)) off += 0.4f;
                        float x = bx + tx * s * (off + 1.1f), z = bz + tz * s * (off + 1.1f);
                        if (((int)i + (s > 0 ? 1 : 0)) % 2 == 1) continue;   // alternado, um de cada lado
                        if (!Free(x, z, 0.6f)) continue;
                        float yaw = YawToward(x, z, x - tx * s, z - tz * s);
                        LanternPost(Put(x, z, yaw, true, 0.6f));
                    }
                // estandartes e braseiros na saída de cada portão
                foreach (var s in new[] { -1f, 1f })
                {
                    float x = c + nx * (W + 9f) + tx * s * 6.5f, z = c + nz * (W + 9f) + tz * s * 6.5f;
                    if (Free(x, z, 0.6f)) TatteredBanner(Put(x, z, YawToward(x, z, x + nx, z + nz), true, 0.6f));
                }
            }
        }

        // ---------------------------------------------------------------- cemitérios
        private static void Graveyards(Transform parent, int count)
        {
            var placed = new List<Vector2>();
            var dead = Env("ArvoreMorta");
            for (int n = 0, tries = 0; n < count && tries < 220; tries++)
            {
                if (!TryPoint(9.5f, out float cx, out float cz, 1, 16f)) continue;
                bool far = true;
                foreach (var q in placed) if (Vector2.Distance(q, new Vector2(cx, cz)) < 34f) { far = false; break; }
                if (!far) continue;
                placed.Add(new Vector2(cx, cz)); n++;
                _clearings.Add((cx, cz, 11f));
                var toC = MapCenter - new Vector2(cx, cz);
                float yaw = toC.sqrMagnitude > 1f ? Mathf.Atan2(toC.x, toC.y) * Mathf.Rad2Deg : _kit.F(0, 360);
                var rot = Quaternion.Euler(0, yaw, 0);
                Vector2 L(float lx, float lz) { var v = rot * new Vector3(lx, 0, lz); return new Vector2(cx + v.x, cz + v.z); }

                var mp = L(0, -4.2f);
                Mausoleum(Put(mp.x, mp.y, yaw, true, 4.0f, 1f, 0.1f), parent);
                _shafts.Add(Ground(mp.x, mp.y + 0f, 0f));
                // fileiras de lápides na frente do mausoléu
                for (int row = 0; row < 3; row++)
                    for (int col = -2; col <= 2; col++)
                    {
                        if (_kit.Chance(0.22)) continue;
                        var gp = L(col * 2.0f + _kit.F(-0.25f, 0.25f), 0.6f + row * 2.4f + _kit.F(-0.2f, 0.2f));
                        if (!Free(gp.x, gp.y, 0.55f)) continue;
                        Tombstone(Put(gp.x, gp.y, yaw + 180f + _kit.F(-10, 10), false, 0.55f, _kit.F(0.95f, 1.2f)));
                    }
                // grade em volta (com a entrada na frente) e lampião no portão
                var corners = new[] { L(-6.4f, -7.6f), L(6.4f, -7.6f), L(6.4f, 7.4f), L(1.6f, 7.4f), L(-1.6f, 7.4f), L(-6.4f, 7.4f) };
                for (int i = 0; i < corners.Length; i++)
                {
                    if (i == 3) continue;   // vão do portão
                    var a = corners[i]; var b = corners[(i + 1) % corners.Length];
                    for (int s = 0; s < 4; s++)
                    {
                        var p0 = Vector2.Lerp(a, b, s / 4f); var p1 = Vector2.Lerp(a, b, (s + 1) / 4f);
                        if (_kit.Chance(0.15)) continue;   // trechos caídos
                        var pm = (p0 + p1) / 2f;
                        if (_map.IsBlocked(pm.x, pm.y) || !Free(pm.x, pm.y, 0.1f)) continue;
                        IronFence(_kit, _gc.Get(new Vector3(pm.x, 0, pm.y), false), Ground(p0.x, p0.y, 0.12f), Ground(p1.x, p1.y, 0.12f), 1.35f);
                    }
                }
                foreach (var s in new[] { -1f, 1f })
                {
                    var gp = L(s * 2.3f, 8.0f);
                    if (Free(gp.x, gp.y, 0.5f)) LanternPost(Put(gp.x, gp.y, yaw + 90f * s, true, 0.5f));
                }
                var sp = L(_kit.Chance(0.5) ? -4.8f : 4.8f, -1.2f);
                if (Free(sp.x, sp.y, 0.9f)) MournerStatue(Put(sp.x, sp.y, yaw + 180f, true, 0.9f), wings: _kit.Chance(0.6));
                var cp = L(_kit.F(-3f, 3f), 2.8f);
                if (Free(cp.x, cp.y, 0.5f)) CandleCluster(Put(cp.x, cp.y, _kit.F(0, 360), false, 0.5f), parent);
                if (dead != null)
                    foreach (var s in new[] { -1f, 1f })
                    {
                        var tp = L(s * 8.6f + _kit.F(-1, 1), _kit.F(-6f, 6f));
                        if (!Free(tp.x, tp.y, 0.8f)) continue;
                        _occupied.Add((tp.x, tp.y, 0.8f));
                        _gc.Trees.Add(dead, Ground(tp.x, tp.y, 0.1f), Quaternion.Euler(0, _kit.F(0, 360), 0), Vector3.one * _kit.F(1.4f, 2.0f) * TreeScale, new Color(0.62f, 0.62f, 0.66f));
                    }
            }
        }

        // ---------------------------------------------------------------- ruínas
        private static void RuinClusters(Transform parent, int count)
        {
            for (int n = 0, tries = 0; n < count && tries < 200; tries++)
            {
                if (!TryPoint(6f, out float cx, out float cz, 1)) continue;
                n++;
                _clearings.Add((cx, cz, 7.5f));
                float yaw = _kit.F(0, 360);
                var rot = Quaternion.Euler(0, yaw, 0);
                Vector2 L(float lx, float lz) { var v = rot * new Vector3(lx, 0, lz); return new Vector2(cx + v.x, cz + v.z); }
                int kind = _kit.R.Next(4);
                _shafts.Add(Ground(cx, cz, 0f));
                switch (kind)
                {
                    case 0:   // capela arruinada: arco ogival + dois muros com lanceta
                    {
                        PointedArch(Put(cx, cz, yaw, true, 2.6f), 3.4f, 3.4f, _kit.Chance(0.45));
                        foreach (var s in new[] { -1f, 1f })
                        {
                            var wp = L(s * 5.6f, -1.6f);
                            if (Free(wp.x, wp.y, 2.6f)) RuinWall(Put(wp.x, wp.y, yaw + s * 12f, true, 2.6f), 5.5f, _kit.F(3.2f, 4.6f));
                        }
                        break;
                    }
                    case 1:   // colunata partida
                    {
                        for (int i = -2; i <= 2; i++)
                        {
                            var p = L(i * 3.2f, 0);
                            if (Free(p.x, p.y, 1.1f)) BrokenColumn(Put(p.x, p.y, _kit.F(0, 360), true, 1.1f), intact: _kit.Chance(0.3));
                        }
                        break;
                    }
                    case 2:   // círculo de pedras com obelisco rúnico
                    {
                        RuneObelisk(Put(cx, cz, yaw, true, 1.3f));
                        for (int i = 0; i < 7; i++)
                        {
                            float a = i / 7f * Mathf.PI * 2f + 0.3f;
                            float x = cx + Mathf.Cos(a) * 5.2f, z = cz + Mathf.Sin(a) * 5.2f;
                            if (Free(x, z, 1.0f)) BrokenColumn(Put(x, z, _kit.F(0, 360), true, 1.0f, 0.85f));
                        }
                        break;
                    }
                    default:  // muro em ruína com estandarte e velas
                    {
                        RuinWall(Put(cx, cz, yaw, true, 3.2f), 7f, _kit.F(3.6f, 5f));
                        var bp = L(_kit.F(-2.5f, 2.5f), 1.4f);
                        if (Free(bp.x, bp.y, 0.6f)) TatteredBanner(Put(bp.x, bp.y, yaw, true, 0.6f));
                        var cp = L(_kit.F(-2f, 2f), 1.6f);
                        if (Free(cp.x, cp.y, 0.5f)) CandleCluster(Put(cp.x, cp.y, yaw, false, 0.5f), parent);
                        break;
                    }
                }
            }
        }

        /// <summary>Ruínas no penhasco da borda (a 5–8 m da beira, onde o terreno sobe): muros, arcos e colunas de silhueta.</summary>
        private static void EdgeRuins(Transform parent)
        {
            float S = _map.Size, step = 24f;
            for (int side = 0; side < 4; side++)
                for (float u = 16f; u < S - 16f; u += step)
                {
                    float d = _kit.F(5.5f, 8f), v = u + _kit.F(-5f, 5f);
                    float x = side == 0 ? v : side == 1 ? S - d : side == 2 ? S - v : d;
                    float z = side == 0 ? d : side == 1 ? v : side == 2 ? S - d : S - v;
                    if (!Free(x, z, 2.5f, walkableOnly: false)) continue;
                    float yaw = side * -90f;   // paralelo à borda, de frente para dentro
                    int kind = _kit.R.Next(5);
                    if (kind <= 1) RuinWall(Put(x, z, yaw + _kit.F(-8, 8), true, 3.2f, 1f, 0.2f), _kit.F(5f, 8f), _kit.F(3.5f, 6f));
                    else if (kind == 2) PointedArch(Put(x, z, yaw, true, 2.6f, 1f, 0.2f), 3.2f, _kit.F(3f, 4f), true);
                    else if (kind == 3) BrokenColumn(Put(x, z, _kit.F(0, 360), true, 1.2f, _kit.F(1f, 1.3f), 0.2f), intact: _kit.Chance(0.4));
                    else if (_map.Id != MapDefinition.ValeId) MournerStatue(Put(x, z, yaw, true, 1.0f, 1.15f, 0.2f), wings: true);
                }
        }

        private static void Gibbets(int count)
        {
            for (int n = 0, tries = 0; n < count && tries < 120; tries++)
            {
                if (!TryPoint(1.8f, out float x, out float z, 1)) continue;
                n++;
                Gibbet(Put(x, z, _kit.F(0, 360), true, 1.8f));
                var sp = new Vector2(x + _kit.F(-1.5f, 1.5f), z + _kit.F(-1.5f, 1.5f));
                if (Free(sp.x, sp.y, 0.6f)) SkullPile(Put(sp.x, sp.y, _kit.F(0, 360), false, 0.6f));
            }
        }

        /// <summary>Miudezas espalhadas: lápides soltas, crânios, velas, colunas tombadas e estandartes.</summary>
        private static void Scatter(Transform parent, int count)
        {
            for (int n = 0, tries = 0; n < count && tries < count * 8; tries++)
            {
                if (!TryPoint(0.9f, out float x, out float z, 1, CompactLayout ? 4f : 10f)) continue;
                n++;
                double k = _kit.R.NextDouble();
                if (CompactLayout)
                {
                    if (k < 0.5) SkullPile(Put(x, z, _kit.F(0, 360), false, 0.7f));
                    else CandleCluster(Put(x, z, _kit.F(0, 360), false, 0.7f), parent, light: k > 0.8);
                    continue;
                }
                if (k < 0.38) Tombstone(Put(x, z, _kit.F(0, 360), false, 0.7f, _kit.F(0.9f, 1.2f)));
                else if (k < 0.55) SkullPile(Put(x, z, _kit.F(0, 360), false, 0.7f));
                else if (k < 0.66) CandleCluster(Put(x, z, _kit.F(0, 360), false, 0.7f), parent, light: _kit.Chance(0.5));
                else if (k < 0.8) BrokenColumn(Put(x, z, _kit.F(0, 360), true, 1.2f, _kit.F(0.8f, 1.1f)));
                else if (k < 0.88) Coffin(Put(x, z, _kit.F(0, 360), false, 1.0f));
                else if (k < 0.95) TatteredBanner(Put(x, z, _kit.F(0, 360), true, 0.6f));
                else LanternPost(Put(x, z, _kit.F(0, 360), true, 0.6f));
            }
        }

        // ---------------------------------------------------------------- masmorras
        private static void DressDungeon(Transform parent)
        {
            DungeonLook? look = _map.ArtId == MapDefinition.CryptId ? DungeonLook.Crypt : _map.ArtId == MapDefinition.CatacombsId ? DungeonLook.Catacombs
                              : _map.ArtId == MapDefinition.BrokenCitadelId ? DungeonLook.Citadel : null;
            int slot = 0;
            foreach (var f in _map.Floors)
            {
                float w = f.X1 - f.X0, d = f.Z1 - f.Z0;
                bool hall = w >= 12f && d >= 12f;
                if (hall) _shafts.Add(new Vector3((f.X0 + f.X1) / 2f, 0, (f.Z0 + f.Z1) / 2f));
                void Edge(float ax, float az, float bx, float bz, float nx, float nz)
                {
                    float len = Vector2.Distance(new Vector2(ax, az), new Vector2(bx, bz));
                    float step = hall ? 5.2f : 7f;
                    for (float u = step * 0.6f; u < len - 1.5f; u += step)
                    {
                        float x = Mathf.Lerp(ax, bx, u / len), z = Mathf.Lerp(az, bz, u / len);
                        if (CryptFloor(x - nx * 0.7f, z - nz * 0.7f)) continue;   // sem parede aqui (abertura)
                        float yaw = Mathf.Atan2(nx, nz) * Mathf.Rad2Deg;      // de frente para dentro do salão
                        int kind = slot++ % (hall ? 4 : 2);
                        float inset = kind == 1 ? 1.3f : kind == 2 ? 0.55f : 0.9f;
                        float px = x + nx * inset, pz = z + nz * inset;
                        if (!CryptFloor(px, pz) || !Free(px, pz, kind == 1 ? 0.9f : 0.5f, walkableOnly: false)) continue;
                        switch (kind)
                        {
                            case 0: Candelabra(Put(px, pz, yaw, true, 0.5f)); break;
                            case 1: MournerStatue(Put(px, pz, yaw, true, 0.9f, 0.95f), wings: _kit.Chance(0.35)); break;
                            case 2: TatteredBanner(Put(px, pz, yaw, true, 0.5f), 3.4f); break;
                            default:
                                if (_kit.Chance(0.5)) SkullPile(Put(px, pz, yaw, false, 0.6f));
                                else CandleCluster(Put(px, pz, yaw, false, 0.6f), parent);
                                break;
                        }
                    }
                }
                // as normais apontam para dentro; o ponto de checagem da parede fica do lado de fora
                Edge(f.X0, f.Z0 + 0.01f, f.X1, f.Z0 + 0.01f, 0, 1);
                Edge(f.X1, f.Z1 - 0.01f, f.X0, f.Z1 - 0.01f, 0, -1);
                Edge(f.X0 + 0.01f, f.Z1, f.X0 + 0.01f, f.Z0, 1, 0);
                Edge(f.X1 - 0.01f, f.Z0, f.X1 - 0.01f, f.Z1, -1, 0);
                // salões grandes: sarcófagos nos cantos
                if (hall)
                    foreach (var (sx, sz) in new[] { (f.X0 + 3.2f, f.Z0 + 3.2f), (f.X1 - 3.2f, f.Z1 - 3.2f), (f.X0 + 3.2f, f.Z1 - 3.2f), (f.X1 - 3.2f, f.Z0 + 3.2f) })
                        if (_kit.Chance(0.6) && Free(sx, sz, 1.4f)) Sarcophagus(Put(sx, sz, _kit.Chance(0.5) ? 0f : 90f, false, 1.4f));
            }
            if (look != null)
            {   // trono: braseiros dos lados do tapete e grade baixa na frente dos degraus
                foreach (var s in new[] { -1f, 1f })
                {
                    float bx = look.ThroneX - 4.5f, bz = look.CarpetZ + s * 3.4f;
                    if (CryptFloor(bx, bz)) GothicBrazier(Put(bx, bz, 0, true, 0.8f), parent);
                    float cx = look.ThroneX - 9f, cz = look.CarpetZ + s * 2.6f;
                    if (CryptFloor(cx, cz)) Candelabra(Put(cx, cz, -90f, true, 0.5f));
                }
                _shafts.Add(new Vector3(look.ThroneX - 2f, 0, look.CarpetZ));
            }
            for (int i = 0; i < 18; i++)
            {
                if (!TryPoint(0.6f, out float x, out float z, 20, 1f)) break;
                if (_kit.Chance(0.5)) SkullPile(Put(x, z, _kit.F(0, 360), false, 0.6f));
                else Coffin(Put(x, z, _kit.F(0, 360), false, 1.0f));
            }
        }
    }
}
