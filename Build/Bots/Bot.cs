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
    public enum Scenario { Praca, Combate, Bau, Troca, Loja }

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
        private string? _retryCmd;      // REGISTER/AUTH recusado com "servidor ocupado": manda de novo em _retryAt
        private double _retryAt;
        private readonly bool _leader;        // troca: o bot ímpar pede, o par aceita
        private readonly string _partner = "";
        private bool _offered;
        private double _tradeOpenedAt = -1, _nextInvite;

        /// <summary>Trocas que este bot viu concluídas ("OK troca concluída").</summary>
        public int TradesDone;
        /// <summary>Compras na loja de jogador que este bot fez ("OK comprou").</summary>
        public int ShopBuys;
        private bool _wasSeller;

        /// <summary>Vezes que o servidor respondeu "ocupado" (limite do worker de senha, ADR-0012) e o bot tentou de novo.</summary>
        public int BusyRetries;
        /// <summary>Tentativas depois de "ocupado" antes de desistir.</summary>
        public const int MaxBusyRetries = 20;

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
            _leader = index % 2 == 1;
            _partner = $"{Cap(prefix)}{(_leader ? index + 1 : index - 1):D4}";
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
            if (_retryCmd != null && now >= _retryAt) { var c = _retryCmd; _retryCmd = null; Send(c, now); }
            if (_stage == Stage.InWorld) Act(now);
        }

        /// <summary>
        /// "ERR servidor ocupado": o servidor limita os hashes de senha em andamento (por IP e no total, ADR-0012). Um cliente
        /// de verdade espera e tenta de novo; o bot faz o mesmo, com espera aleatória de 0,5 a 2,5 s.
        /// </summary>
        private bool RetryIfBusy(string cmd, string reply, double now)
        {
            if (!reply.Contains("ocupado") || BusyRetries >= MaxBusyRetries) return false;
            BusyRetries++;
            _retryCmd = cmd;
            _retryAt = now + 0.5 + _rng.NextDouble() * 2;
            return true;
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
                    else if (!RetryIfBusy(cmd, reply, now)) Fail("REGISTER: " + reply);
                    break;
                case Stage.Auth:
                    if (!ok) { if (!RetryIfBusy(cmd, reply, now)) Fail("AUTH: " + reply); return; }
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
                    if (reply == "OK troca concluída") TradesDone++;
                    if (cmd.StartsWith("SHOP BUY") && reply.StartsWith("OK comprou")) ShopBuys++;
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
            else if (_scenario == Scenario.Bau) ActVault(now, me);
            else if (_scenario == Scenario.Troca) ActTrade(now, me);
            else if (_scenario == Scenario.Loja) ActShop(now, me);
            else
            {
                _nextAction = now + 2;
                var target = _state.Entities.Values.Where(x => x.Kind == EntityKind.Monster && x.Hp > 0)
                    .OrderBy(x => (x.X - me.X) * (x.X - me.X) + (x.Z - me.Z) * (x.Z - me.Z)).FirstOrDefault();
                if (target != null) Send("ATTACK " + target.Id, now);
                else Send($"MOVE {Protocol.F(me.X + (float)(_rng.NextDouble() * 40 - 20))} {Protocol.F(me.Z - 30)}", now);   // sai da vila procurando monstro
            }
        }

        /// <summary>
        /// Baú (conferência de conservação, Persistência 009): vai até a guardiã e fica guardando e tirando ouro e poções.
        /// Nada é criado nem destruído; só muda de lugar entre a mochila e o baú da conta.
        /// </summary>
        private void ActVault(double now, EntityState me)
        {
            _nextAction = now + 0.5 + _rng.NextDouble() * 0.5;
            var npc = VaultNpc;
            float vx = npc.X - 1.5f, vz = npc.Z;
            if ((me.X - vx) * (me.X - vx) + (me.Z - vz) * (me.Z - vz) > 4f) { Send($"MOVE {Protocol.F(vx)} {Protocol.F(vz)}", now); _nextAction = now + 1.5; return; }
            if (!_state.VaultOpen) { Send("VAULT", now); return; }
            int pick = _rng.Next(4);
            if (pick == 0 && _state.Me.Gold > 0) Send($"VGOLDIN {1 + _rng.Next((int)Math.Min(1000, _state.Me.Gold))}", now);
            else if (pick == 1 && _state.VaultGold > 0) Send($"VGOLDOUT {1 + _rng.Next((int)Math.Min(1000, _state.VaultGold))}", now);
            else if (pick == 2)
            {
                int slot = Array.FindIndex(_state.Inventory, it => it != null && it.Quantity > 1);
                if (slot >= 0) Send($"VPUT {slot} 1", now);
            }
            else
            {
                int slot = Array.FindIndex(_state.Vault, it => it != null);
                if (slot >= 0) Send($"VTAKE {slot} 1", now);
            }
        }

        /// <summary>
        /// Troca (conferência de conservação, Persistência 009): os bots andam em pares (1 com 2, 3 com 4...). O ímpar pede, o
        /// par vai até ele e aceita; cada um oferece um pouco de ouro e uma pilha da mochila, trava e confirma. Ouro e itens só
        /// mudam de dono. Troca parada há mais de 15 s é cancelada.
        /// </summary>
        private void ActTrade(double now, EntityState me)
        {
            _nextAction = now + 0.4 + _rng.NextDouble() * 0.4;
            if (!_state.TradeOpen)
            {
                _offered = false; _tradeOpenedAt = -1;
                if (!_leader && _state.TradeInviteFrom == _partner) { Send("TRADE ACCEPT", now); return; }
                var other = _state.Entities.Values.FirstOrDefault(x => x.Name == _partner);
                if (other == null) return;
                float d2 = (other.X - me.X) * (other.X - me.X) + (other.Z - me.Z) * (other.Z - me.Z);
                if (!_leader && d2 > 4f) { Send($"MOVE {Protocol.F(other.X + 1f)} {Protocol.F(other.Z)}", now); _nextAction = now + 1; return; }
                if (_leader && d2 <= 9f && now >= _nextInvite) { _nextInvite = now + 3; Send("TRADE " + _partner, now); }
                return;
            }
            if (_tradeOpenedAt < 0) _tradeOpenedAt = now;
            if (now - _tradeOpenedAt > 15) { Send("TRADE CANCEL", now); return; }
            if (!_offered)
            {
                _offered = true;
                if (_state.Me.Gold > 0) Send($"TRADE GOLD {1 + _rng.Next((int)Math.Min(500, _state.Me.Gold))}", now);
                int slot = Array.FindIndex(_state.Inventory, it => it != null && it.Quantity > 1);
                if (slot >= 0 && _rng.Next(2) == 0) Send($"TRADE ADD {slot}", now);
                return;
            }
            if (!_state.MyTradeLocked) Send("TRADE LOCK", now);
            else if (_state.TheirTradeLocked && !_state.MyTradeConfirmed) Send("TRADE CONFIRM", now);
        }

        /// <summary>
        /// Loja de jogador (conferência de conservação, Persistência 009): em pares, um vende e o outro compra, trocando de papel a
        /// cada 60 s. O vendedor anuncia um item da mochila por 10 a 100 de ouro e abre a loja; o comprador chega perto, olha a vitrine
        /// e compra o primeiro anúncio pelo preço mostrado. Ouro e itens só mudam de dono.
        /// </summary>
        private void ActShop(double now, EntityState me)
        {
            _nextAction = now + 0.5 + _rng.NextDouble() * 0.5;
            bool seller = ((_leader ? 1 : 0) + (int)(now / 60)) % 2 == 1;
            if (_wasSeller && !seller) { _wasSeller = false; Send("SHOP CLOSE", now); return; }
            if (seller)
            {
                _wasSeller = true;
                int slot = Array.FindIndex(_state.Inventory, it => it != null && it.Def.IsPotion);
                if (slot < 0) slot = Array.FindIndex(_state.Inventory, it => it != null);
                if (slot >= 0 && _rng.Next(3) == 0) Send($"SHOP ADD {slot} {10 + _rng.Next(91)}", now);
                Send("SHOP OPEN bots", now);
                return;
            }
            var other = _state.Entities.Values.FirstOrDefault(x => x.Name == _partner);
            if (other == null) return;
            float d2 = (other.X - me.X) * (other.X - me.X) + (other.Z - me.Z) * (other.Z - me.Z);
            if (d2 > 4f) { Send($"MOVE {Protocol.F(other.X + 1f)} {Protocol.F(other.Z)}", now); _nextAction = now + 1; return; }
            if (_state.ShopOwner == _partner && _state.ShopIsOpen && _state.ShopListings.Count > 0 && _rng.Next(2) == 0)
            {
                var (slot, price, _) = _state.ShopListings[0];
                Send($"SHOP BUY {_partner} {slot} {price}", now);
            }
            else Send("SHOP VIEW " + _partner, now);
        }

        private static readonly Kezor.Core.World.NpcDefinition VaultNpc = Kezor.Core.World.MapDefinition.Brasalume().Npcs.First(n => n.Role == "vault");

        private void Fail(string why) { Failure = why; _stage = Stage.Dead; }

        public void Dispose() => _conn.Dispose();
    }
}
