using System.Collections.Generic;
using Kezor.Core.World;
using UnityEngine;

namespace Kezor.Client
{
    /// <summary>
    /// Bandos de corvos (modelo do Blender, kezor_corvo.py) rodeando no alto: sobre os cemitérios góticos, sobre poças dos
    /// pântanos e sobre a Fortaleza; na Escarpa, no Pico e nas Dunas, águias (kezor_aguia.py), mais altas e em círculos largos.
    /// Cada ave gira num círculo próprio, alterna bater de asas e planeio, sobe e desce devagar
    /// e inclina na curva. Só enfeite do cliente: nada aqui conversa com o servidor. As posições saem de seeds fixas, então todo
    /// mundo vê os bandos no mesmo lugar (o bater de asas segue o relógio local).
    /// </summary>
    public sealed class CrowFlock : MonoBehaviour
    {
        private sealed class Crow
        {
            public Transform Root = null!;
            public Transform? WingL, WingR;
            public Quaternion BaseL, BaseR;
            public Vector3 Center;
            public float Radius, Height, Speed, Phase, FlapLen, GlideLen;
            public bool Eagle;
        }

        private readonly List<Crow> _crows = new List<Crow>();

        /// <summary>
        /// Monta os bandos do mapa. Sem o FBX do corvo, ou em mapa fechado (masmorras, eventos), não faz nada. Chame depois da
        /// camada gótica, que define os cemitérios.
        /// </summary>
        public static CrowFlock? Build(Transform parent, MapDefinition map)
        {
            if (map.Floors.Count > 0 || map.Id == MapDefinition.ArenaId || map.Id == MapDefinition.VigilId) return null;
            if (ModelLibrary.Prefab("Environment/Corvo") == null) return null;
            var centers = new List<(Vector3 c, int n)>();
            var rnd = new System.Random(map.Id * 131 + 17);
            int k = 0;
            foreach (var g in WorldBuilder.GothicCemeteries())
            {
                if (k++ >= 3) break;
                centers.Add((new Vector3(g.x, WorldBuilder.Height(g.x, g.y), g.y), 4 + rnd.Next(3)));
            }
            if (map.Id == MapDefinition.SwampId || map.Id == MapDefinition.GloomMarshId)
                for (int i = 0; i < 2 && map.Obstacles.Count > 0; i++)
                {
                    var o = map.Obstacles[rnd.Next(map.Obstacles.Count)];
                    centers.Add((new Vector3(o.X, 0f, o.Z), 3 + rnd.Next(3)));
                }
            if (map.ArtId == MapDefinition.FortressId)
            {
                float c = FortressLayout.Center;
                centers.Add((new Vector3(c, 4f, c), 6));                       // sobre a Torre do Selo, mais alto
                centers.Add((new Vector3(c - 40f, 0f, 30f), 4));              // sobre o campo do cerco, do lado dos portões
            }
            // nos mapas altos e abertos, águias em vez de corvos: menos aves, círculos largos, quase só planando
            bool eagles = (map.Id == MapDefinition.SaltDunesId || map.Id == MapDefinition.EscarpId || map.Id == MapDefinition.FrostPeakId)
                          && ModelLibrary.Prefab("Environment/Aguia") != null;
            if (map.Id == MapDefinition.SaltDunesId || map.Id == MapDefinition.EscarpId || map.Id == MapDefinition.FrostPeakId)
                for (int i = 0; i < 2; i++)
                {
                    float x = map.Size * (0.25f + (float)rnd.NextDouble() * 0.5f), z = map.Size * (0.25f + (float)rnd.NextDouble() * 0.5f);
                    centers.Add((new Vector3(x, WorldBuilder.Height(x, z), z), eagles ? 1 + rnd.Next(2) : 3 + rnd.Next(2)));
                }
            if (centers.Count == 0) return null;

            var go = new GameObject(eagles ? "Águias" : "Corvos");
            go.transform.SetParent(parent, false);
            var flock = go.AddComponent<CrowFlock>();
            foreach (var (c, n) in centers)
                for (int i = 0; i < n; i++)
                    flock.Add(c, rnd, eagles);
            return flock;
        }

        private void Add(Vector3 center, System.Random rnd, bool eagle)
        {
            var go = ModelLibrary.Instantiate(eagle ? "Environment/Aguia" : "Environment/Corvo", eagle ? "Águia" : "Corvo", transform);
            if (go == null) return;
            var c = new Crow
            {
                Root = go.transform,
                Center = center,
                Radius = 5f + (float)rnd.NextDouble() * 8f,
                Height = 9f + (float)rnd.NextDouble() * 6f,
                Speed = (0.32f + (float)rnd.NextDouble() * 0.25f) * (rnd.NextDouble() < 0.8 ? 1f : -1f),   // quase todos no mesmo sentido
                Phase = (float)rnd.NextDouble() * Mathf.PI * 2f,
                FlapLen = 1.4f + (float)rnd.NextDouble() * 1.6f,
                GlideLen = 2f + (float)rnd.NextDouble() * 2.5f,
            };
            go.transform.localScale = Vector3.one * (0.95f + (float)rnd.NextDouble() * 0.25f);
            if (eagle)
            {   // águia: mais alta, círculo largo, devagar, bate as asas pouco e plana muito
                c.Eagle = true;
                c.Radius = 14f + (float)rnd.NextDouble() * 12f;
                c.Height = 18f + (float)rnd.NextDouble() * 8f;
                c.Speed *= 0.45f;
                c.FlapLen = 0.8f + (float)rnd.NextDouble() * 0.6f;
                c.GlideLen = 6f + (float)rnd.NextDouble() * 5f;
            }
            c.WingL = Find(go.transform, "AsaE");
            c.WingR = Find(go.transform, "AsaD");
            if (c.WingL != null) c.BaseL = c.WingL.localRotation;
            if (c.WingR != null) c.BaseR = c.WingR.localRotation;
            _crows.Add(c);
        }

        private static Transform? Find(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform ch in t) { var r = Find(ch, name); if (r != null) return r; }
            return null;
        }

        private void Update()
        {
            float t = Time.time;
            foreach (var c in _crows)
            {
                float a = c.Phase + t * c.Speed;
                float cycle = c.FlapLen + c.GlideLen;
                float ct = Mathf.Repeat(t + c.Phase * 3f, cycle);
                bool flapping = ct < c.FlapLen;
                float y = c.Height + Mathf.Sin(t * 0.35f + c.Phase) * 1.4f;
                var pos = c.Center + new Vector3(Mathf.Cos(a) * c.Radius, y, Mathf.Sin(a) * c.Radius);
                float sign = Mathf.Sign(c.Speed);
                var tangent = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * sign;
                c.Root.localPosition = pos;
                // frente do modelo = +Z; inclina para dentro da curva (mais no planeio)
                c.Root.localRotation = Quaternion.LookRotation(tangent) * Quaternion.AngleAxis((flapping ? 10f : 20f) * sign, Vector3.forward);
                float flap = flapping ? Mathf.Sin(t * (c.Eagle ? 6f : 11f) + c.Phase) * (c.Eagle ? 26f : 38f) + 6f : 7f + Mathf.Sin(t * 1.3f + c.Phase) * 2f;
                Flap(c.Root, c.WingL, c.BaseL, flap);
                Flap(c.Root, c.WingR, c.BaseR, -flap);
            }
        }

        private static void Flap(Transform root, Transform? wing, Quaternion baseRot, float deg)
        {
            if (wing == null || wing.parent == null) return;
            var axis = wing.parent.InverseTransformDirection(root.forward);   // eixo bico-cauda, no espaço do pai da asa
            wing.localRotation = Quaternion.AngleAxis(deg, axis) * baseRot;
        }
    }
}
