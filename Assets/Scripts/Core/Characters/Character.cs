using System;
using System.Collections.Generic;
using Kezor.Core.Combat;
using Kezor.Core.Items;

namespace Kezor.Core.Characters
{
    public sealed class Character : ICombatant, IShieldBearer
    {
        public const int MaxLevel = 400;
        public const int MaxRebirths = 50;
        public const int RebirthBonusPoints = 500;
        public const int MaxStatValue = 32767;
        public const int InventorySize = 64, InventoryColumns = 8;   // mochila em grade 8×8

        public int Id { get; internal set; }
        /// <summary>Conta dona do personagem (vazio = convidado, modo local/testes).</summary>
        public string AccountName { get; set; } = "";
        public string Name { get; }
        public CharacterClass Class { get; }
        public ClassDefinition Def => ClassDefinition.Get(Class);
        public int Level { get; private set; } = 1;
        public long Experience { get; private set; }
        public int Rebirths { get; private set; }
        public int FreePoints { get; private set; }
        public Attributes Stats;
        public long Gold { get; set; }
        public int Hp { get; set; }
        public int Mp { get; set; }
        /// <summary>Ritmo da caçada desta entrada no jogo (só na memória; comando RITMO).</summary>
        public HuntTally Hunt { get; } = new HuntTally();
        /// <summary>Guia da primeira hora (design/gdd/first-hour-guide.md). Herói novo começa no passo 1; o save guarda o passo.</summary>
        public GuideProgress Guide { get; set; } = new GuideProgress();

        // Posição no mapa (plano XZ, unidades do mundo)
        public float X { get; set; }
        public float Z { get; set; }
        /// <summary>Direção para onde o herói olha (graus, 0 = +Z). Salva com a posição, para relogar virado igual.</summary>
        public float Facing { get; set; }
        public int MapId { get; set; } = 1;

        // ----- Raça e profissão (design/gdd/racas-e-profissoes.md) -----
        /// <summary>Raça do herói. <see cref="Race.None"/> = herói de teste ou anterior às raças (sem bônus).</summary>
        public Race Race { get; set; }
        public RaceDefinition RaceDef => RaceDefinition.Get(Race);
        /// <summary>Profissão atual (0 = classe de base). Só muda por <see cref="ChangeProfession"/> ou ao carregar o save.</summary>
        public int ProfessionId { get; set; }
        public ProfessionDefinition? Profession => ProfessionCatalog.Get(ProfessionId);
        /// <summary>Bônus da profissão atual (zeros na classe de base).</summary>
        public ProfessionBonus ProfBonus => Profession?.Bonus ?? default;
        /// <summary>Nome mostrado do papel: a profissão, ou a classe de base.</summary>
        public string TitleName => Profession?.Name ?? Def.DisplayName;
        /// <summary>Atributos de partida: base da classe + bônus da raça.</summary>
        public Attributes StartingStats => Def.BaseStats.Plus(RaceDef.StatBonus);

        /// <summary>Troca de profissão (o servidor confere a vila): cobra o ouro e muda o ofício. "" = trocou.</summary>
        public string ChangeProfession(int professionId)
        {
            var p = ProfessionCatalog.Get(professionId);
            if (p == null) return "profissão desconhecida";
            var why = ProfessionCatalog.CanChange(this, p);
            if (why != "") return why;
            Gold -= p.GoldCost;
            ProfessionId = p.Id;
            Hp = MaxHp; Mp = MaxMp;
            SyncSkillBar();   // skills do ofício novo entram nos atalhos livres
            return "";
        }

        public Inventory Inventory { get; } = new Inventory(InventorySize, InventoryColumns);
        /// <summary>Baú da cidade (vai para a conta na etapa de contas).</summary>
        public Vault Vault { get; set; } = new Vault();
        public Dictionary<EquipSlot, Item> Equipment { get; } = new Dictionary<EquipSlot, Item>();
        /// <summary>Árvore da Ascensão (nível 400): permanente, sobrevive ao renascimento.</summary>
        public AscensionState Ascension { get; } = new AscensionState();

        public Character(int id, string name, CharacterClass cls) : this(id, name, cls, Race.None) { }

        /// <summary>Herói com raça (Direção 2.0): os atributos começam na base da classe mais o bônus da raça.</summary>
        public Character(int id, string name, CharacterClass cls, Race race)
        {
            Id = id; Name = name; Class = cls; Race = race;
            Stats = StartingStats;
            Hp = MaxHp; Mp = MaxMp;
            Vigor = MaxVigor;
            SyncSkillBar();
        }

        // ----- Vigor e Escudo (HUD v4) -----
        /// <summary>Intervalo de recuperação de mana e AG (MU: a cada tique de 3 s).</summary>
        public const float RecoveryInterval = 3f;
        /// <summary>Mana recuperada por tique: 3,7% do máximo (MU).</summary>
        public const float ManaRecovery = 0.037f;
        /// <summary>AG recuperado por tique além da fração da classe: 2, e +3 na zona segura (MU).</summary>
        public const int AgRecoveryAbsolute = 2, AgRecoverySafeZone = 3;
        /// <summary>Segundos sem atacar nem apanhar para sair de combate.</summary>
        public const float CombatSeconds = 5f;
        /// <summary>Escudo (SD, MU): só segura golpes de jogadores; 90% do golpe vai no escudo e 10% na vida.
        /// Recarrega só na zona segura, depois de 6 s sem apanhar.</summary>
        public const int ShieldRatioPercent = 90;
        public const float ShieldDelaySeconds = 6f, ShieldRegenPerSecond = 0.10f;

        /// <summary>Vigor (AG do MU): fôlego para skills. Sem vigor suficiente a skill não sai (só o ataque básico).</summary>
        public float Vigor { get; set; }
        public int MaxVigor
        {
            get
            {
                var d = Def;
                return Math.Max(1, (int)(d.AgEne * Stats.Energy + d.AgVit * Stats.Vitality + d.AgAgi * Stats.Agility + d.AgStr * Stats.Strength))
                       + Ascension.Total(AscEffect.Vigor);
            }
        }
        /// <summary>Escudo (SD): só absorve golpes de jogadores (PvP). Começa vazio e enche na zona segura.</summary>
        public float Shield { get; set; }
        /// <summary>SD máximo (MU): 1,2·(FOR+AGI+VIT+ENE) + defesa + Nv²/30.</summary>
        public int MaxShield
        {
            get
            {
                int sd = (int)(1.2f * (Stats.Strength + Stats.Agility + Stats.Vitality + Stats.Energy)) + GetCombatStats().Defense + Level * Level / 30;
                return sd + sd * Ascension.Total(AscEffect.ShieldPct) / 100;
            }
        }
        /// <summary>Na zona segura (o servidor atualiza a cada tique): o SD só recarrega aqui e o AG volta mais rápido.</summary>
        public bool InSafeZone { get; set; }
        /// <summary>Tempo restante em combate (atacou ou apanhou há pouco).</summary>
        public float CombatTimer { get; set; }
        /// <summary>Tempo até o Escudo voltar a carregar.</summary>
        public float ShieldDelay { get; set; }
        public bool InCombat => CombatTimer > 0f;

        /// <summary>Atalhos de consumíveis Q, W, E, R (id do item; 0 = vazio). Salvos com o personagem.</summary>
        public readonly int[] QuickSlots = { 2000, 2002, 2001, 0 };
        public const int QuickSlotCount = 4;

        public int AbsorbShield(int damage, bool fromPlayer)
        {
            CombatTimer = CombatSeconds;
            ShieldDelay = ShieldDelaySeconds;
            if (!fromPlayer || Shield <= 0f || damage <= 0) return damage;
            int toShield = damage * ShieldRatioPercent / 100;
            int toHp = damage - toShield;
            if (toShield > Shield) { toHp += toShield - (int)Shield; toShield = (int)Shield; }
            Shield -= toShield;
            return toHp;
        }

        /// <summary>Marca combate (quando o herói ataca).</summary>
        public void EnterCombat() => CombatTimer = CombatSeconds;

        /// <summary>Gasta o vigor de uma skill (false se não houver).</summary>
        public bool SpendVigor(int amount)
        {
            if (Vigor < amount) return false;
            Vigor -= amount;
            return true;
        }

        private float _recoveryAcc;

        /// <summary>
        /// Passa o tempo. Como no MU: a vida não volta sozinha; mana volta 3,7% do máximo e o AG a fração da classe + 2 (+3 na
        /// zona segura) a cada 3 s; o escudo só recarrega na zona segura, depois de 6 s sem apanhar.
        /// </summary>
        public void TickVitals(float dt)
        {
            if (dt <= 0f) return;
            if (CombatTimer > 0f) CombatTimer = Math.Max(0f, CombatTimer - dt);
            if (IsDead) { Shield = 0f; return; }
            _recoveryAcc += dt;
            while (_recoveryAcc >= RecoveryInterval)
            {
                _recoveryAcc -= RecoveryInterval;
                int maxMp = MaxMp, maxAg = MaxVigor;
                Mp = Math.Min(maxMp, Mp + Math.Max(1, (int)(maxMp * ManaRecovery)));
                Vigor = Math.Min(maxAg, Vigor + maxAg * Def.AgRecovery + AgRecoveryAbsolute + (InSafeZone ? AgRecoverySafeZone : 0));
            }
            if (ShieldDelay > 0f) { ShieldDelay = Math.Max(0f, ShieldDelay - dt); return; }
            if (!InSafeZone) return;
            int maxSd = MaxShield;
            Shield = Math.Min(maxSd, Shield + maxSd * ShieldRegenPerSecond * dt);
        }

        // ----- PvP aberto com karma (design/gdd/pvp-e-karma.md, Direção 2.0) -----
        /// <summary>Segundos de bandeira de combate (nome roxo) depois de bater num herói que não é caótico.</summary>
        public const float FlagSeconds = 30f;
        /// <summary>Karma do 1º abate de inocente; cada abate seguinte soma mais <see cref="KarmaPerPk"/>, até <see cref="KarmaPerKillCap"/>.</summary>
        public const int KarmaBase = 240, KarmaPerPk = 60, KarmaPerKillCap = 2000;
        /// <summary>Karma a partir do qual o caótico aparece no grau mais alto (nome vermelho-escuro).</summary>
        public const int HighKarma = 1000;
        /// <summary>Teto do karma (não passa disso, por mais abates que faça).</summary>
        public const int MaxKarma = 100_000;

        /// <summary>Karma: dívida de quem matou inocentes. &gt; 0 = caótico (nome vermelho). Cai caçando monstros.</summary>
        public int Karma { get; set; }
        /// <summary>Abates de inocentes na vida do herói (não cai): aumenta o karma de cada abate novo e a chance de perder itens.</summary>
        public int PkCount { get; set; }
        /// <summary>Tempo restante da bandeira de combate (só na memória).</summary>
        public float PvpFlagTimer { get; set; }

        /// <summary>Caótico: tem karma. Matá-lo não dá karma; morrer pode fazê-lo perder itens.</summary>
        public bool IsChaotic => Karma > 0;
        /// <summary>Bandeira de combate (roxo): atacou alguém há pouco. Matá-lo não dá karma.</summary>
        public bool IsFlagged => PvpFlagTimer > 0f;
        /// <summary>Inocente: nem caótico nem com bandeira. Só matar um inocente dá karma.</summary>
        public bool IsInnocent => !IsChaotic && !IsFlagged;
        /// <summary>Compatibilidade com o nome antigo (o PK do MU virou karma).</summary>
        public bool IsMurderer => IsChaotic;

        /// <summary>
        /// Estado mostrado no nome (vai no snapshot no lugar da antiga infâmia): 0 inocente, 1 bandeira de combate (roxo),
        /// 2 caótico (vermelho), 3 caótico com karma alto (vermelho-escuro).
        /// </summary>
        public int Infamy => IsChaotic ? (Karma >= HighKarma ? 3 : 2) : IsFlagged ? 1 : 0;
        public int PkLevel => Infamy;

        /// <summary>Karma que o próximo abate de inocente vai dar (<see cref="KarmaBase"/> + <see cref="KarmaPerPk"/>·abates anteriores).</summary>
        public int NextKillKarma => Math.Min(KarmaPerKillCap, KarmaBase + KarmaPerPk * PkCount);

        /// <summary>Levanta (ou renova) a bandeira de combate.</summary>
        public void FlagPvp() => PvpFlagTimer = FlagSeconds;

        /// <summary>Registra o abate de um inocente: soma karma e conta o abate.</summary>
        public void AddPlayerKill()
        {
            Karma = Math.Min(MaxKarma, Karma + NextKillKarma);
            PkCount++;
        }

        /// <summary>Karma queimado por um monstro do nível dado (que deu experiência): 1 + nível/50.</summary>
        public static int KarmaBurnFor(int monsterLevel) => 1 + Math.Max(0, monsterLevel) / 50;

        /// <summary>Caçar paga o karma. Retorna true se o herói acabou de deixar de ser caótico.</summary>
        public bool BurnKarma(int monsterLevel)
        {
            if (Karma <= 0) return false;
            Karma = Math.Max(0, Karma - KarmaBurnFor(monsterLevel));
            return Karma == 0;
        }

        /// <summary>Conta o tempo da bandeira de combate.</summary>
        public void TickPk(float dt)
        {
            if (PvpFlagTimer > 0f) PvpFlagTimer = Math.Max(0f, PvpFlagTimer - dt);
        }

        /// <summary>Restaura o progresso salvo (persistência).</summary>
        public void RestoreProgress(int level, long experience, int rebirths, int freePoints)
        {
            Level = Math.Max(1, Math.Min(MaxLevel, level));
            Experience = Math.Max(0, experience);
            Rebirths = Math.Max(0, Math.Min(MaxRebirths, rebirths));
            FreePoints = Math.Max(0, freePoints);
        }

        public bool IsDead => Hp <= 0;
        public int MaxHp
        {
            get
            {
                // +0,001: 1,3f·20 vira 25,99998 em float e o (int) cortaria para baixo
                int hp = (int)(Def.HpConst + Def.HpPerLevel * Level + Def.HpPerVitality * Stats.Vitality + 0.001f);
                foreach (var it in Equipment.Values)
                    if (it.Durability > 0 && (it.Ascended & AscendedOption.MaxHpPlus) != 0) hp += hp * 4 / 100;
                hp += hp * Ascension.Total(AscEffect.HpPct) / 100;
                hp += hp * (RaceDef.HpPercent + ProfBonus.HpPercent) / 100;
                foreach (var it in Equipment.Values) if (it.Def.IsJewel) hp += it.Def.JewelHp;
                return Math.Max(1, hp);
            }
        }
        public int MaxMp
        {
            get
            {
                int mp = (int)(Def.MpConst + Def.MpPerLevel * Level + Def.MpPerEnergy * (Stats.Energy - Def.MpEnergyOffset) + 0.001f);
                foreach (var it in Equipment.Values)
                    if (it.Durability > 0 && (it.Ascended & AscendedOption.MaxMpPlus) != 0) mp += mp * 4 / 100;
                mp += mp * Ascension.Total(AscEffect.MpPct) / 100;
                mp += mp * (RaceDef.MpPercent + ProfBonus.MpPercent) / 100;
                foreach (var it in Equipment.Values) if (it.Def.IsJewel) mp += it.Def.JewelMp;
                return mp;
            }
        }

        /// <summary>Slot onde um item entra: anéis vão no primeiro dedo livre (ou trocam o Ring1 se os dois estiverem ocupados).</summary>
        public EquipSlot TargetSlot(ItemDefinition d)
        {
            if (d.Kind != ItemKind.Ring) return d.Slot;
            if (!Equipment.ContainsKey(EquipSlot.Ring1)) return EquipSlot.Ring1;
            if (!Equipment.ContainsKey(EquipSlot.Ring2)) return EquipSlot.Ring2;
            return EquipSlot.Ring1;
        }
        /// <summary>Montado na montaria equipada (validado pelo servidor; desmonta ao atacar ou tirar a montaria).</summary>
        public bool Mounted { get; private set; }
        public Item? MountItem => Equipment.TryGetValue(EquipSlot.Mount, out var m) ? m : null;
        /// <summary>Conjunto completo equipado (bônus ativo), ou None.</summary>
        public ArmorSet ActiveSet => ArmorSets.Complete(Equipment);
        public PetType ActivePet => Equipment.TryGetValue(EquipSlot.Pet, out var p) ? p.Def.Pet : PetType.None;
        public float MoveSpeed => Def.MoveSpeed * (Mounted && MountItem != null ? 1f + MountItem.Def.MountSpeedPercent / 100f : 1f)
                                  * (1f + (BuffSpeedPercent + AuraSpeedPercent + Ascension.Total(AscEffect.SpeedPct) + RaceDef.MoveSpeedPercent + ProfBonus.MoveSpeedPercent) / 100f);

        // ----- Skills (como no MU: da classe, aprendidas com orbe/pergaminho e da arma com Skill) -----
        /// <summary>Skills aprendidas com orbe/pergaminho (ids). Ficam para sempre, até depois do renascimento.</summary>
        public readonly HashSet<int> LearnedSkills = new HashSet<int>();
        /// <summary>Atalhos de skill das teclas 1–9 e 0 (id da skill; 0 = vazio). Salvos com o personagem.</summary>
        public readonly int[] SkillBar = new int[SkillCatalog.BarSize];

        /// <summary>A arma (ou escudo) equipada com a opção Skill dá esta skill?</summary>
        public bool WeaponGrants(SkillDefinition s)
        {
            if (s.Source != SkillSource.Weapon) return false;
            foreach (var slot in new[] { EquipSlot.RightHand, EquipSlot.LeftHand })
                if (Equipment.TryGetValue(slot, out var it) && it.Skill && it.Def.WeaponSkill == s.Id) return true;
            return false;
        }

        /// <summary>Mana que a skill gasta para este herói: a Maestria corta 1% por rank (design/gdd/master-skills.md).</summary>
        public int ManaCostOf(SkillDefinition s) => s.ManaCost - s.ManaCost * SkillMastery.ManaCutPercent(Ascension.MasteryRank(s.Id)) / 100;

        /// <summary>O herói tem a skill agora: da classe, aprendida ou da arma equipada (requisitos à parte).</summary>
        public bool HasSkill(SkillDefinition s)
        {
            if (s.Id == 0) return true;
            if ((s.Classes & ClassDefinition.MaskOf(Class)) == 0) return false;
            if (s.ProfessionTier > 0)
            {   // skill de profissão: o ofício e o caminho do herói
                var p = Profession;
                if (p == null || p.Tier < s.ProfessionTier || (s.ProfessionPath != 0 && p.Path != s.ProfessionPath)) return false;
            }
            return s.Source switch
            {
                SkillSource.Innate => true,
                SkillSource.Book => LearnedSkills.Contains(s.Id),
                _ => WeaponGrants(s),
            };
        }

        /// <summary>Todas as skills que o herói tem agora (classe, aprendidas e da arma), na ordem do catálogo.</summary>
        public List<SkillDefinition> KnownSkills()
        {
            var list = new List<SkillDefinition>();
            foreach (var s in SkillCatalog.All) if (s.Id != 0 && HasSkill(s)) list.Add(s);
            return list;
        }

        /// <summary>Por que não pode aprender esta skill ("" = pode). Requisitos do orbe/pergaminho (MU).</summary>
        public string CanLearn(SkillDefinition s)
        {
            if (s.Source != SkillSource.Book) return "essa skill não se aprende com item";
            if ((s.Classes & ClassDefinition.MaskOf(Class)) == 0) return "sua classe não usa essa skill";
            if (LearnedSkills.Contains(s.Id)) return "você já conhece " + s.Name;
            return s.MissingRequirement(Level, Stats);
        }

        /// <summary>Aprende a skill (sem checar requisitos) e põe num atalho livre.</summary>
        public void LearnSkill(int id)
        {
            if (LearnedSkills.Add(id)) SyncSkillBar();
        }

        /// <summary>Põe nos atalhos livres as skills que o herói tem e ainda não estão na barra (não tira nenhuma).</summary>
        public void SyncSkillBar()
        {
            foreach (var s in KnownSkills())
            {
                if (Array.IndexOf(SkillBar, s.Id) >= 0) continue;
                int free = Array.IndexOf(SkillBar, 0);
                if (free < 0) return;
                SkillBar[free] = s.Id;
            }
        }

        // ----- Buffs (skills em si mesmo) e auras (estandartes do Comandante) -----
        /// <summary>Buffs ativos: tipo, valor e quando expiram (tempo do servidor). O servidor remove os vencidos.</summary>
        public readonly List<(Kezor.Core.Combat.BuffKind kind, int value, double expires)> Buffs = new List<(Kezor.Core.Combat.BuffKind, int, double)>();
        /// <summary>Bônus de estandarte recalculados pelo servidor a cada tick (o maior de cada tipo por perto).</summary>
        public int AuraDamagePercent, AuraDefense, AuraSpeedPercent;
        private int BuffSum(Kezor.Core.Combat.BuffKind k) { int s = 0; foreach (var b in Buffs) if (b.kind == k) s += b.value; return s; }
        public int BuffDamagePercent => BuffSum(Kezor.Core.Combat.BuffKind.Damage);
        public int BuffSpeedPercent => BuffSum(Kezor.Core.Combat.BuffKind.Speed);
        public int BuffDefense => BuffSum(Kezor.Core.Combat.BuffKind.Defense);

        public void AddBuff(Kezor.Core.Combat.BuffKind kind, int value, double expires)
        {
            Buffs.RemoveAll(b => b.kind == kind);   // reaplicar renova (não acumula)
            Buffs.Add((kind, value, expires));
        }

        public void ExpireBuffs(double now) => Buffs.RemoveAll(b => b.expires <= now);

        public bool Mount(out string error)
        {
            error = "";
            if (IsDead) { error = "você está caído"; return false; }
            if (MountItem == null) { error = "nenhuma montaria equipada"; return false; }
            Mounted = true;
            return true;
        }

        public void Dismount() => Mounted = false;

        /// <summary>Experiência total para chegar ao nível (tabela do MU): 10·(N+8)·(N−1)², e do 256 em diante
        /// soma 1000·(N−247)·(N−256)².</summary>
        public static long TotalExpForLevel(int level)
        {
            if (level <= 1) return 0;
            long n = level - 1;
            long exp = 10L * (level + 8) * n * n;
            if (level > 256) { long m = level - 256; exp += 1000L * (level - 247) * m * m; }
            return exp;
        }

        /// <summary>Experiência que falta do nível atual para o próximo (o personagem guarda a experiência dentro do nível).</summary>
        public static long ExpToNext(int level) => TotalExpForLevel(level + 1) - TotalExpForLevel(level);

        /// <summary>Concede experiência e retorna quantos níveis foram ganhos.</summary>
        /// <summary>No 400 com menos de 50 renascimentos: abates não dão experiência nem Ascensão ("renasça para continuar").</summary>
        public bool AtMaxLevelWithoutGain => Level >= MaxLevel && Rebirths < MaxRebirths;

        public int GainExperience(long amount)
        {
            if (amount <= 0) return 0;
            Hunt.Exp += amount;
            if (Level >= MaxLevel)
            {   // no 400: com o último renascimento a experiência vira Ascensão; antes disso para, como no MU (progression.md)
                if (!AtMaxLevelWithoutGain) { Ascension.Unlocked = true; Ascension.Gain(amount); }
                return 0;
            }
            Experience += amount;
            int gained = 0;
            while (Level < MaxLevel && Experience >= ExpToNext(Level))
            {
                Experience -= ExpToNext(Level);
                Level++; gained++;
                FreePoints += PointsPerLevelNow;
            }
            if (Level >= MaxLevel) { Experience = 0; if (!Ascension.Unlocked && Rebirths >= MaxRebirths) { Ascension.Unlocked = true; Ascension.Touch(); } }
            if (gained > 0) { Hp = MaxHp; Mp = MaxMp; }
            return gained;
        }

        /// <summary>
        /// Pontos de atributo por nível (Direção 2.0, progression.md): os da classe até o 1º ofício; depois dele, 3/5 disso
        /// (5 → 3, 7 → 4), porque a profissão passa a dar o crescimento do papel.
        /// </summary>
        public int PointsPerLevelNow => ProfessionId == 0 ? Def.PointsPerLevel : Math.Max(1, Def.PointsPerLevel * 3 / 5);

        // ----- Morte custa experiência (Direção 2.0, progression.md "Direção 2.0") -----
        /// <summary>% da experiência do nível perdida ao morrer (o dobro para o caótico).</summary>
        public const int DeathExpLossPercent = 3;
        /// <summary>Abaixo deste nível a morte não custa experiência (proteção do novato).</summary>
        public const int DeathExpMinLevel = 10;

        /// <summary>Experiência que a morte vai custar agora: % do que falta para o próximo nível, sem passar do que já tem
        /// no nível (não perde nível). 0 abaixo do <see cref="DeathExpMinLevel"/> e no nível máximo.</summary>
        public long DeathExpPenalty()
        {
            if (Level < DeathExpMinLevel || Level >= MaxLevel) return 0;
            long loss = ExpToNext(Level) * DeathExpLossPercent * (IsChaotic ? 2 : 1) / 100;
            return Math.Min(Experience, loss);
        }

        /// <summary>Aplica a perda de experiência da morte e devolve quanto perdeu.</summary>
        public long LoseDeathExperience()
        {
            long loss = DeathExpPenalty();
            Experience -= loss;
            return loss;
        }

        public bool AddPoints(StatType stat, int amount, out string error)
        {
            error = "";
            if (amount <= 0) { error = "quantidade inválida"; return false; }
            if (amount > FreePoints) { error = "pontos insuficientes"; return false; }
            if (stat == StatType.Command && Class != CharacterClass.Commander) { error = "só o Comandante tem Comando"; return false; }
            if (Stats.Get(stat) + amount > MaxStatValue) { error = "atributo no limite"; return false; }
            Stats.Add(stat, amount);
            FreePoints -= amount;
            return true;
        }

        public static long RebirthGoldCost(int rebirths) => 1_000_000L * (rebirths + 1);

        /// <summary>Renascimento: volta ao nível 1 com atributos base e pontos bônus acumulados.</summary>
        public bool TryRebirth(out string error)
        {
            error = "";
            if (Level < MaxLevel) { error = $"requer nível {MaxLevel}"; return false; }
            if (Rebirths >= MaxRebirths) { error = "limite de renascimentos"; return false; }
            long cost = RebirthGoldCost(Rebirths);
            if (Gold < cost) { error = $"ouro insuficiente ({cost})"; return false; }
            Gold -= cost;
            Rebirths++;
            Level = 1; Experience = 0;
            Stats = StartingStats;
            FreePoints = Rebirths * RebirthBonusPoints;
            Hp = MaxHp; Mp = MaxMp;
            return true;
        }

        // ----- Equipamento -----
        public bool CanEquip(Item item, out string error)
        {
            error = "";
            var d = item.Def;
            if (d.Slot == EquipSlot.None) { error = "item não equipável"; return false; }
            if ((d.AllowedClasses & ClassDefinition.MaskOf(Class)) == 0) { error = "classe não pode usar"; return false; }
            if (Stats.Strength < item.RequiredStrength) { error = $"força requerida {item.RequiredStrength}"; return false; }
            if (Stats.Agility < item.RequiredAgility) { error = $"agilidade requerida {item.RequiredAgility}"; return false; }
            if (Stats.Energy < d.ReqEnergy) { error = $"energia requerida {d.ReqEnergy}"; return false; }
            if (Level < d.ReqLevel) { error = $"nível requerido {d.ReqLevel}"; return false; }
            return true;
        }

        public bool Equip(int inventorySlot, out string error)
        {
            var item = Inventory.Get(inventorySlot);
            if (item == null) { error = "slot vazio"; return false; }
            if (!CanEquip(item, out error)) return false;
            var target = TargetSlot(item.Def);
            Inventory.Remove(inventorySlot);
            if (Equipment.TryGetValue(target, out var old) && !Inventory.Put(inventorySlot, old) && !Inventory.TryAdd(old, out _))
            {   // o item que sai não cabe na mochila (tamanhos diferentes): desfaz
                Inventory.Put(inventorySlot, item);
                error = "sem espaço na mochila para o item trocado";
                return false;
            }
            Equipment[target] = item;
            Hp = Math.Min(Hp, MaxHp); Mp = Math.Min(Mp, MaxMp);
            SyncSkillBar();   // arma com Skill: a skill dela entra num atalho livre
            return true;
        }

        public bool Unequip(EquipSlot slot, out string error)
        {
            error = "";
            if (!Equipment.TryGetValue(slot, out var item)) { error = "nada equipado"; return false; }
            if (!Inventory.TryAdd(item, out _)) { error = "inventário cheio"; return false; }
            Equipment.Remove(slot);
            if (slot == EquipSlot.Mount) Mounted = false;
            Hp = Math.Min(Hp, MaxHp); Mp = Math.Min(Mp, MaxMp);
            return true;
        }

        private static bool Usable(Item i) => i.Durability > 0;

        // ----- Status de combate derivados -----
        public CombatStats GetCombatStats()
        {
            var d = Def;
            int str = d.StrAgiCombined ? Stats.Strength + Stats.Agility : Stats.Strength;
            var s = new CombatStats
            {
                MinDamage = str / d.StrDivMin,
                MaxDamage = str / d.StrDivMax,
                Defense = Stats.Agility / d.AgiDivDefense,
                AttackRate = (int)(d.ArPerLevel * Level + d.ArPerAgi * Stats.Agility) + Stats.Strength / d.ArStrDiv,
                DefenseRate = Stats.Agility / d.AgiDivDefenseRate,
                AttackSpeed = Stats.Agility / (d.CastsMagic ? d.MagicSpeedDiv : d.AttackSpeedDiv),
                SkillMultiplier = d.SkillMultiplier + d.SkillMultiplierPerEnergy * Stats.Energy,
                IsPlayer = true,
                Level = Level
            };
            if (d.AgiDamageDivMin > 0)
            {
                s.MinDamage += Stats.Agility / d.AgiDamageDivMin;
                s.MaxDamage += Stats.Agility / d.AgiDamageDivMax;
            }
            if (d.EnePhysDivMin > 0)
            {
                s.MinDamage += Stats.Energy / d.EnePhysDivMin;
                s.MaxDamage += Stats.Energy / d.EnePhysDivMax;
            }
            if (d.VitPhysDivMin > 0)
            {
                s.MinDamage += Stats.Vitality / d.VitPhysDivMin;
                s.MaxDamage += Stats.Vitality / d.VitPhysDivMax;
            }
            if (d.EneDivMin > 0)
            {
                s.MinMagic = Stats.Energy / d.EneDivMin;
                s.MaxMagic = Stats.Energy / d.EneDivMax;
            }
            int magicPct = 0, dmgPct = 0;
            bool defRateExc = false;
            foreach (var kv in Equipment)
            {
                var it = kv.Value;
                if (!Usable(it)) continue;
                s.MinDamage += it.MinDamage; s.MaxDamage += it.MaxDamage;
                s.Defense += it.Defense;
                magicPct += it.MagicPowerPercent;
                if (it.Luck) s.CriticalChancePercent += 5;
                var ex = it.Ascended;
                if ((ex & AscendedOption.SurgeChance) != 0) s.SurgeChancePercent += 10;
                if ((ex & AscendedOption.DamagePerLevel) != 0) { s.MinDamage += Level / 20; s.MaxDamage += Level / 20; if (s.MaxMagic > 0) { s.MinMagic += Level / 20; s.MaxMagic += Level / 20; } }
                if ((ex & AscendedOption.DamagePercent) != 0) dmgPct += 2;
                if ((ex & AscendedOption.AttackSpeed) != 0) s.AttackSpeed += 7;
                if ((ex & AscendedOption.DefenseRate) != 0) defRateExc = true;
                if ((ex & AscendedOption.DamageReduction) != 0) s.DamageReductionPercent += 4;
                if ((ex & AscendedOption.Reflect) != 0) s.ReflectPercent += 5;
                if ((ex & AscendedOption.LifeOnKill) != 0) s.LifeOnKill += 1;
                if ((ex & AscendedOption.ManaOnKill) != 0) s.ManaOnKill += 1;
                if ((ex & AscendedOption.ZenBonus) != 0) s.ZenBonusPercent += 40;
                if (it.Def.IsWings) { s.DamageBonusPercent += it.WingDamage; s.DamageReductionPercent += it.WingAbsorb; }
                if (it.Def.Pet == PetType.Guardian) { s.Defense += Item.GuardianPetDefense; s.DamageReductionPercent += Item.GuardianPetReduction; }
                if (it.Def.IsJewel) { s.DamageReductionPercent += it.Def.JewelResistPercent; s.DamageBonusPercent += it.Def.JewelDamagePercent; }
            }
            // Árvore da Ascensão
            var asc = Ascension;
            if (asc.Ranks.Count > 0)
            {
                s.Defense += asc.Total(AscEffect.Defense);
                s.DamageReductionPercent += asc.Total(AscEffect.ReductionPct);
                s.DamageBonusPercent += asc.Total(AscEffect.DamagePct);
                s.CriticalChancePercent += asc.Total(AscEffect.CritPct);
                s.AttackRate += s.AttackRate * asc.Total(AscEffect.AttackRatePct) / 100;
                s.DefenseRate += s.DefenseRate * asc.Total(AscEffect.DefenseRatePct) / 100;
                s.LifeOnKill += asc.Total(AscEffect.LifeOnKill);
                magicPct += asc.Total(AscEffect.MagicPct);
            }
            // raça e profissão (Direção 2.0)
            var rd = RaceDef; var pb = ProfBonus;
            s.CriticalChancePercent += rd.CritPercent + pb.CritPercent;
            s.DefenseRate += s.DefenseRate * rd.DefenseRatePercent / 100;
            s.DamageBonusPercent += pb.DamagePercent;
            s.DamageReductionPercent += pb.ReductionPercent;
            s.AttackSpeed += pb.AttackSpeed;
            s.Defense += s.Defense * pb.DefensePercent / 100;
            magicPct += pb.MagicPercent;
            // buffs e auras
            s.DamageBonusPercent += BuffDamagePercent + AuraDamagePercent;
            int flat = BuffSum(Kezor.Core.Combat.BuffKind.FlatDamage);   // dano fixo a mais (Fúria do Bosque), físico e mágico
            if (flat > 0) { s.MinDamage += flat; s.MaxDamage += flat; if (s.MaxMagic > 0) { s.MinMagic += flat; s.MaxMagic += flat; } }
            int auraDef = BuffDefense + AuraDefense;
            if (auraDef > 0) { s.Defense += auraDef; s.DefenseRate += s.DefenseRate * auraDef / 200; }
            var set = ArmorSets.Complete(Equipment);
            if (set != ArmorSet.None)
            {
                var b = ArmorSets.Bonus(set);
                s.Defense += b.Defense;
                s.DefenseRate += s.DefenseRate * b.DefenseRatePercent / 100;
                s.DamageReductionPercent += b.ReductionPercent;
                s.DamageBonusPercent += b.DamagePercent;
                magicPct += b.MagicPercent;
            }
            if (s.MaxMagic > 0 && magicPct > 0)
            {
                s.MinMagic += s.MinMagic * magicPct / 100;
                s.MaxMagic += s.MaxMagic * magicPct / 100;
            }
            if (dmgPct > 0)
            {   // opção excelente "dano +2%" (sobre o dano base)
                s.MinDamage += s.MinDamage * dmgPct / 100; s.MaxDamage += s.MaxDamage * dmgPct / 100;
                s.MinMagic += s.MinMagic * dmgPct / 100; s.MaxMagic += s.MaxMagic * dmgPct / 100;
            }
            if (defRateExc) s.DefenseRate += s.DefenseRate / 10;
            // MU: a defesa final é metade da soma (AGI + itens + bônus)
            s.DefenseBase = s.Defense;
            s.Defense /= 2;
            if (s.MaxDamage < s.MinDamage) s.MaxDamage = s.MinDamage;
            return s;
        }

        /// <summary>Velocidade de ataque (MU): AGI/divisor da classe + opção excelente (+7).</summary>
        public int AttackSpeed => GetCombatStats().AttackSpeed;

        /// <summary>Intervalo mínimo entre golpes (s), pela velocidade de ataque: 0,8 × 50/(50+velocidade), no mínimo 0,2 s.</summary>
        public float AttackCooldown => AttackIntervalFor(AttackSpeed);
        public static float AttackIntervalFor(int speed) => Math.Max(0.2f, 0.8f * 50f / (50f + Math.Max(0, speed)));

        /// <summary>Desgaste ao atacar/ser atingido.</summary>
        public void WearEquipment(bool attacking, IRandom rng)
        {
            foreach (var kv in Equipment)
            {
                if (kv.Key == EquipSlot.Wings || kv.Key == EquipSlot.Mount || kv.Key == EquipSlot.Pet || kv.Value.Def.IsJewel) continue; // não se desgastam
                bool isWeapon = kv.Key == EquipSlot.RightHand;
                if (isWeapon != attacking) continue;
                if (kv.Value.Durability > 0 && rng.Roll(attacking ? 4 : 2))
                {
                    int band = DurabilityBand(kv.Value);
                    kv.Value.Durability--;
                    if (DurabilityBand(kv.Value) != band) Inventory.Touch();   // só ao cruzar a faixa a linha vai ao cliente (sem tráfego por golpe)
                }
            }
        }

        /// <summary>Faixa de durabilidade que muda os status: 2 = normal (≥ 20%), 1 = abaixo de 20% (metade), 0 = quebrado.
        /// Story: production/epics/itens-runas-forja/story-005-durabilidade-chega-ao-cliente.md</summary>
        public static int DurabilityBand(Item it) =>
            it.Def.BaseDurability == 0 ? 2 : it.Durability <= 0 ? 0 : it.Durability * 5 < it.MaxDurability ? 1 : 2;
    }
}
