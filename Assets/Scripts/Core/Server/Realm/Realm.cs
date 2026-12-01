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
    public sealed class Realm : IRealm
    {
        public const string AlreadyConnected = "esta conta já está conectada";
        public const string BadPassword = "conta ou senha incorretas";
        public const string BadResume = "sessão expirada, entre de novo com a senha";
        public const string AccountExists = "conta já existe";
        /// <summary>Quanto tempo depois da queda o código de volta ainda vale (ADR-0012).</summary>
        public static readonly TimeSpan ResumeWindow = TimeSpan.FromMinutes(10);

        /// <summary>Quem é dono de uma conta online.</summary>
        public readonly struct Owner
        {
            public readonly int WorldId, SessionId;
            public Owner(int worldId, int sessionId) { WorldId = worldId; SessionId = sessionId; }
        }

        private enum JobKind { Auth, Register }

        private sealed class Job
        {
            public JobKind Kind;
            public int WorldId, SessionId;
            public string Account = "";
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
        private readonly HashSet<string> _reserved = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<long, Job> _jobs = new Dictionary<long, Job>();
        private readonly IPasswordWorker? _passwords;
        private readonly IClock _clock;
        private long _nextJob;

        internal Realm(IPasswordWorker? passwords = null, IClock? clock = null)
        {
            _passwords = passwords;
            _clock = clock ?? new SystemClock();
        }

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
            if (_online.TryGetValue(name, out var old) && !(old.WorldId == m.WorldId && old.SessionId == m.SessionId))
            {
                if (_worlds.TryGetValue(old.WorldId, out var w))
                    w.Deliver(new KickNotice(old.WorldId, old.SessionId, "Sua conta entrou de novo em outra conexão.", "conta conectada em outra conexão"));
                _online.Remove(name);
            }
            _online[name] = new Owner(m.WorldId, m.SessionId);
            Reply(new LoginReply(m.WorldId, m.SessionId, name, true, "") { ResumeToken = NewToken(name) });
        }

        private void Logout(LogoutNotice o)
        {
            var name = (o.Account ?? "").Trim();
            if (_online.TryGetValue(name, out var owner) && owner.WorldId == o.WorldId && owner.SessionId == o.SessionId)
            {
                _online.Remove(name);
                StartResumeWindow(name);
            }
        }

        /// <summary>Canal parado: as contas dele ficam livres para entrar em outro canal (o código de volta continua valendo 10 min).</summary>
        private void Stopped(int worldId)
        {
            var gone = new List<string>();
            foreach (var kv in _online) if (kv.Value.WorldId == worldId) gone.Add(kv.Key);
            foreach (var name in gone) { _online.Remove(name); StartResumeWindow(name); }
            var jobs = new List<long>();
            foreach (var kv in _jobs) if (kv.Value.WorldId == worldId) jobs.Add(kv.Key);
            foreach (var id in jobs) { if (_jobs[id].Kind == JobKind.Register) _reserved.Remove(_jobs[id].Account); _jobs.Remove(id); }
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
