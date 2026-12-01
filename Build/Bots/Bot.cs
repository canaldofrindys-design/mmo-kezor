#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using Kezor.Core.Net;
using Kezor.Core.Server;

namespace Kezor.Bots
{
    public enum Scenario { Praca, Combate }

    /// <summary>
    /// Um jogador de mentira: conecta (TLS se houver pin), entra com a conta botNNNN (cria na primeira vez), cria o herói se
    /// precisar, entra no mundo e segue o cenário. Só usa comandos públicos do protocolo, como o cliente (ADR-0002).
    /// Respostas chegam na ordem dos pedidos (ADR-0004): cada linha que não começa com '@' responde o pedido mais antigo.
    /// </summary>
    public sealed class Bot : IDisposable
    {
        private enum Stage { Connecting, Hello, Register, Auth, Chars, Create, Play, InWorld, Dead }

        public readonly string Account, Hero;
        private readonly TcpClientConnection _conn;
        private readonly Scenario _scenario;
        private readonly Random _rng;
        private readonly Queue<(string cmd, long sentAt)> _pending = new Queue<(string, long)>();
        private readonly ClientState _state = new ClientState();
        private Stage _stage = Stage.Connecting;
        private double _nextAction, _nextPing;
        private readonly bool _walker;

        public long BytesSnapshot, BytesEvents, BytesOther, Lines;
        public readonly List<double> PingMs = new List<double>();
        public string Failure = "";
        public double EnteredAt = -1;
        public bool InWorld => _stage == Stage.InWorld;
        public bool Failed => _stage == Stage.Dead;
        public long TotalBytes => BytesSnapshot + BytesEvents + BytesOther;
        /// <summary>Ids desconhecidos num <c>~</c>/<c>-</c> do @S (cliente fora de sincronia com o servidor); o esperado é 0.</summary>
        public int UnknownIds => _state.UnknownIds;

        public Bot(int index, string prefix, string host, int port, string[]? pins, Scenario scenario, int seed)
        {
            Account = $"{prefix}{index:D4}";
            Hero = $"{Cap(prefix)}{index:D4}";
            _scenario = scenario;
            _rng = new Random(seed);
            _walker = _rng.NextDouble() < 0.10;   // praça: 10% andam em volta
            _conn = new TcpClientConnection(host, port, pins);
        }

        private static string Cap(string s) => s.Length == 0 ? "B" : char.ToUpperInvariant(s[0]) + s.Substring(1);

        private void Send(string cmd, double now)
        {
            _pending.Enqueue((cmd, Stopwatch.GetTimestamp()));
            _conn.Send(cmd);
        }

        /// <summary>Chamado pela thread dos bots a cada ~10 ms (o PING medido inclui até esse atraso).</summary>
        public void Update(double now)
        {
            if (_stage == Stage.Dead) return;
            if (_stage == Stage.Connecting)
            {
                if (_conn.Connected) { _stage = Stage.Hello; Send("HELLO " + Protocol.GameVersion, now); }
                else if (_conn.Error != "") Fail("não conectou: " + _conn.Error);
                return;
            }
            if (!_conn.Connected) { Fail(_conn.ByeReason != "" ? "@BYE " + _conn.ByeReason : "caiu: " + _conn.Error); return; }

            while (_conn.TryReceive(out var line))
            {
                Lines++;
                int bytes = Encoding.UTF8.GetByteCount(line) + 1;
                if (line.StartsWith("@S ")) BytesSnapshot += bytes;
                else if (line.StartsWith("@EV ")) BytesEvents += bytes;
                else BytesOther += bytes;
                if (line.StartsWith("@")) { _state.Process(line); continue; }
                if (_pending.Count == 0) continue;
                var (cmd, sentAt) = _pending.Dequeue();
                OnReply(cmd, line, sentAt, now);
                if (_stage == Stage.Dead) return;
            }
            if (_stage == Stage.InWorld) Act(now);
        }

        private void OnReply(string cmd, string reply, long sentAt, double now)
        {
            bool ok = reply.StartsWith("OK");
            switch (_stage)
            {
                case Stage.Hello:
                    if (!ok) { Fail(reply); return; }
                    _stage = Stage.Register; Send($"REGISTER {Account} bot{Account}", now); break;
                case Stage.Register:
                    if (ok) { _stage = Stage.Chars; Send("CHARS", now); }
                    else if (reply.Contains("já existe")) { _stage = Stage.Auth; Send($"AUTH {Account} bot{Account}", now); }
                    else Fail("REGISTER: " + reply);
                    break;
                case Stage.Auth:
                    if (!ok) { Fail("AUTH: " + reply); return; }
                    _stage = Stage.Chars; Send("CHARS", now); break;
                case Stage.Chars:
                    if (reply.Contains(Hero)) { _stage = Stage.Play; Send("PLAY " + Hero, now); }
                    else { _stage = Stage.Create; Send($"CREATE {Hero} GUA", now); }
                    break;
                case Stage.Create:
                    if (!ok && !reply.Contains("existe")) { Fail("CREATE: " + reply); return; }
                    _stage = Stage.Play; Send("PLAY " + Hero, now); break;
                case Stage.Play:
                    if (!ok) { Fail("PLAY: " + reply); return; }
                    _stage = Stage.InWorld; EnteredAt = now; _nextAction = now + _rng.NextDouble() * 2; _nextPing = now + 1 + _rng.NextDouble() * 4;
                    break;
                case Stage.InWorld:
                    if (cmd == "PING" && reply == "OK pong")
                        PingMs.Add((Stopwatch.GetTimestamp() - sentAt) * 1000.0 / Stopwatch.Frequency);
                    break;
            }
        }

        private void Act(double now)
        {
            if (now >= _nextPing) { _nextPing = now + 5; Send("PING", now); }
            if (now < _nextAction) return;
            var me = _state.Entities.TryGetValue(_state.MyId, out var e) ? e : null;
            if (me == null) { _nextAction = now + 1; return; }
            if (_scenario == Scenario.Praca)
            {
                _nextAction = now + 3;
                if (!_walker) return;
                float x = me.X + (float)(_rng.NextDouble() * 10 - 5), z = me.Z + (float)(_rng.NextDouble() * 10 - 5);
                Send($"MOVE {Protocol.F(x)} {Protocol.F(z)}", now);
            }
            else
            {
                _nextAction = now + 2;
                var target = _state.Entities.Values.Where(x => x.Kind == EntityKind.Monster && x.Hp > 0)
                    .OrderBy(x => (x.X - me.X) * (x.X - me.X) + (x.Z - me.Z) * (x.Z - me.Z)).FirstOrDefault();
                if (target != null) Send("ATTACK " + target.Id, now);
                else Send($"MOVE {Protocol.F(me.X + (float)(_rng.NextDouble() * 40 - 20))} {Protocol.F(me.Z - 30)}", now);   // sai da vila procurando monstro
            }
        }

        private void Fail(string why) { Failure = why; _stage = Stage.Dead; }

        public void Dispose() => _conn.Dispose();
    }
}
