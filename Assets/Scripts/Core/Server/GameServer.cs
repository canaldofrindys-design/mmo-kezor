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
    public sealed class ServerOptions
    {
        public int? Seed;
        /// <summary>Libera comandos GM para todas as contas (só para teste). Normalmente use <see cref="GmAccounts"/>.</summary>
        public bool AllowGm;
        /// <summary>Contas com comandos GM (como os GMs de um servidor online). O servidor deste PC marca a conta do dono.</summary>
        public readonly HashSet<string> GmAccounts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        /// <summary>Registro do servidor (entradas, saídas, GM, trocas). Null = sem registro. O servidor dedicado escreve no console.</summary>
        public Action<string>? Log;
        /// <summary>Snapshot a cada N ticks, por contador (ADR-0014): com 33,3 ms por tick, 3 = 10 Hz.</summary>
        public int SnapshotEveryTicks = 3;
        /// <summary>Teto do dt de um tick (ADR-0014): um tick lento não faz o mundo pular; o tempo de jogo fica para trás.</summary>
        public float MaxTickDt = 0.1f;
        public float ViewRange = 60f;   // AOI: a câmera mais alta mostra mais chão
        /// <summary>Relógio de parede (UTC) da agenda dos eventos (ADR-0013). Testes passam um <see cref="FakeClock"/>.</summary>
        public IClock Clock = new SystemClock();
        /// <summary>Horários fixos dos eventos. Null = os do GDD (Invasão toda hora cheia, Fenda nas meias horas ímpares, Brasília).</summary>
        public EventSchedule? Schedule;
        /// <summary>Como montar este World: mapas, eventos, ranking/guildas locais e regras de PvP (ADR-0015 Decisão 1). Padrão = canal de hoje.</summary>
        public WorldOptions World = new WorldOptions();
        /// <summary>Carência em tempo de jogo depois de ligar: a agenda não dispara antes disso (os testes usam 99999 para desligar).</summary>
        public float EventFirstDelay;
        public float EventDuration = 300f;
        /// <summary>Fenda da Geada Rubra (Escarpa): tempo para fechar (segundos). Quando abre vem da agenda.</summary>
        public float RiftDuration = 600f;
        /// <summary>Exige conta (REGISTER/AUTH) para criar e jogar. Todo servidor de verdade (dedicado e o deste PC) liga isto;
        /// desligado só nos testes automáticos, que criam heróis direto.</summary>
        public bool RequireAccounts;
        /// <summary>Salva todos os personagens e contas online a cada N segundos (0 = só ao desconectar).</summary>
        public float AutosaveSeconds = 60f;
        /// <summary>
        /// Em quantos ticks o autosave se espalha (Persistência 007, AC-3): cada tick grava no máximo ceil(online / N) heróis,
        /// em vez de todos no mesmo tick. 150 ticks = 5 s a 30 Hz. 1 = todos no mesmo tick (como antes).
        /// </summary>
        public int AutosaveSpreadTicks = 150;
        /// <summary>Iterações do PBKDF2 (menos nos testes).</summary>
        public int PasswordIterations = PasswordHasher.DefaultIterations;
        /// <summary>Nome e canal mostrados na lista de servidores do login (STATUS) e limite de jogadores no mundo.</summary>
        public string ServerName = "Kezor";
        public int Channel = 1;
        public int MaxPlayers = 500;
        /// <summary>Taxa de experiência do servidor (MU oficial = 1x). Multiplica toda a experiência de monstros.</summary>
        public float ExperienceRate = 1f;

        // VERTICAL SLICE - NOT FOR PRODUCTION ("Primeiro brilho", prototypes/kezor-vertical-slice/PLAN.md, 2026-11-30)
        /// <summary>Multiplica a chance de runa por abate (1 = MU). A fatia usa <see cref="SliceRuneDropRate"/>.</summary>
        public int RuneDropRate = 1;
        /// <summary>Modo fatia: herói novo nasce no nível <see cref="SliceStartLevel"/> com a arma inicial +<see cref="SliceStartWeaponLevel"/>.</summary>
        public bool SliceStart;
        public const int SliceRuneDropRate = 5, SliceStartLevel = 15, SliceStartWeaponLevel = 6;
    }

    /// <summary>
    /// Servidor autoritativo de Kezor. Toda regra roda aqui; o cliente só envia intenções.
    /// Thread-safety: chamar Handle/Tick sempre da mesma thread (os hosts de rede enfileiram mensagens).
    /// </summary>
    public sealed partial class GameServer
    {
        public const long StartingGold = 20_000;
        public const float AttackCooldownSeconds = 0.6f;
        public const float PickRange = 2.5f;
        public const float RangeTolerance = 0.6f;
        public const float ReservedSeconds = 30f, GroundItemSeconds = 90f; // reserva 30 s (decidido por Alex Lima em 2026-11-29)

        private readonly IRandom _rng;
        private readonly ICharacterRepository _repo;
        private readonly IAccountRepository _accounts;
        private readonly Ranking _ranking = new Ranking();
        private readonly IRankingRepository? _rankRepo;
        public Ranking Ranking => _ranking;
        private double _autosaveAcc;
        private readonly Queue<int> _autosaveQueue = new Queue<int>();
        private int _autosavePerTick;
        private readonly ArcaneForge _forge;
        private readonly ServerOptions _opt;
        private readonly Dictionary<int, Session> _sessions = new Dictionary<int, Session>();
        private readonly Dictionary<int, Monster> _monsters = new Dictionary<int, Monster>();
        private readonly Dictionary<int, GroundItem> _ground = new Dictionary<int, GroundItem>();
        private readonly Dictionary<int, Party> _parties = new Dictionary<int, Party>();
        private readonly Dictionary<int, int> _partyOf = new Dictionary<int, int>(); // charId -> partyId
        /// <summary>Um contador de ids para todas as entidades deste World, que nunca reusa (ADR-0014).</summary>
        private readonly EntityIds _ids = new EntityIds();
        private int _nextPartyId = 1;
        private double _time;
        private long _tickCount;
        private readonly List<Session> _tickSessions = new List<Session>();
        /// <summary>Último golpe de um jogador em outro (atacante, vítima) → tempo. Base da legítima defesa do PK.</summary>
        private readonly Dictionary<(int, int), double> _pvpHits = new Dictionary<(int, int), double>();
        /// <summary>Legítima defesa: quem foi atacado nos últimos 60 s pode revidar e matar sem virar PK.</summary>
        public const double SelfDefenseSeconds = 60;

        /// <summary>Mapa principal (Vale de Brasalume, onde fica a vila).</summary>
        public MapDefinition Map => _maps[MapDefinition.ValeId];
        private readonly Dictionary<int, MapDefinition> _maps;
        private readonly Dictionary<int, Pathfinder> _paths = new Dictionary<int, Pathfinder>();
        public IReadOnlyDictionary<int, MapDefinition> Maps => _maps;
        public MapDefinition MapOf(int id) => _maps.TryGetValue(id, out var m) ? m : Map;
        /// <summary>Buscas A* feitas por este World desde o início (diagnóstico e testes).</summary>
        public int PathSearches { get { int n = 0; foreach (var p in _paths.Values) n += p.Searches; return n; } }
        private Pathfinder PathOf(int mapId)
        {
            if (!_paths.TryGetValue(mapId, out var p)) _paths[mapId] = p = new Pathfinder(MapOf(mapId));
            return p;
        }
        public const float PortalCooldown = 2f;
        /// <summary>Convite de grupo vence em 30 s (decidido por Alex Lima em 2026-11-29).</summary>
        public const double PartyInviteSeconds = 30;
        public double Time => _time;
        public IReadOnlyDictionary<int, Monster> Monsters => _monsters;
        public IReadOnlyDictionary<int, GroundItem> GroundItems => _ground;

        public sealed class Session
        {
            public int Id;
            public Character? Character;
            public double LastAttackTime = -999, LastPotionTime = -999, LastChatTime = -999;
            public readonly List<string> Outbox = new List<string>();
            // Intenções em andamento (executadas no Tick)
            public bool HasMove; public float MoveX, MoveZ;
            public int AutoTargetId;      // ataque básico contínuo
            public int PendingSkill = -1; // skill única a usar no alvo
            public int PendingUtility = -1; // buff/estandarte/eco pedido durante o intervalo do ataque: sai assim que der
            public int PendingPick;       // item no chão a pegar
            public readonly ComboTracker Combo = new ComboTracker();
            public readonly EmberFlow Flow = new EmberFlow();
            /// <summary>Recarga das skills com Cooldown (id -> quando volta).</summary>
            public readonly Dictionary<int, double> SkillReadyAt = new Dictionary<int, double>();
            public int SentInvVersion = -1;
            /// <summary>Próximo aviso de "nível máximo: renasça" (no 400 sem o último renascimento).</summary>
            public double MaxLevelNoticeAt;
            public string LastMe = "";
            /// <summary>O que o cliente já tem de cada entidade à vista (ADR-0014 Decisão 6): id → assinaturas do último envio.</summary>
            public readonly Dictionary<int, KnownEntity> Known = new Dictionary<int, KnownEntity>();
            /// <summary>O próximo @S recomeça do zero (<c>!</c>): PLAY, troca de mapa, RESUME ou REFRESH.</summary>
            public bool Restart = true;
            public double LastRefreshAt = -999;
            public int PendingInviteFrom;
            /// <summary>A conexão caiu com operação de cofre aberta: sai do mundo quando o Realm responder (ADR-0016, Decisão 6).</summary>
            public bool CloseAfterGold;
            /// <summary>Canal de origem: conexão ligada a outro World (a batalha); as linhas vão para lá (-1 = não).</summary>
            public int RoutedTo = -1;
            /// <summary>Canal de origem: herói a caminho (gravado e fora do mundo); linhas da conexão são descartadas.</summary>
            public bool InTransit;
            /// <summary>World da batalha: sessão convidada; a conexão de verdade é esta, no canal de origem (-1 = sessão comum).</summary>
            public int OriginWorld = -1, OriginSession;
            public double PendingInviteAt;
            /// <summary>Conta autenticada nesta conexão (null = convidado).</summary>
            public Account? Account;
            /// <summary>IP de onde veio a conexão ("" em testes sem rede).</summary>
            public string Address = "";
            /// <summary>Caminho calculado pelo A* até o destino atual (null = linha reta).</summary>
            public List<(float x, float z)>? Path;
            public float PathTx = float.NaN, PathTz = float.NaN;
            /// <summary>O A* não achou caminho até (PathTx, PathTz): não tenta de novo a cada tick até o destino mudar.</summary>
            public bool PathFailed;
            /// <summary>Velocidade atual do herói (aceleração e freio, movimento-e-camera.md) e a direção do último passo.</summary>
            public float SpeedNow, StepDirX, StepDirZ, StepX, StepZ;
            /// <summary>Tick do último passo: se o herói ficou um tick parado, a próxima arrancada começa do zero.</summary>
            public long StepTick = -10;
            public double PortalReadyAt;
            /// <summary>Baú aberto (perto da guardiã): recebe @VAULT quando muda.</summary>
            public bool VaultOpen;
            /// <summary>Lease do baú da conta dado pelo Realm (0 = sem lease) e a última vez que a sessão mexeu no baú.</summary>
            public long VaultLeaseId;
            public DateTime VaultLeaseUsed;
            public int SentVaultVersion = int.MinValue;
            public int SentAscVersion = int.MinValue;
            public void ClearIntent() { HasMove = false; AutoTargetId = 0; PendingSkill = -1; PendingPick = 0; }
        }

        public GameServer(IRandom? rng = null, ICharacterRepository? repo = null, ServerOptions? options = null, IAccountRepository? accounts = null, IGuildRepository? guilds = null)
        {
            _opt = options ?? new ServerOptions();
            _rng = rng ?? new SystemRandom(_opt.Seed);
            _repo = repo ?? new InMemoryCharacterRepository();
            _accounts = accounts ?? (repo as IAccountRepository) ?? new InMemoryAccountRepository();
            InitGuilds(guilds ?? repo as IGuildRepository);
            if (!_opt.World.LocalRankingAndGuilds) _localGuilds = null;   // World sem guildas próprias (batalha do cerco): só as cópias do Realm
            _rankRepo = _opt.World.LocalRankingAndGuilds ? repo as IRankingRepository : null;
            if (_rankRepo != null) { try { _ranking.Load(_rankRepo.LoadRanking()); } catch (Exception e) { Console.Error.WriteLine("[Kezor] ranking: " + e.Message); } }
            _forge = new ArcaneForge(_rng);
            _maps = MapDefinition.CreateAll();
            if (_opt.World.MapIds != null)
            {
                foreach (var id in _maps.Keys.ToList())
                    if (id != MapDefinition.ValeId && Array.IndexOf(_opt.World.MapIds, id) < 0) _maps.Remove(id);
            }
            else _maps.Remove(MapDefinition.FortressBattleId);   // os canais montam os mapas 1–5; o 105 é só do World 0 do cerco (ADR-0015)   // os canais montam os mapas 1–5; o 105 é só do World 0 do cerco (ADR-0015)
            _pvp = _opt.World.Rules?.Invoke(new PvpContext(this)) ?? CreateSiegeBattle() ?? new DefaultPvpRules(new PvpContext(this));
            _schedule = _opt.Schedule ?? DefaultSchedule(_opt.Log);
            _scheduleCursor = new ScheduleCursor(_opt.Clock.UtcNow);   // ligar no meio de um horário: aquele não acontece
            foreach (var map in _maps.Values.OrderBy(mm => mm.Id))
                foreach (var g in map.Spawns)
                    for (int i = 0; i < g.Count; i++)
                    {
                        float x = g.X, z = g.Z;
                        for (int tries = 0; tries < 12; tries++)   // ponto andável dentro do raio (masmorras têm paredes)
                        {
                            float a = _rng.Range(0, 6.2831f), r = _rng.Range(0, g.Radius);
                            float cx = g.X + (float)Math.Cos(a) * r, cz = g.Z + (float)Math.Sin(a) * r;
                            if (!map.IsBlocked(cx, cz)) { x = cx; z = cz; break; }
                        }
                        Spawn(g.Monster, map.Id, x, z);
                    }
            InitSiegeField();
        }

        /// <summary>Cria um monstro no Vale (evento) ou no mapa dado.</summary>
        public Monster Spawn(MonsterDefinition def, float x, float z) => Spawn(def, MapDefinition.ValeId, x, z);

        public Monster Spawn(MonsterDefinition def, int mapId, float x, float z)
        {
            var map = MapOf(mapId);
            var m = new Monster(_ids.Next(), def, map.ClampCoord(x), map.ClampCoord(z)) { MapId = map.Id };
            m.StateTimer = _rng.Range(0.5f, 4f);
            _monsters[m.Id] = m;
            return m;
        }

        // ------------------------------------------------------------ sessões
        public Session Connect(int sessionId) => Connect(sessionId, "");

        /// <summary>Nova conexão (o host TCP passa o IP, usado nos limites de tentativas de login e no registro).</summary>
        public Session Connect(int sessionId, string address)
        {
            var s = new Session { Id = sessionId, Address = address ?? "" };
            _sessions[sessionId] = s;
            return s;
        }

        public void Disconnect(int sessionId)
        {
            if (!_sessions.TryGetValue(sessionId, out var s)) return;
            if (DisconnectRouted(s)) return;   // a batalha (ou o trânsito) grava e solta a conta
            if (s.Character != null && HasGoldOp(s.Character)) { s.CloseAfterGold = true; return; }   // grava e solta a conta depois da resposta
            LeaveWorld(s);
            TokenAfterDisconnect(s);
            RealmLogout(s);
            _sessions.Remove(sessionId);
        }

        public Character? GetCharacter(int sessionId) => _sessions.TryGetValue(sessionId, out var s) ? s.Character : null;
        public Session? GetSession(int sessionId) => _sessions.TryGetValue(sessionId, out var s) ? s : null;
        public IEnumerable<int> SessionIds => _sessions.Keys;

        /// <summary>Retira as mensagens pendentes de uma sessão (o host envia pela rede).</summary>
        public List<string>? DrainOutbox(int sessionId)
        {
            if (!_sessions.TryGetValue(sessionId, out var s) || s.Outbox.Count == 0) return null;
            var l = new List<string>(s.Outbox);
            s.Outbox.Clear();
            return l;
        }

        private IEnumerable<Session> Online => _sessions.Values.Where(s => s.Character != null);
        private Session? SessionOf(int charId) => _sessions.Values.FirstOrDefault(s => s.Character != null && s.Character.Id == charId);
        private Character? CharById(int id) => SessionOf(id)?.Character;
        private Character? CharByName(string name) => Online.Select(s => s.Character!).FirstOrDefault(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));

        private void Push(Session s, string msg) => s.Outbox.Add(msg);
        private void Push(Character c, string msg) { var s = SessionOf(c.Id); if (s != null) s.Outbox.Add(msg); }
        private void Broadcast(string msg) { foreach (var s in Online) s.Outbox.Add(msg); }
        private void BroadcastNear(int mapId, float x, float z, string msg)
        {
            foreach (var s in Online)
                if (s.Character!.MapId == mapId && MathK.Dist(s.Character.X, s.Character.Z, x, z) <= _opt.ViewRange) s.Outbox.Add(msg);
        }
        private void Sys(Session s, string text) => Push(s, "@EV SYS;" + Clean(text));
        private void Sys(Character c, string text) => Push(c, "@EV SYS;" + Clean(text));
        private void SysAll(string text) => Broadcast("@EV SYS;" + Clean(text));

        // ------------------------------------------------------------ comandos
        /// <summary>Processa um comando e retorna a resposta. Mensagens extras vão para o Outbox da sessão.</summary>
        public string Handle(int sessionId, string line)
        {
            var result = HandleLine(sessionId, line);
            if (result.StartsWith("OK") && _sessions.TryGetValue(sessionId, out var gs) && gs.Character is Character gc)
            {   // guia da primeira hora: comandos que deram certo contam como sinais
                int sp = line.TrimStart().IndexOf(' ');
                string verb = (sp < 0 ? line.Trim() : line.TrimStart().Substring(0, sp)).ToUpperInvariant();
                GuideAfterCommand(gc, verb, result);
            }
            return result;
        }

        private string HandleLine(int sessionId, string line)
        {
            if (!_sessions.TryGetValue(sessionId, out var s)) s = Connect(sessionId);
            if (RouteLine(s, line)) return Deferred;   // conexão ligada à batalha do cerco, ou herói em trânsito (ADR-0015 Decisão 5)
            if (HoldWhileWaiting(s, line)) return Deferred;   // login esperando o Realm: responde depois, na ordem (ADR-0016 Decisão 17)
            var parts = line.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "ERR comando vazio";
            string cmd = parts[0].ToUpperInvariant();
            try
            {
                if (cmd == "STATUS") return Status();
                if (cmd == "CREATE") return Create(s, parts);
                if (cmd == "LOGIN") return Login(s, parts);
                if (cmd == "REGISTER") return Register(s, parts);
                if (cmd == "AUTH") return Auth(s, parts);
                if (cmd == "CHARS") return Chars(s);
                if (cmd == "PLAY") return Play(s, parts);
                if (cmd == "DELCHAR") return DeleteChar(s, parts);
                if (cmd == "PING") return "OK pong";
                if (cmd == "EVENTOS" || cmd == "AGENDA") return AgendaCmd();   // funciona também na tela de seleção
                if (cmd == "REFRESH") return Refresh(s);
                if (cmd == "HELLO") return Hello(s, parts);
                if (cmd == "RESUME") return Resume(s, parts);
                if (cmd == "SELECT") return BackToSelect(s);
                if (cmd == "PASS") return ChangePassword(s, parts);   // troca de senha (seguranca-login-tls story 007)
                if (cmd == "HELP") return "OK REGISTER <conta> <senha> | AUTH <conta> <senha> | CHARS | PLAY <nome> | CREATE <nome> <GUA|ARC|PAT|LAM|COM|INV|PUN> [HUM|SIL|UMB|CIN|ROC] | PROF [INFO|LIST|CHANGE <id>] | CRAFT LIST [pág] [MINHA]|INFO <id>|MAKE <id> [vezes] | ASSIST <membro> | BUYSHOP OPEN <nome>|ADD <itemId> <qtd> <ouro>|REMOVE <itemId>|CLOSE|MINE|VIEW <jogador>|SELL <jogador> <itemId> <slot> <qtd> <ouro> | LOGIN <nome> | MOVE <x> <z> | STOP | ATTACK <id> | SKILL <skillId> <id> | PICK <id> | " +
                                          "ADD <STR|AGI|VIT|ENE> <n> | STATS | LOOK | INV | EQUIP <slot> | UNEQUIP <RightHand|Helm..> | USE <slot> | RUNE <runa> <alvo> | " +
                                          "FORGEPREVIEW <s1,s2,..> | FORGE <s1,s2,..> | BUY <itemId> [qtd] | SELL <slot> | REPAIR | QUICK <0-3> <itemId> | USEQ <0-3> | SKILLBAR <0-9> <skillId|0> | REBIRTH | ASC INFO|LEARN <nó>|RESET | MST INFO|LEARN <skill>|RESET | SAY <texto> | " +
                                          "PARTY INVITE <nome>|ACCEPT|LEAVE | MOUNT | WARP [destino] | VAULT | VPUT <slot> [qtd] [casa] | VTAKE <slot> [qtd] [casa] | IMOVE <de> <para> | VMOVE <de> <para> | VGOLDIN <n> | VGOLDOUT <n> | VCLOSE | TRADE <nome>|ACCEPT|DECLINE|ADD <slot>|REMOVE <slot>|GOLD <n>|LOCK|CONFIRM|CANCEL | GUILD CREATE|INVITE|ACCEPT|LEAVE|KICK|PROMOTE|DEMOTE|DISBAND|INFO|WAR <guilda>|WARACCEPT|WARDECLINE|WARINFO | GSAY <texto> | ASAY <texto> | RANKING [GERAL|GUILDAS|ARENA|GUA|ARC|PAT|LAM|COM|INV|PUN] | SIEGE INFO|REGISTER|INSIGNIA <n>|LIST [ADD|REMOVE <herói>]|SEALER <herói>|UPGRADE <PORTAO|ESTATUA> <VIDA|DEFESA>|TAX <0-10>|SEAL|STONE | SHOP OPEN <nome>|ADD <slot> <preço>|REMOVE <slot>|CLOSE|VIEW <jogador>|BUY <jogador> <slot> <preço> | W <nome> <texto> | ONLINE | EVENTOS | RITMO [ZERAR] | SELECT | PASS <senha atual> <senha nova> | PING" + (IsGm(s) ? " | GM KICK <nome> [motivo]|BAN <conta> <dias|perm> [motivo]|UNBAN <conta>|MUTE <nome> [min]|UNMUTE <nome>|INFO <nome>|GOTO <nome>|BRING <nome>|AVISO <texto>|LEVEL <n>|GOLD <n>|RUNES|SKILLS|EVENT|RIFT|VIGIL|ARENA|ASC <n>|HEAL|ITEM <id> [nível]" : "");
                var c = s.Character;
                if (c == null) return "ERR faça LOGIN ou CREATE primeiro";
                if ((cmd == "SAY" || cmd == "W" || cmd == "WHISPER" || cmd == "GSAY" || cmd == "ASAY") && MutedError(s) is string muted) return muted;
                if (VaultLeaseGate(s, c, cmd, line) is string leaseWait) return leaseWait;   // baú: um dono por vez no Realm
                switch (cmd)
                {
                    case "MOVE": return AnyShopOpen(s) ? "ERR feche a loja para andar (SHOP CLOSE)" : Move(s, c, parts);
                    case "STOP": s.ClearIntent(); return "OK";
                    case "ATTACK": return AnyShopOpen(s) ? "ERR feche a loja primeiro" : Attack(s, c, parts);
                    case "SKILL": return AnyShopOpen(s) ? "ERR feche a loja primeiro" : Skill(s, c, parts);
                    case "PICK": return AnyShopOpen(s) ? "ERR feche a loja primeiro" : Pick(s, c, parts);
                    case "STATS": return Stats(c);
                    case "RITMO":
                        if (parts.Length > 1 && parts[1].ToUpperInvariant() == "ZERAR") { c.Hunt.Reset(_time); return "OK ritmo zerado: a contagem começa agora"; }
                        return "OK " + c.Hunt.Describe(_time);
                    case "ADD": return AddPoint(c, parts);
                    case "LOOK": return Look(c);
                    case "INV": s.SentInvVersion = -1; return Inv(c);
                    case "EQUIP": return c.Equip(Int(parts, 1), out var e1) ? "OK equipado" : "ERR " + e1;
                    case "UNEQUIP": return Enum.TryParse<EquipSlot>(parts[1], true, out var es) && c.Unequip(es, out var e3) ? "OK" : "ERR não foi possível desequipar";
                    case "USE": return Use(s, c, parts);
                    case "QUICK": return Quick(c, parts);
                    case "SKILLBAR": return SkillBarCmd(c, parts);
                    case "ASC": return AscensionCmd(s, c, parts);
                    case "PROF": return ProfessionCmd(c, parts);
                    case "CRAFT": return CraftCmd(c, parts);
                    case "ASSIST": return AnyShopOpen(s) ? "ERR feche a loja primeiro" : AssistCmd(s, c, parts);
                    case "BUYSHOP": return s.OriginWorld >= 0 ? NoTransferInBattle : BuyShopCmd(s, c, parts, line);
                    case "MST": return MasteryCmd(s, c, parts);
                    case "USEQ": return UseQuick(s, c, parts);
                    case "RUNE": return Rune(c, parts);
                    case "FORGEPREVIEW": return ForgePreview(c, parts);
                    case "FORGE": return Forge(c, parts);
                    case "BUY": return Buy(c, parts);
                    case "SELL": return Sell(c, parts);
                    case "REPAIR": return Repair(c);
                    case "REBIRTH": if (!c.TryRebirth(out var e2)) return "ERR " + e2; RankUpdate(c); return $"OK renascimento #{c.Rebirths}, pontos livres {c.FreePoints}";
                    case "SAY": return Say(s, c, line.Trim().Substring(3).Trim());
                    case "PARTY": return PartyCmd(c, parts);
                    case "MOUNT": return MountCmd(c);
                    case "WARP": return Warp(s, c, parts);
                    case "TRADE": return s.OriginWorld >= 0 ? NoTransferInBattle : TradeCmd(s, c, parts);
                    case "GUILD": return GuildCmd(s, c, parts);
                    case "SHOP": return s.OriginWorld >= 0 ? NoTransferInBattle : ShopCmd(s, c, parts, line);
                    case "RANKING": return RankingCmd(s, c, parts);
                    case "SIEGE": return SiegeCmd(s, c, parts);
                    case "GSAY": return GuildSay(s, c, line.Trim().Substring(4).Trim());
                    case "ASAY": return AllianceSay(s, c, line.Trim().Substring(4).Trim());
                    case "VAULT": return VaultOpen(s, c);
                    case "VCLOSE": ReleaseVaultLease(s, notifyClient: false); return "OK";
                    case "VPUT": return VaultPut(s, c, parts);
                    case "IMOVE": return c.Inventory.MoveOrSwap(Int(parts, 1), Int(parts, 2), out var sw) ? (sw >= 0 ? $"OK troca {sw}" : "OK") : "ERR não cabe aí";
                    case "DROP": return s.OriginWorld >= 0 ? NoTransferInBattle : DropToGround(c, parts);
                    case "VMOVE": { var w = NearVault(c); if (w != "") return w; return c.Vault.Items.MoveOrSwap(Int(parts, 1), Int(parts, 2), out var vsw) ? (vsw >= 0 ? $"OK troca {vsw}" : "OK") : "ERR não cabe aí"; }
                    case "VTAKE": return VaultTake(s, c, parts);
                    case "VGOLDIN": return VaultGold(s, c, parts, true);
                    case "VGOLDOUT": return VaultGold(s, c, parts, false);
                    case "GM": return IsGm(s) ? Gm(s, c, parts) : "ERR comandos GM desativados para esta conta";
                    case "W": case "WHISPER": return Whisper(s, c, parts);
                    case "ONLINE": return OnlineList();
                    default: return "ERR comando desconhecido (HELP)";
                }
            }
            catch (FormatException) { return "ERR argumento inválido"; }
            catch (OverflowException) { return "ERR argumento inválido"; }
            catch (IndexOutOfRangeException) { return "ERR argumentos faltando"; }
            finally { if (s.Character != null && s.Character.Inventory.Version != s.SentInvVersion) SendInventory(s); }
        }

        private static int Int(string[] p, int i) => PI(p[i]);

        /// <summary>Jogadores no mundo agora (sessões com herói).</summary>
        public int OnlineCount => _sessions.Values.Count(x => x.Character != null);

        /// <summary>STATUS (funciona sem login): "OK status nome;canal;online;máximo;versão" para a lista de servidores.</summary>
        private string Status() => $"OK status {Clean(_opt.ServerName)};{_opt.Channel};{OccupiedSlots};{_opt.MaxPlayers};{Protocol.GameVersion}";   // vagas ocupadas: conta quem está no cerco e as vagas guardadas

        private string Create(Session s, string[] p)
        {
            if (s.Character != null) return "ERR já conectado";
            if (_opt.RequireAccounts && s.Account == null) return "ERR entre na sua conta primeiro (AUTH ou REGISTER)";
            if (s.Account != null && s.Account.Characters.Count >= Account.MaxCharacters) return $"ERR limite de {Account.MaxCharacters} personagens por conta";
            string name = p[1];
            if (name.Length < 3 || name.Length > 12 || !name.All(char.IsLetterOrDigit)) return "ERR nome deve ter 3-12 letras/números";
            if (_repo.Load(name) != null) return "ERR nome em uso";
            if (!ClassDefinition.TryParse(p[2], out var cls)) return "ERR classe inválida (GUA, ARC, PAT, LAM, COM, INV ou PUN)";
            // Direção 2.0: raça opcional (HUM, SIL, UMB, CIN, ROC); sem ela, a raça padrão da classe
            Race race;
            if (p.Length > 3)
            {
                if (!RaceDefinition.TryParse(p[3], out race)) return "ERR raça inválida (HUM, SIL, UMB, CIN ou ROC)";
                var rd = RaceDefinition.Get(race);
                if (!rd.Allows(cls)) return $"ERR {rd.DisplayName} não pode ser {ClassDefinition.Get(cls).DisplayName}";
            }
            else race = RaceDefinition.DefaultFor(cls);
            if (_realm != null && s.Account != null) return BeginCreate(s, name, cls, race);   // nome reservado em todos os canais antes de gravar
            return CreateNow(s, name, cls, race);
        }

        /// <summary>Monta o herói novo e grava (nome e limite já conferidos).</summary>
        private string CreateNow(Session s, string name, CharacterClass cls, Race race)
        {
            var c = new Character(_ids.Next(), name, cls, race) { Gold = StartingGold };
            var starter = cls switch
            {
                CharacterClass.Warden => ItemDatabase.IronBlade,
                CharacterClass.Arcanist => ItemDatabase.ApprenticeStaff,
                CharacterClass.Bladeweaver => ItemDatabase.RuneShortblade,
                CharacterClass.Commander => ItemDatabase.RecruitSpear,
                CharacterClass.Invoker => ItemDatabase.LesserEchoTome,
                CharacterClass.EmberFist => ItemDatabase.RawhideFists,
                _ => ItemDatabase.HuntingBow
            };
            c.Inventory.TryAdd(new Item(starter) { Level = _opt.SliceStart ? ServerOptions.SliceStartWeaponLevel : 0 }, out var slot); c.Equip(slot, out _);
            c.Inventory.TryAdd(new Item(ItemDatabase.LeatherArmor), out slot); c.Equip(slot, out _);
            c.Inventory.TryAdd(new Item(ItemDatabase.LeatherBoots), out slot); c.Equip(slot, out _);
            c.Inventory.TryAdd(new Item(ItemDatabase.HealthPotion) { Quantity = 15 }, out _);
            c.Inventory.TryAdd(new Item(ItemDatabase.ManaPotion) { Quantity = 10 }, out _);
            if (_opt.SliceStart) ApplySliceStart(c);
            c.Hp = c.MaxHp;
            if (s.Account != null)
            {   // com conta: o personagem entra na lista e o jogador escolhe com PLAY
                var home = MapOf(c.MapId);             // já fica salvo na praça da cidade principal (onde nasce)
                c.X = home.RespawnX + _rng.Range(-2, 2); c.Z = home.RespawnZ + _rng.Range(-2, 2);
                c.AccountName = s.Account.Name;
                s.Account.Characters.Add(c.Name);
                _repo.Save(c);
                _accounts.Save(s.Account);
                return $"OK criado {c.Name} ({c.RaceDef.DisplayName} · {c.Def.DisplayName})";
            }
            _repo.Save(c);
            EnterWorld(s, c);
            return $"OK criado {c.Name} ({c.RaceDef.DisplayName} · {c.Def.DisplayName})";
        }

        // ------------------------------------------------------------ contas
        private static bool ValidAccountName(string n) => n.Length >= 3 && n.Length <= 16 && n.All(char.IsLetterOrDigit);

        private string Register(Session s, string[] p)
        {
            if (s.Character != null || s.Account != null) return "ERR já conectado";
            if (p.Length < 3) return "ERR use REGISTER <conta> <senha>";
            string name = p[1], pass = p[2];
            if (!ValidAccountName(name)) return "ERR a conta deve ter 3-16 letras/números";
            if (pass.Length < 6 || pass.Length > 64) return "ERR a senha deve ter 6-64 caracteres";
            if (_accounts.Load(name) != null) return "ERR conta já existe";
            if (_realm != null && _realm.HashesPasswords)   // o Realm reserva o nome e o worker faz o hash; a conta é criada na resposta
                return BeginRealmLogin(s, new Realm.RegisterRequest(WorldId, s.Id, name, IpKey(s), pass), name, LoginKind.Register);
            var a = new Account { Name = name, PasswordHash = PasswordHasher.Hash(pass, _opt.PasswordIterations), Created = WallNow };
            _accounts.Save(a);
            if (_realm != null) return BeginRealmLogin(s, a.Name, LoginKind.Register);   // a conta nova também passa a ser do Realm
            s.Account = a;
            IssueToken(s);
            LogLine($"conta criada: {a.Name} (sessão {s.Id}{(s.Address != "" ? ", " + s.Address : "")})");
            return $"OK conta {a.Name} criada";
        }

        private string Auth(Session s, string[] p)
        {
            if (s.Character != null || s.Account != null) return "ERR já conectado";
            if (p.Length < 3) return "ERR use AUTH <conta> <senha>";
            var a = _accounts.Load(p[1]);
            if (LoginBlocked(s) is string wait) return wait;
            if (_realm != null && _realm.HashesPasswords)   // ADR-0012: o hash roda no PasswordWorker, nunca na thread do World
                return BeginRealmLogin(s, new Realm.AuthRequest(WorldId, s.Id, a?.Name ?? p[1], IpKey(s), p[2], a?.PasswordHash), a?.Name ?? p[1], LoginKind.Auth);
            if (a == null || !PasswordHasher.Verify(p[2], a.PasswordHash)) { LoginFailed(s, p[1]); return "ERR conta ou senha incorretas"; }
            if (a.IsBanned(WallNow))
            {
                LogLine($"login recusado (conta banida): {a.Name} (sessão {s.Id})");
                return $"ERR esta conta está banida {Until(a.BannedUntil)}" + (a.BanReason.Length > 0 ? ": " + a.BanReason : "");
            }
            if (_realm != null) return BeginRealmLogin(s, a.Name, LoginKind.Auth);   // sessão única entre canais: quem decide é o Realm
            if (_sessions.Values.Any(o => o != s && o.Account != null && string.Equals(o.Account.Name, a.Name, StringComparison.OrdinalIgnoreCase)))
                return "ERR esta conta já está conectada";
            s.Account = a;
            IssueToken(s);
            LogLine($"login: {a.Name} (sessão {s.Id}{(s.Address != "" ? ", " + s.Address : "")})");
            return "OK " + CharList(a);
        }

        /// <summary>
        /// Lista dos personagens da conta para a tela de seleção, separada por "|":
        /// nome:classe:nível:renascimentos:guilda:cargo:aparência (a aparência monta o modelo com o equipamento).
        /// </summary>
        private string CharList(Account a)
        {
            var parts = new List<string>();
            foreach (var n in a.Characters)
            {
                var c = _repo.Load(n);
                if (c == null) continue;
                var g = GuildOf(c.Name);
                parts.Add($"{c.Name}:{(int)c.Class}:{c.Level}:{c.Rebirths}:{g?.Name ?? ""}:{(g != null ? (int)g.RankOf(c.Name) : -1)}:{Appearance.Encode(c)}");
            }
            return "chars " + string.Join("|", parts);
        }

        /// <summary>DELCHAR nome confirmação: apaga um personagem da conta (a confirmação é o nome digitado de novo).</summary>
        private string DeleteChar(Session s, string[] p)
        {
            if (s.Character != null) return "ERR saia do mundo antes";
            if (s.Account == null) return "ERR entre na sua conta primeiro";
            if (p.Length < 3) return "ERR use DELCHAR <nome> <nome de novo>";
            var name = s.Account.Characters.FirstOrDefault(n => string.Equals(n, p[1], StringComparison.OrdinalIgnoreCase));
            if (name == null) return "ERR personagem não é desta conta";
            if (!string.Equals(p[2], name, StringComparison.Ordinal)) return "ERR a confirmação não confere (digite o nome exato)";
            var g = GuildOf(name);
            if (g != null && g.RankOf(name) == GuildRank.Leader) return "ERR o líder precisa passar a liderança ou dissolver a guilda antes";
            if (g != null && IsSiegeLocked(g.Name)) return GuildService.SiegeLockedText;   // membro travado na semana do cerco (guildas story 006)
            if (g != null) GuildHeroDeleted(name);
            s.Account.Characters.Remove(name);
            _accounts.Save(s.Account);
            _repo.Delete(name);
            RankRemove(name);   // personagem apagado sai do ranking (do Realm, com ele ligado)
            return $"OK {name} foi apagado";
        }

        private string Chars(Session s) => s.Account == null ? "ERR entre na sua conta primeiro" : "OK " + CharList(s.Account);

        private string Play(Session s, string[] p)
        {
            if (s.Character != null) return "ERR já está no mundo";
            if (s.Account == null) return "ERR entre na sua conta primeiro";
            var name = s.Account.Characters.FirstOrDefault(n => string.Equals(n, p[1], StringComparison.OrdinalIgnoreCase));
            if (name == null) return "ERR personagem não é desta conta";
            if (_sessions.Values.Any(o => o.Character != null && string.Equals(o.Character.Name, name, StringComparison.OrdinalIgnoreCase))) return "ERR já conectado";
            var full = ChannelFullFor(s.Account.Name);   // vaga guardada do cerco e canal com mais vagas (maps-and-events.md §3.4)
            if (full != null) return full;
            var c = _repo.Load(name);
            SlotTaken(s.Account.Name);
            if (c == null) return "ERR personagem não encontrado";
            c.Id = _ids.Next();
            c.AccountName = s.Account.Name;
            c.Vault = s.Account.Vault;          // baú da conta, o mesmo para todos os personagens
            if (_realm != null && WorldId != SiegeWorldId && SiegePhaseNow == SiegePhase.Battle)
            {   // na batalha, quem caiu de dentro dela volta para lá; os outros entram aqui quando o Realm responder
                s.InTransit = true;
                _realm.Post(new Realm.SiegeEnterRequest(WorldId, s.Id, s.Account.Name, c.Name, HeroJson(c), Realm.SiegeEnterKind.Rejoin, WorldId));
                return $"OK bem-vindo, {c.Name}";
            }
            EnterWorld(s, c, keepPosition: true);
            if (_opt.SliceStart) s.Outbox.Add(SliceObjectiveNotice);   // VERTICAL SLICE - NOT FOR PRODUCTION
            LogLine($"entrou: {c.Name} nv {c.Level} (conta {s.Account.Name}) · {OnlineCount} online");
            return $"OK bem-vindo, {c.Name}";
        }

        /// <summary>Salva o personagem da sessão e a conta (com o baú).</summary>
        /// <summary>
        /// Na batalha do cerco o herói é convidado do World 0 e só grava ao sair (Fonte de Brasas). Item que passasse para outro
        /// herói (troca, loja, chão) ficaria gravado com quem saiu antes, e uma queda do World 0 devolveria o primeiro com ele também.
        /// </summary>
        private const string NoTransferInBattle = "ERR na batalha do cerco não há troca, loja nem itens largados no chão";

        private void SaveCharacter(Session s) => SaveTogether(s, null);

        /// <summary>
        /// Grava o herói e a conta de uma ou duas sessões (troca, loja de jogador). Com um banco <see cref="IAtomicSaver"/> vai
        /// tudo numa transação: uma queda no meio não deixa o item nos dois lados nem em nenhum (Persistência 009).
        /// </summary>
        private void SaveTogether(Session a, Session? b)
        {
            if (a.Character == null && (b == null || b.Character == null)) return;
            var chars = new List<Character>(2);
            var accounts = new List<Account>(2);
            foreach (var s in b == null ? new[] { a } : new[] { a, b })
            {
                if (s.Character == null || HasGoldOp(s.Character)) continue;   // herói com cofre pendente só grava pelo Realm
                if (s.OriginWorld >= 0) continue;   // convidado da batalha do cerco: só grava ao sair, na Fonte de Brasas
                RankUpdate(s.Character);
                chars.Add(s.Character);
                if (s.Account != null && !accounts.Contains(s.Account)) accounts.Add(s.Account);
            }
            try
            {
                if (_repo is IAtomicSaver atomic && ReferenceEquals(_repo, _accounts)) { atomic.SaveTogether(chars, accounts); return; }   // contas no mesmo banco
                foreach (var c in chars) _repo.Save(c);
                foreach (var acc in accounts) _accounts.Save(acc);
            }
            catch (Exception e) { Console.Error.WriteLine($"[Kezor] falha ao salvar {string.Join(", ", chars.Select(c => c.Name))}: {e.Message}"); }
        }

        /// <summary>
        /// Ouro em circulação entre os heróis online (mochila; o baú da conta fica no <see cref="EconomyAudit"/>). Vai para o log a
        /// cada ciclo de autosave, para medir a inflação no playtest (social-economy.md §3.5).
        /// </summary>
        public (int Heroes, long Gold) GoldOnline()
        {
            int n = 0; long g = 0;
            foreach (var s in Online) { n++; g += s.Character!.Gold; }
            return (n, g);
        }

        /// <summary>Começa um ciclo de autosave: enfileira quem está online; <see cref="AutosaveStep"/> grava uma fatia por tick.</summary>
        private void StartAutosave()
        {
            // ciclo anterior não terminou (intervalo menor que o espalhamento): grava o resto agora, para ninguém ficar sem salvar
            while (_autosaveQueue.Count > 0) if (_sessions.TryGetValue(_autosaveQueue.Dequeue(), out var late)) SaveCharacter(late);
            foreach (var s in _sessions.Values) if (s.Character != null) _autosaveQueue.Enqueue(s.Id);
            var (heroes, gold) = GoldOnline();
            if (heroes > 0) LogLine($"economia: {heroes} heróis online com {gold:N0} de ouro (média {gold / heroes:N0})");   // social-economy.md §3.5
            int spread = Math.Max(1, _opt.AutosaveSpreadTicks);
            _autosavePerTick = (_autosaveQueue.Count + spread - 1) / spread;
            SaveRanking();
        }

        private void AutosaveStep()
        {
            for (int n = 0; n < _autosavePerTick && _autosaveQueue.Count > 0; n++)
                if (_sessions.TryGetValue(_autosaveQueue.Dequeue(), out var s)) SaveCharacter(s);   // quem saiu já foi salvo ao sair
        }

        private void SaveRanking()
        {
            if (_realm != null) return;   // com Realm, o ranking é dele (ADR-0016 Decisão 14): o canal não grava por cima
            if (_rankRepo != null && _ranking.Dirty)
                try { _rankRepo.SaveRanking(_ranking.Entries); _ranking.MarkSaved(); } catch (Exception e) { Console.Error.WriteLine("[Kezor] ranking: " + e.Message); }
        }

        /// <summary>Salva todos os jogadores online (desligamento do servidor; o autosave usa fatias por tick).</summary>
        public void SaveAll()
        {
            foreach (var s in Online.ToList()) SaveCharacter(s);
            SaveRanking();
        }

        private string Login(Session s, string[] p)
        {
            if (s.Character != null) return "ERR já conectado";
            if (_opt.RequireAccounts) return "ERR este servidor usa contas (AUTH <conta> <senha>, depois PLAY <nome>)";
            var c = _repo.Load(p[1]);
            if (c == null) return "ERR personagem não existe";
            if (_sessions.Values.Any(o => o != s && o.Character == c)) return "ERR já conectado";
            EnterWorld(s, c, keepPosition: true);   // personagem salvo: volta onde saiu
            return $"OK bem-vindo de volta, {c.Name}";
        }

        private void EnterWorld(Session s, Character c, bool keepPosition = false)
        {
            FixFortressLogin(c);
            FixVigilLogin(c);
            FixArenaLogin(c);
            s.Character = c;
            s.ClearIntent();
            c.Hunt.Reset(_time);
            var map = MapOf(c.MapId);
            c.MapId = map.Id;
            // Herói salvo volta exatamente onde saiu (se o lugar não existir mais, o ponto livre mais perto); novo nasce na praça
            if (keepPosition && (c.X > 0 || c.Z > 0)) SaveData.FixPosition(c, map.LayoutVersion);
            else { c.X = map.RespawnX + _rng.Range(-2, 2); c.Z = map.RespawnZ + _rng.Range(-2, 2); }
            s.SentInvVersion = -1; s.LastMe = ""; s.SentAscVersion = int.MinValue; s.Restart = true;
            s.PortalReadyAt = _time + PortalCooldown;
            RankUpdate(c, always: true);
            Push(s, $"@WELCOME {c.Id} {map.Id}");
            if (_arenaChampion != "") Push(s, "@EV CHAMP;" + _arenaChampion);   // título do campeão da Arena (event-arena.md §3.8)
            Sys(s, $"Bem-vindo a {map.Name}! Clique no chão para andar, clique num monstro para atacar.");
            Push(s, GuideLine(c.Guide));
            Push(s, NextEventLine());   // contagem do próximo evento na HUD (ADR-0013 Decisão 9)
            BroadcastExcept(s, $"@EV SYS;{c.Name} entrou no mundo.");
            GuildHeroEntered(s, c);
        }

        private void BroadcastExcept(Session except, string msg) { foreach (var o in Online) if (o != except) o.Outbox.Add(msg); }

        private string Move(Session s, Character c, string[] p)
        {
            if (!TryPF(p[1], out var x) || !TryPF(p[2], out var z)) return "ERR coordenadas inválidas";
            s.ClearIntent();
            var map = MapOf(c.MapId);
            s.HasMove = true; s.MoveX = map.ClampCoord(x); s.MoveZ = map.ClampCoord(z);
            return "OK";
        }

        private bool TryGetTarget(int id, out ICombatant? t)
        {
            if (_monsters.TryGetValue(id, out var m)) { t = m.IsDead || m.IsSummon ? null : m; return t != null; }
            var ch = CharById(id);
            t = ch != null && !ch.IsDead ? ch : null;
            return t != null;
        }

        private string CanAttackPlayer(Character a, Character b) => a.MapId == MapDefinition.ArenaId && HasArena ? ArenaCanAttack(a, b) : _pvp.CanAttack(a, b);

        /// <summary>"" = pode bater no alvo: herói pelas regras de PvP, estrutura do cerco pela regra de estrutura, monstro sempre.</summary>
        private string CanAttackTarget(Character a, ICombatant t) => t switch
        {
            Character tc => CanAttackPlayer(a, tc),
            Monster m when m.Def.Structure => _siegeField?.Of(m) is SiegeStructureState st ? _pvp.CanAttackStructure(a, st) : "",
            _ => "",
        };

        private string Attack(Session s, Character c, string[] p)
        {
            int id = Int(p, 1);
            if (!TryGetTarget(id, out var t) || t!.MapId != c.MapId) return "ERR alvo inválido";
            { var why = CanAttackTarget(c, t); if (why != "") return "ERR " + why; }
            s.ClearIntent();
            s.AutoTargetId = id;
            c.Dismount(); // não se luta montado
            return "OK";
        }

        private string Skill(Session s, Character c, string[] p)
        {
            var skill = SkillCatalog.Find(Int(p, 1));
            if (skill == null) return "ERR skill inexistente";
            if ((skill.Classes & ClassDefinition.MaskOf(c.Class)) == 0) return "ERR sua classe não usa essa skill";
            if (!c.HasSkill(skill))
                return skill.Source == SkillSource.Weapon ? $"ERR {skill.Name} vem de uma arma com Skill equipada"
                     : $"ERR você ainda não aprendeu {skill.Name} (use o {SkillCatalog.BookName(skill).Split(':')[0].ToLowerInvariant()} da skill)";
            var missing = skill.MissingRequirement(c.Level, c.Stats);
            if (missing != "") return "ERR " + skill.Name + ": " + missing;
            if (c.Mp < c.ManaCostOf(skill)) return "ERR mana insuficiente";
            if (c.Vigor < skill.VigorCost) return "ERR vigor insuficiente";
            if (!skill.NeedsTarget) { c.Dismount(); return UseUtilitySkill(s, c, skill); }
            int id = Int(p, 2);
            if (!TryGetTarget(id, out var t) || t!.MapId != c.MapId) return "ERR alvo inválido";
            { var why = CanAttackTarget(c, t); if (why != "") return "ERR " + why; }
            s.HasMove = false; s.PendingPick = 0;
            s.AutoTargetId = id; s.PendingSkill = skill.Id;
            c.Dismount();
            return "OK";
        }

        private string Pick(Session s, Character c, string[] p)
        {
            int id = Int(p, 1);
            if (!_ground.ContainsKey(id)) return "ERR item não existe mais";
            s.ClearIntent();
            s.PendingPick = id;
            return "OK";
        }

        private static string MountCmd(Character c)
        {
            if (c.Mounted) { c.Dismount(); return "OK desmontou"; }
            return c.Mount(out var err) ? $"OK montou: {c.MountItem!.Def.Name} (+{c.MountItem.Def.MountSpeedPercent}% de velocidade)" : "ERR " + err;
        }

        // ------------------------------------------------------------ mascotes
        public const float PetCollectRange = 6f;
        public const int CollectorGoldBonusPercent = 10;
        private double _petAcc;

        /// <summary>Diabrete de Cinza: recolhe os itens do dono (ou livres) num raio de 6 m, sem o herói andar.</summary>
        private void TickPets(float dt)
        {
            _petAcc += dt;
            if (_petAcc < 0.5) return;
            _petAcc = 0;
            foreach (var s in Online)
            {
                var c = s.Character!;
                if (c.IsDead || c.ActivePet != PetType.Collector) continue;
                foreach (var g in _ground.Values.ToList())
                {
                    if (g.MapId != c.MapId || MathK.Dist(c.X, c.Z, g.X, g.Z) > PetCollectRange) continue;
                    bool mine = g.OwnerId == c.Id || (g.OwnerPartyId != 0 && _partyOf.TryGetValue(c.Id, out var pp) && pp == g.OwnerPartyId);
                    if (!mine && _time < g.ReservedUntil) continue;
                    SaveDropperFirst(g, c);
                    if (!c.Inventory.TryAdd(g.Item, out _)) break;
                    _ground.Remove(g.Id);
                    Sys(s, $"Diabrete recolheu: {g.Item.DisplayName}");
                }
            }
        }

        // ------------------------------------------------------------ tick
        public void Tick(float dt)
        {
            PumpRealmReplies();   // ADR-0010: cada thread lê a caixa no começo do próprio tick
            FlushTax();           // imposto cobrado desde o tick anterior vai ao dono das guildas (cerco story 009)
            if (dt <= 0) return;
            if (dt > _opt.MaxTickDt) dt = _opt.MaxTickDt;
            _time += dt;

            _tickSessions.Clear();
            _tickSessions.AddRange(_sessions.Values);   // cópia reaproveitada: a sessão pode sair no meio do laço
            foreach (var s in _tickSessions)
            {
                var c = s.Character;
                if (c == null) continue;
                c.InSafeZone = MapOf(c.MapId).InSafeZone(c.X, c.Z);
                c.TickVitals(dt);
                c.TickPk(dt);
                TickPlayer(s, c, dt);
                if (s.Character == c) GuideTick(c);
                if (s.Character == c && !c.IsDead) CheckPortals(s, c);
            }
            TickMonsters(dt);
            EvacuateFortressIfBattle();
            TickSiegeField(dt);
            TickSiegeBattle(dt);
            TickChannelSlots();
            TickArenaChampion();
            TickPets(dt);
            TickTrades();
            TickShops();
            TickBuyShops();
            TickBanners();
            TickWars(dt);
            TickGround();
            if (_opt.World.Events) TickSchedule();   // World sem eventos (batalha do cerco) não segue a agenda
            TickEvent(dt);
            TickRift(dt);
            TickVigil(dt);
            TickArena(dt);

            if (_opt.AutosaveSeconds > 0)
            {
                _autosaveAcc += dt;
                if (_autosaveAcc >= _opt.AutosaveSeconds) { _autosaveAcc = 0; StartAutosave(); }
            }
            AutosaveStep();
            TickVaultLeases(dt);

            if (_tickCount++ % Math.Max(1, _opt.SnapshotEveryTicks) == 0) SendSnapshots();   // por contador, não por soma de dt
            FlushGuests();   // convidados da batalha: a saída volta à conexão no canal de origem
        }

        /// <summary>
        /// Anda em direção a (tx, tz). Se a linha reta estiver livre vai direto; senão segue o caminho do A*
        /// (recalculado quando o destino muda mais de 1 m). Retorna true ao chegar a stopAt do destino.
        /// </summary>
        private bool StepChar(Session s, Character c, float tx, float tz, float dt, float stopAt)
        {
            var map = MapOf(c.MapId);
            float dx = tx - c.X, dz = tz - c.Z;
            float d = (float)Math.Sqrt(dx * dx + dz * dz);
            if (d <= stopAt) { s.Path = null; return true; }
            float wx = tx, wz = tz;
            bool routed = false;
            if (!map.LineClear(c.X, c.Z, tx, tz))
            {
                bool newTarget = float.IsNaN(s.PathTx) || MathK.Dist(s.PathTx, s.PathTz, tx, tz) > 1f;
                if (newTarget || (s.Path == null && !s.PathFailed))
                {   // destino sem caminho: segue reto (como antes), mas sem refazer o A* a cada tick (era o pico de tick com 100 heróis)
                    s.Path = PathOf(c.MapId).Find(c.X, c.Z, tx, tz);
                    s.PathTx = tx; s.PathTz = tz;
                    s.PathFailed = s.Path == null;
                }
                while (s.Path != null && s.Path.Count > 1 && MathK.Dist(c.X, c.Z, s.Path[0].x, s.Path[0].z) < 0.25f) s.Path.RemoveAt(0);
                if (s.Path != null && s.Path.Count > 0)
                {
                    wx = s.Path[0].x; wz = s.Path[0].z;
                    routed = s.Path.Count > 1;
                }
            }
            else { s.Path = null; s.PathFailed = false; }
            float sx = wx - c.X, sz = wz - c.Z, sd = (float)Math.Sqrt(sx * sx + sz * sz);
            if (sd < 0.0001f) return true;
            // dentro da vila e das zonas seguras o herói caminha (sem montaria); fora delas, corre
            float speed = !c.Mounted && map.InSafeZone(c.X, c.Z) ? Math.Min(c.MoveSpeed, TownWalkSpeed) : c.MoveSpeed;
            speed = HeroSpeed(s, speed, sx / sd, sz / sd, routed ? float.PositiveInfinity : Math.Max(0f, d - stopAt), dt);
            float step = Math.Min(speed * dt, routed ? sd : Math.Max(0f, d - stopAt));
            float x = c.X, z = c.Z;
            if (!map.TryStep(ref x, ref z, sx / sd, sz / sd, step)) { s.Path = null; return true; } // encurralado: para
            if (Math.Abs(x - c.X) + Math.Abs(z - c.Z) > 0.0001f) c.Facing = (float)(Math.Atan2(x - c.X, z - c.Z) * 180.0 / Math.PI);
            c.X = x; c.Z = z;
            return !routed && d - step <= stopAt + 0.001f;
        }

        /// <summary>Trote a pé na área segura (m/s). Era 2,2 (caminhada); subiu no remodelamento de movimento (movimento-e-camera.md).</summary>
        public const float TownWalkSpeed = 4.4f;

        /// <summary>Aceleração da arrancada e desaceleração da chegada do herói (m/s²): dá peso ao passo sem atrasar o clique.</summary>
        public const float HeroAccel = 22f, HeroBrake = 26f;
        /// <summary>Virada de mais de 90° no meio da corrida: a velocidade cai para esta fração (o corpo freia para virar).</summary>
        public const float HeroTurnKeep = 0.55f;
        /// <summary>Na chegada o herói nunca fica abaixo disto (m/s), para não se arrastar no último palmo.</summary>
        public const float HeroMinApproach = 1.2f;

        /// <summary>
        /// Velocidade do herói neste tick: acelera de <see cref="HeroAccel"/> até <paramref name="top"/>, perde parte numa
        /// virada brusca e freia com <see cref="HeroBrake"/> ao chegar no destino (<paramref name="left"/> = metros que faltam;
        /// infinito quando o caminho continua). Parou um tick: a próxima arrancada começa do zero.
        /// </summary>
        private float HeroSpeed(Session s, float top, float dirX, float dirZ, float left, float dt)
        {
            var c = s.Character;
            // parado no tick anterior, ou levado para outro lugar (portal, /warp, renascer): arranca do zero
            bool going = s.StepTick >= _tickCount - 1 && c != null && Math.Abs(c.X - s.StepX) + Math.Abs(c.Z - s.StepZ) < 1f;
            float v = going ? s.SpeedNow : 0f;
            if (going && v > 0f && dirX * s.StepDirX + dirZ * s.StepDirZ < 0f) v *= HeroTurnKeep;
            v = Math.Min(top, v + HeroAccel * dt);
            if (!float.IsInfinity(left)) v = Math.Min(v, Math.Max(HeroMinApproach, (float)Math.Sqrt(2f * HeroBrake * left)));
            s.SpeedNow = v; s.StepDirX = dirX; s.StepDirZ = dirZ; s.StepTick = _tickCount;
            if (c != null) { s.StepX = c.X + dirX * v * dt; s.StepZ = c.Z + dirZ * v * dt; }   // onde o passo deve terminar
            return v;
        }

        /// <summary>
        /// Metros percorridos em linha reta, saindo parado, em <paramref name="seconds"/> com velocidade máxima
        /// <paramref name="top"/> (sem contar o freio da chegada). Ex.: <c>DistanceFromRest(6.8f, 1f)</c> ≈ 5,75 m.
        /// </summary>
        public static float DistanceFromRest(float top, float seconds)
        {
            float tAcc = top / HeroAccel;
            return seconds <= tAcc ? 0.5f * HeroAccel * seconds * seconds : top * seconds - top * top / (2f * HeroAccel);
        }

        /// <summary>Portais: pisar no círculo leva ao outro mapa (nível mínimo do destino; 2 s de espera após chegar).</summary>
        private void CheckPortals(Session s, Character c)
        {
            if (_time < s.PortalReadyAt) return;
            foreach (var p in MapOf(c.MapId).Portals)
            {
                if (MathK.Dist(c.X, c.Z, p.X, p.Z) > p.Radius) continue;
                var dest = MapOf(p.TargetMap);
                s.PortalReadyAt = _time + PortalCooldown;
                if (c.Level < dest.MinLevel) { Sys(s, $"{dest.Name} exige nível {dest.MinLevel}."); return; }
                if (dest.Id == MapDefinition.FortressId && WorldId != SiegeWorldId && _realm != null && SiegePhaseNow == SiegePhase.Battle)
                { EnterSiegeFromPortal(s, c); return; }   // na batalha o portal leva à instância (ADR-0015 Decisão 5.1)
                if (dest.Id == MapDefinition.FortressId && FortressRefusal(c) is string no) { Sys(s, no.Substring(4)); return; }
                if (!EventMapOpen(dest)) { Sys(s, $"{dest.Name} só abre na hora do evento."); return; }
                Transfer(s, c, dest, p.TargetX, p.TargetZ);
                if (ArenaSpectator(c)) Sys(s, "[Arena] A luta já começou: você assiste da arquibancada.");
                return;
            }
        }

        /// <summary>Leva o personagem para outro mapa (portal, /warp ou morte).</summary>
        private void Transfer(Session? s, Character c, MapDefinition dest, float x, float z)
        {
            c.MapId = dest.Id;
            c.X = dest.ClampCoord(x); c.Z = dest.ClampCoord(z);
            c.Dismount();
            foreach (var m in _monsters.Values)
                if (m.TargetId == c.Id) { m.State = MonsterState.Return; m.TargetId = 0; }
            if (s == null) return;
            s.ClearIntent(); s.Path = null;
            s.PortalReadyAt = _time + PortalCooldown;
            s.LastMe = ""; s.Restart = true;
            Push(s, $"@WELCOME {c.Id} {dest.Id}");
            Sys(s, $"Você chegou a {dest.Name}.");
        }

        private void TickPlayer(Session s, Character c, float dt)
        {
            if (s.PendingUtility >= 0 && _time - s.LastAttackTime >= c.AttackCooldown)
            {   // skill sem alvo que chegou no meio do golpe: lança agora, sem interromper o ataque automático
                var u = SkillCatalog.Find(s.PendingUtility);
                s.PendingUtility = -1;
                if (u != null) { var r = UseUtilitySkill(s, c, u); if (r.StartsWith("ERR")) Sys(s, r.Substring(4)); }
            }
            if (s.PendingPick != 0)
            {
                if (!_ground.TryGetValue(s.PendingPick, out var g)) { s.PendingPick = 0; return; }
                if (g.MapId != c.MapId) { s.PendingPick = 0; return; }
                if (StepChar(s, c, g.X, g.Z, dt, PickRange * 0.8f)) { DoPick(s, c, g); s.PendingPick = 0; }
                return;
            }
            if (s.AutoTargetId != 0)
            {
                if (!TryGetTarget(s.AutoTargetId, out var t)) { s.AutoTargetId = 0; s.PendingSkill = -1; return; }
                if (CanAttackTarget(c, t!) != "") { s.AutoTargetId = 0; s.PendingSkill = -1; return; }
                var skill = s.PendingSkill >= 0 ? SkillCatalog.Find(s.PendingSkill)! : SkillCatalog.BasicAttack;
                float range = SkillCatalog.RangeOf(skill, c.Class);
                float d = MathK.Dist(c.X, c.Z, t!.X, t.Z);
                if (t.MapId != c.MapId) { s.AutoTargetId = 0; s.PendingSkill = -1; return; }
                if (d > range) { StepChar(s, c, t.X, t.Z, dt, range * 0.9f); return; }
                if (_time - s.LastAttackTime < c.AttackCooldown) return;
                if (!c.HasSkill(skill) || skill.MissingRequirement(c.Level, c.Stats) != "") { s.PendingSkill = -1; return; }   // trocou a arma no caminho
                if (c.Mp < c.ManaCostOf(skill)) { Sys(s, "Mana insuficiente."); s.PendingSkill = -1; return; }
                if (c.Vigor < skill.VigorCost) { Sys(s, "Vigor insuficiente."); s.PendingSkill = -1; return; }
                if (t is Monster low && c.Level < low.Def.MinAttackerLevel)
                {   // Invasão: herói abaixo do nível não fere (dano 0) e não gasta nada
                    s.LastAttackTime = _time;
                    BroadcastNear(t.MapId, t.X, t.Z, $"@EV HIT;{c.Id};{t.Id};{(int)HitType.Miss};0;{skill.Id}");
                    Sys(s, $"Só heróis de nível {low.Def.MinAttackerLevel} ou mais ferem {low.Name}.");
                    s.AutoTargetId = 0; s.PendingSkill = -1;
                    return;
                }
                DoAttack(s, c, t, skill);
                s.PendingSkill = -1;
                return;
            }
            if (s.HasMove && StepChar(s, c, s.MoveX, s.MoveZ, dt, 0.05f)) s.HasMove = false;
        }

        private void DoAttack(Session s, Character c, ICombatant target, SkillDefinition skill)
        {
            s.LastAttackTime = _time;
            c.Mp -= c.ManaCostOf(skill);
            c.SpendVigor(skill.VigorCost);
            c.EnterCombat();
            var killed = new List<Monster>();

            void HitOne(ICombatant t, HitResult h, SkillDefinition sk)
            {
                BroadcastNear(t.MapId, t.X, t.Z, $"@EV HIT;{c.Id};{t.Id};{(int)h.Type};{h.Damage};{sk.Id}");
                if (t is Monster m)
                {
                    if (h.Damage > 0) m.DamageBy[c.Id] = (m.DamageBy.TryGetValue(c.Id, out var dd) ? dd : 0) + h.Damage;
                    if (!m.Def.Structure && m.State != MonsterState.Chase && !m.IsDead) { m.State = MonsterState.Chase; m.TargetId = c.Id; BroadcastAggro(m); }
                    if (h.Killed && !killed.Contains(m)) killed.Add(m);
                }
                else if (t is Character v)
                {
                    v.WearEquipment(false, _rng);
                    if (h.Type != HitType.Miss) _pvpHits[(c.Id, v.Id)] = _time;   // para a legítima defesa
                    if (_pvp.FlagsAttacker(c, v)) c.FlagPvp();                     // bandeira de combate (roxo, 30 s)
                    if (h.Damage > 0) Reflect(v, c, h.Damage);
                    if (h.Killed) OnPlayerKilled(v, c);
                }
            }

            // centro da área: onde o alvo estava no golpe (herói derrubado já desperta em outro lugar dentro do HitOne)
            int areaMap = target.MapId; float areaX = target.X, areaZ = target.Z;
            for (int hitN = 0; hitN < Math.Max(1, skill.Hits) && !target.IsDead; hitN++)
            {
                var hit = CombatResolver.Resolve(c, target, skill, _rng);
                HitOne(target, hit, skill);
                if (hit.Type != HitType.Miss && target is Monster tm) ApplyCurses(c, tm, skill);
                // Fluxo de Brasa: cada acerto soma uma brasa; a 5ª solta o Golpe do Fluxo
                if (c.Class == CharacterClass.EmberFist && c.Level >= EmberFlow.MinLevel && hit.Type != HitType.Miss && !target.IsDead && s.Flow.Register(target.Id, _time))
                {
                    var fr = new HitResult { Type = HitType.Combo };
                    fr.Damage = CombatResolver.Apply(c.GetCombatStats(), target.GetCombatStats(), target, EmberFlow.FlowDamage(c.Stats), out fr.Killed);
                    HitOne(target, fr, skill);
                }
            }

            if (skill.AreaRadius > 0)
            {
                BroadcastNear(areaMap, areaX, areaZ, $"@EV FX;{c.Id};{skill.Id};{F(areaX)};{F(areaZ)}");
                foreach (var m in _monsters.Values.ToList())
                {
                    if (m == target || m.IsDead || m.IsSummon || m.MapId != areaMap || c.Level < m.Def.MinAttackerLevel) continue;
                    if (m.Def.Structure && CanAttackTarget(c, m) != "") continue;
                    if (MathK.Dist(m.X, m.Z, areaX, areaZ) > skill.AreaRadius) continue;
                    var ah = CombatResolver.Resolve(c, m, skill, _rng);
                    HitOne(m, ah, skill);
                    if (ah.Type != HitType.Miss) ApplyCurses(c, m, skill);
                }
                // heróis na área: só se as regras deixarem (hoje a área nunca atinge herói; no cerco, outro lado × 0,4)
                foreach (var o in _sessions.Values)
                {
                    var v = o.Character;
                    if (v == null || v == c || v == target || v.IsDead || v.MapId != areaMap) continue;
                    if (MathK.Dist(v.X, v.Z, areaX, areaZ) > skill.AreaRadius) continue;
                    float scale = _pvp.AreaDamageScale(c, v);
                    if (scale <= 0f || _pvp.CanAttack(c, v) != "") continue;
                    HitOne(v, CombatResolver.Resolve(c, v, skill, _rng, scale), skill);
                }
            }

            if (skill.ComboStarter && c.Class == CharacterClass.Warden && c.Level >= ComboTracker.MinLevel && s.Combo.Register(skill.Id, _time) && !target.IsDead)
            {
                var cr = new HitResult { Type = HitType.Combo };
                cr.Damage = CombatResolver.Apply(c.GetCombatStats(), target.GetCombatStats(), target, ComboTracker.ComboDamage(c.Stats), out cr.Killed);
                HitOne(target, cr, skill);
            }

            c.WearEquipment(true, _rng);
            foreach (var m in killed) OnMonsterKilled(m, c);
        }

        private void OnMonsterKilled(Monster m, Character killer)
        {
            BroadcastNear(m.MapId, m.X, m.Z, $"@EV DIE;{m.Id}");
            if (m.Def.Structure) { OnStructureDestroyed(m, killer); return; }   // sem experiência, ouro, drop nem renascer
            int ownerId = m.TopDamager();
            var owner = CharById(ownerId) ?? killer;
            owner.Hunt.Kills++;
            GuideHit(owner, Kezor.Core.Characters.GuideSignal.Kill);

            // Experiência (MU): base pelo nível do monstro; no grupo, pela média de nível, com o bônus do grupo,
            // dividida pelo nível de cada membro. Sorteio de 100% a 150% e taxa do servidor.
            var recipients = new List<Character> { owner };
            if (_partyOf.TryGetValue(owner.Id, out var pid) && _parties.TryGetValue(pid, out var party))
            {
                recipients = party.Members.Select(CharById).Where(ch => ch != null && !ch.IsDead && ch.MapId == m.MapId &&
                    MathK.Dist(ch.X, ch.Z, m.X, m.Z) <= Party.ShareRange).Select(ch => ch!).ToList();
                if (!recipients.Contains(owner)) recipients.Add(owner);
            }
            int sumLv = recipients.Sum(r => r.Level);
            bool setParty = recipients.Select(r => r.Class).Distinct().Count() == recipients.Count;
            int rolePct = Party.RoleBonusPercent(recipients.Select(r => r.Profession?.PartyRole ?? PartyRole.None), recipients.Count);
            double pool = BaseExpFor(sumLv / recipients.Count, m.Def.Level) * (Party.ExpPercent(recipients.Count, setParty) + rolePct) / 100.0;
            pool *= 1.0 + _rng.Next(0, 501) / 1000.0;
            pool *= _opt.ExperienceRate;
            long ownerExp = 0;
            foreach (var r in recipients)
            {
                long exp = Math.Max(1, (long)(pool * r.Level / sumLv));
                if (r == owner) ownerExp = exp;
                int ascBefore = r.Ascension.Level;
                if (r.BurnKarma(m.Def.Level)) Sys(r, "Seu karma foi pago: você não é mais caótico.");   // caçar paga o karma
                if (r.AtMaxLevelWithoutGain)
                {   // MU: no nível máximo a experiência para; aviso no máximo a cada 60 s
                    var rs = SessionOf(r.Id);
                    if (rs != null && _time >= rs.MaxLevelNoticeAt) { rs.MaxLevelNoticeAt = _time + 60; Sys(rs, "Nível máximo: renasça para continuar (REBIRTH)."); }
                    continue;
                }
                int lv = r.GainExperience(exp);
                if (r.Ascension.Level > ascBefore)
                {
                    if (lv == 0) RankUpdate(r);   // a Ascensão entra na pontuação (social-economy.md §3.4)
                    BroadcastNear(r.MapId, r.X, r.Z, $"@EV ASCLVL;{r.Id};{r.Ascension.Level}");
                    Sys(r, $"Ascensão {r.Ascension.Level}! +{r.Ascension.Level - ascBefore} ponto(s) na Árvore da Ascensão (tecla A).");
                }
                Push(r, $"@EV EXP;{exp}");
                if (lv > 0)
                {
                    RankUpdate(r);
                    BroadcastNear(r.MapId, r.X, r.Z, $"@EV LVL;{r.Id};{r.Level}");
                    Sys(r, $"Subiu para o nível {r.Level}! +{lv * r.PointsPerLevelNow} pontos de atributo (tecla C).");
                }
            }

            // Ouro (zen do MU): metade das mortes, experiência ganha + 7; +40% por opção excelente de zen.
            var ks = killer.GetCombatStats();
            var os = owner == killer ? ks : owner.GetCombatStats();
            if (m.Def.Boss || _rng.Roll(DropSystem.ZenChancePercent))
            {
                long gold = ownerExp + DropSystem.ZenBase;
                if (os.ZenBonusPercent > 0) gold += gold * os.ZenBonusPercent / 100;
                if (owner.ActivePet == PetType.Collector) gold += gold * CollectorGoldBonusPercent / 100;
                owner.Gold += gold;
                Push(owner, $"@EV GOLD;{gold}");
            }
            // Opções excelentes: vida/8 e mana/8 ao matar
            if (ks.LifeOnKill > 0) killer.Hp = Math.Min(killer.MaxHp, killer.Hp + killer.MaxHp * ks.LifeOnKill / 8);
            if (ks.ManaOnKill > 0) killer.Mp = Math.Min(killer.MaxMp, killer.Mp + killer.MaxMp * ks.ManaOnKill / 8);

            foreach (var it in DropSystem.Roll(m.Def, _rng, _opt.RuneDropRate))
            {
                var g = new GroundItem
                {
                    Id = _ids.Next(), Item = it, MapId = m.MapId,
                    X = MapOf(m.MapId).ClampCoord(m.X + _rng.Range(-1.2f, 1.2f)), Z = MapOf(m.MapId).ClampCoord(m.Z + _rng.Range(-1.2f, 1.2f)),
                    OwnerId = owner.Id, OwnerPartyId = _partyOf.TryGetValue(owner.Id, out var op) ? op : 0,
                    ReservedUntil = _time + ReservedSeconds, ExpiresAt = _time + GroundItemSeconds
                };
                _ground[g.Id] = g;
            }

            CountRiftKill(m, owner);
            CountVigilKill(m);
            if (m.Def.Boss) OnBossKilled(m, owner);
            if (m.Temporary) _monsters.Remove(m.Id);
            else m.RespawnTimer = m.Def.RespawnSeconds;
        }

        private void OnPlayerKilled(Character victim, Character? killer, Monster? byMonster = null)
        {
            victim.Hunt.Deaths++;
            if (victim.MapId == MapDefinition.ArenaId && HasArena) { OnArenaDeath(victim, killer); return; }   // Arena: sem PK, desperta na arquibancada
            BroadcastNear(victim.MapId, victim.X, victim.Z, $"@EV DIE;{victim.Id}");
            if (victim.MapId == MapDefinition.FortressBattleId) _siegeBattle?.OnPlayerKilled(victim, killer);
            if (killer != null)
            {
                // karma: matar um inocente dá karma; guerra de guilda, legítima defesa, bandeira e caóticos não contam
                if (_pvp.CountsForWar(killer, victim)) CountWarKill(killer, victim);   // ponto de guerra (sem PK: as regras olham a guerra)
                if (_pvp.CountsAsPk(killer, victim)) killer.AddPlayerKill();
                SysRealm($"{killer.Name} derrotou {victim.Name} em combate!");
            }
            else Sys(victim, DeathNote.Text(victim.Level, byMonster?.Def));
            // a morte custa experiência (não na guerra, na Arena nem no cerco: as mesmas regras da perda de item)
            if (victim.MapId != MapDefinition.FortressBattleId && _pvp.CanLoseItem(victim, killer))
            {
                long lost = victim.LoseDeathExperience();
                if (lost > 0) Sys(victim, $"Você perdeu {lost} de experiência ao cair.");
            }
            if (victim.IsChaotic && victim.MapId != MapDefinition.FortressBattleId && _pvp.CanLoseItem(victim, killer)) DropPkItem(victim);
            var vs = SessionOf(victim.Id);
            vs?.ClearIntent();
            vs?.Combo.Reset();
            vs?.Flow.Reset();
            victim.Dismount();
            victim.Hp = victim.MaxHp; victim.Mp = victim.MaxMp;
            // Desperta onde as regras mandam (hoje: sempre na vila do Vale, de qualquer mapa)
            var (rMap, rX, rZ) = _pvp.RespawnPoint(victim);
            var vale = MapOf(rMap);
            if (victim.MapId != vale.Id) Transfer(vs, victim, vale, rX + _rng.Range(-2, 2), rZ + _rng.Range(-2, 2));
            else
            {
                victim.X = rX + _rng.Range(-2, 2); victim.Z = rZ + _rng.Range(-2, 2);
                foreach (var m in _monsters.Values)
                    if (m.TargetId == victim.Id) { m.State = MonsterState.Return; m.TargetId = 0; }
            }
        }

        /// <summary>
        /// PK caído: pode deixar cair um item onde morreu, sem dono e sem reserva, que some como qualquer item no chão
        /// (party-and-pk.md §3.7, <see cref="PkPenalty"/>).
        /// </summary>
        private void DropPkItem(Character victim)
        {
            var pick = PkPenalty.Pick(victim, _rng);
            if (pick == null) return;
            var d = pick.Value;
            if (d.Slot != EquipSlot.None) victim.Equipment.Remove(d.Slot);   // a montaria: o OnPlayerKilled desmonta logo depois
            else victim.Inventory.Remove(d.InvSlot);
            victim.Inventory.Touch();
            var map = MapOf(victim.MapId);
            var g = new GroundItem
            {
                Id = _ids.Next(), Item = d.Item, MapId = victim.MapId,
                X = map.ClampCoord(victim.X + _rng.Range(-0.6f, 0.6f)), Z = map.ClampCoord(victim.Z + _rng.Range(-0.6f, 0.6f)),
                OwnerId = 0, OwnerPartyId = 0, ReservedUntil = _time, ExpiresAt = _time + GroundItemSeconds, DroppedBy = victim.Id
            };
            _ground[g.Id] = g;
            Sys(victim, $"Você perdeu {d.Item.DisplayName} ao cair: assassinos deixam cair itens.");
        }

        /// <summary>
        /// Experiência base de um monstro (MU): (NvM+25)·NvM/3; se o herói passa o monstro em mais de 10 níveis, × (NvM+10)/Nv;
        /// monstro 65+ soma (NvM−64)·(NvM/4). O servidor sorteia de 100% a 150% disso.
        /// </summary>
        public static double BaseExpFor(int playerLevel, int monsterLevel)
        {
            double exp = (monsterLevel + 25) * monsterLevel / 3.0;
            if (playerLevel > monsterLevel + 10) exp *= (monsterLevel + 10) / (double)playerLevel;
            if (monsterLevel >= 65) exp += (monsterLevel - 64) * (monsterLevel / 4);
            return Math.Max(0, exp);
        }

        /// <summary>Reflete a parte do golpe das opções excelentes de quem apanhou (5% por opção) em quem bateu.</summary>
        private void Reflect(Character victim, ICombatant attacker, int damage)
        {
            int pct = victim.GetCombatStats().ReflectPercent;
            if (pct <= 0 || attacker.IsDead) return;
            int back = Math.Max(1, damage * pct / 100);
            attacker.Hp = Math.Max(0, attacker.Hp - back);
            BroadcastNear(attacker.MapId, attacker.X, attacker.Z, $"@EV HIT;{victim.Id};{attacker.Id};{(int)HitType.Normal};{back};0");
            if (attacker.Hp > 0) return;
            if (attacker is Monster rm) OnMonsterKilled(rm, victim);
            else if (attacker is Character rc) OnPlayerKilled(rc, victim);
        }

        private void TickMonsters(float dt)
        {
            foreach (var m in _monsters.Values.ToList())
            {
                if (m.Def.Structure) continue;   // estruturas do cerco: sem IA, e destruída não volta (SiegeField)
                if (m.IsDead)
                {
                    m.RespawnTimer -= dt;
                    if (m.RespawnTimer <= 0) m.Respawn();
                    continue;
                }
                if (m.IsSummon) { TickSummon(m, dt); continue; }
                if (TickDot(m)) continue;
                m.AttackTimer -= dt;
                float px = m.X, pz = m.Z;
                var map = MapOf(m.MapId);
                float slow = m.SpeedFactor(_time);
                switch (m.State)
                {
                    case MonsterState.Chase:
                    {
                        var t = CharById(m.TargetId);
                        if (t == null || t.IsDead || t.MapId != m.MapId || map.InSafeZone(t.X, t.Z) || t.Level < m.Def.MinAttackerLevel || (!m.Temporary && MathK.Dist(m.X, m.Z, m.SpawnX, m.SpawnZ) > Monster.LeashRange))
                        { m.State = MonsterState.Return; m.TargetId = 0; break; }
                        float d = MathK.Dist(m.X, m.Z, t.X, t.Z);
                        if (d > m.Def.AttackRange) StepMonster(m, map, t.X, t.Z, m.Def.MoveSpeed * slow, dt, m.Def.AttackRange * 0.85f);
                        else if (m.AttackTimer <= 0)
                        {
                            m.AttackTimer = m.Def.AttackInterval;
                            var h = CombatResolver.Resolve(m, t, SkillCatalog.BasicAttack, _rng);
                            BroadcastNear(t.MapId, t.X, t.Z, $"@EV HIT;{m.Id};{t.Id};{(int)h.Type};{h.Damage};0");
                            t.WearEquipment(false, _rng);
                            if (h.Damage > 0) Reflect(t, m, h.Damage);
                            if (h.Killed) OnPlayerKilled(t, null, m);
                        }
                        break;
                    }
                    case MonsterState.Return:
                        if (m.Marching) { m.State = MonsterState.Idle; m.TargetId = 0; m.Path = null; break; }   // em marcha: perdeu o alvo, volta a marchar
                        if (StepMonster(m, map, m.SpawnX, m.SpawnZ, m.Def.MoveSpeed * 1.4f * slow, dt, 0.3f))
                        { m.State = MonsterState.Idle; m.Hp = m.MaxHp; m.DamageBy.Clear(); m.StateTimer = _rng.Range(1, 3); m.Path = null; }
                        else if (MathK.Dist(px, pz, m.X, m.Z) < 0.0005f)
                        { m.X = m.SpawnX; m.Z = m.SpawnZ; m.Path = null; }   // preso no caminho de volta: some e reaparece no ponto de origem
                        break;
                    case MonsterState.Wander:
                        if (TryAggro(m)) break;
                        if (m.Marching) { m.State = MonsterState.Idle; break; }
                        if (m.StepTowards(m.WanderX, m.WanderZ, m.Def.MoveSpeed * 0.45f * slow, dt))
                        { m.State = MonsterState.Idle; m.StateTimer = _rng.Range(2, 6); }
                        break;
                    default:
                        if (TryAggro(m)) break;
                        if (m.Marching)
                        {   // Vigília: anda até o alvo da marcha e bate nele
                            if (StepMonster(m, map, m.MarchX, m.MarchZ, m.Def.MoveSpeed * slow, dt, m.MarchStop) && m.AttackTimer <= 0)
                            { m.AttackTimer = m.Def.AttackInterval; OnMarchHit(m); }
                            break;
                        }
                        m.StateTimer -= dt;
                        if (m.StateTimer <= 0)
                        {
                            float a = _rng.Range(0, 6.2831f), r = _rng.Range(1, m.WanderRadius);
                            float wx = map.ClampCoord(m.SpawnX + (float)Math.Cos(a) * r), wz = map.ClampCoord(m.SpawnZ + (float)Math.Sin(a) * r);
                            if (map.LineClear(m.X, m.Z, wx, wz)) { m.WanderX = wx; m.WanderZ = wz; m.State = MonsterState.Wander; }
                            else m.StateTimer = _rng.Range(1, 3);
                        }
                        break;
                }
                if (map.IsBlocked(m.X, m.Z) && !map.IsBlocked(px, pz))
                {   // parede: desliza girando a direção; se não der, desiste de vagar
                    float x = px, z = pz, ddx = m.X - px, ddz = m.Z - pz, len = (float)Math.Sqrt(ddx * ddx + ddz * ddz);
                    m.X = px; m.Z = pz;
                    if (len > 0.0001f && map.TryStep(ref x, ref z, ddx / len, ddz / len, len)) { m.X = x; m.Z = z; }
                    else if (m.State == MonsterState.Wander) { m.State = MonsterState.Idle; m.StateTimer = _rng.Range(1, 3); }
                }
                if (map.InSafeZone(m.X, m.Z)) { m.X = px; m.Z = pz; if (m.State == MonsterState.Chase) { m.State = MonsterState.Return; m.TargetId = 0; } }
            }
        }

        /// <summary>
        /// Passo de monstro: linha reta se estiver livre; senão segue o A* do mapa (recalcula quando o alvo andou mais
        /// de 1,5 m ou a cada 1 s). Desliza nas paredes com TryStep. Retorna true ao chegar a stopAt do destino.
        /// </summary>
        private bool StepMonster(Monster m, MapDefinition map, float tx, float tz, float speed, float dt, float stopAt)
        {
            float d = MathK.Dist(m.X, m.Z, tx, tz);
            if (d <= stopAt) { m.Path = null; return true; }
            float wx = tx, wz = tz;
            bool routed = false;
            if (!map.LineClear(m.X, m.Z, tx, tz))
            {
                if (m.Path == null || float.IsNaN(m.PathTx) || MathK.Dist(m.PathTx, m.PathTz, tx, tz) > 1.5f || _time - m.PathAt > 1.0)
                {
                    m.Path = PathOf(m.MapId).Find(m.X, m.Z, tx, tz);
                    m.PathTx = tx; m.PathTz = tz; m.PathAt = _time;
                }
                while (m.Path != null && m.Path.Count > 1 && MathK.Dist(m.X, m.Z, m.Path[0].x, m.Path[0].z) < 0.25f) m.Path.RemoveAt(0);
                if (m.Path != null && m.Path.Count > 0) { wx = m.Path[0].x; wz = m.Path[0].z; routed = m.Path.Count > 1; }
            }
            else m.Path = null;
            float sx = wx - m.X, sz = wz - m.Z, sd = (float)Math.Sqrt(sx * sx + sz * sz);
            if (sd < 0.0001f) return true;
            float step = Math.Min(speed * dt, routed ? sd : Math.Max(0f, d - stopAt));
            float x = m.X, z = m.Z;
            if (!map.TryStep(ref x, ref z, sx / sd, sz / sd, step)) { m.Path = null; return false; }
            m.X = x; m.Z = z;
            return !routed && d - step <= stopAt + 0.001f;
        }

        private bool TryAggro(Monster m)
        {
            if (!m.Def.Aggressive) return false;
            Character? best = null; float bd = m.Def.AggroRange;
            foreach (var s in Online)
            {
                var c = s.Character!;
                if (c.IsDead || c.MapId != m.MapId || MapOf(c.MapId).InSafeZone(c.X, c.Z) || c.Level < m.Def.MinAttackerLevel) continue;
                float d = MathK.Dist(m.X, m.Z, c.X, c.Z);
                if (d < bd) { bd = d; best = c; }
            }
            if (best == null) return false;
            m.State = MonsterState.Chase; m.TargetId = best.Id;
            BroadcastAggro(m);
            return true;
        }

        /// <summary>Monstro partiu para cima de alguém: o cliente toca o grito de alerta (só som/efeito, sem regra de jogo).</summary>
        private void BroadcastAggro(Monster m) => BroadcastNear(m.MapId, m.X, m.Z, $"@EV AGGRO;{m.Id};{m.TargetId}");

        private void TickGround()
        {
            List<int>? rm = null;
            foreach (var g in _ground.Values) if (_time >= g.ExpiresAt) (rm ??= new List<int>()).Add(g.Id);
            if (rm != null) foreach (var id in rm) _ground.Remove(id);
        }

        /// <summary>
        /// Item que outro herói largou vai mudar de dono: grava quem largou (já sem o item) antes. O gravador é uma fila, então a perda
        /// chega ao banco antes do ganho; uma queda no meio perde o item (dreno), nunca o duplica. Quem largou e já saiu foi gravado
        /// na saída. Grava uma vez por item.
        /// </summary>
        private void SaveDropperFirst(GroundItem g, Character taker)
        {
            if (g.DroppedBy == 0 || g.DroppedBy == taker.Id) return;
            var ds = SessionOf(g.DroppedBy);
            if (ds != null) SaveCharacter(ds);
            g.DroppedBy = 0;
        }

        private void DoPick(Session s, Character c, GroundItem g)
        {
            bool mine = g.OwnerId == c.Id || (g.OwnerPartyId != 0 && _partyOf.TryGetValue(c.Id, out var p) && p == g.OwnerPartyId);
            if (!mine && _time < g.ReservedUntil) { Sys(s, "Este item está reservado para outro jogador."); return; }
            SaveDropperFirst(g, c);
            if (!c.Inventory.TryAdd(g.Item, out _))
            {   // mochila cheia: completa as pilhas que já tem; o resto fica no chão (inventario-e-bau story 004)
                int moved = c.Inventory.FillStacks(g.Item);
                if (moved == 0) { Sys(s, "Inventário cheio."); return; }
                Sys(s, $"Obteve: {moved}x {g.Item.Def.Name}. Inventário cheio: {g.Item.Quantity} ficaram no chão.");
                return;
            }
            _ground.Remove(g.Id);
            Sys(s, $"Obteve: {g.Item.DisplayName}");
            if (Notable(g.Item)) LogLine($"item: {c.Name} pegou {g.Item.DisplayName} ({MapOf(c.MapId).Name})");
        }

        // ------------------------------------------------------------ snapshots
        // Assinaturas e linhas guardadas por entidade (ADR-0014 Decisão 5); ids são únicos no World (story 004).
        private readonly Dictionary<int, SnapEntity> _snap = new Dictionary<int, SnapEntity>();
        private int _snapRound;

        /// <summary>Entrada do snapshot da entidade, com as assinaturas deste envio. <paramref name="infoChanged"/>: a ficha
        /// <c>+</c> tem de ser remontada; <paramref name="moveChanged"/>: a linha <c>~</c> também.</summary>
        private SnapEntity SnapOf(int id, int map, ulong info, ulong move, out bool infoChanged, out bool moveChanged)
        {
            if (!_snap.TryGetValue(id, out var e)) { e = new SnapEntity { Id = id }; _snap[id] = e; infoChanged = moveChanged = true; }
            else { infoChanged = e.InfoSig != info; moveChanged = e.MoveSig != move; }
            e.InfoSig = info; e.MoveSig = move; e.Map = map; e.Seen = _snapRound;
            if (infoChanged) e.PlusBuilds++;
            if (moveChanged) e.MoveBuilds++;
            return e;
        }

        public const double RefreshCooldown = 10;

        /// <summary><c>REFRESH</c>: o cliente perdeu o fio (id desconhecido num <c>~</c>/<c>-</c>); o próximo @S recomeça com <c>!</c>.</summary>
        private string Refresh(Session s)
        {
            if (s.Character == null) return "ERR faça LOGIN ou CREATE primeiro";
            if (_time - s.LastRefreshAt < RefreshCooldown) return "ERR aguarde para pedir de novo";
            s.LastRefreshAt = _time; s.Restart = true; s.LastMe = "";
            return "OK";
        }

        /// <summary>Por que a entidade saiu da vista: 1 morreu, 2 mudou de mapa, 0 o resto (saiu do alcance, logout, pegou, venceu).</summary>
        private int GoneReason(int id, int viewerMap)
        {
            if (_snap.TryGetValue(id, out var e) && e.Seen == _snapRound) return e.Map != viewerMap ? 2 : 0;
            if (_monsters.TryGetValue(id, out var m) && m.IsDead) return 1;
            return 0;
        }

        /// <summary>Para teste: a entrada guardada de uma entidade no último snapshot (ou null).</summary>
        public SnapEntity? SnapEntry(int id) => _snap.TryGetValue(id, out var e) ? e : null;

        private void SendSnapshots()
        {
            _snapRound++;
            var ents = new List<SnapEntity>();
            foreach (var o in Online)
            {
                var c = o.Character!;
                int party = _partyOf.TryGetValue(c.Id, out var pid) ? pid : 0;
                int weapon = WeaponId(c);
                string app = Appearance.Encode(c), guild = GuildOf(c.Name)?.Name ?? "", shop = Clean(ShopTitle(o));
                int side = _siegeBattle?.SideOf(c) ?? -1;   // lado na batalha do cerco vai no fim da ficha (ADR-0015 Decisão 13)
                int lead = side >= 0 && _siegeBattle!.IsSideLeader(c) ? 1 : 0;   // líder do lado: coroa
                var e = SnapOf(c.Id, c.MapId, EntitySig.Player(c.Id, c.Name, c.Level, (int)c.Class, party, c.Infamy, weapon, app, side >= 0 ? guild + "#" + side + "#" + lead : guild, shop, c.Rebirths, (int)c.Race, c.ProfessionId),
                               EntitySig.Move(c.X, c.Z, c.Hp, c.MaxHp, (int)c.Facing), out bool info, out bool move);
                if (info) e.Plus = $"+;P;{c.Id};{c.Name};{c.Level};{(int)c.Class};{party};{c.Infamy};{weapon};{app};{guild};{shop};{c.Rebirths};{side};{lead};{(int)c.Race};{c.ProfessionId}";   // Direção 2.0: raça e profissão no fim
                if (move) e.Move = $"~;{c.Id};{F(c.X)};{F(c.Z)};{c.Hp};{c.MaxHp};{(int)c.Facing}";
                e.X = c.X; e.Z = c.Z; ents.Add(e);
            }
            foreach (var m in _monsters.Values)
            {
                if (m.IsDead) continue;
                var e = SnapOf(m.Id, m.MapId, EntitySig.Monster(m.Id, m.Def.Id, m.OwnerId, m.Lives), EntitySig.Move(m.X, m.Z, m.Hp, m.MaxHp, 0), out bool info, out bool move);
                if (info) e.Plus = m.Def.Structure ? StructurePlus(m) : $"+;M;{m.Id};{m.Def.Id};{m.OwnerId}";
                if (move) e.Move = $"~;{m.Id};{F(m.X)};{F(m.Z)};{m.Hp};{m.MaxHp};0";
                e.X = m.X; e.Z = m.Z; ents.Add(e);
            }
            foreach (var b in _banners.Values)
            {
                string owner = Clean(b.OwnerName);
                var e = SnapOf(b.Id, b.MapId, EntitySig.Banner(b.Id, (int)b.Kind, owner, b.Radius, b.Value), EntitySig.Move(b.X, b.Z, 0, 0, 0), out bool info, out bool move);
                if (info) e.Plus = $"+;B;{b.Id};{(int)b.Kind};{owner};{F(b.Radius)};{b.Value}";
                if (move) e.Move = $"~;{b.Id};{F(b.X)};{F(b.Z)};0;0;0";
                e.X = b.X; e.Z = b.Z; ents.Add(e);
            }
            foreach (var g in _ground.Values)
            {
                string name = Clean(g.Item.DisplayName);
                var e = SnapOf(g.Id, g.MapId, EntitySig.Drop(g.Id, g.Item.Def.Id, g.Item.Level, (int)g.Item.Rarity, name), EntitySig.Move(g.X, g.Z, 0, 0, 0), out bool info, out bool move);
                if (info) e.Plus = $"+;D;{g.Id};{g.Item.Def.Id};{g.Item.Level};{(int)g.Item.Rarity};{name}";
                if (move) e.Move = $"~;{g.Id};{F(g.X)};{F(g.Z)};0;0;0";
                e.X = g.X; e.Z = g.Z; ents.Add(e);
            }
            if (_snap.Count > ents.Count)
            {   // entidade que sumiu (morreu, saiu, expirou) perde a entrada; volta com ficha nova
                List<int>? gone = null;
                foreach (var kv in _snap) if (kv.Value.Seen != _snapRound) (gone ??= new List<int>()).Add(kv.Key);
                if (gone != null) foreach (var id in gone) _snap.Remove(id);
            }

            var sb = new StringBuilder();
            List<int>? left = null;
            foreach (var s in Online)
            {
                var c = s.Character!;
                // @ME antes do @S (no recomeço o cliente precisa do mapa novo antes do "!"); sem X e Z: a posição vem do "~" do herói
                var me = MeLine(s, c);
                if (me != s.LastMe) { s.Outbox.Add(me); s.LastMe = me; }
                sb.Clear().Append("@S ").Append(F((float)_time));
                if (s.Restart) { s.Known.Clear(); s.Restart = false; sb.Append(ListSep).Append('!'); }
                foreach (var e in ents)
                {
                    if (e.Map != c.MapId || Math.Abs(e.X - c.X) > _opt.ViewRange || Math.Abs(e.Z - c.Z) > _opt.ViewRange) continue;
                    if (!s.Known.TryGetValue(e.Id, out var k)) { k = new KnownEntity(); s.Known[e.Id] = k; k.Info = ~e.InfoSig; k.Move = ~e.MoveSig; }
                    k.Seen = _snapRound;
                    if (k.Info != e.InfoSig) { sb.Append(ListSep).Append(e.Plus); k.Info = e.InfoSig; }
                    if (k.Move != e.MoveSig) { sb.Append(ListSep).Append(e.Move); k.Move = e.MoveSig; }
                }
                if (s.Known.Count > 0)
                {
                    left?.Clear();
                    foreach (var kv in s.Known) if (kv.Value.Seen != _snapRound) (left ??= new List<int>()).Add(kv.Key);
                    if (left != null)
                        foreach (var id in left) { sb.Append(ListSep).Append("-;").Append(id).Append(Sep).Append(GoneReason(id, c.MapId)); s.Known.Remove(id); }
                }
                s.Outbox.Add(sb.ToString());
                if (c.Inventory.Version != s.SentInvVersion) SendInventory(s);
                if (c.Ascension.Version != s.SentAscVersion) SendAscension(s, c);
                if (s.VaultOpen)
                {
                    if (NearVault(c) != "") ReleaseVaultLease(s, notifyClient: true);
                    else if (c.Vault.Version != s.SentVaultVersion) SendVault(s);
                }
            }
        }

        private static int WeaponId(Character c) => c.Equipment.TryGetValue(EquipSlot.RightHand, out var w) ? w.Def.Id : 0;

        /// <summary>Buffs, auras e recargas como horário absoluto do servidor (a linha só muda quando algo muda):
        /// B tipo:valor:expira · A tipo:valor (aura de estandarte) · C skill:pronta.</summary>
        private string EffectsField(Session s, Character c)
        {
            var sb = new StringBuilder();
            foreach (var b in c.Buffs) sb.Append(sb.Length > 0 ? "," : "").Append('B').Append((int)b.kind).Append(':').Append(b.value).Append(':').Append(F((float)b.expires));
            if (c.AuraDamagePercent > 0) sb.Append(sb.Length > 0 ? "," : "").Append("A1:").Append(c.AuraDamagePercent);
            if (c.AuraDefense > 0) sb.Append(sb.Length > 0 ? "," : "").Append("A2:").Append(c.AuraDefense);
            if (c.AuraSpeedPercent > 0) sb.Append(sb.Length > 0 ? "," : "").Append("A3:").Append(c.AuraSpeedPercent);
            foreach (var kv in s.SkillReadyAt)
                if (kv.Value > _time) sb.Append(sb.Length > 0 ? "," : "").Append('C').Append(kv.Key).Append(':').Append(F((float)kv.Value));
            return sb.ToString();
        }

        private string MeLine(Session s, Character c)
        {
            var cs = c.GetCombatStats();
            int party = _partyOf.TryGetValue(c.Id, out var pid) ? pid : 0;
            return $"@ME {c.Id};{Clean(c.Name)};{(int)c.Class};{c.Level};{c.Experience};{Character.ExpToNext(c.Level)};{c.Hp};{c.MaxHp};{c.Mp};{c.MaxMp};{c.Gold};{c.FreePoints};" +
                   $"{c.Stats.Strength};{c.Stats.Agility};{c.Stats.Vitality};{c.Stats.Energy};{c.Rebirths};{cs.MinDamage};{cs.MaxDamage};{cs.MinMagic};{cs.MaxMagic};{cs.Defense};{cs.AttackRate};{cs.DefenseRate};{party};{c.Infamy};;;{c.MapId};{EffectsField(s, c)};" +
                   $"{(int)c.Vigor};{c.MaxVigor};{(int)c.Shield};{c.MaxShield};{string.Join(",", c.QuickSlots)};" +
                   $"{string.Join(",", c.KnownSkills().Select(k => k.Id))};{string.Join(",", c.SkillBar)};{c.Stats.Command};{(int)c.Race};{c.ProfessionId};{c.Karma};{c.PkCount}";
        }

        public static string ItemFields(Item it) =>
            $"{it.Def.Id};{it.Level};{it.Quantity};{(it.Luck ? 1 : 0)};{(it.Skill ? 1 : 0)};{it.AdditionalOption};{(int)it.Ascended};{it.Durability}";

        private void SendVault(Session s)
        {
            var v = s.Character!.Vault;
            s.SentVaultVersion = v.Version;
            var sb = new StringBuilder("@VAULT ").Append(v.Gold);
            for (int i = 0; i < v.Items.Capacity; i++)
            {
                var it = v.Items.Get(i);
                if (it != null) sb.Append(ListSep).Append("I;").Append(i).Append(Sep).Append(ItemFields(it));
            }
            s.Outbox.Add(sb.ToString());
        }

        private void SendInventory(Session s)
        {
            var c = s.Character!;
            s.SentInvVersion = c.Inventory.Version;
            var sb = new StringBuilder("@INV ").Append(c.Gold);
            for (int i = 0; i < c.Inventory.Capacity; i++)
            {
                var it = c.Inventory.Get(i);
                if (it != null) sb.Append(ListSep).Append("I;").Append(i).Append(Sep).Append(ItemFields(it));
            }
            foreach (var kv in c.Equipment) sb.Append(ListSep).Append("E;").Append((int)kv.Key).Append(Sep).Append(ItemFields(kv.Value));
            s.Outbox.Add(sb.ToString());
        }
    }
}
