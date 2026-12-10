using System;
using System.Collections.Generic;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.Server;
using static Kezor.Core.Server.Protocol;

namespace Kezor.Core.Net
{
    public enum EntityKind { Player, Monster, Drop, Banner, Structure }

    public sealed class EntityState
    {
        /// <summary>Direção salva do jogador (graus), para a vista nascer virada como ele saiu.</summary>
        public float Facing;
        public EntityKind Kind;
        public int Id;
        public string Name = "";
        public float X, Z;
        public int Hp, MaxHp, Level;
        /// <summary>Player: classe. Monster: id da definição. Drop: id do item.</summary>
        public int TypeId;
        public int PartyId, Infamy, WeaponId;
        /// <summary>Player: aparência (equipamento visível, montaria, mascote) como veio no snapshot.</summary>
        public string Look = "";
        /// <summary>Player: nome da guilda (aparece acima do herói).</summary>
        public string Guild = "";
        /// <summary>Player: nome da loja pessoal aberta (placa acima da barraca); vazio = sem loja.</summary>
        public string Shop = "";
        /// <summary>Monster: id do dono quando é um eco invocado (0 = inimigo). Banner: TypeId = tipo da aura, Radius = raio.</summary>
        public int OwnerId;
        /// <summary>Lado na batalha do cerco (heróis e estruturas; −1 = fora dela). As cores chegam em <c>@SIEGE SIDES</c>.</summary>
        public int Side = -1;
        /// <summary>Player: líder da guilda principal do lado (coroa na cor do lado).</summary>
        public bool SideLeader;
        public float Radius;
        public Appearance Appearance = new Appearance();
        public int ItemLevel; public ItemRarity Rarity;
        public double LastSeen;
        public int Rebirths;
        /// <summary>Player: raça (Direção 2.0; None em heróis antigos).</summary>
        public Characters.Race Race;
        /// <summary>Player: profissão (0 = classe de base).</summary>
        public int ProfessionId;

        /// <summary>Player: nome do papel que aparece no alvo, "Raça · Profissão" (ou a classe quando ainda não trocou de ofício).</summary>
        public string TitleName
        {
            get
            {
                string role = Characters.ProfessionCatalog.Get(ProfessionId)?.Name ?? Characters.ClassDefinition.Get((Characters.CharacterClass)TypeId).DisplayName;
                var r = Characters.RaceDefinition.Get(Race);
                return Race != Characters.Race.None && r != null ? r.DisplayName + " · " + role : role;
            }
        }
    }

    public sealed class GameEvent
    {
        public string Type = "";
        public string[] F = Array.Empty<string>();
        public int I(int i) => i < F.Length ? PI(F[i]) : 0;
        public float Fl(int i) => i < F.Length ? PF(F[i]) : 0;
    }

    public sealed class ActiveEffect
    {
        public Combat.BuffKind Kind; public int Value; public float Expires; public bool Aura;
    }

    public sealed class PlayerInfo
    {
        public int Id; public string Name = ""; public CharacterClass Class;
        public int Level; public long Exp, ExpNext; public int Hp, MaxHp, Mp, MaxMp; public long Gold; public int FreePoints;
        public int Str, Agi, Vit, Ene, Cmd, Rebirths, MinDmg, MaxDmg, MinMag, MaxMag, Defense, AttackRate, DefenseRate, PartyId, Infamy;
        /// <summary>Vigor e Escudo (HUD v4) e os atalhos de consumível Q, W, E, R (id do item; 0 = vazio).</summary>
        public int Vigor, MaxVigor, Shield, MaxShield;
        public readonly int[] Quick = new int[4];
        /// <summary>Skills que o herói tem agora (classe, aprendidas e da arma) e os atalhos 1–9/0 (id; 0 = vazio).</summary>
        public readonly List<int> Skills = new List<int>();
        public readonly int[] SkillBar = new int[Combat.SkillCatalog.BarSize];
        public bool HasSkill(int id) => id == 0 || Skills.Contains(id);
        public float X, Z;
        /// <summary>Raça e profissão (0 = classe de base). Nome do papel: <see cref="TitleName"/>.</summary>
        public Race Race; public int ProfessionId;
        /// <summary>Karma (&gt; 0 = caótico) e abates de inocentes.</summary>
        public int Karma, PkCount;
        public string TitleName => ProfessionCatalog.Get(ProfessionId)?.Name ?? ClassDefinition.Get(Class).DisplayName;
    }

    public sealed class LogLine { public string Channel = ""; public string Text = ""; public double Time; }

    /// <summary>
    /// Estado do mundo visto pelo cliente, montado a partir das mensagens do servidor.
    /// Não depende do Unity: a camada visual só lê daqui.
    /// </summary>
    public sealed class ClientState
    {
        public int MyId;
        public bool InWorld => MyId != 0;
        public readonly PlayerInfo Me = new PlayerInfo();
        public readonly Dictionary<int, EntityState> Entities = new Dictionary<int, EntityState>();
        public readonly Item?[] Inventory = new Item?[Character.InventorySize];
        public readonly Dictionary<EquipSlot, Item> Equipment = new Dictionary<EquipSlot, Item>();
        public readonly Queue<GameEvent> Events = new Queue<GameEvent>();
        public readonly List<LogLine> Log = new List<LogLine>();
        public readonly List<(int id, string name)> PartyMembers = new List<(int, string)>();
        public int PartyLeaderId;
        public string PendingInvite = "";
        public string LastReply = "";
        public double ServerTime, LocalTime;
        public int InventoryVersion;
        /// <summary>Baú da cidade (só chega com o baú aberto perto da guardiã).</summary>
        public readonly Item?[] Vault = new Item?[Items.Vault.Capacity];
        public long VaultGold;
        public bool VaultOpen;
        public int VaultVersion;
        /// <summary>Troca aberta (@TRADE): parceiro, ouro, travas e itens dos dois lados.</summary>
        public bool TradeOpen;
        public string TradePartner = "", TradeInviteFrom = "";
        public long MyTradeGold, TheirTradeGold;
        public bool MyTradeLocked, MyTradeConfirmed, TheirTradeLocked, TheirTradeConfirmed;
        public readonly List<(int slot, Item item)> MyTradeItems = new List<(int, Item)>();
        public readonly List<Item> TheirTradeItems = new List<Item>();
        public int TradeVersion;
        /// <summary>Guilda do próprio personagem (@GUILD): nome, cargo (0 membro, 1 oficial, 2 líder) e membros.</summary>
        public string GuildName = "", GuildInviteFrom = "", GuildInviteName = "";
        public int GuildRank;
        /// <summary>Aliança da guilda (@ALLY): a principal e as guildas, ela primeiro; vazio = sem aliança (ADR-0016, Decisão 18).</summary>
        public string AllyPrincipal = "", AllyInviteFrom = "";
        public readonly List<string> AllyGuilds = new List<string>();
        /// <summary>Vitrine aberta (@PSHOP): de quem é, título, se está aberta e os anúncios (espaço, preço, item).</summary>
        public string ShopOwner = "", ShopTitle = "";
        /// <summary>Último ranking recebido (@RANK): tipo (GERAL, GUA, ARC, PAT, GUILDAS) e as linhas já separadas.</summary>
        public string RankKind = "";
        public readonly List<string[]> RankRows = new List<string[]>();
        public int RankVersion;
        /// <summary>Guerra de guildas em andamento (@EV WAR): guildas, placar e segundos restantes (contados localmente).</summary>
        public string WarA = "", WarB = "", WarInviteFrom = "";
        public int WarScoreA, WarScoreB;
        public double WarEndsLocal;
        public bool AtWar => WarA != "";
        public bool ShopIsOpen, ShopVisible;
        /// <summary>Loja de compra vista (@BSHOP): de quem é, título, aberta e os pedidos (item, quantos ainda quer, preço por unidade).</summary>
        public string BuyShopOwner = "", BuyShopTitle = "";
        public bool BuyShopIsOpen, BuyShopVisible;
        public readonly List<(int itemId, int remaining, long unit)> BuyOrders = new List<(int, int, long)>();
        public int BuyShopVersion;
        public readonly List<(int slot, long price, Item item)> ShopListings = new List<(int, long, Item)>();
        /// <summary>Preço em runas de cada anúncio da vitrine, por espaço, no texto do protocolo ("AURORA:2,ECLIPSE:1").</summary>
        public readonly Dictionary<int, string> ShopRunes = new Dictionary<int, string>();
        public readonly List<(string name, int rank, bool online)> GuildMembers = new List<(string, int, bool)>();
        /// <summary>Mapa atual (vem no @WELCOME e no @ME).</summary>
        public int MapId = 1;
        /// <summary>Muda quando o mapa muda (o cliente reconstrói o mundo).</summary>
        public int MapVersion;
        public bool EventRunning; public string EventName = "";
        /// <summary>Próximo evento da agenda (<c>@EV NEXT</c>, ADR-0013 Decisão 9): nome, quando começa no tempo local do cliente e a
        /// hora de Brasília que o servidor mandou. Nome vazio: não há evento na agenda.</summary>
        public string NextEventName = "", NextEventClock = "";
        public double NextEventAtLocal;
        /// <summary>A HUD só mostra a contagem nos últimos 10 minutos (design/ux/hud.md, item 19).</summary>
        public const double NextEventShowSeconds = 600;

        /// <summary>Segundos até o próximo evento começar (0 se já passou ou não há).</summary>
        public double NextEventSecondsLeft => NextEventName.Length == 0 ? 0 : Math.Max(0, NextEventAtLocal - LocalTime);

        /// <summary>
        /// Texto da contagem na HUD, "Invasão em 4:32", ou vazio quando não mostra: sem evento, faltando mais de 10 min, já na hora
        /// ou com um evento em andamento (aí vale a faixa do evento).
        /// </summary>
        public string NextEventCountdown()
        {
            double left = NextEventSecondsLeft;
            if (EventRunning || left <= 0 || left > NextEventShowSeconds) return "";
            int secs = (int)Math.Ceiling(left);
            return $"{NextEventName} em {secs / 60}:{secs % 60:00}";
        }
        /// <summary>Vigília da Chama (<c>@EV VIGIL;chama;máx;onda;ondas;ativo</c>): estado da Pira para a barra do HUD no Santuário.</summary>
        public int VigilFlame, VigilFlameMax, VigilWave, VigilWaves; public bool VigilActive;
        /// <summary>Guia da primeira hora (<c>@EV GUIA;passo;total;texto</c>): passo 0 = sem guia (concluído ou herói antigo).</summary>
        public int GuideStep, GuideTotal; public string GuideText = "";
        /// <summary>Placar da Fenda para quem está na Escarpa (<c>@EV RIFT;onda;lugar;dano;segundos;noPlacar</c>; onda 0 = fechada).</summary>
        public int RiftWave, RiftPlace, RiftSecondsLeft, RiftBoard; public long RiftDamage;
        /// <summary>Arena do Crepúsculo (<c>@EV ARENA;rodada;rodadas;vivos;lutadores;raio;segundos;meus pontos;ativa</c>).</summary>
        public int ArenaRound, ArenaRounds, ArenaAlive, ArenaFighters, ArenaSecondsLeft, ArenaPoints; public float ArenaRadius; public bool ArenaActive;
        /// <summary>Na Arena só assistindo (entrou depois do início ou saiu e voltou); campo 9 do <c>@EV ARENA</c>.</summary>
        public bool ArenaSpectator;

        /// <summary>A última recusa do servidor a mostrar na HUD (o cliente alimenta com o comando e a resposta).</summary>
        public readonly RefusalFeed Refusals = new RefusalFeed();

        public void AddLog(string channel, string text)
        {
            Log.Add(new LogLine { Channel = channel, Text = text, Time = LocalTime });
            if (Log.Count > 200) Log.RemoveAt(0);
        }

        public void Process(string line)
        {
            if (line.Length == 0) return;
            if (line[0] != '@')
            {
                LastReply = line;
                if (line.StartsWith("ERR ")) AddLog("err", line.Substring(4));
                else if (line.StartsWith("FAIL ")) AddLog("fail", line.Substring(5));
                else if (line.StartsWith("OK ") && line.Length > 3 && !line.StartsWith("OK chars") && line != "OK pong") AddLog("ok", line.Substring(3)); // a lista de personagens vai para a tela de seleção
                return;
            }
            int sp = line.IndexOf(' ');
            string tag = sp < 0 ? line : line.Substring(0, sp);
            string body = sp < 0 ? "" : line.Substring(sp + 1);
            // Linha truncada, corrompida ou de outra versão: conta e segue. Lançar aqui pararia a leitura da rede no Unity e as
            // respostas seguintes iriam para o pedido errado. Num @S quebrado o cliente pede o mundo de novo.
            try { ProcessTagged(tag, body); }
            catch (Exception)
            {
                BadLines++;
                LastBadLine = line.Length > 200 ? line.Substring(0, 200) : line;
                if (tag == "@S") WantRefresh("linha corrompida", unknownId: false);
            }
        }

        /// <summary>Linhas do servidor que não deu para ler (diagnóstico; o esperado é 0).</summary>
        public int BadLines;
        /// <summary>A última delas (até 200 caracteres), para o registro de erro.</summary>
        public string LastBadLine = "";

        private void ProcessTagged(string tag, string body)
        {
            switch (tag)
            {
                case "@WELCOME":
                {
                    var w = body.Split(' ');
                    MyId = PI(w[0]);
                    WelcomeCount++; TransitPending = false;
                    int map = w.Length > 1 ? PI(w[1]) : 1;
                    // só o "!" do @S apaga entidades (ADR-0014 Decisão 7); aqui o mapa novo só sobe a versão
                    if (map != MapId) { MapId = map; VaultOpen = false; MapVersion++; }
                    break;
                }
                case "@VAULT": ParseVault(body); break;
                case "@TRADE": ParseTrade(body); break;
                case "@GUILD": ParseGuild(body); break;
                case "@SIEGE": ParseSiege(body); break;
                case "@ALLY": ParseAlly(body); break;
                case "@PSHOP": ParseShop(body); break;
                case "@BSHOP": ParseBuyShop(body); break;
                case "@RANK":
                {
                    var rp = body.Split(ListSep);
                    RankKind = rp[0]; RankRows.Clear();
                    for (int i = 1; i < rp.Length; i++) RankRows.Add(rp[i].Split(Sep));
                    RankVersion++;
                    break;
                }
                case "@S": ParseSnapshot(body); break;
                case "@ME": ParseMe(body); break;
                case "@ASC": ParseAscension(body); break;
                case "@INV": ParseInventory(body); break;
                case "@EV": ParseEvent(body); break;
            }
        }

        /// <summary>Entidade que saiu no último @S e por quê (0 saiu da vista, 1 morreu, 2 mudou de mapa); a vista pode tocar a morte.</summary>
        public event Action<EntityState, int>? EntityRemoved;
        /// <summary>O cliente perdeu o fio do @S (id desconhecido num <c>~</c>/<c>-</c>): o jogo manda <c>REFRESH</c> e zera a flag.</summary>
        public bool RefreshWanted;
        /// <summary>Quantos <c>~</c>/<c>-</c> chegaram com id desconhecido desde o começo (diagnóstico; o soak espera 0).</summary>
        public int UnknownIds;
        private double _lastRefreshLocal = -999;
        public const double RefreshCooldown = 10;

        private void WantRefresh(string why, bool unknownId = true)
        {
            if (unknownId) UnknownIds++;
            if (LocalTime - _lastRefreshLocal < RefreshCooldown) return;
            _lastRefreshLocal = LocalTime; RefreshWanted = true;
            AddLog("sys", "Sincronizando o mundo com o servidor (" + why + ").");
        }

        /// <summary>@S com ficha e movimento (ADR-0014): <c>!</c> recomeça, <c>+</c> cria ou atualiza a ficha, <c>~</c> mexe em quem
        /// existe e <c>-</c> apaga. Entidade parada e sem mudança não vem.</summary>
        private void ParseSnapshot(string body)
        {
            var parts = body.Split(ListSep);
            ServerTime = PF(parts[0]); _serverTimeAtLocal = LocalTime;
            for (int i = 1; i < parts.Length; i++)
            {
                var item = parts[i];
                if (item == "!") { Entities.Clear(); continue; }
                var f = item.Split(Sep);
                if (f.Length < 2) continue;
                switch (f[0])
                {
                    case "+": ParsePlus(f); break;
                    case "~":
                    {
                        int id = PI(f[1]);
                        if (!Entities.TryGetValue(id, out var e)) { WantRefresh("~ " + id); break; }
                        e.X = PF(f[2]); e.Z = PF(f[3]); e.Hp = PI(f[4]); e.MaxHp = PI(f[5]);
                        if (e.Kind == EntityKind.Player && int.TryParse(f[6], out var dir)) e.Facing = dir;
                        e.LastSeen = ServerTime;
                        if (id == MyId || id == Me.Id) { Me.X = e.X; Me.Z = e.Z; }
                        break;
                    }
                    case "-":
                    {
                        int id = PI(f[1]);
                        if (!Entities.TryGetValue(id, out var e)) { WantRefresh("- " + id); break; }
                        Entities.Remove(id);
                        EntityRemoved?.Invoke(e, f.Length > 2 ? PI(f[2]) : 0);
                        break;
                    }
                }
            }
        }

        private void ParsePlus(string[] f)
        {
            int id = PI(f[2]);
            if (!Entities.TryGetValue(id, out var e)) { e = new EntityState { Id = id }; Entities[id] = e; }
            e.LastSeen = ServerTime;
            switch (f[1])
            {
                case "P":   // +;P;id;nome;nível;classe;grupo;infâmia;arma;aparência;guilda;loja;renascimentos;lado;líder;raça;profissão
                    e.Kind = EntityKind.Player; e.Name = f[3]; e.Level = PI(f[4]); e.TypeId = PI(f[5]); e.PartyId = PI(f[6]); e.Infamy = PI(f[7]);
                    e.WeaponId = PI(f[8]);
                    if (f[9] != e.Look) { e.Look = f[9]; e.Appearance = Appearance.Parse(f[9]); }
                    e.Guild = f[10]; e.Shop = f[11]; e.Rebirths = f.Length > 12 ? PI(f[12]) : 0;
                    e.Side = f.Length > 13 ? PI(f[13]) : -1;   // lado na batalha do cerco (−1 = fora dela)
                    e.SideLeader = f.Length > 14 && f[14] == "1";   // líder do lado (coroa)
                    e.Race = f.Length > 15 ? (Characters.Race)PI(f[15]) : Characters.Race.None;
                    e.ProfessionId = f.Length > 16 ? PI(f[16]) : 0;
                    break;
                case "M":   // +;M;id;def;dono
                {
                    e.Kind = EntityKind.Monster; e.TypeId = PI(f[3]); e.OwnerId = PI(f[4]);
                    var md = World.MonsterCatalog.Get(e.TypeId);
                    e.Name = md?.Name ?? "?"; e.Level = md?.Level ?? 0;
                    break;
                }
                case "B":   // +;B;id;tipo;dono;raio;valor
                    e.Kind = EntityKind.Banner; e.TypeId = PI(f[3]); e.Name = f[4]; e.Radius = PF(f[5]); e.Level = PI(f[6]);
                    break;
                case "S":   // +;S;id;tipo;lado;nível (estrutura do cerco: portão, estátua, torre; vida no "~")
                    e.Kind = EntityKind.Structure; e.TypeId = PI(f[3]); e.OwnerId = PI(f[4]); e.Level = f.Length > 5 ? PI(f[5]) : 0;
                    e.Name = e.TypeId == 0 ? "Portão da Fortaleza" : e.TypeId == 1 ? "Estátua Guardiã" : e.TypeId == 2 ? "Torre de Guarda" : "Pedra da Vida";
                    e.Side = e.OwnerId;
                    break;
                case "D":   // +;D;id;item;nível;raridade;nome
                    e.Kind = EntityKind.Drop; e.TypeId = PI(f[3]); e.ItemLevel = PI(f[4]); e.Rarity = (ItemRarity)PI(f[5]); e.Name = f[6];
                    break;
            }
        }

        private void ParseMe(string body)
        {
            var f = body.Split(Sep); int k = 0;
            var m = Me;
            m.Id = PI(f[k++]); m.Name = f[k++]; m.Class = (CharacterClass)PI(f[k++]); m.Level = PI(f[k++]); m.Exp = PL(f[k++]); m.ExpNext = PL(f[k++]);
            m.Hp = PI(f[k++]); m.MaxHp = PI(f[k++]); m.Mp = PI(f[k++]); m.MaxMp = PI(f[k++]); m.Gold = PL(f[k++]); m.FreePoints = PI(f[k++]);
            m.Str = PI(f[k++]); m.Agi = PI(f[k++]); m.Vit = PI(f[k++]); m.Ene = PI(f[k++]); m.Rebirths = PI(f[k++]);
            m.MinDmg = PI(f[k++]); m.MaxDmg = PI(f[k++]); m.MinMag = PI(f[k++]); m.MaxMag = PI(f[k++]); m.Defense = PI(f[k++]);
            m.AttackRate = PI(f[k++]); m.DefenseRate = PI(f[k++]); m.PartyId = PI(f[k++]); m.Infamy = PI(f[k++]);
            // X e Z vazios desde o 0.19: a posição do próprio herói vem do "~" dele no @S
            { var xs = f[k++]; var zs = f[k++]; if (xs.Length > 0) m.X = PF(xs); if (zs.Length > 0) m.Z = PF(zs); }
            if (k < f.Length) { int map = PI(f[k++]); if (map != MapId) { MapId = map; MapVersion++; } }
            Effects.Clear(); Cooldowns.Clear();
            if (k < f.Length && f[k].Length > 0)
                foreach (var e in f[k].Split(','))
                {
                    var p = e.Substring(1).Split(':');
                    switch (e[0])
                    {
                        case 'B': Effects.Add(new ActiveEffect { Kind = (Combat.BuffKind)PI(p[0]), Value = PI(p[1]), Expires = PF(p[2]) }); break;
                        case 'A': Effects.Add(new ActiveEffect { Kind = (Combat.BuffKind)PI(p[0]), Value = PI(p[1]), Aura = true }); break;
                        case 'C': Cooldowns[PI(p[0])] = PF(p[1]); break;
                    }
                }
            k++;
            // HUD v4: vigor, escudo e atalhos Q/W/E/R (servidores antigos não mandam)
            if (k + 3 < f.Length) { m.Vigor = PI(f[k++]); m.MaxVigor = PI(f[k++]); m.Shield = PI(f[k++]); m.MaxShield = PI(f[k++]); }
            if (k < f.Length)
            {
                var q = f[k++].Split(',');
                for (int i = 0; i < m.Quick.Length; i++) m.Quick[i] = i < q.Length && q[i].Length > 0 ? PI(q[i]) : 0;
            }
            // skills que tem e atalhos 1–9/0 (servidores antigos não mandam)
            if (k + 1 < f.Length)
            {
                m.Skills.Clear();
                foreach (var x in f[k++].Split(',')) if (x.Length > 0) m.Skills.Add(PI(x));
                var b = f[k++].Split(',');
                for (int i = 0; i < m.SkillBar.Length; i++) m.SkillBar[i] = i < b.Length && b[i].Length > 0 ? PI(b[i]) : 0;
            }
            m.Cmd = k < f.Length && f[k].Length > 0 ? PI(f[k++]) : 0;   // Comando (só o Comandante; servidores antigos não mandam)
            // Direção 2.0: raça e profissão (servidores antigos não mandam)
            if (k + 1 < f.Length) { m.Race = (Race)PI(f[k++]); m.ProfessionId = PI(f[k++]); }
            if (k + 1 < f.Length) { m.Karma = PI(f[k++]); m.PkCount = PI(f[k++]); }
        }

        // ----- Árvore da Ascensão (@ASC liberado;nível;exp;próximo;pontos;nó:rank,...) -----
        public bool AscUnlocked; public int AscLevel, AscPoints; public long AscExp, AscNext;
        public readonly Dictionary<int, int> AscRanks = new Dictionary<int, int>();
        /// <summary>Maestria de skills (campos 7 e 8 do @ASC): pontos livres e rank por skill.</summary>
        public int MasteryPoints;
        public readonly Dictionary<int, int> MasteryRanks = new Dictionary<int, int>();
        public int AscVersion;

        private void ParseAscension(string body)
        {
            var f = body.Split(Sep);
            if (f.Length < 5) return;
            AscUnlocked = f[0] == "1"; AscLevel = PI(f[1]); AscExp = PL(f[2]); AscNext = PL(f[3]); AscPoints = PI(f[4]);
            AscRanks.Clear();
            if (f.Length > 5 && f[5].Length > 0)
                foreach (var e in f[5].Split(','))
                {
                    var kv = e.Split(':');
                    if (kv.Length == 2) AscRanks[PI(kv[0])] = PI(kv[1]);
                }
            MasteryPoints = f.Length > 6 ? PI(f[6]) : 0;
            MasteryRanks.Clear();
            if (f.Length > 7 && f[7].Length > 0)
                foreach (var e in f[7].Split(','))
                {
                    var kv = e.Split(':');
                    if (kv.Length == 2) MasteryRanks[PI(kv[0])] = PI(kv[1]);
                }
            AscVersion++;
        }

        /// <summary>Buffs e auras ativos no meu herói (Expires em tempo do servidor; aura dura enquanto estiver no raio).</summary>
        public readonly List<ActiveEffect> Effects = new List<ActiveEffect>();
        /// <summary>Skill → horário do servidor em que fica pronta.</summary>
        public readonly Dictionary<int, float> Cooldowns = new Dictionary<int, float>();

        /// <summary>Quanto falta (s) para a skill sair da recarga, no relógio local estimado do servidor.</summary>
        public float CooldownLeft(int skillId) => Cooldowns.TryGetValue(skillId, out var t) ? System.Math.Max(0f, t - ServerTimeNow) : 0f;

        /// <summary>Tempo do servidor estimado agora (último snapshot + tempo local decorrido desde ele).</summary>
        public float ServerTimeNow => (float)(ServerTime + (LocalTime - _serverTimeAtLocal));
        private double _serverTimeAtLocal;

        public static Item? ParseItem(string[] f, int start)
        {
            var def = ItemDatabase.Get(PI(f[start]));
            if (def == null) return null;
            return Item.Restore(def, PI(f[start + 1]), PI(f[start + 2]), f[start + 3] == "1", f[start + 4] == "1", PI(f[start + 5]), (AscendedOption)PI(f[start + 6]), PI(f[start + 7]));
        }

        private void ParseInventory(string body)
        {
            var parts = body.Split(ListSep);
            Me.Gold = PL(parts[0]);
            Array.Clear(Inventory, 0, Inventory.Length);
            Equipment.Clear();
            for (int i = 1; i < parts.Length; i++)
            {
                var f = parts[i].Split(Sep);
                var it = ParseItem(f, 2);
                if (it == null) continue;
                if (f[0] == "I") { int slot = PI(f[1]); if (slot >= 0 && slot < Inventory.Length) Inventory[slot] = it; }
                else Equipment[(EquipSlot)PI(f[1])] = it;
            }
            InventoryVersion++;
        }

        private void ParseVault(string body)
        {
            if (body == "CLOSE") { VaultOpen = false; VaultVersion++; return; }
            var parts = body.Split(ListSep);
            VaultGold = PL(parts[0]);
            Array.Clear(Vault, 0, Vault.Length);
            for (int i = 1; i < parts.Length; i++)
            {
                var f = parts[i].Split(Sep);
                var it = ParseItem(f, 2);
                if (it == null) continue;
                int slot = PI(f[1]);
                if (slot >= 0 && slot < Vault.Length) Vault[slot] = it;
            }
            VaultOpen = true;
            VaultVersion++;
        }

        private void ParseBuyShop(string body)
        {
            var p = body.Split(ListSep);
            BuyShopOwner = p[0]; BuyShopTitle = p.Length > 1 ? p[1] : ""; BuyShopIsOpen = p.Length > 2 && p[2] == "1";
            BuyOrders.Clear();
            for (int i = 3; i < p.Length; i++)
            {
                var f = p[i].Split(Sep);
                if (f.Length < 3) continue;
                BuyOrders.Add((PI(f[0]), PI(f[1]), PL(f[2])));
            }
            BuyShopVisible = true;
            BuyShopVersion++;
        }

        private void ParseShop(string body)
        {
            var p = body.Split(ListSep);
            ShopOwner = p[0]; ShopTitle = p.Length > 1 ? p[1] : ""; ShopIsOpen = p.Length > 2 && p[2] == "1";
            ShopListings.Clear(); ShopRunes.Clear();
            for (int i = 3; i < p.Length; i++)
            {
                var f = p[i].Split(Sep);
                if (f.Length < 3) continue;
                var it = ParseItem(f, 3);
                if (it == null) continue;
                ShopListings.Add((PI(f[0]), PL(f[1]), it));
                if (f[2].Length > 0) ShopRunes[PI(f[0])] = f[2];
            }
            ShopVisible = true;
        }

        /// <summary>Lados da batalha do cerco: id → (cor, guilda principal). Vazio fora da batalha.</summary>
        /// <summary>
        /// <c>@EV TRANSIT;cerco|volta</c>: o herói saiu do mapa e está indo para (ou voltando da) batalha do cerco. O cliente mostra a
        /// tela de carregamento e não manda comandos de mundo até o próximo <c>@WELCOME</c> (ADR-0015 Decisão 13).
        /// </summary>
        public bool TransitPending;
        /// <summary>"cerco" (indo) ou "volta".</summary>
        public string TransitKind = "";
        /// <summary>Campeão da Arena desta semana ("" = nenhum): título sobre o nome dele (<c>@EV CHAMP;nome</c>, event-arena.md §3.8).</summary>
        public string ArenaChampion = "";
        /// <summary>Quantos <c>@WELCOME</c> chegaram (a tela de trânsito fecha no próximo, mesmo sem trocar de mapa).</summary>
        public int WelcomeCount;

        public readonly Dictionary<int, (int Color, string Guild)> SiegeSides = new Dictionary<int, (int, string)>();
        /// <summary>Estado da batalha (<c>@SIEGE STATE</c>): lado defensor, escudo, selo, tempo e placar.</summary>
        public int SiegeDefender = -1, SiegeSealSide = -1, SiegeSealSeconds, SiegeSecondsLeft;
        public bool SiegeShield;
        public readonly Dictionary<int, int> SiegeKills = new Dictionary<int, int>();

        /// <summary><c>@SIEGE SIDES id:cor:guilda|…</c> e <c>@SIEGE STATE defensor;escudo;ladoDoSelo;sSelo;sFaltam;lado:abates,…</c>.</summary>
        private void ParseSiege(string body)
        {
            int sp = body.IndexOf(' ');
            string kind = sp < 0 ? body : body.Substring(0, sp), rest = sp < 0 ? "" : body.Substring(sp + 1);
            if (kind == "SIDES")
            {
                SiegeSides.Clear();
                foreach (var part in rest.Split('|'))
                {
                    var f = part.Split(':');
                    if (f.Length >= 3) SiegeSides[PI(f[0])] = (PI(f[1]), f[2]);
                }
            }
            else if (kind == "STATE")
            {
                var f = rest.Split(';');
                if (f.Length < 5) return;
                SiegeDefender = PI(f[0]); SiegeShield = f[1] == "1"; SiegeSealSide = PI(f[2]); SiegeSealSeconds = PI(f[3]); SiegeSecondsLeft = PI(f[4]);
                SiegeKills.Clear();
                if (f.Length > 5)
                    foreach (var kv in f[5].Split(','))
                    {
                        var p = kv.Split(':');
                        if (p.Length == 2) SiegeKills[PI(p[0])] = PI(p[1]);
                    }
            }
        }

        private void ParseGuild(string body)
        {
            GuildMembers.Clear();
            if (body == "NONE") { GuildName = ""; GuildRank = 0; return; }
            var p = body.Split(ListSep);
            GuildName = p[0];
            GuildRank = PI(p[1]);
            for (int i = 2; i < p.Length; i++)
            {
                var f = p[i].Split(Sep);
                if (f.Length >= 3) GuildMembers.Add((f[0], PI(f[1]), f[2] == "1"));
            }
            GuildInviteName = "";
        }

        /// <summary><c>@ALLY principal|g1,g2,g3</c> ou <c>@ALLY NONE</c>.</summary>
        private void ParseAlly(string body)
        {
            AllyGuilds.Clear();
            if (body == "NONE" || body == "") { AllyPrincipal = ""; return; }
            var p = body.Split(ListSep);
            AllyPrincipal = p[0];
            if (p.Length > 1) foreach (var g in p[1].Split(',')) if (g != "") AllyGuilds.Add(g);
            AllyInviteFrom = "";
        }

        private void ParseTrade(string body)
        {
            TradeVersion++;
            if (body == "CLOSE") { TradeOpen = false; MyTradeItems.Clear(); TheirTradeItems.Clear(); return; }
            var p = body.Split(ListSep);
            TradePartner = p[0];
            MyTradeGold = PL(p[1]); MyTradeLocked = p[2] == "1"; MyTradeConfirmed = p[3] == "1";
            TheirTradeGold = PL(p[4]); TheirTradeLocked = p[5] == "1"; TheirTradeConfirmed = p[6] == "1";
            MyTradeItems.Clear(); TheirTradeItems.Clear();
            for (int i = 7; i < p.Length; i++)
            {
                var f = p[i].Split(Sep);
                var it = ParseItem(f, 2);
                if (it == null) continue;
                if (f[0] == "M") MyTradeItems.Add((PI(f[1]), it)); else TheirTradeItems.Add(it);
            }
            TradeOpen = true;
            TradeInviteFrom = "";
        }

        private void ParseEvent(string body)
        {
            int semi = body.IndexOf(Sep);
            string type = semi < 0 ? body : body.Substring(0, semi);
            string rest = semi < 0 ? "" : body.Substring(semi + 1);
            string[] f = type == "CHAT" ? rest.Split(new[] { Sep }, 3) : (type == "SYS" ? new[] { rest } : rest.Split(Sep));
            var ev = new GameEvent { Type = type, F = f };
            switch (type)
            {
                case "SYS": AddLog("sys", rest); break;
                case "TRANSIT": TransitPending = true; TransitKind = f[0]; break;
                case "CHAMP": ArenaChampion = f[0]; break;   // tela de carregamento até o próximo @WELCOME
                case "CHAT": AddLog(f[0], $"{f[1]}: {(f.Length > 2 ? f[2] : "")}"); break;
                case "INVITE": PendingInvite = f[0]; AddLog("sys", $"{f[0]} convidou você para um grupo (tecla P para aceitar)."); break;
                case "PARTY":
                    PartyMembers.Clear();
                    PartyLeaderId = f.Length > 1 && f[1] != "" ? PI(f[1]) : 0;
                    if (f.Length > 2 && f[2] != "")
                        foreach (var m in f[2].Split(','))
                        {
                            var kv = m.Split(':');
                            if (kv.Length == 2) PartyMembers.Add((PI(kv[0]), kv[1]));
                        }
                    break;
                case "EVENT": EventRunning = f[0] == "1"; EventName = f.Length > 1 ? f[1] : ""; break;
                case "NEXT":
                    if (f.Length < 2) break;
                    NextEventName = f[0]; NextEventAtLocal = LocalTime + PF(f[1]); NextEventClock = f.Length > 2 ? f[2] : "";
                    break;
                case "ARENA":
                    if (f.Length < 8) break;
                    ArenaRound = PI(f[0]); ArenaRounds = PI(f[1]); ArenaAlive = PI(f[2]); ArenaFighters = PI(f[3]); ArenaRadius = PF(f[4]);
                    ArenaSecondsLeft = PI(f[5]); ArenaPoints = PI(f[6]); ArenaActive = f[7] == "1"; ArenaSpectator = f.Length > 8 && f[8] == "1";
                    break;
                case "RIFT":
                    if (f.Length < 5) break;
                    RiftWave = PI(f[0]); RiftPlace = PI(f[1]); RiftDamage = PL(f[2]); RiftSecondsLeft = PI(f[3]); RiftBoard = PI(f[4]);
                    break;
                case "GUIA":
                    if (f.Length < 2) break;
                    GuideStep = PI(f[0]); GuideTotal = PI(f[1]); GuideText = f.Length > 2 ? f[2] : "";
                    break;
                case "VIGIL":
                    if (f.Length < 5) break;
                    VigilFlame = PI(f[0]); VigilFlameMax = PI(f[1]); VigilWave = PI(f[2]); VigilWaves = PI(f[3]); VigilActive = f[4] == "1";
                    break;
                case "TRADEREQ": TradeInviteFrom = f[0]; AddLog("sys", $"{f[0]} quer trocar com você."); break;
                case "WAR":
                    WarA = f[0]; WarB = f[1]; WarScoreA = PI(f[2]); WarScoreB = PI(f[3]); WarEndsLocal = LocalTime + PF(f[4]); WarInviteFrom = "";
                    break;
                case "WAREND": WarA = WarB = ""; break;
                case "WARINVITE": WarInviteFrom = f[0]; break;
                case "ALLYINVITE": AllyInviteFrom = f[0]; AddLog("sys", $"{(f.Length > 1 ? f[1] : f[0])} convidou a sua guilda para a aliança de {f[0]} (tecla G)."); break;
                case "GINVITE": GuildInviteName = f[0]; GuildInviteFrom = f.Length > 1 ? f[1] : ""; AddLog("sys", $"{GuildInviteFrom} convidou você para a guilda {f[0]} (tecla G)."); break;
            }
            Events.Enqueue(ev);
            if (Events.Count > 500) Events.Dequeue();
        }
    }
}
