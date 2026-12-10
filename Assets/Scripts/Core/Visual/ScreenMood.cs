#nullable enable
using System;
using Kezor.Core.World;

namespace Kezor.Core.Visual
{
    /// <summary>
    /// Clima da tela inteira (guia de arte, seção 2, tabela "Mood &amp; Atmosphere"): o mesmo mapa muda de cor quando o herói
    /// morre, quando a Invasão das Cinzas chega à vila ou quando a Forja acerta ou destrói um item. Aqui ficam só os números
    /// (saturação, contraste, exposição, filtro e vinheta) em C# puro, para o cliente aplicar no pós-processamento da URP e
    /// os testes travarem as regras. As cores saem de <see cref="KezorPalette"/>; nenhuma é cor de runa (Princípio 2).
    /// </summary>
    /// <example><code>
    /// var alvo = ScreenMood.Target(dead: true, invasionHere: false, artMapId: MapDefinition.ValeId);
    /// var tela = ScreenMood.WithPulse(alvo, ScreenMood.Pulse.ForgeFail, segundosDesdeOResultado);
    /// </code></example>
    public static class ScreenMood
    {
        /// <summary>Resultado da Forja ou da runa que dispara um pulso curto na tela.</summary>
        public enum Pulse { None, ForgeSuccess, ForgeFail }

        // ------------------------------------------------------------ botões de ajuste (Tuning Knobs)
        /// <summary>Vinheta de sempre: só escurece um pouco a borda para o centro (o herói) ler primeiro.</summary>
        public const float BaseVignette = 0.16f;
        /// <summary>Morte: a tela quase perde a cor ("dessatura para cinza, com vinheta").</summary>
        public const float DeathSaturation = -85f, DeathContrast = 8f, DeathExposure = -0.35f, DeathVignette = 0.48f;
        /// <summary>
        /// Direção 2.0 (mundo aberto, realista e sóbrio): fora das masmorras a tela perde um pouco da cor e ganha contraste leve,
        /// para o mundo ler como terra, pedra e couro e o brilho ficar só nas runas, nos efeitos e nos itens.
        /// </summary>
        public const float WorldSaturation = -14f, WorldContrast = 6f;
        /// <summary>Masmorra (Cripta e Catacumbas): "fria e escura, contraste muito alto".</summary>
        public const float DungeonSaturation = -20f, DungeonContrast = 16f, DungeonVignette = 0.24f;
        /// <summary>Invasão das Cinzas: "céu laranja-carvão, contraste alto". O filtro puxa a tela para a brasa.</summary>
        public const float InvasionSaturation = -12f, InvasionContrast = 16f, InvasionExposure = -0.1f, InvasionFilterMix = 0.22f, InvasionVignette = 0.3f;
        /// <summary>Forja com sucesso: "pulso quente, flash breve".</summary>
        public const float SuccessExposure = 0.45f, SuccessFilterMix = 0.25f, SuccessSeconds = 0.6f;
        /// <summary>Forja que falha ou destrói: "a luz se apaga e a cor esfria", e volta devagar.</summary>
        public const float FailSaturation = -60f, FailExposure = -0.3f, FailFilterMix = 0.2f, FailSeconds = 1.4f;
        /// <summary>Velocidade (por segundo) com que a tela entra e sai de cada clima.</summary>
        public const float EnterRate = 2.5f, LeaveRate = 1.4f;

        /// <summary>Cor da vinheta de sempre e da morte: o carvão mais escuro da interface.</summary>
        public static readonly (float r, float g, float b) VignetteRgb = MoodLook.Rgb(KezorPalette.Interface.Carvao[0]);
        /// <summary>Filtro e borda da Invasão: brasa do fogo e a brasa escura dos monstros.</summary>
        public static readonly (float r, float g, float b) InvasionFilterRgb = MoodLook.Rgb(KezorPalette.LuzEFogo.Brasa);
        public static readonly (float r, float g, float b) InvasionVignetteRgb = MoodLook.Rgb(KezorPalette.Monstro.BrasaMonstro[0]);
        /// <summary>Flash do sucesso (ouro do sagrado, não o dourado do +9) e o frio da perda (névoa).</summary>
        public static readonly (float r, float g, float b) SuccessFilterRgb = MoodLook.Rgb(KezorPalette.Efeitos.Sagrado[1]);
        public static readonly (float r, float g, float b) FailFilterRgb = MoodLook.Rgb(KezorPalette.Mundo.Nevoa);

        /// <summary>true nos mapas de masmorra fechada (Cripta de Vidro Negro e Catacumbas de Ossário).</summary>
        public static bool IsDungeon(int artMapId) => artMapId == MapDefinition.CryptId || artMapId == MapDefinition.CatacombsId;

        /// <summary>Clima do mapa sem nada acontecendo.</summary>
        public static MoodLook Base(int artMapId)
        {
            var l = MoodLook.Neutral;
            if (!IsDungeon(artMapId))
            {
                l.Saturation = WorldSaturation; l.Contrast = WorldContrast;
                return l;
            }
            l.Saturation = DungeonSaturation; l.Contrast = DungeonContrast; l.Vignette = DungeonVignette;
            return l;
        }

        /// <summary>
        /// Clima-alvo: a morte vence tudo (é o que o jogador precisa ler), depois a Invasão (só no mapa onde ela está), depois
        /// o clima do mapa.
        /// </summary>
        public static MoodLook Target(bool dead, bool invasionHere, int artMapId)
        {
            var l = Base(artMapId);
            if (dead)
            {
                l.Saturation = DeathSaturation; l.Contrast = DeathContrast; l.Exposure = DeathExposure;
                l.Vignette = DeathVignette;
                return l.WithVignetteColor(VignetteRgb);
            }
            if (invasionHere)
            {
                l.Saturation = InvasionSaturation; l.Contrast = InvasionContrast; l.Exposure = InvasionExposure;
                l.Vignette = InvasionVignette;
                l = l.MixFilter(InvasionFilterRgb, InvasionFilterMix).WithVignetteColor(InvasionVignetteRgb);
            }
            return l;
        }

        /// <summary>true quando o evento anunciado é a Invasão das Cinzas e o herói está no mapa dela (o Vale, com a vila).</summary>
        public static bool InvasionHere(bool eventRunning, string eventName, int mapId) =>
            eventRunning && mapId == MapDefinition.ValeId && eventName.StartsWith("Invas", StringComparison.OrdinalIgnoreCase);

        /// <summary>Peso do pulso (1 no início, 0 no fim). O sucesso cai rápido; a perda segura um pouco e esfria devagar.</summary>
        public static float PulseWeight(Pulse p, float seconds)
        {
            if (p == Pulse.None || seconds < 0f) return 0f;
            float len = p == Pulse.ForgeSuccess ? SuccessSeconds : FailSeconds;
            if (seconds >= len) return 0f;
            float t = seconds / len;
            if (p == Pulse.ForgeSuccess) return (1f - t) * (1f - t);
            return t < 0.3f ? 1f : 1f - (t - 0.3f) / 0.7f;
        }

        /// <summary>Soma o pulso da Forja por cima do clima atual, sem mexer na vinheta.</summary>
        public static MoodLook WithPulse(MoodLook l, Pulse p, float seconds)
        {
            float w = PulseWeight(p, seconds);
            if (w <= 0f) return l;
            if (p == Pulse.ForgeSuccess)
            {
                l.Exposure += SuccessExposure * w;
                return l.MixFilter(SuccessFilterRgb, SuccessFilterMix * w);
            }
            l.Saturation = Math.Max(-100f, l.Saturation + FailSaturation * w);
            l.Exposure += FailExposure * w;
            return l.MixFilter(FailFilterRgb, FailFilterMix * w);
        }

        /// <summary>Lê a resposta do servidor à FORGE ou à RUNE: "OK ..." acerta, "FAIL ..." falha ou destrói, o resto não pulsa.</summary>
        public static Pulse FromReply(string reply)
        {
            if (reply.StartsWith("OK", StringComparison.Ordinal)) return Pulse.ForgeSuccess;
            if (reply.StartsWith("FAIL", StringComparison.Ordinal)) return Pulse.ForgeFail;
            return Pulse.None;
        }

        /// <summary>Anda de <paramref name="from"/> para <paramref name="to"/> com a velocidade de entrada ou de saída.</summary>
        public static MoodLook Approach(MoodLook from, MoodLook to, float dt, bool entering)
        {
            float k = 1f - (float)Math.Exp(-(entering ? EnterRate : LeaveRate) * Math.Max(0f, dt));
            return MoodLook.Lerp(from, to, k);
        }
    }

    /// <summary>
    /// Números de um clima de tela, na mesma escala dos controles "Color Adjustments" e "Vignette" da URP. As cores já ficam
    /// em RGB de 0 a 1, para o cliente misturar a cada quadro sem criar texto nem lixo.
    /// </summary>
    public struct MoodLook
    {
        /// <summary>-100 (cinza) a 100.</summary>
        public float Saturation;
        /// <summary>-100 a 100.</summary>
        public float Contrast;
        /// <summary>Exposição em EV (0 = sem mudança).</summary>
        public float Exposure;
        /// <summary>Filtro multiplicado na tela (branco = sem filtro).</summary>
        public float FilterR, FilterG, FilterB;
        /// <summary>0 a 1.</summary>
        public float Vignette;
        /// <summary>Cor da borda.</summary>
        public float VignetteR, VignetteG, VignetteB;

        /// <summary>Tela sem clima: só a vinheta de sempre.</summary>
        public static MoodLook Neutral
        {
            get
            {
                var l = new MoodLook { FilterR = 1f, FilterG = 1f, FilterB = 1f, Vignette = ScreenMood.BaseVignette };
                return l.WithVignetteColor(ScreenMood.VignetteRgb);
            }
        }

        /// <summary>Puxa o filtro para a cor <paramref name="c"/> (mix 0 = nada, 1 = a cor inteira).</summary>
        public MoodLook MixFilter((float r, float g, float b) c, float mix)
        {
            float m = Math.Max(0f, Math.Min(1f, mix));
            FilterR += (c.r - FilterR) * m; FilterG += (c.g - FilterG) * m; FilterB += (c.b - FilterB) * m;
            return this;
        }

        /// <summary>Troca a cor da vinheta.</summary>
        public MoodLook WithVignetteColor((float r, float g, float b) c)
        {
            VignetteR = c.r; VignetteG = c.g; VignetteB = c.b;
            return this;
        }

        /// <summary>Mistura dois climas (t de 0 a 1).</summary>
        public static MoodLook Lerp(MoodLook a, MoodLook b, float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            static float L(float x, float y, float k) => x + (y - x) * k;
            return new MoodLook
            {
                Saturation = L(a.Saturation, b.Saturation, t), Contrast = L(a.Contrast, b.Contrast, t), Exposure = L(a.Exposure, b.Exposure, t),
                FilterR = L(a.FilterR, b.FilterR, t), FilterG = L(a.FilterG, b.FilterG, t), FilterB = L(a.FilterB, b.FilterB, t),
                Vignette = L(a.Vignette, b.Vignette, t),
                VignetteR = L(a.VignetteR, b.VignetteR, t), VignetteG = L(a.VignetteG, b.VignetteG, t), VignetteB = L(a.VignetteB, b.VignetteB, t),
            };
        }

        /// <summary>"#rrggbb" para RGB de 0 a 1.</summary>
        public static (float r, float g, float b) Rgb(string hex)
        {
            int Ch(int i) => Convert.ToInt32(hex.Substring(i, 2), 16);
            return (Ch(1) / 255f, Ch(3) / 255f, Ch(5) / 255f);
        }
    }
}
