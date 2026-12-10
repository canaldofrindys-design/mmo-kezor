using System.Collections.Generic;
using Kezor.Core.Net;
using Kezor.Core.World;
using UnityEngine;

namespace Kezor.Client
{
    /// <summary>
    /// Revoadas de morcegos (modelo do Blender, kezor_morcego.py) nos salões grandes da Cripta e das Catacumbas: cada morcego
    /// voa em laços tortos perto do alto das paredes, batendo as asas sem parar, e a revoada se agita (mais rápida e mais baixa)
    /// quando um jogador passa por baixo. Só enfeite do cliente: nada aqui conversa com o servidor. Os salões e os laços saem
    /// de uma seed fixa, então todo mundo vê as revoadas no mesmo canto.
    /// </summary>
    public sealed class BatSwarm : MonoBehaviour
    {
        private sealed class Bat
        {
            public Transform Root = null!;
            public Transform? WingL, WingR;
            public Quaternion BaseL, BaseR;
            public int Swarm;
            public float Rx, Rz, Height, Speed, Phase, Wobble, FlapRate;
            public Vector3 LastPos;
        }

        private sealed class Swarm
        {
            public Vector3 Center;
            public float HalfW, HalfD, Excite;
        }

        // números da revoada (metros, segundos)
        private const float StartleMargin = 2.5f, ExciteDecay = 0.35f, AnimateRange = 80f;

        private readonly List<Bat> _bats = new List<Bat>();
        private readonly List<Swarm> _swarms = new List<Swarm>();

        /// <summary>Monta as revoadas nos salões de pelo menos 12 × 12 m. Sem o FBX do morcego ou fora das masmorras, não faz nada.</summary>
        public static BatSwarm? Build(Transform parent, MapDefinition map)
        {
            if (map.Id != MapDefinition.CryptId && map.Id != MapDefinition.CatacombsId) return null;
            if (ModelLibrary.Prefab("Environment/Morcego") == null) return null;
            var rnd = new System.Random(map.Id * 271 + 9);
            BatSwarm? swarm = null;
            int halls = 0;
            foreach (var f in map.Floors)
            {
                float w = f.X1 - f.X0, d = f.Z1 - f.Z0;
                if (w < 12f || d < 12f || rnd.NextDouble() < 0.35) continue;
                if (halls++ >= 6) break;
                if (swarm == null)
                {
                    var go = new GameObject("Morcegos");
                    go.transform.SetParent(parent, false);
                    swarm = go.AddComponent<BatSwarm>();
                }
                var s = new Swarm
                {
                    Center = new Vector3((f.X0 + f.X1) * 0.5f, 0f, (f.Z0 + f.Z1) * 0.5f),
                    HalfW = w * 0.5f - 2.5f, HalfD = d * 0.5f - 2.5f,
                };
                swarm._swarms.Add(s);
                int n = 3 + rnd.Next(4);
                for (int i = 0; i < n; i++) swarm.Add(swarm._swarms.Count - 1, s, rnd);
            }
            return swarm;
        }

        private void Add(int index, Swarm s, System.Random rnd)
        {
            var go = ModelLibrary.Instantiate("Environment/Morcego", "Morcego", transform);
            if (go == null) return;
            var b = new Bat
            {
                Root = go.transform,
                Swarm = index,
                Rx = Mathf.Min(s.HalfW, 2f + (float)rnd.NextDouble() * 4f),
                Rz = Mathf.Min(s.HalfD, 2f + (float)rnd.NextDouble() * 4f),
                Height = 2.6f + (float)rnd.NextDouble() * 1.1f,
                Speed = (0.7f + (float)rnd.NextDouble() * 0.5f) * (rnd.NextDouble() < 0.5 ? 1f : -1f),
                Phase = (float)rnd.NextDouble() * Mathf.PI * 2f,
                Wobble = 0.6f + (float)rnd.NextDouble() * 0.8f,
                FlapRate = 16f + (float)rnd.NextDouble() * 6f,
            };
            go.transform.localScale = Vector3.one * (0.9f + (float)rnd.NextDouble() * 0.3f);
            b.WingL = Find(go.transform, "AsaE");
            b.WingR = Find(go.transform, "AsaD");
            if (b.WingL != null) b.BaseL = b.WingL.localRotation;
            if (b.WingR != null) b.BaseR = b.WingR.localRotation;
            b.LastPos = Position(b, s, 0f, 0f);
            go.transform.localPosition = b.LastPos;
            _bats.Add(b);
        }

        private static Transform? Find(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform ch in t) { var r = Find(ch, name); if (r != null) return r; }
            return null;
        }

        /// <summary>Laço torto (Lissajous 1:2 com ruído) em volta do centro do salão; agitada, a revoada desce e aperta.</summary>
        private static Vector3 Position(Bat b, Swarm s, float t, float excite)
        {
            float a = b.Phase + t * b.Speed * (1f + excite * 1.4f);
            float jx = (Mathf.PerlinNoise(b.Phase * 7f, t * 0.6f) - 0.5f) * 2f * b.Wobble;
            float jz = (Mathf.PerlinNoise(t * 0.6f, b.Phase * 5f) - 0.5f) * 2f * b.Wobble;
            float k = 1f - excite * 0.35f;
            float x = s.Center.x + Mathf.Clamp(Mathf.Sin(a) * b.Rx * k + jx, -s.HalfW, s.HalfW);
            float z = s.Center.z + Mathf.Clamp(Mathf.Sin(a * 2f + b.Phase) * b.Rz * k + jz, -s.HalfD, s.HalfD);
            float y = b.Height - excite * 0.9f + Mathf.Sin(t * 2.3f + b.Phase * 3f) * 0.35f;
            return new Vector3(x, y, z);
        }

        private void Update()
        {
            float t = Time.time, dt = Mathf.Min(Time.deltaTime, 0.1f);
            var game = KezorGame.Instance;
            foreach (var s in _swarms)
            {
                bool near = false;
                if (game != null)
                    foreach (var e in game.State.Entities.Values)
                        if (e.Kind == EntityKind.Player && Mathf.Abs(e.X - s.Center.x) < s.HalfW + StartleMargin
                            && Mathf.Abs(e.Z - s.Center.z) < s.HalfD + StartleMargin) { near = true; break; }   // jogador dentro do salão
                s.Excite = near ? Mathf.Min(1f, s.Excite + dt * 2.5f) : Mathf.Max(0f, s.Excite - dt * ExciteDecay);
            }
            var cam = Camera.main;
            Vector3 camPos = cam != null ? cam.transform.position : Vector3.zero;
            foreach (var b in _bats)
            {
                var s = _swarms[b.Swarm];
                var pos = Position(b, s, t, s.Excite);
                var vel = pos - b.LastPos;
                b.LastPos = pos;
                b.Root.localPosition = pos;
                if (vel.sqrMagnitude > 1e-6f)
                {
                    var flat = new Vector3(vel.x, 0f, vel.z);
                    if (flat.sqrMagnitude > 1e-6f)
                    {
                        // frente do modelo = +Z; inclina na curva e sobe/desce o bico com o movimento
                        float bank = Mathf.Clamp(Vector3.SignedAngle(b.Root.forward, flat, Vector3.up) * 6f, -40f, 40f);
                        var look = Quaternion.LookRotation(flat.normalized + Vector3.up * Mathf.Clamp(vel.y / Mathf.Max(dt, 1e-3f) * 0.1f, -0.4f, 0.4f));
                        b.Root.localRotation = Quaternion.Slerp(b.Root.localRotation, look * Quaternion.AngleAxis(-bank, Vector3.forward), dt * 8f);
                    }
                }
                if (cam != null && (pos - camPos).sqrMagnitude > AnimateRange * AnimateRange) continue;
                float flap = Mathf.Sin(t * b.FlapRate * (1f + s.Excite * 0.4f) + b.Phase) * 48f + 8f;
                Flap(b.Root, b.WingL, b.BaseL, flap);
                Flap(b.Root, b.WingR, b.BaseR, -flap);
            }
        }

        private static void Flap(Transform root, Transform? wing, Quaternion baseRot, float deg)
        {
            if (wing == null || wing.parent == null) return;
            var axis = wing.parent.InverseTransformDirection(root.forward);   // eixo focinho-cauda, no espaço do pai da asa
            wing.localRotation = Quaternion.AngleAxis(deg, axis) * baseRot;
        }
    }
}
