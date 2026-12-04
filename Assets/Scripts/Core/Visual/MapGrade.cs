#nullable enable
using Kezor.Core.World;

namespace Kezor.Core.Visual
{
    /// <summary>
    /// Color grading gótico de cada mapa (fica por baixo do <see cref="ScreenMood"/>, que ainda soma morte, Invasão e Forja):
    /// tira cor, sobe o contraste, esfria as sombras (azul-ardósia, a pedra fria do HUD) e aquece as luzes (a brasa do HUD),
    /// e fecha um pouco mais a vinheta. Só números (escala dos controles Color Adjustments, Split Toning e Vignette da URP);
    /// o cliente aplica em <c>KezorUrp.SetGrade</c>. Cores das tintas saem da <see cref="KezorPalette"/>, nunca de runa.
    /// </summary>
    /// <example><code>
    /// var g = MapGrade.For(MapDefinition.SwampId);   // -24 de saturação, sombras verde-ardósia
    /// KezorUrp.SetGrade(g);
    /// </code></example>
    public readonly struct MapGrade
    {
        /// <summary>Soma na saturação (-100 a 100) e no contraste (-100 a 100) do clima.</summary>
        public readonly float Saturation, Contrast;
        /// <summary>Tinta das sombras e das luzes (Split Toning da URP); balanço -100 (mais sombra) a 100.</summary>
        public readonly (float r, float g, float b) Shadows, Highlights;
        public readonly float Balance;
        /// <summary>Somado à vinheta do clima (0 a 1).</summary>
        public readonly float Vignette;

        public MapGrade(float saturation, float contrast, (float, float, float) shadows, (float, float, float) highlights, float balance, float vignette)
        {
            Saturation = saturation; Contrast = contrast; Shadows = shadows; Highlights = highlights; Balance = balance; Vignette = vignette;
        }

        /// <summary>Sem grading (tela de seleção, ícones).</summary>
        public static readonly MapGrade None = new MapGrade(0f, 0f, (0.5f, 0.5f, 0.5f), (0.5f, 0.5f, 0.5f), 0f, 0f);

        // ------------------------------------------------------------ botões de ajuste (Tuning Knobs)
        /// <summary>Base de todos os mapas: menos cor, mais contraste, sombra puxando para o lado.</summary>
        public const float BaseSaturation = -16f, BaseContrast = 12f, BaseBalance = -22f, BaseVignette = 0.08f;

        private static (float, float, float) Tint(string hex, float strength)
        {
            // Split Toning da URP: cinza médio = sem tinta; a cor puxa a partir do cinza na força pedida
            var (r, g, b) = MoodLook.Rgb(hex);
            return (0.5f + (r - 0.5f) * strength, 0.5f + (g - 0.5f) * strength, 0.5f + (b - 0.5f) * strength);
        }

        private static readonly (float, float, float) ColdShadow = Tint(KezorPalette.Mundo.Luar, 0.9f);
        private static readonly (float, float, float) EmberLight = Tint(KezorPalette.LuzEFogo.Chama[2], 0.55f);

        /// <summary>Grading do mapa (pelo id de arte do mapa).</summary>
        public static MapGrade For(int artMapId)
        {
            switch (artMapId)
            {
                case MapDefinition.SwampId:
                case MapDefinition.GloomMarshId:
                    return new MapGrade(-24f, 14f, Tint(KezorPalette.Mundo.MusgoCinza, 0.9f), EmberLight, -18f, 0.1f);
                case MapDefinition.CryptId:
                case MapDefinition.CatacombsId:
                case MapDefinition.BrokenCitadelId:
                    return new MapGrade(-10f, 10f, ColdShadow, EmberLight, -30f, 0.08f);   // o ScreenMood já soma contraste de masmorra
                case MapDefinition.EscarpId:
                case MapDefinition.FrostPeakId:
                    return new MapGrade(-18f, 14f, ColdShadow, Tint(KezorPalette.Mundo.Nevoa, 0.6f), -10f, 0.07f);
                case MapDefinition.SaltDunesId:
                    return new MapGrade(-10f, 10f, Tint(KezorPalette.Mundo.PedraFria[1], 0.8f), EmberLight, 10f, 0.06f);
                case MapDefinition.ArenaId:
                case MapDefinition.VigilId:
                case MapDefinition.FortressId:
                    return new MapGrade(-14f, 14f, ColdShadow, EmberLight, -6f, 0.08f);
                default:
                    return new MapGrade(BaseSaturation, BaseContrast, ColdShadow, EmberLight, BaseBalance, BaseVignette);
            }
        }
    }
}
