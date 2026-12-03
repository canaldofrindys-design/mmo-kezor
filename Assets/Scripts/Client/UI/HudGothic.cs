using UnityEngine;
using UnityEngine.UIElements;

namespace Kezor.Client.UI
{
    /// <summary>
    /// Console gótico da HUD (arte em <c>Resources/UI/Gothic</c>): as medidas abaixo são pixels da imagem
    /// <c>hud_console.png</c> (2172 × 724) e viram pixels de tela multiplicadas por <see cref="Scale"/>.
    /// Trocar a arte do console = medir de novo os furos das orbes e os miolos dos 6 slots.
    /// </summary>
    public static class HudGothicLayout
    {
        /// <summary>Escala do console na tela de referência (1600 × 900): 2172 px viram ~825 px.</summary>
        public const float Scale = 0.38f;
        public const float ImgW = 2172f, ImgH = 724f;
        /// <summary>Centro e raio do furo de vidro das orbes (vida à esquerda, mana à direita).</summary>
        public static readonly Vector3 LifeOrb = new Vector3(252f, 316f, 154f), ManaOrb = new Vector3(1921f, 313f, 154f);
        /// <summary>Canto esquerdo do miolo de cada um dos 6 slots gravados no painel (skills 1–5 e magia ativa).</summary>
        public static readonly float[] SlotX = { 511f, 714f, 915f, 1117f, 1319f, 1520f };
        public const float SlotY = 283f, SlotSize = 150f;
        /// <summary>Trilhos de Vigor (esquerda) e Escudo (direita) sobre o friso de cima do painel.</summary>
        public static readonly Rect VigorRail = new Rect(612f, 222f, 352f, 44f), ShieldRail = new Rect(1208f, 222f, 352f, 44f);
        /// <summary>Barra de experiência embaixo do painel, entre os estandartes das orbes.</summary>
        public static readonly Rect Exp = new Rect(350f, 628f, 1472f, 64f);

        public static float W => ImgW * Scale;
        public static float H => ImgH * Scale;

        /// <summary>Posiciona <paramref name="e"/> em coordenadas da imagem do console, deslocado por <paramref name="ox"/>.</summary>
        public static void Place(VisualElement e, float ox, float x, float y, float w, float h)
        {
            e.style.position = Position.Absolute;
            e.style.left = ox + x * Scale; e.style.top = y * Scale;
            e.style.width = w * Scale; e.style.height = h * Scale;
        }
    }

    /// <summary>
    /// Orbe de Vida / Mana: fundo escuro, líquido pintado (textura recortada em círculo) que sobe e desce com o valor,
    /// brilho na superfície que balança de leve e reflexos do vidro por cima. A moldura é o próprio console, desenhado
    /// por cima desta orbe. Abaixo de 25% (Warn) o líquido pulsa.
    /// </summary>
    public sealed class HudOrb : VisualElement
    {
        public float Fill = 1f;
        public bool Warn;
        private readonly VisualElement _clip, _liquid, _surface;
        private float _shown = 1f;
        private readonly float _phase = Random.value * 6f;

        public HudOrb(string liquid, Color surfaceTint)
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("hudg-orb");
            Kz.El("hudg-orb__bg", this);
            _clip = Kz.El("hudg-orb__clip", this);
            _liquid = Kz.El("hudg-orb__liquid", _clip);
            var tex = Resources.Load<Texture2D>("UI/Gothic/" + liquid);
            if (tex != null) _liquid.style.backgroundImage = new StyleBackground(tex);
            _surface = Kz.El("hudg-orb__surface", this);
            _surface.style.unityBackgroundImageTintColor = surfaceTint;
            Kz.El("hudg-orb__glass", this);
            schedule.Execute(Tick).Every(33);
        }

        private void Tick()
        {
            float h = layout.height;
            if (float.IsNaN(h) || h < 4f) return;
            _shown = Mathf.Lerp(_shown, Mathf.Clamp01(Fill), 0.18f);
            float t = Time.realtimeSinceStartup + _phase;
            float f = _shown;
            bool mid = f > 0.03f && f < 0.97f;
            float level = Mathf.Clamp01(f + (mid ? Mathf.Sin(t * 2.1f) * 0.006f : 0f));

            _liquid.style.height = h;                         // a textura fica parada; só o recorte muda de altura
            _clip.style.height = h * level;

            // brilho da superfície: elipse da largura da corda do círculo naquela altura
            float r = h * 0.5f, y = h * (1f - level), dy = y - r;
            float chord = 2f * Mathf.Sqrt(Mathf.Max(0f, r * r - dy * dy)) * 0.94f;
            _surface.style.display = mid ? DisplayStyle.Flex : DisplayStyle.None;
            float sh = Mathf.Max(6f, h * 0.07f);
            _surface.style.width = chord; _surface.style.height = sh;
            _surface.style.left = r - chord * 0.5f + Mathf.Sin(t * 1.3f) * 1.5f;
            _surface.style.top = y - sh * 0.5f;

            float pulse = Warn ? 0.5f + 0.5f * Mathf.Sin(t * 6f) : 0f;
            _liquid.style.unityBackgroundImageTintColor = Color.Lerp(Color.white, new Color(1f, 0.55f, 0.45f), pulse * 0.6f);
        }
    }

    /// <summary>Trilho fino (Vigor, Escudo): moldura de ferro com pontas, canal escuro e preenchimento colorido.</summary>
    public sealed class HudRail : VisualElement
    {
        public float Fill;
        public readonly Label Text;
        private readonly VisualElement _fill;
        private float _shown = -1f;

        public HudRail(string mod)
        {
            pickingMode = PickingMode.Position;
            AddToClassList("hudg-rail"); AddToClassList(mod);
            var chan = Kz.El("hudg-rail__chan", this);
            _fill = Kz.El("hudg-rail__fill", chan);
            Text = Kz.Text("", "hudg-rail__text", this);
            schedule.Execute(() =>
            {
                float f = Mathf.Clamp01(Fill);
                if (Mathf.Abs(f - _shown) < 0.002f) return;
                _shown = _shown < 0 ? f : Mathf.Lerp(_shown, f, 0.25f);
                _fill.style.width = Length.Percent(_shown * 100f);
            }).Every(33);
        }
    }
}
