using Kezor.Core.World;
using Kezor.Core.Visual;
using UnityEngine;

namespace Kezor.Client
{
    /// <summary>
    /// Partículas de ambiente: vagalumes que acompanham o foco da câmera (Vale à noite, Pântano), brasas subindo dos
    /// braseiros e da forja, poeira de cripta. Usa o material de efeitos (emissivo → bloom).
    /// </summary>
    public sealed class AmbientFx : MonoBehaviour
    {
        private ParticleSystem? _follow;
        private ParticleSystem? _ash;
        private bool _ashOn;
        private static AmbientFx? _current;

        public static AmbientFx Build(Transform parent, MapDefinition map)
        {
            var go = new GameObject("Ambiente (partículas)");
            go.transform.SetParent(parent, false);
            var fx = go.AddComponent<AmbientFx>();
            _current = fx;
            switch (map.Id)
            {
                case MapDefinition.SwampId:
                    fx._follow = Cloud(go.transform, "Vagalumes", KezorLook.Hex("#b8f07a"), 70, new Vector3(46, 3, 46), 0.09f, 0.6f, true);
                    break;
                case MapDefinition.EscarpId:   // neve caindo em volta da câmera
                    fx._follow = Cloud(go.transform, "Neve", KezorLook.Hex("#e8f0ff"), 160, new Vector3(40, 6, 40), 0.06f, 0.5f, false);
                    { var snow = fx._follow.main; snow.gravityModifier = 0.04f; }
                    break;
                case MapDefinition.FrostPeakId:   // nevasca do Pico: mais neve e mais rápida que na Escarpa
                    fx._follow = Cloud(go.transform, "Nevasca", KezorLook.Hex(KezorPalette.PicoGeadaEterna.Gelo), 240, new Vector3(40, 7, 40), 0.06f, 0.9f, false);
                    { var snow = fx._follow.main; snow.gravityModifier = 0.07f; }
                    break;
                case MapDefinition.BrokenCitadelId:   // fagulhas de brasa subindo das rachaduras
                    fx._follow = Cloud(go.transform, "Fagulhas", KezorLook.Hex(KezorPalette.CidadelaPartida.Brasa), 50, new Vector3(34, 4, 34), 0.05f, 0.3f, true);
                    break;
                case MapDefinition.ArenaId:   // poeira da areia do fosso, contra o sol baixo
                    fx._follow = Cloud(go.transform, "Poeira", KezorLook.Hex(KezorPalette.ArenaCrepusculo.Areia[1]), 40, new Vector3(30, 3, 30), 0.05f, 0.35f, false);
                    break;
                case MapDefinition.VigilId:   // brasas da Pira subindo pelo pátio
                    fx._follow = Cloud(go.transform, "Brasas", KezorLook.Hex(KezorPalette.SantuarioVigilia.Chama), 70, new Vector3(36, 5, 36), 0.06f, 0.45f, true);
                    break;
                case MapDefinition.GloomMarshId:   // luzes-fátuas frias, poucas e lentas
                    fx._follow = Cloud(go.transform, "Fátuas", KezorLook.Hex(KezorPalette.PantanoLugubre.Fatua), 40, new Vector3(46, 3, 46), 0.08f, 0.35f, true);
                    break;
                case MapDefinition.SaltDunesId:   // areia e sal levados pelo vento quente
                    fx._follow = Cloud(go.transform, "Areia", KezorLook.Hex(KezorPalette.DunasSalRubro.Areia[1]), 90, new Vector3(44, 3, 44), 0.05f, 1.1f, false);
                    break;
                case MapDefinition.CatacombsId:   // pó de osso e cinza de vela
                    fx._follow = Cloud(go.transform, "Poeira", KezorLook.Hex(KezorPalette.CatacumbasOssario.Brilho), 36, new Vector3(34, 4, 34), 0.05f, 0.22f, false);
                    break;
                case MapDefinition.CryptId:
                    fx._follow = Cloud(go.transform, "Poeira", KezorLook.Hex(KezorPalette.CriptaVidroNegro.Brilho), 40, new Vector3(34, 4, 34), 0.05f, 0.25f, false);
                    break;
                default:
                    fx._follow = Cloud(go.transform, "Vagalumes", KezorLook.Hex("#e8f07a"), 55, new Vector3(52, 2.6f, 52), 0.08f, 0.55f, true);
                    break;
            }
            return fx;
        }

        /// <summary>
        /// Chuva de cinza e brasas caindo em volta da câmera durante a Invasão das Cinzas (guia de arte §2: "a brasa solta
        /// significa ameaça"). Liga e desliga sem recriar nada; o mapa novo começa desligado.
        /// </summary>
        public static void Ashfall(bool on)
        {
            var fx = _current;
            if (fx == null || fx._ashOn == on) return;
            fx._ashOn = on;
            if (on && fx._ash == null) fx._ash = AshCloud(fx.transform);
            if (fx._ash == null) return;
            if (on) fx._ash.Play(true); else fx._ash.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private static ParticleSystem AshCloud(Transform parent)
        {
            // cinza fosca (alfa 1: material aceso pela luz) caindo devagar, com algumas brasas acesas no meio
            var ps = MakePs(parent, "Chuva de cinza", Vector3.zero);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 6f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
            var ash = KezorLook.Hex(KezorPalette.FortalezaCinzarrubra.Cinza);
            var ember = KezorLook.Hex(KezorPalette.LuzEFogo.Brasa); ember.a = 0f;   // alfa < 0,5 = emissivo
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(ash, 0f), new GradientColorKey(ash, 0.85f), new GradientColorKey(ember, 0.86f), new GradientColorKey(ember, 1f) },
                         new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.85f), new GradientAlphaKey(0f, 0.86f), new GradientAlphaKey(0f, 1f) });
            main.startColor = new ParticleSystem.MinMaxGradient(grad) { mode = ParticleSystemGradientMode.RandomColor };
            main.gravityModifier = 0.035f;
            main.maxParticles = 420;
            var em = ps.emission; em.rateOverTime = 60f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(44f, 1f, 44f);
            shape.position = new Vector3(0f, 9f, 0f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.3f, 0.7f); vel.y = new ParticleSystem.MinMaxCurve(-0.6f, -0.3f); vel.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.4f; noise.frequency = 0.3f; noise.scrollSpeed = 0.15f;
            var sol = ps.sizeOverLifetime; sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0), new Keyframe(0.1f, 1), new Keyframe(0.85f, 1), new Keyframe(1, 0)));
            return ps;
        }

        /// <summary>Brasas subindo de um fogo (braseiro, forja, fonte).</summary>
        public static ParticleSystem Embers(Transform parent, Vector3 pos, float radius = 0.3f, float rate = 7f)
        {
            var ps = MakePs(parent, "Brasas", pos);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.08f);
            main.startColor = new ParticleSystem.MinMaxGradient(Emis(KezorLook.Hex("#ffb347")), Emis(KezorLook.Hex("#ff5a1a")));
            main.gravityModifier = -0.05f;
            main.maxParticles = 40;
            var em = ps.emission; em.rateOverTime = rate;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = radius;
            shape.rotation = new Vector3(-90, 0, 0);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.35f; noise.frequency = 0.8f;
            var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0));
            GearFx.UseDiamond(ps, 3f);   // brasa em losango girando, como as faíscas do refino
            ps.Play();
            return ps;
        }

        /// <summary>Fumaça de chaminé: bolinhas cinza low-poly (malha, opacas) que sobem, crescem e somem.</summary>
        public static ParticleSystem Smoke(Transform parent, Vector3 pos, float rate = 2.2f)
        {
            var ps = MakePs(parent, "Fumaça", pos);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 5.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.36f);
            main.startColor = new ParticleSystem.MinMaxGradient(KezorLook.Hex("#7a7670"), KezorLook.Hex("#9a958c"));
            main.startRotation3D = true;
            main.gravityModifier = -0.01f;
            main.maxParticles = 24;
            var em = ps.emission; em.rateOverTime = rate;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 8f; shape.radius = 0.12f;
            shape.rotation = new Vector3(-90, 0, 0);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.15f, 0.35f); vel.y = new ParticleSystem.MinMaxCurve(0f, 0f); vel.z = new ParticleSystem.MinMaxCurve(0.05f, 0.15f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.25f; noise.frequency = 0.4f;
            var sol = ps.sizeOverLifetime; sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.4f), new Keyframe(0.35f, 1.4f), new Keyframe(1f, 0f)));
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = PuffMesh;
            ps.Play();
            return ps;
        }

        private static Mesh? _puff;
        /// <summary>Icosaedro de faces chapadas (estilo low-poly) para a fumaça.</summary>
        private static Mesh PuffMesh
        {
            get
            {
                if (_puff != null) return _puff;
                float t = (1f + Mathf.Sqrt(5f)) / 2f;
                var v = new[]
                {
                    new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                    new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                    new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
                };
                int[] f =
                {
                    0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                    3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1,
                };
                var verts = new Vector3[f.Length]; var tris = new int[f.Length]; var cols = new Color[f.Length];
                for (int i = 0; i < f.Length; i++) { verts[i] = v[f[i]].normalized * 0.5f; tris[i] = i; cols[i] = Color.white; }
                _puff = new Mesh { name = "Puff", vertices = verts, triangles = tris, colors = cols };
                _puff.RecalculateNormals();
                _puff.RecalculateBounds();
                return _puff;
            }
        }

        private static Color Emis(Color c) { c.a = 0f; return c; }

        private static ParticleSystem MakePs(Transform parent, string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.duration = 2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = true;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = GearFx.FxMaterial;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        private static ParticleSystem Cloud(Transform parent, string name, Color c, int count, Vector3 box, float size, float speed, bool blink)
        {
            var ps = MakePs(parent, name, Vector3.zero);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f, speed * 0.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.2f);
            main.startColor = Emis(c);
            main.maxParticles = count * 2;
            var em = ps.emission; em.rateOverTime = count / 6f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = box;
            shape.position = new Vector3(0, box.y * 0.5f + 0.4f, 0);
            var noise = ps.noise; noise.enabled = true; noise.strength = speed; noise.frequency = 0.25f; noise.scrollSpeed = 0.2f;
            var sol = ps.sizeOverLifetime; sol.enabled = true;
            var curve = blink
                ? new AnimationCurve(new Keyframe(0, 0), new Keyframe(0.15f, 1), new Keyframe(0.3f, 0.2f), new Keyframe(0.5f, 1), new Keyframe(0.7f, 0.3f), new Keyframe(0.85f, 1), new Keyframe(1, 0))
                : new AnimationCurve(new Keyframe(0, 0), new Keyframe(0.3f, 1), new Keyframe(1, 0));
            sol.size = new ParticleSystem.MinMaxCurve(1f, curve);
            ps.Play();
            return ps;
        }

        private void LateUpdate()
        {
            if (_follow == null && _ash == null) return;
            var cam = Camera.main;
            if (cam == null) return;
            var ray = new Ray(cam.transform.position, cam.transform.forward);
            if (Mathf.Abs(ray.direction.y) < 0.05f) return;
            var focus = ray.origin + ray.direction * (-(ray.origin.y) / ray.direction.y);
            focus.y = WorldBuilder.Height(focus.x, focus.z);
            if (_follow != null) _follow.transform.position = focus;   // espaço do mundo: as que já nasceram ficam onde estão
            if (_ash != null) _ash.transform.position = focus;
        }
    }
}
