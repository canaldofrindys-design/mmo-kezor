namespace Kezor.Core.Items
{
    /// <summary>
    /// Sinal sem cor na dica de item (<c>design/accessibility-requirements.md</c>, Color-as-Only-Indicator Audit): o que a
    /// cor diz (raridade, melhora ou piora, requisito que falta) também sai em texto ou forma. A interface pinta por cima;
    /// estas regras não dependem da Unity e valem nos testes.
    /// <example><code>
    /// ItemReadout.RarityName(item);          // "Refinado"
    /// ItemReadout.Delta(120, 100);            // "▲ +20"
    /// ItemReadout.Requirement("Nível", 50, 40); // "✗ Nível 50"
    /// </code></example>
    /// </summary>
    public static class ItemReadout
    {
        /// <summary>Seta da comparação quando o item melhora o atributo.</summary>
        public const string Up = "▲";
        /// <summary>Seta da comparação quando o item piora o atributo.</summary>
        public const string Down = "▼";
        /// <summary>Marca do requisito que o herói não atende.</summary>
        public const string Missing = "✗";

        /// <summary>
        /// Nome da raridade, na mesma ordem de prioridade da cor do ícone (<c>ItemIcons.RarityColor</c>): Ascendente,
        /// Épico, Refinado (+7 ou mais), Raro (anéis, amuletos e itens de faixa). Runas e itens comuns: vazio (a runa já
        /// diz "Runa" no tipo, e o comum não tem cor própria).
        /// </summary>
        public static string RarityName(Item it)
        {
            if (it.Rarity == ItemRarity.Ascended) return "Ascendente";
            if (it.Def.Epic) return "Épico";
            if (it.Def.IsRune) return "";
            if (it.Level >= 7) return "Refinado";
            if (it.Def.IsJewel || it.Def.Tier >= 1) return "Raro";
            return "";
        }

        /// <summary>Diferença de um atributo contra o equipado, com seta: "▲ +20", "▼ -5"; vazio se for igual.</summary>
        public static string Delta(int candidate, int equipped, string unit = "")
        {
            int d = candidate - equipped;
            if (d == 0) return "";
            return d > 0 ? $"{Up} +{d}{unit}" : $"{Down} {d}{unit}";
        }

        /// <summary>Linha de um requisito: "Nível 50" se o herói atende, "✗ Nível 50" se não; vazio se não há requisito.</summary>
        public static string Requirement(string label, int need, int have)
        {
            if (need <= 0) return "";
            return have >= need ? $"{label} {need}" : $"{Missing} {label} {need}";
        }
    }
}
