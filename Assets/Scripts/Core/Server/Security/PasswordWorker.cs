#nullable enable
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;

namespace Kezor.Core.Server.Security
{
    public enum PasswordJobKind { Verify, Hash }

    /// <summary>Resultado de um pedido ao <see cref="IPasswordWorker"/>. <see cref="NewHash"/>: hash novo (pedido de hash, ou
    /// senha certa com menos iterações que as configuradas: o dono grava junto com a conta).</summary>
    public sealed class PasswordResult
    {
        public readonly long RequestId;
        public readonly int Session;
        public readonly PasswordJobKind Kind;
        public readonly bool Ok;
        public readonly string? NewHash;

        public PasswordResult(long requestId, int session, PasswordJobKind kind, bool ok, string? newHash)
        { RequestId = requestId; Session = session; Kind = kind; Ok = ok; NewHash = newHash; }
    }

    /// <summary>
    /// Hash de senha fora das threads do jogo (ADR-0012, seguranca-login-tls story 005). <c>TryVerify</c>/<c>TryHash</c> devolvem
    /// false quando um limite estoura (o dono responde <see cref="PasswordWorker.BusyMessage"/>); o resultado sai em <c>TryTake</c>,
    /// lido pelo dono no tick dele.
    /// </summary>
    public interface IPasswordWorker : IDisposable
    {
        /// <param name="storedHash">null = conta não existe: confere contra um hash falso fixo e responde como senha errada.</param>
        bool TryVerify(long requestId, int session, string ip, string password, string? storedHash);
        bool TryHash(long requestId, int session, string ip, string password);
        bool TryTake(out PasswordResult result);
    }

    /// <summary>
    /// <see cref="IPasswordWorker"/> com threads próprias (2 por padrão). Limites, contando os que estão rodando: 1 por sessão,
    /// 2 por IP e 32 no total. Pertence ao host do <c>Realm</c> (não é static); <see cref="Dispose"/> é idempotente, espera as
    /// threads (<c>Join</c>) e descarta o que terminar depois. Não guarda senha em campo: ela só vive no item da fila.
    /// </summary>
    public sealed class PasswordWorker : IPasswordWorker
    {
        public const string BusyMessage = "ERR servidor ocupado, tente em alguns segundos";
        public const int DefaultThreads = 2, DefaultPerSession = 1, DefaultPerIp = 2, DefaultTotal = 32;

        private sealed class Job
        {
            public long RequestId; public int Session; public string Ip = ""; public PasswordJobKind Kind;
            public string Password = ""; public string? Stored;
        }

        private readonly int _iterations, _perSession, _perIp, _total;
        private readonly BlockingCollection<Job> _queue = new BlockingCollection<Job>();
        private readonly ConcurrentQueue<PasswordResult> _results = new ConcurrentQueue<PasswordResult>();
        private readonly Thread[] _threads;
        private readonly object _gate = new object();
        private readonly Dictionary<int, int> _bySession = new Dictionary<int, int>();
        private readonly Dictionary<string, int> _byIp = new Dictionary<string, int>();
        private int _pending;
        private volatile bool _stopped;
        private int _disposed;
        private readonly string _dummyHash;

        public PasswordWorker(int iterations = PasswordHasher.DefaultIterations, int threads = DefaultThreads,
                              int perSession = DefaultPerSession, int perIp = DefaultPerIp, int total = DefaultTotal)
        {
            _iterations = Math.Max(1000, iterations);
            _perSession = Math.Max(1, perSession); _perIp = Math.Max(1, perIp); _total = Math.Max(1, total);
            // hash falso com as mesmas iterações: conta inexistente leva o mesmo tempo que senha errada
            _dummyHash = PasswordHasher.Hash("kezor-conta-que-nao-existe", _iterations);
            _threads = new Thread[Math.Max(1, threads)];
            for (int i = 0; i < _threads.Length; i++)
            {
                _threads[i] = new Thread(Run) { IsBackground = true, Name = "Kezor.PasswordWorker." + i };
                _threads[i].Start();
            }
        }

        /// <summary>Pedidos na fila ou rodando agora.</summary>
        public int Pending { get { lock (_gate) return _pending; } }

        public bool TryVerify(long requestId, int session, string ip, string password, string? storedHash)
            => Enqueue(new Job { RequestId = requestId, Session = session, Ip = ip, Kind = PasswordJobKind.Verify, Password = password, Stored = storedHash });

        public bool TryHash(long requestId, int session, string ip, string password)
            => Enqueue(new Job { RequestId = requestId, Session = session, Ip = ip, Kind = PasswordJobKind.Hash, Password = password });

        public bool TryTake(out PasswordResult result) => _results.TryDequeue(out result!);

        private bool Enqueue(Job job)
        {
            if (_stopped) return false;
            lock (_gate)
            {
                if (_pending >= _total) return false;
                if (_bySession.TryGetValue(job.Session, out var s) && s >= _perSession) return false;
                if (_byIp.TryGetValue(job.Ip, out var p) && p >= _perIp) return false;
                _pending++; _bySession[job.Session] = s + 1; _byIp[job.Ip] = p + 1;
            }
            try { _queue.Add(job); return true; }
            catch (InvalidOperationException) { Release(job); return false; }   // parou entre a conferência e o Add
        }

        private void Release(Job job)
        {
            lock (_gate)
            {
                _pending--;
                if (_bySession.TryGetValue(job.Session, out var s)) { if (s <= 1) _bySession.Remove(job.Session); else _bySession[job.Session] = s - 1; }
                if (_byIp.TryGetValue(job.Ip, out var p)) { if (p <= 1) _byIp.Remove(job.Ip); else _byIp[job.Ip] = p - 1; }
            }
        }

        private void Run()
        {
            try
            {
                foreach (var job in _queue.GetConsumingEnumerable())
                {
                    PasswordResult r;
                    try { r = Work(job); }
                    catch (Exception) { r = new PasswordResult(job.RequestId, job.Session, job.Kind, false, null); }
                    job.Password = "";
                    Release(job);
                    if (!_stopped) _results.Enqueue(r);   // resultado que chega depois de parar é ignorado
                }
            }
            catch (ObjectDisposedException) { }
        }

        private PasswordResult Work(Job job)
        {
            if (job.Kind == PasswordJobKind.Hash)
                return new PasswordResult(job.RequestId, job.Session, job.Kind, true, PasswordHasher.Hash(job.Password, _iterations));
            if (job.Stored == null)
            {
                PasswordHasher.Verify(job.Password, _dummyHash);
                return new PasswordResult(job.RequestId, job.Session, job.Kind, false, null);
            }
            bool ok = PasswordHasher.Verify(job.Password, job.Stored);
            string? rehash = ok && IterationsOf(job.Stored) < _iterations ? PasswordHasher.Hash(job.Password, _iterations) : null;
            return new PasswordResult(job.RequestId, job.Session, job.Kind, ok, rehash);
        }

        /// <summary>Iterações gravadas no hash ("pbkdf2-sha256$iterações$sal$hash"); 0 se o formato não bate.</summary>
        public static int IterationsOf(string stored)
        {
            var parts = stored.Split('$');
            return parts.Length == 4 && parts[0] == "pbkdf2-sha256" && int.TryParse(parts[1], out var it) ? it : 0;
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 1) return;
            _stopped = true;
            try { _queue.CompleteAdding(); } catch (ObjectDisposedException) { }
            foreach (var t in _threads) t.Join();
            while (_results.TryDequeue(out _)) { }
            _queue.Dispose();
        }
    }
}
