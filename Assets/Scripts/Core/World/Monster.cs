using System;
using System.Collections.Generic;
using Kezor.Core.Combat;

namespace Kezor.Core.World
{
    public sealed class MonsterDefinition
    {
        public int Id;
        public string Name = "";
        public int Level, Hp, MinDamage, MaxDamage, Defense, AttackRate, DefenseRate;
        public long Experience;
        public float RespawnSeconds = 10f;
        public int GoldDropMax;
        public bool Aggressive = true;
        public float AggroRange = 6f;
        public float AttackRange = 1.8f;
        public float AttackInterval = 1.6f;
        public float MoveSpeed = 3.2f;
        public float Scale = 1f;
        public bool Boss;
        /// <summary>Drops garantidos de runas (bosses de evento).</summary>
        public int GuaranteedRunes;
        /// <summary>Chefes: um destes itens cai sempre (sorteado).</summary>
        public int[] SpecialDrops = Array.Empty<int>();
        /// <summary>Flutua (mariposa, espectro): o cliente anima como o Arauto.</summary>
        public bool Hover;
        /// <summary>Nível mínimo do herói para ferir e ser escolhido como alvo (Invasão: 20). 0 = sem limite.</summary>
        public int MinAttackerLevel;
        /// <summary>Estrutura do cerco (portão, estátua, torre): sem IA, sem drop, sem experiência e sem renascer (<c>SiegeField</c>).</summary>
        public bool Structure;
    }

    /// <summary>Bestiário original de Kezor.</summary>
    public static class MonsterCatalog
    {
        /// <summary>Nível mínimo da Invasão das Cinzas (GDD maps-and-events §3; recomendação aplicada, Alex confirma).</summary>
        public const int InvasionMinLevel = 20;

        public static readonly MonsterDefinition MossSlime = new MonsterDefinition { Id = 1, Name = "Lodo Musgoso", Level = 2, Hp = 60, MinDamage = 4, MaxDamage = 7, Defense = 1, AttackRate = 10, DefenseRate = 3, Experience = 40, RespawnSeconds = 5, GoldDropMax = 200, Aggressive = false, MoveSpeed = 1.6f, AttackInterval = 2f };
        public static readonly MonsterDefinition AshWolf = new MonsterDefinition { Id = 2, Name = "Lobo Cinzento", Level = 8, Hp = 180, MinDamage = 11, MaxDamage = 16, Defense = 5, AttackRate = 40, DefenseRate = 9, Experience = 160, RespawnSeconds = 8, GoldDropMax = 600, MoveSpeed = 4.2f, AttackInterval = 1.3f };
        public static readonly MonsterDefinition Weaver = new MonsterDefinition { Id = 3, Name = "Aranha Tecelã", Level = 14, Hp = 330, MinDamage = 20, MaxDamage = 28, Defense = 10, AttackRate = 75, DefenseRate = 16, Experience = 380, RespawnSeconds = 9, GoldDropMax = 1100, MoveSpeed = 3.6f };
        public static readonly MonsterDefinition Wanderer = new MonsterDefinition { Id = 4, Name = "Ossada Errante", Level = 22, Hp = 620, MinDamage = 34, MaxDamage = 46, Defense = 18, AttackRate = 120, DefenseRate = 25, Experience = 900, RespawnSeconds = 10, GoldDropMax = 2000, MoveSpeed = 3f };
        public static readonly MonsterDefinition BasaltGolem = new MonsterDefinition { Id = 5, Name = "Golem de Basalto", Level = 35, Hp = 1500, MinDamage = 60, MaxDamage = 80, Defense = 35, AttackRate = 180, DefenseRate = 40, Experience = 2600, RespawnSeconds = 20, GoldDropMax = 4000, MoveSpeed = 2.2f, AttackInterval = 2.2f, AttackRange = 2.4f, Scale = 1.6f };
        // Evento: Invasão das Cinzas
        public static readonly MonsterDefinition Ashling = new MonsterDefinition { Id = 50, Name = "Cria das Cinzas", Level = 18, Hp = 400, MinDamage = 25, MaxDamage = 34, Defense = 12, AttackRate = 90, DefenseRate = 18, Experience = 520, RespawnSeconds = -1, MinAttackerLevel = InvasionMinLevel, GoldDropMax = 1500, MoveSpeed = 4f, AggroRange = 10f };
        public static readonly MonsterDefinition AshHerald = new MonsterDefinition { Id = 51, Name = "Arauto das Cinzas", Level = 30, Hp = 6000, MinDamage = 45, MaxDamage = 70, Defense = 25, AttackRate = 160, DefenseRate = 30, Experience = 9000, RespawnSeconds = -1, MinAttackerLevel = InvasionMinLevel, GoldDropMax = 30000, MoveSpeed = 2.8f, AggroRange = 12f, AttackRange = 2.6f, Scale = 1.9f, Boss = true, GuaranteedRunes = 3 };

        // Pântano de Turfa Negra (nível 20-45)
        public static readonly MonsterDefinition PeatCrawler = new MonsterDefinition { Id = 6, Name = "Rastejante da Turfa", Level = 24, Hp = 750, MinDamage = 38, MaxDamage = 50, Defense = 20, AttackRate = 130, DefenseRate = 27, Experience = 1100, RespawnSeconds = 9, GoldDropMax = 2300, MoveSpeed = 2.6f };
        public static readonly MonsterDefinition ReedHag = new MonsterDefinition { Id = 7, Name = "Bruxa do Junco", Level = 30, Hp = 980, MinDamage = 48, MaxDamage = 62, Defense = 24, AttackRate = 155, DefenseRate = 32, Experience = 1600, RespawnSeconds = 10, GoldDropMax = 2800, MoveSpeed = 3.0f, AttackRange = 2.4f };
        public static readonly MonsterDefinition DrownedGhoul = new MonsterDefinition { Id = 8, Name = "Carniçal Afogado", Level = 36, Hp = 1300, MinDamage = 58, MaxDamage = 74, Defense = 30, AttackRate = 180, DefenseRate = 38, Experience = 2200, RespawnSeconds = 10, GoldDropMax = 3400, MoveSpeed = 3.4f };
        public static readonly MonsterDefinition WispMoth = new MonsterDefinition { Id = 9, Name = "Mariposa Fátua", Level = 42, Hp = 1500, MinDamage = 66, MaxDamage = 84, Defense = 32, AttackRate = 200, DefenseRate = 48, Experience = 2800, RespawnSeconds = 11, GoldDropMax = 3800, MoveSpeed = 4.4f, Hover = true };
        // Cripta de Vidro Negro (nível 45-80)
        public static readonly MonsterDefinition GlassSentinel = new MonsterDefinition { Id = 10, Name = "Sentinela de Vidro", Level = 50, Hp = 2400, MinDamage = 85, MaxDamage = 105, Defense = 45, AttackRate = 240, DefenseRate = 55, Experience = 4200, RespawnSeconds = 12, GoldDropMax = 5200, MoveSpeed = 2.6f, AttackRange = 2.2f, Scale = 1.2f };
        public static readonly MonsterDefinition ObsidianSpider = new MonsterDefinition { Id = 11, Name = "Aranha de Obsidiana", Level = 58, Hp = 2900, MinDamage = 100, MaxDamage = 124, Defense = 52, AttackRate = 280, DefenseRate = 66, Experience = 5600, RespawnSeconds = 12, GoldDropMax = 6000, MoveSpeed = 4.0f, Scale = 1.3f };
        public static readonly MonsterDefinition GlassWraith = new MonsterDefinition { Id = 12, Name = "Espectro Vítreo", Level = 66, Hp = 3300, MinDamage = 115, MaxDamage = 140, Defense = 58, AttackRate = 320, DefenseRate = 80, Experience = 7000, RespawnSeconds = 13, GoldDropMax = 7000, MoveSpeed = 3.8f, Hover = true };
        public static readonly MonsterDefinition BlackGlassSovereign = new MonsterDefinition { Id = 52, Name = "Soberano de Vidro Negro", Level = 78, Hp = 30000, MinDamage = 160, MaxDamage = 210, Defense = 75, AttackRate = 420, DefenseRate = 95, Experience = 60000, RespawnSeconds = 240, GoldDropMax = 80000, MoveSpeed = 2.6f, AggroRange = 9f, AttackRange = 3f, AttackInterval = 1.8f, Scale = 2.0f, Boss = true, GuaranteedRunes = 2,
            SpecialDrops = new[] { 40, 41, 42, 300, 301 } };

        // Escarpa da Geada Rubra (nível 80-120)
        public static readonly MonsterDefinition FrostLynx = new MonsterDefinition { Id = 13, Name = "Lince da Geada", Level = 82, Hp = 4200, MinDamage = 150, MaxDamage = 180, Defense = 70, AttackRate = 400, DefenseRate = 100, Experience = 9500, RespawnSeconds = 10, GoldDropMax = 9000, MoveSpeed = 4.6f, AttackInterval = 1.2f };
        public static readonly MonsterDefinition RimeWarden = new MonsterDefinition { Id = 14, Name = "Vigia de Gelo Rubro", Level = 90, Hp = 6500, MinDamage = 175, MaxDamage = 215, Defense = 95, AttackRate = 440, DefenseRate = 105, Experience = 12500, RespawnSeconds = 14, GoldDropMax = 11000, MoveSpeed = 2.4f, AttackInterval = 2.0f, AttackRange = 2.6f, Scale = 1.5f };
        public static readonly MonsterDefinition FrozenRevenant = new MonsterDefinition { Id = 15, Name = "Ossada Congelada", Level = 98, Hp = 6000, MinDamage = 200, MaxDamage = 245, Defense = 92, AttackRate = 480, DefenseRate = 125, Experience = 15000, RespawnSeconds = 12, GoldDropMax = 12500, MoveSpeed = 3.4f };
        public static readonly MonsterDefinition RimeSerpent = new MonsterDefinition { Id = 16, Name = "Serpe de Geada", Level = 106, Hp = 7200, MinDamage = 225, MaxDamage = 275, Defense = 100, AttackRate = 520, DefenseRate = 145, Experience = 18500, RespawnSeconds = 13, GoldDropMax = 14000, MoveSpeed = 4.2f, Hover = true, AttackRange = 2.4f };
        // Evento: Fenda da Geada Rubra
        public static readonly MonsterDefinition RiftShard = new MonsterDefinition { Id = 54, Name = "Estilhaço da Fenda", Level = 95, Hp = 5000, MinDamage = 190, MaxDamage = 230, Defense = 85, AttackRate = 470, DefenseRate = 115, Experience = 14000, RespawnSeconds = -1, GoldDropMax = 15000, MoveSpeed = 4.4f, AggroRange = 12f };
        public static readonly MonsterDefinition CrimsonFrostColossus = new MonsterDefinition { Id = 53, Name = "Colosso da Geada Rubra", Level = 115, Hp = 90000, MinDamage = 260, MaxDamage = 340, Defense = 120, AttackRate = 600, DefenseRate = 160, Experience = 150000, RespawnSeconds = -1, GoldDropMax = 250000, MoveSpeed = 2.4f, AggroRange = 14f, AttackRange = 3.2f, AttackInterval = 1.9f, Scale = 2.3f, Boss = true, GuaranteedRunes = 4,
            SpecialDrops = new[] { 70, 71, 72, 73, 74, 75, 76, 607 } };

        // Catacumbas de Ossário (nível 120-160; design/gdd/map-catacombs.md §3.2). Experience é informativo: a exp vem de BaseExpFor
        public static readonly MonsterDefinition BoneWarden = new MonsterDefinition { Id = 17, Name = "Vigia Ossudo", Level = 124, Hp = 9600, MinDamage = 270, MaxDamage = 330, Defense = 118, AttackRate = 610, DefenseRate = 167, Experience = 8019, RespawnSeconds = 12, GoldDropMax = 18000, MoveSpeed = 3.4f };
        public static readonly MonsterDefinition WanderingShroud = new MonsterDefinition { Id = 18, Name = "Mortalha Errante", Level = 134, Hp = 11000, MinDamage = 300, MaxDamage = 360, Defense = 128, AttackRate = 660, DefenseRate = 181, Experience = 9412, RespawnSeconds = 12, GoldDropMax = 20000, MoveSpeed = 4.4f, Hover = true };
        public static readonly MonsterDefinition BoneButcher = new MonsterDefinition { Id = 19, Name = "Carniceiro de Ossos", Level = 144, Hp = 13800, MinDamage = 330, MaxDamage = 400, Defense = 145, AttackRate = 710, DefenseRate = 194, Experience = 10992, RespawnSeconds = 15, GoldDropMax = 23000, MoveSpeed = 2.4f, AttackInterval = 2.0f, AttackRange = 2.6f, Scale = 1.5f };
        public static readonly MonsterDefinition OssuaryPriest = new MonsterDefinition { Id = 20, Name = "Sacerdote Ossário", Level = 152, Hp = 13000, MinDamage = 360, MaxDamage = 430, Defense = 140, AttackRate = 750, DefenseRate = 205, Experience = 12312, RespawnSeconds = 13, GoldDropMax = 25000, MoveSpeed = 3.2f, AttackRange = 2.4f };
        public static readonly MonsterDefinition OssuaryArchcount = new MonsterDefinition { Id = 55, Name = "Arquiconde de Ossário", Level = 158, Hp = 160000, MinDamage = 380, MaxDamage = 470, Defense = 160, AttackRate = 780, DefenseRate = 215, Experience = 13304, RespawnSeconds = 300, GoldDropMax = 400000, MoveSpeed = 2.6f, AggroRange = 12f, AttackRange = 3.2f, AttackInterval = 1.9f, Scale = 2.2f, Boss = true, GuaranteedRunes = 4,
            SpecialDrops = new[] { 77, 78, 79, 80, 81, 82, 83, 607 } };

        // Pico da Geada Eterna (nível 160-200; design/gdd/map-frost-peak.md §3.2). Experience é informativo: a exp vem de BaseExpFor
        public static readonly MonsterDefinition BlizzardHarpy = new MonsterDefinition { Id = 21, Name = "Harpia da Nevasca", Level = 164, Hp = 14200, MinDamage = 400, MaxDamage = 480, Defense = 156, AttackRate = 810, DefenseRate = 221, Experience = 14432, RespawnSeconds = 12, GoldDropMax = 28000, MoveSpeed = 4.6f, Hover = true, AttackInterval = 1.2f };
        public static readonly MonsterDefinition PeakBrute = new MonsterDefinition { Id = 22, Name = "Brutamontes do Pico", Level = 174, Hp = 17700, MinDamage = 430, MaxDamage = 515, Defense = 172, AttackRate = 860, DefenseRate = 235, Experience = 16272, RespawnSeconds = 15, GoldDropMax = 31000, MoveSpeed = 2.4f, AttackInterval = 2.0f, AttackRange = 2.6f, Scale = 1.5f };
        public static readonly MonsterDefinition FrostHermit = new MonsterDefinition { Id = 23, Name = "Eremita da Geada", Level = 184, Hp = 16600, MinDamage = 460, MaxDamage = 550, Defense = 170, AttackRate = 910, DefenseRate = 248, Experience = 18338, RespawnSeconds = 13, GoldDropMax = 34000, MoveSpeed = 3.2f, AttackRange = 2.4f };
        public static readonly MonsterDefinition HibernalKnight = new MonsterDefinition { Id = 24, Name = "Cavaleiro Hibernal", Level = 194, Hp = 17800, MinDamage = 490, MaxDamage = 590, Defense = 190, AttackRate = 960, DefenseRate = 262, Experience = 20402, RespawnSeconds = 13, GoldDropMax = 37000, MoveSpeed = 3.6f };
        public static readonly MonsterDefinition EternalFrostQueen = new MonsterDefinition { Id = 56, Name = "Rainha da Geada Eterna", Level = 198, Hp = 280000, MinDamage = 520, MaxDamage = 640, Defense = 200, AttackRate = 980, DefenseRate = 267, Experience = 21284, RespawnSeconds = 300, GoldDropMax = 500000, MoveSpeed = 2.8f, AggroRange = 12f, AttackRange = 3.2f, AttackInterval = 1.9f, Scale = 2.2f, Hover = true, Boss = true, GuaranteedRunes = 4,
            SpecialDrops = new[] { 77, 78, 79, 80, 81, 82, 83, 607 } };

        // Dunas de Sal Rubro (nível 200-250; design/gdd/map-salt-dunes.md §3.2). Experience é informativo: a exp vem de BaseExpFor
        public static readonly MonsterDefinition SaltScorpion = new MonsterDefinition { Id = 25, Name = "Escorpião de Sal", Level = 206, Hp = 19200, MinDamage = 525, MaxDamage = 630, Defense = 192, AttackRate = 1020, DefenseRate = 278, Experience = 23104, RespawnSeconds = 12, GoldDropMax = 40000, MoveSpeed = 4.4f, AttackInterval = 1.2f };
        public static readonly MonsterDefinition SaltGiant = new MonsterDefinition { Id = 26, Name = "Gigante de Sal", Level = 218, Hp = 23700, MinDamage = 560, MaxDamage = 675, Defense = 203, AttackRate = 1080, DefenseRate = 294, Experience = 25974, RespawnSeconds = 15, GoldDropMax = 44000, MoveSpeed = 2.4f, AttackInterval = 2.0f, AttackRange = 2.6f, Scale = 1.5f };
        public static readonly MonsterDefinition ParchedNomad = new MonsterDefinition { Id = 27, Name = "Nômade Ressequido", Level = 230, Hp = 22100, MinDamage = 600, MaxDamage = 715, Defense = 214, AttackRate = 1140, DefenseRate = 311, Experience = 29012, RespawnSeconds = 13, GoldDropMax = 48000, MoveSpeed = 3.6f };
        public static readonly MonsterDefinition SandSeer = new MonsterDefinition { Id = 28, Name = "Vidente das Areias", Level = 242, Hp = 23500, MinDamage = 630, MaxDamage = 760, Defense = 225, AttackRate = 1200, DefenseRate = 327, Experience = 32218, RespawnSeconds = 13, GoldDropMax = 52000, MoveSpeed = 3.2f, AttackRange = 2.4f };
        public static readonly MonsterDefinition CrimsonSaltTyrant = new MonsterDefinition { Id = 57, Name = "Tirano de Sal Rubro", Level = 248, Hp = 490000, MinDamage = 660, MaxDamage = 800, Defense = 235, AttackRate = 1230, DefenseRate = 335, Experience = 33976, RespawnSeconds = 300, GoldDropMax = 650000, MoveSpeed = 2.6f, AggroRange = 12f, AttackRange = 3.2f, AttackInterval = 1.9f, Scale = 2.2f, Boss = true, GuaranteedRunes = 4,
            SpecialDrops = new[] { 84, 85, 86, 87, 88, 89, 90, 607 } };

        // Pântano Lúgubre (nível 250-300; design/gdd/map-gloom-marsh.md §3.2). Experience é informativo: a exp vem de BaseExpFor
        public static readonly MonsterDefinition GloomLeech = new MonsterDefinition { Id = 29, Name = "Sanguessuga Lúgubre", Level = 256, Hp = 25200, MinDamage = 675, MaxDamage = 810, Defense = 238, AttackRate = 1270, DefenseRate = 346, Experience = 36267, RespawnSeconds = 12, GoldDropMax = 56000, MoveSpeed = 4.2f, AttackInterval = 1.2f };
        public static readonly MonsterDefinition MireOgre = new MonsterDefinition { Id = 30, Name = "Ogro do Lodo", Level = 268, Hp = 30600, MinDamage = 710, MaxDamage = 855, Defense = 249, AttackRate = 1330, DefenseRate = 362, Experience = 39843, RespawnSeconds = 15, GoldDropMax = 60000, MoveSpeed = 2.4f, AttackInterval = 2.0f, AttackRange = 2.6f, Scale = 1.5f };
        public static readonly MonsterDefinition Lamenter = new MonsterDefinition { Id = 31, Name = "Lamentadora", Level = 280, Hp = 28100, MinDamage = 745, MaxDamage = 895, Defense = 260, AttackRate = 1390, DefenseRate = 378, Experience = 43587, RespawnSeconds = 13, GoldDropMax = 64000, MoveSpeed = 3.4f, Hover = true, AttackRange = 2.4f };
        public static readonly MonsterDefinition DrownedWarden = new MonsterDefinition { Id = 32, Name = "Guardião Afogado", Level = 292, Hp = 29500, MinDamage = 785, MaxDamage = 940, Defense = 272, AttackRate = 1450, DefenseRate = 394, Experience = 47499, RespawnSeconds = 13, GoldDropMax = 68000, MoveSpeed = 3.6f };
        public static readonly MonsterDefinition AncientDrowner = new MonsterDefinition { Id = 58, Name = "Afogador Ancestral", Level = 298, Hp = 860000, MinDamage = 800, MaxDamage = 970, Defense = 280, AttackRate = 1480, DefenseRate = 402, Experience = 49401, RespawnSeconds = 300, GoldDropMax = 850000, MoveSpeed = 2.6f, AggroRange = 12f, AttackRange = 3.2f, AttackInterval = 1.9f, Scale = 2.2f, Boss = true, GuaranteedRunes = 4,
            SpecialDrops = new[] { 84, 85, 86, 87, 88, 89, 90, 607 } };

        // Cidadela Partida (nível 300-400; design/gdd/map-broken-citadel.md §3.2). Experience é informativo: a exp vem de BaseExpFor
        public static readonly MonsterDefinition BrokenSentinel = new MonsterDefinition { Id = 33, Name = "Sentinela Partida", Level = 310, Hp = 31700, MinDamage = 837, MaxDamage = 1005, Defense = 288, AttackRate = 1540, DefenseRate = 419, Experience = 53559, RespawnSeconds = 12, GoldDropMax = 75000, MoveSpeed = 3.4f };
        public static readonly MonsterDefinition BlackEmberHound = new MonsterDefinition { Id = 34, Name = "Cão de Brasa Negra", Level = 330, Hp = 34100, MinDamage = 897, MaxDamage = 1075, Defense = 307, AttackRate = 1640, DefenseRate = 446, Experience = 60862, RespawnSeconds = 12, GoldDropMax = 80000, MoveSpeed = 4.6f, AttackInterval = 1.2f };
        public static readonly MonsterDefinition CrackedColossus = new MonsterDefinition { Id = 35, Name = "Colosso Rachado", Level = 350, Hp = 42000, MinDamage = 957, MaxDamage = 1150, Defense = 326, AttackRate = 1740, DefenseRate = 473, Experience = 68632, RespawnSeconds = 15, GoldDropMax = 86000, MoveSpeed = 2.4f, AttackInterval = 2.0f, AttackRange = 2.6f, Scale = 1.5f };
        public static readonly MonsterDefinition FacelessJudge = new MonsterDefinition { Id = 36, Name = "Juiz Sem Rosto", Level = 370, Hp = 38900, MinDamage = 1017, MaxDamage = 1220, Defense = 344, AttackRate = 1840, DefenseRate = 500, Experience = 76869, RespawnSeconds = 13, GoldDropMax = 92000, MoveSpeed = 3.2f, AttackRange = 2.4f };
        public static readonly MonsterDefinition RuptureHerald = new MonsterDefinition { Id = 37, Name = "Arauto da Ruptura", Level = 388, Hp = 41000, MinDamage = 1071, MaxDamage = 1285, Defense = 361, AttackRate = 1930, DefenseRate = 524, Experience = 84843, RespawnSeconds = 13, GoldDropMax = 98000, MoveSpeed = 4.0f, Hover = true };
        public static readonly MonsterDefinition BrokenKing = new MonsterDefinition { Id = 59, Name = "Rei Partido", Level = 398, Hp = 1_500_000, MinDamage = 1100, MaxDamage = 1330, Defense = 370, AttackRate = 1980, DefenseRate = 537, Experience = 89184, RespawnSeconds = 300, GoldDropMax = 1_200_000, MoveSpeed = 2.6f, AggroRange = 12f, AttackRange = 3.2f, AttackInterval = 1.9f, Scale = 2.3f, Boss = true, GuaranteedRunes = 4,
            SpecialDrops = new[] { 91, 92, 93, 94, 95, 96, 97, 610 } };

        // Vigília da Chama (evento, nível 150+; design/gdd/event-vigil.md §3.3). Não renascem; a exp vem de BaseExpFor
        public static readonly MonsterDefinition HungrySpark = new MonsterDefinition { Id = 38, Name = "Faísca Faminta", Level = 160, Hp = 13700, MinDamage = 387, MaxDamage = 465, Defense = 149, AttackRate = 790, DefenseRate = 216, Experience = 13707, RespawnSeconds = -1, GoldDropMax = 20000, MoveSpeed = 4.2f, Hover = true, AggroRange = 7f };
        public static readonly MonsterDefinition HollowCollier = new MonsterDefinition { Id = 39, Name = "Carvoeiro Oco", Level = 180, Hp = 16100, MinDamage = 447, MaxDamage = 536, Defense = 167, AttackRate = 890, DefenseRate = 243, Experience = 17520, RespawnSeconds = -1, GoldDropMax = 24000, MoveSpeed = 3.6f, AggroRange = 7f };
        public static readonly MonsterDefinition AshStoker = new MonsterDefinition { Id = 40, Name = "Atiçador de Cinzas", Level = 200, Hp = 18500, MinDamage = 507, MaxDamage = 608, Defense = 186, AttackRate = 990, DefenseRate = 270, Experience = 21800, RespawnSeconds = -1, GoldDropMax = 28000, MoveSpeed = 3.4f, AttackRange = 2.4f, AggroRange = 7f };
        public static readonly MonsterDefinition SlagBrute = new MonsterDefinition { Id = 41, Name = "Bruto de Escória", Level = 220, Hp = 24000, MinDamage = 567, MaxDamage = 680, Defense = 205, AttackRate = 1090, DefenseRate = 297, Experience = 26547, RespawnSeconds = -1, GoldDropMax = 32000, MoveSpeed = 2.6f, AttackInterval = 2.0f, AttackRange = 2.6f, Scale = 1.5f, AggroRange = 7f };
        public static readonly MonsterDefinition EmberDevourer = new MonsterDefinition { Id = 62, Name = "Devorador de Brasas", Level = 240, Hp = 240000, MinDamage = 630, MaxDamage = 760, Defense = 223, AttackRate = 1190, DefenseRate = 324, Experience = 31760, RespawnSeconds = -1, GoldDropMax = 400000, MoveSpeed = 2.6f, AggroRange = 9f, AttackRange = 3.2f, AttackInterval = 1.9f, Scale = 2.2f, Boss = true, GuaranteedRunes = 3 };

        // Ecos da Invocadora (aliados, temporários). Os números são a base; a força escala com a energia de quem invocou.
        public static readonly MonsterDefinition ShadowEcho = new MonsterDefinition { Id = 60, Name = "Eco Sombrio", Level = 1, Hp = 300, MinDamage = 10, MaxDamage = 16, Defense = 8, AttackRate = 60, DefenseRate = 15, RespawnSeconds = -1, MoveSpeed = 5.5f, AttackInterval = 1.2f, AttackRange = 2f, Hover = true, Aggressive = false };
        public static readonly MonsterDefinition LuminousEcho = new MonsterDefinition { Id = 61, Name = "Eco Luminoso", Level = 1, Hp = 700, MinDamage = 8, MaxDamage = 13, Defense = 20, AttackRate = 60, DefenseRate = 25, RespawnSeconds = -1, MoveSpeed = 5f, AttackInterval = 1.4f, AttackRange = 2.2f, Hover = true, Aggressive = false, Scale = 1.15f };

        public static readonly MonsterDefinition[] All = { MossSlime, AshWolf, Weaver, Wanderer, BasaltGolem, Ashling, AshHerald,
            PeatCrawler, ReedHag, DrownedGhoul, WispMoth, GlassSentinel, ObsidianSpider, GlassWraith, BlackGlassSovereign, ShadowEcho, LuminousEcho,
            FrostLynx, RimeWarden, FrozenRevenant, RimeSerpent, RiftShard, CrimsonFrostColossus,
            BoneWarden, WanderingShroud, BoneButcher, OssuaryPriest, OssuaryArchcount,
            BlizzardHarpy, PeakBrute, FrostHermit, HibernalKnight, EternalFrostQueen,
            SaltScorpion, SaltGiant, ParchedNomad, SandSeer, CrimsonSaltTyrant,
            GloomLeech, MireOgre, Lamenter, DrownedWarden, AncientDrowner,
            BrokenSentinel, BlackEmberHound, CrackedColossus, FacelessJudge, RuptureHerald, BrokenKing,
            HungrySpark, HollowCollier, AshStoker, SlagBrute, EmberDevourer };
        public static MonsterDefinition? Get(int id) => Array.Find(All, m => m.Id == id);
    }

    public enum MonsterState { Idle, Wander, Chase, Return }

    public sealed class Monster : ICombatant
    {
        public const float LeashRange = 16f;

        public int Id { get; }
        public MonsterDefinition Def { get; }
        public string Name => Def.Name;
        public int Level => Def.Level;
        public int Hp { get; set; }
        public int MaxHp => (int)(Def.Hp * Power);
        public bool IsDead => Hp <= 0;
        public float X { get; set; }
        public float Z { get; set; }
        public int MapId { get; set; } = 1;
        public float SpawnX, SpawnZ, WanderRadius = 5f;
        public float RespawnTimer;
        public MonsterState State = MonsterState.Idle;
        public int TargetId;              // id do personagem perseguido
        public float WanderX, WanderZ, StateTimer, AttackTimer;
        /// <summary>Contribuição de dano por personagem (para exp/loot).</summary>
        public readonly Dictionary<int, int> DamageBy = new Dictionary<int, int>();
        /// <summary>Monstros de evento não renascem: são removidos ao morrer.</summary>
        public bool Temporary => Def.RespawnSeconds < 0;
        /// <summary>Caminho do A* na perseguição/retorno (null = linha reta) e o destino para o qual foi calculado.</summary>
        public List<(float x, float z)>? Path;
        public float PathTx = float.NaN, PathTz = float.NaN;
        public double PathAt;
        /// <summary>Eco invocado: id do personagem dono (0 = monstro comum), quando some e multiplicador de força/vida.</summary>
        public int OwnerId;
        public double ExpiresAt;
        public float Power = 1f;
        /// <summary>Quantas vezes renasceu: renascer com o mesmo id muda a ficha do snapshot (ADR-0014 Decisão 5).</summary>
        public int Lives;
        public bool IsSummon => OwnerId != 0;
        /// <summary>
        /// Marcha de evento (Vigília da Chama): sem alvo, o monstro anda até (MarchX, MarchZ) em vez de vagar, e ao chegar a MarchStop
        /// metros ataca o ponto (o servidor decide o efeito). Perder o alvo volta à marcha, sem voltar ao ponto de origem nem curar.
        /// </summary>
        public bool Marching;
        public float MarchX, MarchZ, MarchStop;
        /// <summary>Maldições: lentidão até SlowUntil e dano por segundo até DotUntil (crédito para DotOwner).</summary>
        public int SlowPercent; public double SlowUntil;
        public int DotPerSecond, DotOwner; public double DotUntil, DotNext;
        public float SpeedFactor(double now) => now < SlowUntil ? 1f - SlowPercent / 100f : 1f;

        public Monster(int id, MonsterDefinition def, float x, float z)
        {
            Id = id; Def = def; X = SpawnX = WanderX = x; Z = SpawnZ = WanderZ = z; Hp = def.Hp;
        }

        public CombatStats GetCombatStats() => new CombatStats
        {
            Level = Def.Level, MinDamage = (int)(Def.MinDamage * Power), MaxDamage = (int)(Def.MaxDamage * Power),
            Defense = (int)(Def.Defense * Power), AttackRate = (int)(Def.AttackRate * Power), DefenseRate = (int)(Def.DefenseRate * Power)
        };

        public void Respawn()
        {
            Hp = Def.Hp; X = SpawnX; Z = SpawnZ; DamageBy.Clear(); Lives++;
            State = MonsterState.Idle; TargetId = 0; StateTimer = 1f; Path = null;
        }

        /// <summary>Move em direção a (tx,tz) por no máximo speed*dt. Retorna true se chegou.</summary>
        public bool StepTowards(float tx, float tz, float speed, float dt, float stopAt = 0.05f)
        {
            float dx = tx - X, dz = tz - Z;
            float d = (float)Math.Sqrt(dx * dx + dz * dz);
            if (d <= stopAt) return true;
            float step = Math.Min(speed * dt, d - stopAt);
            X += dx / d * step; Z += dz / d * step;
            return d - step <= stopAt + 0.001f;
        }

        public int TopDamager()
        {
            int best = 0, id = 0;
            foreach (var kv in DamageBy) if (kv.Value > best) { best = kv.Value; id = kv.Key; }
            return id;
        }
    }
}
