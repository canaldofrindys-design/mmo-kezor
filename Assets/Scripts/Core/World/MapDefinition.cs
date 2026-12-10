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

        /// <summary>Muro de pedra reto (Muralha4 esticado no comprimento) de (x0, z0) a (x1, z1), com a frente para (fx, fz).</summary>
        private void WallRun(float x0, float z0, float x1, float z1, float fx, float fz, float scale = 1f, float seg = 8f)
        {
            float len = MathK.Dist(x0, z0, x1, z1);
            int n = Math.Max(1, (int)Math.Round(len / (seg * scale)));
            float each = len / n, yaw = YawTo(fx, fz);
            for (int i = 0; i < n; i++)
            {
                float t = (i + 0.5f) / n;
                float x = x0 + (x1 - x0) * t, z = z0 + (z1 - z0) * t;
                Props.Add(new TownProp { Kind = i % 3 == 1 ? "Muralha4Hera" : "Muralha4", X = x, Z = z, Yaw = yaw, Scale = scale, Stretch = each / (8f * scale) * 1.02f });
                Boxes.Add(new ObstacleBox(x, z, each / 2f, 1.3f * scale, yaw));
            }
        }

        /// <summary>Portão fortificado (Portao4) com as duas torres bloqueando e o vão livre no meio; frente para (fx, fz).</summary>
        private void GateAt(float x, float z, float fx, float fz, float scale)
        {
            float yaw = YawTo(fx, fz);
            Props.Add(new TownProp { Kind = "Portao4", X = x, Z = z, Yaw = yaw, Scale = scale });
            float tx = -fz, tz = fx;
            foreach (var s in new[] { -1f, 1f })
                Boxes.Add(new ObstacleBox(x + tx * s * 5.9f * scale, z + tz * s * 5.9f * scale, 2.7f * scale, 3.2f * scale, yaw));
        }

        private void AddTown()
        {
            HasWall = true;
            float W = TownWallRadius, C = SafeX;
            WallRadius = W; WallHalfThickness = 1.3f * WallScale;   // Muralha4 em escala 1,4: 3,6 m de espessura e ~11 m de altura
            GateHalfWidth = 2.8f * WallScale;                     // vão do Portao4: 9 m entre as torres
            (float, float) P(float dx, float dz) => (C + dx, SafeZ + dz);

            // ---- muralha: torres dos portões (retângulos), quatro torres em cada lado e as quatro de canto
            for (int g = 0; g < 4; g++)
            {
                float nx = g == 0 ? 1 : g == 2 ? -1 : 0, nz = g == 1 ? 1 : g == 3 ? -1 : 0;
                float tx = -nz, tz = nx;
                foreach (var s in new[] { -1f, 1f })
                {
                    float x = C + nx * W + tx * s * GateTowerOffset, z = C + nz * W + tz * s * GateTowerOffset;
                    Boxes.Add(new ObstacleBox(x, z, GateTowerHalfW, GateTowerHalfD, YawTo(nx, nz)));
                    foreach (var along in new[] { 34f, 68f })
                    {   // torres no lado de fora da muralha, para não fechar a rua de dentro
                        float mx = C + nx * (W + 1.7f) + tx * s * along, mz = C + nz * (W + 1.7f) + tz * s * along;
                        Towers.Add(new TownProp { Kind = "Torre4", X = mx, Z = mz, Yaw = YawTo(nx, nz), Scale = 0.82f * WallScale, R = 3.6f * WallScale });
                        Obstacles.Add(new Obstacle(mx, mz, 3.6f * WallScale));
                    }
                    // braseiros na boca do portão (por dentro) e postes ao longo da avenida
                    PropAt("Braseiro4", C + nx * (W - 7f) + tx * s * 4.2f, C + nz * (W - 7f) + tz * s * 4.2f, 0f, 1.2f, 0.6f);
                    for (float r = PlazaRadius + 6f; r < LaneRadius - 4f; r += 16f)
                        if (!(g == 1 && r > RingRoadRadius))   // a avenida norte termina no portão do castelo
                            PropAt("Poste4", C + nx * r + tx * s * (AvenueHalfWidth - 0.4f), C + nz * r + tz * s * (AvenueHalfWidth - 0.4f), YawTo(-tx * s, -tz * s), 1f, 0.3f);
                }
                float cx2 = g == 0 || g == 3 ? C + W : C - W, cz2 = g < 2 ? C + W : C - W;
                Towers.Add(new TownProp { Kind = "Torre4", X = cx2, Z = cz2, Yaw = YawTo(cx2 - C, cz2 - C), Scale = WallScale, R = 4.4f * WallScale });
                Obstacles.Add(new Obstacle(cx2, cz2, 4.4f * WallScale));
            }

            // ---- Praça da Fonte: fonte grande, canteiros, bancos, estátuas dos vigias, estandartes e postes em volta do piso
            Obstacles.Add(new Obstacle(SafeX, SafeZ, FountainRadius));   // Fonte da Brasa (ponto de renascer ao sul dela)
            foreach (var deg in new[] { 45f, 135f, 225f, 315f })
            {
                double a = deg * Math.PI / 180;
                float ux = (float)Math.Cos(a), uz = (float)Math.Sin(a);
                PropAt("Canteiro4", C + ux * 15.5f, C + uz * 15.5f, YawTo(-uz, ux), 1.3f, 0f);
                Boxes.Add(new ObstacleBox(C + ux * 15.5f, C + uz * 15.5f, 1.25f * 1.3f, 0.65f * 1.3f, YawTo(-uz, ux)));
                PropAt("Banco4", C + ux * 12.6f, C + uz * 12.6f, YawTo(-ux, -uz), 1f, 0f);
                PropAt("EstatuaVigia", C + ux * 20.5f, C + uz * 20.5f, YawTo(-ux, -uz), 1.15f, 1.2f);
                foreach (var s in new[] { -1f, 1f })
                {
                    double b = (deg + s * 22) * Math.PI / 180;
                    PropAt("Poste4", C + (float)Math.Cos(b) * 22.5f, C + (float)Math.Sin(b) * 22.5f, YawTo(-(float)Math.Cos(b), -(float)Math.Sin(b)), 1f, 0.3f);
                }
            }
            foreach (var deg in new[] { 78f, 102f, 258f, 282f })
            {
                double a = deg * Math.PI / 180;
                PropAt("Estandarte4", C + (float)Math.Cos(a) * 21.5f, C + (float)Math.Sin(a) * 21.5f, 0f, 1.2f, 0.4f);
            }
            Obstacles.Add(new Obstacle(VaultChestX, VaultChestZ, 0.7f));   // baú da Ilsa (o cliente desenha em BuildVaultChest)
            Obstacles.Add(new Obstacle(CraftBenchX, CraftBenchZ, CraftBenchRadius));   // bancada da Mestra Oriel (BuildCraftBench)

            // ---- Castelo de Brasalume (norte): pátio murado com torres nos cantos, portão no fim da avenida e o torreão no fundo
            {
                float hx = CastleHalfX, zs = CastleSouthZ, zn = CastleNorthZ, gateEnd = 5.9f + 2.7f;
                var (gx, gz) = P(0, zs);
                GateAt(gx, gz, 0f, -1f, 1f);
                foreach (var s in new[] { -1f, 1f })
                {
                    var (a0x, a0z) = P(s * gateEnd, zs); var (a1x, a1z) = P(s * hx, zs);
                    WallRun(a0x, a0z, a1x, a1z, 0f, -1f);                                       // frente (sul), dos dois lados do portão
                    var (b0x, b0z) = P(s * hx, zs); var (b1x, b1z) = P(s * hx, zn);
                    WallRun(b0x, b0z, b1x, b1z, s, 0f);                                         // laterais
                }
                { var (n0x, n0z) = P(-hx, zn); var (n1x, n1z) = P(hx, zn); WallRun(n0x, n0z, n1x, n1z, 0f, 1f); }   // fundo (norte)
                foreach (var (sx, sz) in new[] { (-1f, zs), (1f, zs), (-1f, zn), (1f, zn) })
                {
                    var (tx, tz) = P(sx * hx, sz);
                    PropAt("Torre4", tx, tz, YawTo(sx, sz > 70f ? 1f : -1f), 0.75f, 4.4f);
                }
                var (kx, kz) = P(0f, 76f);
                House("Castelo5", kx, kz, 0f, -1f);
                // pátio: braseiros, estandartes e o caminho calçado até o torreão
                Paved.Add(new FloorRect(C - hx + 1.5f, SafeZ + zs + 1.4f, C + hx - 1.5f, SafeZ + 68.5f));   // só o pátio na frente do torreão
                foreach (var s in new[] { -1f, 1f })
                {
                    var (bx, bz) = P(s * 9f, 63.5f); PropAt("BraseiroMuralha", bx, bz, 0f, 1.2f, 0.7f);
                    var (ex, ez) = P(s * 21f, 62f); PropAt("EstandarteMuralha", ex, ez, 180f, 1.3f, 0.5f);
                    var (ox, oz) = P(s * 25f, 74f); PropAt("Arvore2B", ox, oz, s * 60f, 1.1f, 0.6f);
                    var (wx, wz) = P(s * 26.5f, 64f); PropAt("SuporteArmas", wx, wz, s > 0 ? -90f : 90f, 1f, 0.4f);
                }
                // avenida norte: o largo do castelo entre a rua em quadrado e o portão, com estandartes de guarda
                foreach (var s in new[] { -1f, 1f })
                {
                    var (ex, ez) = P(s * 8.5f, 52.5f); PropAt("Estandarte4", ex, ez, 0f, 1.3f, 0.4f);
                }
            }

            // ---- quarteirões de fora (entre a rua em quadrado e a rua da muralha): uma fileira de frente para cada rua, quintais
            // no meio. No norte, as fileiras só começam depois das torres do castelo.
            string[] mix = { "Casa4A", "Casa4B", "Casa4D", "Casa4C", "Casa4B", "Casa4A", "Casa4D", "Casa4B", "Casa4C" };
            int k = 0;
            float inner = RingRoadRadius + RingHalfWidth + 0.3f;          // frente das casas da rua em quadrado (lado de fora)
            float lane = LaneRadius - 0.3f;                               // frente das casas da rua da muralha
            float ringIn = RingRoadRadius - RingHalfWidth - 0.3f;         // borda de dentro da rua em quadrado
            float av = AvenueHalfWidth + 0.5f;                            // começo das fileiras junto às avenidas
            for (int side = 0; side < 4; side++)
                foreach (var s in new[] { -1f, 1f })
                {
                    bool north = side == 1;
                    float ringStart = north ? CastleHalfX + 4.5f : av;
                    float laneStart = north ? CastleHalfX + 5f : GateTowerOffset + GateTowerHalfW + 0.8f;
                    float laneEnd = (side == 0 || side == 2) ? LaneRadius - 0.2f : inner - 0.5f;
                    Row(side, s * ringStart, s * (inner - 0.5f), inner, true, side == 0 && s > 0 ? new[] { "Loja4", "Casa4C", "Loja4", "Casa4B", "Casa4A" } : mix, ref k, 5);
                    Row(side, s * laneStart, s * laneEnd, lane, false, mix, ref k, 4);
                }
            // quintais entre as fileiras (meio dos quarteirões de fora): árvores, poços, varais, feno e caixotes
            for (int side = 0; side < 4; side++)
            {
                float nx = side == 0 ? 1 : side == 2 ? -1 : 0, nz = side == 1 ? 1 : side == 3 ? -1 : 0;
                float tx = -nz, tz = nx, mid = (inner + 8.5f + lane - 8.5f) / 2f;
                foreach (var t in new[] { -44f, -26f, -12f, 12f, 26f, 44f })
                {
                    if (side == 1 && Math.Abs(t) < CastleHalfX + 6f) continue;
                    float x = C + nx * mid + tx * t, z = SafeZ + nz * mid + tz * t;
                    int v = (int)Math.Abs(t * 7 + side * 13) % 4;
                    if (v == 0) PropAt("Poco4", x, z, t * 3f, 1f, 1.3f);
                    else if (v == 1) { PropAt("Arvore2A", x, z, t * 5f, 1.05f, 0.6f); PropAt("Varal", x + tx * 3.5f, z + tz * 3.5f, YawTo(nx, nz), 1f, 0.3f); }
                    else if (v == 2) { PropAt("Arvore2B", x, z, t * 5f, 1.0f, 0.6f); PropAt("Feno", x + tx * 3.8f, z + tz * 3.8f, t, 1f, 1.0f); }
                    else { PropAt("Caixotes4", x, z, t * 9f, 1f, 0.9f); PropAt("Barris4", x + tx * 2.6f, z + tz * 2.6f, t, 1f, 0.8f); }
                }
            }
            // quintais dos cantos: árvores, poço e caixotes
            foreach (var (qx, qz) in new[] { (1f, 1f), (-1f, 1f), (-1f, -1f), (1f, -1f) })
            {
                PropAt(qx * qz > 0 ? "Arvore2A" : "Arvore2B", C + qx * 71f, SafeZ + qz * 70f, qx * 40f, 1.15f, 0.6f);
                PropAt("Poco4", C + qx * 78f, SafeZ + qz * 78f, qz * 30f, 1f, 1.3f);
                PropAt("Caixotes4", C + qx * 64f, SafeZ + qz * 79f, qz * 90f, 1f, 0.9f);
            }

            // ---- Grande Mercado (nordeste): o quarteirão de dentro todo calçado, dois anéis de barracas em volta do poço e do obelisco
            Paved.Add(new FloorRect(C + av - 0.5f, SafeZ + av - 0.5f, C + ringIn + 0.3f, SafeZ + ringIn + 0.3f));
            Squares.Add((C + 26f, SafeZ + 26f, 9f));                          // o primeiro da lista é o mercado (som ambiente)
            PropAt("Poco4", C + 26f, SafeZ + 26f, 20f, 1.1f, 1.4f);
            PropAt("Obelisco4", C + 40f, SafeZ + 40f, 45f, 1.2f, 1.6f);
            string[] tents = { "Barraca4R", "Barraca4B", "Barraca4Y" };
            for (int i = 0; i < 8; i++)
            {   // anel de dentro: 8 barracas viradas para o poço
                double a = (i * 45 + 22.5) * Math.PI / 180;
                float sx = 26f + (float)Math.Cos(a) * 9.5f, sz = 26f + (float)Math.Sin(a) * 9.5f;
                PropBox(tents[i % 3], C + sx, SafeZ + sz, YawTo(26f - sx, 26f - sz), 1.75f, 1.25f);
            }
            for (int i = 0; i < 12; i++)
            {   // anel de fora: 12 barracas viradas para fora (para os corredores do mercado)
                double a = (i * 30) * Math.PI / 180;
                float sx = 26f + (float)Math.Cos(a) * 17f, sz = 26f + (float)Math.Sin(a) * 17f;
                if (sx < 9f || sz < 9f || sx > 44f || sz > 44f) continue;
                if (MathK.Dist(sx, sz, 40f, 40f) < 4.5f) continue;
                PropBox(tents[(i + 1) % 3], C + sx, SafeZ + sz, YawTo(sx - 26f, sz - 26f), 1.75f, 1.25f);
            }
            PropBox("Carroca", C + 10f, SafeZ + 40f, 75f, 1.0f, 1.9f);
            PropBox("Carroca", C + 42f, SafeZ + 12f, 10f, 1.0f, 1.9f);
            PropAt("Caixotes4", C + 13f, SafeZ + 44f, 10f, 1f, 1.0f); PropAt("Barris4", C + 44f, SafeZ + 20f, 80f, 1f, 0.9f);
            PropAt("Caixotes4", C + 31f, SafeZ + 7f, 40f, 1f, 1.0f); PropAt("Barris4", C + 9f, SafeZ + 31f, 0f, 1f, 0.9f);

            // ---- Templo do Lume (noroeste): o templo de frente para a avenida norte, adro calçado com obeliscos, braseiros e jardim
            House("Templo5", C - 29f, SafeZ + 26f, 1f, 0f);
            Paved.Add(new FloorRect(C - 16f, SafeZ + av - 0.5f, C - av + 0.5f, SafeZ + ringIn + 0.3f));
            foreach (var s in new[] { -1f, 1f })
            {
                PropAt("Obelisco4", C - 10f, SafeZ + 26f + s * 11f, 0f, 1f, 1.4f);
                PropAt("Braseiro4", C - 13.5f, SafeZ + 26f + s * 5.5f, 0f, 1.1f, 0.6f);
                PropAt("EstatuaCarpideira", C - 33f, SafeZ + 26f + s * 15f, s > 0 ? 180f : 0f, 1.1f, 1.0f);
            }
            PropAt("Arvore2B", C - 43f, SafeZ + 9f, 100f, 1.05f, 0.6f); PropAt("Arvore2A", C - 43f, SafeZ + 43f, 20f, 1.05f, 0.6f);
            PropAt("Arvore2A", C - 20f, SafeZ + 9.5f, 50f, 0.95f, 0.6f);
            PropAt("Banco4", C - 8f, SafeZ + 17f, 90f); PropAt("Banco4", C - 8f, SafeZ + 35f, 90f);
            PropAt("Canteiro4", C - 20f, SafeZ + 44f, 0f); Boxes.Add(new ObstacleBox(C - 20f, SafeZ + 44f, 1.25f, 0.65f, 0f));

            // ---- Salão das Guildas (sudeste): o salão grande de frente para a avenida leste-oeste e o campo de treino atrás
            House("Guilda4", C + 26f, SafeZ - 26f, 0f, 1f, 1.35f);   // recuado: as torres da frente ficam fora das estátuas da praça
            Paved.Add(new FloorRect(C + 12f, SafeZ - 12.5f, C + 40f, SafeZ - av + 0.5f));
            PropAt("Estandarte4", C + 13f, SafeZ - 10.5f, 0f, 1.2f, 0.4f); PropAt("Estandarte4", C + 39f, SafeZ - 10.5f, 0f, 1.2f, 0.4f);
            PropAt("Braseiro4", C + 17f, SafeZ - 11f, 0f, 1f, 0.6f); PropAt("Braseiro4", C + 35f, SafeZ - 11f, 0f, 1f, 0.6f);
            Squares.Add((C + 26f, SafeZ - 40f, 6f));                            // campo de treino atrás do salão
            PropAt("SuporteArmas", C + 20f, SafeZ - 42.5f, 0f, 1f, 0.4f); PropAt("SuporteArmas", C + 32f, SafeZ - 42.5f, 0f, 1f, 0.4f);
            PropAt("EstandarteFuria", C + 26f, SafeZ - 44.5f, 0f, 1f, 0.4f);
            PropAt("Arvore2B", C + 9f, SafeZ - 43f, 10f, 0.95f, 0.6f); PropAt("Arvore2A", C + 43f, SafeZ - 43f, 60f, 0.95f, 0.6f);
            PropAt("Canteiro4", C + 9f, SafeZ - 28f, 90f); Boxes.Add(new ObstacleBox(C + 9f, SafeZ - 28f, 1.25f, 0.65f, 90f));

            // ---- bairro dos ofícios (sudoeste): Taverna do Lume Velho, Estábulo do Doran e a Forja do Bram com a bancada da Oriel
            House("Taverna4", C - 28f, SafeZ - 17f, 0f, 1f);
            House("Estabulo4", C - 36f, SafeZ - 34f, 1f, 0f);
            House("Ferraria4", C - 14f, SafeZ - 36f, 1f, 0f);
            PropAt("MesaTaverna", C - 32f, SafeZ - 8f, 8f, 1f, 0.9f); PropAt("MesaTaverna", C - 24f, SafeZ - 8f, -6f, 1f, 0.9f);
            PropAt("Lenha", C - 21.3f, SafeZ - 18.5f, 90f);
            PropAt("Barris4", C - 36.5f, SafeZ - 22.5f, 0f, 1f, 0.9f); PropAt("Caixotes4", C - 19.5f, SafeZ - 22.5f, 90f, 1f, 0.9f);
            PropBox("Carroca", C - 44f, SafeZ - 20f, 0f, 1.0f, 1.9f);
            PropAt("SuporteArmas", C - 9.6f, SafeZ - 33.5f, 90f);   // armas do Bram encostadas na fachada da forja (sem colisão)
            PropAt("Bigorna", C - 9.4f, SafeZ - 43.5f, 90f);       // bigorna na frente do telheiro da forja (sem colisão)
            PropAt("Feno", C - 44f, SafeZ - 44f, 0f, 1f, 1.0f);
            PropAt("Arvore2B", C - 44f, SafeZ - 9f, 40f, 0.9f, 0.6f);
            Squares.Add((C - 22f, SafeZ - 27f, 5.5f));                            // largo dos ofícios entre a taverna e a forja
            PropAt("Poco4", C - 22f, SafeZ - 27f, 0f, 1f, 1.3f);
        }

        /// <summary>
        /// Vale de Brasalume v5 (mundo aberto, 720 m): a capital murada no centro (área segura) e o Bosque Cinzento em volta, com
        /// monstros mais fortes quanto mais longe; a leste corre o Rio Cinzento, cruzado por três pontes, e do outro lado ficam os
        /// portais do Pântano e da Cripta. Layout original.
        /// </summary>
        public static MapDefinition Brasalume()
        {
            const float C = ValeCenter;
            var m = new MapDefinition { Id = ValeId, Name = "Vale de Brasalume", Size = ValeSize, SafeX = C, SafeZ = C, SafeRadius = TownWallRadius * 1.42f, RespawnX = C, RespawnZ = C - 10f };
            m.AddTown();
            m.AddRiver();
            void G(MonsterDefinition d, float x, float z, float r, int n) => m.Spawns.Add(new SpawnGroup { Monster = d, X = C + x, Z = C + z, Radius = r, Count = n });
            // Campo perto da muralha. O portão sul é o mais perto da Fonte, onde o herói desperta: fora dele ficam os Lodos, que não
            // atacam; os Lobos (nível 8; o grupo mata um herói de nível 1) ficam ao norte (ValeFirstContactTests).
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

            // NPCs: serviços na praça e nos bairros, guardas nos portões e no castelo, moradores espalhados pela cidade
            float GD = TownWallRadius - 9f;   // guardas por dentro de cada portão, na beira da avenida
            m.Npc(1, "Mercadora Tália", "shop", C + 26f, C + 14.5f);                                           // no anel de dentro do mercado
            m.Npc(2, "Ferreiro Bram", "forge", C - 9.2f, C - 39f);                                              // na frente do telheiro da forja
            m.Npc(15, "Mestra Oriel, dos Ofícios", "craft", C + CraftMasterDX, C + CraftMasterDZ,
                  "Materiais viram armas na minha bancada, e heróis viram mestres no meu livro de ofícios.");
            m.Npc(3, "Sentinela Orvo", "guard", C + 6.6f, C - GD, "Lá fora ficam os lodos, bons para começar. E as cinzas rondam este portão: fique atento aos avisos de invasão!");
            m.Npc(4, "Ilsa, a Guardiã", "vault", C + (float)Math.Cos(293 * Math.PI / 180) * 12.8f, C + (float)Math.Sin(293 * Math.PI / 180) * 12.8f);
            m.Npc(5, "Hadrik, o Arauto das Guildas", "guild", C + 26f, C - 11f);                               // na escadaria do Salão das Guildas
            m.Npc(6, "Sentinela Brena", "guard", C - 6.6f, C + GD + 1f, "O portão norte dá para a toca dos lobos. Volte quando tiver uns níveis.");
            m.Npc(7, "Sentinela Caio", "guard", C + GD, C + 6.6f, "Siga a estrada do leste até a grande ponte: do outro lado do rio ficam os portais do pântano e da cripta.");
            m.Npc(8, "Sentinela Mírian", "guard", C - GD, C - 6.6f, "Do portão oeste se vê a fumaça das tecelãs. A Fortaleza fica logo ali na estrada. Vá em grupo.");
            m.PropAt("SuporteArmas", C - 7.8f, C - (GD - 1f), 90f, 1f, 0.4f);
            m.PropAt("SuporteArmas", C + 7.8f, C + (GD - 1f), -90f, 1f, 0.4f);
            m.PropAt("SuporteArmas", C + (GD - 1f), C - 7.8f, 0f, 1f, 0.4f);
            m.PropAt("SuporteArmas", C - (GD - 1f), C + 7.8f, 180f, 1f, 0.4f);
            m.Npc(9, "Irmã Vesna", "deco", C - 11.5f, C + 20f, "O lume do templo nunca se apaga. Que ele guie seus passos, viajante.");
            m.Npc(10, "Cavalariço Doran", "deco", C - 28f, C - 30f, "Lagartos de basalto aguentam qualquer estrada. A Tália vende os filhotes.");
            m.Npc(11, "Velha Moira", "deco", C - 9.5f, C + 5.5f, "Na minha época a fonte era só uma brasa num buraco. Veja como a cidade cresceu!");
            m.Npc(12, "Mestre Talo, o Escriba", "deco", C - 11.5f, C + 32f, "Cada runa tem seu humor. A da Aurora é gentil; a do Eclipse, nem tanto.");
            m.Npc(14, "Capitão Varek, da Fortaleza", "siege", C + 11f, C + 64f);                                 // no pátio do castelo (cerco, castle-siege.md §3.1)
            m.Npc(13, "Pequeno Bento", "deco", C - 4f, C - 14.5f, "Você já foi até o rio? Dizem que golens de basalto andam do outro lado!");
            // moradores novos (v5): a cidade cheia de gente
            m.Npc(16, "Lorde Aldren, Regente de Brasalume", "deco", C, C + 62.5f, "Brasalume resistiu a três invasões das cinzas. Enquanto eu for regente, resistirá à quarta.");
            m.Npc(17, "Guarda Teodoro", "guard", C - 5.5f, C + 51.5f, "O castelo recebe heróis, não curiosos. Fale com o Capitão Varek se quiser servir no cerco.");
            m.Npc(18, "Guarda Lia", "guard", C + 5.5f, C + 51.5f, "Do alto do torreão se vê o rio inteiro. Às vezes, à noite, as margens brilham.");
            m.Npc(19, "Escudeiro Pim", "deco", C - 14f, C + 66f, "Eu limpo as armaduras do capitão. Um dia vou usar uma dessas!");
            m.Npc(20, "Sacerdotisa Elara", "deco", C - 13f, C + 26f, "O Templo do Lume guarda a primeira chama de Brasalume. Ajoelhe-se, se quiser; ela escuta.");
            m.Npc(21, "Peregrino Osmar", "deco", C - 18f, C + 13f, "Andei do Pântano até aqui só para ver o templo. Valeu cada bolha nos pés.");
            m.Npc(22, "Mercador Joaquim", "deco", C + 14f, C + 26f, "Couro do bosque, seda das tecelãs, pedra do rio! Tudo passa pelo Grande Mercado.");
            m.Npc(23, "Especieira Dalva", "deco", C + 40.5f, C + 26f, "Sal das dunas, pimenta do sul e raiz de brasa. Uma pitada e a sopa ressuscita um morto.");
            m.Npc(24, "Menestrel Ivo", "deco", C + 10f, C - 16f, "Uma moeda e eu canto a balada da Fonte. Duas, e eu paro de cantar.");
            m.Npc(25, "Taberneira Rosa", "deco", C - 28f, C - 6f, "Cerveja de cevada escura e ensopado de cervo. Quem volta do bosque sempre tem fome.");
            m.Npc(26, "Gualter, o Bêbado", "deco", C - 36f, C - 6.5f, "Eu já matei um golem... ou foi uma pedra? Dava no mesmo.");
            m.Npc(27, "Lavadeira Inês", "deco", C + 3.2f, C - 65f, "A água do Rio Cinzento lava tudo, menos a fuligem das cinzas.");
            m.Npc(28, "Velho Tomé, o Barqueiro", "deco", C + 65f, C + 3.2f, "Antes das pontes eu levava todo mundo no meu barco. Hoje só levo histórias.");
            m.Npc(29, "Aprendiz Nilo", "deco", C - 9f, C - 47f, "O mestre Bram diz que eu bato o martelo como quem pede desculpa.");
            m.Npc(30, "Arqueira Sabina", "deco", C + 20f, C - 47f, "Treino aqui todo dia antes do sol. Lobo nenhum chega perto de mim.");
            m.Npc(31, "Sentinela Rurik", "guard", C - 72f, C - 3.2f, "Patrulho a rua de dentro da muralha. Se vir fumaça fora do lugar, me chame.");
            m.Npc(32, "Sentinela Odila", "guard", C + 12f, C + 50f, "Ninguém passa pelo largo do castelo sem ser visto da torre.");
            m.Npc(33, "Viúva Celeste", "deco", C - 65f, C + 3.2f, "Meu marido foi cortar lenha no bosque e não voltou. Cuidado com as tecelãs.");
            m.Npc(34, "Cartógrafo Belmiro", "deco", C + 9f, C + 4.5f, "Desenhei o Vale inteiro: a cidade, o bosque, o rio e as três pontes. Falta só o que tem depois do Pico.");

            // Portais: Pântano e Cripta do outro lado do rio, no fim da estrada do leste; a Fortaleza na estrada do oeste
            m.Portals.Add(new Portal { X = ValeEastPortalX, Z = C - 14, TargetMap = SwampId, TargetX = 20, TargetZ = 70, Label = "Pântano de Turfa Negra (nível 20+)" });
            m.Portals.Add(new Portal { X = ValeEastPortalX, Z = C + 14, TargetMap = CryptId, TargetX = 20, TargetZ = 60, Label = "Cripta de Vidro Negro (nível 45+)" });
            m.Portals.Add(new Portal { X = FortressLayout.ValePortalX, Z = FortressLayout.ValePortalZ, TargetMap = FortressId,
                                       TargetX = FortressLayout.ArrivalX, TargetZ = FortressLayout.ArrivalZ, Label = "Fortaleza de Cinzarrubra" });
            m.WarpCode = "VALE";
            m.LayoutVersion = 5;   // v5: capital murada de 200 m num Vale de 720 m com rio; quem saiu no Vale numa planta antiga volta à Fonte
            return m;
        }

        /// <summary>Centro x da estrada norte-sul fora da cidade em cada z (a mesma ondulação que o cliente desenha).</summary>
        public float RoadCenterX(float z) => SafeX + (float)Math.Sin(z * 0.11f) * 1.5f;
        /// <summary>Centro z da estrada leste-oeste fora da cidade em cada x.</summary>
        public float RoadCenterZ(float x) => SafeZ + (float)Math.Sin(x * 0.09f) * 1.5f;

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
        public const float CraftMasterDX = -11f, CraftMasterDZ = -25.5f;
        /// <summary>Bancada de ofícios: 1,9 m atrás da Mestra, no sentido de fora da vila, para ela ficar entre a bancada e a rua.</summary>
        public static readonly float CraftBenchX = ValeCenter + CraftMasterDX * (1f + 1.9f / 27.77f), CraftBenchZ = ValeCenter + CraftMasterDZ * (1f + 1.9f / 27.77f);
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
