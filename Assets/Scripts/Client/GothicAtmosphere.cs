using System;
using System.Collections.Generic;
using Kezor.Core.Visual;
using Kezor.Core.World;
using UnityEngine;

namespace Kezor.Client
{
    /// <summary>
    /// Ar do mapa gótico (só visual): névoa rasteira em camadas que segue o foco da câmera, poças de luz quente no chão
    /// embaixo de cada lampião, vela e braseiro do kit, feixes de luar inclinados sobre as ruínas e mausoléus, e morcegos
    /// circulando no alto. Usa o shader Kezor/Fx (fumaça com alfa para a névoa; brilho somado para luz e feixes).
    /// </summary>
    public sealed class GothicAtmosphere : MonoBehaviour
    {
        private ParticleSystem? _fog, _bats;

        /// <summary>Quanto de névoa rasteira, feixe e morcego cada mapa tem.</summary>
        private struct Settings { public float Fog, FogSize, Shaft, Pools; public bool Bats; public Color ShaftColor; }

        private static Settings For(MapDefinition map)
        {
            var moon = KezorLook.Hex(KezorPalette.LuzEFogo.LuarPontual);
            var warm = KezorLook.Hex(KezorPalette.LuzEFogo.Janela);
            switch (map.ArtId)
            {
                case MapDefinition.SwampId:
                case MapDefinition.GloomMarshId: return new Settings { Fog = 1.0f, FogSize = 14f, Shaft = 0.9f, Pools = 1f, Bats = true, ShaftColor = moon };
                case MapDefinition.CryptId:
                case MapDefinition.CatacombsId:
                case MapDefinition.BrokenCitadelId: return new Settings { Fog = 0.45f, FogSize = 8f, Shaft = 1.1f, Pools = 1.1f, Bats = false, ShaftColor = map.ArtId == MapDefinition.CryptId ? moon : warm };
                case MapDefinition.EscarpId:
                case MapDefinition.FrostPeakId: return new Settings { Fog = 0.7f, FogSize = 16f, Shaft = 0.6f, Pools = 0.9f, Bats = false, ShaftColor = moon };
                case MapDefinition.SaltDunesId: return new Settings { Fog = 0.35f, FogSize = 16f, Shaft = 0.5f, Pools = 0.8f, Bats = false, ShaftColor = warm };
                case MapDefinition.ArenaId:
                case MapDefinition.VigilId:
                case MapDefinition.FortressId: return new Settings { Fog = 0.5f, FogSize = 12f, Shaft = 0.6f, Pools = 1f, Bats = true, ShaftColor = warm };
                default: return new Settings { Fog = KezorLook.Day ? 0.35f : 0.85f, FogSize = 13f, Shaft = KezorLook.Day ? 0.3f : 1f, Pools = KezorLook.Day ? 0.4f : 1f, Bats = !KezorLook.Day, ShaftColor = moon };
            }
        }

        public static GothicAtmosphere Build(Transform parent, MapDefinition map, IReadOnlyList<(Vector3 pos, Color col, float r)> lights,
                                             IReadOnlyList<Vector3> shafts, Func<float, float, float> height)
        {
            var go = new GameObject("Atmosfera gótica");
            go.transform.SetParent(parent, false);
            var at = go.AddComponent<GothicAtmosphere>();
            var s = For(map);
            if (s.Pools > 0f && lights.Count > 0) LightPools(go.transform, lights, s.Pools, height, map.Floors.Count > 0);
            if (s.Shaft > 0f && shafts.Count > 0) Shafts(go.transform, shafts, s, height, map.Floors.Count > 0);
            if (s.Fog > 0f) at._fog = GroundFog(go.transform, map, s);
            if (s.Bats) at._bats = Bats(go.transform);
            return at;
        }

        // ---------------------------------------------------------------- poças de luz
        private static void LightPools(Transform parent, IReadOnlyList<(Vector3 pos, Color col, float r)> lights, float k, Func<float, float, float> height, bool flat)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var uv = new List<Vector2>(); var t = new List<int>();
            foreach (var (pos, col, r) in lights)
            {
                float y = (flat ? 0f : height(pos.x, pos.z)) + 0.07f;
                float h = Mathf.Clamp(r * 0.75f, 2f, 7f);
                var cc = col * 0.55f; cc.a = 0.22f * k;
                Quad(v, c, uv, t, new Vector3(pos.x, y, pos.z), new Vector3(h, 0, 0), new Vector3(0, 0, h), cc);
                var core = col; core.a = 0.18f * k;
                Quad(v, c, uv, t, new Vector3(pos.x, y + 0.01f, pos.z), new Vector3(h * 0.4f, 0, 0), new Vector3(0, 0, h * 0.4f), core);
            }
            Make(parent, "Poças de luz", v, c, uv, t, SkillVfx.Mat(SkillVfx.Look.Glow, 1.2f));
        }

        // ---------------------------------------------------------------- feixes de luar
        private static void Shafts(Transform parent, IReadOnlyList<Vector3> pts, Settings s, Func<float, float, float> height, bool dungeon)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var uv = new List<Vector2>(); var t = new List<int>();
            var dir = (Quaternion.Euler(dungeon ? 78f : 58f, -35f, 0) * Vector3.forward).normalized;   // de onde a luz vem (o luar)
            int n = 0;
            foreach (var p0 in pts)
            {
                if (n++ >= 28) break;
                float y = dungeon ? 0f : height(p0.x, p0.z);
                var foot = new Vector3(p0.x, y, p0.z);
                float len = dungeon ? 9f : 16f, w = dungeon ? 2.6f : 3.6f;
                var top = foot - dir * len;
                var bottomCol = s.ShaftColor; bottomCol.a = 0.075f * s.Shaft;
                var topCol = s.ShaftColor; topCol.a = 0f;
                foreach (var yaw in new[] { 0f, 90f })
                {
                    var across = Quaternion.Euler(0, yaw + 45f, 0) * Vector3.right * (w * 0.5f);
                    int b = v.Count;
                    v.Add(foot - across); v.Add(foot + across); v.Add(top + across * 1.6f); v.Add(top - across * 1.6f);
                    c.Add(bottomCol); c.Add(bottomCol); c.Add(topCol); c.Add(topCol);
                    uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(1, 0));
                    t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
                }
                // poça fria embaixo do feixe
                var pool = s.ShaftColor; pool.a = 0.12f * s.Shaft;
                Quad(v, c, uv, t, foot + Vector3.up * 0.06f, new Vector3(w * 0.9f, 0, 0), new Vector3(0, 0, w * 0.9f), pool);
            }
            Make(parent, "Feixes de luar", v, c, uv, t, SkillVfx.Mat(SkillVfx.Look.Streak, 1.4f));
        }

        private static void Quad(List<Vector3> v, List<Color> c, List<Vector2> uv, List<int> t, Vector3 center, Vector3 ax, Vector3 az, Color col)
        {
            int b = v.Count;
            v.Add(center - ax - az); v.Add(center - ax + az); v.Add(center + ax + az); v.Add(center + ax - az);
            for (int i = 0; i < 4; i++) c.Add(col);
            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(1, 0));
            t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
        }

        private static void Make(Transform parent, string name, List<Vector3> v, List<Color> c, List<Vector2> uv, List<int> t, Material mat)
        {
            if (v.Count == 0) return;
            var m = new Mesh { name = name };
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v); m.SetColors(c); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        // ---------------------------------------------------------------- névoa rasteira
        private static ParticleSystem GroundFog(Transform parent, MapDefinition map, Settings s)
        {
            var go = new GameObject("Névoa rasteira");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var amb = KezorPalette.Ambiences[AmbienceKey(map.ArtId)];
            var fog = Color.Lerp(KezorLook.Hex(amb.Fog), KezorLook.Hex(amb.Sky), 0.55f);
            var main = ps.main;
            main.loop = true; main.duration = 4f; main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(14f, 22f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(s.FogSize * 0.7f, s.FogSize * 1.3f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var c0 = fog; c0.a = 0.20f * s.Fog; var c1 = fog * 1.15f; c1.a = 0.32f * s.Fog;
            main.startColor = new ParticleSystem.MinMaxGradient(c0, c1);
            main.maxParticles = 90;
            var em = ps.emission; em.rateOverTime = 4.2f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(70f, 0.8f, 70f);
            shape.position = new Vector3(0, 0.9f, 0);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.15f, 0.45f); vel.y = new ParticleSystem.MinMaxCurve(0f, 0f); vel.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.25f);
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.8f, 1, 1.25f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = SkillVfx.Mat(SkillVfx.Look.Smoke);
            r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortingFudge = 10f;
            ps.Play();
            return ps;
        }

        private static string AmbienceKey(int artId) => artId switch
        {
            MapDefinition.SwampId => "pantano", MapDefinition.CryptId => "cripta", MapDefinition.EscarpId => "escarpa",
            MapDefinition.CatacombsId => "catacumbas", MapDefinition.FrostPeakId => "pico", MapDefinition.SaltDunesId => "dunas",
            MapDefinition.GloomMarshId => "lugubre", MapDefinition.BrokenCitadelId => "cidadela", MapDefinition.VigilId => "vigilia",
            MapDefinition.FortressId => "fortaleza", MapDefinition.ArenaId => "arena",
            _ => KezorLook.Day ? "vale_dia" : "vale_noite",
        };

        // ---------------------------------------------------------------- morcegos
        private static Mesh? _bat;
        private static Mesh BatMesh
        {
            get
            {
                if (_bat != null) return _bat;
                var b = new MeshBuilder();
                var dark = KezorLook.Hex(KezorPalette.Interface.Carvao[1]);
                b.Ico(Vector3.zero, new Vector3(0.12f, 0.1f, 0.22f), dark);
                foreach (var s in new[] { -1f, 1f })
                {
                    var root = new Vector3(s * 0.08f, 0, 0);
                    var tip = new Vector3(s * 0.75f, 0.12f, -0.05f);
                    var mid = new Vector3(s * 0.4f, 0.05f, -0.22f);
                    var back = new Vector3(s * 0.12f, 0, -0.2f);
                    b.Tri(root, tip, mid, dark); b.Tri(root, mid, tip, dark);
                    b.Tri(root, mid, back, dark); b.Tri(root, back, mid, dark);
                    b.Tri(root, new Vector3(s * 0.4f, 0.02f, 0.12f), tip, dark); b.Tri(root, tip, new Vector3(s * 0.4f, 0.02f, 0.12f), dark);
                }
                _bat = b.ToMesh("Morcego");
                return _bat;
            }
        }

        private static ParticleSystem Bats(Transform parent)
        {
            var go = new GameObject("Morcegos");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.duration = 6f; main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(10f, 16f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.7f, 1.1f);
            main.startRotation3D = true;
            main.startColor = Color.white;
            main.maxParticles = 14;
            var em = ps.emission; em.rateOverTime = 1f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = 16f; shape.radiusThickness = 0.4f;
            shape.rotation = new Vector3(-90, 0, 0); shape.position = new Vector3(0, 11f, 0);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local;
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            vel.radial = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 1.2f; noise.frequency = 0.4f; noise.scrollSpeed = 0.3f;
            var sol = ps.sizeOverLifetime; sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0), new Keyframe(0.1f, 1), new Keyframe(0.9f, 1), new Keyframe(1, 0)));
            var rol = ps.rotationOverLifetime; rol.enabled = true; rol.separateAxes = true;
            rol.x = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f); rol.y = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f); rol.z = new ParticleSystem.MinMaxCurve(-3f, 3f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = KezorLook.Material;
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = BatMesh;
            r.alignment = ParticleSystemRenderSpace.World;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }

        private void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            var ray = new Ray(cam.transform.position, cam.transform.forward);
            if (Mathf.Abs(ray.direction.y) < 0.05f) return;
            var focus = ray.origin + ray.direction * (-(ray.origin.y) / ray.direction.y);
            focus.y = WorldBuilder.Height(focus.x, focus.z);
            if (_fog != null) _fog.transform.position = focus;   // espaço do mundo: as camadas que já nasceram ficam onde estão
            if (_bats != null) _bats.transform.position = focus;
        }

        /// <summary>Põe a névoa e os morcegos num ponto (capturas de prévia no editor, sem câmera principal).</summary>
        public static void FocusAll(GameObject root, Vector3 focus)
        {
            foreach (var at in root.GetComponentsInChildren<GothicAtmosphere>())
            {
                if (at._fog != null) at._fog.transform.position = focus;
                if (at._bats != null) at._bats.transform.position = focus;
            }
        }
    }
}
