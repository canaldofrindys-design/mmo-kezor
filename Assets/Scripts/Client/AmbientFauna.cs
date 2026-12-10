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
    /// do Vale); o resto segue o relógio e os jogadores de cada cliente.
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
            public bool Rabbit;
            public Vector2 Home, Pos, Target, Dir = Vector2.up;
            public Mode Mode;
            public float Until, Speed, Gait, HeadPitch, Scale;
            public System.Random Rnd = null!;
        }

        // números do comportamento (metros, segundos, m/s)
        private const float DeerWalk = 1.0f, DeerRun = 7.5f, HareWalk = 0.9f, HareRun = 6f;
        private const float DeerAlert = 11f, HareAlert = 7f, CalmDistance = 22f, Roam = 9f;
        private const float AnimateRange = 95f;

        private readonly List<Animal> _animals = new List<Animal>();
        private readonly List<Vector2> _players = new List<Vector2>();

        /// <summary>Monta as manadas no Vale. Sem os FBX (Cervo, Corca, Coelho) ou em outro mapa, não faz nada.</summary>
        public static AmbientFauna? Build(Transform parent, MapDefinition map)
        {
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

        private void Add(string model, Vector2 p, bool rabbit, int seed)
        {
            var go = ModelLibrary.Instantiate(model, rabbit ? "Coelho" : "Cervo", transform);
            if (go == null) return;
            var a = new Animal { Root = go.transform, Rabbit = rabbit, Home = p, Pos = p, Target = p, Rnd = new System.Random(seed) };
            a.Scale = rabbit ? 0.9f + (float)a.Rnd.NextDouble() * 0.3f : 0.92f + (float)a.Rnd.NextDouble() * 0.16f;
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
            float alert = a.Rabbit ? HareAlert : DeerAlert;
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
                a.Speed = a.Rabbit ? HareRun : DeerRun;
                return;
            }
            if (a.Mode == Mode.Flee)
            {
                if (t < a.Until || dist < CalmDistance) return;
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
                a.Speed = a.Rabbit ? HareWalk : DeerWalk;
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
