#nullable enable
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Kezor.Core.Characters;
using Kezor.Core.Server.Realm;

namespace Kezor.Core.Server
{
    /// <summary>
    /// O <see cref="GameServer"/> como <see cref="IWorld"/> (ADR-0010, story realm-e-canais 002). Com um Realm ligado
    /// (<see cref="AttachRealm"/>), quem é dono de cada conta é o Realm: AUTH, RESUME e REGISTER conferem senha/código no
    /// World e mandam um <see cref="LoginRequest"/>; a resposta chega por fila e é tratada no começo do tick.
    ///
    /// Enquanto o pedido espera, a sessão guarda as linhas seguintes em ordem (inclusive PING) e responde tudo de uma vez
    /// quando o Realm responde (ADR-0016 Decisão 17: respostas na ordem por sessão). Sem Realm ligado, nada muda: o login
    /// é resolvido na hora, como antes (testes e o "Servidor deste PC").
    ///
    /// Uso:
    /// <code>
    /// var game = new GameServer(repo: repo, options: opt);
    /// var realm = new RealmBuilder().AddWorld(game).Build();
    /// game.AttachRealm(realm);              // antes de subir as threads
    /// // thread do World: game.Tick(dt) trata as respostas do Realm; o TcpServerHost.Pump() manda o que ficou pronto.
    /// </code>
    /// </summary>
    public sealed partial class GameServer : IWorld
    {
        /// <summary>Resposta de <see cref="Handle"/> quando ela vai chegar depois (pela fila de saída da sessão). O host não envia nada.</summary>
        public const string Deferred = "\u0000adiado";

        /// <summary>Linhas guardadas por sessão enquanto espera o Realm. Passou disso, a conexão cai (cliente com defeito ou abuso).</summary>
        public const int MaxHeldLines = 64;

        private enum LoginKind { Auth, Resume, Register, Gm, Pass, Create, Vault, Guild }

        private sealed class PendingLogin
        {
            public LoginKind Kind;
            public string Account = "";
            public DateTime Created;
            /// <summary>CREATE: nome e classe do herói que espera a reserva do nome.</summary>
            public string CharName = "";
            public CharacterClass CharClass;
            public Race CharRace;
            /// <summary>Vault: o comando de baú que roda quando o lease chegar.</summary>
            public string Line = "";
            public readonly Queue<string> Held = new Queue<string>();
        }

        private IRealm? _realm;
        private readonly ConcurrentQueue<RealmReply> _realmInbox = new ConcurrentQueue<RealmReply>();
        private readonly Dictionary<int, PendingLogin> _pendingLogin = new Dictionary<int, PendingLogin>();
        private readonly Queue<int> _answered = new Queue<int>();

        /// <summary>Id deste World no Realm: o número do canal (<see cref="ServerOptions.Channel"/>).</summary>
        public int WorldId => _opt.Channel;

        /// <summary>true = há um Realm ligado e o login passa por ele.</summary>
        public bool HasRealm => _realm != null;

        /// <summary>Liga este World ao Realm. Chamar na montagem, antes de qualquer conexão e antes das threads subirem.</summary>
        public void AttachRealm(IRealm realm)
        {
            if (_realm != null) throw new InvalidOperationException("este World já tem um Realm");
            _realm = realm ?? throw new ArgumentNullException(nameof(realm));
            GuildsToRealm();
            if (realm is Realm.Realm owner) owner.AttachGuilds(this, _guildRepo, _rankRepo, GoldStore);   // o Realm passa a ser o dono das guildas (ADR-0016)
            if (realm is Realm.Realm r3) { _router = r3.Router; _board = r3.Channels; }   // conexões ligadas à batalha do cerco (ADR-0015 Decisão 5)
            if (realm is Realm.Realm r2) r2.AttachSiege(this, _schedule.Siege, _repo as IRealmStateRepository ?? _guildRepo as IRealmStateRepository);   // e do castelo (ADR-0015)
        }

        /// <summary>Chamado da thread do Realm: só enfileira. O World trata em <see cref="PumpRealmReplies"/>, na própria thread.</summary>
        public void Deliver(RealmReply reply) => _realmInbox.Enqueue(reply);

        /// <summary>Sessão esperando resposta do Realm (testes).</summary>
        public bool IsWaitingRealm(int sessionId) => _pendingLogin.ContainsKey(sessionId);

        /// <summary>
        /// Trata as respostas do Realm que chegaram (o <see cref="Tick"/> chama no começo; o host também pode chamar). As
        /// respostas e as linhas que estavam guardadas vão para a fila de saída da sessão, na ordem em que foram pedidas.
        /// </summary>
        public int PumpRealmReplies()
        {
            int n = 0;
            PumpRouterOut();   // o que a batalha mandou para as conexões deste canal, antes de qualquer ficha de volta
            while (_realmInbox.TryDequeue(out var r))
            {
                n++;
                switch (r)
                {
                    case LoginReply l: FinishLogin(l); break;
                    case KickNotice k: RealmKick(k); break;
                    case AnnounceReply a: Broadcast(a.Line); break;
                    case GmReply g: FinishGm(g); break;
                    case GmApply ga: ApplyGm(ga); break;
                    case PasswordReply pr: FinishPassword(pr); break;
                    case CharNameReply cn: FinishCreate(cn); break;
                    case VaultLeaseReply vl: FinishVaultLease(vl); break;
                    case GuildView gv: _guildDir.Set(gv); break;              // cópias antes das linhas do mesmo passo (ADR-0016, Decisão 5)
                    case GuildRemoved gr: _guildDir.Remove(gr.Name); break;
                    case WarUpdate wu: _guildDir.SetWar(wu); break;
                    case SessionLines sl: DeliverSessionLines(sl); break;
                    case GuildReply gr2: FinishGuild(gr2); break;
                    case GoldReply gold: FinishGold(gold); break;
                    case SiegePhaseChanged sp: _siegeCopy = sp; break;
                    case CastleUpdate cu: _castleCopy = cu; break;
                    case SiegeAttackersUpdate sa: _attackersCopy = sa; break;
                    case SiegeSetup setup: StartSiegeBattle(setup); break;
                    case HeroTicket ticket: AdmitTicket(ticket); break;
                    case ArenaChampionNotice ac: SetArenaChampion(ac.Hero); break;
                }
            }
            PumpRouterIn();    // linhas dos convidados (só no World da batalha)
            return n;
        }

        /// <summary>Sessões que ganharam respostas adiadas desde a última chamada: o host manda a fila delas antes de responder linhas novas.</summary>
        public bool TryTakeAnswered(out int sessionId)
        {
            if (_answered.Count > 0) { sessionId = _answered.Dequeue(); return true; }
            sessionId = 0; return false;
        }

        /// <summary>Se a sessão espera o Realm, guarda a linha e devolve true (a resposta sai depois, na ordem).</summary>
        private bool HoldWhileWaiting(Session s, string line)
        {
            if (!_pendingLogin.TryGetValue(s.Id, out var p)) return false;
            if (p.Held.Count >= MaxHeldLines) Kick(s, "Muitas mensagens durante o login.", "muitas mensagens durante o login");
            else p.Held.Enqueue(line);
            return true;
        }

        /// <summary>Senha (ou código) já conferida: pede a conta ao Realm e a sessão passa a esperar.</summary>
        private string BeginRealmLogin(Session s, string account, LoginKind kind) => BeginRealmLogin(s, new LoginRequest(WorldId, s.Id, account), account, kind);

        /// <summary>Manda o pedido ao Realm (com senha, código ou já conferido) e a sessão passa a esperar.</summary>
        private string BeginRealmLogin(Session s, RealmRequest request, string account, LoginKind kind)
        {
            _pendingLogin[s.Id] = new PendingLogin { Kind = kind, Account = account, Created = WallNow };
            _realm!.Post(request);
            return Deferred;
        }

        /// <summary>Chave do limite por IP no worker de senha: o IP, ou a sessão nos testes sem rede.</summary>
        private static string IpKey(Session s) => s.Address != "" ? s.Address : "sessão " + s.Id;

        /// <summary>A conta entrou de novo em outra conexão (talvez em outro canal): derruba esta e salva o herói agora.</summary>
        private void RealmKick(KickNotice k)
        {
            if (!_sessions.TryGetValue(k.SessionId, out var s)) return;
            Kick(s, k.Message, k.Reason);
            Disconnect(s.Id);   // a queda do socket depois não faz nada; o LogoutNotice desta sessão não solta a conta (já é de outra)
        }

        private void FinishLogin(LoginReply r)
        {
            if (!_sessions.TryGetValue(r.SessionId, out var s) || !_pendingLogin.TryGetValue(r.SessionId, out var p))
            {   // a sessão caiu enquanto esperava: se o Realm a fez dona, devolve a conta (o LogoutNotice da queda pode ter ido antes)
                if (r.Ok) _realm?.Post(new LogoutNotice(WorldId, r.SessionId, r.Account));
                return;
            }
            _pendingLogin.Remove(r.SessionId);
            var answer0 = LoginAnswer(s, p, r);
            // mesma ordem de antes: a resposta OK e depois o @TOKEN (o código agora é do Realm e vale em qualquer canal)
            CompletePending(s, p, answer0, s.Account != null && r.ResumeToken != null ? "@TOKEN " + r.ResumeToken : null);
        }

        /// <summary>Responde o pedido que esperava o Realm e depois as linhas guardadas da sessão, em ordem.</summary>
        private void CompletePending(Session s, PendingLogin p, string answer0, string? after = null)
        {
            _pendingLogin.Remove(s.Id);
            Push(s, answer0);
            if (after != null) Push(s, after);
            _answered.Enqueue(s.Id);
            // responde o que ficou guardado, em ordem; se uma dessas linhas pedir o Realm de novo, o resto continua guardado
            while (p.Held.Count > 0 && !_pendingLogin.ContainsKey(s.Id) && _sessions.ContainsKey(s.Id))
            {
                var answer = Handle(s.Id, p.Held.Dequeue());
                if (!ReferenceEquals(answer, Deferred)) Push(s, answer);
            }
            if (_pendingLogin.TryGetValue(s.Id, out var next))   // linhas que sobraram passam para o pedido novo
                while (p.Held.Count > 0) next.Held.Enqueue(p.Held.Dequeue());
        }

        private string LoginAnswer(Session s, PendingLogin p, LoginReply r)
        {
            if (!r.Ok)
            {
                if (r.BadCredentials) LoginFailed(s, p.Account);
                return "ERR " + r.Error;
            }
            Account? a;
            if (p.Kind == LoginKind.Register && r.NewHash != null)
            {   // hash feito pelo worker: só agora a conta é criada (o nome ficou reservado no Realm enquanto isso)
                if (_accounts.Load(p.Account) != null) { _realm?.Post(new LogoutNotice(WorldId, s.Id, r.Account)); return "ERR " + Realm.Realm.AccountExists; }
                a = new Account { Name = p.Account, PasswordHash = r.NewHash, Created = p.Created };
                _accounts.Save(a);
            }
            else
            {
                a = _accounts.Load(p.Account);   // relida agora: a dona anterior pode ter salvo o baú enquanto o pedido esperava
                if (a == null) { _realm?.Post(new LogoutNotice(WorldId, s.Id, r.Account)); return p.Kind == LoginKind.Auth ? "ERR " + Realm.Realm.BadPassword : "ERR conta não encontrada"; }
                if (a.IsBanned(WallNow))
                {
                    _realm?.Post(new LogoutNotice(WorldId, s.Id, r.Account));
                    LogLine($"login recusado (conta banida): {a.Name} (sessão {s.Id})");
                    return $"ERR esta conta está banida {Until(a.BannedUntil)}" + (a.BanReason.Length > 0 ? ": " + a.BanReason : "");
                }
                if (r.NewHash != null) { a.PasswordHash = r.NewHash; _accounts.Save(a); }   // iterações subiram: grava o hash novo
            }
            s.Account = a;
            string where = s.Address != "" ? ", " + s.Address : "";
            string answer;
            switch (p.Kind)
            {
                case LoginKind.Register:
                    answer = $"OK conta {a.Name} criada";
                    LogLine($"conta criada: {a.Name} (sessão {s.Id}{where})");
                    break;
                case LoginKind.Resume:
                    answer = "OK " + CharList(a);
                    LogLine($"voltou: {a.Name} (sessão {s.Id}{where})");
                    break;
                default:
                    answer = "OK " + CharList(a);
                    LogLine($"login: {a.Name} (sessão {s.Id}{where})");
                    break;
            }
            return answer;
        }

        /// <summary>CREATE com Realm: pede a reserva do nome; a sessão espera (as linhas seguintes ficam guardadas, em ordem).</summary>
        private string BeginCreate(Session s, string name, CharacterClass cls, Race race)
        {
            _pendingLogin[s.Id] = new PendingLogin { Kind = LoginKind.Create, Account = s.Account!.Name, Created = WallNow, CharName = name, CharClass = cls, CharRace = race };
            _realm!.Post(new CharNameRequest(WorldId, s.Id, name));
            return Deferred;
        }

        /// <summary>
        /// Nome reservado (ou não): confere de novo o banco (outro canal pode ter criado e soltado antes), grava e solta a
        /// reserva. Daí em diante o banco responde "nome em uso" para qualquer canal.
        /// </summary>
        private void FinishCreate(CharNameReply r)
        {
            if (!_sessions.TryGetValue(r.SessionId, out var s) || !_pendingLogin.TryGetValue(r.SessionId, out var p) || p.Kind != LoginKind.Create)
            {   // a sessão caiu enquanto esperava
                if (r.Ok) _realm?.Post(new CharNameRelease(WorldId, r.Name));
                return;
            }
            _pendingLogin.Remove(r.SessionId);
            string answer;
            if (!r.Ok) answer = "ERR nome em uso";
            else
            {
                try
                {
                    if (s.Character != null) answer = "ERR já conectado";
                    else if (s.Account == null) answer = "ERR entre na sua conta primeiro (AUTH ou REGISTER)";
                    else if (s.Account.Characters.Count >= Account.MaxCharacters) answer = $"ERR limite de {Account.MaxCharacters} personagens por conta";
                    else if (_repo.Load(p.CharName) != null) answer = "ERR nome em uso";
                    else answer = CreateNow(s, p.CharName, p.CharClass, p.CharRace);
                }
                finally { _realm?.Post(new CharNameRelease(WorldId, r.Name)); }
            }
            CompletePending(s, p, answer);
        }

        /// <summary>Uma linha não passa disso em bytes (UTF-8) no anúncio entre canais (ADR-0014).</summary>
        public const int MaxAnnounceBytes = 512;

        /// <summary>
        /// Manda a linha (já montada, ex. <c>@EV CHAT;notice;Aviso;…</c>) para todas as sessões de todos os canais pelo Realm
        /// (realm-e-canais story 004). Sem Realm, só para este World. Corta a linha em <see cref="MaxAnnounceBytes"/>.
        /// </summary>
        private void AnnounceAll(string line)
        {
            line = FitBytes(line, MaxAnnounceBytes);
            if (_realm != null) _realm.Post(new AnnounceRequest(WorldId, line));
            else Broadcast(line);
        }

        /// <summary>Aviso do sistema para o servidor inteiro (vitórias, abates PvP, guerra): todos os canais.</summary>
        private void SysRealm(string text) => AnnounceAll("@EV SYS;" + Protocol.Clean(text));

        private static string FitBytes(string line, int maxBytes)
        {
            var utf8 = System.Text.Encoding.UTF8;
            if (utf8.GetByteCount(line) <= maxBytes) return line;
            int n = Math.Min(line.Length, maxBytes);
            while (n > 0 && utf8.GetByteCount(line.Substring(0, n)) > maxBytes) n--;
            if (n > 0 && char.IsHighSurrogate(line[n - 1])) n--;
            return line.Substring(0, n);
        }

        /// <summary>A sessão saiu: avisa o Realm para liberar a conta (só libera se ela for a dona).</summary>
        private void RealmLogout(Session s)
        {
            if (_realm == null) return;
            string? account = s.Account?.Name;
            if (_pendingLogin.TryGetValue(s.Id, out var p)) { account ??= p.Account; _pendingLogin.Remove(s.Id); }
            if (account != null) _realm.Post(new LogoutNotice(WorldId, s.Id, account));
        }
    }
}
