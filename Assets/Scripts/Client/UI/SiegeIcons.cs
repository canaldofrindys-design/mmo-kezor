using System.Collections.Generic;
using UnityEngine;
using Kezor.Core.Net;

namespace Kezor.Client.UI
{
    /// <summary>
    /// Ícones dos lados da batalha do cerco (castle-siege.md §3.4), desenhados em código com o <see cref="UiRaster"/>: o lado
    /// defensor leva o escudo azul; cada aliança atacante, a espada na cor dela (vermelha, âmbar e violeta, na ordem da classificação);
    /// os líderes levam a coroa na cor do lado. As cores vêm da paleta da art bible e não repetem as cores do refino.
    /// </summary>
    /// <example><code>
    /// var tex = SiegeIcons.For(state, entity.Side, entity.SideLeader);   // null fora da batalha
    /// </code></example>
    public static class SiegeIcons
    {
        /// <summary>Cores dos lados: 0 defensor (azul), 1–3 atacantes (vermelha, âmbar, violeta).</summary>
        public static readonly string[] Palette = { "#4f86d8", "#c8473c", "#d99a2e", "#8f62d4" };

        private enum Shape { Shield, Sword, Crown }
        private static readonly Dictionary<(Shape, int), Texture2D> Cache = new Dictionary<(Shape, int), Texture2D>();

        /// <summary>Índice de cor do lado: quem defende agora é azul; um ex-defensor (cor 0) passa a usar a cor que o novo defensor deixou.</summary>
        public static int ColorOf(ClientState s, int side)
        {
            if (side < 0) return -1;
            if (side == s.SiegeDefender) return 0;
            int c = s.SiegeSides.TryGetValue(side, out var info) ? info.Color : side;
            if (c == 0 && s.SiegeSides.TryGetValue(s.SiegeDefender, out var d)) c = d.Color;
            return Mathf.Clamp(c, 0, Palette.Length - 1);
        }

        public static Color ColorFor(ClientState s, int side) => UiRaster.Hex(Palette[Mathf.Max(0, ColorOf(s, side))]);

        /// <summary>Ícone do herói na batalha (escudo, espada ou coroa); null fora dela.</summary>
        public static Texture2D? For(ClientState s, int side, bool leader)
        {
            int c = ColorOf(s, side);
            if (c < 0) return null;
            var shape = leader ? Shape.Crown : side == s.SiegeDefender ? Shape.Shield : Shape.Sword;
            if (Cache.TryGetValue((shape, c), out var t) && t != null) return t;
            return Cache[(shape, c)] = Draw(shape, UiRaster.Hex(Palette[c]));
        }

        /// <summary>Ícone do lado no placar (escudo do defensor, espada dos outros).</summary>
        public static Texture2D? ForSide(ClientState s, int side) => For(s, side, leader: false);

        private const int Size = 32;

        private static Texture2D Draw(Shape shape, Color fill)
        {
            var r = new UiRaster(Size, Size);
            var dark = new Color(0.07f, 0.05f, 0.04f, 0.95f);
            var light = Color.Lerp(fill, Color.white, 0.35f);
            var shade = UiRaster.VGrad(4, 28, light, Color.Lerp(fill, Color.black, 0.25f));
            switch (shape)
            {
                case Shape.Shield:
                {
                    var outer = new[] { V(6, 4), V(26, 4), V(26, 15), V(16, 29), V(6, 15) };
                    r.Poly(outer, dark);
                    r.Poly(UiRaster.Inset(outer, 2f), shade);
                    r.Line(V(16, 8), V(16, 23), 2f, new Color(1f, 1f, 1f, 0.55f));
                    break;
                }
                case Shape.Sword:
                {
                    // lâmina na diagonal, guarda e cabo escuros
                    r.Line(V(8, 25), V(26, 6), 6.5f, dark);
                    r.Line(V(9, 24), V(25, 7), 3.5f, shade(16, 12));
                    r.Line(V(25, 7), V(27, 5), 2f, light);
                    r.Line(V(6, 18), V(14, 27), 4.5f, dark);
                    r.Line(V(7, 19), V(13, 26), 2.5f, light);
                    r.Line(V(4, 28), V(9, 23), 4f, dark);
                    break;
                }
                case Shape.Crown:
                {
                    var outer = new[] { V(4, 26), V(4, 10), V(10, 17), V(16, 6), V(22, 17), V(28, 10), V(28, 26) };
                    r.Poly(outer, dark);
                    r.Poly(UiRaster.Inset(outer, 2f), shade);
                    r.Line(V(7, 23), V(25, 23), 2f, new Color(1f, 1f, 1f, 0.5f));
                    break;
                }
            }
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            var flipped = new Color[Size * Size];   // UiRaster: linha 0 = topo; Texture2D: linha 0 = base
            for (int y = 0; y < Size; y++) System.Array.Copy(r.Px, y * Size, flipped, (Size - 1 - y) * Size, Size);
            tex.SetPixels(flipped);
            tex.Apply(false, true);
            return tex;
        }

        private static Vector2 V(float x, float y) => new Vector2(x, y);
    }
}
