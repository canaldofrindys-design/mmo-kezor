using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.World;
using static Kezor.Core.Server.Protocol;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Loja de compra (Direção 2.0, social-economy.md "Direção 2.0"): na vila, o herói anuncia o que quer comprar (item,
    /// quantidade e preço por unidade) e fica parado. Outros heróis chegam perto e vendem direto da mochila. O servidor confere
    /// o pedido, o preço que o vendedor viu, o ouro do comprador, o espaço dos dois e troca tudo de uma vez.
    /// </summary>
    public sealed partial class GameServer
    {
        public const int BuyShopMaxOrders = 12;

        public sealed class BuyShop
        {
            public string Title = "";
            public bool Open;
            /// <summary>Pedidos: item, quanto ainda quer e o preço por unidade.</summary>
            public readonly List<BuyOrder> Orders = new List<BuyOrder>();
        }

        public sealed class BuyOrder
        {
            public ItemDefinition Def = null!;
            public int Remaining;
            public long UnitPrice;
        }

        private readonly Dictionary<int, BuyShop> _buyShops = new Dictionary<int, BuyShop>();
        public BuyShop? BuyShopOfSession(int sessionId) => _buyShops.TryGetValue(sessionId, out var b) ? b : null;
        private bool BuyShopOpen(Session s) => _buyShops.TryGetValue(s.Id, out var b) && b.Open;
        /// <summary>Loja de venda ou de compra aberta: o herói fica parado.</summary>
        private bool AnyShopOpen(Session s) => ShopOpen(s) || BuyShopOpen(s);

        /// <summary>Ouro que o comprador precisa ter para todos os pedidos.</summary>
        private static long Committed(BuyShop b) => b.Orders.Sum(o => o.UnitPrice * o.Remaining);

        private string BuyShopCmd(Session s, Character c, string[] p, string line)
        {
            if (p.Length < 2) return "ERR use BUYSHOP OPEN <nome>|ADD <itemId> <qtd> <ouro>|REMOVE <itemId>|CLOSE|MINE|VIEW <jogador>|SELL <jogador> <itemId> <slot> <qtd> <ouro>";
            var shop = _buyShops.TryGetValue(s.Id, out var existing) ? existing : null;
            switch (p[1].ToUpperInvariant())
            {
                case "ADD":
                {
                    if (p.Length < 5) return "ERR use BUYSHOP ADD <itemId> <qtd> <ouro por unidade>";
                    var def = ItemDatabase.Get(Int(p, 2));
                    if (def == null) return "ERR item desconhecido";
                    if (!ItemRules.CanLeaveOwner(new Item(def), LeaveReason.PersonalShop, out var bound)) return "ERR " + bound;
                    int qty = Int(p, 3);
                    if (qty < 1 || qty > 10_000) return "ERR quantidade de 1 a 10000";
                    if (!TryPL(p[4], out var unit) || unit < 1 || unit > ShopMaxPrice) return "ERR preço inválido";
                    shop ??= _buyShops[s.Id] = new BuyShop();
                    if (shop.Open) return "ERR feche a loja para mudar os pedidos";
                    shop.Orders.RemoveAll(o => o.Def == def);
                    if (shop.Orders.Count >= BuyShopMaxOrders) return $"ERR no máximo {BuyShopMaxOrders} pedidos";
                    shop.Orders.Add(new BuyOrder { Def = def, Remaining = qty, UnitPrice = unit });
                    if (Committed(shop) > c.Gold) { shop.Orders.RemoveAt(shop.Orders.Count - 1); return "ERR ouro insuficiente para todos os pedidos"; }
                    return $"OK quer comprar {qty} {def.Name} por {unit:N0} cada";
                }
                case "REMOVE":
                {
                    if (shop == null) return "ERR nenhuma loja de compra";
                    if (shop.Open) return "ERR feche a loja para mudar os pedidos";
                    int id = Int(p, 2);
                    return shop.Orders.RemoveAll(o => o.Def.Id == id) > 0 ? "OK" : "ERR esse item não está nos pedidos";
                }
                case "OPEN":
                {
                    if (!MapOf(c.MapId).InSafeZone(c.X, c.Z)) return "ERR a loja só abre dentro da vila";
                    if (_tradeOf.ContainsKey(s.Id)) return "ERR termine a troca primeiro";
                    if (ShopOpen(s)) return "ERR feche a loja de venda primeiro (SHOP CLOSE)";
                    if (shop == null || shop.Orders.Count == 0) return "ERR anuncie pelo menos um pedido (BUYSHOP ADD)";
                    if (Committed(shop) > c.Gold) return "ERR ouro insuficiente para todos os pedidos";
                    var title = Clean(line.Trim().Length > 12 ? line.Trim().Substring(12).Trim() : "");
                    if (title.Length == 0) title = $"{c.Name} compra";
                    if (title.Length > 24) title = title.Substring(0, 24);
                    shop.Title = title; shop.Open = true;
                    s.ClearIntent(); c.Dismount();
                    return $"OK loja de compra \"{title}\" aberta";
                }
                case "CLOSE":
                    if (shop == null || !shop.Open) return "ERR a loja de compra não está aberta";
                    shop.Open = false;
                    return "OK loja de compra fechada";
                case "MINE":
                    SendBuyShop(s, s, c);
                    return "OK";
                case "VIEW":
                {
                    var owner = p.Length > 2 ? CharByName(p[2]) : null;
                    var os = owner != null ? SessionOf(owner.Id) : null;
                    if (owner == null || os == null || !BuyShopOpen(os)) return "ERR loja de compra fechada";
                    if (owner.MapId != c.MapId || MathK.Dist(c.X, c.Z, owner.X, owner.Z) > ShopViewRange) return "ERR chegue perto da barraca";
                    SendBuyShop(s, os, owner);
                    return "OK";
                }
                case "SELL": return BuyShopSell(s, c, p);
                default: return "ERR subcomando desconhecido";
            }
        }

        /// <summary>BUYSHOP SELL &lt;comprador&gt; &lt;itemId&gt; &lt;slot&gt; &lt;qtd&gt; &lt;ouro por unidade&gt;: vende da mochila para o pedido.</summary>
        private string BuyShopSell(Session s, Character seller, string[] p)
        {
            if (p.Length < 7) return "ERR use BUYSHOP SELL <jogador> <itemId> <slot> <qtd> <ouro por unidade>";
            if (AnyShopOpen(s)) return "ERR feche a sua loja primeiro";
            var buyer = CharByName(p[2]);
            var bs = buyer != null ? SessionOf(buyer.Id) : null;
            if (buyer == null || bs == null || buyer == seller) return "ERR loja não encontrada";
            if (!_buyShops.TryGetValue(bs.Id, out var shop) || !shop.Open) return "ERR loja de compra fechada";
            if (buyer.MapId != seller.MapId || MathK.Dist(seller.X, seller.Z, buyer.X, buyer.Z) > ShopViewRange) return "ERR chegue perto da barraca";
            int defId = Int(p, 3), slot = Int(p, 4), qty = Int(p, 5);
            if (!TryPL(p[6], out var unit)) return "ERR preço inválido";
            var order = shop.Orders.FirstOrDefault(o => o.Def.Id == defId);
            if (order == null || order.Remaining <= 0) return "ERR o comprador não quer mais esse item";
            if (order.UnitPrice != unit) return "ERR o preço mudou; abra a vitrine de novo";
            var it = seller.Inventory.Get(slot);
            if (it == null || it.Def != order.Def) return "ERR esse espaço não tem o item pedido";
            if (!ItemRules.CanLeaveOwner(it, LeaveReason.PersonalShop, out var bound)) return "ERR " + bound;
            if (qty < 1 || qty > it.Quantity) return "ERR quantidade inválida";
            if (qty > order.Remaining) return $"ERR o comprador só quer mais {order.Remaining}";
            long total = unit * qty;
            if (buyer.Gold < total) { shop.Open = false; Sys(bs, "Sua loja de compra fechou: ouro insuficiente."); return "ERR o comprador não tem ouro; a loja fechou"; }
            bool whole = qty == it.Quantity;
            var moving = whole ? it : new Item(it.Def) { Quantity = qty };
            if (!buyer.Inventory.CanReceive(Array.Empty<int>(), new[] { moving })) return "ERR a mochila do comprador está cheia";
            if (whole) seller.Inventory.Remove(slot);
            else { it.Quantity -= qty; seller.Inventory.Touch(); }
            buyer.Inventory.TryAdd(moving, out _);
            buyer.Gold -= total; seller.Gold += total;
            order.Remaining -= qty;
            if (order.Remaining <= 0) shop.Orders.Remove(order);
            buyer.Inventory.Touch(); seller.Inventory.Touch();
            Sys(bs, $"{seller.Name} vendeu {qty} {order.Def.Name} por {total:N0} de ouro.");
            LogLine($"loja de compra: {seller.Name} vendeu {qty} {order.Def.Name} a {buyer.Name} por {total}");
            if (shop.Orders.Count == 0) { shop.Open = false; Sys(bs, "Pedidos completos: a loja de compra fechou."); }
            SendBuyShop(s, bs, buyer);
            SaveTogether(s, bs);
            return $"OK vendeu {qty} {order.Def.Name} por {total:N0} de ouro";
        }

        /// <summary>@BSHOP dono|título|aberta|itemId;quantos;preço por unidade...</summary>
        private void SendBuyShop(Session to, Session ownerSession, Character owner)
        {
            var shop = _buyShops.TryGetValue(ownerSession.Id, out var x) ? x : new BuyShop();
            var sb = new StringBuilder("@BSHOP ").Append(Clean(owner.Name)).Append(ListSep).Append(Clean(shop.Title)).Append(ListSep).Append(shop.Open ? 1 : 0);
            foreach (var o in shop.Orders)
                sb.Append(ListSep).Append(o.Def.Id).Append(Sep).Append(o.Remaining).Append(Sep).Append(o.UnitPrice);
            to.Outbox.Add(sb.ToString());
        }

        /// <summary>Fecha a loja de compra de quem saiu, caiu, saiu da vila ou ficou sem ouro para os pedidos.</summary>
        private void TickBuyShops()
        {
            if (_buyShops.Count == 0) return;
            foreach (var kv in _buyShops.ToList())
            {
                if (!_sessions.TryGetValue(kv.Key, out var s) || s.Character == null) { _buyShops.Remove(kv.Key); continue; }
                var c = s.Character; var shop = kv.Value;
                if (shop.Open && (shop.Orders.Count == 0 || c.IsDead || !MapOf(c.MapId).InSafeZone(c.X, c.Z) || Committed(shop) > c.Gold)) shop.Open = false;
            }
        }
    }
}
