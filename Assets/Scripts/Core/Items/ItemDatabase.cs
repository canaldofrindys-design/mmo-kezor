using System;
using System.Collections.Generic;
using System.Linq;
using Kezor.Core.Characters;

namespace Kezor.Core.Items
{
    /// <summary>Catálogo original de itens de Kezor.</summary>
    public static class ItemDatabase
    {
        private static readonly Dictionary<int, ItemDefinition> _byId = new Dictionary<int, ItemDefinition>();
        private static readonly List<ItemDefinition> _all = new List<ItemDefinition>();
        public static IReadOnlyList<ItemDefinition> All => _all;

        private const ClassMask W = ClassMask.Warden;

        // Runas
        public static readonly ItemDefinition RuneOfDawn = Add(new ItemDefinition { Id = 1000, Name = "Runa da Aurora", Kind = ItemKind.Rune, Rune = RuneType.Dawn, Value = 9_000_000 });
        public static readonly ItemDefinition RuneOfEclipse = Add(new ItemDefinition { Id = 1001, Name = "Runa do Eclipse", Kind = ItemKind.Rune, Rune = RuneType.Eclipse, Value = 6_000_000 });
        public static readonly ItemDefinition VitalRune = Add(new ItemDefinition { Id = 1002, Name = "Runa Vital", Kind = ItemKind.Rune, Rune = RuneType.Vital, Value = 4_500_000 });
        public static readonly ItemDefinition VortexCrystal = Add(new ItemDefinition { Id = 1003, Name = "Cristal do Vórtice", Kind = ItemKind.Rune, Rune = RuneType.Vortex, Value = 800_000 });

        // Poções
        public static readonly ItemDefinition HealthPotion = Add(new ItemDefinition { Id = 2000, Name = "Poção Rubra", Kind = ItemKind.Potion, Potion = PotionType.Health, PotionTier = 1, PotionAmount = 60, MaxStack = 50, ShopPrice = 40, DropLevel = 1, Value = 10 });
        public static readonly ItemDefinition GreaterHealthPotion = Add(new ItemDefinition { Id = 2001, Name = "Poção Rubra Maior", Kind = ItemKind.Potion, Potion = PotionType.Health, PotionTier = 2, PotionAmount = 250, MaxStack = 50, ShopPrice = 300, DropLevel = 20, Value = 75 });
        public static readonly ItemDefinition ManaPotion = Add(new ItemDefinition { Id = 2002, Name = "Poção Cerúlea", Kind = ItemKind.Potion, Potion = PotionType.Mana, PotionTier = 1, PotionAmount = 50, MaxStack = 50, ShopPrice = 50, DropLevel = 1, Value = 12 });

        // Armas — Guardião
        public static readonly ItemDefinition IronBlade = Add(new ItemDefinition { Id = 1, Name = "Lâmina de Ferro", Kind = ItemKind.Sword, Slot = EquipSlot.RightHand, MinDamage = 6, MaxDamage = 11, ReqStrength = 22, BaseDurability = 22, AllowedClasses = W, DropLevel = 1, ShopPrice = 800 });
        public static readonly ItemDefinition WarAxe = Add(new ItemDefinition { Id = 3, Name = "Machado de Guerra", Kind = ItemKind.Axe, Slot = EquipSlot.RightHand, MinDamage = 15, MaxDamage = 23, ReqStrength = 50, BaseDurability = 32, AllowedClasses = W, DropLevel = 15, ShopPrice = WeaponShopPriceDl15 });
        public static readonly ItemDefinition StormBlade = Add(new ItemDefinition { Id = 2, Name = "Montante da Tempestade", Kind = ItemKind.Sword, Slot = EquipSlot.RightHand, MinDamage = 28, MaxDamage = 40, ReqStrength = 90, BaseDurability = 40, AllowedClasses = W, DropLevel = 30 });
        // Arma especial (Forja)
        public static readonly ItemDefinition VortexBlade = Add(new ItemDefinition { Id = 30, Name = "Lâmina do Vórtice", Kind = ItemKind.Sword, WeaponSkill = 54, Slot = EquipSlot.RightHand, MinDamage = 45, MaxDamage = 62, ReqStrength = 110, BaseDurability = 60, AllowedClasses = ClassMask.All});

        // Escudos
        public static readonly ItemDefinition BronzeShield = Add(new ItemDefinition { Id = 120, Name = "Escudo de Bronze", Kind = ItemKind.Shield, Slot = EquipSlot.LeftHand, Defense = 6, ReqStrength = 30, BaseDurability = 30, AllowedClasses = W, DropLevel = 5 });
        public static readonly ItemDefinition WardenShield = Add(new ItemDefinition { Id = 121, Name = "Pavês do Juramento", Kind = ItemKind.Shield, Slot = EquipSlot.LeftHand, Defense = 16, ReqStrength = 70, BaseDurability = 40, AllowedClasses = W, DropLevel = 25 });

        // Conjunto de Couro (todas as classes)
        public static readonly ItemDefinition LeatherHelm = Add(new ItemDefinition { Id = 100, Set = ArmorSet.Leather, Name = "Elmo de Couro", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 4, ReqStrength = 20, BaseDurability = 25, DropLevel = 1, ShopPrice = 300 });
        public static readonly ItemDefinition LeatherArmor = Add(new ItemDefinition { Id = 101, Set = ArmorSet.Leather, Name = "Armadura de Couro", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 8, ReqStrength = 20, BaseDurability = 30, DropLevel = 1, ShopPrice = 500 });
        public static readonly ItemDefinition LeatherPants = Add(new ItemDefinition { Id = 102, Set = ArmorSet.Leather, Name = "Calças de Couro", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 6, ReqStrength = 20, BaseDurability = 28, DropLevel = 1, ShopPrice = 400 });
        public static readonly ItemDefinition LeatherGloves = Add(new ItemDefinition { Id = 103, Set = ArmorSet.Leather, Name = "Luvas de Couro", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 2, ReqStrength = 18, BaseDurability = 20, DropLevel = 1, ShopPrice = 250 });
        public static readonly ItemDefinition LeatherBoots = Add(new ItemDefinition { Id = 104, Set = ArmorSet.Leather, Name = "Botas de Couro", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 3, ReqStrength = 18, BaseDurability = 22, DropLevel = 1, ShopPrice = 250 });
        // Conjunto de Escamas (Guardião, Patrulheiro)
        public static readonly ItemDefinition ScaleHelm = Add(new ItemDefinition { Id = 110, Set = ArmorSet.Scale, Name = "Elmo de Escamas", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 9, ReqStrength = 45, BaseDurability = 32, AllowedClasses = W, DropLevel = 12 });
        public static readonly ItemDefinition ScaleArmor = Add(new ItemDefinition { Id = 111, Set = ArmorSet.Scale, Name = "Cota de Escamas", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 16, ReqStrength = 50, BaseDurability = 38, AllowedClasses = W, DropLevel = 12 });
        public static readonly ItemDefinition ScalePants = Add(new ItemDefinition { Id = 112, Set = ArmorSet.Scale, Name = "Grevas de Escamas", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 12, ReqStrength = 45, BaseDurability = 34, AllowedClasses = W, DropLevel = 12 });
        public static readonly ItemDefinition ScaleGloves = Add(new ItemDefinition { Id = 113, Set = ArmorSet.Scale, Name = "Manoplas de Escamas", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 6, ReqStrength = 40, BaseDurability = 28, AllowedClasses = W, DropLevel = 12 });
        public static readonly ItemDefinition ScaleBoots = Add(new ItemDefinition { Id = 114, Set = ArmorSet.Scale, Name = "Botas de Escamas", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 7, ReqStrength = 40, BaseDurability = 30, AllowedClasses = W, DropLevel = 12 });
        // Placas Rúnicas (Guardião)
        public static readonly ItemDefinition RunePlateHelm = Add(new ItemDefinition { Id = 140, Set = ArmorSet.RunePlate, Name = "Elmo de Placas Rúnicas", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 16, ReqStrength = 85, BaseDurability = 42, AllowedClasses = W, DropLevel = 28 });
        public static readonly ItemDefinition RunePlateArmor = Add(new ItemDefinition { Id = 141, Set = ArmorSet.RunePlate, Name = "Peitoral de Placas Rúnicas", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 26, ReqStrength = 95, BaseDurability = 48, AllowedClasses = W, DropLevel = 28 });
        public static readonly ItemDefinition RunePlatePants = Add(new ItemDefinition { Id = 142, Set = ArmorSet.RunePlate, Name = "Grevas de Placas Rúnicas", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 22, ReqStrength = 90, BaseDurability = 46, AllowedClasses = W, DropLevel = 28 });
        public static readonly ItemDefinition RunePlateGloves = Add(new ItemDefinition { Id = 143, Set = ArmorSet.RunePlate, Name = "Manoplas de Placas Rúnicas", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 11, ReqStrength = 80, BaseDurability = 40, AllowedClasses = W, DropLevel = 28 });
        public static readonly ItemDefinition RunePlateBoots = Add(new ItemDefinition { Id = 144, Set = ArmorSet.RunePlate, Name = "Botas de Placas Rúnicas", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 13, ReqStrength = 80, BaseDurability = 42, AllowedClasses = W, DropLevel = 28 });
        // Placas do Cavaleiro — tier 1 (W)
        public static readonly ItemDefinition KnightPlateHelm = Add(new ItemDefinition { Id = 700, Set = ArmorSet.KnightPlate, Name = "Elmo do Cavaleiro", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 11, ReqStrength = 60, BaseDurability = 38, AllowedClasses = W, DropLevel = 15 });
        public static readonly ItemDefinition KnightPlateArmor = Add(new ItemDefinition { Id = 701, Set = ArmorSet.KnightPlate, Name = "Peitoral do Cavaleiro", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 18, ReqStrength = 70, BaseDurability = 44, AllowedClasses = W, DropLevel = 15 });
        public static readonly ItemDefinition KnightPlatePants = Add(new ItemDefinition { Id = 702, Set = ArmorSet.KnightPlate, Name = "Grevas do Cavaleiro", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 15, ReqStrength = 65, BaseDurability = 42, AllowedClasses = W, DropLevel = 15 });
        public static readonly ItemDefinition KnightPlateGloves = Add(new ItemDefinition { Id = 703, Set = ArmorSet.KnightPlate, Name = "Manoplas do Cavaleiro", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 7, ReqStrength = 55, BaseDurability = 36, AllowedClasses = W, DropLevel = 15 });
        public static readonly ItemDefinition KnightPlateBoots = Add(new ItemDefinition { Id = 704, Set = ArmorSet.KnightPlate, Name = "Botas do Cavaleiro", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 9, ReqStrength = 55, BaseDurability = 38, AllowedClasses = W, DropLevel = 15 });
        // Placas do Templário — tier 3 (W)
        public static readonly ItemDefinition TemplarPlateHelm = Add(new ItemDefinition { Id = 710, Set = ArmorSet.TemplarPlate, Name = "Elmo do Templário", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 22, ReqStrength = 125, BaseDurability = 52, AllowedClasses = W, DropLevel = 45 });
        public static readonly ItemDefinition TemplarPlateArmor = Add(new ItemDefinition { Id = 711, Set = ArmorSet.TemplarPlate, Name = "Peitoral do Templário", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 36, ReqStrength = 135, BaseDurability = 58, AllowedClasses = W, DropLevel = 45 });
        public static readonly ItemDefinition TemplarPlatePants = Add(new ItemDefinition { Id = 712, Set = ArmorSet.TemplarPlate, Name = "Grevas do Templário", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 30, ReqStrength = 130, BaseDurability = 56, AllowedClasses = W, DropLevel = 45 });
        public static readonly ItemDefinition TemplarPlateGloves = Add(new ItemDefinition { Id = 713, Set = ArmorSet.TemplarPlate, Name = "Manoplas do Templário", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 15, ReqStrength = 120, BaseDurability = 50, AllowedClasses = W, DropLevel = 45 });
        public static readonly ItemDefinition TemplarPlateBoots = Add(new ItemDefinition { Id = 714, Set = ArmorSet.TemplarPlate, Name = "Botas do Templário", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 18, ReqStrength = 120, BaseDurability = 52, AllowedClasses = W, DropLevel = 45 });
        // Placas do Soberano — tier 4 (W)
        public static readonly ItemDefinition SovereignPlateHelm = Add(new ItemDefinition { Id = 720, Set = ArmorSet.SovereignPlate, Name = "Elmo do Soberano", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 30, ReqStrength = 165, BaseDurability = 60, AllowedClasses = W, DropLevel = 65 });
        public static readonly ItemDefinition SovereignPlateArmor = Add(new ItemDefinition { Id = 721, Set = ArmorSet.SovereignPlate, Name = "Peitoral do Soberano", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 48, ReqStrength = 175, BaseDurability = 66, AllowedClasses = W, DropLevel = 65 });
        public static readonly ItemDefinition SovereignPlatePants = Add(new ItemDefinition { Id = 722, Set = ArmorSet.SovereignPlate, Name = "Grevas do Soberano", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 41, ReqStrength = 170, BaseDurability = 64, AllowedClasses = W, DropLevel = 65 });
        public static readonly ItemDefinition SovereignPlateGloves = Add(new ItemDefinition { Id = 723, Set = ArmorSet.SovereignPlate, Name = "Manoplas do Soberano", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 20, ReqStrength = 160, BaseDurability = 58, AllowedClasses = W, DropLevel = 65 });
        public static readonly ItemDefinition SovereignPlateBoots = Add(new ItemDefinition { Id = 724, Set = ArmorSet.SovereignPlate, Name = "Botas do Soberano", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 24, ReqStrength = 160, BaseDurability = 60, AllowedClasses = W, DropLevel = 65 });

        // Arma épica do Guardião: cai do Golem de Basalto e do Arauto das Cinzas; rastro e partículas próprios.
        public static readonly ItemDefinition CrimsonCleaver = Add(new ItemDefinition { Id = 40, Name = "Fendente Rubro", Kind = ItemKind.Sword, Slot = EquipSlot.RightHand, MinDamage = 52, MaxDamage = 70, ReqStrength = 120, BaseDurability = 64, AllowedClasses = W, DropLevel = 34, Tier = 2, Epic = true });

        // Material da forja de asas (cai de monstros nível 14+; o Arauto deixa 3)
        public static readonly ItemDefinition EmberFeather = Add(new ItemDefinition { Id = 1010, Name = "Pena de Brasa", Kind = ItemKind.Material, MaxStack = 50, Value = 50_000 });

        // Cerco (castle-siege.md §3.2; monsters-and-drops.md §3.1): entregue ao Capitão da Fortaleza para a inscrição da guilda
        public static readonly ItemDefinition RuneOfTheWall = Add(new ItemDefinition { Id = 1012, Name = "Runa da Muralha", Kind = ItemKind.Material, MaxStack = 50, Value = 100_000 });
        /// <summary>Pedra da Vida (castle-siege.md §3.6; items-and-forge.md): feita na Forja, vira ponto de renascer do lado no cerco.</summary>
        public static readonly ItemDefinition LifeStone = Add(new ItemDefinition { Id = 1013, Name = "Pedra da Vida", Kind = ItemKind.Material, MaxStack = 1, Value = 0, Bound = true });
        public static readonly ItemDefinition FortressInsignia = Add(new ItemDefinition { Id = 1011, Name = "Insígnia da Fortaleza", Kind = ItemKind.Material, MaxStack = 100, Value = 20_000 });

        // Materiais de crafting (Direção 2.0, design/gdd/crafting.md): caem de monstros a partir do nível indicado em DropLevel;
        // os dois refinados (lingote e tecido) só saem do crafting.
        public static readonly ItemDefinition TannedHide = Add(new ItemDefinition { Id = 1100, Name = "Couro Curtido", Kind = ItemKind.Material, MaxStack = 100, Value = 200, DropLevel = 1 });
        public static readonly ItemDefinition BlackIronOre = Add(new ItemDefinition { Id = 1101, Name = "Minério de Ferro Negro", Kind = ItemKind.Material, MaxStack = 100, Value = 250, DropLevel = 1 });
        public static readonly ItemDefinition VeilThread = Add(new ItemDefinition { Id = 1102, Name = "Fio de Véu", Kind = ItemKind.Material, MaxStack = 100, Value = 900, DropLevel = 20 });
        public static readonly ItemDefinition BurningAsh = Add(new ItemDefinition { Id = 1103, Name = "Cinza Ardente", Kind = ItemKind.Material, MaxStack = 100, Value = 2_500, DropLevel = 40 });
        public static readonly ItemDefinition ShadowEssence = Add(new ItemDefinition { Id = 1104, Name = "Essência Sombria", Kind = ItemKind.Material, MaxStack = 100, Value = 8_000, DropLevel = 70 });
        public static readonly ItemDefinition RuneSteelIngot = Add(new ItemDefinition { Id = 1110, Name = "Lingote de Aço Rúnico", Kind = ItemKind.Material, MaxStack = 100, Value = 1_500 });
        public static readonly ItemDefinition EnchantedCloth = Add(new ItemDefinition { Id = 1111, Name = "Tecido Encantado", Kind = ItemKind.Material, MaxStack = 100, Value = 2_000 });
        /// <summary>Materiais que caem de monstros (com o nível mínimo em DropLevel).</summary>
        public static readonly ItemDefinition[] CraftDrops = { TannedHide, BlackIronOre, VeilThread, BurningAsh, ShadowEssence };

        // Asas (criadas na Forja Arcana): bônus de dano e absorção; aceitam runas como os equipamentos.
        public static readonly ItemDefinition AshWings = Add(new ItemDefinition { Id = 300, Name = "Asas de Cinza", Kind = ItemKind.Wings, Slot = EquipSlot.Wings, Defense = 8, WingDamagePercent = 12, WingAbsorbPercent = 12, ReqLevel = 40, BaseDurability = 200, Tier = 1 });
        public static readonly ItemDefinition DuskWings = Add(new ItemDefinition { Id = 301, Name = "Asas do Crepúsculo", Kind = ItemKind.Wings, Slot = EquipSlot.Wings, Defense = 16, WingDamagePercent = 32, WingAbsorbPercent = 25, ReqLevel = 80, BaseDurability = 220, Tier = 2 });
        public static readonly ItemDefinition BrasalumeWings = Add(new ItemDefinition { Id = 302, Name = "Asas de Brasalume", Kind = ItemKind.Wings, Slot = EquipSlot.Wings, Defense = 28, WingDamagePercent = 39, WingAbsorbPercent = 39, ReqLevel = 150, BaseDurability = 250, Tier = 3 });
        // Asas de classe (4º nível, Forja Arcana a partir das Asas de Brasalume +9): o resultado sai conforme a classe de quem forja.
        public static readonly ItemDefinition DemonWings = Add(new ItemDefinition { Id = 303, Name = "Asas Demoníacas", Kind = ItemKind.Wings, Slot = EquipSlot.Wings, Defense = 40, WingDamagePercent = 46, WingAbsorbPercent = 42, ReqLevel = 220, BaseDurability = 280, AllowedClasses = W, Tier = 4 });

        // Montarias (loja da Mercadora Tália; tecla X monta/desmonta)
        public static readonly ItemDefinition BasaltLizard = Add(new ItemDefinition { Id = 400, Name = "Lagarto de Basalto", Kind = ItemKind.Mount, Slot = EquipSlot.Mount, MountSpeedPercent = 35, ReqLevel = 20, BaseDurability = 100, ShopPrice = 1_500_000, Value = 1_500_000, Tier = 1 });
        public static readonly ItemDefinition EmberWolf = Add(new ItemDefinition { Id = 401, Name = "Lobo de Brasas", Kind = ItemKind.Mount, Slot = EquipSlot.Mount, MountSpeedPercent = 60, ReqLevel = 50, BaseDurability = 100, ShopPrice = 6_000_000, Value = 6_000_000, Tier = 2 });

        // Mascotes (loja da Mercadora Tália; seguem o herói)
        public static readonly ItemDefinition AshImp = Add(new ItemDefinition { Id = 500, Name = "Diabrete de Cinza", Kind = ItemKind.Pet, Slot = EquipSlot.Pet, Pet = PetType.Collector, ReqLevel = 10, BaseDurability = 100, ShopPrice = 300_000, Value = 300_000, Tier = 1 });
        public static readonly ItemDefinition GuardianWisp = Add(new ItemDefinition { Id = 501, Name = "Lume Guardião", Kind = ItemKind.Pet, Slot = EquipSlot.Pet, Pet = PetType.Guardian, ReqLevel = 25, BaseDurability = 100, ShopPrice = 800_000, Value = 800_000, Tier = 2 });

        // Joias (amuleto e dois anéis): só atributos, 1×1, não se desgastam nem aceitam runas. Anéis vão no Ring1/Ring2.
        public static readonly ItemDefinition BasaltRing = Add(new ItemDefinition { Id = 600, Name = "Anel de Basalto", Kind = ItemKind.Ring, Slot = EquipSlot.Ring1, JewelResistPercent = 4, ReqLevel = 15, BaseDurability = 100, DropLevel = 12, ShopPrice = 120_000, Value = 120_000, Tier = 1 });
        public static readonly ItemDefinition HeartbeatRing = Add(new ItemDefinition { Id = 601, Name = "Anel do Pulso Vivo", Kind = ItemKind.Ring, Slot = EquipSlot.Ring1, JewelHp = 60, ReqLevel = 10, BaseDurability = 100, DropLevel = 8, ShopPrice = 90_000, Value = 90_000, Tier = 1 });
        public static readonly ItemDefinition TideRing = Add(new ItemDefinition { Id = 602, Name = "Anel da Maré Arcana", Kind = ItemKind.Ring, Slot = EquipSlot.Ring1, JewelMp = 50, ReqLevel = 10, BaseDurability = 100, DropLevel = 8, ShopPrice = 90_000, Value = 90_000, Tier = 1 });
        public static readonly ItemDefinition KeenEmberRing = Add(new ItemDefinition { Id = 603, Name = "Anel da Brasa Afiada", Kind = ItemKind.Ring, Slot = EquipSlot.Ring1, JewelDamagePercent = 5, ReqLevel = 30, BaseDurability = 100, DropLevel = 28, Value = 400_000, Tier = 2 });
        public static readonly ItemDefinition LumeAmulet = Add(new ItemDefinition { Id = 604, Name = "Amuleto do Lume", Kind = ItemKind.Amulet, Slot = EquipSlot.Amulet, JewelHp = 120, JewelResistPercent = 3, ReqLevel = 20, BaseDurability = 100, DropLevel = 18, ShopPrice = 350_000, Value = 350_000, Tier = 1 });
        public static readonly ItemDefinition RunicAshAmulet = Add(new ItemDefinition { Id = 605, Name = "Amuleto da Cinza Rúnica", Kind = ItemKind.Amulet, Slot = EquipSlot.Amulet, JewelMp = 80, JewelDamagePercent = 6, ReqLevel = 40, BaseDurability = 100, DropLevel = 36, Value = 900_000, Tier = 2 });

        // ---------------------------------------------------------------- Escarpa da Geada Rubra (nível 80+)
        // Arma de nível alto do Guardião: cai dos monstros da Escarpa; o Colosso da Fenda sempre deixa uma.
        public static readonly ItemDefinition CrimsonFrostGreatsword = Add(new ItemDefinition { Id = 70, Name = "Montante da Geada Rubra", Kind = ItemKind.Sword, Slot = EquipSlot.RightHand, MinDamage = 64, MaxDamage = 86, ReqStrength = 150, BaseDurability = 70, AllowedClasses = W, DropLevel = 78, Tier = 3 });

        // ---------------------------------------------------------------- Armas do roteiro 120–400 (design/gdd/items-high-tier.md)
        // Uma do Guardião em cada faixa, escaladas das armas da Geada Rubra (tier 3) por HighTierWeapon. Os chefes da faixa
        // sempre deixam uma da sua faixa; os monstros comuns as soltam pela regra geral (nível de drop ≤ nível + 5).
        public static readonly ItemDefinition OssuaryGreatsword = HighTierWeapon(CrimsonFrostGreatsword, 77, "Montante do Ossário", 4);

        public static readonly ItemDefinition CrimsonSaltBlade = HighTierWeapon(CrimsonFrostGreatsword, 84, "Espadão do Sal Rubro", 5);

        // Pântano Lúgubre (tier 6, nível 260): a faixa que faltava entre as Dunas (210) e a Cidadela (310); decisão de 2026-12-02
        public static readonly ItemDefinition MireGreatsword = HighTierWeapon(CrimsonFrostGreatsword, 98, "Montante do Lodo Lúgubre", 6);

        public static readonly ItemDefinition RuptureGreatsword = HighTierWeapon(CrimsonFrostGreatsword, 91, "Montante da Ruptura", 7);

        // Escudos do roteiro (Guardião): defesa e FOR na mesma faixa das armas (items-high-tier.md §3.2)
        public static readonly ItemDefinition OssuaryPavise = Add(new ItemDefinition { Id = 122, Name = "Pavês de Ossos", Kind = ItemKind.Shield, Slot = EquipSlot.LeftHand, Defense = 32, ReqStrength = 200, BaseDurability = 52, AllowedClasses = W, DropLevel = 140, Tier = 4 });
        public static readonly ItemDefinition CrimsonSaltShield = Add(new ItemDefinition { Id = 123, Name = "Escudo do Sal Rubro", Kind = ItemKind.Shield, Slot = EquipSlot.LeftHand, Defense = 44, ReqStrength = 290, BaseDurability = 58, AllowedClasses = W, DropLevel = 210, Tier = 5 });
        public static readonly ItemDefinition GloomMarshShield = Add(new ItemDefinition { Id = 125, Name = "Escudo do Pântano Lúgubre", Kind = ItemKind.Shield, Slot = EquipSlot.LeftHand, Defense = 52, ReqStrength = 345, BaseDurability = 61, AllowedClasses = W, DropLevel = 260, Tier = 6 });
        public static readonly ItemDefinition BrokenBulwark = Add(new ItemDefinition { Id = 124, Name = "Baluarte Partido", Kind = ItemKind.Shield, Slot = EquipSlot.LeftHand, Defense = 60, ReqStrength = 400, BaseDurability = 64, AllowedClasses = W, DropLevel = 310, Tier = 7 });

        // Joias do roteiro: anel das Catacumbas e do Pico, amuleto das Dunas e do Pântano Lúgubre, anel só do Rei Partido.
        public static readonly ItemDefinition OssuaryRing = Add(new ItemDefinition { Id = 608, Name = "Anel do Ossário", Kind = ItemKind.Ring, Slot = EquipSlot.Ring1, JewelHp = 220, JewelResistPercent = 9, ReqLevel = 130, BaseDurability = 100, DropLevel = 150, Value = 4_000_000, Tier = 4 });
        public static readonly ItemDefinition SaltMirageAmulet = Add(new ItemDefinition { Id = 609, Name = "Amuleto da Miragem de Sal", Kind = ItemKind.Amulet, Slot = EquipSlot.Amulet, JewelHp = 300, JewelMp = 120, JewelDamagePercent = 12, ReqLevel = 210, BaseDurability = 100, DropLevel = 230, Value = 9_000_000, Tier = 5 });
        public static readonly ItemDefinition BrokenKingSeal = Add(new ItemDefinition { Id = 610, Name = "Selo do Rei Partido", Kind = ItemKind.Ring, Slot = EquipSlot.Ring1, JewelHp = 400, JewelResistPercent = 12, JewelDamagePercent = 8, ReqLevel = 300, BaseDurability = 100, DropLevel = 999, Value = 20_000_000, Tier = 7 });

        // Armaduras do roteiro (items-high-tier.md §3.5): o conjunto mais alto de cada classe (nível 65) de novo em cada faixa, com
        // defesa, requisitos e durabilidade escalados como as armas, o mesmo bônus de conjunto e a tinta da faixa no cliente.
        // Fica até a arte nova (conjuntos próprios do 120+ feitos no Blender). Ids 3000 + 100 × tier + 10 × classe + peça.
        /// <summary>Conjunto mais alto (nível 65) da classe (só o Guardião desde 2026-12-10), na ordem do id das armaduras do roteiro.</summary>
        public static readonly ArmorSet[] ClassTopSets =
        {
            ArmorSet.SovereignPlate,
        };
        private const int TopSetDropLevel = 65;
        /// <summary>Peças das armaduras do roteiro (tier 4 a 7), na ordem de criação.</summary>
        public static readonly IReadOnlyList<ItemDefinition> HighTierArmor = BuildHighTierArmor();

        /// <summary>Nome da faixa usado nas peças: "Peitoral do Soberano do Ossário".</summary>
        public static string BandName(int tier) => tier switch { 4 => "do Ossário", 5 => "do Sal Rubro", 6 => "do Pântano", 7 => "da Cidadela", _ => "" };

        private static List<ItemDefinition> BuildHighTierArmor()
        {
            var list = new List<ItemDefinition>();
            for (int tier = 4; tier <= 7; tier++)
            {
                int dl = HighTierDropLevel(tier), num = dl + 40, den = TopSetDropLevel + 40, steps = tier - 3;
                int Sc(int v) => v * num / den;
                for (int ci = 0; ci < ClassTopSets.Length; ci++)
                {
                    var pieces = _all.Where(d => d.Set == ClassTopSets[ci] && d.Tier == 0 && d.DropLevel == TopSetDropLevel).OrderBy(d => d.Id).ToList();
                    foreach (var b in pieces)
                        list.Add(Add(new ItemDefinition
                        {
                            Id = 3000 + 100 * tier + 10 * ci + b.Id % 10, Name = $"{b.Name} {BandName(tier)}", Kind = b.Kind, Slot = b.Slot,
                            Set = b.Set, AllowedClasses = b.AllowedClasses, Defense = Sc(b.Defense),
                            ReqStrength = Sc(b.ReqStrength), ReqAgility = Sc(b.ReqAgility), ReqEnergy = Sc(b.ReqEnergy),
                            BaseDurability = b.BaseDurability + 6 * steps, Value = b.Value, DropLevel = dl, Tier = tier,
                        }));
                }
            }
            return list;
        }

        /// <summary>Peça do conjunto de nível 65 de onde saiu uma peça das armaduras do roteiro (o cliente usa o modelo dela).</summary>
        public static ItemDefinition? HighTierArmorBase(ItemDefinition d)
        {
            if (d.Id < 3400 || d.Id >= 3800) return null;
            int ci = d.Id % 100 / 10;
            if (ci >= ClassTopSets.Length) return null;
            return _all.FirstOrDefault(b => b.Set == ClassTopSets[ci] && b.Tier == 0 && b.DropLevel == TopSetDropLevel && b.Id % 10 == d.Id % 10);
        }

        /// <summary>Nível de drop de cada faixa de armas do roteiro (tier 4 = Catacumbas e Pico, 5 = Dunas, 6 = Pântano Lúgubre, 7 = Cidadela).</summary>
        public static int HighTierDropLevel(int tier) => tier switch { 4 => 140, 5 => 210, 6 => 260, 7 => 310, _ => 0 };

        /// <summary>
        /// Arma do roteiro escalada de uma arma da Geada Rubra (tier 3, nível de drop 78): dano e requisitos × (nível de drop + 40) /
        /// (78 + 40), poder mágico +12 por faixa (+8 na espada do Lâmina, que é meio mágica), durabilidade +6 por faixa. Mesmo tipo,
        /// classe e skill. Ex.: Montante do Ossário (tier 4, nível 140) = 64–86 × 180/118 = 97–131, FOR 150 → 228.
        /// </summary>
        private static ItemDefinition HighTierWeapon(ItemDefinition t3, int id, string name, int tier)
        {
            int dl = HighTierDropLevel(tier), num = dl + 40, den = t3.DropLevel + 40, steps = tier - t3.Tier;
            int Sc(int v) => v * num / den;
            int mp = t3.MagicPowerPercent == 0 ? 0 : t3.MagicPowerPercent + (t3.MagicPowerPercent >= 50 ? 12 : 8) * steps;
            return Add(new ItemDefinition
            {
                Id = id, Name = name, Kind = t3.Kind, Slot = t3.Slot, AllowedClasses = t3.AllowedClasses,
                MinDamage = Sc(t3.MinDamage), MaxDamage = Sc(t3.MaxDamage), MagicPowerPercent = mp,
                ReqStrength = Sc(t3.ReqStrength), ReqAgility = Sc(t3.ReqAgility), ReqEnergy = Sc(t3.ReqEnergy),
                BaseDurability = t3.BaseDurability + 6 * steps, DropLevel = dl, Tier = tier,
            });
        }
        // Poções fortes (caem de monstros nível 70+; a Tália também vende)
        public static readonly ItemDefinition SupremeHealthPotion = Add(new ItemDefinition { Id = 2003, Name = "Poção Rubra Suprema", Kind = ItemKind.Potion, Potion = PotionType.Health, PotionTier = 3, PotionAmount = 700, MaxStack = 50, ShopPrice = 1_500, DropLevel = 70, Value = 300 });
        public static readonly ItemDefinition GreaterManaPotion = Add(new ItemDefinition { Id = 2004, Name = "Poção Cerúlea Maior", Kind = ItemKind.Potion, Potion = PotionType.Mana, PotionTier = 2, PotionAmount = 220, MaxStack = 50, ShopPrice = 400, DropLevel = 40, Value = 90 });
        // Joias da Escarpa
        public static readonly ItemDefinition CrimsonRimeRing = Add(new ItemDefinition { Id = 606, Name = "Anel da Geada Rubra", Kind = ItemKind.Ring, Slot = EquipSlot.Ring1, JewelHp = 150, JewelResistPercent = 7, ReqLevel = 80, BaseDurability = 100, DropLevel = 80, Value = 2_000_000, Tier = 3 });
        public static readonly ItemDefinition ColossusHeartAmulet = Add(new ItemDefinition { Id = 607, Name = "Amuleto do Coração do Colosso", Kind = ItemKind.Amulet, Slot = EquipSlot.Amulet, JewelHp = 220, JewelDamagePercent = 10, ReqLevel = 100, BaseDurability = 100, DropLevel = 999, Value = 6_000_000, Tier = 3 });

        /// <summary>
        /// Depois de todos os itens: cada arma/escudo ganha a skill do seu tipo (vale quando o item tem a opção Skill) e cada
        /// skill aprendida por item ganha o seu orbe/pergaminho (id 3000 + skill), com os requisitos, o nível de drop e o
        /// preço da skill equivalente do MU. Os baratos (drop até nível 20) a Mercadora Tália vende.
        /// </summary>
        static ItemDatabase()
        {
            foreach (var d in _all.ToArray())
                if (d.WeaponSkill == 0 && (d.IsWeapon || d.Kind == ItemKind.Shield)) d.WeaponSkill = Kezor.Core.Combat.SkillCatalog.WeaponSkillOf(d.Kind);
            foreach (var s in Kezor.Core.Combat.SkillCatalog.All)
            {
                if (s.Source != Kezor.Core.Combat.SkillSource.Book) continue;
                Add(new ItemDefinition
                {
                    Id = Kezor.Core.Combat.SkillCatalog.BookIdBase + s.Id, Name = Kezor.Core.Combat.SkillCatalog.BookName(s), Kind = ItemKind.SkillBook,
                    TeachesSkill = s.Id, AllowedClasses = s.Classes, ReqLevel = s.ReqLevel > 1 ? s.ReqLevel : 0,
                    ReqStrength = s.ReqStrength, ReqAgility = s.ReqAgility, ReqEnergy = s.ReqEnergy,
                    DropLevel = s.BookDropLevel > 0 ? s.BookDropLevel : 999, Value = Math.Max(1, s.BookPrice),
                    ShopPrice = s.BookDropLevel > 0 && s.BookDropLevel <= Kezor.Core.Combat.SkillCatalog.ShopDropLevel ? s.BookPrice : 0,
                });
            }
        }

        /// <summary>
        /// Preço da arma de nível de drop 15 de cada classe na Mercadora (design/balance/primeira-hora.md, Segunda fase): do 20 ao 45
        /// a arma da classe quase nunca cai. As de nível 30 em diante continuam só no drop.
        /// </summary>
        public const int WeaponShopPriceDl15 = 6_000;

        private static ItemDefinition Add(ItemDefinition d) { _byId[d.Id] = d; _all.Add(d); return d; }
        public static ItemDefinition? Get(int id) => _byId.TryGetValue(id, out var d) ? d : null;
    }
}
