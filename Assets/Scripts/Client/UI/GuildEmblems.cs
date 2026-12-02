using System.Collections.Generic;
using UnityEngine;
using Kezor.Core.Visual;

namespace Kezor.Client.UI
{
    /// <summary>
    /// Textura do brasão da guilda (<see cref="GuildEmblem"/>), desenhada em código com o <see cref="UiRaster"/> e guardada por nome:
    /// escudo de borda escura, campo com a partição e a figura no meio. Vai ao lado do nome do herói (art bible §4).
    /// </summary>
    /// <example><code>
    /// var tex = GuildEmblems.For(entity.Guild);   // null sem guilda
    /// </code></example>
    public static class GuildEmblems
    {
        private const int Size = 32;
        private static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>(System.StringComparer.OrdinalIgnoreCase);

        public static Texture2D? For(string guild)
        {
            if (string.IsNullOrEmpty(guild)) return null;
            if (Cache.TryGetValue(guild, out var t) && t != null) return t;
            return Cache[guild] = Draw(GuildEmblem.Of(guild));
        }

        private static Texture2D Draw(GuildEmblem e)
        {
            var r = new UiRaster(Size, Size);
            var dark = new Color(0.07f, 0.05f, 0.04f, 0.95f);
            var f1 = UiRaster.Hex(KezorPalette.Interface.BrasaoCampo[e.Field]);
            var f2 = UiRaster.Hex(KezorPalette.Interface.BrasaoCampo[e.Field2]);
            var ink = UiRaster.Hex(KezorPalette.Interface.BrasaoCarga[e.ChargeColor]);
            var outer = new[] { V(5, 3), V(27, 3), V(27, 15), V(16, 30), V(5, 15) };
            r.Poly(outer, dark);
            r.Poly(UiRaster.Inset(outer, 2f), (x, y) =>
            {
                bool second = e.Division switch
                {
                    GuildEmblem.DivisionKind.PerPale => x >= 16f,
                    GuildEmblem.DivisionKind.PerFess => y >= 15f,
                    GuildEmblem.DivisionKind.Chevron => y >= 22f - Mathf.Abs(x - 16f) * 0.9f,
                    _ => false,
                };
                var c = second ? f2 : f1;
                return Color.Lerp(Color.Lerp(c, Color.white, 0.12f), Color.Lerp(c, Color.black, 0.2f), Mathf.InverseLerp(5f, 28f, y));
            });
            switch (e.Charge)
            {
                case GuildEmblem.ChargeKind.Star:
                {
                    var pts = new Vector2[10];
                    for (int i = 0; i < 10; i++)
                    {
                        float a = -Mathf.PI / 2 + i * Mathf.PI / 5, rr = (i & 1) == 0 ? 7f : 3f;
                        pts[i] = V(16 + Mathf.Cos(a) * rr, 14 + Mathf.Sin(a) * rr);
                    }
                    r.Poly(pts, ink);
                    break;
                }
                case GuildEmblem.ChargeKind.Tower:
                    r.Poly(new[] { V(11, 10), V(13, 10), V(13, 12), V(15, 12), V(15, 10), V(17, 10), V(17, 12), V(19, 12), V(19, 10), V(21, 10), V(21, 21), V(11, 21) }, ink);
                    r.Poly(new[] { V(15, 16), V(17, 16), V(17, 21), V(15, 21) }, dark);
                    break;
                case GuildEmblem.ChargeKind.Flame:
                    r.Poly(new[] { V(16, 6), V(20, 12), V(21, 17), V(18, 21), V(14, 21), V(11, 17), V(12, 12), V(14, 14) }, ink);
                    break;
                case GuildEmblem.ChargeKind.Crown:
                    r.Poly(new[] { V(10, 19), V(10, 10), V(13, 14), V(16, 8), V(19, 14), V(22, 10), V(22, 19) }, ink);
                    break;
                case GuildEmblem.ChargeKind.Cross:
                    r.Line(V(16, 7), V(16, 22), 3.5f, ink);
                    r.Line(V(10, 13), V(22, 13), 3.5f, ink);
                    break;
                default:   // lua crescente: disco da cor da figura com um disco do campo por cima
                    r.Poly(UiRaster.Circle(16, 14, 7f, 32), ink);
                    r.Poly(UiRaster.Circle(19, 12, 6f, 32), e.Division == GuildEmblem.DivisionKind.PerPale ? f2 : f1);
                    break;
            }
            var tex = r.ToTexture();
            tex.wrapMode = TextureWrapMode.Clamp; tex.filterMode = FilterMode.Bilinear; tex.hideFlags = HideFlags.HideAndDontSave;
            return tex;
        }

        private static Vector2 V(float x, float y) => new Vector2(x, y);
    }
}
