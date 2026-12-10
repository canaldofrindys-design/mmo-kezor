using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using static Kezor.Core.Server.Protocol;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Loja pessoal: na vila, o herói monta uma barraca com nome, põe itens da mochila à venda com preço em ouro e fica parado.
    /// A placa com o nome vai no snapshot. Compradores veem a vitrine (SHOP VIEW) e compram (SHOP BUY dono espaço preço):
    /// o servidor confere se o item ainda está no mesmo espaço, se o preço é o anunciado, ouro e espaço, e troca de uma vez.
    /// </summary>
    public sealed partial class GameServer
    {
        public const int ShopMaxListings = 16;
        public const float ShopViewRange = 6f;
        public const long ShopMaxPrice = 2_000_000_000;

        public sealed class PersonalShop
        {
            public string Title = "";
            public bool Open;
            public readonly List<(int slot, Item item, long price)> Listings = new List<(int, Item, long)>();
            /// <summary>Preço em runas de cada anúncio, por espaço (social-economy.md §3.6); ausente = só ouro.</summary>
            public readonly Dictionary<int, RunePrice> Runes = new Dictionary<int, RunePrice>();
            /// <summary>Como cada item estava ao ser anunciado (refino, opções...). Se mudar, o anúncio sai (runa falhou, forja etc.).</summary>
            public readonly Dictionary<int, string> Seen = new Dictionary<int, string>();
        }

        private readonly Dictionary<int, PersonalShop> _shops = new Dictionary<int, PersonalShop>();   // sessão -> loja
        public PersonalShop? ShopOfSession(int sessionId) => _shops.TryGetValue(sessionId, out var p) ? p : null;
        private string ShopTitle(Session s) => _shops.TryGetValue(s.Id, out var p) && p.Open ? p.Title
                                             : _buyShops.TryGetValue(s.Id, out var b) && b.Open ? "Compra: " + b.Title : "";
        private bool ShopOpen(Session s) => _shops.TryGetValue(s.Id, out var p) && p.Open;

        private string ShopCmd(Session s, Character c, string[] p, string line)
        {
            if (p.Length < 2) return "ERR use SHOP OPEN <nome>|ADD <slot> <ouro> [runas, ex.: 2 aurora 1 eclipse]|REMOVE <slot>|CLOSE|VIEW <jogador>|BUY <jogador> <slot> <ouro> [runas]";
            var shop = _shops.TryGetValue(s.Id, out var existing) ? existing : null;
            switch (p[1].ToUpperInvariant())
            {
                case "OPEN":
                {
                    var map = MapOf(c.MapId);
                    if (!map.InSafeZone(c.X, c.Z)) return "ERR a loja só abre dentro da vila";
                    if (_tradeOf.ContainsKey(s.Id)) return "ERR termine a troca primeiro";
                    if (BuyShopOpen(s)) return "ERR feche a loja de compra primeiro (BUYSHOP CLOSE)";
                    var title = Clean(line.Trim().Length > 9 ? line.Trim().Substring(9).Trim() : "");
                    if (title.Length == 0) title = $"Loja de {c.Name}";
                    if (title.Length > 24) title = title.Substring(0, 24);
                    shop ??= _shops[s.Id] = new PersonalShop();
                    if (shop.Listings.Count == 0) return "ERR ponha pelo menos um item à venda (SHOP ADD)";
                    shop.Title = title; shop.Open = true;
                    s.ClearIntent(); c.Dismount();
                    return $"OK loja \"{title}\" aberta";
                }
                case "ADD":
                {
                    int slot = Int(p, 2);
                    if (p.Length < 4 || !TryPL(p[3], out var price) || price < 0 || price > ShopMaxPrice) return "ERR preço inválido";
                    if (!RunePrice.TryParse(p.Length > 4 ? string.Join(" ", p, 4, p.Length - 4) : "", out var runes, out var runeErr)) return "ERR " + runeErr;
                    if (price == 0 && runes.IsEmpty) return "ERR preço inválido";
                    var it = c.Inventory.Get(slot);
                    if (it == null) return "ERR slot vazio";
                    if (!ItemRules.CanLeaveOwner(it, LeaveReason.PersonalShop, out var bound)) return "ERR " + bound;
                    shop ??= _shops[s.Id] = new PersonalShop();
                    if (shop.Listings.Any(l => l.slot == slot)) return "ERR item já está à venda";
                    if (shop.Listings.Count >= ShopMaxListings) return $"ERR no máximo {ShopMaxListings} itens";
                    shop.Listings.Add((slot, it, price));
                    shop.Seen[slot] = ItemFields(it);
                    if (runes.IsEmpty) shop.Runes.Remove(slot); else shop.Runes[slot] = runes;
                    return $"OK {it.DisplayName} à venda por {PriceText(price, runes)}";
                }
                case "REMOVE":
                {
                    if (shop == null) return "ERR nenhuma loja";
                    int slot = Int(p, 2);
                    if (shop.Listings.RemoveAll(l => l.slot == slot) == 0) return "ERR item não está à venda";
                    shop.Runes.Remove(slot);
                    if (shop.Listings.Count == 0) shop.Open = false;
                    return "OK";
                }
                case "CLOSE":
                    if (shop == null || !shop.Open) return "ERR a loja não está aberta";
                    shop.Open = false;
                    return "OK loja fechada";
                case "MINE":
                    SendShop(s, s, c);
                    return "OK";
                case "VIEW":
                {
                    var owner = p.Length > 2 ? CharByName(p[2]) : null;
                    var os = owner != null ? SessionOf(owner.Id) : null;
                    if (owner == null || os == null || !ShopOpen(os)) return "ERR loja fechada";
                    if (owner.MapId != c.MapId || MathK.Dist(c.X, c.Z, owner.X, owner.Z) > ShopViewRange) return "ERR chegue perto da barraca";
                    SendShop(s, os, owner);
                    return "OK";
                }
                case "BUY": return ShopBuy(s, c, p);
                default: return "ERR subcomando desconhecido";
            }
        }

        private string ShopBuy(Session s, Character buyer, string[] p)
        {
            if (p.Length < 5) return "ERR use SHOP BUY <jogador> <slot> <ouro> [runas]";
            var owner = CharByName(p[2]);
            var os = owner != null ? SessionOf(owner.Id) : null;
            if (owner == null || os == null || owner == buyer) return "ERR loja não encontrada";
            if (!_shops.TryGetValue(os.Id, out var shop) || !shop.Open) return "ERR loja fechada";
            if (owner.MapId != buyer.MapId || MathK.Dist(buyer.X, buyer.Z, owner.X, owner.Z) > ShopViewRange) return "ERR chegue perto da barraca";
            int slot = Int(p, 3);
            if (!TryPL(p[4], out var price)) return "ERR preço inválido";
            int idx = shop.Listings.FindIndex(l => l.slot == slot);
            if (idx < 0) return "ERR item já foi vendido";
            var (_, item, listed) = shop.Listings[idx];
            var runes = shop.Runes.TryGetValue(slot, out var rp) ? rp : RunePrice.None;
            string offered = p.Length > 5 ? p[5] : "";
            if (listed != price || offered != runes.ToProtocol()) return "ERR o preço mudou; abra a vitrine de novo";   // nada de trocar o preço na última hora
            if (!ReferenceEquals(owner.Inventory.Get(slot), item) || Changed(shop, slot, item)) { shop.Listings.RemoveAt(idx); shop.Runes.Remove(slot); return "ERR item não está mais à venda"; }
            if (buyer.Gold < price) return "ERR ouro insuficiente";
            var paid = runes.PickSlots(buyer.Inventory);
            if (paid == null) return $"ERR faltam runas: o preço pede {runes.Describe()}";
            var paidItems = paid.Select(sl => buyer.Inventory.Get(sl)!).ToList();
            // tudo ou nada: o item cabe no comprador (sem as runas) e as runas cabem no vendedor (sem o item)
            if (!buyer.Inventory.CanReceive(paid, new[] { item })) return "ERR mochila cheia";
            if (!owner.Inventory.CanReceive(new[] { slot }, paidItems)) return "ERR a mochila do vendedor não tem espaço para as runas";
            foreach (var sl in paid) buyer.Inventory.Remove(sl);
            owner.Inventory.Remove(slot);
            buyer.Inventory.TryAdd(item, out _);
            foreach (var r in paidItems) owner.Inventory.TryAdd(r, out _);
            buyer.Gold -= price; owner.Gold += price;
            shop.Listings.RemoveAt(idx); shop.Runes.Remove(slot);
            buyer.Inventory.Touch(); owner.Inventory.Touch();
            Sys(os, $"{buyer.Name} comprou {item.DisplayName} por {PriceText(price, runes)}.");
            LogLine($"loja: {buyer.Name} comprou {item.DisplayName} de {owner.Name} por {PriceText(price, runes)}");
            if (shop.Listings.Count == 0) { shop.Open = false; Sys(os, "Tudo vendido: a loja fechou."); }
            SendShop(s, os, owner);
            SaveTogether(s, os);   // comprador e vendedor numa transação (Persistência 009)
            return $"OK comprou {item.DisplayName} por {PriceText(price, runes)}";
        }

        /// <summary>"500 000 de ouro + 2 Runa da Aurora" (ou só uma das partes).</summary>
        private static string PriceText(long gold, RunePrice runes)
        {
            string g = gold > 0 ? $"{gold:N0} de ouro" : "";
            string r = runes.Describe();
            return g.Length > 0 && r.Length > 0 ? g + " + " + r : g + r;
        }

        /// <summary>O item anunciado mudou desde o anúncio (ex.: runa falhou e o +8 virou +0 no mesmo espaço)?</summary>
        private static bool Changed(PersonalShop shop, int slot, Item item) => shop.Seen.TryGetValue(slot, out var f) && f != ItemFields(item);

        private static bool CanStack(Inventory inv, Item it)
        {
            for (int i = 0; i < inv.Capacity; i++)
            {
                var x = inv.Get(i);
                if (x != null && x.Def == it.Def && x.Quantity + it.Quantity <= x.Def.MaxStack) return true;
            }
            return false;
        }

        /// <summary>@PSHOP dono|título|aberta|slot;preço;runas;item...  (para o comprador ou para o próprio dono; runas "AURORA:2,..." ou vazio)</summary>
        private void SendShop(Session to, Session ownerSession, Character owner)
        {
            var shop = _shops.TryGetValue(ownerSession.Id, out var x) ? x : new PersonalShop();
            var sb = new StringBuilder("@PSHOP ").Append(Clean(owner.Name)).Append(ListSep).Append(Clean(shop.Title)).Append(ListSep).Append(shop.Open ? 1 : 0);
            foreach (var (slot, item, price) in shop.Listings)
                sb.Append(ListSep).Append(slot).Append(Sep).Append(price).Append(Sep)
                  .Append(shop.Runes.TryGetValue(slot, out var rp) ? rp.ToProtocol() : "").Append(Sep).Append(ItemFields(item));
            to.Outbox.Add(sb.ToString());
        }

        /// <summary>Remove anúncios de itens que saíram do lugar; fecha a loja de quem saiu da vila ou caiu.</summary>
        private void TickShops()
        {
            foreach (var kv in _shops.ToList())
            {
                if (!_sessions.TryGetValue(kv.Key, out var s) || s.Character == null) { _shops.Remove(kv.Key); continue; }
                var c = s.Character; var shop = kv.Value;
                shop.Listings.RemoveAll(l => !ReferenceEquals(c.Inventory.Get(l.slot), l.item) || Changed(shop, l.slot, l.item));
                foreach (var gone in shop.Runes.Keys.Where(k => !shop.Listings.Any(l => l.slot == k)).ToList()) shop.Runes.Remove(gone);
                if (shop.Open && (shop.Listings.Count == 0 || c.IsDead || !MapOf(c.MapId).InSafeZone(c.X, c.Z))) shop.Open = false;
            }
        }
    }
}
