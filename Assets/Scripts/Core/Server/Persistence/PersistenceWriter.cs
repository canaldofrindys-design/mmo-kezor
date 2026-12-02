#nullable enable
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Kezor.Core.Server.Persistence
{
    /// <summary>
    /// O único que lê e grava no banco (ADR-0011, Decisões 4 a 8). Recebe <see cref="SaveBatch"/> e <see cref="LoadRequest"/>
    /// por fila, de qualquer thread, e trata em <see cref="Pump"/>: na thread própria (<see cref="Start"/>) ou na do teste.
    /// <list type="bullet">
    /// <item>Versão por chave: item com versão igual ou menor que a já gravada é pulado.</item>
    /// <item>Coalescência: lote com exatamente as mesmas chaves de um pendente substitui o pendente.</item>
    /// <item>Leitura de uma chave com lote pendente devolve o snapshot pendente.</item>
    /// <item>Erro passageiro: o lote espera (1, 2, 4 … até 30 s) e é repetido; os lotes de outras chaves seguem gravando, os da
    /// mesma chave esperam atrás dele (a ordem por chave nunca muda). Passou do prazo (<see cref="PersistenceOptions.GiveUpAfter"/>):
    /// o lote vai para <c>pending/</c>, entra no próximo boot (<see cref="ImportPending"/>) e o dono recebe <c>SaveResult(Ok: false)</c>.</item>
    /// <item>Erro permanente: <c>SaveResult(Ok: false)</c>, sem repetir; o lote vai para <c>pending/failed/</c> para análise.</item>
    /// </list>
    /// Stories: production/epics/persistencia/story-002-gravador-versoes-coalescencia.md e story-003-falha-e-pendentes.md
    /// </summary>
    public sealed class PersistenceWriter : IPersistenceWriter
    {
        private readonly IRepositorySet _db;
        private readonly IPersistenceReplySink _sink;
        private readonly ConcurrentQueue<object> _inbox = new ConcurrentQueue<object>();
        private readonly LinkedList<Entry> _queue = new LinkedList<Entry>();             // só na thread do gravador
        private readonly List<object> _deferred = new List<object>();
        /// <summary>Acorda a thread quando chega lote ou leitura (sem ele, uma leitura esperava o cochilo inteiro da thread ociosa).</summary>
        private readonly AutoResetEvent _wake = new AutoResetEvent(false);                    // chegou no meio da gravação (ServeReads)
        private readonly PersistenceOptions _opt;
        private readonly Dictionary<string, SnapshotItem> _parked = new Dictionary<string, SnapshotItem>(StringComparer.OrdinalIgnoreCase);
        private bool _anyParked;
        private readonly Dictionary<string, long> _written = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        private readonly object _gate = new object();
        private volatile bool _stopping;
        private DateTime _drainUntil;
        private Thread? _thread;
        private int _pendingCount;

        public PersistenceWriter(IRepositorySet db, IPersistenceReplySink sink, PersistenceOptions? options = null)
        {
            _db = db; _sink = sink; _opt = options ?? new PersistenceOptions();
        }

        /// <summary>Lote na fila com o estado das tentativas.</summary>
        private sealed class Entry
        {
            public SaveBatch Batch;
            public int Attempts;
            public DateTime FirstFailure, NextAttempt;
            public Entry(SaveBatch b) { Batch = b; }
        }

        private enum Outcome { Written, Transient, Permanent }

        /// <summary>Lotes ainda não gravados (fila de entrada + fila interna).</summary>
        public int Pending => Volatile.Read(ref _pendingCount);

        /// <summary>Última versão gravada de uma chave (-1 se nunca).</summary>
        public long WrittenVersion(string key) { lock (_gate) return _written.TryGetValue(key, out var v) ? v : -1; }

        public void Enqueue(SaveBatch batch)
        {
            Interlocked.Increment(ref _pendingCount);
            _inbox.Enqueue(batch);
            _wake.Set();
        }

        public void RequestLoad(LoadRequest request) { _inbox.Enqueue(request); _wake.Set(); }

        /// <summary>Um passo: puxa a caixa de entrada (coalescendo), responde leituras e grava a fila. Devolve quantos lotes gravou.</summary>
        public int Pump()
        {
            // Em ordem de chegada: a leitura que chegou depois de um save enxerga o pendente (o lote já está na fila).
            foreach (var m in _deferred) Handle(m);
            _deferred.Clear();
            while (_inbox.TryDequeue(out var m)) Handle(m);
            int written = 0;
            var now = _opt.Now();
            var blocked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);   // chaves com lote esperando à frente
            bool blockAll = false;                                                   // backup espera tudo o que veio antes
            for (var n = _queue.First; n != null;)
            {
                var next = n.Next;
                var e = n.Value;
                bool isBackup = e.Batch.Items.Any(i => i is BackupItem);
                bool wait = blockAll || (isBackup && blocked.Count > 0) || e.Batch.Items.Any(i => blocked.Contains(i.Key)) || e.NextAttempt > now;
                if (!wait)
                {
                    var outcome = Write(e.Batch, out var error);
                    if (outcome == Outcome.Written)
                    {
                        _sink.Deliver(e.Batch.ReplyChannel, new SaveResult(e.Batch.Owner, e.Batch.ReplySession, true, null));
                        Done(n); written++; n = next;
                        ServeReads();   // leitura que chegou enquanto a fila grava não espera a fila inteira
                        continue;
                    }
                    if (outcome == Outcome.Permanent)
                    {
                        _opt.PendingStore?.Park(e.Batch, error, permanent: true);
                        _sink.Deliver(e.Batch.ReplyChannel, new SaveResult(e.Batch.Owner, e.Batch.ReplySession, false, error));
                        Done(n); n = next; continue;
                    }
                    // passageiro: espera crescente; venceu o prazo → pending/
                    if (e.Attempts == 0) e.FirstFailure = now;
                    e.Attempts++;
                    if (now - e.FirstFailure >= _opt.GiveUpAfter)
                    {
                        Park(e.Batch, error);
                        _sink.Deliver(e.Batch.ReplyChannel, new SaveResult(e.Batch.Owner, e.Batch.ReplySession, false, GaveUpMessage));
                        Done(n); n = next; continue;
                    }
                    e.NextAttempt = now + _opt.RetryDelay(e.Attempts);
                }
                foreach (var i in e.Batch.Items) blocked.Add(i.Key);
                if (isBackup) blockAll = true;
                n = next;
            }
            return written;
        }

        private void Handle(object m)
        {
            if (m is SaveBatch b) Add(b);
            else if (m is LoadRequest l) Load(l);
            else if (m is SyncCall sc) sc.Run(this);
        }

        /// <summary>
        /// No meio da gravação da fila: responde as leituras que chegaram, na ordem. Ao achar um lote novo, para e guarda ele e o
        /// que vem depois para o próximo passo (mexer na fila agora atrapalharia o laço; e a leitura de depois tem de ver o lote).
        /// </summary>
        private void ServeReads()
        {
            if (_deferred.Count > 0) return;
            while (_inbox.TryDequeue(out var m))
            {
                if (m is SaveBatch) { _deferred.Add(m); while (_inbox.TryDequeue(out var r)) _deferred.Add(r); return; }
                Handle(m);
            }
        }

        /// <summary>Pedido síncrono (<see cref="LoadNow"/>, <see cref="RunNow{T}"/>): roda na thread do gravador e acorda quem pediu.</summary>
        private sealed class SyncCall
        {
            private readonly Action<PersistenceWriter> _work;
            public readonly ManualResetEventSlim Done = new ManualResetEventSlim(false);
            public Exception? Error;
            public SyncCall(Action<PersistenceWriter> work) { _work = work; }
            public void Run(PersistenceWriter w)
            {
                try { _work(w); } catch (Exception e) { Error = e; }
                finally { Done.Set(); }
            }
        }

        /// <summary>Prazo padrão de uma leitura síncrona.</summary>
        public static readonly TimeSpan DefaultReadTimeout = TimeSpan.FromSeconds(10);

        private void Call(SyncCall call, TimeSpan? timeout)
        {
            _inbox.Enqueue(call);
            _wake.Set();
            if (!IsRunning) { while (!call.Done.IsSet) Pump(); }   // testes e boot: quem pede faz o passo
            else if (!call.Done.Wait(timeout ?? DefaultReadTimeout))
                throw new TimeoutException("o gravador não respondeu a leitura no prazo");
            if (call.Error != null) throw new InvalidOperationException("leitura do banco falhou: " + call.Error.Message, call.Error);
        }

        /// <summary>
        /// Leitura síncrona de uma chave pela thread do gravador (ADR-0011: só ele toca o banco). Enxerga o lote pendente da chave,
        /// então nunca devolve um save mais velho do que o que está na fila. Quem chama espera (login, lista, jogar, GM offline).
        /// <example><code>var r = writer.LoadNow("char:ana"); if (r.Ok &amp;&amp; r.Json != null) { ... }</code></example>
        /// </summary>
        public LoadResult LoadNow(string key, TimeSpan? timeout = null)
        {
            LoadResult? result = null;
            Call(new SyncCall(w => result = w.Resolve(new LoadRequest(key, 0, 0))), timeout);
            return result!;
        }

        /// <summary>Roda uma leitura qualquer no banco pela thread do gravador (guildas e ranking no início do canal).</summary>
        public T RunNow<T>(Func<IRepositorySet, T> read, TimeSpan? timeout = null)
        {
            T result = default!;
            Call(new SyncCall(w => result = read(w._db)), timeout);
            return result;
        }

        /// <summary>Texto do <c>SaveResult</c> quando o banco não voltou no prazo (o lote ficou em <c>pending/</c>).</summary>
        public const string GaveUpMessage = "o banco não respondeu; o progresso ficou guardado e entra quando o servidor reiniciar";

        private void Done(LinkedListNode<Entry> n)
        {
            _queue.Remove(n);
            Interlocked.Decrement(ref _pendingCount);
        }

        private void Park(SaveBatch b, string reason)
        {
            _opt.PendingStore?.Park(b, reason, permanent: false);
            foreach (var it in b.Items)
                if (!(it is BackupItem) && (!_parked.TryGetValue(it.Key, out var old) || old.Version < it.Version)) _parked[it.Key] = it;
            _anyParked = true;
        }

        /// <summary>
        /// Início do servidor, antes de abrir as portas: grava os lotes de <c>pending/</c> em ordem de versão e apaga cada um.
        /// Lote cujos itens já estão velhos é descartado. false = o banco ainda não aceita (os arquivos ficam).
        /// </summary>
        public bool ImportPending()
        {
            var store = _opt.PendingStore;
            if (store == null) return true;
            foreach (var p in store.List().OrderBy(p => p.Batch.Items.Length == 0 ? 0 : p.Batch.Items.Min(i => i.Version)).ThenBy(p => p.Id, StringComparer.Ordinal))
            {
                var outcome = Write(p.Batch, out var error);
                if (outcome == Outcome.Transient) return false;
                if (outcome == Outcome.Permanent) store.Park(p.Batch, error, permanent: true);
                store.Remove(p);
            }
            return true;
        }

        /// <summary>Depois de gravar uma versão nova: tira de <c>pending/</c> o que ficou velho (para o próximo boot não voltar atrás).</summary>
        private void PruneParked()
        {
            if (!_anyParked) return;
            foreach (var key in _parked.Keys.ToList())
                if (_parked[key].Version <= WrittenVersion(key)) _parked.Remove(key);
            var store = _opt.PendingStore;
            if (store != null)
                foreach (var p in store.List())
                {
                    var keep = p.Batch.Items.Where(i => i.Version > WrittenVersion(i.Key)).ToArray();
                    if (keep.Length == 0) store.Remove(p);
                    else if (keep.Length < p.Batch.Items.Length) store.Replace(p, p.Batch with { Items = keep });
                }
            _anyParked = _parked.Count > 0;
        }

        private static bool SameKeys(SaveBatch a, SaveBatch b)
        {
            if (a.Items.Length != b.Items.Length) return false;
            var ka = a.Items.Select(i => i.Key).OrderBy(k => k, StringComparer.OrdinalIgnoreCase);
            var kb = b.Items.Select(i => i.Key).OrderBy(k => k, StringComparer.OrdinalIgnoreCase);
            return ka.SequenceEqual(kb, StringComparer.OrdinalIgnoreCase);
        }

        private void Add(SaveBatch b)
        {
            // Coalescência: nunca mexe num lote que já foi tentado e está esperando para repetir.
            for (var n = _queue.First; n != null; n = n.Next)
                if (n.Value.Attempts == 0 && SameKeys(n.Value.Batch, b))
                {
                    _queue.Remove(n);
                    Interlocked.Decrement(ref _pendingCount);
                    break;
                }
            _queue.AddLast(new Entry(b));
        }

        private Outcome Write(SaveBatch b, out string error)
        {
            error = "";
            var items = b.Items.Where(i => i is BackupItem || i.Version > WrittenVersion(i.Key)).ToList();
            try
            {
                using (var uow = _db.Begin())
                {
                    foreach (var it in items)
                        switch (it)
                        {
                            case CharacterItem c: uow.Upsert(c); break;
                            case AccountItem a: uow.Upsert(a); break;
                            case GuildItem g: uow.Upsert(g); break;
                            case RankingItem r: uow.Upsert(r); break;
                            case RealmStateItem s: uow.Upsert(s); break;
                            case DeleteItem d: uow.Delete(d); break;
                            case BackupItem: break;
                        }
                    uow.Commit();
                }
                lock (_gate) foreach (var it in items) if (!(it is BackupItem)) _written[it.Key] = it.Version;
                foreach (var it in items) if (it is BackupItem bk) _db.Backup(bk.TargetFile);
                PruneParked();
                return Outcome.Written;
            }
            catch (TransientPersistenceException e) { error = e.Message; return Outcome.Transient; }
            catch (Exception e) { error = e.Message; return Outcome.Permanent; }   // permanente: sai da fila, o dono decide
        }

        /// <summary>Snapshot pendente mais novo de uma chave (o último lote da fila que a contém).</summary>
        private SnapshotItem? PendingItem(string key)
        {
            for (var n = _queue.Last; n != null; n = n.Previous)
                foreach (var it in n.Value.Batch.Items)
                    if (string.Equals(it.Key, key, StringComparison.OrdinalIgnoreCase)) return it;
            return _parked.TryGetValue(key, out var parked) ? parked : null;   // venceu o prazo e foi para pending/
        }

        private void Load(LoadRequest l) => _sink.Deliver(l.ReplyChannel, Resolve(l));

        private LoadResult Resolve(LoadRequest l)
        {
            var pending = PendingItem(l.Key);
            if (pending != null)
            {
                string? json = pending switch
                {
                    CharacterItem c => c.Snap.Json,
                    AccountItem a => a.Snap.Json,
                    GuildItem g => g.Snap.Json,
                    RankingItem r => r.Json,
                    RealmStateItem s => s.Json,
                    _ => null,                            // apagado
                };
                return new LoadResult(l.Key, l.ReplySession, true, json, null);
            }
            try
            {
                int colon = l.Key.IndexOf(':');
                string kind = colon < 0 ? l.Key : l.Key.Substring(0, colon), name = colon < 0 ? "" : l.Key.Substring(colon + 1);
                if (kind == "charlist")
                {
                    return new LoadResult(l.Key, l.ReplySession, true, null, _db.LoadCharacterList(name));
                }
                string? json = kind switch
                {
                    "char" => _db.LoadCharacter(name),
                    "acct" => _db.LoadAccount(name),
                    "ranking" => _db.LoadRanking(),
                    "realm" => _db.LoadRealmState(name),
                    _ => null,
                };
                return new LoadResult(l.Key, l.ReplySession, true, json, null);
            }
            catch (Exception)
            {
                return new LoadResult(l.Key, l.ReplySession, false, null, null);
            }
        }

        // ------------------------------------------------------------ thread própria

        /// <summary>Sobe a thread do gravador (servidor dedicado e do editor). Os testes chamam <see cref="Pump"/> direto.</summary>
        public void Start(int idleMs = 50)
        {
            if (_thread != null) return;
            _stopping = false;
            _thread = new Thread(() =>
            {
                // Parando: a própria thread esvazia a fila até o prazo (o banco continua sendo tocado só por ela).
                while (!_stopping || (Pending > 0 && DateTime.UtcNow < _drainUntil))
                {
                    if (Pump() == 0) _wake.WaitOne(_stopping ? 10 : idleMs);   // ociosa: dorme até chegar trabalho (ou o prazo, para repetir lote)
                }
            }) { IsBackground = true, Name = "Kezor.PersistenceWriter" };
            _thread.Start();
        }

        public bool IsRunning => _thread != null && _thread.IsAlive;

        /// <summary>Para a thread e grava o que der dentro do prazo. Idempotente. false = sobrou lote.</summary>
        public bool DrainAndStop(TimeSpan timeout)
        {
            var t = _thread;
            var until = DateTime.UtcNow + timeout;
            _drainUntil = until;
            _stopping = true;
            _wake.Set();
            if (t != null && t.IsAlive) t.Join(timeout + TimeSpan.FromSeconds(5));
            _thread = null;
            if (t == null)   // sem thread (testes): quem pede esvazia
                while (Pending > 0 && DateTime.UtcNow < until)
                    if (Pump() == 0) Thread.Sleep(10);
            if (Pending == 0) return true;
            // Prazo vencido (banco lento ou fora): o que sobrou vai para pending/ e entra no próximo boot (story 008, AC-1).
            foreach (var m in _deferred) if (m is SaveBatch b) Add(b);
            _deferred.Clear();
            while (_inbox.TryDequeue(out var m)) if (m is SaveBatch b) Add(b);
            if (_opt.PendingStore != null)
                for (var n = _queue.First; n != null;)
                {
                    var next = n.Next;
                    if (!n.Value.Batch.Items.All(i => i is BackupItem)) Park(n.Value.Batch, "desligamento: o banco não gravou no prazo");
                    Done(n); n = next;
                }
            return false;
        }
    }

    /// <summary>Espera entre tentativas, prazo e para onde vai o lote que não gravou (ADR-0011, Decisão 7).</summary>
    public sealed class PersistenceOptions
    {
        /// <summary>Relógio (os testes trocam por um falso).</summary>
        public Func<DateTime> Now = () => DateTime.UtcNow;
        public TimeSpan FirstRetry = TimeSpan.FromSeconds(1);
        public TimeSpan MaxRetry = TimeSpan.FromSeconds(30);
        /// <summary>Banco fora do ar por mais que isto: o lote vai para <c>pending/</c> e o dono é avisado.
        /// 5 min: recomendação aplicada (Alex confirma).</summary>
        public TimeSpan GiveUpAfter = TimeSpan.FromMinutes(5);
        /// <summary>null: sem pasta (o lote vencido só avisa o dono). O host usa <see cref="PendingFileStore"/> em <c>data/pending/</c>.</summary>
        public IPendingStore? PendingStore;

        /// <summary>Espera antes da tentativa seguinte: 1, 2, 4 … até <see cref="MaxRetry"/>.</summary>
        public TimeSpan RetryDelay(int attempts)
        {
            double s = FirstRetry.TotalSeconds * Math.Pow(2, Math.Min(attempts - 1, 20));
            return TimeSpan.FromSeconds(Math.Min(s, MaxRetry.TotalSeconds));
        }
    }
}
