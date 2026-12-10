using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Kezor.Core.Items;

namespace Kezor.Client.UI
{
    /// <summary>
    /// Minha loja de compra (tecla U): anuncia o que quer comprar (item, quantidade, preço por unidade) e abre a barraca na
    /// vila. O servidor guarda os pedidos e confere o ouro; a janela só pede e mostra o @BSHOP.
    /// </summary>
    public sealed class MyBuyShopWindow : GameWindow
    {
        private readonly TextField _title, _item, _qty, _price;
        private readonly VisualElement _list;
        private readonly Label _msg;
        private int _seen = -1;

        public MyBuyShopWindow(UiRoot ui) : base(ui, "mybuyshop", "Loja de compra", 400, new Vector2(820, 220))
        {
            Kz.Text("Anuncie o que quer comprar. Quem passar pela barraca vende direto da mochila. Seu ouro precisa cobrir todos os pedidos.", "kz-text-2", Body);
            var r1 = Row(Body); Kz.Text("Nome", "kz-text win-label", r1); _title = Field(r1, 24, 250, "nome da barraca");
            var r2 = Row(Body); Kz.Text("Item", "kz-text win-label", r2); _item = Field(r2, 40, 250, "nome ou número do item");
            var r3 = Row(Body); Kz.Text("Qtd", "kz-text win-label", r3); _qty = Field(r3, 5, 70); Kz.Text("por", "kz-text-2", r3); _price = Field(r3, 12, 110); Kz.Text("ouro", "kz-text-2", r3);
            _qty.value = "10"; _price.value = "100";
            Kz.Btn("Adicionar pedido", Add, "kz-btn kz-btn--small", Body);
            Kz.El("kz-divider", Body);
            _list = Kz.El("", Body, pick: true);
            _msg = Kz.Text("", "kz-text-2", Body);
            var b = Row(Body);
            Kz.Btn("Abrir loja", () => G.Send($"BUYSHOP OPEN {_title.value.Trim()}", Reply), "kz-btn kz-btn--primary", b);
            Kz.Btn("Fechar loja", () => G.Send("BUYSHOP CLOSE", Reply), "kz-btn", b);
        }

        public override bool Wanted => G._showMyBuyShop;
        public override void Close() => G._showMyBuyShop = false;

        private void Reply(string r)
        {
            _msg.Set(r.StartsWith("OK") ? $"<color=#a9c98a>{(r.Length > 3 ? r.Substring(3) : "ok")}</color>" : $"<color=#d0806a>{(r.Length > 4 ? r.Substring(4) : r)}</color>");
            G.Send("BUYSHOP MINE");
        }

        /// <summary>Acha o item pelo número ou por parte do nome (o primeiro que bater).</summary>
        private static ItemDefinition? Find(string text)
        {
            text = text.Trim();
            if (int.TryParse(text, out var id)) return ItemDatabase.Get(id);
            if (text.Length < 2) return null;
            return ItemDatabase.All.FirstOrDefault(d => string.Equals(d.Name, text, StringComparison.OrdinalIgnoreCase))
                ?? ItemDatabase.All.FirstOrDefault(d => d.Name.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private void Add()
        {
            var def = Find(_item.value);
            if (def == null) { _msg.Set("<color=#d0806a>Item não encontrado.</color>"); return; }
            G.Send($"BUYSHOP ADD {def.Id} {_qty.value.Trim()} {_price.value.Trim()}", Reply);
        }

        public override void Refresh()
        {
            if (S.BuyShopOwner != S.Me.Name || S.BuyShopVersion == _seen) return;
            _seen = S.BuyShopVersion;
            _list.Clear();
            Kz.Text(S.BuyShopIsOpen ? $"<color=#a9c98a>Aberta:</color> {S.BuyShopTitle}" : "<color=#7d7366>Fechada</color>", "kz-text", _list);
            foreach (var (id, remaining, unit) in S.BuyOrders)
            {
                var def = ItemDatabase.Get(id);
                var r = Row(_list, "win-list-row");
                Kz.Text($"{def?.Name ?? "?"}  ×{remaining}  <color=#e8c27a>{unit:N0} cada</color>", "kz-text win-grow", r);
                int iid = id;
                Kz.Btn("Tirar", () => G.Send($"BUYSHOP REMOVE {iid}", Reply), "kz-btn kz-btn--small", r);
            }
            if (S.BuyOrders.Count == 0) Kz.Text("<color=#7d7366>Nenhum pedido.</color>", "kz-text", _list);
        }
    }

    /// <summary>Barraca de compra de outro jogador: mostra os pedidos e vende o que a mochila tiver do item pedido.</summary>
    public sealed class BuyShopViewWindow : GameWindow
    {
        private readonly Label _title, _msg;
        private readonly VisualElement _list;
        private string _sig = "";

        public BuyShopViewWindow(UiRoot ui) : base(ui, "buyshopview", "Loja de compra", 400, new Vector2(520, 300))
        {
            _title = Kz.Text("", "kz-h2", Body);
            _list = Kz.El("", Body, pick: true);
            _msg = Kz.Text("", "kz-text-2", Body);
        }

        public override bool Wanted => S.BuyShopVisible && S.BuyShopOwner != S.Me.Name;
        public override void Close() => S.BuyShopVisible = false;

        public override void Refresh()
        {
            Title.Set($"{S.BuyShopOwner} compra");
            _title.Set(S.BuyShopIsOpen ? S.BuyShopTitle : $"{S.BuyShopTitle}  <color=#ff6a5a>(fechada)</color>");
            string sig = S.BuyShopVersion + ":" + S.InventoryVersion;
            if (sig == _sig) return;
            _sig = sig;
            _list.Clear();
            foreach (var (id, remaining, unit) in S.BuyOrders)
            {
                var def = ItemDatabase.Get(id);
                int slot = Array.FindIndex(S.Inventory, it => it != null && it.Def.Id == id);
                int have = slot >= 0 ? S.Inventory[slot]!.Quantity : 0;
                int sell = Math.Min(have, remaining);
                var r = Row(_list, "win-list-row");
                Kz.Text($"{def?.Name ?? "?"}  <color=#9a9284>quer {remaining}</color>  <color=#e8c27a>{unit:N0} cada</color>\n<color=#7d7366>você tem {have} neste espaço</color>", "kz-text win-grow", r);
                int iid = id; long u = unit;
                var b = Kz.Btn(sell > 0 ? $"Vender {sell}" : "Vender", () => G.Send($"BUYSHOP SELL {S.BuyShopOwner} {iid} {slot} {sell} {u}",
                    rep => _msg.Set(rep.StartsWith("OK") ? $"<color=#a9c98a>{rep.Substring(3)}</color>" : $"<color=#d0806a>{(rep.Length > 4 ? rep.Substring(4) : rep)}</color>")), "kz-btn kz-btn--small", r);
                b.SetEnabled(S.BuyShopIsOpen && sell > 0);
            }
            if (S.BuyOrders.Count == 0) Kz.Text("<color=#7d7366>Sem pedidos.</color>", "kz-text", _list);
        }
    }
}
