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
        /// <summary>Esticar no x local (muros retos); 0 = sem esticar.</summary>
        public float Stretch;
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
        /// Capital de Brasalume v5 (mundo aberto): cidade murada quadrada de 200 m de lado no meio de um Vale de 720 m. Praça da
        /// Fonte com 48 m de diâmetro no centro, quatro avenidas de 10 m até os portões fortificados, uma rua em quadrado ligando os
        /// bairros e a rua larga junto à muralha. O Castelo de Brasalume fecha a avenida norte; o Templo do Lume fica no noroeste, o
        /// Grande Mercado no nordeste, o Salão das Guildas no sudeste e o bairro dos ofícios (taverna, forja, estábulo) no sudoeste.
        /// Em volta, quarteirões de casas com quintais. Fora da muralha, o Bosque Cinzento com clareiras e o Rio Cinzento (três pontes).
        /// </summary>
        public const float WallScale = 1.4f;
        /// <summary>Raio da praça calçada em volta da fonte (piso de lajes Praca4 esticado: o modelo tem 15 m de raio).</summary>
        public const float PlazaRadius = 24f;
        /// <summary>Escala da Fonte da Brasa na praça e raio da bacia (obstáculo).</summary>
        public const float FountainScale = 1.6f, FountainRadius = 4.0f * FountainScale;
        /// <summary>Rua em quadrado que liga os bairros (distância do centro ao eixo) e começo da rua junto à muralha.</summary>
        public const float RingRoadRadius = 50f, LaneRadius = 88f;
        /// <summary>Meia largura das quatro avenidas (do centro aos portões) e da rua em quadrado.</summary>
        public const float AvenueHalfWidth = 5f, RingHalfWidth = 3.5f;
        /// <summary>Centro do Vale (o mapa tem 720 m).</summary>
        public const float ValeCenter = 360f, ValeSize = 2 * ValeCenter;
        /// <summary>Metade do lado da muralha quadrada da cidade.</summary>
        public const float TownWallRadius = 100f;
        /// <summary>Torres do portão (Portao4 em escala 1,4): centro a 8,26 m do eixo, meia largura 3,78 m e meia profundidade 4,48 m.</summary>
        public const float GateTowerOffset = 5.9f * WallScale, GateTowerHalfW = 2.7f * WallScale, GateTowerHalfD = 3.2f * WallScale;
        /// <summary>Castelo de Brasalume: pátio murado no fim da avenida norte (eixos das muralhas, relativos ao centro da cidade).</summary>
        public const float CastleHalfX = 32f, CastleSouthZ = 58f, CastleNorthZ = 86f;
        /// <summary>Rio Cinzento: corre de norte a sul a leste da cidade (eixo médio em x, relativo ao centro) e meia largura da água.</summary>
        public const float RiverOffsetX = 175f, RiverHalfWidthV = 8f;
        /// <summary>Portais do leste (Pântano e Cripta), do outro lado do rio.</summary>
        public const float ValeEastPortalX = ValeCenter + 232f;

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
            bool castle = Id == ValeId && z - SafeZ > CastleSouthZ && dx < CastleHalfX;   // a avenida norte termina no portão do castelo
            if ((dx < AvenueHalfWidth + pad && !castle) || dz < AvenueHalfWidth + pad) return true;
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
            if (RiverX0 > 0 && InRiver(x, z, -0.6f) && !OnBridge(x, z)) return true;   // água funda do rio, fora das pontes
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
            // v5 (kezor_capital5.py): torreão do Castelo de Brasalume (corpo, escadaria da porta e as torres de trás) e o Templo do Lume
            "Castelo5" => new[] { (0f, 0f, 13f, 7f), (0f, 8.5f, 4f, 1.5f), (-12.5f, -5f, 3.2f, 3.2f), (12.5f, -5f, 3.2f, 3.2f), (-5.2f, 9.6f, 0.55f, 0.55f), (5.2f, 9.6f, 0.55f, 0.55f) },
            "Templo5" => new[] { (0f, -1.5f, 8f, 11f), (0f, 10.4f, 6.5f, 0.9f), (-5.6f, 11.7f, 0.5f, 0.5f), (5.6f, 11.7f, 0.5f, 0.5f) },   // corpo, colunata do pórtico e os braseiros (a escadaria é andável)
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

        /// <summary>
        /// Brasalume v6 (<see cref="CityLayout"/>): muralha de fora com os portões sul, leste e oeste, os muros de arrimo dos três
        /// terraços, a Fonte no meio da praça, os prédios dos serviços de frente para ela, o Farol da Brasa e o Salão das Guildas
        /// no alto. Os muros e os prédios viram colisão; as escadarias são os vãos dos muros de arrimo.
        /// </summary>
        private void AddCity()
        {
            float C = SafeX, Z = SafeZ;
            foreach (var b in CityLayout.WallBoxes(C, Z)) Boxes.Add(b);
            Obstacles.Add(new Obstacle(C, Z, FountainRadius));   // Fonte da Brasa (ponto de renascer ao sul dela)
            Obstacles.Add(new Obstacle(VaultChestX, VaultChestZ, 0.7f));   // baú da Ilsa (o cliente desenha em BuildVaultChest)
            Obstacles.Add(new Obstacle(CraftBenchX, CraftBenchZ, CraftBenchRadius));   // bancada da Mestra Oriel (BuildCraftBench)

            // ---- terraço do meio: os serviços de frente para a Praça da Fonte
            House("Loja4", C + 30f, Z, -1f, 0f, 1.4f, 1);                // loja da Tália (as barracas na frente são o sinal)
            House("Ferraria4", C - 30f, Z + 4f, 1f, 0f, 1.4f);            // forja do Bram (chaminé acesa)
            House("Casa4B", C + 30f, Z + 15f, -1f, 0f, 1.4f, 2);          // casa de câmbio, com a balança no telhado
            House("Casa4C", C + 30f, Z - 15f, -1f, 0f, 1.3f);             // depósito do mercado
            House("Taverna4", C - 44f, Z - 12f, 1f, 0f, 1.3f);            // Taverna do Lume Velho
            House("Casa4A", C - 46f, Z + 13f, 1f, 0f, 1.2f, 1);
            House("Casa4D", C + 48f, Z + 2f, -1f, 0f, 1.1f);
            foreach (var t in new[] { -9f, 9f }) PropAt("Barraca4R", C + 21f, Z + t, -90f, 1.1f);
            for (int k = 0; k < 4; k++)
            {
                double a = (45 + k * 90) * Math.PI / 180;
                float ux = (float)Math.Cos(a), uz = (float)Math.Sin(a);
                PropAt("Estandarte4", C + ux * (CityLayout.PlazaRadius + 1.5f), Z + uz * (CityLayout.PlazaRadius + 1.5f), YawTo(-ux, -uz), 1.2f, 0.4f);
                PropAt("Banco4", C + ux * 11.5f, Z + uz * 11.5f, YawTo(-ux, -uz));
            }

            // ---- terraço do Farol: o Farol da Brasa, o Salão das Guildas, o santuário e o mirante
            Boxes.Add(new ObstacleBox(C, Z + CityLayout.BeaconZ, CityLayout.BeaconHalf, CityLayout.BeaconHalf, 0f));
            House("Guilda4", C - 20f, Z + 40f, 0f, -1f, 1.1f);
            House("Capela4", C + 21f, Z + 44f, 0f, -1f, 0.9f);
            PropAt("Braseiro4", C + CityLayout.LookoutX - 4f, Z + CityLayout.Edge23 + 2.2f, 0f, 1f, 0.6f);
            PropAt("Braseiro4", C + CityLayout.LookoutX + 4f, Z + CityLayout.Edge23 + 2.2f, 0f, 1f, 0.6f);

            // ---- terraço de baixo: a rua do portão sul até a escadaria, a rua dos portões leste e oeste, estábulo e oficinas
            House("Estabulo4", C - 40f, Z - 50f, 0f, 1f, 1.3f);
            House("Casa4A", C - 40f, Z - 30f, 0f, -1f, 1.3f, 2);
            House("Casa4C", C + 40f, Z - 50f, 0f, 1f, 1.3f, 1);
            House("Casa4D", C + 40f, Z - 30f, 0f, -1f, 1.2f);
            House("Casa4B", C - 22f, Z - 50f, 0f, 1f, 1.2f);
            House("Casa4B", C + 22f, Z - 50f, 0f, 1f, 1.2f, 1);
            House("Casa4A", C - 22f, Z - 29f, 0f, -1f, 1.2f);
            House("Casa4C", C + 22f, Z - 29f, 0f, -1f, 1.2f, 2);
            foreach (var (tx, tz) in CityLayout.Towers)
            {   // torres de canto (o cliente desenha o Torre4 de cada uma)
                Towers.Add(new TownProp { Kind = "Torre4", X = C + tx, Z = Z + tz, Yaw = 0f, Scale = CityLayout.TowerScale, R = CityLayout.TowerRadius });
                Obstacles.Add(new Obstacle(C + tx, Z + tz, CityLayout.TowerRadius));
            }
            foreach (var (gx, gz, ox, oz) in CityLayout.Gates)
                foreach (var s in new[] { -1f, 1f })
                {   // braseiros por dentro de cada portão, na beira da rua
                    float tx = -oz, tz = ox;
                    PropAt("Braseiro4", C + gx - ox * 4f + tx * s * 3.4f, Z + gz - oz * 4f + tz * s * 3.4f, 0f, 1f, 0.6f);
                }
        }

        /// <summary>
        /// Vale de Brasalume (mundo aberto, 720 m): Brasalume, a capital em terraços, no centro (área segura) e o Bosque Cinzento em volta, com
        /// monstros mais fortes quanto mais longe; a leste corre o Rio Cinzento, cruzado por três pontes, e do outro lado ficam os
        /// portais do Pântano e da Cripta. Layout original.
        /// </summary>
        public static MapDefinition Brasalume()
        {
            const float C = ValeCenter;
            var m = new MapDefinition { Id = ValeId, Name = "Vale de Brasalume", Size = ValeSize, SafeX = C, SafeZ = C, SafeRadius = 84f, RespawnX = C, RespawnZ = C - 10f };
            m.AddCity();
            m.AddRiver();
            void G(MonsterDefinition d, float x, float z, float r, int n) => m.Spawns.Add(new SpawnGroup { Monster = d, X = C + x, Z = C + z, Radius = r, Count = n });
            // Campo em volta da cidade. Fora do portão sul, o mais perto da Fonte, ficam os Lodos, que não atacam; os Lobos (nível 8;
            // o grupo mata um herói de nível 1) ficam ao norte, atrás do morro do Farol (ValeFirstContactTests).
            G(MonsterCatalog.MossSlime, 0, -150, 10, 8);
            G(MonsterCatalog.MossSlime, 62, -140, 9, 6);
            G(MonsterCatalog.MossSlime, -62, -138, 9, 6);
            G(MonsterCatalog.MossSlime, 140, -40, 9, 6);
            G(MonsterCatalog.MossSlime, -140, -40, 9, 6);
            G(MonsterCatalog.AshWolf, 0, 152, 10, 6);
            G(MonsterCatalog.AshWolf, 112, 124, 9, 5);
            G(MonsterCatalog.AshWolf, -112, 130, 9, 5);
            G(MonsterCatalog.AshWolf, 140, 52, 9, 5);
            // Fundo do bosque
            G(MonsterCatalog.Weaver, -175, 178, 11, 7);
            G(MonsterCatalog.Weaver, -212, -64, 11, 7);
            G(MonsterCatalog.Weaver, 70, 230, 11, 6);
            G(MonsterCatalog.Wanderer, -182, -186, 11, 7);
            G(MonsterCatalog.Wanderer, 60, -232, 11, 6);
            G(MonsterCatalog.Wanderer, -240, 60, 11, 6);
            // Além do rio: as terras perigosas do leste
            G(MonsterCatalog.Wanderer, 250, -150, 11, 7);
            G(MonsterCatalog.Weaver, 250, 140, 11, 7);
            G(MonsterCatalog.BasaltGolem, 285, -275, 9, 4);
            G(MonsterCatalog.BasaltGolem, 285, 275, 9, 4);
            G(MonsterCatalog.BasaltGolem, -275, 275, 9, 4);
            G(MonsterCatalog.BasaltGolem, -275, -275, 9, 4);

            // NPCs: os serviços em volta da Praça da Fonte, a Guilda e o cerco no terraço do Farol, sentinelas nos portões
            m.Npc(1, "Mercadora Tália", "shop", C + 22.2f, C);                                                    // na frente da loja
            m.Npc(2, "Ferreiro Bram", "forge", C - 23f, C + 4f);                                                 // na porta da forja
            m.Npc(15, "Mestra Oriel, dos Ofícios", "craft", C + CraftMasterDX, C + CraftMasterDZ,
                  "Materiais viram armas na minha bancada, e heróis viram mestres no meu livro de ofícios.");
            m.Npc(4, "Ilsa, a Guardiã", "vault", C + (float)Math.Cos(293 * Math.PI / 180) * 12.8f, C + (float)Math.Sin(293 * Math.PI / 180) * 12.8f);
            m.Npc(5, "Hadrik, o Arauto das Guildas", "guild", C - 20f, C + 30.5f);                               // na escada do Salão das Guildas
            m.Npc(14, "Capitão Varek, da Fortaleza", "siege", C + 9f, C + 30f);                                   // ao pé do Farol (castle-siege.md §3.1)
            m.Npc(3, "Sentinela Orvo", "guard", C + 6f, C + CityLayout.SouthZ + 5f, "Lá fora ficam os lodos, bons para começar. E as cinzas rondam este portão: fique atento aos avisos de invasão!");
            m.Npc(7, "Sentinela Caio", "guard", C + CityLayout.HalfX - 6f, C + CityLayout.SideGateZ + 6f, "Siga a estrada do leste até a grande ponte: do outro lado do rio ficam os portais do pântano e da cripta.");
            m.Npc(8, "Sentinela Mírian", "guard", C - CityLayout.HalfX + 6f, C + CityLayout.SideGateZ + 6f, "Pela estrada do oeste se chega à Fortaleza. Vá em grupo.");
            m.Npc(9, "Irmã Vesna", "deco", C + 21f, C + 34.5f, "A brasa do Farol nunca se apaga. De qualquer canto do Vale, ela mostra o caminho de casa.");
            m.Npc(10, "Cavalariço Doran", "deco", C - 40f, C - 43.5f, "Lagartos de basalto aguentam qualquer estrada. A Tália vende os filhotes.");
            m.Npc(25, "Taberneira Rosa", "deco", C - 33.5f, C - 12f, "Cerveja de cevada escura e ensopado de cervo. Quem volta do bosque sempre tem fome.");
            m.Npc(34, "Cartógrafo Belmiro", "deco", C + CityLayout.LookoutX, C + CityLayout.LookoutZ + 1f, "Daqui do mirante se vê o portão por onde você entrou. E, se olhar bem, a fumaça das tecelãs.");

            // Portais: Pântano e Cripta do outro lado do rio, no fim da estrada do leste; a Fortaleza na estrada do oeste
            m.Portals.Add(new Portal { X = ValeEastPortalX, Z = C - 14, TargetMap = SwampId, TargetX = 20, TargetZ = 70, Label = "Pântano de Turfa Negra (nível 20+)" });
            m.Portals.Add(new Portal { X = ValeEastPortalX, Z = C + 14, TargetMap = CryptId, TargetX = 20, TargetZ = 60, Label = "Cripta de Vidro Negro (nível 45+)" });
            m.Portals.Add(new Portal { X = FortressLayout.ValePortalX, Z = FortressLayout.ValePortalZ, TargetMap = FortressId,
                                       TargetX = FortressLayout.ArrivalX, TargetZ = FortressLayout.ArrivalZ, Label = "Fortaleza de Cinzarrubra" });
            m.WarpCode = "VALE";
            m.LayoutVersion = 7;   // v7: Brasalume em terraços; quem saiu no Vale numa planta antiga volta à Fonte
            return m;
        }

        /// <summary>Centro x da estrada norte-sul fora da cidade em cada z (a mesma ondulação que o cliente desenha).</summary>
        public float RoadCenterX(float z) => SafeX + (float)Math.Sin(z * 0.11f) * 1.5f;
        /// <summary>Centro z da estrada leste-oeste fora da cidade em cada x (no Vale ela dobra para os portões leste e oeste).</summary>
        public float RoadCenterZ(float x) => SafeZ + (float)Math.Sin(x * 0.09f) * 1.5f + (Id == ValeId ? CityLayout.SideGateZ * (1f - Smooth01(80f, 150f, Math.Abs(x - SafeX))) : 0f);

        /// <summary>True se a estrada norte-sul passa em z: no Vale ela vem do sul até o portão e recomeça atrás do morro do Farol.</summary>
        public bool NorthSouthRoadAt(float z) => Id != ValeId || z - SafeZ < CityLayout.SouthZ || z - SafeZ > CityLayout.NorthZ + 62f;

        private static float Smooth01(float e0, float e1, float x) { float t = Math.Max(0f, Math.Min(1f, (x - e0) / (e1 - e0))); return t * t * (3f - 2f * t); }

        /// <summary>Rio do mapa (0 = sem rio): eixo médio em x; o eixo serpenteia com z.</summary>
        public float RiverX0, RiverHalfWidth;
        /// <summary>Tabuleiros das pontes (andáveis por cima do rio).</summary>
        public readonly List<FloorRect> Bridges = new List<FloorRect>();
        /// <summary>Centro das pontes (o cliente desenha a Ponte5 ali, com o comprimento no eixo x).</summary>
        public readonly List<(float X, float Z)> BridgeCenters = new List<(float, float)>();
        /// <summary>Meio comprimento (x) e meia largura (z) do tabuleiro da ponte.</summary>
        public const float BridgeHalfLength = 12f, BridgeHalfWidth = 3.4f;

        /// <summary>Eixo do rio (x) em cada z.</summary>
        public float RiverCenterX(float z) => RiverX0 + 9f * (float)Math.Sin(z * 0.011f + 0.7f) + 3.5f * (float)Math.Sin(z * 0.037f + 2.1f);

        /// <summary>True se o ponto está na água (sem contar as pontes).</summary>
        public bool InRiver(float x, float z, float margin = 0f) => RiverX0 > 0 && Math.Abs(x - RiverCenterX(z)) < RiverHalfWidth + margin;

        /// <summary>True se o ponto está no tabuleiro de uma ponte.</summary>
        public bool OnBridge(float x, float z)
        {
            foreach (var b in Bridges) if (b.Contains(x, z, 0f)) return true;
            return false;
        }

        /// <summary>Rio Cinzento: corre de norte a sul a leste da cidade; pontes na estrada do leste, no norte e no sul.</summary>
        private void AddRiver()
        {
            RiverX0 = SafeX + RiverOffsetX; RiverHalfWidth = RiverHalfWidthV;
            float roadX = RiverCenterX(SafeZ);
            foreach (var bz in new[] { RoadCenterZ(roadX), SafeZ + 178f, SafeZ - 186f })
            {
                float bx = RiverCenterX(bz);
                Bridges.Add(new FloorRect(bx - BridgeHalfLength, bz - BridgeHalfWidth, bx + BridgeHalfLength, bz + BridgeHalfWidth));
                BridgeCenters.Add((bx, bz));
                foreach (var s in new[] { -1f, 1f })   // parapeitos
                    Boxes.Add(new ObstacleBox(bx, bz + s * (BridgeHalfWidth + 0.3f), BridgeHalfLength - 0.4f, 0.3f, 0f));
            }
        }

        public const int ValeId = 1, SwampId = 2, CryptId = 3, EscarpId = 4, CatacombsId = 6, FrostPeakId = 7, SaltDunesId = 8, GloomMarshId = 9, BrokenCitadelId = 10, VigilId = 11, ArenaId = 12;
        /// <summary>Fortaleza de Cinzarrubra: a comum (5, uma por canal) e a de batalha (105, só no World 0 do cerco; ADR-0015).</summary>
        public const int FortressId = 5, FortressBattleId = 105;
        /// <summary>Posição da Mestra Oriel, dos Ofícios, no Vale (deslocamento a partir do centro da vila): no largo dos ofícios.</summary>
        public const float CraftMasterDX = -16f, CraftMasterDZ = -12f;
        /// <summary>Bancada de ofícios: 1,9 m atrás da Mestra, no sentido de fora da vila, para ela ficar entre a bancada e a rua.</summary>
        public static readonly float CraftBenchX = ValeCenter + CraftMasterDX * (1f + 1.9f / 20f), CraftBenchZ = ValeCenter + CraftMasterDZ * (1f + 1.9f / 20f);
        /// <summary>Raio de colisão da bancada (ela tem ~1,9 x 0,9 m).</summary>
        public const float CraftBenchRadius = 0.95f;
        /// <summary>Baú visível na praça do Vale, ao lado da Ilsa (polar 300°, 12,5 m do centro).</summary>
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
            m.Portals.Add(new Portal { X = 12, Z = 70, TargetMap = ValeId, TargetX = ValeEastPortalX - 7, TargetZ = ValeCenter - 14, Label = "Vale de Brasalume" });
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
            m.Portals.Add(new Portal { X = 13, Z = 60, TargetMap = ValeId, TargetX = ValeEastPortalX - 7, TargetZ = ValeCenter + 14, Label = "Vale de Brasalume" });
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
