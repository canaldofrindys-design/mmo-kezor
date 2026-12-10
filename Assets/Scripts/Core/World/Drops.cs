using System;
using System.Collections.Generic;
using Kezor.Core.Items;

namespace Kezor.Core.World
{
    /// <summary>Item caído no chão. Fica reservado ao dono (e à party) por alguns segundos.</summary>
    public sealed class GroundItem
    {
        public int Id;
        public Item Item = null!;
        public float X, Z;
        public int MapId = 1;
        public int OwnerId;
        public int OwnerPartyId;
        public double ReservedUntil, ExpiresAt;
        /// <summary>Herói que tirou o item da própria mochila (DROP ou queda de assassino); 0 = drop de monstro ou já gravado.
        /// Antes de outro herói pegar, quem largou é gravado sem o item, para uma queda do servidor nunca deixar o item nos dois.</summary>
        public int DroppedBy;
    }

    /// <summary>Tabela de drop: chances em "por mil".</summary>
    public static class DropSystem
    {
        public const int ItemChancePerMil = 120;
        public const int RuneChancePerMil = 25;
        public const int PotionChancePerMil = 90;
        /// <summary>
        /// Opções do item que cai, como no MU (regras do OpenMU, <c>DefaultDropGenerator</c> e <c>GameConfigurationInitializerBase</c>):
        /// sorte 25%, skill 50% (só arma ou escudo com skill), opção adicional 25% com nível 1 a 3 (+4 a +12).
        /// Comparação completa em design/balance/drops-mu.md.
        /// </summary>
        public const int LuckChancePercent = 25, SkillChancePercent = 50, OptionChancePercent = 25, MaxDroppedOption = 3;
        /// <summary>Item excelente (Ascendente): 0,1% dos itens que caem (MU), chefe 20%.</summary>
        public const int AscendedChancePerMil = 1;
        /// <summary>
        /// Chance, em "por mil", de o item excelente vir com uma 2ª opção: 0,1% e no máximo 2 opções, como no MU (OpenMU,
        /// <c>ExcellentOptions</c>: <c>AddChance = 0.001</c>, <c>MaximumOptionsPerItem = 2</c>; a 1ª opção sai sempre).
        /// </summary>
        public const int SecondExcellentPerMil = 1;
        /// <summary>Ouro (zen) cai em metade das mortes: experiência ganha + 7 (MU).</summary>
        public const int ZenChancePercent = 50, ZenBase = 7;

        /// <summary>Sorteia 1 opção excelente (às vezes 2) entre as 6 da arma ou as 6 da armadura.</summary>
        public static AscendedOption RollExcellent(ItemDefinition def, IRandom rng)
        {
            var pool = def.IsWeapon ? Item.WeaponExcellent : Item.ArmorExcellent;
            var first = pool[rng.Next(0, pool.Length)];
            var opts = first;
            if (rng.RollPerMil(SecondExcellentPerMil))
            {
                var second = pool[rng.Next(0, pool.Length)];
                if (second == first) second = pool[(Array.IndexOf(pool, first) + 1) % pool.Length];
                opts |= second;
            }
            return opts;
        }
        public const int FeatherChancePerMil = 40;
        public const int FeatherMinLevel = 14;
        /// <summary>Insígnia da Fortaleza: 3‰ em monstros nível 80+ (monsters-and-drops.md §3.1, drops do cerco).</summary>
        public const int InsigniaChancePerMil = 3, InsigniaMinLevel = 80;
        /// <summary>Runa da Muralha (melhorias do castelo): 1‰ em monstros nível 80+ (monsters-and-drops.md §3.1).</summary>
        public const int WallRuneChancePerMil = 1, WallRuneBossChancePerMil = 100;   // chefe: 10%
        public const int JewelChancePerMil = 12;
        /// <summary>Orbe/pergaminho de skill: 1,5% (chefe 30%), entre os de nível de drop até o do monstro + 5.</summary>
        public const int SkillBookChancePerMil = 15;
        /// <summary>Material de crafting: 15% por abate (chefe sempre, 3 a 5), entre os de nível até o do monstro (crafting.md).</summary>
        public const int MaterialChancePerMil = 150;

        private static readonly ItemDefinition[] RunePool =
        { ItemDatabase.VortexCrystal, ItemDatabase.VortexCrystal, ItemDatabase.VitalRune, ItemDatabase.RuneOfEclipse, ItemDatabase.RuneOfDawn };

        public static Item RandomRune(IRandom rng) => new Item(RunePool[rng.Next(0, RunePool.Length)]);

        /// <param name="runeRate">Multiplicador da chance de runa (1 = MU; a Vertical Slice usa 10).</param>
        public static List<Item> Roll(MonsterDefinition m, IRandom rng, int runeRate = 1)
        {
            var drops = new List<Item>();
            for (int i = 0; i < m.GuaranteedRunes; i++) drops.Add(RandomRune(rng));
            if (rng.RollPerMil(Math.Min(1000, RuneChancePerMil * Math.Max(1, runeRate)))) drops.Add(RandomRune(rng));
            if (rng.RollPerMil(PotionChancePerMil))
            {
                var p = m.Level >= 70 && rng.Roll(50) ? (rng.Roll(65) ? ItemDatabase.SupremeHealthPotion : ItemDatabase.GreaterManaPotion)
                      : m.Level >= 20 && rng.Roll(50) ? ItemDatabase.GreaterHealthPotion : (rng.Roll(60) ? ItemDatabase.HealthPotion : ItemDatabase.ManaPotion);
                drops.Add(new Item(p) { Quantity = rng.Next(1, 4) });
            }
            int itemChance = m.Boss ? 1000 : ItemChancePerMil;
            if (rng.RollPerMil(itemChance))
            {
                var pool = new List<ItemDefinition>();
                foreach (var d in ItemDatabase.All) if (d.IsUpgradable && d.DropLevel <= m.Level + 5) pool.Add(d);
                if (pool.Count > 0)
                {
                    var def = pool[rng.Next(0, pool.Count)];
                    int maxLvl = Math.Min(m.Level / 10, 6);
                    var it = new Item(def, rng.Next(0, maxLvl + 1))
                    {
                        Luck = rng.Roll(LuckChancePercent),
                        Skill = def.WeaponSkill != 0 && rng.Roll(SkillChancePercent)   // MU: só armas/escudos que têm skill
                    };
                    if (rng.Roll(OptionChancePercent)) it.AdditionalOption = rng.Next(1, MaxDroppedOption + 1);
                    if (rng.RollPerMil(m.Boss ? 200 : AscendedChancePerMil))
                    {   // MU (OpenMU): o excelente cai sem refino e sempre com a skill da arma
                        it.Ascended = RollExcellent(def, rng);
                        it = new Item(def, 0) { Luck = it.Luck, Skill = def.WeaponSkill != 0, Ascended = it.Ascended, AdditionalOption = it.AdditionalOption };
                    }
                    drops.Add(it);
                }
            }
            // Chefe com drop especial (arma épica ou asas): um sempre cai.
            if (m.SpecialDrops.Length > 0)
            {
                var sd = ItemDatabase.Get(m.SpecialDrops[rng.Next(0, m.SpecialDrops.Length)]);
                if (sd != null) drops.Add(new Item(sd) { Skill = sd.WeaponSkill != 0, Luck = rng.Roll(30) });
            }
            // Pena de Brasa (forja de asas): só monstros nível 14+, para não mexer no ritmo do começo.
            if (m.Boss) drops.Add(new Item(ItemDatabase.EmberFeather) { Quantity = 3 });
            else if (m.Level >= FeatherMinLevel && rng.RollPerMil(FeatherChancePerMil)) drops.Add(new Item(ItemDatabase.EmberFeather));
            // Orbes e pergaminhos de skill (MU: caem de monstros a partir do nível de drop de cada um)
            if (rng.RollPerMil(m.Boss ? 300 : SkillBookChancePerMil))
            {
                var books = new List<ItemDefinition>();
                foreach (var d in ItemDatabase.All) if (d.IsSkillBook && d.DropLevel <= m.Level + 5) books.Add(d);
                if (books.Count > 0) drops.Add(new Item(books[rng.Next(0, books.Count)]));
            }
            // Joias: raras (1,2%; chefe 25%), do nível do monstro.
            if (rng.RollPerMil(m.Boss ? 250 : JewelChancePerMil))
            {
                var jewels = new List<ItemDefinition>();
                foreach (var d in ItemDatabase.All) if (d.IsJewel && d.DropLevel <= m.Level + 5) jewels.Add(d);
                if (jewels.Count > 0) drops.Add(new Item(jewels[rng.Next(0, jewels.Count)]));
            }
            // Insígnia da Fortaleza (cerco): por último, para não mudar a sorte dos outros drops
            if (m.Level >= InsigniaMinLevel && rng.RollPerMil(InsigniaChancePerMil)) drops.Add(new Item(ItemDatabase.FortressInsignia));
            if (m.Level >= InsigniaMinLevel && rng.RollPerMil(m.Boss ? WallRuneBossChancePerMil : WallRuneChancePerMil)) drops.Add(new Item(ItemDatabase.RuneOfTheWall));
            // Materiais de crafting (Direção 2.0): por último, para não mudar a sorte dos drops anteriores
            if (rng.RollPerMil(m.Boss ? 1000 : MaterialChancePerMil))
            {
                var mats = new List<ItemDefinition>();
                foreach (var d in ItemDatabase.CraftDrops) if (d.DropLevel <= m.Level) mats.Add(d);
                if (mats.Count > 0)
                    drops.Add(new Item(mats[rng.Next(0, mats.Count)]) { Quantity = m.Boss ? rng.Next(3, 6) : rng.Next(1, 3) });
            }
            return drops;
        }
    }
}
