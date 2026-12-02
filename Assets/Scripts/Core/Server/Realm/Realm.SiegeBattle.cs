#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Kezor.Core.Time;

namespace Kezor.Core.Server.Realm
{
    /// <summary>
    /// O Realm é o dono da batalha fora do tick dela (ADR-0015 Decisões 3–7, 9, 11): às 21:00 trava as listas e manda o
    /// <see cref="SiegeSetup"/> ao World da batalha (id 0); decide quem entra (lista, limite de 100, até 21:10), guarda quem caiu (volta
    /// com <see cref="SiegeEnterKind.Rejoin"/>), recusa login de conta em trânsito e, no fim, manda cada herói de volta ao canal da
    /// conexão: dona nova e aliadas na Fortaleza comum, os outros na Fonte de Brasas.
    /// Story: production/epics/cerco-ao-castelo/story-007-instancia-e-transito.md
    /// </summary>
    public sealed partial class Realm
    {
        /// <summary>Limite de heróis na batalha (25 por aliança, até 4 lados).</summary>
        public const int BattleLimit = 100;

        /// <summary>Liga conexões dos canais ao World da batalha.</summary>
        public SessionRouter Router { get; } = new SessionRouter();

        /// <summary>Ocupação dos canais: quem acha o canal cheio vai ao que tem mais vagas.</summary>
        public ChannelBoard Channels { get; } = new ChannelBoard();

        private bool _battleRunning;
        private DateTimeOffset _battleEnd;
        private string _battleState = "";
        private readonly Dictionary<string, int> _rosterSide = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _inBattle = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _dropped = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _siegeTransit = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Estado da batalha da semana: "" (não houve), Running, Done ou Cancelled (testes e status).</summary>
        public string BattleState => _battleState;
        /// <summary>Heróis dentro da batalha agora.</summary>
        public int HeroesInBattle => _inBattle.Count;
        /// <summary>Conta com herói em trânsito ou na batalha: o login de outra conexão é recusado até ele sair.</summary>
        public bool InSiegeTransit(string account) => _siegeTransit.Contains(account ?? "");

        /// <summary>21:00 (virada para Battle, vista ao vivo): monta os lados e manda o SiegeSetup ao World 0.</summary>
        private void StartBattle()
        {
            if (_guildSvc == null || _siegeCal == null) return;
            if (_announcedWeek != SiegeWeek) TryAnnounce();
            if (_attackers.Count == 0 && _castle.Owner == null) { Console.WriteLine("[Kezor] cerco: sem inscritas e sem dona, não há batalha"); return; }
            var svc = _guildSvc;
            var sides = new List<SiegeSide>();
            Guild? owner = _castle.Owner != null && svc.Guilds.TryGetValue(_castle.Owner, out var og) ? og : null;
            if (owner != null)
            {
                var main = SiegeLists.SideOf(owner);
                var guilds = svc.AllianceOf(owner).Select(g => g.Name).ToList();
                if (guilds.Count == 0) guilds.Add(owner.Name);
                sides.Add(MakeSide(0, main, guilds));
            }
            else sides.Add(new SiegeSide(0, "", new string[0], 0, new string[0], new string[0]));
            int id = 1;
            foreach (var a in _attackers)
            {
                var guilds = new List<string> { a.Guild };
                foreach (var al in a.Allies) if (!guilds.Contains(al, StringComparer.OrdinalIgnoreCase)) guilds.Add(al);
                sides.Add(MakeSide(id++, a.Guild, guilds));
            }
            _rosterSide.Clear(); _inBattle.Clear(); _dropped.Clear(); _siegeTransit.Clear();
            foreach (var s in sides) foreach (var h in s.Roster25) _rosterSide[h] = s.SideId;
            _battleEnd = _siegeCal.NextChange(_siegeSeen);
            _battleRunning = true;
            _battleState = "Running";
            SaveWeek();
            var setup = new SiegeSetup(owner?.Name, sides.ToArray(), StructureLevels.Of(CastleUpdate.Of(_castle)), _battleEnd);
            if (_worlds.TryGetValue(GameServer.SiegeWorldId, out var w0)) w0.Deliver(setup);
            else Console.Error.WriteLine("[Kezor] cerco: sem World da batalha (canal 0) neste servidor");
            Console.WriteLine($"[Kezor] cerco: batalha começou ({string.Join(", ", sides.Where(s => s.MainGuild != "").Select(s => s.MainGuild))})");
        }

        private SiegeSide MakeSide(int id, string main, List<string> guilds)
        {
            var roster = SiegeRoster(main);
            return new SiegeSide(id, main, guilds.ToArray(), id, roster.ToArray(), _lists.Sealers(main, _guildSvc!, roster).ToArray());
        }

        /// <summary>Pedido de entrada (portal) ou de volta (login de quem caiu).</summary>
        private void SiegeEnter(SiegeEnterRequest r)
        {
            bool open = _battleRunning && _clock.UtcNow < _battleEnd;
            string? refuse = null;
            if (!open) refuse = "A batalha do cerco não está acontecendo.";
            else if (!_rosterSide.ContainsKey(r.Hero)) refuse = "Você não está na lista do cerco.";
            else if (_inBattle.Contains(r.Hero)) refuse = "Você já está na batalha.";
            else if (_inBattle.Count >= BattleLimit) refuse = "A batalha está lotada.";
            if (r.Kind == SiegeEnterKind.Rejoin && (refuse != null || !_dropped.Contains(r.Hero)))
            {   // login comum: entra no canal como sempre
                Reply(new HeroTicket(r.WorldId, r.SessionId, r.WorldId, r.SessionId, r.Account, r.HeroJson, SiegeSpawn.Keep, null));
                return;
            }
            if (refuse != null)
            {
                Reply(new HeroTicket(r.WorldId, r.SessionId, r.WorldId, r.SessionId, r.Account, r.HeroJson, SiegeSpawn.PortalArrival, refuse));
                return;
            }
            _inBattle.Add(r.Hero);
            _dropped.Remove(r.Hero);
            _siegeTransit.Add(r.Account);
            if (_worlds.TryGetValue(GameServer.SiegeWorldId, out var w0))
                w0.Deliver(new HeroTicket(GameServer.SiegeWorldId, SessionRouter.GuestId(r.WorldId, r.SessionId), r.WorldId, r.SessionId, r.Account, r.HeroJson, SiegeSpawn.SideRespawn, null));
        }

        /// <summary>Herói saiu da batalha: queda (pode voltar até 21:10) ou fim (volta ao canal da conexão).</summary>
        private void SiegeLeave(SiegeLeaveRequest r)
        {
            _inBattle.Remove(r.Hero);
            _siegeTransit.Remove(r.Account);
            if (r.Reason == SiegeLeaveReason.Disconnect)
            {
                if (_battleRunning) _dropped.Add(r.Hero);
                return;
            }
            var spawn = SiegeSpawn.EmberFont;
            if (_castle.Owner != null && _guildSvc != null && _guildSvc.GuildOf(r.Hero) is Guild g && _guildSvc.Guilds.TryGetValue(_castle.Owner, out var og)
                && string.Equals(SiegeLists.SideOf(g), SiegeLists.SideOf(og), StringComparison.OrdinalIgnoreCase))
                spawn = SiegeSpawn.FortressCommon;
            if (_worlds.TryGetValue(r.OriginWorld, out var w))
                w.Deliver(new HeroTicket(r.OriginWorld, r.OriginSession, r.OriginWorld, r.OriginSession, r.Account, r.HeroJson, spawn, "A batalha do cerco acabou."));
        }

        /// <summary>Fim da batalha no Realm: a semana fica Done (o castelo já foi gravado em <see cref="SiegeResultIn"/>).</summary>
        private void BattleFinished()
        {
            _battleRunning = false;
            _dropped.Clear();
            _battleState = "Done";
            SaveWeek();
        }

        /// <summary>Ligou com a batalha da semana Running: o servidor caiu no meio; a batalha é cancelada e a dona antiga fica (Decisão 11).</summary>
        private void CancelInterruptedBattle()
        {
            if (_battleState != "Running") return;
            _battleState = "Cancelled";
            Console.WriteLine($"[Kezor] cerco: a batalha de {SiegeWeek} foi interrompida por um reinício e está cancelada; a dona continua {_castle.Owner ?? "nenhuma"}");
            SaveWeek();
        }
    }
}
