using System;
using Kezor.Core.Characters;

namespace Kezor.Core.Combat
{
    public sealed class CombatStats
    {
        public int Level;
        public int MinDamage, MaxDamage, MinMagic, MaxMagic;
        public int Defense, AttackRate, DefenseRate;
        /// <summary>Herói: soma da defesa (AGI + itens + bônus) antes de dividir por 2 (a Defense final do MU é a metade).</summary>
        public int DefenseBase;
        public int CriticalChancePercent, SurgeChancePercent, DamageReductionPercent;
        /// <summary>Dano a mais em % (asas).</summary>
        public int DamageBonusPercent;
        /// <summary>Opções excelentes: recupera vida/mana ao matar (máx/8 por opção), reflete % do dano, +% de zen.</summary>
        public int LifeOnKill, ManaOnKill, ReflectPercent, ZenBonusPercent;
        /// <summary>Velocidade de ataque (MU) e multiplicador das skills da classe.</summary>
        public int AttackSpeed;
        public float SkillMultiplier = 1f;
        /// <summary>Herói (PvP usa o Escudo; o fator 0,3 de "taxa de defesa maior" só vale contra monstros).</summary>
        public bool IsPlayer;
    }

    /// <summary>Quem tem Escudo (heróis): em golpes de jogadores, 90% vai no escudo e o resto na vida (SD do MU).</summary>
    public interface IShieldBearer
    {
        /// <summary>Absorve a parte do escudo e devolve o que vai para a vida.</summary>
        int AbsorbShield(int damage, bool fromPlayer);
    }

    public interface ICombatant
    {
        int Id { get; }
        string Name { get; }
        int Level { get; }
        int Hp { get; set; }
        int MaxHp { get; }
        bool IsDead { get; }
        float X { get; }
        float Z { get; }
        /// <summary>Mapa onde está (1 = Vale de Brasalume).</summary>
        int MapId { get; }
        CombatStats GetCombatStats();
    }

    /// <summary>Miss, Normal, Critical (dano máximo, via Sorte), Surge (dano máximo +20%, via opção Ascendente), Combo,
    /// Dot (tique de dano contínuo da chaga). O número vai no protocolo: os novos vão sempre no fim.</summary>
    public enum HitType { Miss, Normal, Critical, Surge, Combo, Dot }

    public struct HitResult
    {
        public HitType Type;
        public int Damage;
        public bool Killed;
        public override string ToString() => Type == HitType.Miss ? "MISS" : $"{Type}:{Damage}{(Killed ? ":KILL" : "")}";
    }

    /// <summary>Tipo de skill: dano no alvo, buff em si mesmo, estandarte (aura de grupo no chão), invocação, cura ou provocação
    /// (os monstros em volta passam a atacar o herói). Os novos vão sempre no fim.</summary>
    public enum SkillKind { Damage, SelfBuff, Banner, Summon, Heal, Taunt }

    /// <summary>Efeito de buff/aura: % de dano, defesa (pontos) + taxa de defesa (%), % de velocidade ou dano fixo a mais.
    /// Os novos vão sempre no fim (o número vai no protocolo).</summary>
    public enum BuffKind { None, Damage, Defense, Speed, FlatDamage }

    /// <summary>
    /// De onde vem a skill (como no MU): <see cref="Innate"/> a classe já nasce sabendo; <see cref="Book"/> aprende usando o
    /// orbe/pergaminho da skill (some ao usar, a skill fica para sempre); <see cref="Weapon"/> vem da arma (ou escudo) com a
    /// opção Skill enquanto ela está equipada.
    /// </summary>
    public enum SkillSource { Innate, Book, Weapon }

    public sealed class SkillDefinition
    {
        public int Id;
        public string Name = "";
        public string Description = "";
        public ClassMask Classes = ClassMask.All;
        public SkillSource Source = SkillSource.Book;
        public int ManaCost;
        /// <summary>AG (Vigor) gasto a cada uso. Cada skill tem o seu, como no MU (a maioria das magias não gasta AG).</summary>
        public int AgCost;
        /// <summary>"Dano da skill" do MU: soma de dano a dano × 1,5 ao dano base, depois multiplica pela classe.</summary>
        public int FlatDamage;
        /// <summary>Multiplicador final do golpe (%): 100 em todas, menos nas de vários golpes (cada golpe leva uma parte).</summary>
        public int DamagePercent = 100;
        public bool Magic;
        /// <summary>Alcance em unidades do mundo. 0 = usa o alcance básico da classe.</summary>
        public float Range;
        /// <summary>Raio de área em volta do alvo (0 = alvo único).</summary>
        public float AreaRadius;
        /// <summary>Requisitos (os do orbe/pergaminho no MU): valem para aprender e para usar.</summary>
        public int ReqLevel = 1;
        public int ReqEnergy, ReqStrength, ReqAgility;
        /// <summary>Comando exigido (só skills do Comandante; requisito de Liderança da skill equivalente do MU, conferido no OpenMU).</summary>
        public int ReqCommand;
        /// <summary>Orbe/pergaminho: nível mínimo do monstro que o deixa cair e o valor em ouro (o do MU).
        /// Os de nível de drop até <see cref="SkillCatalog.ShopDropLevel"/> também são vendidos na loja da vila.</summary>
        public int BookDropLevel, BookPrice;
        /// <summary>Conta para a sequência de combo do Guardião.</summary>
        public bool ComboStarter;
        /// <summary>Lâmina Arcana: o dano soma o físico e o mágico.</summary>
        public bool Hybrid;
        public SkillKind Kind = SkillKind.Damage;
        public BuffKind Buff;
        /// <summary>Valor do buff/aura (% ou pontos) e duração (s). Estandartes: raio = AuraRadius.</summary>
        public int BuffValue;
        /// <summary>Buff que cresce com a energia: + ENE / BuffEnergyDiv (0 = não cresce). Ex.: escudo do bosque = 2 + ENE/8.</summary>
        public int BuffEnergyDiv;
        /// <summary>O buff também vale para o grupo que estiver no raio <see cref="AuraRadius"/> (buffs do Patrulheiro).</summary>
        public bool PartyBuff;
        public float Duration;
        public float AuraRadius = 6f;
        /// <summary>Recarga própria da skill (s), além do intervalo entre golpes.</summary>
        public float Cooldown;
        /// <summary>Maldições: lentidão (%) e dano ao longo do tempo (% do dano mágico por segundo).</summary>
        public int SlowPercent;
        public float SlowSeconds;
        public int DotPercent;
        public float DotSeconds;
        /// <summary>Golpes por uso (Rajada de Punhos).</summary>
        public int Hits = 1;
        /// <summary>Invocação: id do MonsterDefinition do eco e quantos podem existir ao mesmo tempo.</summary>
        public int SummonId;
        public int MaxSummons = 2;
        /// <summary>Buff de dano extra junto do buff principal (Passo da Chama: velocidade + dano).</summary>
        public int ExtraDamageBuff;
        /// <summary>Skill de profissão (Direção 2.0): só quem chegou a este ofício (1–3) no caminho <see cref="ProfessionPath"/> tem.
        /// 0 = skill da classe de base.</summary>
        public int ProfessionTier, ProfessionPath;
        /// <summary>Cura: todos do grupo ao alcance (em vez do mais ferido).</summary>
        public bool PartyHeal;
        public bool NeedsTarget => Kind == SkillKind.Damage;
        /// <summary>AG gasto (nome antigo, usado pela HUD e pelos testes).</summary>
        public int VigorCost => Id == 0 ? 0 : AgCost;

        /// <summary>
        /// Valor do estandarte do Comandante (classes-and-attributes.md §3.4). O bônus do MU para a skill equivalente
        /// (Aumento de Dano Crítico do Dark Lord, conferido no OpenMU) é <c>COM/25 + ENE/30</c>; aqui ele entra dividido por
        /// 4 no dano (%), por 2 na defesa e por 10 na velocidade (%), com teto, porque o Comando vai até 32 767.
        /// </summary>
        /// <example><code>SkillDefinition.BannerValue(BuffKind.Damage, 15, command: 1500, energy: 800) // 15 + (60 + 26) / 4 = 36</code></example>
        public static int BannerValue(BuffKind kind, int baseValue, int command, int energy)
        {
            int mu = command / 25 + energy / 30;
            return kind switch
            {
                BuffKind.Damage => System.Math.Min(BannerDamageCap, baseValue + mu / 4),
                BuffKind.Speed => System.Math.Min(BannerSpeedCap, baseValue + mu / 10),
                _ => System.Math.Min(BannerDefenseCap, baseValue + mu / 2),
            };
        }
        /// <summary>Tetos dos estandartes: dano +50%, defesa +100, velocidade +35%.</summary>
        public const int BannerDamageCap = 50, BannerDefenseCap = 100, BannerSpeedCap = 35;

        /// <summary>Valor do buff para quem tem esta energia.</summary>
        public int BuffValueFor(int energy) => BuffValue + (BuffEnergyDiv > 0 ? energy / BuffEnergyDiv : 0);

        /// <summary>Texto dos requisitos ("nível 80 · energia 160"); vazio se não houver.</summary>
        public string RequirementText()
        {
            var r = new System.Collections.Generic.List<string>();
            if (ReqLevel > 1) r.Add($"nível {ReqLevel}");
            if (ReqStrength > 0) r.Add($"força {ReqStrength}");
            if (ReqAgility > 0) r.Add($"agilidade {ReqAgility}");
            if (ReqEnergy > 0) r.Add($"energia {ReqEnergy}");
            if (ReqCommand > 0) r.Add($"comando {ReqCommand}");
            return string.Join(" · ", r);
        }

        /// <summary>O que falta para usar/aprender ("" = tem tudo). Atributos totais, como no MU.</summary>
        public string MissingRequirement(int level, Attributes stats)
        {
            if (level < ReqLevel) return $"requer nível {ReqLevel}";
            if (stats.Strength < ReqStrength) return $"requer força {ReqStrength}";
            if (stats.Agility < ReqAgility) return $"requer agilidade {ReqAgility}";
            if (stats.Energy < ReqEnergy) return $"requer energia {ReqEnergy}";
            if (stats.Command < ReqCommand) return $"requer comando {ReqCommand}";
            return "";
        }
    }

    /// <summary>
    /// Skills originais de Kezor. Os números (dano, mana, AG, requisitos, nível de drop e preço do orbe/pergaminho) seguem
    /// os da skill equivalente do MU Online (conferidos no OpenMU); a tabela completa está em docs/MECANICAS_MU.md (seção 10).
    /// As poucas skills sem equivalente no MU (estandartes, Lâmina Ressonante, Passo da Chama) mantêm os números do Kezor e
    /// gastam <see cref="SkillCatalog.KezorAgCost"/> de AG.
    /// </summary>
    public static class SkillCatalog
    {
        /// <summary>AG das skills próprias do Kezor (sem equivalente no MU).</summary>
        public const int KezorAgCost = 6;
        /// <summary>Orbes/pergaminhos com nível de drop até este valor também são vendidos na loja (como os do MU nas cidades).</summary>
        public const int ShopDropLevel = 20;
        /// <summary>Atalhos de skill (teclas 1–9 e 0).</summary>
        public const int BarSize = 10;
        /// <summary>Id do item orbe/pergaminho de uma skill = BookIdBase + id da skill.</summary>
        public const int BookIdBase = 3000;

        public static readonly SkillDefinition BasicAttack = new SkillDefinition { Id = 0, Name = "Ataque", Description = "Ataque básico com a arma equipada.", Source = SkillSource.Innate };
        public static readonly SkillDefinition[] All =
        {
            BasicAttack,
            // ---------------------------------------------------------------- Guardião Rúnico (papel do Dark Knight)
            new SkillDefinition { Id = 1, Name = "Corte Rúnico", Description = "Estocada que inflama as runas da lâmina.", Classes = ClassMask.Warden, Source = SkillSource.Innate, ManaCost = 8, FlatDamage = 15, Range = 2.6f, ComboStarter = true },
            new SkillDefinition { Id = 2, Name = "Ciclone de Aço", Description = "Giro que atinge todos à volta.", Classes = ClassMask.Warden, ManaCost = 10, AgCost = 10, Range = 2.6f, AreaRadius = 3f, ReqLevel = 80, BookDropLevel = 47, BookPrice = 29_000, ComboStarter = true },
            new SkillDefinition { Id = 34, Name = "Estocada Mortal", Description = "Estocada funda que também fere quem está colado no alvo.", Classes = ClassMask.Warden, ManaCost = 15, AgCost = 12, FlatDamage = 70, Range = 2.6f, AreaRadius = 1.5f, ReqLevel = 160, BookDropLevel = 72, BookPrice = 85_000, ComboStarter = true },
            new SkillDefinition { Id = 35, Name = "Fúria Rúnica", Description = "Golpe no chão que racha a terra em volta do alvo.", Classes = ClassMask.Warden, ManaCost = 25, AgCost = 20, FlatDamage = 60, Range = 3f, AreaRadius = 3.5f, ReqLevel = 170, BookDropLevel = 78, BookPrice = 150_000, ComboStarter = true },

            // ---------------------------------------------------------------- Arcanista do Véu (papel do Dark Wizard)
            new SkillDefinition { Id = 3, Name = "Dardo Etéreo", Description = "Projétil de energia do Véu.", Classes = ClassMask.Arcanist, Source = SkillSource.Innate, ManaCost = 1, FlatDamage = 3, Magic = true, Range = 7.5f },
            new SkillDefinition { Id = 36, Name = "Centelha Rubra", Description = "Bola de fogo pequena e barata.", Classes = ClassMask.Arcanist, ManaCost = 3, FlatDamage = 8, Magic = true, Range = 7.5f, ReqEnergy = 40, BookDropLevel = 5, BookPrice = 300 },
            new SkillDefinition { Id = 37, Name = "Onda do Véu", Description = "Onda de força que corre pelo chão até o alvo.", Classes = ClassMask.Arcanist, ManaCost = 5, FlatDamage = 14, Magic = true, Range = 7.5f, ReqEnergy = 56, BookDropLevel = 9, BookPrice = 1_100 },
            new SkillDefinition { Id = 38, Name = "Raio do Véu", Description = "Raio que cai do céu sobre o alvo.", Classes = ClassMask.Arcanist, ManaCost = 15, FlatDamage = 17, Magic = true, Range = 7.5f, ReqEnergy = 72, BookDropLevel = 13, BookPrice = 3_000 },
            new SkillDefinition { Id = 39, Name = "Queda de Astro", Description = "Uma pedra em brasa despenca no alvo.", Classes = ClassMask.Arcanist, ManaCost = 12, FlatDamage = 21, Magic = true, Range = 7.5f, ReqEnergy = 104, BookDropLevel = 21, BookPrice = 11_000 },
            new SkillDefinition { Id = 4, Name = "Chuva de Brasas", Description = "Brasas caem numa área em volta do alvo.", Classes = ClassMask.Arcanist, ManaCost = 50, FlatDamage = 25, Magic = true, Range = 8f, AreaRadius = 3.5f, ReqEnergy = 160, BookDropLevel = 35, BookPrice = 21_000 },
            new SkillDefinition { Id = 40, Name = "Tormenta Espiral", Description = "Redemoinho de vento cortante em área.", Classes = ClassMask.Arcanist, ManaCost = 60, FlatDamage = 35, Magic = true, Range = 8f, AreaRadius = 3.5f, ReqEnergy = 180, BookDropLevel = 40, BookPrice = 25_000 },
            new SkillDefinition { Id = 41, Name = "Espíritos do Véu", Description = "Espíritos uivantes varrem uma área grande.", Classes = ClassMask.Arcanist, ManaCost = 90, FlatDamage = 45, Magic = true, Range = 7f, AreaRadius = 4.5f, ReqEnergy = 220, BookDropLevel = 50, BookPrice = 35_000 },
            new SkillDefinition { Id = 42, Name = "Fornalha do Véu", Description = "Anel de fogo que explode em volta do alvo.", Classes = ClassMask.Arcanist, ManaCost = 160, FlatDamage = 120, Magic = true, Range = 5f, AreaRadius = 4f, ReqEnergy = 260, BookDropLevel = 60, BookPrice = 60_000 },

            // ---------------------------------------------------------------- Patrulheiro Selvagem (papel da Fairy Elf)
            new SkillDefinition { Id = 5, Name = "Disparo Perfurante", Description = "Flecha pesada que atravessa armaduras.", Classes = ClassMask.Ranger, Source = SkillSource.Innate, ManaCost = 5, FlatDamage = 10, Range = 8.5f },
            new SkillDefinition { Id = 6, Name = "Saraivada", Description = "Três flechas de uma vez numa área (arco com Skill).", Classes = ClassMask.Ranger, Source = SkillSource.Weapon, ManaCost = 5, Range = 8.5f, AreaRadius = 3f },
            new SkillDefinition { Id = 47, Name = "Cura", Description = "Cura 5 + energia/5 de vida no aliado mais ferido do grupo a até 6 m (ou em você).", Classes = ClassMask.Ranger, ManaCost = 20, Kind = SkillKind.Heal, BuffValue = 5, BuffEnergyDiv = 5, Range = 6f, ReqEnergy = 52, BookDropLevel = 8, BookPrice = 800 },
            new SkillDefinition { Id = 45, Name = "Casca do Bosque", Description = "Você e o grupo por perto ganham 2 + energia/8 de defesa por 60 s.", Classes = ClassMask.Ranger, ManaCost = 30, Kind = SkillKind.SelfBuff, Buff = BuffKind.Defense, BuffValue = 2, BuffEnergyDiv = 8, PartyBuff = true, AuraRadius = 8f, Duration = 60f, ReqEnergy = 72, BookDropLevel = 13, BookPrice = 3_000 },
            new SkillDefinition { Id = 46, Name = "Fúria do Bosque", Description = "Você e o grupo por perto ganham 3 + energia/7 de dano por 60 s.", Classes = ClassMask.Ranger, ManaCost = 40, Kind = SkillKind.SelfBuff, Buff = BuffKind.FlatDamage, BuffValue = 3, BuffEnergyDiv = 7, PartyBuff = true, AuraRadius = 8f, Duration = 60f, ReqEnergy = 92, BookDropLevel = 18, BookPrice = 7_000 },
            new SkillDefinition { Id = 43, Name = "Flecha Trespassante", Description = "Flecha que atravessa a fila de inimigos atrás do alvo.", Classes = ClassMask.Ranger, ManaCost = 7, AgCost = 9, FlatDamage = 70, Range = 8.5f, AreaRadius = 2f, ReqLevel = 130, BookDropLevel = 64, BookPrice = 72_000 },
            new SkillDefinition { Id = 44, Name = "Flecha de Geada", Description = "Flecha gelada que deixa o alvo 50% mais lento por 3 s.", Classes = ClassMask.Ranger, ManaCost = 10, AgCost = 12, FlatDamage = 105, Range = 8.5f, SlowPercent = 50, SlowSeconds = 3f, ReqAgility = 646, BookDropLevel = 81, BookPrice = 195_000 },

            // ---------------------------------------------------------------- Lâmina Arcana (papel do Magic Gladiator; dano híbrido)
            new SkillDefinition { Id = 10, Name = "Fio Encantado", Description = "Corte com a lâmina tomada de runas.", Classes = ClassMask.Bladeweaver, Source = SkillSource.Innate, ManaCost = 6, FlatDamage = 12, Range = 2.6f, Hybrid = true },
            new SkillDefinition { Id = 11, Name = "Onda Arcana", Description = "Onda curta de energia que atinge tudo em volta do alvo.", Classes = ClassMask.Bladeweaver, Source = SkillSource.Innate, ManaCost = 15, Range = 4f, AreaRadius = 2.5f, Hybrid = true },
            new SkillDefinition { Id = 12, Name = "Lâmina Ressonante", Description = "Encanta a espada: +15% de dano por 15 s.", Classes = ClassMask.Bladeweaver, ManaCost = 20, AgCost = KezorAgCost, Kind = SkillKind.SelfBuff, Buff = BuffKind.Damage, BuffValue = 15, Duration = 15f, Cooldown = 20f, ReqLevel = 10, BookDropLevel = 10, BookPrice = 8_000 },
            new SkillDefinition { Id = 13, Name = "Corte Estelar", Description = "Golpe em espiral que rasga com luz das estrelas.", Classes = ClassMask.Bladeweaver, ManaCost = 20, AgCost = 15, FlatDamage = 75, Range = 2.6f, Hybrid = true, ReqLevel = 20, BookDropLevel = 20, BookPrice = 30_000 },
            new SkillDefinition { Id = 14, Name = "Maré de Lâminas", Description = "Redemoinho de lâminas em brasa em área.", Classes = ClassMask.Bladeweaver, ManaCost = 15, AgCost = 20, FlatDamage = 80, Range = 3f, AreaRadius = 3.5f, Hybrid = true, ReqStrength = 596, BookDropLevel = 60, BookPrice = 51_000 },
            new SkillDefinition { Id = 15, Name = "Eclipse da Lâmina", Description = "Corte devastador que deixa o alvo lento.", Classes = ClassMask.Bladeweaver, ManaCost = 20, AgCost = 25, FlatDamage = 140, Range = 2.6f, Hybrid = true, SlowPercent = 30, SlowSeconds = 3f, ReqLevel = 220, BookDropLevel = 100, BookPrice = 380_000 },

            // ---------------------------------------------------------------- Comandante do Estandarte (papel do Dark Lord)
            new SkillDefinition { Id = 16, Name = "Estocada de Lança", Description = "Estocada longa com a lança.", Classes = ClassMask.Commander, Source = SkillSource.Innate, ManaCost = 10, FlatDamage = 10, Range = 3.1f },
            new SkillDefinition { Id = 17, Name = "Estandarte da Fúria", Description = "Finca um estandarte: o grupo perto dele causa +15% de dano, mais 1% a cada 100 de comando e a cada 120 de energia (até +50%).", Classes = ClassMask.Commander, ManaCost = 50, AgCost = 50, Kind = SkillKind.Banner, Buff = BuffKind.Damage, BuffValue = 15, Duration = 20f, Cooldown = 6f, ReqEnergy = 102, ReqCommand = 300, BookDropLevel = 82, BookPrice = 220_000 },
            new SkillDefinition { Id = 18, Name = "Ordem: Investida!", Description = "Ordem de ataque: explosão no alvo que pega quem está do lado.", Classes = ClassMask.Commander, ManaCost = 25, FlatDamage = 100, Range = 3.1f, AreaRadius = 1.5f, ReqEnergy = 79, BookDropLevel = 74, BookPrice = 115_000 },
            new SkillDefinition { Id = 19, Name = "Estandarte da Muralha", Description = "Finca um estandarte: o grupo perto dele ganha +20 de defesa (e metade disso em % de taxa de defesa), mais 1 a cada 50 de comando e a cada 60 de energia (até +100).", Classes = ClassMask.Commander, ManaCost = 25, AgCost = KezorAgCost, Kind = SkillKind.Banner, Buff = BuffKind.Defense, BuffValue = 20, Duration = 20f, Cooldown = 6f, ReqLevel = 20, BookDropLevel = 20, BookPrice = 30_000 },
            new SkillDefinition { Id = 20, Name = "Estandarte do Vento", Description = "Finca um estandarte: o grupo perto dele anda 20% mais rápido, mais 1% a cada 250 de comando e a cada 300 de energia (até +35%).", Classes = ClassMask.Commander, ManaCost = 25, AgCost = KezorAgCost, Kind = SkillKind.Banner, Buff = BuffKind.Speed, BuffValue = 20, Duration = 20f, Cooldown = 6f, ReqLevel = 40, BookDropLevel = 40, BookPrice = 60_000 },
            new SkillDefinition { Id = 21, Name = "Ordem: Cerco de Ferro", Description = "Ordem de cerco: dano em área grande e lentidão.", Classes = ClassMask.Commander, ManaCost = 45, AgCost = 10, FlatDamage = 130, Range = 3.1f, AreaRadius = 4f, SlowPercent = 25, SlowSeconds = 3f, ReqEnergy = 150, ReqCommand = 70, BookDropLevel = 102, BookPrice = 300_000 },

            // ---------------------------------------------------------------- Invocadora de Ecos (papel da Summoner)
            new SkillDefinition { Id = 22, Name = "Sussurro do Eco", Description = "Um sussurro cortante de longe.", Classes = ClassMask.Invoker, Source = SkillSource.Innate, ManaCost = 4, FlatDamage = 8, Magic = true, Range = 7f },
            new SkillDefinition { Id = 23, Name = "Eco Sombrio", Description = "Chama um eco que luta por você por 30 s (até 2).", Classes = ClassMask.Invoker, ManaCost = 40, Kind = SkillKind.Summon, SummonId = 60, Duration = 30f, Cooldown = 4f, MaxSummons = 2, ReqEnergy = 45, BookDropLevel = 3, BookPrice = 150 },
            new SkillDefinition { Id = 24, Name = "Maldição do Peso", Description = "Gelo que deixa o alvo 40% mais lento por 5 s.", Classes = ClassMask.Invoker, ManaCost = 38, FlatDamage = 10, Magic = true, Range = 7f, SlowPercent = 40, SlowSeconds = 5f, ReqEnergy = 120, BookDropLevel = 25, BookPrice = 14_000 },
            new SkillDefinition { Id = 25, Name = "Chaga Ecoante", Description = "Ferida que corrói: dano agora e a cada segundo por 6 s.", Classes = ClassMask.Invoker, ManaCost = 50, FlatDamage = 35, Magic = true, Range = 7f, DotPercent = 30, DotSeconds = 6f, ReqEnergy = 150, BookDropLevel = 35, BookPrice = 100_000 },
            new SkillDefinition { Id = 26, Name = "Eco Luminoso", Description = "Chama um eco guardião mais resistente por 30 s (até 2).", Classes = ClassMask.Invoker, ManaCost = 70, Kind = SkillKind.Summon, SummonId = 61, Duration = 30f, Cooldown = 4f, MaxSummons = 2, ReqEnergy = 170, BookDropLevel = 30, BookPrice = 10_000 },
            new SkillDefinition { Id = 27, Name = "Coro dos Ecos", Description = "Coro de vozes em área que deixa uma chaga.", Classes = ClassMask.Invoker, ManaCost = 110, AgCost = 10, FlatDamage = 65, Magic = true, Range = 7f, AreaRadius = 4f, DotPercent = 20, DotSeconds = 4f, ReqEnergy = 99, ReqLevel = 80, BookDropLevel = 80, BookPrice = 200_000 },

            // ---------------------------------------------------------------- Punho de Brasa (papel do Rage Fighter; cada golpe conta para o Fluxo)
            new SkillDefinition { Id = 28, Name = "Jab de Brasa", Description = "Quatro jabs curtos e rápidos.", Classes = ClassMask.EmberFist, Source = SkillSource.Innate, ManaCost = 9, Range = 2f, Hits = 4 },
            new SkillDefinition { Id = 29, Name = "Gancho Ígneo", Description = "Dois ganchos que levantam faíscas.", Classes = ClassMask.EmberFist, Source = SkillSource.Innate, ManaCost = 9, Range = 2f, Hits = 2 },
            new SkillDefinition { Id = 30, Name = "Passo da Chama", Description = "+15% de dano e +25% de velocidade por 10 s.", Classes = ClassMask.EmberFist, ManaCost = 15, AgCost = KezorAgCost, Kind = SkillKind.SelfBuff, Buff = BuffKind.Speed, BuffValue = 25, ExtraDamageBuff = 15, Duration = 10f, Cooldown = 15f, ReqLevel = 10, BookDropLevel = 10, BookPrice = 8_000 },
            new SkillDefinition { Id = 31, Name = "Rajada de Punhos", Description = "Quatro socos seguidos em corrente.", Classes = ClassMask.EmberFist, ManaCost = 15, AgCost = 20, FlatDamage = 4, Range = 2.5f, Hits = 4, ReqLevel = 150, BookDropLevel = 80, BookPrice = 175_000 },
            new SkillDefinition { Id = 32, Name = "Coluna de Cinzas", Description = "Quatro golpes no chão que erguem cinzas em volta do alvo.", Classes = ClassMask.EmberFist, ManaCost = 50, AgCost = 30, FlatDamage = 40, Range = 2.5f, AreaRadius = 2.5f, Hits = 4, ReqLevel = 150, BookDropLevel = 90, BookPrice = 265_000 },
            new SkillDefinition { Id = 33, Name = "Fúria do Núcleo", Description = "Um soco com todo o calor do núcleo.", Classes = ClassMask.EmberFist, ManaCost = 100, AgCost = 100, FlatDamage = 50, Range = 2.5f, ReqLevel = 200, BookDropLevel = 100, BookPrice = 345_000 },

            // ---------------------------------------------------------------- Skills de profissão (Direção 2.0, racas-e-profissoes.md §3.4)
            new SkillDefinition { Id = 60, Name = "Badalada Curativa", Description = "O sino fecha feridas: cura 30 + energia/3 no aliado do grupo mais ferido a até 8 m.", Classes = ClassMask.Invoker, Source = SkillSource.Innate, ProfessionTier = 1, ProfessionPath = 1, ManaCost = 25, Kind = SkillKind.Heal, BuffValue = 30, BuffEnergyDiv = 3, Range = 8f, Cooldown = 1.5f },
            new SkillDefinition { Id = 61, Name = "Coro da Aurora", Description = "Badaladas que curam 20 + energia/4 em todo o grupo a até 10 m.", Classes = ClassMask.Invoker, Source = SkillSource.Innate, ProfessionTier = 2, ProfessionPath = 1, ManaCost = 60, Kind = SkillKind.Heal, PartyHeal = true, BuffValue = 20, BuffEnergyDiv = 4, Range = 10f, Cooldown = 6f },
            new SkillDefinition { Id = 62, Name = "Grito de Reunião", Description = "O grupo a até 10 m ganha +15 de defesa por 30 s.", Classes = ClassMask.Commander, Source = SkillSource.Innate, ProfessionTier = 1, ProfessionPath = 1, ManaCost = 40, Kind = SkillKind.SelfBuff, Buff = BuffKind.Defense, BuffValue = 15, PartyBuff = true, AuraRadius = 10f, Duration = 30f, Cooldown = 20f },
            new SkillDefinition { Id = 63, Name = "Desafio Rúnico", Description = "Os monstros a até 6 m deixam o grupo e atacam você.", Classes = ClassMask.Warden, Source = SkillSource.Innate, ProfessionTier = 1, ProfessionPath = 1, ManaCost = 15, Kind = SkillKind.Taunt, AreaRadius = 6f, Cooldown = 8f },

            // ---------------------------------------------------------------- Skills de arma (opção Skill do item, enquanto equipado)
            new SkillDefinition { Id = 50, Name = "Golpe Descendente", Description = "Golpe de cima para baixo (espada ou manoplas com Skill).", Classes = ClassMask.Warden | ClassMask.Bladeweaver | ClassMask.Commander | ClassMask.EmberFist, Source = SkillSource.Weapon, ManaCost = 9, Range = 2.6f, ComboStarter = true },
            new SkillDefinition { Id = 51, Name = "Talho Ascendente", Description = "Golpe de baixo para cima (machado com Skill).", Classes = ClassMask.Warden | ClassMask.Bladeweaver | ClassMask.Commander, Source = SkillSource.Weapon, ManaCost = 8, Range = 2.6f, ComboStarter = true },
            new SkillDefinition { Id = 52, Name = "Arremetida", Description = "Avanço com a ponta da arma (lança com Skill).", Classes = ClassMask.Warden | ClassMask.Bladeweaver | ClassMask.Commander, Source = SkillSource.Weapon, ManaCost = 9, Range = 3.1f, ComboStarter = true },
            new SkillDefinition { Id = 53, Name = "Postura de Escudo", Description = "Firma o escudo: +20 de defesa por 10 s (escudo com Skill).", Classes = ClassMask.Warden | ClassMask.Bladeweaver | ClassMask.Commander, Source = SkillSource.Weapon, ManaCost = 30, Kind = SkillKind.SelfBuff, Buff = BuffKind.Defense, BuffValue = 20, Duration = 10f, Cooldown = 10f },
            new SkillDefinition { Id = 54, Name = "Redemoinho do Vórtice", Description = "A Lâmina do Vórtice gira e puxa tudo em volta.", Classes = ClassMask.All, Source = SkillSource.Weapon, ManaCost = 10, AgCost = 10, FlatDamage = 20, Range = 2.6f, AreaRadius = 3f },
        };

        public static SkillDefinition? Find(int id) => Array.Find(All, s => s.Id == id);
        public static float RangeOf(SkillDefinition s, CharacterClass c) => s.Range > 0 ? s.Range : ClassDefinition.Get(c).BasicRange;

        /// <summary>Skills próprias da classe (sem as de arma), na ordem do catálogo.</summary>
        public static System.Collections.Generic.IEnumerable<SkillDefinition> ForClass(CharacterClass c)
        {
            var mask = ClassDefinition.MaskOf(c);
            foreach (var s in All) if (s.Id != 0 && s.Source != SkillSource.Weapon && s.ProfessionTier == 0 && (s.Classes & mask) != 0) yield return s;
        }

        /// <summary>Skill que uma arma/escudo com a opção Skill dá (0 = nenhuma), pelo tipo do item, como no MU.</summary>
        public static int WeaponSkillOf(Kezor.Core.Items.ItemKind kind) => kind switch
        {
            Kezor.Core.Items.ItemKind.Sword => 50,
            Kezor.Core.Items.ItemKind.Gauntlet => 50,
            Kezor.Core.Items.ItemKind.Axe => 51,
            Kezor.Core.Items.ItemKind.Lance => 52,
            Kezor.Core.Items.ItemKind.Shield => 53,
            Kezor.Core.Items.ItemKind.Bow => 6,
            _ => 0,   // cajados, tomos: no MU as armas de magia não têm skill
        };

        /// <summary>Nome do item que ensina a skill: orbe (Guardião, Patrulheiro) ou pergaminho (demais), como no MU.</summary>
        public static string BookName(SkillDefinition s) =>
            ((s.Classes & (ClassMask.Warden | ClassMask.Ranger)) != 0 ? "Orbe: " : "Pergaminho: ") + s.Name;
    }

    /// <summary>
    /// Combo do Guardião Rúnico: 3 skills de combo seguidas, com pelo menos 2 diferentes, em até 3 s, disparam
    /// um golpe extra de (FOR + AGI + ENE) / 2 (bônus de combo do MU). Disponível a partir do nível 10.
    /// </summary>
    public sealed class ComboTracker
    {
        public const int MinLevel = 10;
        public const double Window = 3.0;
        private readonly System.Collections.Generic.List<(int id, double t)> _seq = new System.Collections.Generic.List<(int, double)>();

        /// <summary>Registra o uso de uma skill de combo; retorna true se fechou um combo.</summary>
        public bool Register(int skillId, double time)
        {
            _seq.Add((skillId, time));
            _seq.RemoveAll(e => time - e.t > Window);
            if (_seq.Count >= 3)
            {
                int n = _seq.Count;
                var a = _seq[n - 3].id; var b = _seq[n - 2].id; var c = _seq[n - 1].id;
                if (!(a == b && b == c)) { _seq.Clear(); return true; }
                _seq.RemoveAt(0);
            }
            return false;
        }
        public void Reset() => _seq.Clear();
        public static int ComboDamage(Attributes s) => (s.Strength + s.Agility + s.Energy) / 2;
    }

    /// <summary>
    /// Fluxo de Brasa (Punho de Brasa, nível 10+): cada acerto no mesmo alvo em até 1,5 s do anterior soma uma brasa;
    /// na 5ª brasa sai o Golpe do Fluxo, um golpe extra de (FOR + AGI) × 0,8, e o contador zera. Trocar de alvo ou demorar zera.
    /// </summary>
    public sealed class EmberFlow
    {
        public const int MinLevel = 10, Needed = 5;
        public const double Gap = 1.5;
        private int _target, _count;
        private double _last = -99;
        public int Embers => _count;

        public bool Register(int targetId, double time)
        {
            if (targetId != _target || time - _last > Gap) _count = 0;
            _target = targetId; _last = time;
            if (++_count < Needed) return false;
            _count = 0;
            return true;
        }

        public void Reset() { _count = 0; _target = 0; }
        public static int FlowDamage(Attributes s) => (s.Strength + s.Agility) * 4 / 5;
    }

    /// <summary>
    /// Cálculo de golpe do MU Online (conferido no OpenMU, AttackableExtensions.CalculateDamageAsync):
    /// 1) acerto: se TA > TD, chance = 1 − TD/TA; senão 3%;
    /// 2) dano base = atributos + arma; a skill soma de "dano" a "dano × 1,5";
    /// 3) excelente = máximo × 1,2; crítico = máximo; senão sorteio entre mínimo e máximo;
    /// 4) tira a defesa do alvo; contra monstro com TD maior que a TA do atacante, × 0,3;
    /// 5) piso de máx(1, nível/10); asas e buffs (+%), absorção do alvo (−%);
    /// 6) skill: × multiplicador da classe (Guardião 200% + ENE/10%, ...).
    /// </summary>
    public static class CombatResolver
    {
        /// <summary>Chance de acerto quando a taxa de defesa alcança a de ataque.</summary>
        public const int MinHitPerMil = 30;

        /// <summary>Chance de acerto (por mil): 1 − TD/TA se TA > TD, senão 3%.</summary>
        public static int HitChancePerMil(int attackRate, int defenseRate)
        {
            if (defenseRate < attackRate && attackRate > 0) return (int)(1000L - 1000L * defenseRate / attackRate);
            return MinHitPerMil;
        }

        /// <summary>Chance de acerto em % (arredondada para baixo, para a tela).</summary>
        public static int HitChancePercent(int attackRate, int defenseRate) => HitChancePerMil(attackRate, defenseRate) / 10;

        public static HitResult Resolve(ICombatant attacker, ICombatant defender, SkillDefinition skill, IRandom rng, float scale = 1f)
        {
            var a = attacker.GetCombatStats();
            var d = defender.GetCombatStats();
            var res = new HitResult();

            if (!rng.RollPerMil(HitChancePerMil(a.AttackRate, d.DefenseRate)))
            {
                res.Type = HitType.Miss;
                return res;
            }

            bool magic = skill.Magic;
            int min = skill.Hybrid ? a.MinDamage + a.MinMagic : magic ? a.MinMagic : a.MinDamage;
            int max = skill.Hybrid ? a.MaxDamage + a.MaxMagic : magic ? a.MaxMagic : a.MaxDamage;
            bool isSkill = skill.Id != 0;
            if (isSkill) { min += skill.FlatDamage; max += skill.FlatDamage + skill.FlatDamage / 2; }
            if (max < min) max = min;

            int dmg;
            if (rng.Roll(a.SurgeChancePercent)) { res.Type = HitType.Surge; dmg = max * 120 / 100; }
            else if (rng.Roll(a.CriticalChancePercent)) { res.Type = HitType.Critical; dmg = max; }
            else { res.Type = HitType.Normal; dmg = rng.Next(min, max + 1); }

            dmg -= d.Defense;
            bool pvp = a.IsPlayer && d.IsPlayer;
            if (!pvp && d.DefenseRate > a.AttackRate) dmg = dmg * 3 / 10;
            float mult = (isSkill ? a.SkillMultiplier * skill.DamagePercent / 100f : skill.DamagePercent / 100f) * scale;
            if (isSkill && attacker is Character mc) mult *= 1f + SkillMastery.DamagePercent(mc.Ascension.MasteryRank(skill.Id)) / 100f;   // Maestria: +2% por rank
            res.Damage = Apply(a, d, defender, dmg, out res.Killed, mult, defenseApplied: true);
            return res;
        }

        /// <summary>
        /// Aplica dano bruto: tira a defesa (se ainda não tirou), piso de máx(1, nível/10), +% de dano do atacante,
        /// −% de absorção do alvo (máx. 80%), multiplicador de skill e, contra heróis, o Escudo nos golpes de jogadores.
        /// </summary>
        public static int Apply(CombatStats a, CombatStats d, ICombatant defender, int raw, out bool killed, float multiplier = 1f, bool defenseApplied = false)
        {
            int dmg = defenseApplied ? raw : raw - d.Defense;
            int floor = Math.Max(1, a.Level / 10);
            if (dmg < floor) dmg = floor;
            if (a.DamageBonusPercent > 0) dmg = dmg * (100 + a.DamageBonusPercent) / 100;
            if (dmg > 1) dmg -= dmg * Math.Min(d.DamageReductionPercent, 80) / 100; // absorção máxima de 80%
            if (multiplier != 1f) dmg = Math.Max(1, (int)(dmg * multiplier));
            int toHp = defender is IShieldBearer sb ? sb.AbsorbShield(dmg, a.IsPlayer) : dmg;   // SD só em PvP
            defender.Hp = Math.Max(0, defender.Hp - toHp);
            killed = defender.Hp == 0;
            return dmg;
        }
    }
}
