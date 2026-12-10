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

        private const ClassMask W = ClassMask.Warden, A = ClassMask.Arcanist, R = ClassMask.Ranger;
        private const ClassMask L = ClassMask.Bladeweaver, C = ClassMask.Commander, I = ClassMask.Invoker, P = ClassMask.EmberFist;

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
        // Armas — Arcanista
        public static readonly ItemDefinition ApprenticeStaff = Add(new ItemDefinition { Id = 10, Name = "Cajado do Aprendiz", Kind = ItemKind.Staff, Slot = EquipSlot.RightHand, MinDamage = 3, MaxDamage = 6, MagicPowerPercent = 8, ReqStrength = 12, ReqEnergy = 20, BaseDurability = 20, AllowedClasses = A, DropLevel = 1, ShopPrice = 800 });
        public static readonly ItemDefinition AmberWand = Add(new ItemDefinition { Id = 12, Name = "Varinha de Âmbar", Kind = ItemKind.Staff, Slot = EquipSlot.RightHand, MinDamage = 6, MaxDamage = 10, MagicPowerPercent = 18, ReqStrength = 15, ReqEnergy = 50, BaseDurability = 28, AllowedClasses = A, DropLevel = 15, ShopPrice = WeaponShopPriceDl15 });
        public static readonly ItemDefinition OracleStaff = Add(new ItemDefinition { Id = 11, Name = "Cajado do Oráculo", Kind = ItemKind.Staff, Slot = EquipSlot.RightHand, MinDamage = 10, MaxDamage = 16, MagicPowerPercent = 30, ReqStrength = 20, ReqEnergy = 80, BaseDurability = 36, AllowedClasses = A, DropLevel = 30 });
        // Armas — Patrulheiro
        public static readonly ItemDefinition HuntingBow = Add(new ItemDefinition { Id = 20, Name = "Arco de Caça", Kind = ItemKind.Bow, Slot = EquipSlot.RightHand, MinDamage = 5, MaxDamage = 10, ReqAgility = 22, BaseDurability = 20, AllowedClasses = R, DropLevel = 1, ShopPrice = 800 });
        public static readonly ItemDefinition CompositeBow = Add(new ItemDefinition { Id = 21, Name = "Arco Composto", Kind = ItemKind.Bow, Slot = EquipSlot.RightHand, MinDamage = 12, MaxDamage = 19, ReqAgility = 55, BaseDurability = 30, AllowedClasses = R, DropLevel = 15, ShopPrice = WeaponShopPriceDl15 });
        public static readonly ItemDefinition NorthwindBow = Add(new ItemDefinition { Id = 22, Name = "Arco do Vento Norte", Kind = ItemKind.Bow, Slot = EquipSlot.RightHand, MinDamage = 24, MaxDamage = 35, ReqAgility = 95, BaseDurability = 38, AllowedClasses = R, DropLevel = 30 });
        // Arma especial (Forja)
        public static readonly ItemDefinition VortexBlade = Add(new ItemDefinition { Id = 30, Name = "Lâmina do Vórtice", Kind = ItemKind.Sword, WeaponSkill = 54, Slot = EquipSlot.RightHand, MinDamage = 45, MaxDamage = 62, ReqStrength = 110, BaseDurability = 60, AllowedClasses = ClassMask.All });

        // Escudos
        public static readonly ItemDefinition BronzeShield = Add(new ItemDefinition { Id = 120, Name = "Escudo de Bronze", Kind = ItemKind.Shield, Slot = EquipSlot.LeftHand, Defense = 6, ReqStrength = 30, BaseDurability = 30, AllowedClasses = W | A, DropLevel = 5 });
        public static readonly ItemDefinition WardenShield = Add(new ItemDefinition { Id = 121, Name = "Pavês do Juramento", Kind = ItemKind.Shield, Slot = EquipSlot.LeftHand, Defense = 16, ReqStrength = 70, BaseDurability = 40, AllowedClasses = W, DropLevel = 25 });

        // Conjunto de Couro (todas as classes)
        public static readonly ItemDefinition LeatherHelm = Add(new ItemDefinition { Id = 100, Set = ArmorSet.Leather, Name = "Elmo de Couro", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 4, ReqStrength = 20, BaseDurability = 25, DropLevel = 1, ShopPrice = 300 });
        public static readonly ItemDefinition LeatherArmor = Add(new ItemDefinition { Id = 101, Set = ArmorSet.Leather, Name = "Armadura de Couro", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 8, ReqStrength = 20, BaseDurability = 30, DropLevel = 1, ShopPrice = 500 });
        public static readonly ItemDefinition LeatherPants = Add(new ItemDefinition { Id = 102, Set = ArmorSet.Leather, Name = "Calças de Couro", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 6, ReqStrength = 20, BaseDurability = 28, DropLevel = 1, ShopPrice = 400 });
        public static readonly ItemDefinition LeatherGloves = Add(new ItemDefinition { Id = 103, Set = ArmorSet.Leather, Name = "Luvas de Couro", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 2, ReqStrength = 18, BaseDurability = 20, DropLevel = 1, ShopPrice = 250 });
        public static readonly ItemDefinition LeatherBoots = Add(new ItemDefinition { Id = 104, Set = ArmorSet.Leather, Name = "Botas de Couro", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 3, ReqStrength = 18, BaseDurability = 22, DropLevel = 1, ShopPrice = 250 });
        // Conjunto de Escamas (Guardião, Patrulheiro)
        public static readonly ItemDefinition ScaleHelm = Add(new ItemDefinition { Id = 110, Set = ArmorSet.Scale, Name = "Elmo de Escamas", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 9, ReqStrength = 45, BaseDurability = 32, AllowedClasses = W | R, DropLevel = 12 });
        public static readonly ItemDefinition ScaleArmor = Add(new ItemDefinition { Id = 111, Set = ArmorSet.Scale, Name = "Cota de Escamas", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 16, ReqStrength = 50, BaseDurability = 38, AllowedClasses = W | R, DropLevel = 12 });
        public static readonly ItemDefinition ScalePants = Add(new ItemDefinition { Id = 112, Set = ArmorSet.Scale, Name = "Grevas de Escamas", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 12, ReqStrength = 45, BaseDurability = 34, AllowedClasses = W | R, DropLevel = 12 });
        public static readonly ItemDefinition ScaleGloves = Add(new ItemDefinition { Id = 113, Set = ArmorSet.Scale, Name = "Manoplas de Escamas", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 6, ReqStrength = 40, BaseDurability = 28, AllowedClasses = W | R, DropLevel = 12 });
        public static readonly ItemDefinition ScaleBoots = Add(new ItemDefinition { Id = 114, Set = ArmorSet.Scale, Name = "Botas de Escamas", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 7, ReqStrength = 40, BaseDurability = 30, AllowedClasses = W | R, DropLevel = 12 });
        // Conjunto do Véu (Arcanista)
        public static readonly ItemDefinition VeilHood = Add(new ItemDefinition { Id = 130, Set = ArmorSet.Veil, Name = "Capuz do Véu", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 6, ReqStrength = 18, ReqEnergy = 45, BaseDurability = 28, AllowedClasses = A, DropLevel = 10 });
        public static readonly ItemDefinition VeilRobe = Add(new ItemDefinition { Id = 131, Set = ArmorSet.Veil, Name = "Túnica do Véu", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 11, ReqStrength = 20, ReqEnergy = 50, BaseDurability = 34, AllowedClasses = A, DropLevel = 10 });
        public static readonly ItemDefinition VeilPants = Add(new ItemDefinition { Id = 132, Set = ArmorSet.Veil, Name = "Calças do Véu", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 8, ReqStrength = 18, ReqEnergy = 45, BaseDurability = 30, AllowedClasses = A, DropLevel = 10 });
        public static readonly ItemDefinition VeilGloves = Add(new ItemDefinition { Id = 133, Set = ArmorSet.Veil, Name = "Luvas do Véu", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 4, ReqStrength = 16, ReqEnergy = 40, BaseDurability = 24, AllowedClasses = A, DropLevel = 10 });
        public static readonly ItemDefinition VeilBoots = Add(new ItemDefinition { Id = 134, Set = ArmorSet.Veil, Name = "Sandálias do Véu", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 5, ReqStrength = 18, ReqEnergy = 40, BaseDurability = 26, AllowedClasses = A, DropLevel = 10 });
        // Placas Rúnicas (Guardião)
        public static readonly ItemDefinition RunePlateHelm = Add(new ItemDefinition { Id = 140, Set = ArmorSet.RunePlate, Name = "Elmo de Placas Rúnicas", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 16, ReqStrength = 85, BaseDurability = 42, AllowedClasses = W, DropLevel = 28 });
        public static readonly ItemDefinition RunePlateArmor = Add(new ItemDefinition { Id = 141, Set = ArmorSet.RunePlate, Name = "Peitoral de Placas Rúnicas", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 26, ReqStrength = 95, BaseDurability = 48, AllowedClasses = W, DropLevel = 28 });
        public static readonly ItemDefinition RunePlatePants = Add(new ItemDefinition { Id = 142, Set = ArmorSet.RunePlate, Name = "Grevas de Placas Rúnicas", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 22, ReqStrength = 90, BaseDurability = 46, AllowedClasses = W, DropLevel = 28 });
        public static readonly ItemDefinition RunePlateGloves = Add(new ItemDefinition { Id = 143, Set = ArmorSet.RunePlate, Name = "Manoplas de Placas Rúnicas", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 11, ReqStrength = 80, BaseDurability = 40, AllowedClasses = W, DropLevel = 28 });
        public static readonly ItemDefinition RunePlateBoots = Add(new ItemDefinition { Id = 144, Set = ArmorSet.RunePlate, Name = "Botas de Placas Rúnicas", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 13, ReqStrength = 80, BaseDurability = 42, AllowedClasses = W, DropLevel = 28 });
        // <kz-class-sets>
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
        // Túnica do Aprendiz — tier 1 (A)
        public static readonly ItemDefinition ApprenticeRobeHelm = Add(new ItemDefinition { Id = 730, Set = ArmorSet.ApprenticeRobe, Name = "Capuz do Aprendiz", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 5, ReqStrength = 18, ReqEnergy = 45, BaseDurability = 32, AllowedClasses = A, DropLevel = 15 });
        public static readonly ItemDefinition ApprenticeRobeArmor = Add(new ItemDefinition { Id = 731, Set = ArmorSet.ApprenticeRobe, Name = "Túnica do Aprendiz", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 9, ReqStrength = 21, ReqEnergy = 52, BaseDurability = 38, AllowedClasses = A, DropLevel = 15 });
        public static readonly ItemDefinition ApprenticeRobePants = Add(new ItemDefinition { Id = 732, Set = ArmorSet.ApprenticeRobe, Name = "Calças do Aprendiz", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 7, ReqStrength = 20, ReqEnergy = 49, BaseDurability = 36, AllowedClasses = A, DropLevel = 15 });
        public static readonly ItemDefinition ApprenticeRobeGloves = Add(new ItemDefinition { Id = 733, Set = ArmorSet.ApprenticeRobe, Name = "Mangas do Aprendiz", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 4, ReqStrength = 16, ReqEnergy = 41, BaseDurability = 30, AllowedClasses = A, DropLevel = 15 });
        public static readonly ItemDefinition ApprenticeRobeBoots = Add(new ItemDefinition { Id = 734, Set = ArmorSet.ApprenticeRobe, Name = "Botas do Aprendiz", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 4, ReqStrength = 16, ReqEnergy = 41, BaseDurability = 32, AllowedClasses = A, DropLevel = 15 });
        // Vestes do Sábio — tier 3 (A)
        public static readonly ItemDefinition SageRobeHelm = Add(new ItemDefinition { Id = 740, Set = ArmorSet.SageRobe, Name = "Chapéu do Sábio", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 11, ReqStrength = 38, ReqEnergy = 94, BaseDurability = 46, AllowedClasses = A, DropLevel = 45 });
        public static readonly ItemDefinition SageRobeArmor = Add(new ItemDefinition { Id = 741, Set = ArmorSet.SageRobe, Name = "Vestes do Sábio", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 18, ReqStrength = 40, ReqEnergy = 101, BaseDurability = 52, AllowedClasses = A, DropLevel = 45 });
        public static readonly ItemDefinition SageRobePants = Add(new ItemDefinition { Id = 742, Set = ArmorSet.SageRobe, Name = "Saia do Sábio", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 15, ReqStrength = 39, ReqEnergy = 98, BaseDurability = 50, AllowedClasses = A, DropLevel = 45 });
        public static readonly ItemDefinition SageRobeGloves = Add(new ItemDefinition { Id = 743, Set = ArmorSet.SageRobe, Name = "Mangas do Sábio", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 8, ReqStrength = 36, ReqEnergy = 90, BaseDurability = 44, AllowedClasses = A, DropLevel = 45 });
        public static readonly ItemDefinition SageRobeBoots = Add(new ItemDefinition { Id = 744, Set = ArmorSet.SageRobe, Name = "Botas do Sábio", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 9, ReqStrength = 36, ReqEnergy = 90, BaseDurability = 46, AllowedClasses = A, DropLevel = 45 });
        // Vestes do Arquimago — tier 4 (A)
        public static readonly ItemDefinition ArchmageRobeHelm = Add(new ItemDefinition { Id = 750, Set = ArmorSet.ArchmageRobe, Name = "Elmo do Arquimago", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 15, ReqStrength = 50, ReqEnergy = 124, BaseDurability = 54, AllowedClasses = A, DropLevel = 65 });
        public static readonly ItemDefinition ArchmageRobeArmor = Add(new ItemDefinition { Id = 751, Set = ArmorSet.ArchmageRobe, Name = "Vestes do Arquimago", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 24, ReqStrength = 52, ReqEnergy = 131, BaseDurability = 60, AllowedClasses = A, DropLevel = 65 });
        public static readonly ItemDefinition ArchmageRobePants = Add(new ItemDefinition { Id = 752, Set = ArmorSet.ArchmageRobe, Name = "Calças do Arquimago", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 20, ReqStrength = 51, ReqEnergy = 128, BaseDurability = 58, AllowedClasses = A, DropLevel = 65 });
        public static readonly ItemDefinition ArchmageRobeGloves = Add(new ItemDefinition { Id = 753, Set = ArmorSet.ArchmageRobe, Name = "Braçadeiras do Arquimago", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 10, ReqStrength = 48, ReqEnergy = 120, BaseDurability = 52, AllowedClasses = A, DropLevel = 65 });
        public static readonly ItemDefinition ArchmageRobeBoots = Add(new ItemDefinition { Id = 754, Set = ArmorSet.ArchmageRobe, Name = "Botas do Arquimago", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 12, ReqStrength = 48, ReqEnergy = 120, BaseDurability = 54, AllowedClasses = A, DropLevel = 65 });
        // Trajes do Arqueiro — tier 1 (R)
        public static readonly ItemDefinition ArcherGarbHelm = Add(new ItemDefinition { Id = 760, Set = ArmorSet.ArcherGarb, Name = "Capuz do Arqueiro", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 8, ReqStrength = 18, ReqAgility = 45, BaseDurability = 32, AllowedClasses = R, DropLevel = 15 });
        public static readonly ItemDefinition ArcherGarbArmor = Add(new ItemDefinition { Id = 761, Set = ArmorSet.ArcherGarb, Name = "Gibão do Arqueiro", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 12, ReqStrength = 21, ReqAgility = 52, BaseDurability = 38, AllowedClasses = R, DropLevel = 15 });
        public static readonly ItemDefinition ArcherGarbPants = Add(new ItemDefinition { Id = 762, Set = ArmorSet.ArcherGarb, Name = "Calças do Arqueiro", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 10, ReqStrength = 20, ReqAgility = 49, BaseDurability = 36, AllowedClasses = R, DropLevel = 15 });
        public static readonly ItemDefinition ArcherGarbGloves = Add(new ItemDefinition { Id = 763, Set = ArmorSet.ArcherGarb, Name = "Luvas do Arqueiro", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 5, ReqStrength = 16, ReqAgility = 41, BaseDurability = 30, AllowedClasses = R, DropLevel = 15 });
        public static readonly ItemDefinition ArcherGarbBoots = Add(new ItemDefinition { Id = 764, Set = ArmorSet.ArcherGarb, Name = "Botas do Arqueiro", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 6, ReqStrength = 16, ReqAgility = 41, BaseDurability = 32, AllowedClasses = R, DropLevel = 15 });
        // Couraça do Batedor — tier 3 (R)
        public static readonly ItemDefinition ScoutLeatherHelm = Add(new ItemDefinition { Id = 770, Set = ArmorSet.ScoutLeather, Name = "Elmo do Batedor", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 15, ReqStrength = 38, ReqAgility = 94, BaseDurability = 46, AllowedClasses = R, DropLevel = 45 });
        public static readonly ItemDefinition ScoutLeatherArmor = Add(new ItemDefinition { Id = 771, Set = ArmorSet.ScoutLeather, Name = "Couraça do Batedor", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 25, ReqStrength = 40, ReqAgility = 101, BaseDurability = 52, AllowedClasses = R, DropLevel = 45 });
        public static readonly ItemDefinition ScoutLeatherPants = Add(new ItemDefinition { Id = 772, Set = ArmorSet.ScoutLeather, Name = "Calças do Batedor", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 21, ReqStrength = 39, ReqAgility = 98, BaseDurability = 50, AllowedClasses = R, DropLevel = 45 });
        public static readonly ItemDefinition ScoutLeatherGloves = Add(new ItemDefinition { Id = 773, Set = ArmorSet.ScoutLeather, Name = "Luvas do Batedor", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 11, ReqStrength = 36, ReqAgility = 90, BaseDurability = 44, AllowedClasses = R, DropLevel = 45 });
        public static readonly ItemDefinition ScoutLeatherBoots = Add(new ItemDefinition { Id = 774, Set = ArmorSet.ScoutLeather, Name = "Botas do Batedor", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 13, ReqStrength = 36, ReqAgility = 90, BaseDurability = 46, AllowedClasses = R, DropLevel = 45 });
        // Couraça da Sentinela Rubra — tier 4 (R)
        public static readonly ItemDefinition SentinelLeatherHelm = Add(new ItemDefinition { Id = 780, Set = ArmorSet.SentinelLeather, Name = "Elmo da Sentinela", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 21, ReqStrength = 50, ReqAgility = 124, BaseDurability = 54, AllowedClasses = R, DropLevel = 65 });
        public static readonly ItemDefinition SentinelLeatherArmor = Add(new ItemDefinition { Id = 781, Set = ArmorSet.SentinelLeather, Name = "Couraça da Sentinela", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 34, ReqStrength = 52, ReqAgility = 131, BaseDurability = 60, AllowedClasses = R, DropLevel = 65 });
        public static readonly ItemDefinition SentinelLeatherPants = Add(new ItemDefinition { Id = 782, Set = ArmorSet.SentinelLeather, Name = "Grevas da Sentinela", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 28, ReqStrength = 51, ReqAgility = 128, BaseDurability = 58, AllowedClasses = R, DropLevel = 65 });
        public static readonly ItemDefinition SentinelLeatherGloves = Add(new ItemDefinition { Id = 783, Set = ArmorSet.SentinelLeather, Name = "Luvas da Sentinela", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 14, ReqStrength = 48, ReqAgility = 120, BaseDurability = 52, AllowedClasses = R, DropLevel = 65 });
        public static readonly ItemDefinition SentinelLeatherBoots = Add(new ItemDefinition { Id = 784, Set = ArmorSet.SentinelLeather, Name = "Botas da Sentinela", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 17, ReqStrength = 48, ReqAgility = 120, BaseDurability = 54, AllowedClasses = R, DropLevel = 65 });
        // Couraça do Esgrimista — tier 1 (L)
        public static readonly ItemDefinition FencerGarbHelm = Add(new ItemDefinition { Id = 790, Set = ArmorSet.FencerGarb, Name = "Elmo do Esgrimista", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 9, ReqStrength = 60, BaseDurability = 38, AllowedClasses = L, DropLevel = 15 });
        public static readonly ItemDefinition FencerGarbArmor = Add(new ItemDefinition { Id = 791, Set = ArmorSet.FencerGarb, Name = "Couraça do Esgrimista", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 14, ReqStrength = 70, BaseDurability = 44, AllowedClasses = L, DropLevel = 15 });
        public static readonly ItemDefinition FencerGarbPants = Add(new ItemDefinition { Id = 792, Set = ArmorSet.FencerGarb, Name = "Calças do Esgrimista", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 12, ReqStrength = 65, BaseDurability = 42, AllowedClasses = L, DropLevel = 15 });
        public static readonly ItemDefinition FencerGarbGloves = Add(new ItemDefinition { Id = 793, Set = ArmorSet.FencerGarb, Name = "Luvas do Esgrimista", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 6, ReqStrength = 55, BaseDurability = 36, AllowedClasses = L, DropLevel = 15 });
        public static readonly ItemDefinition FencerGarbBoots = Add(new ItemDefinition { Id = 794, Set = ArmorSet.FencerGarb, Name = "Botas do Esgrimista", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 7, ReqStrength = 55, BaseDurability = 38, AllowedClasses = L, DropLevel = 15 });
        // Placas do Duelista — tier 3 (L)
        public static readonly ItemDefinition DuelistPlateHelm = Add(new ItemDefinition { Id = 800, Set = ArmorSet.DuelistPlate, Name = "Elmo do Duelista", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 18, ReqStrength = 125, BaseDurability = 52, AllowedClasses = L, DropLevel = 45 });
        public static readonly ItemDefinition DuelistPlateArmor = Add(new ItemDefinition { Id = 801, Set = ArmorSet.DuelistPlate, Name = "Placas do Duelista", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 29, ReqStrength = 135, BaseDurability = 58, AllowedClasses = L, DropLevel = 45 });
        public static readonly ItemDefinition DuelistPlatePants = Add(new ItemDefinition { Id = 802, Set = ArmorSet.DuelistPlate, Name = "Grevas do Duelista", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 24, ReqStrength = 130, BaseDurability = 56, AllowedClasses = L, DropLevel = 45 });
        public static readonly ItemDefinition DuelistPlateGloves = Add(new ItemDefinition { Id = 803, Set = ArmorSet.DuelistPlate, Name = "Braçadeiras do Duelista", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 12, ReqStrength = 120, BaseDurability = 50, AllowedClasses = L, DropLevel = 45 });
        public static readonly ItemDefinition DuelistPlateBoots = Add(new ItemDefinition { Id = 804, Set = ArmorSet.DuelistPlate, Name = "Botas do Duelista", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 14, ReqStrength = 120, BaseDurability = 52, AllowedClasses = L, DropLevel = 45 });
        // Placas do Cervo de Prata — tier 4 (L)
        public static readonly ItemDefinition SilverStagPlateHelm = Add(new ItemDefinition { Id = 810, Set = ArmorSet.SilverStagPlate, Name = "Elmo do Cervo de Prata", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 24, ReqStrength = 165, BaseDurability = 60, AllowedClasses = L, DropLevel = 65 });
        public static readonly ItemDefinition SilverStagPlateArmor = Add(new ItemDefinition { Id = 811, Set = ArmorSet.SilverStagPlate, Name = "Placas do Cervo de Prata", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 38, ReqStrength = 175, BaseDurability = 66, AllowedClasses = L, DropLevel = 65 });
        public static readonly ItemDefinition SilverStagPlatePants = Add(new ItemDefinition { Id = 812, Set = ArmorSet.SilverStagPlate, Name = "Grevas do Cervo de Prata", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 33, ReqStrength = 170, BaseDurability = 64, AllowedClasses = L, DropLevel = 65 });
        public static readonly ItemDefinition SilverStagPlateGloves = Add(new ItemDefinition { Id = 813, Set = ArmorSet.SilverStagPlate, Name = "Manoplas do Cervo de Prata", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 16, ReqStrength = 160, BaseDurability = 58, AllowedClasses = L, DropLevel = 65 });
        public static readonly ItemDefinition SilverStagPlateBoots = Add(new ItemDefinition { Id = 814, Set = ArmorSet.SilverStagPlate, Name = "Botas do Cervo de Prata", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 19, ReqStrength = 160, BaseDurability = 60, AllowedClasses = L, DropLevel = 65 });
        // Placas do Cruzado — tier 1 (C)
        public static readonly ItemDefinition CrusaderPlateHelm = Add(new ItemDefinition { Id = 820, Set = ArmorSet.CrusaderPlate, Name = "Elmo do Cruzado", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 10, ReqStrength = 60, BaseDurability = 38, AllowedClasses = C, DropLevel = 15 });
        public static readonly ItemDefinition CrusaderPlateArmor = Add(new ItemDefinition { Id = 821, Set = ArmorSet.CrusaderPlate, Name = "Peitoral do Cruzado", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 17, ReqStrength = 70, BaseDurability = 44, AllowedClasses = C, DropLevel = 15 });
        public static readonly ItemDefinition CrusaderPlatePants = Add(new ItemDefinition { Id = 822, Set = ArmorSet.CrusaderPlate, Name = "Grevas do Cruzado", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 14, ReqStrength = 65, BaseDurability = 42, AllowedClasses = C, DropLevel = 15 });
        public static readonly ItemDefinition CrusaderPlateGloves = Add(new ItemDefinition { Id = 823, Set = ArmorSet.CrusaderPlate, Name = "Manoplas do Cruzado", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 7, ReqStrength = 55, BaseDurability = 36, AllowedClasses = C, DropLevel = 15 });
        public static readonly ItemDefinition CrusaderPlateBoots = Add(new ItemDefinition { Id = 824, Set = ArmorSet.CrusaderPlate, Name = "Botas do Cruzado", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 8, ReqStrength = 55, BaseDurability = 38, AllowedClasses = C, DropLevel = 15 });
        // Placas do Marechal — tier 3 (C)
        public static readonly ItemDefinition MarshalPlateHelm = Add(new ItemDefinition { Id = 830, Set = ArmorSet.MarshalPlate, Name = "Elmo do Marechal", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 21, ReqStrength = 125, BaseDurability = 52, AllowedClasses = C, DropLevel = 45 });
        public static readonly ItemDefinition MarshalPlateArmor = Add(new ItemDefinition { Id = 831, Set = ArmorSet.MarshalPlate, Name = "Peitoral do Marechal", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 34, ReqStrength = 135, BaseDurability = 58, AllowedClasses = C, DropLevel = 45 });
        public static readonly ItemDefinition MarshalPlatePants = Add(new ItemDefinition { Id = 832, Set = ArmorSet.MarshalPlate, Name = "Grevas do Marechal", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 29, ReqStrength = 130, BaseDurability = 56, AllowedClasses = C, DropLevel = 45 });
        public static readonly ItemDefinition MarshalPlateGloves = Add(new ItemDefinition { Id = 833, Set = ArmorSet.MarshalPlate, Name = "Manoplas do Marechal", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 14, ReqStrength = 120, BaseDurability = 50, AllowedClasses = C, DropLevel = 45 });
        public static readonly ItemDefinition MarshalPlateBoots = Add(new ItemDefinition { Id = 834, Set = ArmorSet.MarshalPlate, Name = "Botas do Marechal", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 17, ReqStrength = 120, BaseDurability = 52, AllowedClasses = C, DropLevel = 45 });
        // Placas do Estandarte Negro — tier 4 (C)
        public static readonly ItemDefinition BlackBannerPlateHelm = Add(new ItemDefinition { Id = 840, Set = ArmorSet.BlackBannerPlate, Name = "Elmo do Estandarte Negro", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 28, ReqStrength = 165, BaseDurability = 60, AllowedClasses = C, DropLevel = 65 });
        public static readonly ItemDefinition BlackBannerPlateArmor = Add(new ItemDefinition { Id = 841, Set = ArmorSet.BlackBannerPlate, Name = "Peitoral do Estandarte Negro", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 46, ReqStrength = 175, BaseDurability = 66, AllowedClasses = C, DropLevel = 65 });
        public static readonly ItemDefinition BlackBannerPlatePants = Add(new ItemDefinition { Id = 842, Set = ArmorSet.BlackBannerPlate, Name = "Grevas do Estandarte Negro", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 39, ReqStrength = 170, BaseDurability = 64, AllowedClasses = C, DropLevel = 65 });
        public static readonly ItemDefinition BlackBannerPlateGloves = Add(new ItemDefinition { Id = 843, Set = ArmorSet.BlackBannerPlate, Name = "Manoplas do Estandarte Negro", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 19, ReqStrength = 160, BaseDurability = 58, AllowedClasses = C, DropLevel = 65 });
        public static readonly ItemDefinition BlackBannerPlateBoots = Add(new ItemDefinition { Id = 844, Set = ArmorSet.BlackBannerPlate, Name = "Botas do Estandarte Negro", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 23, ReqStrength = 160, BaseDurability = 60, AllowedClasses = C, DropLevel = 65 });
        // Trajes da Mística — tier 1 (I)
        public static readonly ItemDefinition MysticGarbHelm = Add(new ItemDefinition { Id = 850, Set = ArmorSet.MysticGarb, Name = "Capuz da Mística", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 5, ReqStrength = 18, ReqEnergy = 45, BaseDurability = 32, AllowedClasses = I, DropLevel = 15 });
        public static readonly ItemDefinition MysticGarbArmor = Add(new ItemDefinition { Id = 851, Set = ArmorSet.MysticGarb, Name = "Capa da Mística", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 9, ReqStrength = 21, ReqEnergy = 52, BaseDurability = 38, AllowedClasses = I, DropLevel = 15 });
        public static readonly ItemDefinition MysticGarbPants = Add(new ItemDefinition { Id = 852, Set = ArmorSet.MysticGarb, Name = "Saia da Mística", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 7, ReqStrength = 20, ReqEnergy = 49, BaseDurability = 36, AllowedClasses = I, DropLevel = 15 });
        public static readonly ItemDefinition MysticGarbGloves = Add(new ItemDefinition { Id = 853, Set = ArmorSet.MysticGarb, Name = "Luvas da Mística", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 4, ReqStrength = 16, ReqEnergy = 41, BaseDurability = 30, AllowedClasses = I, DropLevel = 15 });
        public static readonly ItemDefinition MysticGarbBoots = Add(new ItemDefinition { Id = 854, Set = ArmorSet.MysticGarb, Name = "Botas da Mística", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 4, ReqStrength = 16, ReqEnergy = 41, BaseDurability = 32, AllowedClasses = I, DropLevel = 15 });
        // Vestes da Profetisa — tier 3 (I)
        public static readonly ItemDefinition ProphetessRobeHelm = Add(new ItemDefinition { Id = 860, Set = ArmorSet.ProphetessRobe, Name = "Capuz da Profetisa", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 11, ReqStrength = 38, ReqEnergy = 94, BaseDurability = 46, AllowedClasses = I, DropLevel = 45 });
        public static readonly ItemDefinition ProphetessRobeArmor = Add(new ItemDefinition { Id = 861, Set = ArmorSet.ProphetessRobe, Name = "Vestes da Profetisa", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 18, ReqStrength = 40, ReqEnergy = 101, BaseDurability = 52, AllowedClasses = I, DropLevel = 45 });
        public static readonly ItemDefinition ProphetessRobePants = Add(new ItemDefinition { Id = 862, Set = ArmorSet.ProphetessRobe, Name = "Calças da Profetisa", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 15, ReqStrength = 39, ReqEnergy = 98, BaseDurability = 50, AllowedClasses = I, DropLevel = 45 });
        public static readonly ItemDefinition ProphetessRobeGloves = Add(new ItemDefinition { Id = 863, Set = ArmorSet.ProphetessRobe, Name = "Braçadeiras da Profetisa", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 8, ReqStrength = 36, ReqEnergy = 90, BaseDurability = 44, AllowedClasses = I, DropLevel = 45 });
        public static readonly ItemDefinition ProphetessRobeBoots = Add(new ItemDefinition { Id = 864, Set = ArmorSet.ProphetessRobe, Name = "Botas da Profetisa", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 9, ReqStrength = 36, ReqEnergy = 90, BaseDurability = 46, AllowedClasses = I, DropLevel = 45 });
        // Trajes da Rainha dos Ecos — tier 4 (I)
        public static readonly ItemDefinition QueenGownHelm = Add(new ItemDefinition { Id = 870, Set = ArmorSet.QueenGown, Name = "Tiara da Rainha dos Ecos", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 15, ReqStrength = 50, ReqEnergy = 124, BaseDurability = 54, AllowedClasses = I, DropLevel = 65 });
        public static readonly ItemDefinition QueenGownArmor = Add(new ItemDefinition { Id = 871, Set = ArmorSet.QueenGown, Name = "Peitoral da Rainha dos Ecos", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 24, ReqStrength = 52, ReqEnergy = 131, BaseDurability = 60, AllowedClasses = I, DropLevel = 65 });
        public static readonly ItemDefinition QueenGownPants = Add(new ItemDefinition { Id = 872, Set = ArmorSet.QueenGown, Name = "Saia da Rainha dos Ecos", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 20, ReqStrength = 51, ReqEnergy = 128, BaseDurability = 58, AllowedClasses = I, DropLevel = 65 });
        public static readonly ItemDefinition QueenGownGloves = Add(new ItemDefinition { Id = 873, Set = ArmorSet.QueenGown, Name = "Mangas da Rainha dos Ecos", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 10, ReqStrength = 48, ReqEnergy = 120, BaseDurability = 52, AllowedClasses = I, DropLevel = 65 });
        public static readonly ItemDefinition QueenGownBoots = Add(new ItemDefinition { Id = 874, Set = ArmorSet.QueenGown, Name = "Sapatos da Rainha dos Ecos", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 12, ReqStrength = 48, ReqEnergy = 120, BaseDurability = 54, AllowedClasses = I, DropLevel = 65 });
        // Trajes do Discípulo — tier 1 (P)
        public static readonly ItemDefinition DiscipleGarbHelm = Add(new ItemDefinition { Id = 880, Set = ArmorSet.DiscipleGarb, Name = "Faixa do Discípulo", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 8, ReqStrength = 60, BaseDurability = 32, AllowedClasses = P, DropLevel = 15 });
        public static readonly ItemDefinition DiscipleGarbArmor = Add(new ItemDefinition { Id = 881, Set = ArmorSet.DiscipleGarb, Name = "Túnica do Discípulo", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 12, ReqStrength = 70, BaseDurability = 38, AllowedClasses = P, DropLevel = 15 });
        public static readonly ItemDefinition DiscipleGarbPants = Add(new ItemDefinition { Id = 882, Set = ArmorSet.DiscipleGarb, Name = "Calças do Discípulo", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 10, ReqStrength = 65, BaseDurability = 36, AllowedClasses = P, DropLevel = 15 });
        public static readonly ItemDefinition DiscipleGarbGloves = Add(new ItemDefinition { Id = 883, Set = ArmorSet.DiscipleGarb, Name = "Ataduras do Discípulo", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 5, ReqStrength = 55, BaseDurability = 30, AllowedClasses = P, DropLevel = 15 });
        public static readonly ItemDefinition DiscipleGarbBoots = Add(new ItemDefinition { Id = 884, Set = ArmorSet.DiscipleGarb, Name = "Sandálias do Discípulo", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 6, ReqStrength = 55, BaseDurability = 32, AllowedClasses = P, DropLevel = 15 });
        // Brigantina Imperial — tier 3 (P)
        public static readonly ItemDefinition ImperialBrigandineHelm = Add(new ItemDefinition { Id = 890, Set = ArmorSet.ImperialBrigandine, Name = "Elmo Imperial", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 15, ReqStrength = 125, BaseDurability = 46, AllowedClasses = P, DropLevel = 45 });
        public static readonly ItemDefinition ImperialBrigandineArmor = Add(new ItemDefinition { Id = 891, Set = ArmorSet.ImperialBrigandine, Name = "Brigantina Imperial", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 25, ReqStrength = 135, BaseDurability = 52, AllowedClasses = P, DropLevel = 45 });
        public static readonly ItemDefinition ImperialBrigandinePants = Add(new ItemDefinition { Id = 892, Set = ArmorSet.ImperialBrigandine, Name = "Grevas Imperiais", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 21, ReqStrength = 130, BaseDurability = 50, AllowedClasses = P, DropLevel = 45 });
        public static readonly ItemDefinition ImperialBrigandineGloves = Add(new ItemDefinition { Id = 893, Set = ArmorSet.ImperialBrigandine, Name = "Manoplas Imperiais", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 11, ReqStrength = 120, BaseDurability = 44, AllowedClasses = P, DropLevel = 45 });
        public static readonly ItemDefinition ImperialBrigandineBoots = Add(new ItemDefinition { Id = 894, Set = ArmorSet.ImperialBrigandine, Name = "Botas Imperiais", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 13, ReqStrength = 120, BaseDurability = 46, AllowedClasses = P, DropLevel = 45 });
        // Armadura do Samurai Rubro — tier 4 (P)
        public static readonly ItemDefinition CrimsonSamuraiHelm = Add(new ItemDefinition { Id = 900, Set = ArmorSet.CrimsonSamurai, Name = "Kabuto do Samurai Rubro", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 21, ReqStrength = 165, BaseDurability = 54, AllowedClasses = P, DropLevel = 65 });
        public static readonly ItemDefinition CrimsonSamuraiArmor = Add(new ItemDefinition { Id = 901, Set = ArmorSet.CrimsonSamurai, Name = "Couraça do Samurai Rubro", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 34, ReqStrength = 175, BaseDurability = 60, AllowedClasses = P, DropLevel = 65 });
        public static readonly ItemDefinition CrimsonSamuraiPants = Add(new ItemDefinition { Id = 902, Set = ArmorSet.CrimsonSamurai, Name = "Coxotes do Samurai Rubro", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 28, ReqStrength = 170, BaseDurability = 58, AllowedClasses = P, DropLevel = 65 });
        public static readonly ItemDefinition CrimsonSamuraiGloves = Add(new ItemDefinition { Id = 903, Set = ArmorSet.CrimsonSamurai, Name = "Braçais do Samurai Rubro", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 14, ReqStrength = 160, BaseDurability = 52, AllowedClasses = P, DropLevel = 65 });
        public static readonly ItemDefinition CrimsonSamuraiBoots = Add(new ItemDefinition { Id = 904, Set = ArmorSet.CrimsonSamurai, Name = "Grevas do Samurai Rubro", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 17, ReqStrength = 160, BaseDurability = 54, AllowedClasses = P, DropLevel = 65 });
        // </kz-class-sets>

        // Armas épicas (1 por classe): caem do Golem de Basalto e do Arauto das Cinzas; rastro e partículas próprios.
        public static readonly ItemDefinition CrimsonCleaver = Add(new ItemDefinition { Id = 40, Name = "Fendente Rubro", Kind = ItemKind.Sword, Slot = EquipSlot.RightHand, MinDamage = 52, MaxDamage = 70, ReqStrength = 120, BaseDurability = 64, AllowedClasses = W, DropLevel = 34, Tier = 2, Epic = true });
        public static readonly ItemDefinition VeiledDawnScepter = Add(new ItemDefinition { Id = 41, Name = "Cetro da Aurora Velada", Kind = ItemKind.Staff, Slot = EquipSlot.RightHand, MinDamage = 16, MaxDamage = 24, MagicPowerPercent = 45, ReqStrength = 25, ReqEnergy = 120, BaseDurability = 56, AllowedClasses = A, DropLevel = 34, Tier = 2, Epic = true });
        public static readonly ItemDefinition EmberWhisperBow = Add(new ItemDefinition { Id = 42, Name = "Arco Sussurro de Brasa", Kind = ItemKind.Bow, Slot = EquipSlot.RightHand, MinDamage = 36, MaxDamage = 50, ReqAgility = 125, BaseDurability = 56, AllowedClasses = R, DropLevel = 34, Tier = 2, Epic = true });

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
        public static readonly ItemDefinition DemonWings = Add(new ItemDefinition { Id = 303, Name = "Asas Demoníacas", Kind = ItemKind.Wings, Slot = EquipSlot.Wings, Defense = 40, WingDamagePercent = 46, WingAbsorbPercent = 42, ReqLevel = 220, BaseDurability = 280, AllowedClasses = W | L | P, Tier = 4 });
        public static readonly ItemDefinition GriffinWings = Add(new ItemDefinition { Id = 304, Name = "Asas do Grifo", Kind = ItemKind.Wings, Slot = EquipSlot.Wings, Defense = 40, WingDamagePercent = 46, WingAbsorbPercent = 42, ReqLevel = 220, BaseDurability = 280, AllowedClasses = R | C, Tier = 4 });
        public static readonly ItemDefinition FaeWings = Add(new ItemDefinition { Id = 305, Name = "Asas da Fada Celeste", Kind = ItemKind.Wings, Slot = EquipSlot.Wings, Defense = 40, WingDamagePercent = 46, WingAbsorbPercent = 42, ReqLevel = 220, BaseDurability = 280, AllowedClasses = A | I, Tier = 4 });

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

        // ---------------------------------------------------------------- classes novas
        // Lâmina Arcana: espadas rúnicas (força + energia)
        public static readonly ItemDefinition RuneShortblade = Add(new ItemDefinition { Id = 50, Name = "Lâmina Rúnica Curta", Kind = ItemKind.Sword, Slot = EquipSlot.RightHand, MinDamage = 6, MaxDamage = 10, MagicPowerPercent = 4, ReqStrength = 20, ReqEnergy = 15, BaseDurability = 22, AllowedClasses = L, DropLevel = 1, ShopPrice = 800 });
        public static readonly ItemDefinition DuskweaveSaber = Add(new ItemDefinition { Id = 51, Name = "Sabre do Crepúsculo Arcano", Kind = ItemKind.Sword, Slot = EquipSlot.RightHand, MinDamage = 13, MaxDamage = 20, MagicPowerPercent = 10, ReqStrength = 45, ReqEnergy = 30, BaseDurability = 32, AllowedClasses = L, DropLevel = 15, ShopPrice = WeaponShopPriceDl15, Tier = 1 });
        public static readonly ItemDefinition PrismTideSword = Add(new ItemDefinition { Id = 52, Name = "Espada da Maré Prismática", Kind = ItemKind.Sword, Slot = EquipSlot.RightHand, MinDamage = 25, MaxDamage = 36, MagicPowerPercent = 18, ReqStrength = 80, ReqEnergy = 50, BaseDurability = 40, AllowedClasses = L, DropLevel = 30, Tier = 2 });
        public static readonly ItemDefinition SunderedAstralBlade = Add(new ItemDefinition { Id = 43, Name = "Lâmina Astral Partida", Kind = ItemKind.Sword, Slot = EquipSlot.RightHand, MinDamage = 46, MaxDamage = 62, MagicPowerPercent = 28, ReqStrength = 105, ReqEnergy = 80, BaseDurability = 60, AllowedClasses = L, DropLevel = 34, Tier = 2, Epic = true });
        // Comandante do Estandarte: lanças
        public static readonly ItemDefinition RecruitSpear = Add(new ItemDefinition { Id = 53, Name = "Lança do Recruta", Kind = ItemKind.Lance, Slot = EquipSlot.RightHand, MinDamage = 6, MaxDamage = 11, ReqStrength = 22, BaseDurability = 24, AllowedClasses = C, DropLevel = 1, ShopPrice = 800 });
        public static readonly ItemDefinition VanguardSpear = Add(new ItemDefinition { Id = 54, Name = "Lança de Vanguarda", Kind = ItemKind.Lance, Slot = EquipSlot.RightHand, MinDamage = 14, MaxDamage = 22, ReqStrength = 50, BaseDurability = 34, AllowedClasses = C, DropLevel = 15, ShopPrice = WeaponShopPriceDl15, Tier = 1 });
        public static readonly ItemDefinition BulwarkHalberd = Add(new ItemDefinition { Id = 55, Name = "Alabarda do Bastião", Kind = ItemKind.Lance, Slot = EquipSlot.RightHand, MinDamage = 26, MaxDamage = 38, ReqStrength = 88, BaseDurability = 42, AllowedClasses = C, DropLevel = 30, Tier = 2 });
        public static readonly ItemDefinition SolarOathPike = Add(new ItemDefinition { Id = 44, Name = "Haste do Juramento Solar", Kind = ItemKind.Lance, Slot = EquipSlot.RightHand, MinDamage = 48, MaxDamage = 66, ReqStrength = 115, BaseDurability = 62, AllowedClasses = C, DropLevel = 34, Tier = 2, Epic = true });
        // Invocadora de Ecos: tomos e sinos
        public static readonly ItemDefinition LesserEchoTome = Add(new ItemDefinition { Id = 56, Name = "Tomo do Eco Menor", Kind = ItemKind.Tome, Slot = EquipSlot.RightHand, MinDamage = 3, MaxDamage = 6, MagicPowerPercent = 9, ReqStrength = 0, ReqEnergy = 20, BaseDurability = 20, AllowedClasses = I, DropLevel = 1, ShopPrice = 800 });
        public static readonly ItemDefinition VeiledSilverBell = Add(new ItemDefinition { Id = 57, Name = "Sino de Prata Velada", Kind = ItemKind.Tome, Slot = EquipSlot.RightHand, MinDamage = 6, MaxDamage = 10, MagicPowerPercent = 19, ReqStrength = 0, ReqEnergy = 50, BaseDurability = 28, AllowedClasses = I, DropLevel = 15, ShopPrice = WeaponShopPriceDl15, Tier = 1 });
        public static readonly ItemDefinition ThousandEchoGrimoire = Add(new ItemDefinition { Id = 58, Name = "Grimório dos Mil Ecos", Kind = ItemKind.Tome, Slot = EquipSlot.RightHand, MinDamage = 10, MaxDamage = 16, MagicPowerPercent = 31, ReqStrength = 8, ReqEnergy = 80, BaseDurability = 36, AllowedClasses = I, DropLevel = 30, Tier = 2 });
        public static readonly ItemDefinition EternalSilenceBell = Add(new ItemDefinition { Id = 45, Name = "Sino do Silêncio Eterno", Kind = ItemKind.Tome, Slot = EquipSlot.RightHand, MinDamage = 16, MaxDamage = 24, MagicPowerPercent = 46, ReqStrength = 10, ReqEnergy = 120, BaseDurability = 56, AllowedClasses = I, DropLevel = 34, Tier = 2, Epic = true });
        // Punho de Brasa: manoplas (as duas mãos; o slot é o da arma)
        public static readonly ItemDefinition RawhideFists = Add(new ItemDefinition { Id = 59, Name = "Manoplas de Couro Cru", Kind = ItemKind.Gauntlet, Slot = EquipSlot.RightHand, MinDamage = 5, MaxDamage = 9, ReqStrength = 18, ReqAgility = 18, BaseDurability = 24, AllowedClasses = P, DropLevel = 1, ShopPrice = 800 });
        public static readonly ItemDefinition CastIronFists = Add(new ItemDefinition { Id = 60, Name = "Manoplas de Ferro Fundido", Kind = ItemKind.Gauntlet, Slot = EquipSlot.RightHand, MinDamage = 11, MaxDamage = 17, ReqStrength = 40, ReqAgility = 40, BaseDurability = 34, AllowedClasses = P, DropLevel = 15, ShopPrice = WeaponShopPriceDl15, Tier = 1 });
        public static readonly ItemDefinition MagmaFists = Add(new ItemDefinition { Id = 61, Name = "Punhos de Magma", Kind = ItemKind.Gauntlet, Slot = EquipSlot.RightHand, MinDamage = 13, MaxDamage = 20, ReqStrength = 70, ReqAgility = 70, BaseDurability = 42, AllowedClasses = P, DropLevel = 30, Tier = 2 });
        public static readonly ItemDefinition LivingEmberCore = Add(new ItemDefinition { Id = 46, Name = "Núcleo de Brasa Viva", Kind = ItemKind.Gauntlet, Slot = EquipSlot.RightHand, MinDamage = 36, MaxDamage = 50, ReqStrength = 95, ReqAgility = 95, BaseDurability = 60, AllowedClasses = P, DropLevel = 34, Tier = 2, Epic = true });

        // Conjuntos das classes novas (5 peças cada)
        public static readonly ItemDefinition WeaveHelm = Add(new ItemDefinition { Id = 150, Set = ArmorSet.ArcaneWeave, Name = "Elmo da Trama Arcana", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 8, ReqStrength = 40, ReqEnergy = 25, BaseDurability = 32, AllowedClasses = L, DropLevel = 14 });
        public static readonly ItemDefinition WeaveArmor = Add(new ItemDefinition { Id = 151, Set = ArmorSet.ArcaneWeave, Name = "Gibão da Trama Arcana", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 15, ReqStrength = 45, ReqEnergy = 30, BaseDurability = 38, AllowedClasses = L, DropLevel = 14 });
        public static readonly ItemDefinition WeavePants = Add(new ItemDefinition { Id = 152, Set = ArmorSet.ArcaneWeave, Name = "Calças da Trama Arcana", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 11, ReqStrength = 40, ReqEnergy = 25, BaseDurability = 34, AllowedClasses = L, DropLevel = 14 });
        public static readonly ItemDefinition WeaveGloves = Add(new ItemDefinition { Id = 153, Set = ArmorSet.ArcaneWeave, Name = "Luvas da Trama Arcana", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 6, ReqStrength = 36, ReqEnergy = 20, BaseDurability = 28, AllowedClasses = L, DropLevel = 14 });
        public static readonly ItemDefinition WeaveBoots = Add(new ItemDefinition { Id = 154, Set = ArmorSet.ArcaneWeave, Name = "Botas da Trama Arcana", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 7, ReqStrength = 36, ReqEnergy = 20, BaseDurability = 30, AllowedClasses = L, DropLevel = 14 });
        public static readonly ItemDefinition BastionHelm = Add(new ItemDefinition { Id = 160, Set = ArmorSet.Bastion, Name = "Elmo do Bastião", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 11, ReqStrength = 50, BaseDurability = 36, AllowedClasses = C, DropLevel = 16 });
        public static readonly ItemDefinition BastionArmor = Add(new ItemDefinition { Id = 161, Set = ArmorSet.Bastion, Name = "Couraça do Bastião", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 19, ReqStrength = 58, BaseDurability = 42, AllowedClasses = C, DropLevel = 16 });
        public static readonly ItemDefinition BastionPants = Add(new ItemDefinition { Id = 162, Set = ArmorSet.Bastion, Name = "Grevas do Bastião", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 14, ReqStrength = 50, BaseDurability = 38, AllowedClasses = C, DropLevel = 16 });
        public static readonly ItemDefinition BastionGloves = Add(new ItemDefinition { Id = 163, Set = ArmorSet.Bastion, Name = "Manoplas do Bastião", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 7, ReqStrength = 45, BaseDurability = 30, AllowedClasses = C, DropLevel = 16 });
        public static readonly ItemDefinition BastionBoots = Add(new ItemDefinition { Id = 164, Set = ArmorSet.Bastion, Name = "Botas do Bastião", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 9, ReqStrength = 45, BaseDurability = 32, AllowedClasses = C, DropLevel = 16 });
        public static readonly ItemDefinition EchoHood = Add(new ItemDefinition { Id = 170, Set = ArmorSet.EchoVeil, Name = "Capuz dos Ecos", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 6, ReqStrength = 10, ReqEnergy = 45, BaseDurability = 28, AllowedClasses = I, DropLevel = 12 });
        public static readonly ItemDefinition EchoRobe = Add(new ItemDefinition { Id = 171, Set = ArmorSet.EchoVeil, Name = "Manto dos Ecos", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 11, ReqStrength = 10, ReqEnergy = 50, BaseDurability = 34, AllowedClasses = I, DropLevel = 12 });
        public static readonly ItemDefinition EchoPants = Add(new ItemDefinition { Id = 172, Set = ArmorSet.EchoVeil, Name = "Saias dos Ecos", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 8, ReqStrength = 10, ReqEnergy = 45, BaseDurability = 30, AllowedClasses = I, DropLevel = 12 });
        public static readonly ItemDefinition EchoGloves = Add(new ItemDefinition { Id = 173, Set = ArmorSet.EchoVeil, Name = "Luvas dos Ecos", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 4, ReqStrength = 10, ReqEnergy = 40, BaseDurability = 24, AllowedClasses = I, DropLevel = 12 });
        public static readonly ItemDefinition EchoBoots = Add(new ItemDefinition { Id = 174, Set = ArmorSet.EchoVeil, Name = "Sapatilhas dos Ecos", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 5, ReqStrength = 10, ReqEnergy = 40, BaseDurability = 26, AllowedClasses = I, DropLevel = 12 });
        public static readonly ItemDefinition EmberHideHelm = Add(new ItemDefinition { Id = 180, Set = ArmorSet.EmberHide, Name = "Bandana de Couro Ígneo", Kind = ItemKind.Helm, Slot = EquipSlot.Helm, Defense = 7, ReqStrength = 35, ReqAgility = 35, BaseDurability = 30, AllowedClasses = P, DropLevel = 14 });
        public static readonly ItemDefinition EmberHideArmor = Add(new ItemDefinition { Id = 181, Set = ArmorSet.EmberHide, Name = "Colete de Couro Ígneo", Kind = ItemKind.Armor, Slot = EquipSlot.Armor, Defense = 14, ReqStrength = 40, ReqAgility = 40, BaseDurability = 36, AllowedClasses = P, DropLevel = 14 });
        public static readonly ItemDefinition EmberHidePants = Add(new ItemDefinition { Id = 182, Set = ArmorSet.EmberHide, Name = "Calças de Couro Ígneo", Kind = ItemKind.Pants, Slot = EquipSlot.Pants, Defense = 10, ReqStrength = 35, ReqAgility = 35, BaseDurability = 32, AllowedClasses = P, DropLevel = 14 });
        public static readonly ItemDefinition EmberHideGloves = Add(new ItemDefinition { Id = 183, Set = ArmorSet.EmberHide, Name = "Faixas de Couro Ígneo", Kind = ItemKind.Gloves, Slot = EquipSlot.Gloves, Defense = 5, ReqStrength = 30, ReqAgility = 30, BaseDurability = 26, AllowedClasses = P, DropLevel = 14 });
        public static readonly ItemDefinition EmberHideBoots = Add(new ItemDefinition { Id = 184, Set = ArmorSet.EmberHide, Name = "Botas de Couro Ígneo", Kind = ItemKind.Boots, Slot = EquipSlot.Boots, Defense = 6, ReqStrength = 30, ReqAgility = 30, BaseDurability = 28, AllowedClasses = P, DropLevel = 14 });

        // ---------------------------------------------------------------- Escarpa da Geada Rubra (nível 80+)
        // Armas de nível alto (uma por classe): caem dos monstros da Escarpa; o Colosso da Fenda sempre deixa uma.
        public static readonly ItemDefinition CrimsonFrostGreatsword = Add(new ItemDefinition { Id = 70, Name = "Montante da Geada Rubra", Kind = ItemKind.Sword, Slot = EquipSlot.RightHand, MinDamage = 64, MaxDamage = 86, ReqStrength = 150, BaseDurability = 70, AllowedClasses = W, DropLevel = 78, Tier = 3 });
        public static readonly ItemDefinition WinterCrownStaff = Add(new ItemDefinition { Id = 71, Name = "Cajado da Coroa do Inverno", Kind = ItemKind.Staff, Slot = EquipSlot.RightHand, MinDamage = 21, MaxDamage = 31, MagicPowerPercent = 58, ReqStrength = 30, ReqEnergy = 160, BaseDurability = 64, AllowedClasses = A, DropLevel = 78, Tier = 3 });
        public static readonly ItemDefinition GlacialGaleBow = Add(new ItemDefinition { Id = 72, Name = "Arco do Vendaval Glacial", Kind = ItemKind.Bow, Slot = EquipSlot.RightHand, MinDamage = 46, MaxDamage = 63, ReqAgility = 165, BaseDurability = 64, AllowedClasses = R, DropLevel = 78, Tier = 3 });
        public static readonly ItemDefinition RimeCrystalSword = Add(new ItemDefinition { Id = 73, Name = "Espada do Cristal de Geada", Kind = ItemKind.Sword, Slot = EquipSlot.RightHand, MinDamage = 56, MaxDamage = 75, MagicPowerPercent = 34, ReqStrength = 135, ReqEnergy = 100, BaseDurability = 68, AllowedClasses = L, DropLevel = 78, Tier = 3 });
        public static readonly ItemDefinition CrimsonPeakLance = Add(new ItemDefinition { Id = 74, Name = "Lança do Pico Rubro", Kind = ItemKind.Lance, Slot = EquipSlot.RightHand, MinDamage = 60, MaxDamage = 80, ReqStrength = 148, BaseDurability = 70, AllowedClasses = C, DropLevel = 78, Tier = 3 });
        public static readonly ItemDefinition FrostboundCodex = Add(new ItemDefinition { Id = 75, Name = "Códice da Geada Eterna", Kind = ItemKind.Tome, Slot = EquipSlot.RightHand, MinDamage = 21, MaxDamage = 31, MagicPowerPercent = 58, ReqStrength = 12, ReqEnergy = 160, BaseDurability = 64, AllowedClasses = I, DropLevel = 78, Tier = 3 });
        public static readonly ItemDefinition RimeEmberFists = Add(new ItemDefinition { Id = 76, Name = "Punhos de Brasa Gélida", Kind = ItemKind.Gauntlet, Slot = EquipSlot.RightHand, MinDamage = 45, MaxDamage = 61, ReqStrength = 122, ReqAgility = 122, BaseDurability = 68, AllowedClasses = P, DropLevel = 78, Tier = 3 });

        // ---------------------------------------------------------------- Armas do roteiro 120–400 (design/gdd/items-high-tier.md)
        // Uma por classe em cada faixa, escaladas das armas da Geada Rubra (tier 3) por HighTierWeapon. Os chefes da faixa
        // sempre deixam uma da sua faixa; os monstros comuns as soltam pela regra geral (nível de drop ≤ nível + 5).
        public static readonly ItemDefinition OssuaryGreatsword = HighTierWeapon(CrimsonFrostGreatsword, 77, "Montante do Ossário", 4);
        public static readonly ItemDefinition FuneralCandleStaff = HighTierWeapon(WinterCrownStaff, 78, "Cajado da Vela Funérea", 4);
        public static readonly ItemDefinition RibcageBow = HighTierWeapon(GlacialGaleBow, 79, "Arco de Costela Ossária", 4);
        public static readonly ItemDefinition ArchcountBlade = HighTierWeapon(RimeCrystalSword, 80, "Lâmina do Arquiconde", 4);
        public static readonly ItemDefinition SkullThroneLance = HighTierWeapon(CrimsonPeakLance, 81, "Lança do Trono de Crânios", 4);
        public static readonly ItemDefinition WaxRequiem = HighTierWeapon(FrostboundCodex, 82, "Réquiem de Cera", 4);
        public static readonly ItemDefinition MoltenBoneFists = HighTierWeapon(RimeEmberFists, 83, "Punhos de Osso Fundido", 4);

        public static readonly ItemDefinition CrimsonSaltBlade = HighTierWeapon(CrimsonFrostGreatsword, 84, "Espadão do Sal Rubro", 5);
        public static readonly ItemDefinition MirageScepter = HighTierWeapon(WinterCrownStaff, 85, "Cetro da Miragem", 5);
        public static readonly ItemDefinition RedDuneBow = HighTierWeapon(GlacialGaleBow, 86, "Arco das Dunas Rubras", 5);
        public static readonly ItemDefinition SaltSeerSaber = HighTierWeapon(RimeCrystalSword, 87, "Sabre do Vidente de Sal", 5);
        public static readonly ItemDefinition TyrantHalberd = HighTierWeapon(CrimsonPeakLance, 88, "Alabarda do Tirano", 5);
        public static readonly ItemDefinition SandsCanticle = HighTierWeapon(FrostboundCodex, 89, "Cântico das Areias", 5);
        public static readonly ItemDefinition SaltCrystalFists = HighTierWeapon(RimeEmberFists, 90, "Manoplas de Cristal de Sal", 5);

        // Pântano Lúgubre (tier 6, nível 260): a faixa que faltava entre as Dunas (210) e a Cidadela (310); decisão de 2026-12-02
        public static readonly ItemDefinition MireGreatsword = HighTierWeapon(CrimsonFrostGreatsword, 98, "Montante do Lodo Lúgubre", 6);
        public static readonly ItemDefinition LamenterStaff = HighTierWeapon(WinterCrownStaff, 99, "Cajado da Lamentadora", 6);
        public static readonly ItemDefinition DrownedReedBow = HighTierWeapon(GlacialGaleBow, 105, "Arco do Junco Afogado", 6);
        public static readonly ItemDefinition GloomMistBlade = HighTierWeapon(RimeCrystalSword, 106, "Lâmina da Névoa Lúgubre", 6);
        public static readonly ItemDefinition DrownedWardenLance = HighTierWeapon(CrimsonPeakLance, 107, "Lança do Guardião Afogado", 6);
        public static readonly ItemDefinition BoundLament = HighTierWeapon(FrostboundCodex, 108, "Lamento Encadernado", 6);
        public static readonly ItemDefinition BlackMireFists = HighTierWeapon(RimeEmberFists, 109, "Punhos do Lodo Negro", 6);

        public static readonly ItemDefinition RuptureGreatsword = HighTierWeapon(CrimsonFrostGreatsword, 91, "Montante da Ruptura", 7);
        public static readonly ItemDefinition BrokenKingStaff = HighTierWeapon(WinterCrownStaff, 92, "Cajado do Rei Partido", 7);
        public static readonly ItemDefinition BrokenWallBow = HighTierWeapon(GlacialGaleBow, 93, "Arco da Muralha Partida", 7);
        public static readonly ItemDefinition FacelessJudgeBlade = HighTierWeapon(RimeCrystalSword, 94, "Lâmina do Juiz Sem Rosto", 7);
        public static readonly ItemDefinition HeraldLance = HighTierWeapon(CrimsonPeakLance, 95, "Lança do Arauto", 7);
        public static readonly ItemDefinition BrokenCrownCodex = HighTierWeapon(FrostboundCodex, 96, "Códice da Coroa Partida", 7);
        public static readonly ItemDefinition BlackEmberFists = HighTierWeapon(RimeEmberFists, 97, "Punhos da Brasa Negra", 7);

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
        /// <summary>Conjunto mais alto (nível 65) de cada classe, na ordem do id das armaduras do roteiro.</summary>
        public static readonly ArmorSet[] ClassTopSets =
        {
            ArmorSet.SovereignPlate, ArmorSet.ArchmageRobe, ArmorSet.SentinelLeather, ArmorSet.SilverStagPlate,
            ArmorSet.BlackBannerPlate, ArmorSet.QueenGown, ArmorSet.CrimsonSamurai,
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
