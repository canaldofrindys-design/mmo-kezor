#nullable enable
namespace Kezor.Core.Items
{
    /// <summary>
    /// Que comando um arrastar de item gera, para os casos de runa (story itens-runas-forja 007). Fica no Core, sem
    /// UnityEngine, para o teste EditMode travar o fluxo que a Vertical Slice achou quebrado: a runa solta em cima de
    /// um item da mochila mandava <c>IMOVE</c> e nunca era aplicada.
    /// </summary>
    public static class DropIntent
    {
        public const string RuneOnEquippedHint = "A runa vai em itens da mochila: tire o item do corpo e solte a runa em cima dele.";

        /// <summary>Aurora, Eclipse e Vital: aplicadas da mochila. O Cristal do Vórtice é material da Forja.</summary>
        public static bool IsSimpleRune(ItemDefinition d) => d.IsRune && d.Rune != RuneType.Vortex;

        /// <summary>Soltar <paramref name="held"/> em cima de <paramref name="target"/> aplica a runa?</summary>
        public static bool AppliesRune(Item held, Item? target) =>
            IsSimpleRune(held.Def) && target != null && !ReferenceEquals(target, held) && target.Def.IsUpgradable;

        /// <summary>
        /// Mochila → mochila. <paramref name="targetIndex"/> é a casa-âncora do item embaixo do cursor (ou -1) e
        /// <paramref name="cell"/> a casa onde o item foi solto. O servidor confere tudo (faixa da runa, espaço).
        /// </summary>
        public static string BagToBag(int fromIndex, Item held, int targetIndex, Item? target, int cell) =>
            targetIndex >= 0 && targetIndex != fromIndex && AppliesRune(held, target)
                ? $"RUNE {fromIndex} {targetIndex}"
                : $"IMOVE {fromIndex} {cell}";

        /// <summary>Mochila → corpo: runa simples não vai no item equipado (devolve null e o aviso); o resto equipa.</summary>
        public static string? BagToEquip(int fromIndex, Item held, out string hint)
        {
            hint = "";
            if (IsSimpleRune(held.Def)) { hint = RuneOnEquippedHint; return null; }
            return $"EQUIP {fromIndex}";
        }
    }
}
