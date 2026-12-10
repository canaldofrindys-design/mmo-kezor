using System.Collections.Generic;
using UnityEngine;
using Kezor.Core.Combat;

namespace Kezor.Client
{
    /// <summary>Efeitos visuais simples (somente cliente): projéteis, anéis de área, colunas de level up e números de dano.</summary>
    public sealed class Effects : MonoBehaviour
    {
        public struct Floater { public Vector3 Pos; public string Text; public Color Color; public float T; public float Size; }
        public readonly List<Floater> Floaters = new List<Floater>();
        private static Mesh? _orb, _ring, _column, _arrow;
        private static readonly Color G = new Color(1, 1, 1, 0); // branco emissivo; a cor vem do _Tint

        private static Mesh Orb => _orb != null ? _orb : (_orb = Build(b => b.Ico(Vector3.zero, Vector3.one * 0.18f, G)));
        private static Mesh Ring => _ring != null ? _ring : (_ring = Build(b => b.Ring(Vector3.zero, 0.85f, 1f, 24, G)));
        private static Mesh Column => _column != null ? _column : (_column = Build(b => b.Cylinder(Vector3.zero, 0.7f, 0.5f, 3f, 8, G)));
        private static Mesh Arrow => _arrow != null ? _arrow : (_arrow = Build(b => { b.Box(Vector3.zero, new Vector3(0.04f, 0.04f, 0.7f), G); b.Gem(new Vector3(0, 0, 0.38f), 0.07f, 0.07f, G); }));
        private static Mesh Build(System.Action<MeshBuilder> f) { var b = new MeshBuilder(); f(b); return b.ToMesh("fx"); }

        private GameObject Spawn(Mesh mesh, Color glow, Vector3 pos)
        {
            var go = KezorLook.MakeObject("fx", mesh, transform);
            go.transform.position = pos;
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor(KezorLook.TintId, glow);
            mpb.SetFloat(KezorLook.FlashId, 0.35f);
            go.GetComponent<Renderer>().SetPropertyBlock(mpb);
            return go;
        }

        public void Projectile(Vector3 from, Vector3 to, bool arrow, Color color)
        {
            var go = Spawn(arrow ? Arrow : Orb, color, from);
            StartCoroutine(Fly(go.transform, from, to, arrow ? 0.18f : 0.28f));
        }

        private System.Collections.IEnumerator Fly(Transform t, Vector3 a, Vector3 b, float dur)
        {
            for (float x = 0; x < 1f; x += Time.deltaTime / dur)
            {
                if (t == null) yield break;
                var p = Vector3.Lerp(a, b, x) + Vector3.up * Mathf.Sin(x * Mathf.PI) * 0.6f;
                if ((b - a).sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(b - a);
                t.position = p;
                yield return null;
            }
            if (t != null) Destroy(t.gameObject);
        }

        public void AreaRing(Vector3 pos, float radius, Color color)
        {
            var go = Spawn(Ring, color, pos + Vector3.up * 0.1f);
            StartCoroutine(Grow(go.transform, radius, 0.45f));
        }

        private System.Collections.IEnumerator Grow(Transform t, float radius, float dur)
        {
            for (float x = 0; x < 1f; x += Time.deltaTime / dur)
            {
                if (t == null) yield break;
                float r = Mathf.Lerp(0.2f, radius, Mathf.Sqrt(x));
                t.localScale = new Vector3(r, 1, r);
                yield return null;
            }
            if (t != null) Destroy(t.gameObject);
        }

        private static Mesh? _claw;
        /// <summary>Três riscos de garra, finos e levemente curvos, num plano vertical.</summary>
        private static Mesh Claw => _claw != null ? _claw : (_claw = Build(b =>
        {
            for (int i = -1; i <= 1; i++)
                for (int k = 0; k < 4; k++)
                {   // cada risco é feito de 4 gomos que afinam nas pontas
                    float u = (k - 1.5f) / 2f, w = 0.05f * (1f - Mathf.Abs(u) * 0.6f);
                    b.Box(new Vector3(i * 0.17f + u * 0.12f, u * 0.32f, -u * u * 0.08f), new Vector3(w, 0.2f, 0.02f), G);
                }
        }));

        /// <summary>
        /// Golpe de monstro no alvo: marcas de garra que rasgam na diagonal e somem. <paramref name="size"/> cresce
        /// com o tamanho do bicho (chefes deixam marcas enormes).
        /// </summary>
        public void ClawSlash(Vector3 pos, Vector3 from, Color color, float size)
        {
            var dir = pos - from; dir.y = 0;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.forward;
            var go = Spawn(Claw, color, pos);
            go.transform.rotation = Quaternion.LookRotation(dir.normalized) * Quaternion.Euler(0, 0, Random.Range(-40f, -20f) * (Random.value < 0.5f ? 1f : -1f));
            StartCoroutine(Rake(go.transform, size, 0.22f));
        }

        private System.Collections.IEnumerator Rake(Transform t, float size, float dur)
        {
            for (float x = 0; x < 1f; x += Time.deltaTime / dur)
            {
                if (t == null) yield break;
                float grow = Mathf.Min(1f, x * 4f), thin = 1f - Mathf.Max(0f, x - 0.4f) / 0.6f;
                t.localScale = new Vector3(size * thin, size * (0.4f + 0.8f * grow), size);
                yield return null;
            }
            if (t != null) Destroy(t.gameObject);
        }

        public void LevelUp(Vector3 pos)
        {
            var go = Spawn(Column, KezorLook.Hex(Kezor.Core.Visual.KezorPalette.Efeitos.Sagrado[2]), pos);   // não o dourado do +9 (Princípio 2)
            StartCoroutine(Rise(go.transform, 1.2f));
        }

        private System.Collections.IEnumerator Rise(Transform t, float dur)
        {
            var start = t.position;
            for (float x = 0; x < 1f; x += Time.deltaTime / dur)
            {
                if (t == null) yield break;
                t.position = start + Vector3.up * x * 1.5f;
                t.localScale = new Vector3(1f - x * 0.8f, 1f, 1f - x * 0.8f);
                yield return null;
            }
            if (t != null) Destroy(t.gameObject);
        }

        public void Damage(Vector3 pos, HitType type, int dmg, bool onMe)
        {
            string text = type == HitType.Miss ? "Errou" : dmg.ToString();
            Color c = onMe ? new Color(1f, 0.35f, 0.3f) : Color.white;
            float size = 1f;
            switch (type)
            {
                case HitType.Critical: c = new Color(0.45f, 0.75f, 1f); size = 1.25f; break;
                case HitType.Surge: c = new Color(0.4f, 1f, 0.55f); size = 1.35f; text += "!"; break;
                case HitType.Combo: c = new Color(1f, 0.75f, 0.2f); size = 1.6f; text = "COMBO " + text; break;
                case HitType.Miss: c = new Color(0.75f, 0.75f, 0.75f); break;
                case HitType.Dot: c = new Color(0.7f, 1f, 0.35f); size = 0.85f; break;
            }
            Floaters.Add(new Floater { Pos = pos + new Vector3(Random.Range(-0.3f, 0.3f), 0, Random.Range(-0.3f, 0.3f)), Text = text, Color = c, T = 0, Size = size });
        }

        public void Text(Vector3 pos, string text, Color c, float size = 1.2f) => Floaters.Add(new Floater { Pos = pos, Text = text, Color = c, Size = size });

        private void Update()
        {
            for (int i = Floaters.Count - 1; i >= 0; i--)
            {
                var f = Floaters[i];
                f.T += Time.deltaTime;
                f.Pos += Vector3.up * Time.deltaTime * 1.4f;
                if (f.T > 1.1f) Floaters.RemoveAt(i); else Floaters[i] = f;
            }
        }
    }

    /// <summary>
    /// Câmera livre de mundo aberto (movimento-e-camera.md): orbita em volta do herói arrastando o botão direito (ou o do
    /// meio), com giro e inclinação; setas também giram. Roda = zoom de perto (por cima do ombro) até bem longe. Não entra
    /// no chão (raio no terreno e marcha pela altura) e, com o herói andando, volta devagar para as costas dele, a não
    /// ser que o jogador tenha mexido nela há pouco ou desligado isso em Opções. Ângulo, zoom e preferências ficam salvos.
    /// </summary>
    public sealed class IsoCamera : MonoBehaviour
    {
        public Transform? Target;
        public Vector3 OrbitCenter;
        // (as chaves salvas mudaram para todo mundo começar no novo padrão de câmera livre)
        public const float DefaultDistance = 13f, DefaultYaw = 45f, DefaultPitch = 34f;
        public const string PrefYaw = "kz.cam3Yaw", PrefPitch = "kz.cam3Pitch", PrefDist = "kz.cam3Dist",
                            PrefFollow = "kz.camFollow", PrefSens = "kz.camSens", PrefInvert = "kz.camInvert";
        public float Yaw = DefaultYaw, Pitch = DefaultPitch, Distance = DefaultDistance;
        public const float MinDistance = 2.6f, MaxDistance = 40f, MinPitch = 6f, MaxPitch = 82f;
        /// <summary>Arrastar mais que isso (pixels) com o botão direito gira a câmera em vez de usar a skill.</summary>
        public const float DragThreshold = 6f;
        /// <summary>Volta para as costas do herói (graus por segundo no máximo) e o tempo sem mexer antes de começar.</summary>
        public const float FollowRate = 70f, FollowDelay = 1.6f;

        /// <summary>Opções (salvas): voltar para as costas do herói, sensibilidade do mouse e eixo vertical invertido.</summary>
        public static bool AutoFollow = true, InvertY;
        public static float Sensitivity = 1f;

        /// <summary>O botão direito está arrastando a câmera (não é clique de skill).</summary>
        public static bool RightDragging { get; private set; }
        /// <summary>O último aperto do botão direito virou arrasto: ao soltar, não usa a skill.</summary>
        public static bool RightWasDrag { get; private set; }

        private float _wantDistance = DefaultDistance;
        private float _orbitYaw;
        private Vector3 _focus, _lastTarget, _rightFrom;
        private float _saveAt = -1f, _lastManual = -99f, _heroSpeed;
        private bool _rightDown, _middleDown;
        /// <summary>Tempo de suavização do seguir (SmoothDamp), do zoom e da distância quando o terreno empurra.</summary>
        public float FollowSmoothTime = 0.12f, ZoomSmoothTime = 0.14f;
        private Vector3 _followVel;
        private float _zoomVel, _blocked = MaxDistance, _blockedVel;

        private void Awake() { Load(); LoadOptions(); }

        /// <summary>Ângulo e zoom do jogador ficam salvos (valem entre mapas e ao relogar). A tecla Home volta ao padrão.</summary>
        public void Load()
        {
            Yaw = PlayerPrefs.GetFloat(PrefYaw, DefaultYaw);
            Pitch = Mathf.Clamp(PlayerPrefs.GetFloat(PrefPitch, DefaultPitch), MinPitch, MaxPitch);
            _wantDistance = Distance = Mathf.Clamp(PlayerPrefs.GetFloat(PrefDist, DefaultDistance), MinDistance, MaxDistance);
        }

        /// <summary>Lê as opções da câmera (Opções ▸ Câmera).</summary>
        public static void LoadOptions()
        {
            AutoFollow = PlayerPrefs.GetInt(PrefFollow, 1) == 1;
            InvertY = PlayerPrefs.GetInt(PrefInvert, 0) == 1;
            Sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(PrefSens, 1f), 0.3f, 2.5f);
        }

        /// <summary>Grava as opções da câmera.</summary>
        public static void SaveOptions()
        {
            PlayerPrefs.SetInt(PrefFollow, AutoFollow ? 1 : 0);
            PlayerPrefs.SetInt(PrefInvert, InvertY ? 1 : 0);
            PlayerPrefs.SetFloat(PrefSens, Sensitivity);
            PlayerPrefs.Save();
        }

        public void ResetView()
        {
            Yaw = Target != null ? Target.eulerAngles.y : DefaultYaw;   // atrás do herói
            Pitch = DefaultPitch; _wantDistance = DefaultDistance;
            SaveSoon();
        }

        private void SaveSoon() => _saveAt = Time.unscaledTime + 0.5f;

        private void LateUpdate()
        {
            if (_saveAt > 0 && Time.unscaledTime >= _saveAt)
            {
                _saveAt = -1f;
                PlayerPrefs.SetFloat(PrefYaw, Mathf.Repeat(Yaw, 360f)); PlayerPrefs.SetFloat(PrefPitch, Pitch);
                PlayerPrefs.SetFloat(PrefDist, _wantDistance); PlayerPrefs.Save();
            }
            if (Target == null)
            {   // sem personagem (login): passeio cinematográfico com o seu próprio ângulo (não mexe na câmera do jogador)
                KezorLook.SetSeeThroughTarget(Vector3.zero, false);
                RightDragging = false;
                _orbitYaw += Time.deltaTime * 3f;
                float pitch = 20f + Mathf.Sin(Time.time * 0.11f) * 6f;
                var orbit = Quaternion.Euler(pitch, _orbitYaw, 0);
                transform.position = OrbitCenter - orbit * Vector3.forward * (40f + Mathf.Sin(Time.time * 0.07f) * 6f);
                transform.rotation = orbit;
                _focus = OrbitCenter;
                return;
            }
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            OrbitInput(dt);
            FollowBehind(dt);

            // zoom: passos proporcionais à distância (fino de perto, largo de longe)
            float wheel = InputK.Scroll;
            if (Mathf.Abs(wheel) > 0.01f && !KezorGame.PointerOverUi)
            {
                _wantDistance = Mathf.Clamp(_wantDistance * Mathf.Pow(0.88f, wheel), MinDistance, MaxDistance);
                SaveSoon();
            }
            Distance = Mathf.SmoothDamp(Distance, _wantDistance, ref _zoomVel, ZoomSmoothTime);

            // foco: o peito do herói; de perto sobe um pouco (por cima do ombro)
            float close = Mathf.InverseLerp(8f, MinDistance, Distance);
            var aim = Target.position + Vector3.up * Mathf.Lerp(1.1f, 1.6f, close);
            _focus = Vector3.SmoothDamp(_focus, aim, ref _followVel, FollowSmoothTime);

            var rot = Quaternion.Euler(Pitch, Yaw, 0);
            var back = rot * Vector3.back;
            float want = Distance;
            float limit = GroundLimit(_focus, back, want);
            // o terreno puxa a câmera na hora; ao liberar, ela volta devagar
            _blocked = limit < _blocked ? limit : Mathf.SmoothDamp(_blocked, limit, ref _blockedVel, 0.35f);
            float dist = Mathf.Min(want, _blocked);
            var pos = _focus + back * dist;
            float floor = WorldBuilder.Height(pos.x, pos.z) + 0.45f;
            if (pos.y < floor) pos.y = floor;
            transform.position = pos + ShakeOffset();
            transform.rotation = Quaternion.LookRotation(_focus - pos, Vector3.up);
            KezorLook.SetSeeThroughTarget(Target.position + Vector3.up * 1.1f, true); // muralha/casas/árvores na frente viram pontilhado
        }

        /// <summary>Botão direito ou do meio arrastando: giro e inclinação. Setas: giro e inclinação pelo teclado.</summary>
        private void OrbitInput(float dt)
        {
            bool overUi = KezorGame.PointerOverUi;
            if (InputK.MouseDown(1) && !overUi) { _rightDown = true; _rightFrom = InputK.MousePosition; RightWasDrag = false; }
            if (InputK.MouseDown(2) && !overUi) _middleDown = true;
            if (!InputK.MouseHeld(1)) { _rightDown = false; RightDragging = false; }
            if (!InputK.MouseHeld(2)) _middleDown = false;
            if (_rightDown && !RightDragging && (InputK.MousePosition - _rightFrom).sqrMagnitude > DragThreshold * DragThreshold)
            { RightDragging = true; RightWasDrag = true; }

            if (RightDragging || _middleDown)
            {
                float sx = InputK.MouseDeltaX * 4f * Sensitivity, sy = InputK.MouseDeltaY * 3f * Sensitivity * (InvertY ? 1f : -1f);
                if (Mathf.Abs(sx) + Mathf.Abs(sy) > 0.001f)
                {
                    Yaw += sx;
                    Pitch = Mathf.Clamp(Pitch + sy, MinPitch, MaxPitch);
                    _lastManual = Time.time; SaveSoon();
                }
            }
            if (GUIUtility.keyboardControl != 0 || (KezorGame.Instance != null && KezorGame.Instance.ChatFocused) || KeyBinds.Suspended) return;
            float kx = (KeyBinds.Held("camRight") ? 1f : 0f) - (KeyBinds.Held("camLeft") ? 1f : 0f);
            float ky = (KeyBinds.Held("camUp") ? 1f : 0f) - (KeyBinds.Held("camDown") ? 1f : 0f);
            if (kx != 0f || ky != 0f)
            {
                Yaw += kx * 110f * dt;
                Pitch = Mathf.Clamp(Pitch + ky * 60f * dt, MinPitch, MaxPitch);
                _lastManual = Time.time; SaveSoon();
            }
        }

        /// <summary>Herói andando e câmera parada há um tempo: o giro vai, sem pressa, para as costas dele.</summary>
        private void FollowBehind(float dt)
        {
            var p = Target!.position;
            var d = p - _lastTarget; d.y = 0f;
            _lastTarget = p;
            _heroSpeed = Mathf.Lerp(_heroSpeed, d.magnitude / Mathf.Max(dt, 0.0001f), 1f - Mathf.Exp(-6f * dt));
            if (!AutoFollow || RightDragging || _middleDown || Time.time - _lastManual < FollowDelay || _heroSpeed < 2f || d.sqrMagnitude < 1e-6f) return;
            float heading = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float diff = Mathf.DeltaAngle(Yaw, heading);
            if (Mathf.Abs(diff) > 150f) return;   // vindo na direção da câmera: não dá meia-volta sozinha
            float rate = FollowRate * Mathf.Clamp01(_heroSpeed / 6f) * Mathf.Clamp01(Mathf.Abs(diff) / 25f + 0.15f);
            Yaw += Mathf.Clamp(diff, -rate * dt, rate * dt);
        }

        /// <summary>
        /// Até onde a câmera pode ir do foco na direção <paramref name="back"/> sem entrar no chão: raio na camada Ground
        /// (terreno e lajes) e, sem ela, marcha pela função de altura do mapa.
        /// </summary>
        private static float GroundLimit(Vector3 focus, Vector3 back, float want)
        {
            if (WorldBuilder.GroundMask != 0 && Physics.SphereCast(focus, 0.3f, back, out var hit, want, WorldBuilder.GroundMask, QueryTriggerInteraction.Ignore))
                return Mathf.Max(MinDistance * 0.6f, hit.distance - 0.15f);
            for (float t = 1f; t <= want; t += 0.75f)
            {
                var q = focus + back * t;
                if (q.y < WorldBuilder.Height(q.x, q.z) + 0.35f) return Mathf.Max(MinDistance * 0.6f, t - 0.6f);
            }
            return want;
        }

        private static float _shakeAmp, _shakeEnd, _shakeDur = 1f;

        /// <summary>
        /// Tremor da câmera nas skills pesadas (meteoro, golpe no chão, explosões). Só treme se o golpe for perto do
        /// herói; um tremor mais forte substitui o mais fraco que ainda estiver rolando.
        /// </summary>
        public static void Shake(float amplitude, float duration)
        {
            float left = Time.time < _shakeEnd ? _shakeAmp * (_shakeEnd - Time.time) / _shakeDur : 0f;
            if (amplitude < left) return;
            _shakeAmp = amplitude; _shakeDur = Mathf.Max(0.05f, duration); _shakeEnd = Time.time + _shakeDur;
        }

        private static Vector3 ShakeOffset()
        {
            if (Time.time >= _shakeEnd) return Vector3.zero;
            float k = _shakeAmp * (_shakeEnd - Time.time) / _shakeDur, t = Time.time * 38f;
            return new Vector3(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f, Mathf.PerlinNoise(t, t * 0.5f) - 0.5f) * (2f * k);
        }

        public void Snap() => SnapToTarget();

        /// <summary>Encaixa a câmera no herói sem suavização (entrar no mundo, trocar de mapa, teleporte).</summary>
        public void SnapToTarget()
        {
            if (Target == null) return;
            _focus = Target.position + Vector3.up * 1.1f;
            _lastTarget = Target.position;
            _followVel = Vector3.zero; _zoomVel = 0f; _blockedVel = 0f; _blocked = MaxDistance;
            Distance = _wantDistance;
        }
    }
}
