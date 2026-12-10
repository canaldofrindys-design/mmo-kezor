using System.Collections.Generic;
using Kezor.Core.Net;
using Kezor.Core.World;
using UnityEngine;

namespace Kezor.Client
{
    /// <summary>
    /// Fauna mansa do Bosque Cinzento (modelos do Blender, kezor_fauna.py): manadas de cervos (um macho de galhada e algumas
    /// corças) e coelhos soltos. Pastam de cabeça baixa, levantam a cabeça para olhar, andam um pouco em volta do lugar de
    /// costume e disparam para longe quando um jogador chega perto. Só enfeite do cliente: nada aqui conversa com o servidor
    /// e ninguém pode atacar os bichos. As posições iniciais saem de uma seed fixa (todo mundo vê as manadas no mesmo canto
    /// do Vale); o resto segue o relógio e os jogadores de cada cliente. Nos pântanos, sapos sentados na margem das poças pulam
    /// na água quando alguém chega perto e voltam a aparecer, em outro ponto da margem, um tempo depois. Garças pescam na margem e levantam voo para outra poça. Nas Dunas, lagartos
    /// tomam sol e fogem em disparadas curtas.
    /// </summary>
    public sealed class AmbientFauna : MonoBehaviour
    {
        private enum Mode { Graze, Look, Walk, Flee }

        private sealed class Animal
        {
            public Transform Root = null!;
            public Transform? Head;
            public readonly Transform?[] Legs = new Transform?[4];
            public Quaternion HeadBase, Facing = Quaternion.identity;
            public readonly Quaternion[] LegBase = new Quaternion[4];
            public bool Rabbit, Lizard;
            public Vector2 Home, Pos, Target, Dir = Vector2.up;
            public Mode Mode;
            public float Until, Speed, Gait, HeadPitch, Scale;
            public System.Random Rnd = null!;
        }

        // números do comportamento (metros, segundos, m/s)
        private const float DeerWalk = 1.0f, DeerRun = 7.5f, HareWalk = 0.9f, HareRun = 6f;
        private const float LizardDart = 2.6f, LizardRun = 5.5f, LizardAlert = 6f;
        private const float DeerAlert = 11f, HareAlert = 7f, CalmDistance = 22f, Roam = 9f;
        private const float AnimateRange = 95f;

        private sealed class Frog
        {
            public Transform Root = null!;
            public Vector2 Pool;
            public float PoolR, Angle, Until, JumpT;
            public Vector3 From, To;
            public int State;   // 0 sentado, 1 pulando para a água, 2 escondido
            public System.Random Rnd = null!;
        }

        private const float FrogAlert = 5f, FrogJump = 0.55f, WaterY = -0.5f;

        private sealed class Heron
        {
            public Transform Stand = null!, Fly = null!;
            public Transform? Head, WingL, WingR;
            public Quaternion HeadBase, BaseL, BaseR;
            public Vector2 Pos;
            public Vector3 From, To;
            public float T, Dur, NextStrike, Arc;
            public bool Flying;
            public System.Random Rnd = null!;
        }

        // garça: alerta, velocidade de voo (m/s) e distância mínima do novo pouso até um jogador
        private const float HeronAlert = 9f, HeronSpeed = 5.5f, HeronSafe = 16f;
        private readonly List<Heron> _herons = new List<Heron>();
        private readonly List<Vector2> _pools = new List<Vector2>();
        private readonly List<float> _poolR = new List<float>();

        private readonly List<Animal> _animals = new List<Animal>();
        private readonly List<Frog> _frogs = new List<Frog>();
        private readonly List<Vector2> _players = new List<Vector2>();

        /// <summary>Monta as manadas no Vale. Sem os FBX (Cervo, Corca, Coelho) ou em outro mapa, não faz nada.</summary>
        public static AmbientFauna? Build(Transform parent, MapDefinition map)
        {
            if (map.Id == MapDefinition.SwampId || map.Id == MapDefinition.GloomMarshId) return BuildFrogs(parent, map);
            if (map.Id == MapDefinition.SaltDunesId) return BuildLizards(parent, map);
            if (map.Id == MapDefinition.FrostPeakId) return BuildSnowHares(parent, map);
            if (map.Id == MapDefinition.EscarpId) return BuildGoats(parent, map);
            if (map.Id == MapDefinition.CryptId || map.Id == MapDefinition.CatacombsId || map.Id == MapDefinition.BrokenCitadelId) return BuildRats(parent, map);
            if (map.Id != MapDefinition.ValeId) return null;
            bool deer = ModelLibrary.Prefab("Environment/Cervo") != null && ModelLibrary.Prefab("Environment/Corca") != null;
            bool hare = ModelLibrary.Prefab("Environment/Coelho") != null;
            if (!deer && !hare) return null;
            var go = new GameObject("Fauna do Vale");
            go.transform.SetParent(parent, false);
            var fauna = go.AddComponent<AmbientFauna>();
            var rnd = new System.Random(map.Id * 977 + 3);
            if (deer)
                for (int h = 0, tries = 0; h < 9 && tries < 400; tries++)
                {
                    float x = (float)rnd.NextDouble() * map.Size, z = (float)rnd.NextDouble() * map.Size;
                    if (!WorldBuilder.IsWildGround(x, z, 4f)) continue;
                    int n = 2 + rnd.Next(3);
                    for (int i = 0; i < n; i++)
                    {
                        float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = 1.5f + (float)rnd.NextDouble() * 4f;
                        var p = new Vector2(x + Mathf.Cos(a) * r, z + Mathf.Sin(a) * r);
                        if (!WorldBuilder.IsWildGround(p.x, p.y, 1.5f)) p = new Vector2(x, z);
                        fauna.Add(i == 0 ? "Environment/Cervo" : "Environment/Corca", p, false, rnd.Next());
                    }
                    h++;
                }
            if (hare)
                for (int k = 0, tries = 0; k < 24 && tries < 600; tries++)
                {
                    float x = (float)rnd.NextDouble() * map.Size, z = (float)rnd.NextDouble() * map.Size;
                    if (!WorldBuilder.IsWildGround(x, z, 1.5f)) continue;
                    fauna.Add("Environment/Coelho", new Vector2(x, z), true, rnd.Next());
                    k++;
                }
            return fauna;
        }

        /// <summary>Lebres da neve no Pico da Geada: o mesmo jeito do coelho do Vale, com a pelagem clara de inverno.</summary>
        private static AmbientFauna? BuildSnowHares(Transform parent, MapDefinition map)
        {
            if (ModelLibrary.Prefab("Environment/LebreNeve") == null) return null;
            var go = new GameObject("Lebres da neve");
            go.transform.SetParent(parent, false);
            var fauna = go.AddComponent<AmbientFauna>();
            var rnd = new System.Random(map.Id * 509 + 17);
            for (int k = 0, tries = 0; k < 20 && tries < 600; tries++)
            {
                float x = (float)rnd.NextDouble() * map.Size, z = (float)rnd.NextDouble() * map.Size;
                if (!WorldBuilder.IsWildGround(x, z, 1.5f)) continue;
                fauna.Add("Environment/LebreNeve", new Vector2(x, z), true, rnd.Next());
                k++;
            }
            return fauna;
        }

        /// <summary>Cabras-montesas na Escarpa: rebanhos pequenos que pastam, olham e disparam como os cervos do Vale.</summary>
        private static AmbientFauna? BuildGoats(Transform parent, MapDefinition map)
        {
            if (ModelLibrary.Prefab("Environment/CabraMontes") == null) return null;
            var go = new GameObject("Cabras da escarpa");
            go.transform.SetParent(parent, false);
            var fauna = go.AddComponent<AmbientFauna>();
            var rnd = new System.Random(map.Id * 733 + 5);
            for (int h = 0, tries = 0; h < 7 && tries < 400; tries++)
            {
                float x = (float)rnd.NextDouble() * map.Size, z = (float)rnd.NextDouble() * map.Size;
                if (!WorldBuilder.IsWildGround(x, z, 3f)) continue;
                int n = 2 + rnd.Next(3);
                for (int i = 0; i < n; i++)
                {
                    float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = 1.2f + (float)rnd.NextDouble() * 3f;
                    var p = new Vector2(x + Mathf.Cos(a) * r, z + Mathf.Sin(a) * r);
                    if (!WorldBuilder.IsWildGround(p.x, p.y, 1.2f)) p = new Vector2(x, z);
                    fauna.Add("Environment/CabraMontes", p, false, rnd.Next());
                }
                h++;
            }
            return fauna;
        }

        /// <summary>Ratos nas masmorras: correm em disparadas curtas pelos salões e corredores, fugindo de quem chega perto.</summary>
        private static AmbientFauna? BuildRats(Transform parent, MapDefinition map)
        {
            if (ModelLibrary.Prefab("Environment/Rato") == null || map.Floors.Count == 0) return null;
            var go = new GameObject("Ratos da masmorra");
            go.transform.SetParent(parent, false);
            var fauna = go.AddComponent<AmbientFauna>();
            var rnd = new System.Random(map.Id * 389 + 23);
            for (int k = 0, tries = 0; k < 22 && tries < 800; tries++)
            {
                var f = map.Floors[rnd.Next(map.Floors.Count)];
                float x = Mathf.Lerp(f.X0, f.X1, (float)rnd.NextDouble()), z = Mathf.Lerp(f.Z0, f.Z1, (float)rnd.NextDouble());
                if (!WorldBuilder.IsWildGround(x, z, 0.8f)) continue;
                fauna.Add("Environment/Rato", new Vector2(x, z), false, rnd.Next(), lizard: true);
                k++;
            }
            return fauna;
        }

        /// <summary>Lagartos soltos nas Dunas de Sal Rubro: tomam sol parados e correm em disparadas curtas.</summary>
        private static AmbientFauna? BuildLizards(Transform parent, MapDefinition map)
        {
            if (ModelLibrary.Prefab("Environment/Lagarto") == null) return null;
            var go = new GameObject("Lagartos das dunas");
            go.transform.SetParent(parent, false);
            var fauna = go.AddComponent<AmbientFauna>();
            var rnd = new System.Random(map.Id * 431 + 11);
            for (int k = 0, tries = 0; k < 28 && tries < 600; tries++)
            {
                float x = (float)rnd.NextDouble() * map.Size, z = (float)rnd.NextDouble() * map.Size;
                if (!WorldBuilder.IsWildGround(x, z, 1f)) continue;
                fauna.Add("Environment/Lagarto", new Vector2(x, z), false, rnd.Next(), lizard: true);
                k++;
            }
            return fauna;
        }

        /// <summary>Sapos na margem das poças dos pântanos (uma ou duas por poça grande; no Lúgubre, menos).</summary>
        private static AmbientFauna? BuildFrogs(Transform parent, MapDefinition map)
        {
            if (ModelLibrary.Prefab("Environment/Sapo") == null || map.Obstacles.Count == 0) return null;
            var go = new GameObject("Sapos do brejo");
            go.transform.SetParent(parent, false);
            var fauna = go.AddComponent<AmbientFauna>();
            var rnd = new System.Random(map.Id * 613 + 29);
            bool gloom = map.Id == MapDefinition.GloomMarshId;
            int budget = gloom ? 12 : 32;
            foreach (var o in map.Obstacles)
            {
                if (fauna._frogs.Count >= budget) break;
                if (o.R < 1.2f) continue;
                int n = gloom ? (rnd.NextDouble() < 0.4 ? 1 : 0) : 1 + (o.R > 2.2f && rnd.NextDouble() < 0.5 ? 1 : 0);
                for (int i = 0; i < n; i++)
                {
                    var f = ModelLibrary.Instantiate("Environment/Sapo", "Sapo", go.transform);
                    if (f == null) return fauna;
                    var fr = new Frog { Root = f.transform, Pool = new Vector2(o.X, o.Z), PoolR = o.R, Rnd = new System.Random(rnd.Next()) };
                    f.transform.localScale = Vector3.one * (0.9f + (float)fr.Rnd.NextDouble() * 0.5f);
                    fauna.SitFrog(fr, (float)rnd.NextDouble() * Mathf.PI * 2f, Time.time);
                    fauna._frogs.Add(fr);
                }
            }
            fauna.BuildHerons(map, rnd, gloom ? 3 : 6);
            return fauna;
        }

        /// <summary>Garças de pé na margem das poças maiores; levantam voo quando alguém chega perto e pousam em outra poça.</summary>
        private void BuildHerons(MapDefinition map, System.Random rnd, int count)
        {
            if (ModelLibrary.Prefab("Environment/Garca") == null || ModelLibrary.Prefab("Environment/GarcaVoo") == null) return;
            foreach (var o in map.Obstacles)
                if (o.R >= 1.6f) { _pools.Add(new Vector2(o.X, o.Z)); _poolR.Add(o.R); }
            if (_pools.Count < 2) return;
            for (int i = 0; i < count; i++)
            {
                var stand = ModelLibrary.Instantiate("Environment/Garca", "Garça", transform);
                var fly = ModelLibrary.Instantiate("Environment/GarcaVoo", "Garça em voo", transform);
                if (stand == null || fly == null) return;
                var h = new Heron { Stand = stand.transform, Fly = fly.transform, Rnd = new System.Random(rnd.Next()) };
                float sc = 0.95f + (float)h.Rnd.NextDouble() * 0.15f;
                stand.transform.localScale = fly.transform.localScale = Vector3.one * sc;
                h.Head = Find(stand.transform, "Cabeca");
                if (h.Head != null) h.HeadBase = h.Head.localRotation;
                h.WingL = Find(fly.transform, "AsaE");
                h.WingR = Find(fly.transform, "AsaD");
                if (h.WingL != null) h.BaseL = h.WingL.localRotation;
                if (h.WingR != null) h.BaseR = h.WingR.localRotation;
                fly.SetActive(false);
                Land(h, PoolPoint(rnd.Next(_pools.Count), (float)rnd.NextDouble() * Mathf.PI * 2f), Time.time);
                _herons.Add(h);
            }
        }

        /// <summary>Ponto na margem da poça, um pouco para dentro da água rasa.</summary>
        private Vector2 PoolPoint(int pool, float angle) =>
            _pools[pool] + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (_poolR[pool] + 0.05f);

        private static float GroundY(Vector2 p) => Mathf.Max(WorldBuilder.Height(p.x, p.y), WaterY + 0.02f);

        private void Land(Heron h, Vector2 p, float t)
        {
            h.Flying = false;
            h.Pos = p;
            h.Fly.gameObject.SetActive(false);
            h.Stand.gameObject.SetActive(true);
            h.Stand.localPosition = new Vector3(p.x, GroundY(p), p.y);
            float yaw = (float)h.Rnd.NextDouble() * 360f;
            h.Stand.localRotation = Quaternion.Euler(0f, yaw, 0f);
            h.NextStrike = t + 3f + (float)h.Rnd.NextDouble() * 6f;
        }

        private void UpdateHerons(float t, float dt)
        {
            foreach (var h in _herons)
            {
                if (!h.Flying)
                {
                    bool near = false;
                    foreach (var p in _players)
                        if ((p - h.Pos).sqrMagnitude < HeronAlert * HeronAlert) { near = true; break; }
                    if (near) { TakeOff(h); continue; }
                    // bicada de pesca: abaixa a cabeça rápido e volta devagar
                    if (h.Head != null && h.Head.parent != null)
                    {
                        float k = t - h.NextStrike;
                        float pitch = k < 0f ? 0f : k < 0.2f ? k / 0.2f : k < 0.9f ? 1f - (k - 0.2f) / 0.7f : 0f;
                        if (k >= 0.9f) h.NextStrike = t + 4f + (float)h.Rnd.NextDouble() * 7f;
                        var axis = h.Head.parent.InverseTransformDirection(h.Stand.right);
                        h.Head.localRotation = Quaternion.AngleAxis(pitch * 55f, axis) * h.HeadBase;
                    }
                    continue;
                }
                h.T += dt / h.Dur;
                float u = Mathf.Clamp01(h.T);
                float e = u * u * (3f - 2f * u);
                var pos = Vector3.Lerp(h.From, h.To, e) + Vector3.up * Mathf.Sin(u * Mathf.PI) * h.Arc;
                var dir = h.To - h.From; dir.y = 0f;
                h.Fly.localPosition = pos;
                if (dir.sqrMagnitude > 0.01f) h.Fly.localRotation = Quaternion.LookRotation(dir.normalized);
                // asas: batidas largas na subida e na descida, planeio no meio do caminho
                bool glide = u > 0.35f && u < 0.7f;
                float flap = glide ? 6f + Mathf.Sin(t * 1.5f) * 3f : Mathf.Sin(t * 7f) * 40f + 5f;
                FlapWing(h.Fly, h.WingL, h.BaseL, flap);
                FlapWing(h.Fly, h.WingR, h.BaseR, -flap);
                if (u >= 1f) Land(h, new Vector2(h.To.x, h.To.z), t);
            }
        }

        /// <summary>Escolhe a poça mais longe dos jogadores (entre algumas sorteadas) e sai voando para lá.</summary>
        private void TakeOff(Heron h)
        {
            Vector2 best = h.Pos; float bestD = -1f;
            for (int i = 0; i < 6; i++)
            {
                var c = PoolPoint(h.Rnd.Next(_pools.Count), (float)h.Rnd.NextDouble() * Mathf.PI * 2f);
                float d = float.MaxValue;
                foreach (var p in _players) d = Mathf.Min(d, (p - c).sqrMagnitude);
                if ((c - h.Pos).sqrMagnitude < 36f) continue;
                if (d > bestD) { bestD = d; best = c; }
                if (d > HeronSafe * HeronSafe) break;
            }
            if (bestD < 0f) return;
            float dist = Vector2.Distance(best, h.Pos);
            h.From = new Vector3(h.Pos.x, GroundY(h.Pos) + 0.6f, h.Pos.y);
            h.To = new Vector3(best.x, GroundY(best) + 0.6f, best.y);
            h.Dur = Mathf.Clamp(dist / HeronSpeed, 2.5f, 14f);
            h.Arc = 3f + Mathf.Min(dist * 0.08f, 6f);
            h.T = 0f;
            h.Flying = true;
            h.Stand.gameObject.SetActive(false);
            h.Fly.gameObject.SetActive(true);
            h.Fly.localPosition = h.From;
        }

        private static void FlapWing(Transform root, Transform? wing, Quaternion baseRot, float deg)
        {
            if (wing == null || wing.parent == null) return;
            var axis = wing.parent.InverseTransformDirection(root.forward);   // eixo bico-cauda, como no CrowFlock
            wing.localRotation = Quaternion.AngleAxis(deg, axis) * baseRot;
        }

        /// <summary>Põe o sapo sentado na margem, virado meio de lado para a água.</summary>
        private void SitFrog(Frog f, float angle, float t)
        {
            f.Angle = angle;
            var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            var p = f.Pool + dir * (f.PoolR + 0.12f);
            f.Root.localPosition = new Vector3(p.x, Mathf.Max(WorldBuilder.Height(p.x, p.y), WaterY + 0.02f), p.y);
            var toWater = new Vector3(-dir.x, 0f, -dir.y);
            f.Root.localRotation = Quaternion.LookRotation(toWater) * Quaternion.Euler(0f, (float)(f.Rnd.NextDouble() - 0.5) * 140f, 0f);
            f.Root.gameObject.SetActive(true);
            f.State = 0;
            f.Until = t + 5f + (float)f.Rnd.NextDouble() * 10f;
        }

        private void UpdateFrogs(float t)
        {
            foreach (var f in _frogs)
            {
                switch (f.State)
                {
                    case 0:
                    {
                        var pos = f.Root.localPosition;
                        bool near = false;
                        foreach (var p in _players)
                            if ((p - new Vector2(pos.x, pos.z)).sqrMagnitude < FrogAlert * FrogAlert) { near = true; break; }
                        if (near)
                        {   // pula para dentro da poça
                            var c = new Vector3(f.Pool.x, WaterY - 0.05f, f.Pool.y);
                            f.From = pos;
                            f.To = Vector3.Lerp(c, new Vector3(pos.x, WaterY - 0.05f, pos.z), 0.55f);
                            f.Root.localRotation = Quaternion.LookRotation(new Vector3(f.To.x - pos.x, 0f, f.To.z - pos.z));
                            f.JumpT = 0f;
                            f.State = 1;
                        }
                        else if (t > f.Until)
                            SitFrog(f, f.Angle + ((float)f.Rnd.NextDouble() - 0.5f) * 0.5f, t);   // ajeita-se um pouco na margem
                        break;
                    }
                    case 1:
                    {
                        f.JumpT += Time.deltaTime / FrogJump;
                        float k = Mathf.Clamp01(f.JumpT);
                        var p = Vector3.Lerp(f.From, f.To, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.45f;
                        f.Root.localPosition = p;
                        if (k >= 1f)
                        {
                            f.Root.gameObject.SetActive(false);
                            f.State = 2;
                            f.Until = t + 8f + (float)f.Rnd.NextDouble() * 10f;
                        }
                        break;
                    }
                    default:
                        if (t > f.Until)
                        {   // volta em outro ponto da margem, de preferência longe de quem passou
                            float best = f.Angle + Mathf.PI, bestD = -1f;
                            for (int i = 0; i < 4; i++)
                            {
                                float a = (float)f.Rnd.NextDouble() * Mathf.PI * 2f;
                                var q = f.Pool + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * f.PoolR;
                                float d = float.MaxValue;
                                foreach (var p in _players) d = Mathf.Min(d, (p - q).sqrMagnitude);
                                if (d > bestD) { bestD = d; best = a; }
                            }
                            if (bestD > FrogAlert * FrogAlert * 2f) SitFrog(f, best, t);
                            else f.Until = t + 3f;
                        }
                        break;
                }
            }
        }

        private void Add(string model, Vector2 p, bool rabbit, int seed, bool lizard = false)
        {
            var go = ModelLibrary.Instantiate(model, lizard ? "Lagarto" : rabbit ? "Coelho" : "Cervo", transform);
            if (go == null) return;
            var a = new Animal { Root = go.transform, Rabbit = rabbit, Lizard = lizard, Home = p, Pos = p, Target = p, Rnd = new System.Random(seed) };
            a.Scale = lizard ? 0.85f + (float)a.Rnd.NextDouble() * 0.4f : rabbit ? 0.9f + (float)a.Rnd.NextDouble() * 0.3f : 0.92f + (float)a.Rnd.NextDouble() * 0.16f;
            go.transform.localScale = Vector3.one * a.Scale;
            float yaw = (float)a.Rnd.NextDouble() * Mathf.PI * 2f;
            a.Dir = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw));
            a.Head = Find(go.transform, "Cabeca");
            if (a.Head != null) a.HeadBase = a.Head.localRotation;
            for (int i = 0; i < 4; i++)
            {
                a.Legs[i] = Find(go.transform, "Pata" + i);
                if (a.Legs[i] != null) a.LegBase[i] = a.Legs[i]!.localRotation;
            }
            a.Gait = (float)a.Rnd.NextDouble() * 10f;
            a.Facing = Quaternion.LookRotation(new Vector3(a.Dir.x, 0f, a.Dir.y));
            Calm(a, Time.time + (float)a.Rnd.NextDouble() * 4f);
            Place(a);
            _animals.Add(a);
        }

        private static Transform? Find(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) { var r = Find(c, name); if (r != null) return r; }
            return null;
        }

        /// <summary>Volta a pastar (ou olha em volta, às vezes) até o instante dado.</summary>
        private static void Calm(Animal a, float until)
        {
            a.Mode = a.Rnd.NextDouble() < 0.7 ? Mode.Graze : Mode.Look;
            a.Until = until + (a.Mode == Mode.Graze ? 3f + (float)a.Rnd.NextDouble() * 6f : 1f + (float)a.Rnd.NextDouble() * 2.5f);
            a.Speed = 0f;
        }

        private void Update()
        {
            float t = Time.time, dt = Mathf.Min(Time.deltaTime, 0.1f);
            _players.Clear();
            var game = KezorGame.Instance;
            if (game != null)
                foreach (var e in game.State.Entities.Values)
                    if (e.Kind == EntityKind.Player) _players.Add(new Vector2(e.X, e.Z));
            if (_frogs.Count > 0) UpdateFrogs(t);
            if (_herons.Count > 0) UpdateHerons(t, dt);
            var cam = Camera.main;
            Vector3 camPos = cam != null ? cam.transform.position : Vector3.zero;

            foreach (var a in _animals)
            {
                Think(a, t);
                Move(a, dt);
                Place(a);
                if (cam == null || (a.Root.position - camPos).sqrMagnitude < AnimateRange * AnimateRange) Animate(a, t, dt);
            }
        }

        private void Think(Animal a, float t)
        {
            // jogador perto: foge para o lado oposto (ou segue fugindo enquanto ele estiver perto)
            float alert = a.Lizard ? LizardAlert : a.Rabbit ? HareAlert : DeerAlert;
            Vector2 threat = default; float best = float.MaxValue;
            foreach (var p in _players)
            {
                float d = (p - a.Pos).sqrMagnitude;
                if (d < best) { best = d; threat = p; }
            }
            float dist = Mathf.Sqrt(best);
            if (dist < alert && a.Mode != Mode.Flee)
            {
                var away = (a.Pos - threat).normalized;
                if (away.sqrMagnitude < 0.01f) away = a.Dir;
                float jitter = ((float)a.Rnd.NextDouble() - 0.5f) * 0.9f;
                a.Dir = Rotate(away, jitter);
                a.Mode = Mode.Flee;
                a.Until = t + 2.5f + (float)a.Rnd.NextDouble() * 1.5f;
                a.Speed = a.Lizard ? LizardRun : a.Rabbit ? HareRun : DeerRun;
                if (a.Lizard) a.Until = t + 0.8f + (float)a.Rnd.NextDouble() * 0.6f;   // disparada curta
                return;
            }
            if (a.Mode == Mode.Flee)
            {
                if (t < a.Until || (!a.Lizard && dist < CalmDistance)) return;   // o lagarto para depois de cada disparada
                a.Home = a.Pos;   // o novo lugar de costume é onde parou de correr
                Calm(a, t);
                return;
            }
            if (t < a.Until)
            {
                if (a.Mode == Mode.Walk && (a.Target - a.Pos).sqrMagnitude < 0.3f) Calm(a, t);
                return;
            }
            if (a.Mode == Mode.Walk || a.Rnd.NextDouble() < 0.55) { Calm(a, t); return; }
            // anda um pouco em volta do lugar de costume
            for (int k = 0; k < 6; k++)
            {
                float ang = (float)a.Rnd.NextDouble() * Mathf.PI * 2f, r = (float)a.Rnd.NextDouble() * Roam;
                var p = a.Home + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
                if (!WorldBuilder.IsWildGround(p.x, p.y, 1f)) continue;
                a.Target = p;
                a.Mode = Mode.Walk;
                a.Speed = a.Lizard ? LizardDart : a.Rabbit ? HareWalk : DeerWalk;
                a.Until = t + 12f;
                return;
            }
            Calm(a, t);
        }

        private static void Move(Animal a, float dt)
        {
            if (a.Mode == Mode.Walk)
            {
                var to = a.Target - a.Pos;
                if (to.sqrMagnitude > 0.01f) a.Dir = Vector2.Lerp(a.Dir, to.normalized, dt * 3f).normalized;
            }
            if (a.Speed <= 0f) return;
            var next = a.Pos + a.Dir * a.Speed * dt;
            if (WorldBuilder.IsWildGround(next.x, next.y, 0.6f, avoidRoad: false)) { a.Pos = next; return; }
            // bateu em obstáculo, muralha ou borda: vira para o lado mais livre
            for (int k = 1; k <= 6; k++)
            {
                var d = Rotate(a.Dir, (k % 2 == 0 ? 1 : -1) * k * 0.45f);
                var n = a.Pos + d * a.Speed * dt;
                if (WorldBuilder.IsWildGround(n.x, n.y, 0.6f, avoidRoad: false)) { a.Dir = d; a.Pos = n; return; }
            }
            a.Speed = 0f;
            a.Mode = Mode.Look;
        }

        private static Vector2 Rotate(Vector2 v, float rad)
        {
            float c = Mathf.Cos(rad), s = Mathf.Sin(rad);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        private static void Place(Animal a)
        {
            float y = WorldBuilder.Height(a.Pos.x, a.Pos.y);
            a.Root.localPosition = new Vector3(a.Pos.x, y, a.Pos.y);
            var fwd = new Vector3(a.Dir.x, 0f, a.Dir.y);
            if (fwd.sqrMagnitude > 0.001f) a.Facing = Quaternion.Slerp(a.Facing, Quaternion.LookRotation(fwd), 0.25f);
            a.Root.localRotation = a.Facing;
        }

        private static void Animate(Animal a, float t, float dt)
        {
            float speed = a.Speed;
            if (a.Lizard)
            {   // lagarto: corpo rabeia de um lado para o outro enquanto corre
                if (speed > 0f)
                {
                    a.Gait += dt * 18f;
                    a.Root.localRotation *= Quaternion.Euler(0f, Mathf.Sin(a.Gait) * 14f, 0f);
                }
                return;
            }
            if (a.Rabbit)
            {
                // coelho: pulos curtos quando anda, pulos longos quando foge; parado, fica agachado
                if (speed > 0f)
                {
                    a.Gait += dt * (speed > 2f ? 7f : 4.5f);
                    float hop = Mathf.Abs(Mathf.Sin(a.Gait * Mathf.PI));
                    a.Root.localPosition += Vector3.up * hop * (speed > 2f ? 0.22f : 0.1f) * a.Scale;
                    a.Root.localRotation *= Quaternion.Euler(-Mathf.Cos(a.Gait * Mathf.PI) * 12f, 0f, 0f);
                }
                return;
            }
            // cervo: passo diagonal (0 e 3 juntos, 1 e 2 juntos) mais largo e rápido no galope
            float amp = speed <= 0f ? 0f : speed > 2f ? 34f : 18f;
            if (speed > 0f) a.Gait += dt * (speed > 2f ? 9f : 4.2f);
            for (int i = 0; i < 4; i++)
            {
                var leg = a.Legs[i];
                if (leg == null || leg.parent == null) continue;
                float ph = (i == 0 || i == 3) ? 0f : Mathf.PI;
                float ang = Mathf.Sin(a.Gait + ph) * amp;
                var axis = leg.parent.InverseTransformDirection(a.Root.right);
                var want = Quaternion.AngleAxis(ang, axis) * a.LegBase[i];
                leg.localRotation = Quaternion.Slerp(leg.localRotation, want, dt * 12f);
            }
            if (speed > 2f) a.Root.localPosition += Vector3.up * Mathf.Abs(Mathf.Sin(a.Gait)) * 0.12f * a.Scale;   // galope sobe e desce
            if (a.Head != null && a.Head.parent != null)
            {
                float want = a.Mode switch
                {
                    Mode.Graze => 58f + Mathf.Sin(t * 1.7f + a.Gait) * 4f,   // focinho no capim, mastigando
                    Mode.Look => -6f,
                    Mode.Walk => 14f,
                    _ => -12f,                                                 // correndo: cabeça erguida
                };
                a.HeadPitch = Mathf.Lerp(a.HeadPitch, want, dt * 3f);
                var axis = a.Head.parent.InverseTransformDirection(a.Root.right);
                a.Head.localRotation = Quaternion.AngleAxis(a.HeadPitch, axis) * a.HeadBase;
            }
        }
    }
}
