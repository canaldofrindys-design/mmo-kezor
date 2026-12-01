using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Host TCP com protocolo de linhas UTF-8. As threads de rede só leem e escrevem; toda a lógica roda em Pump()/Tick()
    /// na thread do jogo (Unity Update ou loop do servidor dedicado).
    ///
    /// Para aguentar muita gente e rede ruim:
    ///  • cada conexão tem a sua fila de envio e uma tarefa que escreve no socket: um jogador com internet lenta nunca
    ///    trava o servidor; se a fila dele passar do limite, só ele cai ("conexão lenta demais");
    ///  • limite de conexões no total e por endereço IP; linhas grandes e flood de mensagens são barrados;
    ///  • conexão muda (cabo puxado, jogo travado) cai depois de IdleTimeoutSeconds; keep-alive do TCP ligado;
    ///  • antes de fechar, o servidor manda "@BYE motivo" (expulso, banido, servidor desligando...), assim o cliente
    ///    sabe que não deve tentar reconectar sozinho.
    ///
    /// TLS (ADR-0012 Decisão 4): aceitar → limites (total e por IP, contando quem ainda está no handshake) → handshake do
    /// <see cref="IStreamWrapper"/> na tarefa da conexão (prazo <see cref="HandshakeTimeoutSeconds"/>, no máximo
    /// <see cref="MaxHandshakes"/> ao mesmo tempo) → registrar → leitura e escrita no mesmo stream. Acima do limite por IP
    /// fecha sem resposta; "servidor cheio" manda @BYE só depois do handshake.
    /// </summary>
    public sealed class TcpServerHost : IDisposable
    {
        private sealed class Client
        {
            public int Id;
            public TcpClient Tcp = null!;
            /// <summary>O stream da conexão: o <c>NetworkStream</c> ou o <c>SslStream</c> por cima dele.</summary>
            public Stream Stream = null!;
            public string Address = "";
            public readonly ConcurrentQueue<string> Out = new ConcurrentQueue<string>();
            public readonly SemaphoreSlim Signal = new SemaphoreSlim(0);
            public int Queued;
            public long LastSeen;
            public volatile bool Closing;
            /// <summary>Bytes já escritos nesta conexão (só a tarefa de escrita soma; o relatório lê).</summary>
            public long BytesSent, BytesAtLastReport;
            /// <summary>Termina quando a tarefa de escrita acaba (o @BYE saiu ou a conexão caiu).</summary>
            public readonly TaskCompletionSource<bool> WriteDone = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        private readonly GameServer _game;
        private readonly TcpListener _listener;
        private readonly IStreamWrapper _wrapper;
        private readonly ConcurrentDictionary<string, int> _handshaking = new ConcurrentDictionary<string, int>();
        private readonly SemaphoreSlim _handshakeSlots = new SemaphoreSlim(MaxHandshakes, MaxHandshakes);
        private int _handshakeCount;
        private readonly ConcurrentQueue<(int session, string line)> _inbox = new ConcurrentQueue<(int, string)>();
        private readonly ConcurrentDictionary<int, Client> _clients = new ConcurrentDictionary<int, Client>();
        private readonly ConcurrentQueue<Client> _connects = new ConcurrentQueue<Client>();
        private readonly ConcurrentQueue<int> _disconnects = new ConcurrentQueue<int>();
        private readonly CancellationTokenSource _cts = new CancellationTokenSource();
        private int _nextSession = 1000; // sessões TCP começam em 1001
        // tráfego (soak, ADR-0014): somado pelas tarefas de escrita, lido e zerado por TakeTraffic na thread do jogo
        private long _bytesSent, _linesSnapshot, _linesEvent, _linesOther, _droppedSlow;
        private long _trafficSince = DateTime.UtcNow.Ticks;
        private const string CloseMarker = "\u0000close";

        /// <summary>Conexão sem mandar nada por tanto tempo é derrubada (o cliente manda PING a cada poucos segundos). 0 = nunca.</summary>
        public float IdleTimeoutSeconds = 60f;
        /// <summary>Conexões ao mesmo tempo (todas) e vindas do mesmo IP. 0 = sem limite.</summary>
        public int MaxConnections = 1000, MaxConnectionsPerAddress = 10;
        /// <summary>Linhas esperando para sair numa conexão; passou disso, a conexão é derrubada por estar lenta demais.</summary>
        public int MaxQueuedLines = 4000;
        public const int MaxLineLength = 512;
        /// <summary>Limite em bytes da linha ainda não decodificada (UTF-8 usa até 4 bytes por caractere): passou disso sem '\n',
        /// a conexão cai sem guardar o resto (ADR-0012 Decisão 4).</summary>
        public const int MaxLineBytes = MaxLineLength * 4;
        /// <summary>Handshakes ao mesmo tempo; o próximo espera uma vaga dentro do próprio prazo.</summary>
        public const int MaxHandshakes = 64;
        /// <summary>Prazo para o handshake (TLS) terminar; socket que conecta e não fala é fechado.</summary>
        public float HandshakeTimeoutSeconds = 5f;
        public const int MaxMessagesPerSecond = 60;

        public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;
        public int ConnectionCount => _clients.Count;
        /// <summary>Conexões aceitas que ainda estão no handshake.</summary>
        public int HandshakingCount => Volatile.Read(ref _handshakeCount);
        /// <summary>true = TLS em todas as conexões.</summary>
        public bool Secure => _wrapper.Secure;

        /// <param name="wrapper">TLS do servidor dedicado; null = texto puro (editor, testes).</param>
        /// <param name="bind">Endereço em que escuta; null = todos (servidor dedicado). O editor passa 127.0.0.1.</param>
        public TcpServerHost(GameServer game, int port, IStreamWrapper? wrapper = null, IPAddress? bind = null)
        {
            _game = game;
            _wrapper = wrapper ?? PlainStreamWrapper.Instance;
            _listener = new TcpListener(bind ?? IPAddress.Any, port);
        }

        public void Start()
        {
            _listener.Start();
            _ = AcceptLoop();
        }

        private async Task AcceptLoop()
        {
            while (!_cts.IsCancellationRequested)
            {
                TcpClient tcp;
                try { tcp = await _listener.AcceptTcpClientAsync().ConfigureAwait(false); } catch { if (_cts.IsCancellationRequested) return; continue; }
                try
                {
                    tcp.NoDelay = true;
                    tcp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true);
                    tcp.SendTimeout = 10000;
                }
                catch { }
                string addr = (tcp.Client.RemoteEndPoint as IPEndPoint)?.Address.ToString() ?? "?";
                // por IP conta quem já entrou e quem ainda está no handshake. Acima do limite: com TLS fecha sem resposta (não gasta
                // handshake com quem abusa); em texto puro (editor, loopback) ainda avisa com @BYE, como antes.
                int fromAddr = _clients.Values.Count(c => c.Address == addr) + (_handshaking.TryGetValue(addr, out var hs) ? hs : 0);
                if (MaxConnectionsPerAddress > 0 && fromAddr >= MaxConnectionsPerAddress)
                {
                    if (_wrapper.Secure) { try { tcp.Close(); } catch { } }
                    else _ = Refuse(tcp, tcp.GetStream(), "muitas conexões deste endereço");
                    continue;
                }
                _handshaking.AddOrUpdate(addr, 1, (_, n) => n + 1);
                Interlocked.Increment(ref _handshakeCount);
                _ = Admit(tcp, addr);   // handshake na tarefa da conexão, nunca aqui
            }
        }

        /// <summary>Handshake com prazo e vaga limitada; depois registra a conexão (ou manda "servidor cheio").</summary>
        private async Task Admit(TcpClient tcp, string addr)
        {
            Stream? stream = null;
            bool slot = false;
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_cts.Token);
                timeout.CancelAfter(TimeSpan.FromSeconds(Math.Max(0.1, HandshakeTimeoutSeconds)));
                await _handshakeSlots.WaitAsync(timeout.Token).ConfigureAwait(false);
                slot = true;
                var raw = tcp.GetStream();
                using (timeout.Token.Register(() => { try { tcp.Close(); } catch { } }))   // garante o prazo mesmo se o wrapper ignorar o token
                    stream = await _wrapper.WrapAsync(raw, timeout.Token).ConfigureAwait(false);
            }
            catch { stream = null; }
            finally
            {
                if (slot) _handshakeSlots.Release();
                _handshaking.AddOrUpdate(addr, 0, (_, n) => n - 1);
                if (_handshaking.TryGetValue(addr, out var left) && left <= 0) ((ICollection<KeyValuePair<string, int>>)_handshaking).Remove(new KeyValuePair<string, int>(addr, left));
                Interlocked.Decrement(ref _handshakeCount);
            }
            if (stream == null || _cts.IsCancellationRequested) { try { tcp.Close(); } catch { } return; }
            if (MaxConnections > 0 && _clients.Count >= MaxConnections) { _ = Refuse(tcp, stream, "servidor cheio, tente mais tarde"); return; }
            var client = new Client { Id = Interlocked.Increment(ref _nextSession), Tcp = tcp, Stream = stream, Address = addr, LastSeen = DateTime.UtcNow.Ticks };
            _clients[client.Id] = client;
            _connects.Enqueue(client);
            _ = ReadLoop(client);
            _ = WriteLoop(client);
        }

        private static async Task Refuse(TcpClient tcp, Stream stream, string reason)
        {
            try
            {
                var bytes = new UTF8Encoding(false).GetBytes("@BYE " + reason + "\n");
                await stream.WriteAsync(bytes, 0, bytes.Length).ConfigureAwait(false);
                await stream.FlushAsync().ConfigureAwait(false);
            }
            catch { }
            try { tcp.Close(); } catch { }
        }

        private async Task ReadLoop(Client c)
        {
            int count = 0; var window = DateTime.UtcNow;
            try
            {
                var reader = new LineReader(c.Stream);
                string? line;
                while (!_cts.IsCancellationRequested && (line = await reader.ReadLineAsync().ConfigureAwait(false)) != null)
                {
                    if (reader.TooLong || line.Length > MaxLineLength)
                    {   // proteção contra abuso: deixa o @BYE sair (até 2 s) antes de soltar a conexão
                        Close(c, "mensagem grande demais");
                        await Task.WhenAny(c.WriteDone.Task, Task.Delay(2000)).ConfigureAwait(false);
                        break;
                    }
                    c.LastSeen = DateTime.UtcNow.Ticks;
                    if ((DateTime.UtcNow - window).TotalSeconds >= 1) { window = DateTime.UtcNow; count = 0; }
                    if (++count > MaxMessagesPerSecond) continue; // flood: descarta
                    _inbox.Enqueue((c.Id, line));
                }
            }
            catch { /* conexão caiu */ }
            Drop(c);
        }

        /// <summary>Escreve a fila da conexão no socket, fora da thread do jogo.</summary>
        private async Task WriteLoop(Client c)
        {
            try
            {
                var w = new StreamWriter(c.Stream, new UTF8Encoding(false)) { AutoFlush = false, NewLine = "\n" };
                while (!_cts.IsCancellationRequested)
                {
                    await c.Signal.WaitAsync(_cts.Token).ConfigureAwait(false);
                    bool close = false;
                    while (c.Out.TryDequeue(out var line))
                    {
                        Interlocked.Decrement(ref c.Queued);
                        if (line == CloseMarker) { close = true; break; }
                        await w.WriteLineAsync(line).ConfigureAwait(false);
                        CountSent(c, line);
                    }
                    await w.FlushAsync().ConfigureAwait(false);
                    if (close) break;
                }
            }
            catch { /* conexão caiu ou servidor parando */ }
            try { c.Tcp.Close(); } catch { }   // o ReadLoop percebe e enfileira a desconexão
            c.WriteDone.TrySetResult(true);
        }

        private void Drop(Client c)
        {
            if (_clients.TryRemove(c.Id, out _)) _disconnects.Enqueue(c.Id);
            try { c.Tcp.Close(); } catch { }
            c.Closing = true;
            try { c.Signal.Release(); } catch { }
        }

        /// <summary>Põe uma linha na fila de envio da sessão (não bloqueia).</summary>
        private void Write(int session, string line)
        {
            if (!_clients.TryGetValue(session, out var c) || c.Closing) return;
            if (Interlocked.Increment(ref c.Queued) > MaxQueuedLines)
            {   // o jogador não está conseguindo receber: derruba só ele, sem travar os outros
                Interlocked.Decrement(ref c.Queued);
                Interlocked.Increment(ref _droppedSlow);
                Close(c, "conexão lenta demais");
                return;
            }
            c.Out.Enqueue(line);
        }

        /// <summary>Manda "@BYE motivo" e fecha a conexão depois que tudo o que estava na fila sair.</summary>
        private void Close(Client c, string reason)
        {
            if (c.Closing) return;
            c.Closing = true;
            c.Out.Enqueue("@BYE " + reason);
            Interlocked.Increment(ref c.Queued);
            c.Out.Enqueue(CloseMarker);
            Interlocked.Increment(ref c.Queued);
            try { c.Signal.Release(); } catch { }
        }

        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        private void CountSent(Client c, string line)
        {
            long bytes = Utf8NoBom.GetByteCount(line) + 1;
            Interlocked.Add(ref c.BytesSent, bytes);
            Interlocked.Add(ref _bytesSent, bytes);
            if (line.StartsWith("@S ", StringComparison.Ordinal)) Interlocked.Increment(ref _linesSnapshot);
            else if (line.StartsWith("@EV ", StringComparison.Ordinal)) Interlocked.Increment(ref _linesEvent);
            else Interlocked.Increment(ref _linesOther);
        }

        /// <summary>
        /// Tráfego de saída desde a última chamada (e zera): bytes por segundo no total e por cliente (média e p99), linhas
        /// <c>@S</c>/<c>@EV</c> por segundo e conexões derrubadas por fila. Para o log de status e o soak. Aloca (só para o log).
        /// </summary>
        public TrafficStats TakeTraffic()
        {
            long now = DateTime.UtcNow.Ticks;
            double seconds = Math.Max(0.001, (now - Interlocked.Exchange(ref _trafficSince, now)) / (double)TimeSpan.TicksPerSecond);
            var perClient = new System.Collections.Generic.List<double>();
            foreach (var c in _clients.Values)
            {
                long sent = Interlocked.Read(ref c.BytesSent);
                perClient.Add((sent - c.BytesAtLastReport) / seconds);
                c.BytesAtLastReport = sent;
            }
            perClient.Sort();
            double p99 = perClient.Count == 0 ? 0 : perClient[Math.Min(perClient.Count - 1, (int)Math.Ceiling(0.99 * perClient.Count) - 1)];
            return new TrafficStats(seconds, Interlocked.Exchange(ref _bytesSent, 0) / seconds,
                perClient.Count == 0 ? 0 : perClient.Average(), p99, perClient.Count,
                Interlocked.Exchange(ref _linesSnapshot, 0) / seconds, Interlocked.Exchange(ref _linesEvent, 0) / seconds,
                Interlocked.Exchange(ref _linesOther, 0) / seconds, (int)Interlocked.Exchange(ref _droppedSlow, 0));
        }

        /// <summary>Endereço IP de uma sessão TCP (registro, limites).</summary>
        public string AddressOf(int session) => _clients.TryGetValue(session, out var c) ? c.Address : "";

        /// <summary>Processa mensagens pendentes. Chamar uma vez por frame/tick na thread do jogo.</summary>
        public void Pump(int maxMessages = 2000)
        {
            while (_connects.TryDequeue(out var nc))
            {
                _game.Connect(nc.Id, nc.Address);
                Write(nc.Id, "@EV SYS;Conectado ao servidor Kezor.");
            }
            // respostas adiadas (login que esperou o Realm) saem antes das respostas às linhas novas da mesma sessão
            _game.PumpRealmReplies();
            while (_game.TryTakeAnswered(out var answered)) FlushSession(answered);
            while (maxMessages-- > 0 && _inbox.TryDequeue(out var msg))
            {
                var reply = _game.Handle(msg.session, msg.line);
                if (!ReferenceEquals(reply, GameServer.Deferred)) Write(msg.session, reply);
            }
            while (_disconnects.TryDequeue(out var id)) _game.Disconnect(id);
            DropIdle();
            Flush();
            DropKicked();
        }

        /// <summary>Expulsos, banidos, conta aberta em outro lugar: a mensagem já está na fila; depois dela a conexão fecha.</summary>
        private void DropKicked()
        {
            while (_game.TryTakeKick(out var id, out var reason))
            {
                if (_clients.TryGetValue(id, out var c)) Close(c, reason);
                else _game.Disconnect(id);
            }
        }

        private void FlushSession(int session)
        {
            var lines = _game.DrainOutbox(session);
            if (lines != null) foreach (var l in lines) Write(session, l);
        }

        /// <summary>Passa as mensagens empurradas (snapshots, eventos) de todas as sessões para as filas de envio.</summary>
        public void Flush()
        {
            foreach (var c in _clients.Values)
            {
                var lines = _game.DrainOutbox(c.Id);
                if (lines != null) foreach (var l in lines) Write(c.Id, l);
                if (!c.Out.IsEmpty) { try { c.Signal.Release(); } catch { } }
            }
        }

        /// <summary>Derruba conexões mudas (cabo puxado, jogo travado): o herói é salvo e a conta fica livre para entrar de novo.</summary>
        private void DropIdle()
        {
            if (IdleTimeoutSeconds <= 0) return;
            long limit = DateTime.UtcNow.Ticks - (long)(IdleTimeoutSeconds * TimeSpan.TicksPerSecond);
            foreach (var c in _clients.Values)
                if (!c.Closing && c.LastSeen < limit)
                {
                    Write(c.Id, "@EV SYS;Desconectado por inatividade.");
                    Close(c, "sem resposta do jogo (inatividade)");
                }
        }

        /// <summary>
        /// Lê linhas UTF-8 com limite em bytes: guarda no máximo <see cref="MaxLineBytes"/> da linha atual; passou disso sem
        /// '\n', devolve o que tem com <see cref="TooLong"/> e para (o resto nunca vai para a memória). Aceita "\n" e "\r\n".
        /// </summary>
        internal sealed class LineReader
        {
            private readonly Stream _s;
            private readonly byte[] _buf = new byte[4096];
            private int _pos, _len;
            private readonly byte[] _line = new byte[MaxLineBytes];
            private int _lineLen;
            private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, false);
            public bool TooLong { get; private set; }

            public LineReader(Stream s) { _s = s; }

            public async Task<string?> ReadLineAsync()
            {
                if (TooLong) return null;
                _lineLen = 0;
                while (true)
                {
                    if (_pos >= _len)
                    {
                        _len = await _s.ReadAsync(_buf, 0, _buf.Length).ConfigureAwait(false);
                        _pos = 0;
                        if (_len <= 0) { _len = 0; return null; }   // conexão fechou (linha sem '\n' no fim é descartada)
                    }
                    int nl = Array.IndexOf(_buf, (byte)'\n', _pos, _len - _pos);
                    int end = nl >= 0 ? nl : _len;
                    int take = end - _pos;
                    if (_lineLen + take > MaxLineBytes) { TooLong = true; return ""; }
                    Buffer.BlockCopy(_buf, _pos, _line, _lineLen, take);
                    _lineLen += take;
                    _pos = nl >= 0 ? nl + 1 : _len;
                    if (nl >= 0)
                    {
                        int n = _lineLen > 0 && _line[_lineLen - 1] == (byte)'\r' ? _lineLen - 1 : _lineLen;
                        return Utf8.GetString(_line, 0, n);
                    }
                }
            }
        }

        /// <summary>Avisa todos ("servidor desligando"), espera um instante as filas saírem e fecha tudo.</summary>
        public void Dispose()
        {
            foreach (var c in _clients.Values) Close(c, "servidor desligando");
            var end = DateTime.UtcNow.AddMilliseconds(800);
            while (DateTime.UtcNow < end && _clients.Values.Any(c => c.Queued > 0)) Thread.Sleep(10);
            _cts.Cancel();
            try { _listener.Stop(); } catch { }
            foreach (var c in _clients.Values) { try { c.Tcp.Close(); } catch { } }
            _clients.Clear();
        }
    }
}
