#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Kezor.Core.Server.Security;
using Kezor.Core.Time;

namespace Kezor.Core.Server.Realm
{
    /// <summary>
    /// Um canal hospedado pelo <see cref="RealmHost"/>: o World (<see cref="GameServer"/>), a rede dele e o que mais roda
    /// na thread do canal a cada tick (console, backup, log de status do servidor dedicado).
    /// </summary>
    public sealed class RealmChannel
    {
        public readonly GameServer Game;
        /// <summary>Rede do canal. Null = sem rede (testes que só usam o Core).</summary>
        public readonly TcpServerHost? Net;
        /// <summary>Roda na thread do canal depois de <c>Tick</c> e <c>Pump</c>, a cada tick. Recebe o relógio do tick (estatísticas).</summary>
        public Action<TickLoop>? OnTick;
        /// <summary>
        /// true = espera o prazo do tick com <c>Sleep</c> e termina com <c>SpinWait</c> (servidor dedicado, ritmo preciso).
        /// false = só <c>Sleep</c> (editor: não gasta um núcleo esperando).
        /// </summary>
        public bool PreciseTiming = true;

        public RealmChannel(GameServer game, TcpServerHost? net = null) { Game = game; Net = net; }
    }

    /// <summary>
    /// Sobe o <see cref="Realm"/> e os canais, cada um na sua thread (ADR-0010, story realm-e-canais 002). Os canais só
    /// conversam com o Realm por filas (<see cref="IRealm.Post"/> e <see cref="IWorld.Deliver"/>); cada thread lê a caixa
    /// no começo do próprio tick. Um canal cheio não atrasa outro: cada um tem o seu <see cref="TickLoop"/> de 30 Hz.
    ///
    /// Uso (servidor dedicado):
    /// <code>
    /// var host = new RealmHost(new RealmChannel(game, tcp) { OnTick = loop => ConsoleCommands() });
    /// host.Log = text => Console.WriteLine(text);
    /// host.Start();          // abre as portas (erro de porta em uso sai daqui) e sobe as threads
    /// ...
    /// host.Stop();           // para os canais (cada um salva todo mundo), depois o Realm; Join de até 5 s por thread
    /// </code>
    /// <see cref="Stop"/> pode ser chamado mais de uma vez, de qualquer thread menos a de um canal, e antes de <see cref="Start"/>.
    /// </summary>
    public sealed class RealmHost : IDisposable
    {
        /// <summary>Quanto o <see cref="Stop"/> espera cada thread terminar.</summary>
        public static readonly TimeSpan JoinTimeout = TimeSpan.FromSeconds(5);

        private readonly List<RealmChannel> _channels = new List<RealmChannel>();
        private readonly List<Thread> _threads = new List<Thread>();
        private readonly object _gate = new object();   // só Start/Stop (fora do tick)
        private volatile bool _running;
        private bool _started, _stopped;
        private Thread? _realmThread;

        /// <summary>O Realm deste host (já ligado a todos os canais).</summary>
        public Realm Realm { get; }

        /// <summary>Avisos do host (thread que caiu, Join que estourou o prazo). Pode ser chamado de qualquer thread.</summary>
        public Action<string>? Log;

        /// <summary>Erro no Realm (ADR-0010: derruba o processo). Chamado da thread do Realm, que para em seguida; o dono chama <see cref="Stop"/>.</summary>
        public Action<Exception>? RealmCrashed;

        private readonly IPasswordWorker? _passwords;

        public RealmHost(params RealmChannel[] channels) : this(channels, null) { }

        /// <param name="passwords">Hash de senha fora das threads do jogo (ADR-0012). O host passa a ser dono: o <see cref="Stop"/> faz o Dispose.</param>
        /// <param name="clock">Relógio do prazo do código de volta (testes).</param>
        /// <param name="gmAccounts">Contas GM conferidas pelo Realm na moderação (ADR-0012). Null = a lista do primeiro canal.</param>
        public RealmHost(IEnumerable<RealmChannel> channels, IPasswordWorker? passwords, IClock? clock = null, IEnumerable<string>? gmAccounts = null, bool allowAllGm = false)
        {
            var list = new List<RealmChannel>(channels);
            var b = new RealmBuilder().WithPasswords(passwords).WithClock(clock)
                .WithGm(gmAccounts ?? (list.Count > 0 ? list[0].Game.GmAccountList : null), allowAllGm || (list.Count > 0 && list[0].Game.AllowsAllGm));
            foreach (var c in list) { _channels.Add(c); b.AddWorld(c.Game); }
            if (_channels.Count == 0) throw new ArgumentException("o RealmHost precisa de pelo menos um canal");
            _passwords = passwords;
            Realm = b.Build();
            foreach (var c in _channels) c.Game.AttachRealm(Realm);
        }

        /// <summary>Canais que pararam sozinhos por erro (realm-e-canais story 006).</summary>
        public int StoppedChannels => Volatile.Read(ref _stoppedChannels);
        private int _stoppedChannels;

        public IReadOnlyList<RealmChannel> Channels => _channels;

        /// <summary>true entre <see cref="Start"/> e <see cref="Stop"/>.</summary>
        public bool IsRunning => _running;

        /// <summary>Threads deste host ainda vivas (0 depois de um <see cref="Stop"/> bem-sucedido).</summary>
        public int AliveThreads
        {
            get { lock (_gate) { int n = 0; foreach (var t in _threads) if (t.IsAlive) n++; return n; } }
        }

        /// <summary>Abre a rede de cada canal e sobe as threads. Se uma porta falhar, fecha o que já abriu e repassa o erro.</summary>
        public void Start()
        {
            lock (_gate)
            {
                if (_started) throw new InvalidOperationException("RealmHost já foi iniciado (crie outro para subir de novo)");
                _started = true;
                var opened = new List<TcpServerHost>();
                try
                {
                    foreach (var c in _channels) if (c.Net != null) { c.Net.Start(); opened.Add(c.Net); }
                }
                catch
                {
                    foreach (var n in opened) { try { n.Dispose(); } catch { } }
                    try { _passwords?.Dispose(); } catch { }
                    _stopped = true;
                    throw;
                }
                _running = true;
                _realmThread = new Thread(RealmLoop) { IsBackground = true, Name = "Kezor-Realm" };
                _threads.Add(_realmThread);
                foreach (var c in _channels)
                {
                    var ch = c;
                    _threads.Add(new Thread(() => WorldLoop(ch)) { IsBackground = true, Name = "Kezor-World-" + ch.Game.WorldId });
                }
                foreach (var t in _threads) t.Start();
            }
        }

        /// <summary>
        /// Para tudo: os canais terminam o tick, salvam todo mundo e mandam o que falta; depois o Realm trata os últimos
        /// avisos e para; por fim a rede fecha ("servidor desligando"). Idempotente; Join de até <see cref="JoinTimeout"/> por thread.
        /// </summary>
        public void Stop()
        {
            lock (_gate)
            {
                if (!_started || _stopped) return;
                _stopped = true;
                _running = false;
                foreach (var t in _threads)
                    if (t != _realmThread) Join(t);
                _realmStop = true;
                if (_realmThread != null) Join(_realmThread);
                try { _passwords?.Dispose(); } catch (Exception e) { Warn("parar o worker de senha: " + e.Message); }
                foreach (var c in _channels)
                    if (c.Net != null) { try { c.Net.Dispose(); } catch (Exception e) { Warn($"fechar a rede do canal {c.Game.WorldId}: {e.Message}"); } }
            }
        }

        public void Dispose() => Stop();

        private volatile bool _realmStop;

        private void Join(Thread t)
        {
            if (t == Thread.CurrentThread) { Warn($"Stop chamado de dentro da thread {t.Name}: ela não espera a si mesma"); return; }
            if (!t.Join(JoinTimeout)) Warn($"a thread {t.Name} não parou em {JoinTimeout.TotalSeconds:0} s");
        }

        private void Warn(string text) { try { Log?.Invoke("[RealmHost] " + text); } catch { } }

        /// <summary>O Realm trata a caixa até os canais pararem; uma última passada pega os avisos de saída do desligamento.</summary>
        private void RealmLoop()
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            double last = 0;
            while (!_realmStop)
            {
                try
                {
                    int n = Realm.Pump();
                    double now = clock.Elapsed.TotalSeconds;
                    if (now - last >= 0.1) { Realm.AdvanceGuildTime(now - last); last = now; }   // tempo de jogo das guerras (ADR-0013 Decisão 6)
                    if (n == 0) Thread.Sleep(1);
                }
                catch (Exception e)
                {   // o Realm é o dono das contas: com ele quebrado ninguém entra. Para e avisa o dono, que desliga tudo salvando.
                    Warn("erro no Realm, o servidor vai desligar: " + e);
                    try { RealmCrashed?.Invoke(e); } catch { }
                    return;
                }
            }
            try { Realm.Pump(); } catch (Exception e) { Warn("erro no Realm: " + e); }
            try { Realm.SaveRanking(); } catch (Exception e) { Warn("gravar o ranking: " + e.Message); }   // ADR-0016 Decisão 14
        }

        /// <summary>Laço de um canal: prazo fixo de 33,3 ms (ADR-0014), Tick, rede e o extra do canal.</summary>
        private void WorldLoop(RealmChannel c)
        {
            var loop = new TickLoop(Stopwatch.GetTimestamp, Stopwatch.Frequency);
            bool crashed = false;
            while (_running)
            {
                double wait = loop.NextDelayMs();
                if (c.PreciseTiming)
                {
                    if (wait > 2.5) Thread.Sleep((int)(wait - 2));
                    while (_running && loop.NextDelayMs() > 0) Thread.SpinWait(64);
                }
                else if (wait > 0) Thread.Sleep(Math.Max(1, (int)wait));
                if (!_running) break;
                try
                {
                    float dt = loop.BeginTick();
                    c.Game.Tick(dt);
                    loop.Mark(TickPart.Game);
                    c.Net?.Pump();
                    loop.Mark(TickPart.Pump);
                    c.OnTick?.Invoke(loop);
                    loop.Mark(TickPart.Total);
                }
                catch (Exception e)
                {   // realm-e-canais story 006: só este canal cai. Salva os heróis, solta as contas no Realm e fecha a rede dele.
                    Warn($"erro no canal {c.Game.WorldId}, o canal vai parar: {e}");
                    crashed = true;
                    break;
                }
            }
            // parando (desligamento ou erro): salva todo mundo nesta mesma thread (dona do World) e manda o que ficou na fila
            try { c.Game.SaveAllStopping(); } catch (Exception e) { Warn($"salvar o canal {c.Game.WorldId}: {e.Message}"); }
            try { c.Net?.Flush(); } catch { }
            if (crashed)
            {
                Interlocked.Increment(ref _stoppedChannels);
                Realm.Post(new WorldStopped(c.Game.WorldId));
                try { c.Net?.Dispose(); } catch { }   // os jogadores deste canal caem; os outros canais seguem
            }
        }
    }
}
