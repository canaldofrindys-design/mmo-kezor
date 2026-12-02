#nullable enable
using System;

namespace Kezor.Core.Visual
{
    /// <summary>
    /// Brasão da guilda (art bible §4: "guilda com o brasão ao lado do nome"), tirado do nome da guilda: o mesmo nome dá sempre o
    /// mesmo brasão no cliente, no servidor e nos testes, sem nada novo no protocolo nem no banco. O escudo tem um campo, uma
    /// partição opcional na segunda cor e uma figura. As cores vêm de <see cref="KezorPalette.Interface.BrasaoCampo"/> e
    /// <see cref="KezorPalette.Interface.BrasaoCarga"/>.
    /// </summary>
    /// <example><code>
    /// var b = GuildEmblem.Of("Alvorada");
    /// string campo = KezorPalette.Interface.BrasaoCampo[b.Field];   // e b.Division, b.Charge, b.ChargeColor
    /// </code></example>
    public readonly struct GuildEmblem
    {
        /// <summary>Partições do campo: liso, partido (vertical), cortado (horizontal) e asna (chevron).</summary>
        public enum DivisionKind { Plain, PerPale, PerFess, Chevron }
        /// <summary>Figuras: estrela, torre, chama, coroa, cruz e lua.</summary>
        public enum ChargeKind { Star, Tower, Flame, Crown, Cross, Moon }

        public readonly int Field, Field2, ChargeColor;
        public readonly DivisionKind Division;
        public readonly ChargeKind Charge;

        private GuildEmblem(int field, int field2, DivisionKind division, ChargeKind charge, int chargeColor)
        { Field = field; Field2 = field2; Division = division; Charge = charge; ChargeColor = chargeColor; }

        /// <summary>Brasão do nome (sem diferença de maiúsculas, como os nomes de guilda).</summary>
        public static GuildEmblem Of(string guild)
        {
            uint h = 2166136261;   // FNV-1a: estável entre processos (string.GetHashCode não é)
            foreach (char ch in (guild ?? "").ToUpperInvariant()) { h ^= ch; h *= 16777619; }
            int fields = KezorPalette.Interface.BrasaoCampo.Length, charges = KezorPalette.Interface.BrasaoCarga.Length;
            int field = (int)(h % (uint)fields); h /= (uint)fields;
            int field2 = (field + 1 + (int)(h % (uint)(fields - 1))) % fields; h /= (uint)(fields - 1);
            var division = (DivisionKind)(h % 4); h /= 4;
            var charge = (ChargeKind)(h % 6); h /= 6;
            int chargeColor = (int)(h % (uint)charges);
            if (chargeColor == 2 && field == 3) chargeColor = 0;   // carvão sobre o campo escuro some: vira ouro
            return new GuildEmblem(field, field2, division, charge, chargeColor);
        }
    }
}
