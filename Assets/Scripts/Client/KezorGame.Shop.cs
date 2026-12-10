using Kezor.Core.Net;

namespace Kezor.Client
{
    /// <summary>
    /// Loja pessoal. Tecla B monta a própria barraca; clicar num jogador com placa de loja abre a vitrine dele.
    /// As janelas ficam em UI/Windows.cs; o servidor confere preço, item e espaço.
    /// </summary>
    public sealed partial class KezorGame
    {
        internal bool _showMyShop;
        /// <summary>Minha loja de compra (tecla U).</summary>
        internal bool _showMyBuyShop;
        internal string _shopTitleText = "", _shopPriceText = "10000", _shopRunesText = "";
        /// <summary>Preço do próximo anúncio para o <c>SHOP ADD</c>: ouro e, se houver, as runas ("2 aurora 1 eclipse").</summary>
        internal string ShopPriceArgs => (_shopPriceText.Trim().Length == 0 ? "0" : _shopPriceText.Trim()) + (_shopRunesText.Trim().Length > 0 ? " " + _shopRunesText.Trim() : "");
        internal bool MyShopEditing => _showMyShop;

        /// <summary>Clique em jogador com placa de loja: abre a vitrine. Retorna true se tratou o clique.</summary>
        internal bool TryOpenShopOf(int entityId)
        {
            if (!State.Entities.TryGetValue(entityId, out var e) || e.Kind != EntityKind.Player || e.Shop == "") return false;
            Send(e.Shop.StartsWith("Compra: ", System.StringComparison.Ordinal) ? $"BUYSHOP VIEW {e.Name}" : $"SHOP VIEW {e.Name}");
            return true;
        }
    }
}
