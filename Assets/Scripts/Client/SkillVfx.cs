using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Kezor.Client
{
    /// <summary>
    /// Motor dos efeitos das skills (somente cliente), tudo feito em código: partículas de brilho aditivo, rastros de
    /// lâmina, raios que tremem, projéteis com cauda, marcas no chão (anéis, rachaduras, círculos mágicos), luz pontual
    /// que pisca no impacto e tremor de câmera. As receitas de cada skill ficam em SkillVfx.Recipes.cs.
    /// </summary>
    public sealed partial class SkillVfx : MonoBehaviour
    {
        /// <summary>Forma desenhada pelo shader Kezor/Fx (o número é o _Mode).</summary>
        public enum Look { Glow = 0, Streak = 1, Ring = 2, Star = 3, Shard = 4, Crack = 5, Rune = 6, Smoke = 7 }

        private static Shader? _shader;
        private static bool _shaderTried;
        private static readonly Dictionary<int, Material> _mats = new Dictionary<int, Material>();
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int ModeId = Shader.PropertyToID("_Mode");
        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");

        /// <summary>Material da forma pedida (um por forma e intensidade). Sem o shader (Built-in), usa o de faíscas.</summary>
        public static Material Mat(Look look, float intensity = 3f)
        {
            int key = (int)look * 1000 + Mathf.RoundToInt(intensity * 10f);
            if (_mats.TryGetValue(key, out var m) && m != null) return m;
            if (!_shaderTried)
            {
                _shaderTried = true;
                _shader = Resources.Load<Shader>("Shaders/KezorFx");
                if (_shader == null) _shader = Shader.Find("Kezor/Fx");
                if (_shader != null && !_shader.isSupported) _shader = null;
                if (_shader == null) Debug.LogWarning("[Kezor] Shader Kezor/Fx indisponível; efeitos das skills usam o material de faíscas.");
            }
            if (_shader == null) return GearFx.FxMaterial;
            m = new Material(_shader) { name = "KezorFx " + look, enableInstancing = true, renderQueue = 3000 + (look == Look.Smoke ? 0 : 10) };
            m.SetFloat(ModeId, (float)look);
            m.SetFloat(IntensityId, look == Look.Smoke ? 1f : intensity);
            _mats[key] = m;
            return m;
        }

        private static Vector2 V(float a, float b) => new Vector2(a, b);

        // ================================================================ partículas
        /// <summary>Receita de um emissor de partículas (rajada e/ou fluxo contínuo). Campos com valor padrão razoável.</summary>
        public sealed class Emit
        {
            public Vector3 Pos;
            public Quaternion Rot = Quaternion.identity;
            public Transform? Follow;                    // gruda o emissor em alguém (o herói, o monstro, o projétil)
            public Color A = Color.white, B = Color.white;
            public int Count = 20;                       // rajada inicial
            public float Rate;                           // fluxo contínuo (por segundo) durante Duration
            public float Duration = 0.1f;
            public float Delay;
            public Vector2 Speed = new Vector2(1f, 3f), Size = new Vector2(0.1f, 0.25f), Life = new Vector2(0.3f, 0.7f);
            public Look Look = Look.Glow;
            public float Intensity = 3f;
            public ParticleSystemShapeType Form = ParticleSystemShapeType.Sphere;
            public bool NoShape;
            public float Radius = 0.1f, Angle = 25f, Arc = 360f, Thickness = 1f;
            public Vector3 ShapeRot;                     // giro só da forma de emissão (ex.: cone para cima = (-90,0,0))
            public float Gravity, Drag, Noise, Orbit, Radial, Up;
            public float Stretch;                        // > 0: partícula esticada na direção do movimento
            public bool Flat;                            // deitada no chão (marcas que somem)
            public bool Grow;                            // cresce ao longo da vida (onda, fumaça); senão encolhe
            public bool Pop;                             // nasce pequena, estoura e some (clarões)
            public bool Spin;                            // gira devagar (estrelas, lascas)
            public Mesh? Mesh;                           // partícula de malha (pedras, cristais)
            public bool Solid;                           // malha opaca iluminada (pedra) em vez de brilho
            public bool Local;                           // simula no espaço do emissor (anda junto com ele)
        }

        public ParticleSystem P(Emit e)
        {
            var go = new GameObject("vfx");
            go.transform.SetParent(e.Follow != null ? e.Follow : transform, false);
            go.transform.SetPositionAndRotation(e.Pos, e.Rot);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = Mathf.Max(0.05f, e.Duration);
            main.startDelay = e.Delay;
            main.startLifetime = new ParticleSystem.MinMaxCurve(e.Life.x, e.Life.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(e.Speed.x, e.Speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(e.Size.x, e.Size.y);
            main.startColor = new ParticleSystem.MinMaxGradient(e.A, e.B);
            main.gravityModifier = e.Gravity;
            main.simulationSpace = e.Local ? ParticleSystemSimulationSpace.Local : ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Max(8, e.Count + Mathf.CeilToInt(e.Rate * (e.Duration + e.Life.y)) + 4);
            main.stopAction = ParticleSystemStopAction.Destroy;
            if (e.Mesh != null) { main.startRotation3D = true; main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f); }
            else main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

            var em = ps.emission;
            em.rateOverTime = e.Rate;
            if (e.Count > 0) em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Min(e.Count, short.MaxValue)) });

            var sh = ps.shape;
            sh.enabled = !e.NoShape;
            sh.shapeType = e.Form;
            sh.radius = Mathf.Max(0.001f, e.Radius);
            sh.angle = e.Angle;
            sh.arc = e.Arc;
            sh.radiusThickness = e.Thickness;
            sh.rotation = e.ShapeRot;

            var col = ps.colorOverLifetime;
            col.enabled = e.Mesh == null;   // malha: a cor da partícula vale inteira (alfa < 0,5 = emissivo no shader do cenário)
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                e.Pop || e.Grow
                    ? new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.7f, 0.55f), new GradientAlphaKey(0f, 1f) }
                    : new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            AnimationCurve curve = e.Pop ? new AnimationCurve(new Keyframe(0, 0.2f), new Keyframe(0.18f, 1f), new Keyframe(1f, 1.25f))
                : e.Grow ? new AnimationCurve(new Keyframe(0, 0.35f), new Keyframe(1f, 1.6f))
                : new AnimationCurve(new Keyframe(0, 1f), new Keyframe(0.6f, 0.8f), new Keyframe(1f, 0f));
            sol.size = new ParticleSystem.MinMaxCurve(1f, curve);

            if (e.Orbit != 0f || e.Radial != 0f || e.Up != 0f)
            {
                var vol = ps.velocityOverLifetime;
                vol.enabled = true;
                vol.space = ParticleSystemSimulationSpace.Local;
                vol.x = new ParticleSystem.MinMaxCurve(0f); vol.y = new ParticleSystem.MinMaxCurve(e.Up); vol.z = new ParticleSystem.MinMaxCurve(0f);
                vol.orbitalX = new ParticleSystem.MinMaxCurve(0f); vol.orbitalY = new ParticleSystem.MinMaxCurve(e.Orbit); vol.orbitalZ = new ParticleSystem.MinMaxCurve(0f);
                vol.radial = new ParticleSystem.MinMaxCurve(e.Radial);
            }
            if (e.Drag > 0f)
            {
                var lim = ps.limitVelocityOverLifetime;
                lim.enabled = true;
                lim.limit = new ParticleSystem.MinMaxCurve(1000f);
                lim.drag = new ParticleSystem.MinMaxCurve(e.Drag);
                lim.multiplyDragByParticleSize = false;
                lim.multiplyDragByParticleVelocity = true;
            }
            if (e.Noise > 0f) { var n = ps.noise; n.enabled = true; n.strength = e.Noise; n.frequency = 0.9f; n.scrollSpeed = 0.6f; }
            if (e.Spin || e.Mesh != null)
            {
                var rot = ps.rotationOverLifetime;
                rot.enabled = true;
                if (e.Mesh != null) { rot.separateAxes = true; rot.x = rot.y = rot.z = new ParticleSystem.MinMaxCurve(-6f, 6f); }
                else rot.z = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);
            }

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (e.Mesh != null)
            {
                r.renderMode = ParticleSystemRenderMode.Mesh;
                r.mesh = e.Mesh;
                r.sharedMaterial = e.Solid ? KezorLook.Material : GearFx.FxMaterial;
                if (e.Solid) KezorUrp.Shadows(r);
            }
            else
            {
                r.sharedMaterial = Mat(e.Look, e.Intensity);
                if (e.Stretch > 0f) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = e.Stretch; r.lengthScale = 1.5f; }
                else r.renderMode = e.Flat ? ParticleSystemRenderMode.HorizontalBillboard : ParticleSystemRenderMode.Billboard;
            }
            ps.Play();
            Destroy(go, e.Delay + e.Duration + e.Life.y + 1.5f);   // garantia, caso o stopAction não dispare
            return ps;
        }

        /// <summary>Clarão único (uma partícula grande que estoura e some).</summary>
        public ParticleSystem Flare(Vector3 pos, Color c, float size, float life, Look look = Look.Glow, Transform? follow = null, float delay = 0f, float intensity = 3f) =>
            P(new Emit { Pos = pos, Follow = follow, A = c, B = c, Count = 1, Speed = V(0, 0), Size = V(size, size), Life = V(life, life), Look = look, NoShape = true, Pop = true, Delay = delay, Intensity = intensity, Local = follow != null });

        /// <summary>Faíscas que voam para todo lado e caem.</summary>
        public ParticleSystem Sparks(Vector3 pos, Color a, Color b, int n, float speed, float size = 0.07f, float gravity = 0.6f, float delay = 0f) =>
            P(new Emit { Pos = pos, A = a, B = b, Count = n, Speed = V(speed * 0.4f, speed), Size = V(size * 0.6f, size), Life = V(0.25f, 0.7f), Gravity = gravity, Drag = 1.5f, Stretch = 0.07f, Radius = 0.15f, Delay = delay });

        // ================================================================ marcas no chão
        private static Mesh? _quad;
        private static Mesh Quad
        {
            get
            {
                if (_quad != null) return _quad;
                _quad = new Mesh { name = "fx quad" };
                _quad.vertices = new[] { new Vector3(-1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, 1), new Vector3(1, 0, -1) };
                _quad.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
                _quad.colors = new[] { Color.white, Color.white, Color.white, Color.white };
                _quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                _quad.RecalculateBounds();
                return _quad;
            }
        }

        /// <summary>
        /// Marca deitada no chão (anel que se abre, rachadura, círculo mágico, brilho). Cresce de r0 até r1 e some em
        /// <paramref name="life"/> s; <paramref name="hdr"/> passa de 1 para o bloom pegar; <paramref name="spin"/> em graus/s.
        /// </summary>
        public Transform Decal(Vector3 pos, Color c, float r0, float r1, float life, Look look = Look.Ring, float hdr = 1.5f, float spin = 0f, float delay = 0f, Transform? follow = null, float fadeIn = 0.08f)
        {
            var go = new GameObject("vfx chão");
            go.transform.SetParent(follow != null ? follow : transform, false);
            go.transform.position = pos + Vector3.up * 0.06f;
            go.transform.rotation = Quaternion.Euler(0, UnityEngine.Random.Range(0f, 360f), 0);
            go.AddComponent<MeshFilter>().sharedMesh = Quad;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mat(look, 3f);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            go.transform.localScale = Vector3.one * Mathf.Max(0.01f, r0);
            mr.enabled = delay <= 0f;
            StartCoroutine(DecalRun(go.transform, mr, c, r0, r1, life, hdr, spin, delay, fadeIn));
            return go.transform;
        }

        private IEnumerator DecalRun(Transform t, MeshRenderer mr, Color c, float r0, float r1, float life, float hdr, float spin, float delay, float fadeIn)
        {
            if (delay > 0f) { yield return new WaitForSeconds(delay); if (t == null) yield break; mr.enabled = true; }
            var mpb = new MaterialPropertyBlock();
            for (float x = 0; x < 1f; x += Time.deltaTime / Mathf.Max(0.05f, life))
            {
                if (t == null) yield break;
                float ease = 1f - (1f - x) * (1f - x) * (1f - x);
                t.localScale = Vector3.one * Mathf.Lerp(r0, r1, ease);
                if (spin != 0f) t.Rotate(0, spin * Time.deltaTime, 0, Space.Self);
                float a = Mathf.Min(1f, x * life / Mathf.Max(0.01f, fadeIn)) * (1f - x * x);
                mpb.SetColor(ColorId, new Color(c.r * hdr, c.g * hdr, c.b * hdr, a));
                mr.SetPropertyBlock(mpb);
                yield return null;
            }
            if (t != null) Destroy(t.gameObject);
        }

        // ================================================================ luz
        private int _lights;
        private const int MaxLights = 8;

        /// <summary>Luz pontual que acende no impacto e apaga (ilumina chão, monstros e heróis em volta).</summary>
        public void Flash(Vector3 pos, Color c, float range, float intensity, float life, float delay = 0f, Transform? follow = null)
        {
            if (!KezorUrp.Active || _lights >= MaxLights) return;
            StartCoroutine(FlashRun(pos, c, range, intensity, life, delay, follow));
        }

        private IEnumerator FlashRun(Vector3 pos, Color c, float range, float intensity, float life, float delay, Transform? follow)
        {
            _lights++;
            try
            {
                if (delay > 0f) yield return new WaitForSeconds(delay);
                var go = new GameObject("vfx luz");
                go.transform.SetParent(follow != null ? follow : transform, false);
                go.transform.position = pos;
                var l = go.AddComponent<Light>();
                l.type = LightType.Point; l.shadows = LightShadows.None; l.renderMode = LightRenderMode.ForcePixel;
                l.color = new Color(c.r, c.g, c.b, 1f); l.range = range;
                for (float x = 0; x < 1f; x += Time.deltaTime / Mathf.Max(0.05f, life))
                {
                    if (l == null) yield break;
                    l.intensity = intensity * (x < 0.1f ? x / 0.1f : (1f - x) * (1f - x) / 0.81f);
                    yield return null;
                }
                if (go != null) Destroy(go);
            }
            finally { _lights--; }
        }

        // ================================================================ raio
        /// <summary>Raio em zigue-zague que treme (refaz o traçado várias vezes) e solta galhos.</summary>
        public void Bolt(Vector3 a, Vector3 b, Color c, float width, float life, int branches = 2, float jag = 0.35f, float delay = 0f)
        {
            StartCoroutine(BoltRun(a, b, c, width, life, branches, jag, delay));
        }

        private LineRenderer Line(Color c, float width, Look look = Look.Streak, float intensity = 4f)
        {
            var go = new GameObject("vfx raio");
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = Mat(look, intensity);
            lr.useWorldSpace = true;
            lr.textureMode = LineTextureMode.Stretch;
            lr.alignment = LineAlignment.View;
            lr.numCapVertices = 2;
            lr.widthMultiplier = width;
            lr.startColor = lr.endColor = c;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        private static void Jag(LineRenderer lr, Vector3 a, Vector3 b, float jag)
        {
            int n = Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(a, b) / 0.45f), 4, 24);
            lr.positionCount = n + 1;
            var dir = (b - a).normalized;
            var side = Vector3.Cross(dir, Vector3.up); if (side.sqrMagnitude < 0.01f) side = Vector3.right; side.Normalize();
            var side2 = Vector3.Cross(dir, side);
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n, k = Mathf.Sin(u * Mathf.PI) * jag;
                var off = i == 0 || i == n ? Vector3.zero : (side * UnityEngine.Random.Range(-1f, 1f) + side2 * UnityEngine.Random.Range(-1f, 1f)) * k;
                lr.SetPosition(i, Vector3.Lerp(a, b, u) + off);
            }
        }

        private IEnumerator BoltRun(Vector3 a, Vector3 b, Color c, float width, float life, int branches, float jag, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            var main = Line(c, width, Look.Streak, 5f);
            var core = Line(Color.Lerp(c, Color.white, 0.75f), width * 0.35f, Look.Streak, 6f);
            var subs = new List<(LineRenderer lr, Vector3 from, Vector3 to)>();
            for (int i = 0; i < branches; i++)
            {
                var from = Vector3.Lerp(a, b, UnityEngine.Random.Range(0.25f, 0.75f));
                var to = from + (UnityEngine.Random.onUnitSphere + (b - a).normalized * 0.6f) * Vector3.Distance(a, b) * UnityEngine.Random.Range(0.18f, 0.35f);
                subs.Add((Line(c, width * 0.4f, Look.Streak, 4f), from, to));
            }
            float next = 0f;
            for (float x = 0; x < 1f; x += Time.deltaTime / Mathf.Max(0.05f, life))
            {
                if (main == null) yield break;
                if (Time.time >= next)
                {   // o raio "pisca": redesenha a cada 45 ms
                    next = Time.time + 0.045f;
                    Jag(main, a, b, jag); Jag(core, a, b, jag * 0.35f);
                    foreach (var s in subs) Jag(s.lr, s.from, s.to, jag * 0.6f);
                }
                float k = x < 0.7f ? 1f : (1f - x) / 0.3f;
                float flick = 0.65f + 0.35f * Mathf.PerlinNoise(Time.time * 30f, 0.5f);
                var cc = new Color(c.r, c.g, c.b, k * flick);
                main.startColor = main.endColor = cc;
                core.widthMultiplier = width * 0.35f * k;
                foreach (var s in subs) s.lr.startColor = s.lr.endColor = new Color(c.r, c.g, c.b, k * flick * 0.8f);
                yield return null;
            }
            if (main != null) Destroy(main.gameObject);
            if (core != null) Destroy(core.gameObject);
            foreach (var s in subs) if (s.lr != null) Destroy(s.lr.gameObject);
        }

        /// <summary>Feixe reto (flecha trespassante, estocada) que afina e some.</summary>
        public void Beam(Vector3 a, Vector3 b, Color c, float width, float life, float delay = 0f) => StartCoroutine(BeamRun(a, b, c, width, life, delay));

        private IEnumerator BeamRun(Vector3 a, Vector3 b, Color c, float width, float life, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            var lr = Line(c, width, Look.Streak, 5f);
            lr.positionCount = 2; lr.SetPosition(0, a); lr.SetPosition(1, b);
            lr.widthCurve = new AnimationCurve(new Keyframe(0, 0.3f), new Keyframe(0.15f, 1f), new Keyframe(1f, 0.6f));
            for (float x = 0; x < 1f; x += Time.deltaTime / Mathf.Max(0.05f, life))
            {
                if (lr == null) yield break;
                lr.widthMultiplier = width * (1f - x * 0.85f);
                lr.startColor = lr.endColor = new Color(c.r, c.g, c.b, 1f - x * x);
                yield return null;
            }
            if (lr != null) Destroy(lr.gameObject);
        }

        // ================================================================ rastros (lâminas e projéteis)
        private TrailRenderer AddTrail(GameObject go, Color c, float width, float time, float intensity = 4f)
        {
            var tr = go.AddComponent<TrailRenderer>();
            tr.sharedMaterial = Mat(Look.Streak, intensity);
            tr.time = time;
            tr.minVertexDistance = 0.04f;
            tr.widthMultiplier = width;
            tr.widthCurve = new AnimationCurve(new Keyframe(0, 1f), new Keyframe(0.4f, 0.7f), new Keyframe(1f, 0f));
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.Lerp(c, Color.white, 0.5f), 0f), new GradientColorKey(c, 0.3f), new GradientColorKey(c, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.7f, 0.5f), new GradientAlphaKey(0f, 1f) });
            tr.colorGradient = g;
            tr.textureMode = LineTextureMode.Stretch;
            tr.alignment = LineAlignment.View;
            tr.numCapVertices = 2;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.receiveShadows = false;
            return tr;
        }

        /// <summary>
        /// Rastro de lâmina em arco: a ponta corre de <paramref name="a0"/> a <paramref name="a1"/> graus num círculo de
        /// raio <paramref name="radius"/> no plano XZ de <paramref name="basis"/> (0° = frente). Com
        /// <paramref name="rise"/> a ponta sobe enquanto gira (espiral).
        /// </summary>
        public void Sweep(Vector3 center, Quaternion basis, float radius, float a0, float a1, float dur, Color c, float width, float delay = 0f, float rise = 0f, float trail = 0.22f)
        {
            StartCoroutine(SweepRun(center, basis, radius, a0, a1, dur, c, width, delay, rise, trail));
        }

        private IEnumerator SweepRun(Vector3 center, Quaternion basis, float radius, float a0, float a1, float dur, Color c, float width, float delay, float rise, float trail)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            var go = new GameObject("vfx corte");
            go.transform.SetParent(transform, false);
            Vector3 At(float x)
            {
                float ang = Mathf.Lerp(a0, a1, x) * Mathf.Deg2Rad;
                return center + basis * new Vector3(Mathf.Sin(ang) * radius, rise * x, Mathf.Cos(ang) * radius);
            }
            go.transform.position = At(0);
            var tr = AddTrail(go, c, width, trail);
            for (float x = 0; x < 1f; x += Time.deltaTime / Mathf.Max(0.03f, dur))
            {
                if (go == null) yield break;
                float e = 1f - (1f - x) * (1f - x);   // começa rápido e freia no fim (golpe pesado)
                go.transform.position = At(e);
                yield return null;
            }
            if (go == null) yield break;
            go.transform.position = At(1f);
            Destroy(go, trail + 0.1f);
        }

        /// <summary>
        /// Projétil com cabeça brilhante, cauda de rastro e faíscas. Persegue o alvo vivo (posição atual); faz um arco de
        /// altura <paramref name="arc"/>; ao chegar chama <paramref name="onHit"/> com o ponto de impacto.
        /// </summary>
        public void Missile(Vector3 from, Func<Vector3> to, float dur, Color c, float size, Action<Vector3>? onHit = null, float arc = 0.4f,
            float trailWidth = 0.25f, float trailTime = 0.25f, float sparkRate = 40f, float delay = 0f, float wobble = 0f, Look head = Look.Glow, Mesh? solid = null)
        {
            StartCoroutine(MissileRun(from, to, dur, c, size, onHit, arc, trailWidth, trailTime, sparkRate, delay, wobble, head, solid));
        }

        private IEnumerator MissileRun(Vector3 from, Func<Vector3> to, float dur, Color c, float size, Action<Vector3>? onHit, float arc,
            float trailWidth, float trailTime, float sparkRate, float delay, float wobble, Look head, Mesh? solid)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            var go = new GameObject("vfx projétil");
            go.transform.SetParent(transform, false);
            go.transform.position = from;
            var core = P(new Emit { Pos = from, Follow = go.transform, Local = true, A = c, B = Color.Lerp(c, Color.white, 0.6f), Count = 2, Speed = V(0, 0), Size = V(size, size * 1.3f), Life = V(dur + 0.15f, dur + 0.15f), Look = head, NoShape = true, Spin = head == Look.Star, Intensity = 4f });
            var shell = P(new Emit { Pos = from, Follow = go.transform, Local = true, A = c, B = c, Count = 0, Rate = 30f, Duration = dur, Speed = V(0, 0), Size = V(size * 1.6f, size * 2.2f), Life = V(0.08f, 0.15f), NoShape = true, Intensity = 2f });
            ParticleSystem? sparks = sparkRate > 0f
                ? P(new Emit { Pos = from, Follow = go.transform, A = c, B = Color.Lerp(c, Color.white, 0.5f), Count = 0, Rate = sparkRate, Duration = dur, Speed = V(0.2f, 0.8f), Size = V(size * 0.25f, size * 0.5f), Life = V(0.25f, 0.5f), Radius = size * 0.3f, Drag = 2f, Noise = 0.4f })
                : null;
            Transform? rock = null;
            if (solid != null)
            {
                var r = KezorLook.MakeObject("vfx pedra", solid, go.transform);
                r.transform.localPosition = Vector3.zero;
                rock = r.transform;
            }
            AddTrail(go, c, trailWidth, trailTime);
            Vector3 end = to();
            var side = Vector3.Cross((end - from).normalized, Vector3.up);
            for (float x = 0; x < 1f; x += Time.deltaTime / Mathf.Max(0.03f, dur))
            {
                if (go == null) yield break;
                end = to();
                var p = Vector3.Lerp(from, end, x) + Vector3.up * (Mathf.Sin(x * Mathf.PI) * arc) + side * (Mathf.Sin(x * Mathf.PI * 3f) * wobble * (1f - x));
                if ((p - go.transform.position).sqrMagnitude > 1e-6f) go.transform.rotation = Quaternion.LookRotation(p - go.transform.position);
                go.transform.position = p;
                if (rock != null) rock.Rotate(400f * Time.deltaTime, 250f * Time.deltaTime, 0, Space.Self);
                yield return null;
            }
            if (go == null) yield break;
            go.transform.position = end;
            if (core != null) core.Clear(true);
            if (shell != null) shell.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (sparks != null) sparks.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (rock != null) Destroy(rock.gameObject);
            onHit?.Invoke(end);
            Destroy(go, trailTime + 0.6f);
        }

        // ================================================================ malhas de partícula
        private static Mesh? _rock, _crystal;
        private static readonly Color RockCol = new Color(0.32f, 0.27f, 0.24f, 1f);
        /// <summary>Pedra low-poly opaca (destroços de golpes no chão, meteoro).</summary>
        public static Mesh Rock => _rock != null ? _rock : (_rock = BuildMesh(b => b.Ico(Vector3.zero, Vector3.one * 0.5f, RockCol, 0.25f, 7, new Color(0.45f, 0.38f, 0.33f, 1f))));
        /// <summary>Cristal de gelo (brilho emissivo; a cor vem da partícula).</summary>
        public static Mesh Crystal => _crystal != null ? _crystal : (_crystal = BuildMesh(b => b.Gem(Vector3.zero, 0.25f, 1f, new Color(1, 1, 1, 0))));
        private static Mesh BuildMesh(Action<MeshBuilder> f) { var b = new MeshBuilder(); f(b); return b.ToMesh("vfx"); }

        /// <summary>Treme a câmera se o golpe for perto do herói da tela.</summary>
        public static void ShakeNear(Vector3 pos, float amplitude, float duration)
        {
            var focus = CombatAudio.Focus;
            if (focus == null || (focus.position - pos).sqrMagnitude > 16f * 16f) return;
            IsoCamera.Shake(amplitude, duration);
        }

        private void Later(float delay, Action act) => StartCoroutine(LaterRun(delay, act));
        private static IEnumerator LaterRun(float delay, Action act)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            try { act(); }
            catch (MissingReferenceException) { }   // o alvo morreu e sumiu antes do impacto: só não desenha
            catch (NullReferenceException) { }
        }
    }
}
