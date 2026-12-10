using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Kezor.Core.Characters;
using Kezor.Core.Combat;
using Kezor.Core.Items;
using Kezor.Core.Time;
using Kezor.Core.World;
using static Kezor.Core.Server.Protocol;

namespace Kezor.Core.Server
{
    public sealed partial class GameServer
    {
        private string Stats(Character c)
        {
            var cs = c.GetCombatStats();
            return $"OK {c.Name} [{c.Def.DisplayName}] Nv {c.Level} Renasc. {c.Rebirths} Exp {c.Experience}/{Character.ExpToNext(c.Level)} " +
                   $"HP {c.Hp}/{c.MaxHp} MP {c.Mp}/{c.MaxMp} Ouro {c.Gold} | FOR {c.Stats.Strength} AGI {c.Stats.Agility} VIT {c.Stats.Vitality} ENE {c.Stats.Energy}{(c.Class == CharacterClass.Commander ? $" COM {c.Stats.Command}" : "")} Livres {c.FreePoints} | " +
                   $"Dano {cs.MinDamage}-{cs.MaxDamage} Magia {cs.MinMagic}-{cs.MaxMagic} Def {cs.Defense} TA {cs.AttackRate} TD {cs.DefenseRate} | Pos {F(c.X)},{F(c.Z)}";
        }

        private static string AddPoint(Character c, string[] p)
        {
            StatType t = p[1].ToUpperInvariant() switch
            {
                "STR" or "FOR" => StatType.Strength, "AGI" => StatType.Agility,
                "VIT" => StatType.Vitality, "ENE" => StatType.Energy,
                "CMD" or "COM" => StatType.Command,
                _ => throw new FormatException()
            };
            return c.AddPoints(t, Int(p, 2), out var err) ? $"OK {t} = {c.Stats.Get(t)}" : "ERR " + err;
        }

        private string Look(Character c)
        {
            var sb = new StringBuilder("OK");
            foreach (var m in _monsters.Values.Where(m => !m.IsDead).OrderBy(m => MathK.Dist(c.X, c.Z, m.X, m.Z)).Take(10))
                sb.Append($" | #{m.Id} {m.Name} Nv{m.Level} HP {m.Hp}/{m.MaxHp} dist {F(MathK.Dist(c.X, c.Z, m.X, m.Z))}");
            foreach (var g in _ground.Values.OrderBy(g => MathK.Dist(c.X, c.Z, g.X, g.Z)).Take(5))
                sb.Append($" | item #{g.Id} {g.Item.DisplayName} dist {F(MathK.Dist(c.X, c.Z, g.X, g.Z))}");
            return sb.ToString();
        }

        private static string Inv(Character c)
        {
            var sb = new StringBuilder($"OK Ouro {c.Gold}");
            foreach (var kv in c.Equipment) sb.Append($" | [{kv.Key}] {kv.Value.DisplayName}");
            for (int i = 0; i < c.Inventory.Capacity; i++)
            {
                var it = c.Inventory.Get(i);
                if (it != null) sb.Append($" | {i}: {it.DisplayName}");
            }
            return sb.ToString();
        }

        /// <summary>Intervalo entre poções (MU: 0,5 s).</summary>
        public const double PotionCooldown = 0.5;

        private string Use(Session s, Character c, string[] p)
        {
            int slot = Int(p, 1);
            var it = c.Inventory.Get(slot);
            if (it == null) return "ERR slot vazio";
            if (it.Def.IsSkillBook) return LearnFromBook(c, slot, it);
            if (!it.Def.IsPotion) return "ERR item não é consumível";
            if (_time - s.LastPotionTime < PotionCooldown) return "ERR aguarde";
            s.LastPotionTime = _time;
            // MU: a poção recupera % do máximo + um bônus que diminui com o nível
            if (it.Def.Potion == PotionType.Health) { int max = c.MaxHp; c.Hp = Math.Min(max, c.Hp + it.Def.PotionRecover(max, c.Level)); }
            else { int max = c.MaxMp; c.Mp = Math.Min(max, c.Mp + it.Def.PotionRecover(max, c.Level)); }
            c.Inventory.ConsumeOne(slot);
            return "OK";
        }

        /// <summary>
        /// Usa um orbe/pergaminho (MU): confere classe e requisitos (nível, força, agilidade, energia), some com o item e a
        /// skill fica aprendida para sempre, já num atalho livre.
        /// </summary>
        private string LearnFromBook(Character c, int slot, Item it)
        {
            var sk = SkillCatalog.Find(it.Def.TeachesSkill);
            if (sk == null) return "ERR skill desconhecida";
            var why = c.CanLearn(sk);
            if (why != "") return "ERR " + why;
            c.Inventory.ConsumeOne(slot);
            c.LearnSkill(sk.Id);
            return $"OK aprendeu {sk.Name}";
        }

        /// <summary>SKILLBAR &lt;0-9&gt; &lt;skillId|0&gt;: põe uma skill que o herói tem (ou nada) no atalho 1–9/0. Sem repetir.</summary>
        private string SkillBarCmd(Character c, string[] p)
        {
            int slot = Int(p, 1), id = p.Length > 2 ? Int(p, 2) : 0;
            if (slot < 0 || slot >= SkillCatalog.BarSize) return "ERR atalho inválido (0-9)";
            if (id != 0)
            {
                var sk = SkillCatalog.Find(id);
                if (sk == null || id == 0 || !c.HasSkill(sk)) return "ERR você não tem essa skill";
                for (int i = 0; i < SkillCatalog.BarSize; i++) if (c.SkillBar[i] == id) c.SkillBar[i] = 0;
            }
            c.SkillBar[slot] = id;
            return "OK atalho";
        }

        /// <summary>QUICK &lt;0-3&gt; &lt;itemId|0&gt;: põe um consumível (ou nada) no atalho Q/W/E/R. Só aceita poções.</summary>
        private string Quick(Character c, string[] p)
        {
            int slot = Int(p, 1), id = p.Length > 2 ? Int(p, 2) : 0;
            if (slot < 0 || slot >= Character.QuickSlotCount) return "ERR atalho inválido (0-3)";
            if (id != 0)
            {
                var def = ItemDatabase.Get(id);
                if (def == null || !def.IsPotion) return "ERR só consumíveis vão nos atalhos";
            }
            for (int i = 0; i < Character.QuickSlotCount; i++) if (id != 0 && c.QuickSlots[i] == id) c.QuickSlots[i] = 0;   // sem repetir
            c.QuickSlots[slot] = id;
            return "OK atalho";
        }

        /// <summary>USEQ &lt;0-3&gt;: usa uma unidade do consumível do atalho (a pilha mais vazia primeiro).</summary>
        private string UseQuick(Session s, Character c, string[] p)
        {
            int slot = Int(p, 1);
            if (slot < 0 || slot >= Character.QuickSlotCount) return "ERR atalho inválido (0-3)";
            int id = c.QuickSlots[slot];
            if (id == 0) return "ERR atalho vazio";
            int best = -1, bestQty = int.MaxValue;
            foreach (var (i, it) in c.Inventory.Items())
                if (it.Def.Id == id && it.Quantity < bestQty) { best = i; bestQty = it.Quantity; }
            if (best < 0) return "ERR sem " + (ItemDatabase.Get(id)?.Name ?? "item") + " na mochila";
            return Use(s, c, new[] { "USE", best.ToString() });
        }

        // ------------------------------------------------------------ Árvore da Ascensão
        /// <summary>ASC INFO | ASC LEARN &lt;nó&gt; | ASC RESET (custa ouro; devolve todos os pontos).</summary>
        private string AscensionCmd(Session s, Character c, string[] p)
        {
            var a = c.Ascension;
            string sub = p.Length > 1 ? p[1].ToUpperInvariant() : "INFO";
            switch (sub)
            {
                case "INFO":
                    s.SentAscVersion = int.MinValue;
                    return a.Unlocked ? $"OK Ascensão {a.Level} ({a.Points} pontos livres)" : $"OK a Ascensão libera no {AscensionTree.UnlockText}";
                case "LEARN":
                {
                    int id = Int(p, 2);
                    if (!a.Learn(c.Class, id, out var err)) return "ERR " + err;
                    var n = AscensionTree.Get(id)!;
                    c.Hp = Math.Min(c.Hp, c.MaxHp); c.Mp = Math.Min(c.Mp, c.MaxMp);
                    return $"OK {n.Name} {a.RankOf(id)}/{n.MaxRank}";
                }
                case "RESET":
                {
                    int spent = a.Spent;
                    if (spent == 0) return "ERR nenhum ponto gasto";
                    long cost = AscensionTree.ResetCost(spent);
                    if (c.Gold < cost) return $"ERR ouro insuficiente ({cost:N0})";
                    c.Gold -= cost;
                    a.ResetNodes();
                    c.Hp = Math.Min(c.Hp, c.MaxHp); c.Mp = Math.Min(c.Mp, c.MaxMp);
                    return $"OK pontos devolvidos por {cost} ouro";
                }
                default: return "ERR ASC INFO | LEARN <nó> | RESET";
            }
        }

        /// <summary>
        /// Maestria de skills (design/gdd/master-skills.md): <c>MST INFO</c>, <c>MST LEARN &lt;skill&gt;</c> (um rank) e <c>MST RESET</c>
        /// (devolve os pontos pelo mesmo preço da Árvore). O estado vai no <c>@ASC</c> (campos 7 e 8).
        /// </summary>
        private string MasteryCmd(Session s, Character c, string[] p)
        {
            var a = c.Ascension;
            string sub = p.Length > 1 ? p[1].ToUpperInvariant() : "INFO";
            switch (sub)
            {
                case "INFO":
                    s.SentAscVersion = int.MinValue;
                    if (!a.Unlocked) return $"OK a Maestria libera junto com a Ascensão, no {AscensionTree.UnlockText}";
                    var known = SkillCatalog.All.Where(k => SkillMastery.Eligible(k, c.Class) && a.MasteryRank(k.Id) > 0)
                                                .Select(k => $"{k.Name} {a.MasteryRank(k.Id)}/{SkillMastery.MaxRank}");
                    return $"OK Maestria: {a.MasteryPoints} ponto(s) livre(s)" + (known.Any() ? " · " + string.Join(", ", known) : "");
                case "LEARN":
                {
                    int id = Int(p, 2);
                    if (!a.LearnMastery(c, id, out var err)) return "ERR " + err;
                    var k = SkillCatalog.Find(id)!;
                    int r = a.MasteryRank(id);
                    return $"OK {k.Name} {r}/{SkillMastery.MaxRank}: {SkillMastery.Describe(k, r)}";
                }
                case "RESET":
                {
                    int spent = a.MasterySpent;
                    if (spent == 0) return "ERR nenhum ponto de Maestria gasto";
                    long cost = AscensionTree.ResetCost(spent);
                    if (c.Gold < cost) return $"ERR ouro insuficiente ({cost:N0})";
                    c.Gold -= cost;
                    a.ResetMastery();
                    return $"OK pontos de Maestria devolvidos por {cost} ouro";
                }
                default: return "ERR MST INFO | LEARN <skill> | RESET";
            }
        }

        /// <summary>@ASC liberado;nível;exp;próximo;pontos;nó:rank,nó:rank;pontos de Maestria;skill:rank,skill:rank</summary>
        private void SendAscension(Session s, Character c)
        {
            var a = c.Ascension;
            s.SentAscVersion = a.Version;
            var nodes = string.Join(",", a.Ranks.Where(kv => kv.Value > 0).Select(kv => kv.Key + ":" + kv.Value));
            var mastery = string.Join(",", a.Mastery.Where(kv => kv.Value > 0).Select(kv => kv.Key + ":" + kv.Value));
            s.Outbox.Add($"@ASC {(a.Unlocked ? 1 : 0)};{a.Level};{a.Exp};{AscensionTree.ExpToNext(a.Level)};{a.Points};{nodes};{a.MasteryPoints};{mastery}");
        }

        /// <summary>DROP &lt;slot&gt;: larga o item da mochila no chão, aos pés do herói (fica reservado ao dono por um tempo).</summary>
        private string DropToGround(Character c, string[] p)
        {
            int slot = Int(p, 1);
            var it = c.Inventory.Get(slot);
            if (it == null) return "ERR slot vazio";
            if (!ItemRules.CanLeaveOwner(it, LeaveReason.Drop, out var bound)) return "ERR " + bound;
            if (c.IsDead) return "ERR você está caído";
            c.Inventory.Remove(slot);
            var map = MapOf(c.MapId);
            var g = new GroundItem
            {
                Id = _ids.Next(), Item = it, MapId = c.MapId,
                X = map.ClampCoord(c.X + _rng.Range(-0.6f, 0.6f)), Z = map.ClampCoord(c.Z + _rng.Range(-0.6f, 0.6f)),
                OwnerId = c.Id, OwnerPartyId = 0, ReservedUntil = _time + ReservedSeconds, ExpiresAt = _time + GroundItemSeconds,
                DroppedBy = c.Id
            };
            _ground[g.Id] = g;
            return $"OK {it.DisplayName} no chão";
        }

        private string Rune(Character c, string[] p)
        {
            int js = Int(p, 1), ts = Int(p, 2);
            var rune = c.Inventory.Get(js); var target = c.Inventory.Get(ts);
            if (rune == null || target == null || js == ts) return "ERR slots inválidos";
            var r = RuneService.Apply(rune, target, _rng);
            if (!r.Applied) return "ERR " + r.Message;
            c.Inventory.ConsumeOne(js);
            c.Inventory.Touch();
            return (r.Success ? "OK " : "FAIL ") + r.Message + $" -> {target.DisplayName}";
        }

        private static List<Item>? CollectSlots(Character c, string[] p, out string err)
        {
            err = "";
            var slots = p[1].Split(',').Select(PI).ToList();
            if (slots.Distinct().Count() != slots.Count) { err = "slots repetidos"; return null; }
            var items = new List<Item>();
            foreach (var sl in slots)
            {
                var it = c.Inventory.Get(sl);
                if (it == null) { err = $"slot {sl} vazio"; return null; }
                items.Add(it);
            }
            return items;
        }

        private string RequireTown(Character c) => c.MapId == Map.Id && Map.InSafeZone(c.X, c.Z) ? "" : "ERR só é possível na vila de Brasalume";

        // ------------------------------------------------------------ baú da cidade
        public const float VaultRange = 6.5f;

        /// <summary>"" se o personagem está na zona segura de uma cidade e perto de uma guardiã de baú.</summary>
        private string NearVault(Character c)
        {
            var map = MapOf(c.MapId);
            if (!map.InSafeZone(c.X, c.Z)) return "ERR o baú só abre dentro da cidade";
            foreach (var n in map.Npcs)
                if (n.Role == "vault" && MathK.Dist(c.X, c.Z, n.X, n.Z) <= VaultRange) return "";
            return "ERR chegue perto da guardiã do baú";
        }

        private string VaultOpen(Session s, Character c)
        {
            var why = NearVault(c); if (why != "") return why;
            s.VaultOpen = true;
            SendVault(s);
            return $"OK baú aberto ({Vault.Capacity} espaços)";
        }

        private string VaultPut(Session s, Character c, string[] p)
        {
            var why = NearVault(c); if (why != "") return why;
            int slot = Int(p, 1);
            var it = c.Inventory.Get(slot);
            if (it == null) return "ERR slot vazio";
            if (!c.Vault.CanStore(it, out var err)) return "ERR " + err;
            int qty = p.Length > 2 ? Int(p, 2) : it.Quantity;
            if (qty <= 0 || qty > it.Quantity) return "ERR quantidade inválida";
            Item moving;
            if (qty == it.Quantity) moving = it;
            else moving = Item.Restore(it.Def, it.Level, qty, it.Luck, it.Skill, it.AdditionalOption, it.Ascended, it.Durability);
            int cellV = p.Length > 3 ? Int(p, 3) : -1;
            if (!(cellV >= 0 && moving == it && c.Vault.Items.Put(cellV, moving)) && !c.Vault.Items.TryAdd(moving, out _)) return "ERR baú cheio";
            if (moving == it) c.Inventory.Remove(slot);
            else { it.Quantity -= qty; c.Inventory.Touch(); }
            s.VaultOpen = true;
            return $"OK guardou {moving.DisplayName}";
        }

        private string VaultTake(Session s, Character c, string[] p)
        {
            var why = NearVault(c); if (why != "") return why;
            int slot = Int(p, 1);
            var it = c.Vault.Items.Get(slot);
            if (it == null) return "ERR espaço do baú vazio";
            int qty = p.Length > 2 ? Int(p, 2) : it.Quantity;
            if (qty <= 0 || qty > it.Quantity) return "ERR quantidade inválida";
            Item moving = qty == it.Quantity ? it : Item.Restore(it.Def, it.Level, qty, it.Luck, it.Skill, it.AdditionalOption, it.Ascended, it.Durability);
            int cellI = p.Length > 3 ? Int(p, 3) : -1;
            if (!(cellI >= 0 && moving == it && c.Inventory.Put(cellI, moving)) && !c.Inventory.TryAdd(moving, out _)) return "ERR inventário cheio";
            if (moving == it) c.Vault.Items.Remove(slot);
            else { it.Quantity -= qty; c.Vault.Items.Touch(); }
            s.VaultOpen = true;
            return $"OK retirou {moving.DisplayName}";
        }

        private string VaultGold(Session s, Character c, string[] p, bool deposit)
        {
            var why = NearVault(c); if (why != "") return why;
            if (!TryPL(p[1], out var amount) || amount <= 0) return "ERR quantia inválida";
            string err;
            if (deposit)
            {
                if (amount > c.Gold) return "ERR ouro insuficiente";
                if (!c.Vault.AddGold(amount, out err)) return "ERR " + err;
                c.Gold -= amount;
            }
            else
            {
                if (!c.Vault.TakeGold(amount, out err)) return "ERR " + err;
                c.Gold += amount;
            }
            c.Inventory.Touch();
            s.VaultOpen = true;
            return deposit ? $"OK guardou {amount:N0} de ouro" : $"OK retirou {amount:N0} de ouro";
        }

        /// <summary>WARP sem argumento lista os destinos; WARP &lt;código|id&gt; cobra ouro e exige o nível do mapa.</summary>
        private string Warp(Session s, Character c, string[] p)
        {
            if (p.Length < 2)
                return "OK destinos: " + string.Join(" | ", _maps.Values.Where(m => m.WarpCode != "").OrderBy(m => m.Id).Select(m => $"{m.WarpCode} ({m.Name}, nível {m.MinLevel}, {m.WarpCost} ouro)"));
            var arg = p[1].ToUpperInvariant();
            var dest = _maps.Values.FirstOrDefault(m => m.WarpCode != "" && (m.WarpCode == arg || m.Id.ToString() == arg));   // Fortaleza: só pelo portal
            if (dest == null) return "ERR destino desconhecido (WARP para listar)";
            if (c.IsDead) return "ERR você está caído";
            if (c.IsChaotic) return "ERR caóticos não podem usar o teleporte";   // PK: viagem restrita, os portais seguem abertos (party-and-pk.md §3.7)
            if (c.Level < dest.MinLevel) return $"ERR {dest.Name} exige nível {dest.MinLevel}";
            if (!EventMapOpen(dest)) return dest.Id == MapDefinition.ArenaId ? $"ERR {dest.Name} só abre na hora da {ArenaName} (horas ímpares, :15; a entrada fecha quando a 1ª rodada começa)"
                                                                         : $"ERR {dest.Name} só abre na hora da {VigilName} (horas pares, :45)";
            if (c.Gold < dest.WarpCost) return $"ERR ouro insuficiente ({dest.WarpCost})";
            if (_time - s.LastAttackTime < 5) return "ERR espere 5 s depois de lutar";
            c.Gold -= dest.WarpCost;
            Transfer(s, c, dest, dest.RespawnX + _rng.Range(-1.5f, 1.5f), dest.RespawnZ + _rng.Range(-1.5f, 1.5f));
            if (ArenaSpectator(c)) return $"OK teleportado para {dest.Name} (a luta já começou: você assiste da arquibancada)";
            return $"OK teleportado para {dest.Name}" + (dest.WarpCost > 0 ? $" (-{dest.WarpCost} ouro)" : "");
        }

        private string ForgePreview(Character c, string[] p)
        {
            var items = CollectSlots(c, p, out var err);
            if (items == null) return "ERR " + err;
            var r = _forge.Preview(items);
            return r.Success ? $"OK {r.RecipeName}: taxa {r.RatePercent}% custo {r.GoldCost} ouro" : "ERR " + r.Message;
        }

        private string Forge(Character c, string[] p)
        {
            var town = RequireTown(c); if (town != "") return town;
            var items = CollectSlots(c, p, out var err);
            if (items == null) return "ERR " + err;
            // Item novo (asas, Arma do Vórtice): tem de caber na mochila no lugar do que sai, senão some depois de cobrar.
            // As penas podem sobrar na pilha, então contam como se ficassem.
            var make = _forge.FindRecipe(items)?.Creates(c.Class);
            if (make != null && !c.Inventory.CanReceive(items.Where(i => i.Def != ItemDatabase.EmberFeather).Select(i => c.Inventory.IndexOf(i)), new[] { new Item(make) }))
            {
                var (w, h) = ItemSize.Of(make);
                return $"ERR sem espaço na mochila para {make.Name}: libere um espaço de {w}×{h} antes de usar a Forja";
            }
            // imposto da Fortaleza sobre o custo da receita, cobrado junto (castle-siege.md §3.7)
            var pre = _forge.Preview(items);
            long tax = pre.Success ? SiegeTax.Of(pre.GoldCost, TaxRateNow) : 0;
            if (tax > 0 && c.Gold < pre.GoldCost + tax) return $"ERR ouro insuficiente ({pre.GoldCost + tax}, com imposto {tax})";
            long gold = c.Gold - tax;
            var r = _forge.Mix(items, ref gold, c.Class);
            if (r.RecipeName == "") return "ERR " + r.Message;
            c.Gold = gold;
            ChargeTax(c, tax);
            foreach (var it in r.Consumed) c.Inventory.RemoveItem(it);
            foreach (var it in r.Outputs)
                if (!c.Inventory.Contains(it) && !c.Inventory.TryAdd(it, out _)) LogLine($"ERRO Forja: {it.DisplayName} de {c.Name} não coube na mochila");
            c.Inventory.Touch();
            return (r.Success ? "OK " : "FAIL ") + $"{r.RecipeName} ({r.RatePercent}%): {r.Message}";
        }

        private string Buy(Character c, string[] p)
        {
            var town = RequireTown(c); if (town != "") return town;
            var def = ItemDatabase.Get(Int(p, 1));
            if (def == null || def.ShopPrice <= 0) return "ERR item não vendido na loja";
            int qty = p.Length > 2 ? Math.Clamp(Int(p, 2), 1, Math.Max(1, def.MaxStack)) : 1;
            if (!def.IsPotion) qty = 1;
            long price = (long)def.ShopPrice * qty;
            long tax = SiegeTax.Of(price, TaxRateNow);   // imposto da Fortaleza por cima do preço (castle-siege.md §3.7)
            long cost = price + tax;
            if (c.Gold < cost) return $"ERR ouro insuficiente ({cost})";
            if (!c.Inventory.TryAdd(new Item(def) { Quantity = qty }, out _)) return "ERR inventário cheio";
            c.Gold -= cost;
            ChargeTax(c, tax);
            return tax > 0 ? $"OK comprou {def.Name} x{qty} por {cost} ouro (imposto {tax})" : $"OK comprou {def.Name} x{qty} por {cost} ouro";
        }

        /// <summary>Itens que pedem confirmação para vender ao NPC: refino +7 ou mais, ou Ascendente.</summary>
        public const int SellConfirmMinLevel = 7;
        public static bool NeedsSellConfirm(Item it) => it.Level >= SellConfirmMinLevel || it.Rarity == ItemRarity.Ascended;

        public static long SellPrice(Item it)
        {
            if (it.Def.ShopPrice > 0 && it.Level == 0) return Math.Max(1, (long)it.Def.ShopPrice * it.Quantity / 4);
            if (it.Def.IsRune) return 50_000;
            if (it.Def.IsPotion) return 5L * it.Quantity;
            return 200 + it.Level * it.Level * 150L + (it.Rarity == ItemRarity.Ascended ? 5_000 : 0);
        }

        private string Sell(Character c, string[] p)
        {
            var town = RequireTown(c); if (town != "") return town;
            int slot = Int(p, 1);
            var it = c.Inventory.Get(slot);
            if (it == null) return "ERR slot vazio";
            long price = SellPrice(it);
            bool confirmed = p.Length > 2 && p[2].ToUpperInvariant() == "SIM";
            if (NeedsSellConfirm(it) && !confirmed)   // aviso antes de vender item valioso (decidido por Alex Lima em 2026-11-29)
                return $"ERR confirme: {it.DisplayName} vale só {price:N0} ouro na loja. Clique em Vender de novo para confirmar";
            c.Inventory.Remove(slot);
            c.Gold += price;
            return $"OK vendeu {it.DisplayName} por {price} ouro";
        }

        private string Repair(Character c)
        {
            var town = RequireTown(c); if (town != "") return town;
            long cost = 0;
            foreach (var it in c.Equipment.Values) cost += ForgeCost.Scale((it.MaxDurability - it.Durability) * (20L + it.Level * 15), it.Def);
            if (c.Gold < cost) return $"ERR ouro insuficiente ({cost})";
            c.Gold -= cost;
            foreach (var it in c.Equipment.Values) it.Durability = it.MaxDurability;
            c.Inventory.Touch();
            return $"OK reparado por {cost} ouro";
        }

        private string Say(Session s, Character c, string text)
        {
            text = Clean(text);
            if (text.Length == 0) return "ERR mensagem vazia";
            if (text.Length > 120) text = text.Substring(0, 120);
            if (_time - s.LastChatTime < 0.7) return "ERR aguarde para falar de novo";
            s.LastChatTime = _time;
            if (text.StartsWith("/p ") || text.StartsWith("/g "))
            {
                if (!_partyOf.TryGetValue(c.Id, out var pid)) return "ERR você não está em grupo";
                foreach (var mid in _parties[pid].Members) { var m = CharById(mid); if (m != null) Push(m, $"@EV CHAT;party;{c.Name};{text.Substring(3)}"); }
                return "OK";
            }
            BroadcastNear(c.MapId, c.X, c.Z, $"@EV CHAT;say;{c.Name};{text}");
            return "OK";
        }

        // ------------------------------------------------------------ party
        private string PartyCmd(Character c, string[] p)
        {
            string sub = p[1].ToUpperInvariant();
            if (sub == "INVITE")
            {
                var t = CharByName(p[2]);
                if (t == null || t == c) return "ERR jogador não encontrado";
                if (_partyOf.ContainsKey(t.Id)) return "ERR jogador já está em um grupo";
                if (_partyOf.TryGetValue(c.Id, out var pid) && (_parties[pid].LeaderId != c.Id || _parties[pid].IsFull)) return "ERR só o líder convida, e o grupo tem no máximo 5";
                var ts = SessionOf(t.Id)!;
                ts.PendingInviteFrom = c.Id; ts.PendingInviteAt = _time;
                Push(ts, $"@EV INVITE;{c.Name}");
                return $"OK convite enviado para {t.Name}";
            }
            var s = SessionOf(c.Id)!;
            if (sub == "ACCEPT")
            {
                var inviter = CharById(s.PendingInviteFrom);
                bool late = _time - s.PendingInviteAt > PartyInviteSeconds;
                s.PendingInviteFrom = 0;
                if (inviter == null || late) return "ERR convite expirado";
                if (_partyOf.ContainsKey(c.Id)) return "ERR você já está em um grupo";
                if (!_partyOf.TryGetValue(inviter.Id, out var pid))
                {
                    var np = new Party { Id = _nextPartyId++, LeaderId = inviter.Id };
                    np.Members.Add(inviter.Id);
                    _parties[np.Id] = np; _partyOf[inviter.Id] = np.Id; pid = np.Id;
                }
                var party = _parties[pid];
                if (party.IsFull) return "ERR grupo cheio";
                party.Members.Add(c.Id); _partyOf[c.Id] = pid;
                SendParty(party);
                return "OK entrou no grupo";
            }
            if (sub == "LEAVE") { return LeaveParty(c) ? "OK saiu do grupo" : "ERR você não está em grupo"; }
            return "ERR use PARTY INVITE <nome> | ACCEPT | LEAVE";
        }

        private bool LeaveParty(Character c)
        {
            if (!_partyOf.TryGetValue(c.Id, out var pid)) return false;
            var party = _parties[pid];
            party.Members.Remove(c.Id); _partyOf.Remove(c.Id);
            Push(c, "@EV PARTY;0;");
            if (party.Members.Count <= 1)
            {
                foreach (var m in party.Members) { _partyOf.Remove(m); var mc = CharById(m); if (mc != null) Push(mc, "@EV PARTY;0;"); }
                _parties.Remove(pid);
            }
            else
            {
                if (party.LeaderId == c.Id) party.LeaderId = party.Members[0];
                SendParty(party);
            }
            return true;
        }

        private void SendParty(Party party)
        {
            var names = string.Join(",", party.Members.Select(CharById).Where(x => x != null).Select(x => x!.Id + ":" + x.Name));
            foreach (var mid in party.Members) { var m = CharById(mid); if (m != null) Push(m, $"@EV PARTY;{party.Id};{party.LeaderId};{names}"); }
        }

        /// <summary>
        /// GM KIT [refino]: monta um herói "da faixa" para o playtest do ritmo de abates (design/balance/ritmo-de-abates.md),
        /// com as mesmas regras do <c>Build/Ritmo</c>: pontos livres por classe (física 55% FOR e 25% AGI; arqueiro 55% AGI e
        /// 25% FOR; Lâmina 40% FOR e 35% ENE; mágica até 30 de FOR, 55% ENE e 20% AGI; o resto em VIT) e, em cada slot, o
        /// melhor item que a classe aceita entre os que caem até o nível + 10, com o refino pedido (asas e joias sem refino).
        /// Põe também 2 pilhas da melhor poção de vida e de mana da loja, nos atalhos Q e W. O que estava equipado vai para a mochila; se não couber, o slot fica como estava. Ex.: <c>GM KIT</c> (+7), <c>GM KIT 0</c>.
        /// </summary>
        private const int KitPotionStacks = 2;   // pilhas de cada poção no GM KIT

        /// <summary>
        /// Distribui os pontos livres como um jogador da faixa (GM KIT e o simulador <c>Build/Ritmo</c>): primeiro os requisitos da arma
        /// da faixa da classe (a de maior nível de drop até o nível + 10, já refinada), depois a divisão da classe e o resto em vitalidade.
        /// Ex.: Arcanista 350 paga a força do Cajado do Rei Partido antes de pôr energia.
        /// </summary>
        public static void SpendKitPoints(Character c, int refine)
        {
            var mask = ClassDefinition.MaskOf(c.Class);
            var band = ItemDatabase.All.Where(d => d.IsWeapon && !d.Epic && d.DropLevel <= c.Level + 10 && (d.AllowedClasses & mask) != 0)
                .OrderByDescending(d => d.DropLevel).FirstOrDefault();
            if (band != null)
            {
                var it = new Item(band, refine);
                int str = it.RequiredStrength - c.Stats.Strength, agi = it.RequiredAgility - c.Stats.Agility, ene = band.ReqEnergy - c.Stats.Energy;
                if (str > 0 && str <= c.FreePoints) c.AddPoints(StatType.Strength, str, out _);
                if (agi > 0 && agi <= c.FreePoints) c.AddPoints(StatType.Agility, agi, out _);
                if (ene > 0 && ene <= c.FreePoints) c.AddPoints(StatType.Energy, ene, out _);
            }
            int fp = c.FreePoints;
            bool magic = c.Class == CharacterClass.Arcanist || c.Class == CharacterClass.Invoker;
            if (magic) { c.AddPoints(StatType.Energy, fp * 55 / 100, out _); c.AddPoints(StatType.Agility, fp * 20 / 100, out _); }
            // a Lâmina é meio mágica, mas sem agilidade todo golpe a acerta (taxa de defesa quase zero)
            else if (c.Class == CharacterClass.Bladeweaver) { c.AddPoints(StatType.Strength, fp * 30 / 100, out _); c.AddPoints(StatType.Energy, fp * 30 / 100, out _); c.AddPoints(StatType.Agility, fp * 15 / 100, out _); }
            else if (c.Class == CharacterClass.Ranger) { c.AddPoints(StatType.Agility, fp * 55 / 100, out _); c.AddPoints(StatType.Strength, fp * 25 / 100, out _); }
            else { c.AddPoints(StatType.Strength, fp * 55 / 100, out _); c.AddPoints(StatType.Agility, fp * 25 / 100, out _); }
            if (c.FreePoints > 0) c.AddPoints(StatType.Vitality, c.FreePoints, out _);
        }

        private string GmKit(Character c, int refine)
        {
            SpendKitPoints(c, refine);

            var done = new HashSet<EquipSlot>();
            int equipped = 0;
            foreach (var def in ItemDatabase.All.Where(d => d.Slot != EquipSlot.None && d.Slot != EquipSlot.Mount && d.Slot != EquipSlot.Pet && d.DropLevel <= c.Level + 10)
                         .OrderBy(d => d.Slot == EquipSlot.RightHand ? 0 : 1).ThenByDescending(d => d.DropLevel).ThenByDescending(d => d.MaxDamage + d.MagicPowerPercent + d.Defense + d.ReqLevel))
            {
                var slot = def.Slot == EquipSlot.Ring1 && done.Contains(EquipSlot.Ring1) ? EquipSlot.Ring2 : def.Slot;
                if (done.Contains(slot)) continue;
                bool noRefine = def.Slot is EquipSlot.Wings or EquipSlot.Amulet or EquipSlot.Ring1 or EquipSlot.Ring2;
                var it = new Item(def, noRefine ? 0 : refine);
                if (!c.CanEquip(it, out _)) continue;
                if (c.Equipment.ContainsKey(slot) && !c.Unequip(slot, out _)) { done.Add(slot); continue; }   // mochila cheia: fica como está
                if (!c.Inventory.TryAdd(it, out var inv)) { done.Add(slot); continue; }
                if (!c.Equip(inv, out _)) { c.Inventory.Remove(inv); continue; }   // o segundo anel vai para o slot livre
                done.Add(slot); equipped++;
            }
            // poções: a medição cura sem limite; no jogo o herói caça com a mochila cheia delas (a melhor de vida e de mana da faixa)
            int potions = 0;
            foreach (var type in new[] { PotionType.Health, PotionType.Mana })
            {
                var best = ItemDatabase.All.Where(d => d.Kind == ItemKind.Potion && d.Potion == type && d.ShopPrice > 0 && d.DropLevel <= c.Level + 10)
                    .OrderByDescending(d => d.PotionAmount).FirstOrDefault();
                if (best == null) continue;
                int q = type == PotionType.Health ? 0 : 1;   // Q = vida, W = mana
                for (int i = 0; i < Character.QuickSlotCount; i++) if (c.QuickSlots[i] == best.Id) c.QuickSlots[i] = 0;
                c.QuickSlots[q] = best.Id;
                for (int i = 0; i < KitPotionStacks; i++)
                {
                    var stack = new Item(best) { Quantity = best.MaxStack };
                    if (!c.Inventory.TryAdd(stack, out _)) break;
                    potions += best.MaxStack;
                }
            }
            c.Hp = c.MaxHp; c.Mp = c.MaxMp; c.Vigor = c.MaxVigor;
            return $"OK kit do nível {c.Level}: {equipped} itens +{refine}, {potions} poções, pontos distribuídos (vida {c.MaxHp})";
        }

        // ------------------------------------------------------------ GM (testes)
        private string Gm(Session s, Character c, string[] p)
        {
            if (p.Length < 2) return "ERR use GM <comando> (KICK|BAN|UNBAN|MUTE|UNMUTE|INFO|GOTO|BRING|AVISO|LEVEL|GOLD|RUNES|SKILLS|KIT|EVENT|RIFT|VIGIL|ARENA|HEAL|ITEM|TP|ASC)";
            string? mod;
            _gmIssuer = s;   // a moderação pelo Realm responde para esta sessão
            try { mod = GmModeration(s, c, p); }
            finally { _gmIssuer = null; }
            if (mod != null) return mod;
            LogLine($"GM {s.Account?.Name ?? c.Name} ({c.Name}): {string.Join(" ", p)}");   // comandos que mexem em nível, ouro e itens
            switch (p[1].ToUpperInvariant())
            {
                case "LEVEL":
                    int target = Math.Clamp(Int(p, 2), 1, Character.MaxLevel);
                    while (c.Level < target) c.GainExperience(Character.ExpToNext(c.Level) - c.Experience);
                    RankUpdate(c);
                    return $"OK nível {c.Level}";
                case "GOLD": c.Gold += PL(p[2]); return $"OK ouro {c.Gold}";
                case "RUNES":
                    foreach (var d in new[] { ItemDatabase.RuneOfDawn, ItemDatabase.RuneOfDawn, ItemDatabase.RuneOfDawn, ItemDatabase.RuneOfEclipse, ItemDatabase.RuneOfEclipse, ItemDatabase.VitalRune, ItemDatabase.VortexCrystal })
                        c.Inventory.TryAdd(new Item(d), out _);
                    return "OK runas adicionadas";
                case "EVENT": return "OK " + StartInvasionNow();
                case "ARENA":
                    if (!HasArena) return "ERR mundo sem Arena";
                    if (ArenaActive) return "ERR a arena já está em andamento";
                    if (!ArenaOpenForEntry) { WarnArena(ArenaEntrySeconds); return $"OK entrada da arena aberta por {ArenaEntrySeconds} s (GM ARENA de novo começa já)"; }
                    _arenaPhase = ArenaPhase.Closed; StartArena(); return ArenaActive ? "OK arena começou" : "ERR arena cancelada (heróis insuficientes)";
                case "VIGIL": if (_vigilActive) return "ERR a vigília já começou"; if (!HasVigil) return "ERR mundo sem Santuário"; StartVigil(); return "OK vigília iniciada";
                case "RIFT": if (_riftActive) return "ERR a fenda já está aberta"; StartRift(); return "OK fenda aberta na Escarpa";
                case "HEAL": c.Hp = c.MaxHp; c.Mp = c.MaxMp; return "OK";
                case "KIT": return GmKit(c, p.Length > 2 ? Math.Clamp(Int(p, 2), 0, Item.MaxLevel) : 7);
                case "SKILLS":
                    foreach (var sk in SkillCatalog.ForClass(c.Class)) if (sk.Source == SkillSource.Book) c.LearnSkill(sk.Id);
                    return "OK todas as skills da classe aprendidas";
                case "ASC":
                {   // GM ASC <nível>: libera e define o nível de Ascensão (testes e capturas)
                    c.Ascension.Unlocked = true;
                    c.Ascension.Level = Math.Clamp(Int(p, 2), 0, AscensionTree.MaxLevel);
                    c.Ascension.Touch();
                    return $"OK Ascensão {c.Ascension.Level}";
                }
                case "TP":
                {   // teleporte no mesmo mapa (capturas e testes); não para dentro de parede
                    var map = MapOf(c.MapId);
                    if (p.Length < 4 || !TryPF(p[2], out var tx) || !TryPF(p[3], out var tz)) return "ERR GM TP x z";
                    float x = map.ClampCoord(tx), z = map.ClampCoord(tz);
                    if (map.IsBlocked(x, z)) return "ERR lugar bloqueado";
                    c.X = x; c.Z = z;
                    return $"OK {Protocol.F(x)} {Protocol.F(z)}";
                }
                case "ITEM":
                {
                    var def = ItemDatabase.Get(Int(p, 2));
                    if (def == null) return "ERR item inexistente";
                    var it = new Item(def, p.Length > 3 ? Int(p, 3) : 0);
                    if (def.MaxStack > 1) it.Quantity = def.MaxStack;
                    return c.Inventory.TryAdd(it, out _) ? $"OK {it.DisplayName}" : "ERR inventário cheio";
                }
                default: return "ERR GM KICK|BAN|UNBAN|MUTE|UNMUTE|INFO|GOTO|BRING|AVISO|LEVEL|GOLD|RUNES|SKILLS|KIT|EVENT|RIFT|VIGIL|ARENA|HEAL|ITEM|TP|ASC";
            }
        }

        // ------------------------------------------------------------ agenda (ADR-0013): horários fixos do dia, fuso de Brasília
        private readonly EventSchedule _schedule;
        private readonly ScheduleCursor _scheduleCursor;
        private static EventSchedule DefaultSchedule(Action<string>? log)
        {
            var zone = ServerZone.Resolve(log);   // o log de início diz o fuso escolhido
            return EventSchedule.Default(zone, new SiegeCalendar(zone));
        }

        /// <summary>Próximo início de um evento da agenda (<see cref="EventSchedule.Invasion"/> ou <see cref="EventSchedule.Rift"/>).</summary>
        public DateTimeOffset? NextEventStart(string eventId) => _schedule.NextStart(eventId, _opt.Clock.UtcNow);

        /// <summary>Cada horário da agenda dispara uma vez: aviso 30 s antes e o início. Evento já aberto (GM) pula o horário.</summary>
        private void TickSchedule()
        {
            var due = _scheduleCursor.Advance(_schedule, _opt.Clock.UtcNow, _opt.Log);
            if (due.Count == 0) return;
            // um horário passou (aviso ou início): o "próximo evento" de todos muda; a contagem na HUD acompanha (ADR-0013 Decisão 9)
            if (due.Any(o => !o.IsWarning)) Broadcast(NextEventLine());
            if (_time < _opt.EventFirstDelay) return;   // carência depois de ligar: o horário passa sem disparar
            foreach (var o in due)
            {
                if (o.EventId == EventSchedule.Invasion)
                {
                    if (_eventActive) { if (!o.IsWarning) LogLine("agenda: Invasão já aberta, horário pulado"); continue; }
                    if (o.IsWarning) SysAll($"[Evento] O céu escurece ao sul de Brasalume... a Invasão das Cinzas começa em 30 segundos! (nível {MonsterCatalog.InvasionMinLevel}+)");
                    else StartInvasion();
                }
                else if (o.EventId == EventSchedule.Rift)
                {
                    if (_riftActive || !_maps.ContainsKey(MapDefinition.EscarpId)) { if (!o.IsWarning) LogLine("agenda: Fenda já aberta, horário pulado"); continue; }
                    if (o.IsWarning) SysAll($"[Evento] O gelo racha na Escarpa... a {RiftName} se abre em 30 segundos! (nível 80+, /warp ESCARPA)");
                    else StartRift();
                }
                else if (o.EventId == EventSchedule.Arena)
                {
                    if (ArenaActive || !HasArena) { if (!o.IsWarning) LogLine("agenda: Arena já em andamento, horário pulado"); continue; }
                    if (o.IsWarning) WarnArena(Math.Max(1, (o.StartUtc - _opt.Clock.UtcNow).TotalSeconds));
                    else if (ArenaOpenForEntry) { _arenaPhase = ArenaPhase.Closed; StartArena(); }
                }
                else if (o.EventId == EventSchedule.Vigil)
                {
                    if (_vigilActive || !HasVigil) { if (!o.IsWarning) LogLine("agenda: Vigília já aberta, horário pulado"); continue; }
                    if (o.IsWarning) WarnVigil();
                    else StartVigil();
                }
            }
        }

        // ------------------------------------------------------------ evento: Invasão das Cinzas
        private bool _eventActive;
        private double _eventEnds;
        private readonly List<int> _eventMonsters = new List<int>();
        public bool EventActive => _eventActive;

        private void TickEvent(float dt)
        {
            if (!_eventActive) return;   // quando começa vem da agenda (TickSchedule)
            _eventMonsters.RemoveAll(id => !_monsters.ContainsKey(id));
            if (_eventMonsters.Count == 0) { _eventActive = false; return; }
            if (_time >= _eventEnds)
            {
                foreach (var id in _eventMonsters) _monsters.Remove(id);
                _eventMonsters.Clear(); _eventActive = false;
                SysAll("As cinzas se dispersaram... a Invasão terminou sem vencedor.");
                Broadcast("@EV EVENT;0;Invasão das Cinzas");   // o cliente desliga a faixa do evento e o céu de cinza
            }
        }

        /// <summary>Console do servidor: começa a Invasão das Cinzas agora.</summary>
        public string StartInvasionNow()
        {
            if (_eventActive) return "A Invasão já está acontecendo.";
            StartInvasion();
            return "Invasão das Cinzas iniciada.";
        }

        private void StartInvasion()
        {
            _eventActive = true;
            _eventEnds = _time + _opt.EventDuration;
            float cx = Map.SafeX, cz = Map.SafeZ - (Map.HasWall ? Map.WallRadius + 24f : Map.SafeRadius + 10f);   // fora do portão sul (ou da área segura, sem muralha)
            var boss = Spawn(MonsterCatalog.AshHerald, cx, cz);
            boss.WanderRadius = 3;
            _eventMonsters.Add(boss.Id);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 0.785f;
                var m = Spawn(MonsterCatalog.Ashling, cx + (float)Math.Cos(a) * 5, cz + (float)Math.Sin(a) * 5);
                _eventMonsters.Add(m.Id);
            }
            SysAll($"[Evento] A Invasão das Cinzas chegou ao portão sul! Derrote o Arauto das Cinzas para ganhar runas. (nível {MonsterCatalog.InvasionMinLevel}+)");
            Broadcast("@EV EVENT;1;Invasão das Cinzas");
        }

        private void OnBossKilled(Monster m, Character owner)
        {
            if (m.Def == MonsterCatalog.CrimsonFrostColossus) return;   // a Fenda avisa por conta própria
            SysRealm($"[Evento] {owner.Name} derrotou o {m.Name}! As runas caíram no chão.");
            if (m.Def == MonsterCatalog.AshHerald) Broadcast("@EV EVENT;0;Invasão das Cinzas");
        }
    }
}
