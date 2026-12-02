#nullable enable
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Security.Cryptography;
using Kezor.Core.Server.Security;
using Kezor.Core.Time;

namespace Kezor.Core.Server.Realm
{
    /// <summary>
    /// O que é do servidor inteiro (ADR-0010, ADR-0012): contas online e a sessão dona de cada uma (a mesma conta não entra
    /// em dois canais), códigos de volta (RESUME, válidos em qualquer canal), o hash de senha pelo <see cref="IPasswordWorker"/>
    /// e os anúncios para todos os canais. Roda como ator: os pedidos chegam por fila e são tratados em <see cref="Pump"/>,
    /// sempre na mesma thread (a do <c>RealmHost</c>, ou a do teste). Nenhum campo guarda senha: ela só passa pela fila do
    /// worker.
    /// </summary>
    public sealed partial class Realm : IRealm
    {
        public const string AlreadyConnected = "esta conta já está conectada";
        public const string BadPassword = "conta ou senha incorretas";
        public const string BadResume = "sessão expirada, entre de novo com a senha";
        public const string AccountExists = "conta já existe";
        /// <summary>Quanto tempo depois da queda o código de volta ainda vale (ADR-0012).</summary>
        public static readonly TimeSpan ResumeWindow = TimeSpan.FromMinutes(10);

        /// <summary>
        /// Sessão de mentira que trava uma conta offline enquanto o canal do GM grava a moderação no banco (<see cref="GmReply.ApplyHere"/>).
        /// Sem ela, outro canal podia carregar a conta antes da gravação e desfazer o BAN ao salvar o herói. O canal solta com
        /// <c>LogoutNotice(WorldId, GmLockSession, conta)</c>; se o canal cair, o <see cref="WorldStopped"/> solta.
        /// </summary>
        public const int GmLockSession = int.MinValue;

        /// <summary>Quem é dono de uma conta online.</summary>
        public readonly struct Owner
        {
            public readonly int WorldId, SessionId;
            public Owner(int worldId, int sessionId) { WorldId = worldId; SessionId = sessionId; }
        }

        private enum JobKind { Auth, Register, PassVerify, PassHash, GmHash }

        private sealed class Job
        {
            public JobKind Kind;
            public int WorldId, SessionId;
            public string Account = "";
            /// <summary>PassVerify: a senha nova espera aqui só até o hash ser pedido (sai do campo logo em seguida).</summary>
            public string? NewPassword;
            public string Ip = "";
            public GmCommandRequest? Gm;
        }

        private sealed class Token
        {
            public string Value = "";
            public DateTimeOffset ExpiresAt = DateTimeOffset.MaxValue;
        }

        private readonly ConcurrentQueue<RealmRequest> _inbox = new ConcurrentQueue<RealmRequest>();
        private readonly Dictionary<int, IWorld> _worlds = new Dictionary<int, IWorld>();
        private readonly Dictionary<string, Owner> _online = new Dictionary<string, Owner>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Token> _tokens = new Dictionary<string, Token>(StringComparer.OrdinalIgnoreCase);
        /// <summary>RESUME que tomou a conta de outra conexão: espera o dono antigo salvar e soltar (LogoutNotice ou WorldStopped).</summary>
        private readonly Dictionary<string, Owner> _takeover = new Dictionary<string, Owner>(StringComparer.OrdinalIgnoreCase);
        /// <summary>Nomes de herói reservados por um CREATE em andamento, com o canal que reservou.</summary>
        private readonly Dictionary<string, int> _charNames = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        /// <summary>Baú da conta: quem tem o lease agora (inventario-e-bau story 002).</summary>
        private readonly Dictionary<string, (Owner Holder, long Id)> _vaultLeases = new Dictionary<string, (Owner, long)>(StringComparer.OrdinalIgnoreCase);
        private long _nextLease;
        private readonly HashSet<string> _reserved = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<long, Job> _jobs = new Dictionary<long, Job>();
        private readonly IPasswordWorker? _passwords;
        private readonly IClock _clock;
        private readonly HashSet<string> _gm;
        private readonly bool _allowAllGm;
        private long _nextJob;

        internal Realm(IPasswordWorker? passwords = null, IClock? clock = null, IEnumerable<string>? gmAccounts = null, bool allowAllGm = false)
        {
            _passwords = passwords;
            _clock = clock ?? new SystemClock();
            _gm = new HashSet<string>(gmAccounts ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            _allowAllGm = allowAllGm;
        }

        /// <summary>Conta com comandos GM (lista do Realm, ADR-0012).</summary>
        public bool IsGm(string account) => _allowAllGm || _gm.Contains((account ?? "").Trim());

        /// <summary>Liga um World ao Realm. Feito na montagem (<see cref="RealmBuilder"/>), antes das threads subirem.</summary>
        public void AddWorld(IWorld world)
        {
            if (_worlds.ContainsKey(world.WorldId)) throw new ArgumentException($"World {world.WorldId} repetido");
            _worlds[world.WorldId] = world;
        }

        public void Post(RealmRequest request) => _inbox.Enqueue(request);

        /// <summary>true = o Realm tem um <see cref="IPasswordWorker"/>: o World manda a senha (AUTH/REGISTER) e não faz hash.</summary>
        public bool HashesPasswords => _passwords != null;

        /// <summary>Contas online agora (só para leitura na thread do Realm e nos testes).</summary>
        public int OnlineCount => _online.Count;

        /// <summary>Pedidos de hash esperando o worker (testes).</summary>
        public int PendingPasswordJobs => _jobs.Count;

        /// <summary>Dono da conta, se ela estiver online.</summary>
        public bool TryGetOwner(string account, out Owner owner) => _online.TryGetValue(account, out owner);

        /// <summary>Trata tudo o que está na caixa e os resultados do worker. Devolve quantos itens tratou.</summary>
        public int Pump()
        {
            int n = 0;
            while (_inbox.TryDequeue(out var r))
            {
                n++;
                switch (r)
                {
                    case LoginRequest l: Login(l); break;
                    case AuthRequest a: Auth(a); break;
                    case RegisterRequest g: Register(g); break;
                    case ResumeRequest m: Resume(m); break;
                    case LogoutNotice o: Logout(o); break;
                    case RevokeResume v: _tokens.Remove((v.Account ?? "").Trim()); break;
                    case AnnounceRequest an: foreach (var w in _worlds.Values) w.Deliver(new AnnounceReply(w.WorldId, an.Line)); break;
                    case WorldStopped st: Stopped(st.WorldId); break;
                    case CharNameRequest cn: ReserveCharName(cn); break;
                    case VaultLeaseRequest vl: LeaseVault(vl); break;
                    case VaultLeaseRelease vr: ReleaseVault(vr); break;
                    case CharNameRelease cr: if (_charNames.TryGetValue((cr.Name ?? "").Trim(), out var by) && by == cr.WorldId) _charNames.Remove(cr.Name!.Trim()); break;
                    case GmCommandRequest gm: Gm(gm); break;
                    case PasswordChangeRequest pc: ChangePassword(pc); break;
                    default: if (!HandleGuild(r) && !HandleRanking(r) && !HandleSiege(r)) HandleGold(r); break;   // guildas, guerra e ranking (Realm.Guilds.cs, Realm.Ranking.cs; ADR-0016)
                }
            }
            if (_passwords != null)
                while (_passwords.TryTake(out var res)) { n++; PasswordDone(res); }
            return n;
        }

        // ------------------------------------------------------------ login

        private void Login(LoginRequest l)
        {
            var name = (l.Account ?? "").Trim();
            if (name.Length == 0) { Reply(new LoginReply(l.WorldId, l.SessionId, name, false, "conta vazia")); return; }
            if (!TryClaim(name, l.WorldId, l.SessionId, out var error)) { Reply(new LoginReply(l.WorldId, l.SessionId, name, false, error)); return; }
            Reply(new LoginReply(l.WorldId, l.SessionId, name, true, "") { ResumeToken = NewToken(name) });
        }

        private void Auth(AuthRequest a)
        {
            var name = (a.Account ?? "").Trim();
            long id = ++_nextJob;
            if (_passwords == null || !_passwords.TryVerify(id, WorkerSession(a.WorldId, a.SessionId), a.Ip ?? "", a.Password ?? "", a.StoredHash))
            {
                Reply(new LoginReply(a.WorldId, a.SessionId, name, false, Busy));
                return;
            }
            _jobs[id] = new Job { Kind = JobKind.Auth, WorldId = a.WorldId, SessionId = a.SessionId, Account = name };
        }

        private void Register(RegisterRequest g)
        {
            var name = (g.Account ?? "").Trim();
            if (name.Length == 0) { Reply(new LoginReply(g.WorldId, g.SessionId, name, false, "conta vazia")); return; }
            if (_reserved.Contains(name) || _online.ContainsKey(name)) { Reply(new LoginReply(g.WorldId, g.SessionId, name, false, AccountExists)); return; }
            long id = ++_nextJob;
            if (_passwords == null || !_passwords.TryHash(id, WorkerSession(g.WorldId, g.SessionId), g.Ip ?? "", g.Password ?? ""))
            {
                Reply(new LoginReply(g.WorldId, g.SessionId, name, false, Busy));
                return;
            }
            _reserved.Add(name);   // ninguém registra o mesmo nome em outro canal enquanto o hash roda
            _jobs[id] = new Job { Kind = JobKind.Register, WorldId = g.WorldId, SessionId = g.SessionId, Account = name };
        }

        private void PasswordDone(PasswordResult r)
        {
            if (!_jobs.TryGetValue(r.RequestId, out var job)) return;
            _jobs.Remove(r.RequestId);
            if (job.Kind == JobKind.PassVerify || job.Kind == JobKind.PassHash) { PasswordStep(job, r); return; }
            if (job.Kind == JobKind.GmHash)
            {
                if (!r.Ok || r.NewHash == null) { Reply(GmAnswer(job.Gm!, false, Busy, false, null)); return; }
                GmRoute(job.Gm!, r.NewHash);
                return;
            }
            if (job.Kind == JobKind.Register)
            {
                _reserved.Remove(job.Account);
                if (!r.Ok || r.NewHash == null) { Reply(new LoginReply(job.WorldId, job.SessionId, job.Account, false, Busy)); return; }
            }
            else if (!r.Ok)
            {
                Reply(new LoginReply(job.WorldId, job.SessionId, job.Account, false, BadPassword) { BadCredentials = true });
                return;
            }
            if (!TryClaim(job.Account, job.WorldId, job.SessionId, out var error))
            {
                Reply(new LoginReply(job.WorldId, job.SessionId, job.Account, false, error));
                return;
            }
            Reply(new LoginReply(job.WorldId, job.SessionId, job.Account, true, "") { NewHash = r.NewHash, ResumeToken = NewToken(job.Account) });
        }

        /// <summary>
        /// RESUME: código certo, dentro do prazo e de uso único. Se a conexão antiga ainda for a dona (cabo puxado, Wi-Fi
        /// trocado), o World dela recebe um <see cref="KickNotice"/> e a conta passa para a sessão nova.
        /// </summary>
        private void Resume(ResumeRequest m)
        {
            var name = (m.Account ?? "").Trim();
            if (!_tokens.TryGetValue(name, out var t) || _clock.UtcNow >= t.ExpiresAt || !SameSecret(t.Value, m.Token ?? ""))
            {
                Reply(new LoginReply(m.WorldId, m.SessionId, name, false, BadResume) { BadCredentials = true });
                return;
            }
            _tokens.Remove(name);   // uso único
            if (InSiegeTransit(name)) { Reply(new LoginReply(m.WorldId, m.SessionId, name, false, AlreadyConnected)); return; }   // herói na batalha do cerco (ADR-0015)
            if (_online.TryGetValue(name, out var old) && !(old.WorldId == m.WorldId && old.SessionId == m.SessionId))
            {   // o dono antigo derruba e salva o herói; só depois do LogoutNotice dele a conta passa para esta sessão
                if (_takeover.TryGetValue(name, out var before))   // outro RESUME já esperava: esse perde
                    Reply(new LoginReply(before.WorldId, before.SessionId, name, false, AlreadyConnected));
                _takeover[name] = new Owner(m.WorldId, m.SessionId);
                if (_worlds.TryGetValue(old.WorldId, out var w))
                    w.Deliver(new KickNotice(old.WorldId, old.SessionId, "Sua conta entrou de novo em outra conexão.", "conta conectada em outra conexão"));
                else Release(name);
                return;
            }
            Grant(name, new Owner(m.WorldId, m.SessionId));
        }

        private void Grant(string name, Owner to)
        {
            _online[name] = to;
            Reply(new LoginReply(to.WorldId, to.SessionId, name, true, "") { ResumeToken = NewToken(name) });
        }

        /// <summary>O dono soltou a conta: passa para o RESUME que esperava, ou abre a janela do código de volta.</summary>
        private void Release(string name, bool gmLock = false)
        {
            _online.Remove(name);
            _vaultLeases.Remove(name);   // o dono saiu: o baú fica livre (quem entra depois pede um lease novo)
            if (_takeover.TryGetValue(name, out var next)) { _takeover.Remove(name); Grant(name, next); }
            else if (!gmLock) StartResumeWindow(name);
        }

        private void Logout(LogoutNotice o)
        {
            var name = (o.Account ?? "").Trim();
            if (_online.TryGetValue(name, out var owner) && owner.WorldId == o.WorldId && owner.SessionId == o.SessionId)
                Release(name, o.SessionId == GmLockSession);
            else if (_takeover.TryGetValue(name, out var want) && want.WorldId == o.WorldId && want.SessionId == o.SessionId)
                _takeover.Remove(name);   // quem esperava caiu antes: o dono antigo fica (o kick dele já foi)
        }

        /// <summary>Canal parado: as contas dele ficam livres para entrar em outro canal (o código de volta continua valendo 10 min).</summary>
        private void Stopped(int worldId)
        {
            var gone = new List<string>();
            foreach (var kv in _online) if (kv.Value.WorldId == worldId) gone.Add(kv.Key);
            var waiting = new List<string>();
            foreach (var kv in _takeover) if (kv.Value.WorldId == worldId) waiting.Add(kv.Key);
            foreach (var name in waiting) _takeover.Remove(name);
            foreach (var name in gone) Release(name);
            var jobs = new List<long>();
            foreach (var kv in _jobs) if (kv.Value.WorldId == worldId) jobs.Add(kv.Key);
            foreach (var id in jobs) { if (_jobs[id].Kind == JobKind.Register) _reserved.Remove(_jobs[id].Account); _jobs.Remove(id); }
            var names = new List<string>();
            foreach (var kv in _charNames) if (kv.Value == worldId) names.Add(kv.Key);
            foreach (var n in names) _charNames.Remove(n);
            names.Clear();
            foreach (var kv in _vaultLeases) if (kv.Value.Holder.WorldId == worldId) names.Add(kv.Key);
            foreach (var n in names) _vaultLeases.Remove(n);
            GuildWorldStopped(worldId);
        }

        // ------------------------------------------------------------ baú da conta (inventario-e-bau story 002)

        /// <summary>Contas com o baú em uso agora (testes e status).</summary>
        public int VaultLeaseCount => _vaultLeases.Count;

        /// <summary>
        /// true = esta sessão tem o lease <paramref name="leaseId"/> do baú da conta. É a conferência do <c>VaultCommit</c>
        /// (gravação do baú) quando a gravação passar pelo <c>PersistenceWriter</c> (Persistência 007 parte 2). Só na thread do Realm.
        /// </summary>
        public bool HoldsVaultLease(string account, int worldId, int sessionId, long leaseId) =>
            _vaultLeases.TryGetValue((account ?? "").Trim(), out var l) && l.Id == leaseId && l.Holder.WorldId == worldId && l.Holder.SessionId == sessionId;

        private void LeaseVault(VaultLeaseRequest r)
        {
            var name = (r.Account ?? "").Trim();
            bool owner = _online.TryGetValue(name, out var o) && o.WorldId == r.WorldId && o.SessionId == r.SessionId;
            if (!owner) { Reply(new VaultLeaseReply(r.WorldId, r.SessionId, name, false, 0)); return; }   // só a sessão dona da conta
            if (_vaultLeases.TryGetValue(name, out var l))
            {
                bool same = l.Holder.WorldId == r.WorldId && l.Holder.SessionId == r.SessionId;
                Reply(new VaultLeaseReply(r.WorldId, r.SessionId, name, same, same ? l.Id : 0));
                return;
            }
            long id = ++_nextLease;
            _vaultLeases[name] = (new Owner(r.WorldId, r.SessionId), id);
            Reply(new VaultLeaseReply(r.WorldId, r.SessionId, name, true, id));
        }

        private void ReleaseVault(VaultLeaseRelease r)
        {
            var name = (r.Account ?? "").Trim();
            if (_vaultLeases.TryGetValue(name, out var l) && l.Id == r.LeaseId && l.Holder.WorldId == r.WorldId && l.Holder.SessionId == r.SessionId)
                _vaultLeases.Remove(name);
        }

        /// <summary>Nomes de herói reservados agora (testes).</summary>
        public int ReservedCharNames => _charNames.Count;

        private void ReserveCharName(CharNameRequest r)
        {
            var name = (r.Name ?? "").Trim();
            bool ok = name.Length > 0 && !_charNames.ContainsKey(name);
            if (ok) _charNames[name] = r.WorldId;
            Reply(new CharNameReply(r.WorldId, r.SessionId, name, ok));
        }

        // ------------------------------------------------------------ GM e troca de senha (seguranca-login-tls story 007)

        public const string NotGm = "comandos GM desativados para esta conta";
        public const string GmOnGm = "não dá para mexer em outro GM pelo jogo (use o console do servidor)";
        public const string WrongCurrentPassword = "senha atual incorreta";

        private void Gm(GmCommandRequest g)
        {
            if (!g.Console && !IsGm(g.By)) { Reply(GmAnswer(g, false, NotGm, false, null)); return; }
            if (!g.Console && g.Action != GmAction.Unmute && g.Action != GmAction.Unban && _gm.Contains(g.Account) && !string.Equals(g.Account, g.By, StringComparison.OrdinalIgnoreCase))
            { Reply(GmAnswer(g, false, GmOnGm, false, null)); return; }
            if (g.Action == GmAction.SetPassword)
            {   // senha temporária: o hash sai do worker antes de aplicar
                long id = ++_nextJob;
                if (_passwords == null || !_passwords.TryHash(id, WorkerSession(g.WorldId, g.SessionId), "gm", g.Secret ?? ""))
                { Reply(GmAnswer(g, false, Busy, false, null)); return; }
                _jobs[id] = new Job { Kind = JobKind.GmHash, WorldId = g.WorldId, SessionId = g.SessionId, Account = g.Account, Gm = g };
                return;
            }
            GmRoute(g, null);
        }

        /// <summary>Conta online: o canal dono aplica (GmApply). Offline: o canal que pediu aplica no banco (ApplyHere).</summary>
        private void GmRoute(GmCommandRequest g, string? hash)
        {
            var name = (g.Account ?? "").Trim();
            if (g.Action == GmAction.Ban || g.Action == GmAction.SetPassword) _tokens.Remove(name);   // o código de volta deixa de valer
            if (_online.TryGetValue(name, out var owner) && _worlds.TryGetValue(owner.WorldId, out var w))
            {
                w.Deliver(new GmApply(owner.WorldId, owner.SessionId, g.Action, name, g.Amount, g.Reason, g.By, hash));
                // a conta fica com dono até o canal dela salvar e mandar o LogoutNotice (nada de herói carregado em dois lugares)
                Reply(GmAnswer(g, true, $"aplicado no canal {owner.WorldId}", false, hash));
                return;
            }
            if (g.Action == GmAction.Kick) { Reply(GmAnswer(g, false, $"{name} não está conectado", false, null)); return; }
            _online[name] = new Owner(g.WorldId, GmLockSession);   // ninguém entra até o canal do GM gravar e soltar
            Reply(GmAnswer(g, true, "", true, hash));
        }

        private static GmReply GmAnswer(GmCommandRequest g, bool ok, string text, bool applyHere, string? hash) =>
            new GmReply(g.WorldId, g.SessionId, ok, text, applyHere, g.Action, g.Account, g.Amount, g.Reason, g.By, hash);

        private void ChangePassword(PasswordChangeRequest pc)
        {
            long id = ++_nextJob;
            if (_passwords == null || !_passwords.TryVerify(id, WorkerSession(pc.WorldId, pc.SessionId), pc.Ip ?? "", pc.OldPassword ?? "", pc.StoredHash))
            { Reply(new PasswordReply(pc.WorldId, pc.SessionId, false, Busy, null)); return; }
            _jobs[id] = new Job { Kind = JobKind.PassVerify, WorldId = pc.WorldId, SessionId = pc.SessionId, Account = (pc.Account ?? "").Trim(), NewPassword = pc.NewPassword, Ip = pc.Ip ?? "" };
        }

        private void PasswordStep(Job job, PasswordResult r)
        {
            if (job.Kind == JobKind.PassVerify)
            {
                var pass = job.NewPassword ?? "";
                job.NewPassword = null;
                if (!r.Ok) { Reply(new PasswordReply(job.WorldId, job.SessionId, false, WrongCurrentPassword, null)); return; }
                long id = ++_nextJob;
                if (_passwords == null || !_passwords.TryHash(id, WorkerSession(job.WorldId, job.SessionId), job.Ip, pass))
                { Reply(new PasswordReply(job.WorldId, job.SessionId, false, Busy, null)); return; }
                _jobs[id] = new Job { Kind = JobKind.PassHash, WorldId = job.WorldId, SessionId = job.SessionId, Account = job.Account };
                return;
            }
            if (!r.Ok || r.NewHash == null) { Reply(new PasswordReply(job.WorldId, job.SessionId, false, Busy, null)); return; }
            _tokens.Remove(job.Account);   // senha nova: o código de volta antigo não vale mais
            Reply(new PasswordReply(job.WorldId, job.SessionId, true, "", r.NewHash));
        }

        // ------------------------------------------------------------ apoio

        private static string Busy => PasswordWorker.BusyMessage.StartsWith("ERR ") ? PasswordWorker.BusyMessage.Substring(4) : PasswordWorker.BusyMessage;

        /// <summary>Chave da sessão no worker: sessões de canais diferentes podem ter o mesmo número.</summary>
        private static int WorkerSession(int worldId, int sessionId) => unchecked(worldId * 1_000_003 + sessionId);

        private bool TryClaim(string name, int worldId, int sessionId, out string error)
        {
            if (_online.ContainsKey(name)) { error = AlreadyConnected; return false; }
            _online[name] = new Owner(worldId, sessionId);
            error = "";
            return true;
        }

        private void StartResumeWindow(string name)
        {
            if (_tokens.TryGetValue(name, out var t) && t.ExpiresAt == DateTimeOffset.MaxValue) t.ExpiresAt = _clock.UtcNow + ResumeWindow;
        }

        /// <summary>Código novo de 128 bits para a conta (o anterior deixa de valer).</summary>
        private string NewToken(string name)
        {
            var bytes = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            var t = new Token { Value = BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant() };
            _tokens[name] = t;
            return t.Value;
        }

        /// <summary>Compara em tempo constante (não vaza quantos caracteres batem).</summary>
        private static bool SameSecret(string a, string b)
        {
            if (a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }

        private void Reply(RealmReply reply)
        {
            if (_worlds.TryGetValue(reply.WorldId, out var w)) w.Deliver(reply);
        }
    }
}
