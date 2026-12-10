using System;
using System.Collections.Generic;

namespace Kezor.Core.World
{
    public sealed class SpawnGroup
    {
        public MonsterDefinition Monster = null!;
        public float X, Z, Radius;
        public int Count;
    }

    public sealed class NpcDefinition
    {
        public int Id;
        public string Name = "";
        public string Role = "";   // "shop" | "forge" | "craft" (ofícios e crafting) | "guard" | "vault" | "guild" | "siege" | "deco" (morador)
        public float X, Z;
        /// <summary>Fala ao clicar (moradores e guardas).</summary>
        public string Greeting = "";
    }

    /// <summary>Obstáculo circular no chão (torre, casa, fonte). R já é o raio do objeto, sem o corpo de quem anda.</summary>
    public struct Obstacle
    {
        public float X, Z, R;
        public Obstacle(float x, float z, float r) { X = x; Z = z; R = r; }
    }

    /// <summary>Obstáculo retangular girado (prédio, torre do portão, barraca). HX/HZ = meias medidas no espaço local.</summary>
    public struct ObstacleBox
    {
        public float X, Z, HX, HZ, Yaw;
        private readonly float _cs, _sn;
        public ObstacleBox(float x, float z, float hx, float hz, float yaw)
        {
            X = x; Z = z; HX = hx; HZ = hz; Yaw = yaw;
            double r = yaw * Math.PI / 180.0;
            _cs = (float)Math.Cos(r); _sn = (float)Math.Sin(r);
        }
        /// <summary>True se um círculo de raio `pad` em (x, z) encosta no retângulo.</summary>
        public bool Contains(float x, float z, float pad)
        {
            float dx = x - X, dz = z - Z;
            // mundo -> local (inverso do giro do Unity em Y: local = (dx cos - dz sin, dx sin + dz cos))
            float lx = dx * _cs - dz * _sn, lz = dx * _sn + dz * _cs;
            float ox = Math.Max(0f, Math.Abs(lx) - HX), oz = Math.Max(0f, Math.Abs(lz) - HZ);
            return ox * ox + oz * oz < pad * pad;
        }
    }

    /// <summary>Prédio da cidade: posição, giro (graus do Unity: a frente +Z do modelo vira para a rua), escala e modelo.</summary>
    public struct TownHouse
    {
        public float X, Z, Yaw, Scale;
        /// <summary>Modelo (Casa4A..D, Loja4, Taverna4, Ferraria4, Capela4, Guilda4, Estabulo4).</summary>
        public string Kind;
        /// <summary>Variação da cor do telhado de telha (0 = original).</summary>
        public int Tint;
    }

    /// <summary>Peça de cenário da vila (barraca, forja, templo, poste, banco...). R &gt; 0 bloqueia o passo.</summary>
    public struct TownProp
    {
        public string Kind;
        public float X, Z, Yaw, Scale, R;
    }

    /// <summary>Portal: pisar no círculo leva a outro mapa (se o nível permitir). Grátis, ao contrário do /warp.</summary>
    public sealed class Portal
    {
        public float X, Z, Radius = 2.0f;   // arco do portal em escala 1,8
        public int TargetMap;
        public float TargetX, TargetZ;
        public string Label = "";
    }

    /// <summary>Retângulo de chão andável (masmorras): fora de todos eles é parede.</summary>
    public struct FloorRect
    {
        public float X0, Z0, X1, Z1;
        public FloorRect(float x0, float z0, float x1, float z1) { X0 = x0; Z0 = z0; X1 = x1; Z1 = z1; }
        public bool Contains(float x, float z, float margin) => x >= X0 + margin && x <= X1 - margin && z >= Z0 + margin && z <= Z1 - margin;
    }

    /// <summary>Mapa: área segura (cidade), ponto de renascer, grupos de spawn e NPCs.</summary>
    public sealed class MapDefinition
    {
        public int Id;
        public string Name = "";
        public float Size;
        public float SafeX, SafeZ, SafeRadius;
        public float RespawnX, RespawnZ;
        public readonly List<SpawnGroup> Spawns = new List<SpawnGroup>();
        public readonly List<NpcDefinition> Npcs = new List<NpcDefinition>();
        public readonly List<Portal> Portals = new List<Portal>();
        /// <summary>Masmorra: só se anda dentro destes retângulos. Vazio = mapa aberto.</summary>
        public readonly List<FloorRect> Floors = new List<FloorRect>();
        /// <summary>Nível mínimo para entrar (portal ou /warp) e custo do /warp em ouro.</summary>
        public int MinLevel = 1;
        /// <summary>Versão da planta do mapa. Mudou a planta = posições salvas antigas viram o ponto de renascer.</summary>
        public int LayoutVersion = 1;
        public long WarpCost;
        public string WarpCode = "";
        /// <summary>Mapa de evento (Vigília): o /warp só entra enquanto o evento está aberto; fora dele, quem entra no jogo lá vai à vila.</summary>
        public bool EventOnly;
        /// <summary>Qual cena o cliente monta: o mapa de batalha 105 usa a arte do 5 (ADR-0015 Decisão 1). 0 = o próprio <see cref="Id"/>.</summary>
        public int ArtMapId;
        /// <summary>Id da arte (cena) do mapa: <see cref="ArtMapId"/> ou, sem ele, o <see cref="Id"/>.</summary>
        public int ArtId => ArtMapId != 0 ? ArtMapId : Id;
        /// <summary>
        /// Bloqueio que muda durante o jogo (portões vivos do cerco). É da instância do <c>World</c> (cada um monta os seus mapas com
        /// <see cref="CreateAll"/>), nunca do catálogo compartilhado; quem muda o resultado refaz o <c>Pathfinder</c> do mapa.
        /// </summary>
        public Func<float, float, bool>? ExtraBlocked;

        // Muralha quadrada com 4 portões (L, N, O, S) e obstáculos. O servidor usa para bloquear o movimento;
        // o cliente (WorldBuilder) usa os mesmos dados para posicionar muralha, torres, casas e peças.
        public bool HasWall;
        /// <summary>Metade do lado da muralha quadrada (do centro até a linha da muralha), meia espessura e meia largura do vão andável do portão.</summary>
        public float WallRadius, WallHalfThickness, GateHalfWidth;
        public readonly List<Obstacle> Obstacles = new List<Obstacle>();
        /// <summary>Obstáculos retangulares (prédios, torres do portão, barracas).</summary>
        public readonly List<ObstacleBox> Boxes = new List<ObstacleBox>();
        public readonly List<TownHouse> Houses = new List<TownHouse>();
        /// <summary>Torres da muralha (cantos e meio dos lados): posição, giro (frente para fora) e escala.</summary>
        public readonly List<TownProp> Towers = new List<TownProp>();
        /// <summary>Raio do corpo de personagens e monstros para a colisão.</summary>
        public const float BodyRadius = 0.35f;
        /// <summary>
        /// Cidade de Brasalume v4: cidade murada quadrada (104 m de lado) no estilo clássico dos MMOs isométricos — praça
        /// calçada com a Fonte da Brasa no centro, quatro avenidas em cruz até os portões fortificados, uma rua em quadrado
        /// ligando os bairros, rua junto à muralha e quarteirões fechados de casas de pedra e enxaimel. Bairros: Mercado
        /// (nordeste), Capela (noroeste), Guilda (sudeste) e Taverna/Estábulo (sudoeste); ferraria no bairro oeste.
        /// </summary>
        public const float TownScale = 1.0f;
        /// <summary>Raio da praça calçada em volta da fonte (piso de lajes Praca4).</summary>
        public const float PlazaRadius = 15f;
        /// <summary>Raio da bacia da Fonte da Brasa (obstáculo).</summary>
        public const float FountainRadius = 4.0f;
        /// <summary>Rua em quadrado que liga os bairros (distância do centro ao eixo) e começo da rua junto à muralha.</summary>
        public const float RingRoadRadius = 30f, LaneRadius = 47.5f;
        /// <summary>Meia largura das quatro avenidas (do centro aos portões) e da rua em quadrado.</summary>
        public const float AvenueHalfWidth = 4f, RingHalfWidth = 2.5f;
        /// <summary>Centro do Vale (o mapa tem 340 m).</summary>
        public const float ValeCenter = 170f;
        /// <summary>Centro do Vale na planta v2 (mapa de 260 m), para trazer posições salvas antigas para a planta nova.</summary>
        public const float ValeCenterV2 = 130f;
        /// <summary>Metade do lado da muralha quadrada da cidade.</summary>
        public const float TownWallRadius = 52f;
        /// <summary>Torres do portão (Portao4): centro a 5,9 m do eixo, meia largura 2,7 m e meia profundidade 3,2 m.</summary>
        public const float GateTowerOffset = 5.9f, GateTowerHalfW = 2.7f, GateTowerHalfD = 3.2f;

        /// <summary>Pracinhas calçadas dos bairros (centro e raio). O cliente pinta o calçamento.</summary>
        public readonly List<(float X, float Z, float R)> Squares = new List<(float, float, float)>();
        /// <summary>Áreas retangulares calçadas além das ruas (mercado, adro da capela). O cliente pinta o calçamento.</summary>
        public readonly List<FloorRect> Paved = new List<FloorRect>();

        /// <summary>Peças de cenário da vila (o cliente desenha; as com R &gt; 0 também bloqueiam).</summary>
        public readonly List<TownProp> Props = new List<TownProp>();

        /// <summary>Distância "quadrada" (Chebyshev) ao centro da cidade: dentro da muralha quando menor que WallRadius.</summary>
        public float TownDistance(float x, float z) => Math.Max(Math.Abs(x - SafeX), Math.Abs(z - SafeZ));

        public bool InSafeZone(float x, float z)
        {
            if (SafeRadius <= 0) return false;
            if (HasWall) return TownDistance(x, z) <= WallRadius + WallHalfThickness;
            return MathK.Dist(x, z, SafeX, SafeZ) <= SafeRadius;
        }
        public float ClampCoord(float v) => MathK.Clamp(v, 1f, Size - 1f);

        /// <summary>True se o ponto (sem raio) é rua ou praça calçada da cidade.</summary>
        public bool IsTownStreet(float x, float z, float pad = 0f)
        {
            if (!HasWall) return false;
            float dx = Math.Abs(x - SafeX), dz = Math.Abs(z - SafeZ), d = Math.Max(dx, dz);
            if (d > WallRadius) return false;
            if (dx < AvenueHalfWidth + pad || dz < AvenueHalfWidth + pad) return true;
            if (Math.Abs(d - RingRoadRadius) < RingHalfWidth + pad) return true;
            if (d > LaneRadius - pad) return true;
            if (MathK.Dist(x, z, SafeX, SafeZ) < PlazaRadius + pad) return true;
            foreach (var sq in Squares) if (MathK.Dist(x, z, sq.X, sq.Z) < sq.R + pad) return true;
            foreach (var p in Paved) if (x > p.X0 - pad && x < p.X1 + pad && z > p.Z0 - pad && z < p.Z1 + pad) return true;
            return false;
        }

        /// <summary>True se um corpo em (x, z) atravessaria a muralha ou um obstáculo.</summary>
        public bool IsBlocked(float x, float z)
        {
            if (Floors.Count > 0)
            {
                bool inside = false;
                foreach (var f in Floors) if (f.Contains(x, z, BodyRadius)) { inside = true; break; }
                if (!inside) return true;
            }
            if (HasWall)
            {
                float dx = Math.Abs(x - SafeX), dz = Math.Abs(z - SafeZ), t = WallHalfThickness + BodyRadius;
                if (Math.Abs(dx - WallRadius) < t && dz < WallRadius + t && dz > GateHalfWidth) return true;   // muralhas leste/oeste
                if (Math.Abs(dz - WallRadius) < t && dx < WallRadius + t && dx > GateHalfWidth) return true;   // muralhas norte/sul
            }
            var index = Index();
            int cell = index.CellOf(x, z);
            foreach (int i in index.Obstacles[cell])
            {
                var o = Obstacles[i];
                if (MathK.Dist(x, z, o.X, o.Z) < o.R + BodyRadius) return true;
            }
            foreach (int i in index.Boxes[cell])
                if (Boxes[i].Contains(x, z, BodyRadius)) return true;
            return ExtraBlocked != null && ExtraBlocked(x, z);
        }

        /// <summary>
        /// Grade de 8 m com os obstáculos e retângulos que podem encostar em cada célula (pelo raio que os envolve + o corpo).
        /// Só acelera o <see cref="IsBlocked"/>: o teste exato continua o mesmo, então o resultado não muda. Refeita sozinha se
        /// as listas mudarem de tamanho. Cada World monta os seus mapas (<see cref="CreateAll"/>), então não há disputa entre threads.
        /// </summary>
        private sealed class ObstacleIndex
        {
            public const float Bucket = 8f;
            public readonly int N, ObstacleCount, BoxCount;
            public readonly int[][] Obstacles, Boxes;

            public ObstacleIndex(MapDefinition m)
            {
                N = Math.Max(1, (int)Math.Ceiling(Math.Max(m.Size, 1f) / Bucket));
                ObstacleCount = m.Obstacles.Count; BoxCount = m.Boxes.Count;
                var obs = new List<int>[N * N];
                var box = new List<int>[N * N];
                for (int i = 0; i < obs.Length; i++) { obs[i] = new List<int>(); box[i] = new List<int>(); }
                for (int i = 0; i < m.Obstacles.Count; i++) { var o = m.Obstacles[i]; Add(obs, o.X, o.Z, o.R + BodyRadius, i); }
                for (int i = 0; i < m.Boxes.Count; i++)
                {
                    var b = m.Boxes[i];
                    Add(box, b.X, b.Z, (float)Math.Sqrt(b.HX * b.HX + b.HZ * b.HZ) + BodyRadius, i);
                }
                Obstacles = new int[N * N][]; Boxes = new int[N * N][];
                for (int i = 0; i < obs.Length; i++) { Obstacles[i] = obs[i].ToArray(); Boxes[i] = box[i].ToArray(); }
            }

            private int Clamp(int v) => v < 0 ? 0 : v >= N ? N - 1 : v;
            private int Coord(float v) => Clamp((int)Math.Floor(v / Bucket));
            public int CellOf(float x, float z) => Coord(z) * N + Coord(x);

            private void Add(List<int>[] lists, float x, float z, float r, int item)
            {
                int x0 = Coord(x - r), x1 = Coord(x + r), z0 = Coord(z - r), z1 = Coord(z + r);
                for (int cz = z0; cz <= z1; cz++)
                    for (int cx = x0; cx <= x1; cx++) lists[cz * N + cx].Add(item);
            }
        }

        private ObstacleIndex? _index;

        private ObstacleIndex Index()
        {
            var idx = _index;
            if (idx == null || idx.ObstacleCount != Obstacles.Count || idx.BoxCount != Boxes.Count) _index = idx = new ObstacleIndex(this);
            return idx;
        }

        private static readonly float[] DetourAngles = { 25f, -25f, 50f, -50f, 75f, -75f, 100f, -100f };

        /// <summary>
        /// Anda `step` metros na direção (dirX, dirZ) respeitando a colisão. Se o passo direto bater, tenta desviar
        /// girando a direção (±25°, ±50°...), o que contorna círculos e desliza na muralha. Quem já está dentro de algo
        /// bloqueado anda livre para poder sair. Retorna false se não conseguiu andar.
        /// </summary>
        public bool TryStep(ref float x, ref float z, float dirX, float dirZ, float step)
        {
            float nx = ClampCoord(x + dirX * step), nz = ClampCoord(z + dirZ * step);
            if (!IsBlocked(nx, nz) || IsBlocked(x, z)) { x = nx; z = nz; return true; }
            foreach (var deg in DetourAngles)
            {
                double r = deg * Math.PI / 180.0;
                float cs = (float)Math.Cos(r), sn = (float)Math.Sin(r);
                float rx = dirX * cs - dirZ * sn, rz = dirX * sn + dirZ * cs;
                nx = ClampCoord(x + rx * step); nz = ClampCoord(z + rz * step);
                if (!IsBlocked(nx, nz)) { x = nx; z = nz; return true; }
            }
            return false;
        }

        /// <summary>True se dá para andar em linha reta de A a B (amostra a cada 0,4 m).</summary>
        public bool LineClear(float ax, float az, float bx, float bz)
        {
            float d = MathK.Dist(ax, az, bx, bz);
            int n = Math.Max(1, (int)(d / 0.4f));
            for (int i = 1; i <= n; i++)
            {
                float t = i / (float)n;
                if (IsBlocked(ax + (bx - ax) * t, az + (bz - az) * t)) return false;
            }
            return true;
        }

        /// <summary>Giro (graus, eixo Y do Unity) que vira a frente (+Z) de um modelo para a direção (fx, fz).</summary>
        public static float YawTo(float fx, float fz) => (float)(Math.Atan2(fx, fz) * 180.0 / Math.PI);

        /// <summary>Converte um ponto local de um modelo (x à direita, z para a frente) em mundo, com giro e escala.</summary>
        public static (float X, float Z) LocalToWorld(float px, float pz, float yaw, float scale, float lx, float lz)
        {
            double r = yaw * Math.PI / 180.0, cs = Math.Cos(r), sn = Math.Sin(r);
            lx *= scale; lz *= scale;
            return (px + (float)(lx * cs + lz * sn), pz + (float)(-lx * sn + lz * cs));
        }

        /// <summary>
        /// Planta de cada prédio da cidade v4 em retângulos (centro x, z e meias medidas), no espaço local do modelo
        /// (x à direita, z para a frente = rua), já em metros na escala 1. Medidas tiradas dos modelos do kezor_city4.py.
        /// </summary>
        public static (float X, float Z, float HX, float HZ)[] HouseFootprint(string kind) => kind switch
        {
            "Casa4A" => new[] { (0f, 0f, 3.65f, 3.2f), (-2.2f, 3.65f, 0.85f, 0.45f) },
            "Casa4B" => new[] { (0f, 0f, 2.9f, 3.45f) },
            "Casa4C" => new[] { (0f, 0f, 4.1f, 3.3f) },
            "Casa4D" => new[] { (0f, 0f, 3.3f, 3.15f), (4.4f, -0.4f, 1.15f, 2.05f), (3.9f, 3.2f, 0.85f, 0.3f) },
            "Taverna4" => new[] { (0f, 0f, 5.65f, 3.95f), (0f, 4.95f, 5.5f, 1.2f), (6.0f, 2.85f, 0.45f, 0.6f) },
            "Loja4" => new[] { (0f, 0f, 3.6f, 3.3f), (-0.3f, 3.85f, 3.1f, 0.5f) },
            "Ferraria4" => new[] { (0f, 0f, 3.6f, 3.3f), (5.8f, 0f, 2.45f, 3.3f) },
            "Capela4" => new[] { (0f, 0f, 4.6f, 7.3f), (0f, -0.9f, 4.95f, 5.9f), (-2.6f, 8.4f, 0.5f, 0.5f), (2.6f, 8.4f, 0.5f, 0.5f) },
            "Guilda4" => new[] { (0f, 0f, 6.8f, 4.8f), (0f, 6.1f, 3.0f, 0.45f), (-6.7f, 4.7f, 1.6f, 1.6f), (6.7f, 4.7f, 1.6f, 1.6f), (-4.2f, 6.9f, 0.5f, 0.5f), (4.2f, 6.9f, 0.5f, 0.5f) },
            "Estabulo4" => new[] { (0f, 0f, 5.65f, 3.65f), (-6.4f, -0.3f, 0.6f, 1.2f) },
            _ => new[] { (0f, 0f, 3f, 3f) },
        };

        /// <summary>Raio que cobre o prédio inteiro a partir do centro (grama, flores e minimapa evitam essa área).</summary>
        public static float HouseExtent(string kind)
        {
            float m = 0;
            foreach (var (x, z, hx, hz) in HouseFootprint(kind)) m = Math.Max(m, (float)Math.Sqrt((Math.Abs(x) + hx) * (Math.Abs(x) + hx) + (Math.Abs(z) + hz) * (Math.Abs(z) + hz)));
            return m + 0.6f;
        }

        /// <summary>Retângulos de colisão de uma casa já em mundo (o servidor guarda todos em Boxes).</summary>
        public static IEnumerable<ObstacleBox> HouseBoxes(TownHouse h)
        {
            foreach (var (x, z, hx, hz) in HouseFootprint(h.Kind))
            {
                var (wx, wz) = LocalToWorld(h.X, h.Z, h.Yaw, h.Scale, x, z);
                yield return new ObstacleBox(wx, wz, hx * h.Scale, hz * h.Scale, h.Yaw);
            }
        }

        /// <summary>Casa com a frente virada para (fx, fz). Retorna a casa (para conferir a planta).</summary>
        private TownHouse House(string kind, float x, float z, float fx, float fz, float scale = 1f, int tint = 0)
        {
            var h = new TownHouse { X = x, Z = z, Yaw = YawTo(fx, fz), Scale = scale, Kind = kind, Tint = tint };
            Houses.Add(h);
            foreach (var b in HouseBoxes(h)) Boxes.Add(b);
            return h;
        }

        /// <summary>Peça solta (yaw em graus do Unity). block = raio do obstáculo (0 = passa por cima/ao lado).</summary>
        private void PropAt(string kind, float x, float z, float yaw, float scale = 1f, float block = 0f)
        {
            Props.Add(new TownProp { Kind = kind, X = x, Z = z, Yaw = yaw, Scale = scale, R = block * scale });
            if (block > 0) Obstacles.Add(new Obstacle(x, z, block * scale));
        }

        /// <summary>Peça com colisão retangular (barraca, carroça).</summary>
        private void PropBox(string kind, float x, float z, float yaw, float hx, float hz, float scale = 1f)
        {
            Props.Add(new TownProp { Kind = kind, X = x, Z = z, Yaw = yaw, Scale = scale, R = 0f });
            Boxes.Add(new ObstacleBox(x, z, hx * scale, hz * scale, yaw));
        }

        private void Npc(int id, string name, string role, float x, float z, string greeting = "")
            => Npcs.Add(new NpcDefinition { Id = id, Name = name, Role = role, X = x, Z = z, Greeting = greeting });

        /// <summary>Extensão do prédio ao longo do x local (esquerda negativa, direita positiva), pela planta.</summary>
        private static (float Left, float Right) HouseSpan(string kind)
        {
            float l = 0, r = 0;
            foreach (var (x, z, hx, hz) in HouseFootprint(kind)) { l = Math.Min(l, x - hx); r = Math.Max(r, x + hx); }
            return (l, r);
        }

        /// <summary>
        /// Fileira de casas ao longo de um lado da cidade. side = 0 L, 1 N, 2 O, 3 S; t0..t1 = trecho ao longo do lado
        /// (com sinal); front = distância do centro até a frente das casas; faceIn = frente para o centro (rua em quadrado)
        /// ou para fora (rua da muralha). Casas encostadas, com 0,6 m entre uma e outra, como quarteirão fechado;
        /// a cada `skipEvery` casas fica um beco com árvore e barris.
        /// </summary>
        private void Row(int side, float t0, float t1, float front, bool faceIn, string[] kinds, ref int k, int skipEvery = 0)
        {
            float nx = side == 0 ? 1 : side == 2 ? -1 : 0, nz = side == 1 ? 1 : side == 3 ? -1 : 0;   // normal para fora
            float tx = -nz, tz = nx;                                                                   // ao longo do lado
            float dir = t1 > t0 ? 1f : -1f;
            float fx = faceIn ? -nx : nx, fz = faceIn ? -nz : nz;
            float yaw = YawTo(fx, fz);
            double yr = yaw * Math.PI / 180.0;
            float lxx = (float)Math.Cos(yr), lxz = -(float)Math.Sin(yr);                               // x local em mundo
            bool plus = (lxx * tx + lxz * tz) * dir > 0;                                               // x local avança com a fileira?
            float t = t0;
            int n = 0;
            while (true)
            {
                string kind = kinds[k % kinds.Length];
                var (l, r) = HouseSpan(kind);
                float back = plus ? -l : r, fwd = plus ? r : -l;
                if (dir * (t1 - (t + dir * (back + fwd))) < 0) break;
                k++;
                n++;
                float tc = t + dir * back;
                float hz = HouseFootprint(kind)[0].HZ;
                float rr = faceIn ? front + hz : front - hz;               // centro da casa (distância do centro da cidade)
                float x = SafeX + nx * rr + tx * tc, z = SafeZ + nz * rr + tz * tc;
                if (skipEvery > 0 && n % skipEvery == 0)
                {   // beco/quintal: árvore e barris no vão
                    PropAt(n % 2 == 0 ? "Arvore2A" : "Arvore2B", x - fx * 0.8f, z - fz * 0.8f, n * 47f, 0.9f, 0.6f);
                    PropAt("Barris4", x + tx * 1.6f * dir + fx * 1.8f, z + tz * 1.6f * dir + fz * 1.8f, yaw, 1f, 0.8f);
                }
                else House(kind, x, z, fx, fz, 1f, (k * 7 + side) % 3);
                t += dir * (back + fwd + 0.6f);
            }
        }

        private void AddTown()
        {
            HasWall = true;
            float W = TownWallRadius;
            WallRadius = W; WallHalfThickness = 1.3f;          // Muralha4: 2,6 m de espessura
            GateHalfWidth = 2.8f;                              // vão do Portao4: 6,4 m entre as torres (o corpo cabe com folga)
            float C = SafeX;
            // torres do portão (retângulos) e torres da muralha (cantos e meio de cada trecho)
            for (int g = 0; g < 4; g++)
            {
                float nx = g == 0 ? 1 : g == 2 ? -1 : 0, nz = g == 1 ? 1 : g == 3 ? -1 : 0;
                float tx = -nz, tz = nx;
                foreach (var s in new[] { -1f, 1f })
                {
                    float x = C + nx * W + tx * s * GateTowerOffset, z = C + nz * W + tz * s * GateTowerOffset;
                    Boxes.Add(new ObstacleBox(x, z, GateTowerHalfW, GateTowerHalfD, YawTo(nx, nz)));
                    // torres no meio de cada trecho da muralha
                    // (meio para fora da muralha, para não fechar a rua de dentro)
                    float mx = C + nx * (W + 1.2f) + tx * s * 29f, mz = C + nz * (W + 1.2f) + tz * s * 29f;
                    Towers.Add(new TownProp { Kind = "Torre4", X = mx, Z = mz, Yaw = YawTo(nx, nz), Scale = 0.82f, R = 3.6f });
                    Obstacles.Add(new Obstacle(mx, mz, 3.6f));
                }
                // torres de canto (no canto entre este lado e o seguinte)
                float cx2 = C + (g == 0 || g == 1 ? W : -W), cz2 = C + (g == 0 || g == 3 ? W : -W);
                if (g == 0) { cx2 = C + W; cz2 = C + W; }
                else if (g == 1) { cx2 = C - W; cz2 = C + W; }
                else if (g == 2) { cx2 = C - W; cz2 = C - W; }
                else { cx2 = C + W; cz2 = C - W; }
                Towers.Add(new TownProp { Kind = "Torre4", X = cx2, Z = cz2, Yaw = YawTo(cx2 - C, cz2 - C), Scale = 1f, R = 4.4f });
                Obstacles.Add(new Obstacle(cx2, cz2, 4.4f));
                // braseiros por dentro do portão e guarita
                foreach (var s in new[] { -1f, 1f })
                {   // braseiros na boca do portão (por dentro) e postes nas bordas da avenida
                    PropAt("Braseiro4", C + nx * (W - 4.8f) + tx * s * 3.4f, C + nz * (W - 4.8f) + tz * s * 3.4f, 0f, 1f, 0.6f);
                    foreach (var r in new[] { 21f, 40f })
                        PropAt("Poste4", C + nx * r + tx * s * 3.6f, C + nz * r + tz * s * 3.6f, YawTo(-tx * s, -tz * s), 1f, 0.3f);
                }
            }
            Obstacles.Add(new Obstacle(SafeX, SafeZ, FountainRadius));   // Fonte da Brasa na praça (ponto de renascer)

            // ---- praça: canteiros, bancos, estandartes e postes em volta do piso; baú da Ilsa
            foreach (var deg in new[] { 45f, 135f, 225f, 315f })
            {
                double a = deg * Math.PI / 180;
                float ux = (float)Math.Cos(a), uz = (float)Math.Sin(a);
                PropAt("Canteiro4", C + ux * 11.2f, C + uz * 11.2f, YawTo(-uz, ux), 1f, 0f);
                Boxes.Add(new ObstacleBox(C + ux * 11.2f, C + uz * 11.2f, 1.25f, 0.65f, YawTo(-uz, ux)));
                PropAt("Banco4", C + ux * 9.3f, C + uz * 9.3f, YawTo(-ux, -uz), 1f, 0f);
                foreach (var s in new[] { -1f, 1f })
                {
                    double b = (deg + s * 19) * Math.PI / 180;
                    PropAt("Poste4", C + (float)Math.Cos(b) * 13.6f, C + (float)Math.Sin(b) * 13.6f, YawTo(-(float)Math.Cos(b), -(float)Math.Sin(b)), 1f, 0.3f);
                }
            }
            foreach (var deg in new[] { 70f, 110f })
            {
                double a = deg * Math.PI / 180;
                PropAt("Estandarte4", C + (float)Math.Cos(a) * 13.5f, C + (float)Math.Sin(a) * 13.5f, 0f, 1f, 0.35f);
            }
            Obstacles.Add(new Obstacle(VaultChestX, VaultChestZ, 0.7f));   // baú da Ilsa (o cliente desenha em BuildVaultChest)
            Obstacles.Add(new Obstacle(CraftBenchX, CraftBenchZ, CraftBenchRadius));   // bancada da Mestra Oriel (BuildCraftBench)

            string[] mix = { "Casa4A", "Casa4B", "Casa4D", "Casa4C", "Casa4B", "Casa4A", "Casa4D", "Casa4B", "Casa4C" };
            int k = 0;
            float inner = RingRoadRadius + RingHalfWidth + 0.3f;          // frente das casas da rua em quadrado (lado de fora)
            float lane = LaneRadius - 0.3f;                               // frente das casas da rua da muralha
            float ringIn = RingRoadRadius - RingHalfWidth - 0.3f;         // frente das casas viradas para a rua em quadrado (lado de dentro)
            float av = AvenueHalfWidth + 0.5f;                            // começo das fileiras junto às avenidas

            // ---- quarteirões de fora (entre a rua em quadrado e a rua da muralha): duas fileiras costas com costas.
            // A fileira da rua da muralha nos lados leste/oeste vai até o canto; o resto para antes do canto (os cantos
            // ficam como quintais com árvore).
            for (int side = 0; side < 4; side++)
                foreach (var s in new[] { -1f, 1f })
                {
                    float laneEnd = (side == 0 || side == 2) ? LaneRadius - 0.2f : inner - 0.5f;
                    if (side == 2 && s > 0) continue;        // oeste-sul (no lado oeste, t positivo = sul): ferraria e estábulo (abaixo)
                    Row(side, s * av, s * (inner - 0.5f), inner, true, side == 0 && s > 0 ? new[] { "Loja4", "Casa4C", "Casa4B", "Casa4A" } : mix, ref k, 5);
                    Row(side, s * (GateTowerOffset + GateTowerHalfW + 0.6f), s * laneEnd, lane, false, mix, ref k, 4);
                }
            {   // quarteirão oeste-sul: Ferraria do Bram e uma casa viradas para a rua em quadrado; Estábulo na rua da muralha
                House("Ferraria4", C - (inner + 3.35f), C - 11f, 1f, 0f);
                House("Casa4D", C - (inner + 3.2f), C - 23.2f, 1f, 0f);
                House("Estabulo4", C - (lane - 3.7f), C - 12.4f, -1f, 0f);
                Row(2, 20.2f, LaneRadius - 0.2f, lane, false, mix, ref k);
                PropAt("Caixotes4", C - (inner + 1.4f), C - 5.8f, 90f, 1f, 0.9f);
                PropAt("SuporteArmas", C - (inner - 0.45f), C - 9f, 90f);   // armas do Bram encostadas na fachada da forja (sem colisão)
                PropAt("Bigorna", C - 31.2f, C - 18.7f, 90f);   // bigorna ao lado do Bram, na frente do galpão da forja (sem colisão)
                PropAt("Feno", C - 42.5f, C - 5.4f, 0f, 1f, 1.0f);   // feno encostado no lado norte do Estábulo do Doran
                PropAt("Arvore2B", C - (inner + 2.5f), C - 30.5f, 40f, 0.9f, 0.6f);
            }
            // quintais dos cantos: árvore, poço ou caixotes
            foreach (var (qx, qz) in new[] { (1f, 1f), (-1f, 1f), (-1f, -1f), (1f, -1f) })
            {
                PropAt(qx * qz > 0 ? "Arvore2A" : "Arvore2B", C + qx * 36.5f, C + qz * 37.5f, qx * 40f, 1.05f, 0.6f);
                PropAt("Caixotes4", C + qx * 36.0f, C + qz * 43.0f, qz * 90f, 1f, 0.9f);
                if (qx * qz < 0) PropAt("Varal", C + qx * 37.0f, C + qz * 34.4f, 0f, 1f, 0.3f);   // varal de quintal (kezor_feno_varal.py)
            }

            // ---- quarteirões de dentro (entre as avenidas e a rua em quadrado), um bairro em cada canto
            // Mercado (nordeste): largo calçado com barracas em volta do poço e do obelisco; lojas de frente para o largo
            Paved.Add(new FloorRect(C + av - 0.5f, C + av - 0.5f, C + ringIn + 0.3f, C + ringIn + 0.3f));
            Squares.Add((C + 17f, C + 17f, 6f));                              // o primeiro da lista é o mercado (som ambiente)
            PropAt("Poco4", C + 17f, C + 17f, 20f, 1f, 1.3f);
            PropAt("Obelisco4", C + 24f, C + 24f, 45f, 1f, 1.4f);
            var stalls = new (float x, float z)[] { (11.5f, 22f), (16.5f, 23.5f), (22f, 18.5f), (23.5f, 13.5f), (11f, 12f) };
            for (int i = 0; i < stalls.Length; i++)
            {
                var (sx, sz) = stalls[i];
                float yaw = YawTo(17f - sx, 17f - sz);
                PropBox(i % 3 == 0 ? "Barraca4R" : i % 3 == 1 ? "Barraca4B" : "Barraca4Y", C + sx, C + sz, yaw, 1.75f, 1.25f);
            }
            PropAt("Caixotes4", C + 13.5f, C + 25.5f, 10f, 1f, 1.0f); PropAt("Barris4", C + 25.5f, C + 15.5f, 80f, 1f, 0.9f);
            PropBox("Carroca", C + 8.5f, C + 25f, 75f, 1.0f, 1.9f);

            // Capela (noroeste): Capela do Lume com o portal para a avenida leste-oeste, jardim com árvores e bancos
            House("Capela4", C - 18.5f, C + 15.8f, 0f, -1f);
            Paved.Add(new FloorRect(C - 23f, C + av - 0.5f, C - 14f, C + 8.2f));
            PropAt("Arvore2B", C - 25.3f, C + 25.3f, 100f, 1.05f, 0.6f);
            PropAt("Obelisco4", C - 25.3f, C + 6.9f, 0f, 0.8f, 1.1f);
            PropAt("Banco4", C - 9.6f, C + 17f, 90f); PropAt("Banco4", C - 9.6f, C + 12.5f, 90f);
            PropAt("Canteiro4", C - 15f, C + 25.5f, 0f); Boxes.Add(new ObstacleBox(C - 15f, C + 25.5f, 1.25f, 0.65f, 0f));
            House("Casa4A", C - 7.9f, C + 23.5f, 1f, 0f);       // junto à avenida norte

            // Guilda (sudeste): Salão das Guildas de frente para a avenida leste-oeste, braseiros e estandartes
            House("Guilda4", C + 17.5f, C - 17.5f, 0f, 1f);
            PropAt("Estandarte4", C + 8.5f, C - 8.6f, 0f, 1f, 0.35f); PropAt("Estandarte4", C + 26f, C - 8.6f, 0f, 1f, 0.35f);
            PropAt("Canteiro4", C + 9f, C - 25f, 90f); Boxes.Add(new ObstacleBox(C + 9f, C - 25f, 1.25f, 0.65f, 90f));
            PropAt("Arvore2B", C + 25.5f, C - 26f, 10f, 0.95f, 0.6f);

            // Taverna (sudoeste): Taverna do Lume Velho de frente para a avenida norte-sul, quintal com barris e carroça
            House("Taverna4", C - 13.5f, C - 20.5f, 0f, 1f);
            House("Casa4C", C - 23.3f, C - 8.6f, 0f, 1f);
            PropAt("Barris4", C - 22f, C - 25.5f, 0f, 1f, 0.9f); PropAt("Caixotes4", C - 6.5f, C - 25.8f, 90f, 1f, 0.9f);
            PropBox("Carroca", C - 6.2f, C - 13f, 0f, 1.0f, 1.9f);
            PropAt("MesaTaverna", C - 17.6f, C - 11.4f, 8f, 1f, 0.9f); PropAt("MesaTaverna", C - 9.9f, C - 11.6f, -6f, 1f, 0.9f);   // mesas na frente da varanda
            PropAt("Lenha", C - 6.0f, C - 20.5f, 90f);   // lenha empilhada no oitão leste da taverna (sem colisão)

        }

        /// <summary>
        /// Vale de Brasalume: a vila de Brasalume no centro (área segura) e o Bosque Cinzento em volta,
        /// com monstros mais fortes quanto mais longe da vila. Layout original.
        /// </summary>
        public static MapDefinition Brasalume()
        {
            const float C = ValeCenter;
            var m = new MapDefinition { Id = 1, Name = "Vale de Brasalume", Size = 2 * C, SafeX = C, SafeZ = C, SafeRadius = TownWallRadius * 1.42f, RespawnX = C, RespawnZ = C - 7f };
            m.AddTown();
            void G(MonsterDefinition d, float x, float z, float r, int n) => m.Spawns.Add(new SpawnGroup { Monster = d, X = C + x, Z = C + z, Radius = r, Count = n });
            // Anel próximo (fora dos quatro portões). O portão sul é o mais perto da Fonte, onde o herói desperta: fora dele ficam os
            // Lodos, que não atacam; os Lobos (nível 8; o grupo mata um herói de nível 1) ficam ao norte (ValeFirstContactTests).
            G(MonsterCatalog.MossSlime, 0, -100, 8, 6);
            G(MonsterCatalog.MossSlime, 100, -42, 8, 6);
            G(MonsterCatalog.MossSlime, -100, 0, 8, 5);
            G(MonsterCatalog.AshWolf, 0, 100, 9, 5);
            G(MonsterCatalog.AshWolf, 76, 76, 9, 5);
            // Anel médio
            G(MonsterCatalog.Weaver, -84, 84, 10, 6);
            G(MonsterCatalog.Weaver, 84, -84, 10, 6);
            G(MonsterCatalog.Wanderer, -90, -90, 11, 6);
            G(MonsterCatalog.Wanderer, 108, 108, 11, 5);
            // Fundo do bosque
            G(MonsterCatalog.BasaltGolem, -120, 120, 9, 3);
            G(MonsterCatalog.BasaltGolem, 120, -120, 9, 3);
            // NPCs: cada um no seu lugar (serviços na praça e nos bairros, guardas nos portões, moradores pela cidade)
            float GD = TownWallRadius - 7f;   // guardas por dentro de cada portão, ao lado da avenida
            m.Npc(1, "Mercadora Tália", "shop", C + 15f, C + 20.6f);                                          // no largo do mercado
            m.Npc(2, "Ferreiro Bram", "forge", C - 31.6f, C - 16.8f);                                          // na frente do galpão da forja
            m.Npc(15, "Mestra Oriel, dos Ofícios", "craft", C + CraftMasterDX, C + CraftMasterDZ,                             // bancada ao lado da forja (Direção 2.0)
                  "Materiais viram armas na minha bancada, e heróis viram mestres no meu livro de ofícios.");
            m.Npc(3, "Sentinela Orvo", "guard", C + 2.2f, C - GD, "Lá fora ficam os lodos, bons para começar. E as cinzas rondam este portão: fique atento aos avisos de invasão!");
            m.Npc(4, "Ilsa, a Guardiã", "vault", C + (float)Math.Cos(293 * Math.PI / 180) * 12.8f, C + (float)Math.Sin(293 * Math.PI / 180) * 12.8f);
            m.Npc(5, "Hadrik, o Arauto das Guildas", "guild", C + 17.5f, C - 8.2f);                           // na escadaria do Salão das Guildas
            m.Npc(6, "Sentinela Brena", "guard", C - 2.2f, C + GD, "O portão norte dá para a toca dos lobos. Volte quando tiver uns níveis.");
            m.Npc(7, "Sentinela Caio", "guard", C + GD, C + 2.2f, "Os portais ficam logo depois do portão leste: verde para o pântano, violeta para a cripta.");
            m.Npc(8, "Sentinela Mírian", "guard", C - GD, C - 2.2f, "Do portão oeste se vê a fumaça das tecelãs. Vá em grupo.");
            // suporte de armas de cada guarda, na beira da avenida do outro lado, de frente para ele (kezor_armas.py)
            m.PropAt("SuporteArmas", C - 3.5f, C - (GD - 1f), 90f, 1f, 0.4f);
            m.PropAt("SuporteArmas", C + 3.5f, C + (GD - 1f), -90f, 1f, 0.4f);
            m.PropAt("SuporteArmas", C + (GD - 1f), C - 3.5f, 0f, 1f, 0.4f);
            m.PropAt("SuporteArmas", C - (GD - 1f), C + 3.5f, 180f, 1f, 0.4f);
            m.Npc(9, "Irmã Vesna", "deco", C - 15.8f, C + 5.9f, "O lume da capela nunca se apaga. Que ele guie seus passos, viajante.");
            m.Npc(10, "Cavalariço Doran", "deco", C - 46.0f, C - 4.2f, "Lagartos de basalto aguentam qualquer estrada. A Tália vende os filhotes.");
            m.Npc(11, "Velha Moira", "deco", C - 10.5f, C + 3.8f, "Na minha época a fonte era só uma brasa num buraco. Veja como cresceu!");
            m.Npc(12, "Mestre Talo, o Escriba", "deco", C - 12.0f, C + 9.5f, "Cada runa tem seu humor. A da Aurora é gentil; a do Eclipse, nem tanto.");
            m.Npc(14, "Capitão Varek, da Fortaleza", "siege", C + 22.0f, C - 8.0f);                           // ao pé do Salão das Guildas (cerco, castle-siege.md §3.1)
            m.Npc(13, "Pequeno Bento", "deco", C - 3.8f, C - 10.3f, "Você já viu um golem de basalto? Dizem que moram depois das torres!");
            // Portais fora do portão leste, longe da muralha (o cliente desenha o arco de pedra com o vórtice da cor do destino)
            m.Portals.Add(new Portal { X = C + 92, Z = C - 12, TargetMap = SwampId, TargetX = 20, TargetZ = 70, Label = "Pântano de Turfa Negra (nível 20+)" });
            m.Portals.Add(new Portal { X = C + 92, Z = C + 12, TargetMap = CryptId, TargetX = 20, TargetZ = 60, Label = "Cripta de Vidro Negro (nível 45+)" });
            m.Portals.Add(new Portal { X = FortressLayout.ValePortalX, Z = FortressLayout.ValePortalZ, TargetMap = FortressId,
                                       TargetX = FortressLayout.ArrivalX, TargetZ = FortressLayout.ArrivalZ, Label = "Fortaleza de Cinzarrubra" });
            m.WarpCode = "VALE";
            m.LayoutVersion = 4;   // v4: cidade murada quadrada (104 m) num Vale de 340 m; posições salvas dentro de prédios vão para o lugar livre mais perto
            return m;
        }

        public const int ValeId = 1, SwampId = 2, CryptId = 3, EscarpId = 4, CatacombsId = 6, FrostPeakId = 7, SaltDunesId = 8, GloomMarshId = 9, BrokenCitadelId = 10, VigilId = 11, ArenaId = 12;
        /// <summary>Fortaleza de Cinzarrubra: a comum (5, uma por canal) e a de batalha (105, só no World 0 do cerco; ADR-0015).</summary>
        public const int FortressId = 5, FortressBattleId = 105;
        /// <summary>Baú visível na praça do Vale, ao lado da Ilsa (polar 300°, 12,5 m do centro).</summary>
        /// <summary>Posição da Mestra Oriel, dos Ofícios, no Vale (deslocamento a partir do centro da vila).</summary>
        public const float CraftMasterDX = -27.6f, CraftMasterDZ = -19.4f;
        /// <summary>Bancada de ofícios: 1,9 m atrás da Mestra, no sentido de fora da vila, para ela ficar entre a bancada e a rua.</summary>
        public static readonly float CraftBenchX = ValeCenter + CraftMasterDX * (1f + 1.9f / 33.74f), CraftBenchZ = ValeCenter + CraftMasterDZ * (1f + 1.9f / 33.74f);
        /// <summary>Raio de colisão da bancada (ela tem ~1,9 x 0,9 m).</summary>
        public const float CraftBenchRadius = 0.95f;
        public static readonly float VaultChestX = ValeCenter + (float)Math.Cos(300 * Math.PI / 180) * 12.5f, VaultChestZ = ValeCenter + (float)Math.Sin(300 * Math.PI / 180) * 12.5f;

        /// <summary>
        /// Pântano de Turfa Negra (nível 20-45): charco plano, poças fundas de turfa (não dá para atravessar),
        /// árvores mortas e névoa baixa. Chega-se pelo portal sudeste do Vale ou por /warp.
        /// </summary>
        public static MapDefinition Swamp()
        {
            var m = new MapDefinition { Id = SwampId, Name = "Pântano de Turfa Negra", Size = 140, SafeRadius = -1, RespawnX = 20, RespawnZ = 70,
                                        MinLevel = 20, WarpCost = 30_000, WarpCode = "PANTANO" };
            void G(MonsterDefinition d, float x, float z, float r, int n) => m.Spawns.Add(new SpawnGroup { Monster = d, X = x, Z = z, Radius = r, Count = n });
            G(MonsterCatalog.PeatCrawler, 42, 52, 8, 6);
            G(MonsterCatalog.PeatCrawler, 44, 94, 8, 6);
            G(MonsterCatalog.ReedHag, 72, 40, 9, 6);
            G(MonsterCatalog.ReedHag, 74, 102, 9, 5);
            G(MonsterCatalog.DrownedGhoul, 100, 66, 9, 6);
            G(MonsterCatalog.DrownedGhoul, 96, 118, 8, 4);
            G(MonsterCatalog.WispMoth, 120, 30, 8, 5);
            G(MonsterCatalog.WispMoth, 122, 108, 8, 5);
            // Poças fundas de turfa (posições fixas: o cliente desenha as mesmas)
            var pools = new (float x, float z, float r)[]
            {
                (34, 72, 4.5f), (58, 66, 6f), (60, 92, 5f), (82, 56, 5.5f), (86, 84, 7f), (108, 92, 6f), (110, 48, 5f), (50, 30, 4f), (92, 30, 4.5f), (64, 118, 5f),
            };
            foreach (var (x, z, r) in pools) m.Obstacles.Add(new Obstacle(x, z, r));
            m.Portals.Add(new Portal { X = 12, Z = 70, TargetMap = ValeId, TargetX = ValeCenter + 86, TargetZ = ValeCenter - 20, Label = "Vale de Brasalume" });
            m.Portals.Add(new Portal { X = 127, Z = 70, TargetMap = EscarpId, TargetX = 22, TargetZ = 75, Label = "Escarpa da Geada Rubra (nível 80+)" });
            return m;
        }

        /// <summary>
        /// Cripta de Vidro Negro (nível 45-80): masmorra de salões ligados por corredores. Só se anda dentro dos
        /// retângulos de chão (os corredores entram 1 m nos salões para não haver costura). Chefe no salão leste.
        /// </summary>
        public static MapDefinition Crypt()
        {
            var m = new MapDefinition { Id = CryptId, Name = "Cripta de Vidro Negro", Size = 120, SafeRadius = -1, RespawnX = 20, RespawnZ = 60,
                                        MinLevel = 45, WarpCost = 120_000, WarpCode = "CRIPTA" };
            m.Floors.Add(new FloorRect(10, 50, 30, 70));     // átrio (chegada)
            m.Floors.Add(new FloorRect(29, 56, 51, 64));     // corredor leste
            m.Floors.Add(new FloorRect(50, 44, 74, 76));     // salão das sentinelas
            m.Floors.Add(new FloorRect(58, 75, 66, 97));     // corredor norte
            m.Floors.Add(new FloorRect(48, 96, 76, 112));    // ninho das aranhas
            m.Floors.Add(new FloorRect(58, 23, 66, 45));     // corredor sul
            m.Floors.Add(new FloorRect(48, 8, 76, 24));      // galeria dos espectros
            m.Floors.Add(new FloorRect(73, 56, 93, 64));     // corredor do trono
            m.Floors.Add(new FloorRect(92, 42, 114, 78));    // salão do trono
            void G(MonsterDefinition d, float x, float z, float r, int n) => m.Spawns.Add(new SpawnGroup { Monster = d, X = x, Z = z, Radius = r, Count = n });
            G(MonsterCatalog.GlassSentinel, 62, 60, 8, 6);
            G(MonsterCatalog.ObsidianSpider, 62, 104, 9, 6);
            G(MonsterCatalog.GlassWraith, 62, 16, 9, 6);
            G(MonsterCatalog.BlackGlassSovereign, 106, 60, 2, 1);
            // Pilares de cristal (obstáculos)
            foreach (var (x, z) in new (float, float)[] { (55, 49), (69, 49), (55, 71), (69, 71), (97, 47), (109, 47), (97, 73), (109, 73) })
                m.Obstacles.Add(new Obstacle(x, z, 0.9f));
            m.Portals.Add(new Portal { X = 13, Z = 60, TargetMap = ValeId, TargetX = ValeCenter + 86, TargetZ = ValeCenter + 20, Label = "Vale de Brasalume" });
            return m;
        }

        /// <summary>Onde a Fenda da Geada Rubra se abre (evento): no planalto central da Escarpa.</summary>
        public const float RiftX = 92f, RiftZ = 75f;

        /// <summary>
        /// Escarpa da Geada Rubra (nível 80-120): planalto gelado e aberto, com agulhas de gelo (obstáculos) e fendas
        /// fundas (não dá para atravessar). Chega-se pelo portal leste do Pântano (e volta-se por ele) ou por /warp. No centro abre-se a Fenda.
        /// </summary>
        public static MapDefinition Escarpment()
        {
            var m = new MapDefinition { Id = EscarpId, Name = "Escarpa da Geada Rubra", Size = 150, SafeRadius = -1, RespawnX = 18, RespawnZ = 75,
                                        MinLevel = 80, WarpCost = 250_000, WarpCode = "ESCARPA" };
            void G(MonsterDefinition d, float x, float z, float r, int n) => m.Spawns.Add(new SpawnGroup { Monster = d, X = x, Z = z, Radius = r, Count = n });
            G(MonsterCatalog.FrostLynx, 44, 44, 9, 6);
            G(MonsterCatalog.FrostLynx, 46, 108, 9, 6);
            G(MonsterCatalog.RimeWarden, 70, 30, 8, 4);
            G(MonsterCatalog.RimeWarden, 72, 122, 8, 4);
            G(MonsterCatalog.FrozenRevenant, 118, 46, 9, 6);
            G(MonsterCatalog.FrozenRevenant, 118, 106, 9, 6);
            G(MonsterCatalog.RimeSerpent, 134, 76, 8, 5);
            // Fendas fundas (círculos grandes) e agulhas de gelo (pequenas): posições fixas, o cliente desenha as mesmas
            foreach (var (x, z, r) in new (float, float, float)[] { (60, 76, 6f), (80, 52, 5f), (82, 100, 5.5f), (104, 76, 4f), (34, 92, 4f), (30, 56, 3.5f), (100, 132, 5f), (100, 20, 5f) })
                m.Obstacles.Add(new Obstacle(x, z, r));
            foreach (var (x, z) in new (float, float)[] { (52, 60), (54, 92), (66, 46), (66, 104), (88, 64), (88, 88), (110, 62), (110, 90), (126, 60), (126, 92), (38, 30), (38, 120) })
                m.Obstacles.Add(new Obstacle(x, z, 1.2f));
            m.Portals.Add(new Portal { X = 10, Z = 75, TargetMap = SwampId, TargetX = 119, TargetZ = 70, Label = "Pântano" });
            m.Portals.Add(new Portal { X = 140, Z = 138, TargetMap = CatacombsId, TargetX = 20, TargetZ = 65, Label = "Catacumbas de Ossário (nível 120+)" });
            return m;
        }

        private static Dictionary<int, MapDefinition>? _all;
        /// <summary>Todos os mapas do jogo por id (instâncias novas a cada servidor via <see cref="CreateAll"/>).</summary>
        public static Dictionary<int, MapDefinition> CreateAll() => new Dictionary<int, MapDefinition>
        {
            { ValeId, Brasalume() }, { SwampId, Swamp() }, { CryptId, Crypt() }, { EscarpId, Escarpment() },
            { FortressId, Fortress(FortressId) }, { FortressBattleId, Fortress(FortressBattleId) }, { CatacombsId, Catacombs() },
            { FrostPeakId, FrostPeak() },
            { SaltDunesId, SaltDunes() },
            { GloomMarshId, GloomMarsh() },
            { BrokenCitadelId, BrokenCitadel() },
            { VigilId, VigilSanctum() },
            { ArenaId, TwilightArena() },
        };

        /// <summary>
        /// Catacumbas de Ossário (nível 120-160; design/gdd/map-catacombs.md): masmorra de salões ligados por corredores, como a Cripta
        /// (só se anda nos retângulos de chão; os corredores entram 1 m nos salões). A dificuldade cresce do átrio até o Salão do Trono.
        /// Chega-se pelo portal leste da Escarpa ou por /warp.
        /// </summary>
        public static MapDefinition Catacombs()
        {
            var m = new MapDefinition { Id = CatacombsId, Name = "Catacumbas de Ossário", Size = 130, SafeRadius = -1, RespawnX = 18, RespawnZ = 65,
                                        MinLevel = 120, WarpCost = 400_000, WarpCode = "CATACUMBAS" };
            m.Floors.Add(new FloorRect(8, 55, 28, 75));      // átrio (chegada)
            m.Floors.Add(new FloorRect(27, 61, 45, 69));     // corredor oeste
            m.Floors.Add(new FloorRect(44, 48, 68, 82));     // Ossário dos Vigias
            m.Floors.Add(new FloorRect(52, 81, 60, 99));     // corredor norte
            m.Floors.Add(new FloorRect(40, 98, 72, 120));    // Galeria das Mortalhas
            m.Floors.Add(new FloorRect(52, 31, 60, 49));     // corredor sul
            m.Floors.Add(new FloorRect(40, 10, 72, 32));     // Fosso dos Carniceiros
            m.Floors.Add(new FloorRect(67, 61, 87, 69));     // corredor leste
            m.Floors.Add(new FloorRect(86, 46, 104, 84));    // Capela das Vozes
            m.Floors.Add(new FloorRect(103, 61, 113, 69));   // corredor do trono
            m.Floors.Add(new FloorRect(112, 50, 126, 80));   // Salão do Trono
            void G(MonsterDefinition d, float x, float z, float r, int n) => m.Spawns.Add(new SpawnGroup { Monster = d, X = x, Z = z, Radius = r, Count = n });
            G(MonsterCatalog.BoneWarden, 56, 65, 9, 7);
            G(MonsterCatalog.WanderingShroud, 56, 109, 10, 7);
            G(MonsterCatalog.BoneButcher, 56, 21, 10, 6);
            G(MonsterCatalog.OssuaryPriest, 95, 65, 8, 6);
            G(MonsterCatalog.OssuaryArchcount, 121, 65, 2, 1);
            // Pilares de ossos (obstáculos) nos cantos do Ossário, da Capela e do Salão do Trono
            foreach (var (x, z) in new (float, float)[] { (48, 52), (64, 52), (48, 78), (64, 78), (90, 50), (100, 50), (90, 80), (100, 80), (116, 54), (122, 54), (116, 76), (122, 76) })
                m.Obstacles.Add(new Obstacle(x, z, 1f));
            m.Portals.Add(new Portal { X = 11, Z = 65, TargetMap = EscarpId, TargetX = 134, TargetZ = 134, Label = "Escarpa da Geada Rubra" });
            // no fundo do Salão do Trono, fora do aggro do Arquiconde (map-frost-peak.md §3.1)
            m.Portals.Add(new Portal { X = 125, Z = 79, TargetMap = FrostPeakId, TargetX = 22, TargetZ = 75, Label = "Pico da Geada Eterna (nível 160+)" });
            return m;
        }

        /// <summary>Cume do Pico da Geada Eterna: o trono de gelo da Rainha, dentro do anel de rochas.</summary>
        public const float PeakX = 122f, PeakZ = 75f, PeakRingRadius = 14f, PeakRockRadius = 3.5f;

        /// <summary>
        /// Pico da Geada Eterna (nível 160-200; design/gdd/map-frost-peak.md): encosta aberta e gelada que sobe do oeste até o cume.
        /// Fendas fundas e agulhas de gelo como na Escarpa; no cume, um anel de 8 rochas com 8 passagens guarda a Rainha.
        /// Chega-se pelo portal do Salão do Trono das Catacumbas ou por /warp.
        /// </summary>
        public static MapDefinition FrostPeak()
        {
            var m = new MapDefinition { Id = FrostPeakId, Name = "Pico da Geada Eterna", Size = 150, SafeRadius = -1, RespawnX = 18, RespawnZ = 75,
                                        MinLevel = 160, WarpCost = 600_000, WarpCode = "PICO" };
            void G(MonsterDefinition d, float x, float z, float r, int n) => m.Spawns.Add(new SpawnGroup { Monster = d, X = x, Z = z, Radius = r, Count = n });
            G(MonsterCatalog.BlizzardHarpy, 42, 40, 9, 6);
            G(MonsterCatalog.BlizzardHarpy, 42, 110, 9, 6);
            G(MonsterCatalog.PeakBrute, 72, 28, 9, 5);
            G(MonsterCatalog.PeakBrute, 72, 122, 9, 5);
            G(MonsterCatalog.FrostHermit, 98, 46, 8, 6);
            G(MonsterCatalog.FrostHermit, 98, 104, 8, 6);
            G(MonsterCatalog.HibernalKnight, 130, 36, 8, 6);
            G(MonsterCatalog.HibernalKnight, 130, 114, 8, 6);
            G(MonsterCatalog.EternalFrostQueen, PeakX, PeakZ, 2, 1);
            // fendas fundas (grandes) e agulhas de gelo (pequenas), posições fixas; o cliente desenha as mesmas
            foreach (var (x, z, r) in new (float, float, float)[] { (58, 75, 6f), (30, 52, 4f), (30, 98, 4f), (86, 75, 5f), (86, 18, 4.5f), (86, 132, 4.5f) })
                m.Obstacles.Add(new Obstacle(x, z, r));
            foreach (var (x, z) in new (float, float)[] { (50, 62), (50, 88), (66, 50), (66, 100), (84, 36), (84, 114), (110, 28), (110, 122), (142, 22), (142, 128) })
                m.Obstacles.Add(new Obstacle(x, z, 1.2f));
            // anel do cume: 8 rochas a 22,5° + 45°·k, com as passagens no meio de cada par
            for (int k = 0; k < 8; k++)
            {
                double a = (22.5 + 45 * k) * Math.PI / 180;
                m.Obstacles.Add(new Obstacle(PeakX + PeakRingRadius * (float)Math.Cos(a), PeakZ + PeakRingRadius * (float)Math.Sin(a), PeakRockRadius));
            }
            m.Portals.Add(new Portal { X = 10, Z = 75, TargetMap = CatacombsId, TargetX = 119, TargetZ = 79, Label = "Catacumbas de Ossário" });
            // atrás do cume, fora do aggro da Rainha (map-salt-dunes.md §3.1)
            m.Portals.Add(new Portal { X = 143, Z = 75, TargetMap = SaltDunesId, TargetX = 22, TargetZ = 80, Label = "Dunas de Sal Rubro (nível 200+)" });
            return m;
        }

        /// <summary>Templo de Sal das Dunas: quadrado de muralhas com uma passagem no meio de cada lado; o Tirano no centro.</summary>
        public const float TempleX = 132f, TempleZ = 80f, TempleHalf = 12f, TempleGap = 5f, TempleWall = 0.75f;

        /// <summary>
        /// Dunas de Sal Rubro (nível 200-250; design/gdd/map-salt-dunes.md): deserto aberto de areia avermelhada e crostas de sal, com
        /// poços de sal (obstáculos grandes) e colunas de sal (pequenos). No leste, as ruínas do Templo de Sal (quatro muralhas com uma
        /// passagem em cada lado) guardam o Tirano. Chega-se pelo portal atrás do cume do Pico ou por /warp.
        /// </summary>
        public static MapDefinition SaltDunes()
        {
            var m = new MapDefinition { Id = SaltDunesId, Name = "Dunas de Sal Rubro", Size = 160, SafeRadius = -1, RespawnX = 18, RespawnZ = 80,
                                        MinLevel = 200, WarpCost = 900_000, WarpCode = "DUNAS" };
            void G(MonsterDefinition d, float x, float z, float r, int n) => m.Spawns.Add(new SpawnGroup { Monster = d, X = x, Z = z, Radius = r, Count = n });
            G(MonsterCatalog.SaltScorpion, 44, 40, 10, 6);
            G(MonsterCatalog.SaltScorpion, 44, 120, 10, 6);
            G(MonsterCatalog.SaltGiant, 76, 26, 9, 5);
            G(MonsterCatalog.SaltGiant, 76, 134, 9, 5);
            G(MonsterCatalog.ParchedNomad, 100, 50, 9, 6);
            G(MonsterCatalog.ParchedNomad, 100, 110, 9, 6);
            G(MonsterCatalog.SandSeer, 140, 40, 8, 6);
            G(MonsterCatalog.SandSeer, 140, 120, 8, 6);
            G(MonsterCatalog.CrimsonSaltTyrant, TempleX, TempleZ, 2, 1);
            // poços de sal (grandes) e colunas de sal (pequenas), posições fixas; o cliente desenha as mesmas
            foreach (var (x, z, r) in new (float, float, float)[] { (60, 80, 6f), (34, 56, 4f), (34, 104, 4f), (90, 80, 5f), (110, 18, 4.5f), (110, 142, 4.5f) })
                m.Obstacles.Add(new Obstacle(x, z, r));
            foreach (var (x, z) in new (float, float)[] { (52, 64), (52, 96), (70, 52), (70, 108), (88, 36), (88, 124), (118, 30), (118, 130), (150, 22), (150, 138), (112, 70), (112, 90) })
                m.Obstacles.Add(new Obstacle(x, z, 1.2f));
            // Templo de Sal: cada lado em dois trechos, com a passagem de TempleGap no meio
            float seg = (2 * TempleHalf - TempleGap) / 2f, off = TempleHalf - seg / 2f;
            foreach (var s in new[] { -1f, 1f })
            {
                m.Boxes.Add(new ObstacleBox(TempleX - off, TempleZ + s * TempleHalf, seg / 2f, TempleWall, 0));   // sul e norte
                m.Boxes.Add(new ObstacleBox(TempleX + off, TempleZ + s * TempleHalf, seg / 2f, TempleWall, 0));
                m.Boxes.Add(new ObstacleBox(TempleX + s * TempleHalf, TempleZ - off, TempleWall, seg / 2f, 0));   // oeste e leste
                m.Boxes.Add(new ObstacleBox(TempleX + s * TempleHalf, TempleZ + off, TempleWall, seg / 2f, 0));
            }
            m.Portals.Add(new Portal { X = 10, Z = 80, TargetMap = FrostPeakId, TargetX = 138, TargetZ = 75, Label = "Pico da Geada Eterna" });
            // atrás do templo, fora do aggro do Tirano (map-gloom-marsh.md §3.1)
            m.Portals.Add(new Portal { X = 152, Z = 80, TargetMap = GloomMarshId, TargetX = 22, TargetZ = 85, Label = "Pântano Lúgubre (nível 250+)" });
            return m;
        }

        /// <summary>Ilha do Afogador no Pântano Lúgubre: anel de poças fundas com duas passagens (oeste e norte).</summary>
        public const float IsleX = 145f, IsleZ = 85f, IsleRingRadius = 15f, IslePoolRadius = 4.5f;
        /// <summary>Ângulos (graus) do anel da ilha sem poça: as duas passagens de terra firme.</summary>
        public static readonly int[] IslePassages = { 90, 180 };

        /// <summary>
        /// Pântano Lúgubre (nível 250-300; design/gdd/map-gloom-marsh.md): brejo escuro e aberto, cheio de poças fundas, com névoa
        /// fria e luzes-fátuas. No leste, a ilha do Afogador Ancestral, cercada por um anel de poças com só duas passagens (oeste e
        /// norte). Chega-se pelo portal atrás do Templo de Sal das Dunas ou por /warp.
        /// </summary>
        public static MapDefinition GloomMarsh()
        {
            var m = new MapDefinition { Id = GloomMarshId, Name = "Pântano Lúgubre", Size = 170, SafeRadius = -1, RespawnX = 18, RespawnZ = 85,
                                        MinLevel = 250, WarpCost = 1_400_000, WarpCode = "LUGUBRE" };
            void G(MonsterDefinition d, float x, float z, float r, int n) => m.Spawns.Add(new SpawnGroup { Monster = d, X = x, Z = z, Radius = r, Count = n });
            G(MonsterCatalog.GloomLeech, 44, 45, 9, 6);
            G(MonsterCatalog.GloomLeech, 44, 125, 9, 6);
            G(MonsterCatalog.MireOgre, 78, 30, 9, 5);
            G(MonsterCatalog.MireOgre, 78, 140, 9, 5);
            G(MonsterCatalog.Lamenter, 104, 58, 9, 6);
            G(MonsterCatalog.Lamenter, 104, 112, 9, 6);
            G(MonsterCatalog.DrownedWarden, 140, 40, 8, 6);
            G(MonsterCatalog.DrownedWarden, 140, 130, 8, 6);
            G(MonsterCatalog.AncientDrowner, IsleX, IsleZ, 2, 1);
            // poças fundas do brejo (posições fixas; o cliente desenha as mesmas)
            foreach (var (x, z, r) in new (float, float, float)[] { (60, 85, 6f), (34, 62, 4.5f), (34, 108, 4.5f), (88, 85, 6.5f), (62, 20, 4f), (62, 150, 4f), (118, 25, 5f), (118, 145, 5f), (90, 60, 4f), (90, 110, 4f) })
                m.Obstacles.Add(new Obstacle(x, z, r));
            // anel da ilha: uma poça a cada 30°, menos nas passagens
            for (int k = 0; k < 12; k++)
            {
                if (Array.IndexOf(IslePassages, k * 30) >= 0) continue;
                double a = k * 30 * Math.PI / 180;
                m.Obstacles.Add(new Obstacle(IsleX + IsleRingRadius * (float)Math.Cos(a), IsleZ + IsleRingRadius * (float)Math.Sin(a), IslePoolRadius));
            }
            m.Portals.Add(new Portal { X = 10, Z = 85, TargetMap = SaltDunesId, TargetX = 150, TargetZ = 86, Label = "Dunas de Sal Rubro" });
            // no nordeste, longe da ilha (map-broken-citadel.md §3.1)
            m.Portals.Add(new Portal { X = 152, Z = 155, TargetMap = BrokenCitadelId, TargetX = 20, TargetZ = 85, Label = "Cidadela Partida (nível 300+)" });
            return m;
        }

        /// <summary>
        /// Cidadela Partida (nível 300-400; design/gdd/map-broken-citadel.md): a última fortaleza do roteiro, em ruínas; masmorra de
        /// salões e corredores como as Catacumbas (só se anda nos retângulos de chão). Do pátio de chegada, a Praça Partida abre para a
        /// Muralha Norte, o Quartel Sul e o Salão dos Juízes; dali, o Santuário e o Trono do Rei Partido. Portal no Pântano Lúgubre ou /warp.
        /// </summary>
        public static MapDefinition BrokenCitadel()
        {
            var m = new MapDefinition { Id = BrokenCitadelId, Name = "Cidadela Partida", Size = 180, SafeRadius = -1, RespawnX = 18, RespawnZ = 85,
                                        MinLevel = 300, WarpCost = 2_000_000, WarpCode = "CIDADELA" };
            m.Floors.Add(new FloorRect(8, 75, 30, 95));       // pátio de chegada
            m.Floors.Add(new FloorRect(29, 81, 49, 89));      // ponte oeste
            m.Floors.Add(new FloorRect(48, 62, 80, 108));     // Praça Partida
            m.Floors.Add(new FloorRect(60, 107, 68, 125));    // corredor norte
            m.Floors.Add(new FloorRect(46, 124, 82, 150));    // Muralha Norte
            m.Floors.Add(new FloorRect(60, 45, 68, 63));      // corredor sul
            m.Floors.Add(new FloorRect(46, 20, 82, 46));      // Quartel Sul
            m.Floors.Add(new FloorRect(79, 81, 101, 89));     // corredor leste
            m.Floors.Add(new FloorRect(100, 60, 126, 110));   // Salão dos Juízes
            m.Floors.Add(new FloorRect(125, 81, 137, 89));    // corredor do santuário
            m.Floors.Add(new FloorRect(136, 58, 156, 112));   // Santuário da Ruptura
            m.Floors.Add(new FloorRect(155, 81, 163, 89));    // corredor do trono
            m.Floors.Add(new FloorRect(162, 70, 176, 100));   // Trono do Rei Partido
            void G(MonsterDefinition d, float x, float z, float r, int n) => m.Spawns.Add(new SpawnGroup { Monster = d, X = x, Z = z, Radius = r, Count = n });
            G(MonsterCatalog.BrokenSentinel, 64, 85, 10, 7);
            G(MonsterCatalog.BlackEmberHound, 64, 137, 10, 7);
            G(MonsterCatalog.CrackedColossus, 64, 33, 10, 6);
            G(MonsterCatalog.FacelessJudge, 113, 85, 9, 6);
            G(MonsterCatalog.RuptureHerald, 146, 85, 8, 6);
            G(MonsterCatalog.BrokenKing, 170, 85, 2, 1);
            // colunas partidas (obstáculos) nos cantos da Praça, dos Juízes, do Santuário e do Trono
            foreach (var (x, z) in new (float, float)[] { (52, 66), (76, 66), (52, 104), (76, 104), (104, 64), (122, 64), (104, 106), (122, 106),
                                                         (140, 62), (152, 62), (140, 108), (152, 108), (166, 74), (172, 74), (166, 96), (172, 96) })
                m.Obstacles.Add(new Obstacle(x, z, 1.2f));
            m.Portals.Add(new Portal { X = 11, Z = 85, TargetMap = GloomMarshId, TargetX = 146, TargetZ = 152, Label = "Pântano Lúgubre" });
            return m;
        }

        /// <summary>Pira da Vigília: o centro do Santuário, que os monstros do evento atacam.</summary>
        public const float PyreX = 40f, PyreZ = 40f, PyreRadius = 2.5f;
        /// <summary>Portões do Santuário (norte, leste e sul), de onde saem as ondas. A chegada dos heróis é no oeste.</summary>
        public static readonly (float x, float z)[] VigilGates = { (40, 72), (72, 40), (40, 8) };

        /// <summary>Centro do fosso da Arena e raio de partida do crepúsculo (o círculo que fecha).</summary>
        public const float ArenaX = 38f, ArenaZ = 32f, ArenaStartRadius = 20f;
        /// <summary>Arquibancada (área segura, oeste): onde se chega, onde se espera entre rodadas e onde desperta quem cai.</summary>
        public const float StandsX = 8f, StandsZ = 32f, StandsRadius = 5f;
        /// <summary>Colunas de pedra no fosso (cobertura para quebrar a linha de visão).</summary>
        public static readonly (float x, float z)[] ArenaPillars = { (31, 39), (45, 39), (31, 25), (45, 25), (38, 32) };

        /// <summary>
        /// Arena do Crepúsculo (evento PvP por rodadas, nível 100+; design/gdd/event-arena.md): fosso redondo de areia escura com cinco
        /// colunas, arquibancada segura no oeste. Só abre na hora do evento (/warp ARENA, sem custo); o portal da arquibancada volta ao Vale.
        /// </summary>
        public static MapDefinition TwilightArena()
        {
            var m = new MapDefinition { Id = ArenaId, Name = "Arena do Crepúsculo", Size = 64, SafeX = StandsX, SafeZ = StandsZ, SafeRadius = StandsRadius,
                                        RespawnX = StandsX + 1, RespawnZ = StandsZ, MinLevel = 100, WarpCost = 0, WarpCode = "ARENA", EventOnly = true };
            foreach (var (x, z) in ArenaPillars) m.Obstacles.Add(new Obstacle(x, z, 1.3f));
            m.Portals.Add(new Portal { X = 4, Z = StandsZ + 3.5f, TargetMap = ValeId, TargetX = ValeCenter - 4, TargetZ = ValeCenter - 9, Label = "Vale de Brasalume" });
            return m;
        }

        /// <summary>
        /// Santuário da Vigília (evento Vigília da Chama, nível 150+; design/gdd/event-vigil.md): pátio redondo de pedra queimada com a
        /// Pira no centro e três portões. Só abre na hora do evento (/warp VIGILIA, sem custo); o portal do oeste volta ao Vale.
        /// </summary>
        public static MapDefinition VigilSanctum()
        {
            var m = new MapDefinition { Id = VigilId, Name = "Santuário da Vigília", Size = 80, SafeRadius = -1, RespawnX = 14, RespawnZ = 40,
                                        MinLevel = 150, WarpCost = 0, WarpCode = "VIGILIA", EventOnly = true };
            m.Obstacles.Add(new Obstacle(PyreX, PyreZ, PyreRadius));
            foreach (var (x, z) in new (float, float)[] { (28, 28), (52, 28), (28, 52), (52, 52) })
                m.Obstacles.Add(new Obstacle(x, z, 1f));   // braseiros
            m.Portals.Add(new Portal { X = 6, Z = 40, TargetMap = ValeId, TargetX = ValeCenter + 4, TargetZ = ValeCenter - 9, Label = "Vale de Brasalume" });
            return m;
        }

        /// <summary>
        /// Fortaleza de Cinzarrubra (castle-siege.md §3.3), em cinza (greybox): três muralhas quadradas, uma dentro da outra, com o
        /// vão do portão no lado sul de cada uma; a Torre do Selo no centro. O mapa 5 é a Fortaleza comum (portões abertos, volta ao Vale
        /// pelo portal do sul); o 105 é o de batalha (<see cref="ArtMapId"/> = 5, sem portal: a saída é pelo Realm). Sem /warp.
        /// </summary>
        public static MapDefinition Fortress(int id)
        {
            const float C = FortressLayout.Center;
            var m = new MapDefinition { Id = id, Name = "Fortaleza de Cinzarrubra", Size = FortressLayout.Size, SafeRadius = -1,
                                        RespawnX = FortressLayout.ArrivalX, RespawnZ = FortressLayout.ArrivalZ };
            if (id == FortressBattleId) m.ArtMapId = FortressId;
            float t = FortressLayout.WallHalfThickness, g = FortressLayout.GateHalfWidth;
            foreach (var h in FortressLayout.WallHalf)
            {
                m.Boxes.Add(new ObstacleBox(C, C + h, h + t, t, 0));            // norte
                m.Boxes.Add(new ObstacleBox(C - h, C, t, h + t, 0));            // oeste
                m.Boxes.Add(new ObstacleBox(C + h, C, t, h + t, 0));            // leste
                float half = (h + t - g) / 2f;                                   // sul: dois trechos, com o vão do portão no meio
                m.Boxes.Add(new ObstacleBox(C - g - half, C - h, half, t, 0));
                m.Boxes.Add(new ObstacleBox(C + g + half, C - h, half, t, 0));
            }
            if (id == FortressId)
                m.Portals.Add(new Portal { X = C, Z = FortressLayout.ExitPortalZ, TargetMap = ValeId, TargetX = FortressLayout.ValePortalX + 4, TargetZ = FortressLayout.ValePortalZ,
                                           Label = "Vale de Brasalume" });
            return m;
        }

        /// <summary>Catálogo compartilhado (somente leitura) para o cliente desenhar e consultar.</summary>
        public static MapDefinition Get(int id) => (_all ??= CreateAll()).TryGetValue(id, out var m) ? m : (_all[ValeId]);
        public static IEnumerable<MapDefinition> AllMaps => (_all ??= CreateAll()).Values;
    }
}
