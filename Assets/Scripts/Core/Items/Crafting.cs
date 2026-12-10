using System;
using System.Collections.Generic;
using Kezor.Core.Characters;

namespace Kezor.Core.Items
{
    /// <summary>Uma receita de crafting (design/gdd/crafting.md): materiais + ouro → item, com chance de sucesso.</summary>
    public sealed class RecipeDefinition
    {
        public int Id;
        public string Name = "";
        public ItemDefinition Result = null!;
        public int ResultQuantity = 1;
        public (ItemDefinition item, int qty)[] Inputs = Array.Empty<(ItemDefinition, int)>();
        public long GoldCost;
        /// <summary>Ofício mínimo (0 = qualquer herói; 1, 2 = precisa da 1ª/2ª profissão).</summary>
        public int MinTier;
        /// <summary>Chance base de sucesso em % (o Rochano soma o bônus da raça; máximo 100).</summary>
        public int SuccessPercent = 100;
        /// <summary>Receita de equipamento: o resultado pode sair "obra-prima" (com Sorte).</summary>
        public bool IsGear => Result.Slot != EquipSlot.None;
    }

    /// <summary>
    /// Catálogo de receitas e a regra do crafting. Receitas de base (refinar materiais, poções) e uma receita por equipamento
    /// de conjunto/arma de nível 15 a 65, gerada pelo nível de drop do item: quanto mais alto, mais materiais, ouro e ofício.
    /// </summary>
    /// <example><code>
    /// var r = CraftingCatalog.Get(1);
    /// var why = Crafting.Check(heroi, r, 1);                // "" = pode
    /// var made = Crafting.Craft(heroi, r, 1, rng, out var ok); // consome e (talvez) entrega
    /// </code></example>
    public static class CraftingCatalog
    {
        /// <summary>Chance de o equipamento sair obra-prima (com Sorte).</summary>
        public const int MasterworkPercent = 10;
        /// <summary>Receitas de equipamento: id = este valor + id do item.</summary>
        public const int GearRecipeBase = 10_000;

        private static readonly Dictionary<int, RecipeDefinition> ById = new Dictionary<int, RecipeDefinition>();
        public static readonly List<RecipeDefinition> All = new List<RecipeDefinition>();

        public static RecipeDefinition? Get(int id) => ById.TryGetValue(id, out var r) ? r : null;

        private static void Add(RecipeDefinition r) { ById[r.Id] = r; All.Add(r); }

        /// <summary>Ofício pedido por um equipamento: até o nível 20 nenhum, até o 45 o 1º, acima o 2º.</summary>
        public static int TierFor(int dropLevel) => dropLevel <= 20 ? 0 : dropLevel <= 45 ? 1 : 2;

        /// <summary>Chance base de um equipamento: 90% no nível 15, caindo 1 ponto a cada 2 níveis, mínimo 55%.</summary>
        public static int SuccessFor(int dropLevel) => Math.Max(55, 90 - Math.Max(0, dropLevel - 15) / 2);

        static CraftingCatalog()
        {
            Add(new RecipeDefinition { Id = 1, Name = "Lingote de Aço Rúnico", Result = ItemDatabase.RuneSteelIngot, Inputs = new[] { (ItemDatabase.BlackIronOre, 4) }, GoldCost = 200 });
            Add(new RecipeDefinition { Id = 2, Name = "Tecido Encantado", Result = ItemDatabase.EnchantedCloth, Inputs = new[] { (ItemDatabase.TannedHide, 3), (ItemDatabase.VeilThread, 2) }, GoldCost = 400 });
            Add(new RecipeDefinition { Id = 3, Name = "Poções Rubras (10)", Result = ItemDatabase.HealthPotion, ResultQuantity = 10, Inputs = new[] { (ItemDatabase.TannedHide, 2) }, GoldCost = 100 });
            Add(new RecipeDefinition { Id = 4, Name = "Poções Cerúleas (10)", Result = ItemDatabase.ManaPotion, ResultQuantity = 10, Inputs = new[] { (ItemDatabase.VeilThread, 1) }, GoldCost = 100 });
            Add(new RecipeDefinition { Id = 5, Name = "Poções Rubras Maiores (5)", Result = ItemDatabase.GreaterHealthPotion, ResultQuantity = 5, Inputs = new[] { (ItemDatabase.VeilThread, 1), (ItemDatabase.BurningAsh, 1) }, GoldCost = 500, MinTier = 1 });

            foreach (var d in ItemDatabase.All)
            {
                if (!d.IsUpgradable || d.IsWings || d.Epic || d.DropLevel < 15 || d.DropLevel > 65 || d.Id >= 3000) continue;
                bool cloth = d.ReqEnergy > d.ReqStrength || d.Kind == ItemKind.Staff || d.Kind == ItemKind.Tome;
                int big = d.Slot == EquipSlot.Armor || d.IsWeapon ? 2 : 1;           // peitoral e arma pedem o dobro
                int baseQty = (2 + d.DropLevel / 10) * big;
                var inputs = new List<(ItemDefinition, int)> { (cloth ? ItemDatabase.EnchantedCloth : ItemDatabase.RuneSteelIngot, baseQty) };
                if (d.DropLevel >= 25) inputs.Add((ItemDatabase.VeilThread, 1 + d.DropLevel / 20));
                if (d.DropLevel >= 45) inputs.Add((ItemDatabase.BurningAsh, d.DropLevel / 15 * big));
                if (d.DropLevel >= 65) inputs.Add((ItemDatabase.ShadowEssence, 2 * big));
                Add(new RecipeDefinition
                {
                    Id = GearRecipeBase + d.Id, Name = d.Name, Result = d, Inputs = inputs.ToArray(),
                    GoldCost = 1_000L * d.DropLevel * big, MinTier = TierFor(d.DropLevel), SuccessPercent = SuccessFor(d.DropLevel)
                });
            }
        }
    }

    /// <summary>A regra do crafting (o servidor confere a vila antes de chamar).</summary>
    public static class Crafting
    {
        /// <summary>Quantas vezes seguidas uma receita pode ser feita num comando.</summary>
        public const int MaxBatch = 50;

        /// <summary>Chance de sucesso deste herói na receita (base + bônus da raça, até 100%).</summary>
        public static int ChanceFor(Character c, RecipeDefinition r) => Math.Min(100, r.SuccessPercent + (r.SuccessPercent < 100 ? c.RaceDef.CraftBonusPercent : 0));

        /// <summary>Quantas unidades do item o herói tem na mochila.</summary>
        public static int Count(Character c, ItemDefinition d)
        {
            int n = 0;
            foreach (var (_, it) in c.Inventory.Items()) if (it.Def == d) n += it.Quantity;
            return n;
        }

        /// <summary>Por que não pode fazer a receita <paramref name="times"/> vezes ("" = pode).</summary>
        public static string Check(Character c, RecipeDefinition r, int times)
        {
            if (times < 1 || times > MaxBatch) return $"quantidade de 1 a {MaxBatch}";
            if (r.IsGear && times != 1) return "equipamento se faz um de cada vez";
            if (ProfessionCatalog.TierOf(c.ProfessionId) < r.MinTier) return $"requer o {r.MinTier}º ofício";
            if (c.Gold < r.GoldCost * times) return $"ouro insuficiente ({r.GoldCost * times})";
            foreach (var (item, qty) in r.Inputs)
                if (Count(c, item) < qty * times) return $"faltam materiais: {item.Name} {Count(c, item)}/{qty * times}";
            // cabe o resultado? (tirando os materiais que somem)
            var adding = new List<Item> { new Item(r.Result) { Quantity = r.ResultQuantity * times } };
            if (r.Result.MaxStack > 1 && r.ResultQuantity * times > r.Result.MaxStack) return "o resultado não cabe numa pilha";
            if (!c.Inventory.CanReceive(Array.Empty<int>(), adding)) return "mochila cheia";
            return "";
        }

        /// <summary>
        /// Faz a receita: cobra ouro e materiais e rola a chance (por unidade, para equipamento). Devolve os itens criados
        /// (já na mochila) e quantas tentativas deram certo. A falha consome tudo.
        /// </summary>
        public static List<Item> Craft(Character c, RecipeDefinition r, int times, IRandom rng, out int successes)
        {
            successes = 0;
            var made = new List<Item>();
            if (Check(c, r, times) != "") return made;
            c.Gold -= r.GoldCost * times;
            foreach (var (item, qty) in r.Inputs) Take(c, item, qty * times);
            int chance = ChanceFor(c, r);
            for (int i = 0; i < times; i++) if (chance >= 100 || rng.Roll(chance)) successes++;
            if (successes == 0) return made;
            var result = new Item(r.Result) { Quantity = r.ResultQuantity * successes };
            if (r.IsGear && rng.Roll(CraftingCatalog.MasterworkPercent)) result.Luck = true;   // obra-prima
            c.Inventory.TryAdd(result, out _);
            made.Add(result);
            return made;
        }

        private static void Take(Character c, ItemDefinition d, int qty)
        {
            // pilhas mais vazias primeiro, para liberar espaço
            var slots = new List<(int slot, Item it)>();
            foreach (var x in c.Inventory.Items()) if (x.item.Def == d) slots.Add(x);
            slots.Sort((a, b) => a.it.Quantity.CompareTo(b.it.Quantity));
            foreach (var (slot, it) in slots)
            {
                if (qty <= 0) break;
                int n = Math.Min(qty, it.Quantity);
                for (int k = 0; k < n; k++) c.Inventory.ConsumeOne(slot);
                qty -= n;
            }
        }
    }
}
