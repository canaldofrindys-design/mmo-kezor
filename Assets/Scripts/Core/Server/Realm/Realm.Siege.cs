#nullable enable
using System;
using Kezor.Core.Time;

namespace Kezor.Core.Server.Realm
{
    /// <summary>
    /// O Realm como dono do castelo e do relógio do cerco (ADR-0015 Decisões 4, 9 e 11; ADR-0013 Decisão 4). Guarda o
    /// <see cref="CastleState"/> em <c>realm:cerco</c> e acompanha a fase com <c>PhaseAt(max(último, agora))</c>: o relógio que volta
    /// não desfaz uma fase. As mudanças vão a todos os World como <see cref="SiegePhaseChanged"/> e <see cref="CastleUpdate"/>.
    /// Story: production/epics/cerco-ao-castelo/story-001-estado-do-castelo-e-fases.md
    /// </summary>
    public sealed partial class Realm
    {
        private SiegeCalendar? _siegeCal;
        private IRealmStateRepository? _realmState;
        private CastleState _castle = new CastleState();
        private SiegePhase _siegePhase;
        private DateTimeOffset _siegeSeen;

        /// <summary>Estado do castelo (testes e status; só a thread do Realm muda).</summary>
        public CastleState Castle => _castle;

        /// <summary>Fase atual do cerco pelo relógio do Realm.</summary>
        public SiegePhase SiegePhase => _siegePhase;

        /// <summary>
        /// Um World ligou (<c>GameServer.AttachRealm</c>, na montagem): o primeiro traz o calendário e o repositório, e o Realm carrega
        /// o castelo. Cada World recebe a fase e o castelo antes de abrir a porta.
        /// </summary>
        public void AttachSiege(IWorld world, SiegeCalendar calendar, IRealmStateRepository? repo)
        {
            if (_siegeCal == null)
            {
                _siegeCal = calendar;
                _realmState = repo;
                if (repo == null) Console.Error.WriteLine("[Kezor] cerco: sem banco para o castelo, o estado fica em memória (some no reinício)");
                else
                {
                    try { var json = repo.LoadRealmState(CastleState.Key); if (json != null && MiniJson.Read(json) is System.Collections.Generic.IDictionary<string, object?> o) _castle = CastleState.FromJson(o); }
                    catch (Exception e) { Console.Error.WriteLine("[Kezor] cerco: " + e.Message); }
                }
                _siegeSeen = _clock.UtcNow;
                _siegePhase = calendar.PhaseAt(_siegeSeen);
                FixCastleOwner();
                FlushGuild();
            }
            world.Deliver(PhaseMessage());
            world.Deliver(CastleUpdate.Of(_castle));
        }

        private SiegePhaseChanged PhaseMessage() =>
            new SiegePhaseChanged(_siegePhase, _siegeCal!.LocksActive(_siegeSeen), _siegeCal.NextChange(_siegeSeen));

        /// <summary>Confere a fase (o laço do Realm chama pelo <see cref="AdvanceGuildTime"/>).</summary>
        private void AdvanceSiege()
        {
            if (_siegeCal == null) return;
            var now = _clock.UtcNow;
            if (now > _siegeSeen) _siegeSeen = now;
            var p = _siegeCal.PhaseAt(_siegeSeen);
            if (p == _siegePhase) return;
            _siegePhase = p;
            var msg = PhaseMessage();
            foreach (var w in _worlds.Values) w.Deliver(msg);
        }

        /// <summary>
        /// Dona que não existe mais perde o castelo (guilda dissolvida ou banco gravado pela metade numa queda entre o lote da
        /// guilda e o do castelo). Os níveis ficam com o castelo; sem dona, sem imposto.
        /// </summary>
        private void FixCastleOwner()
        {
            if (_castle.Owner == null || _guildSvc == null || _guildSvc.Guilds.ContainsKey(_castle.Owner)) return;
            CastleLost();
        }

        /// <summary>Guilda dissolvida (evento do <see cref="GuildService"/>): se era a dona, o castelo fica sem dona.</summary>
        private void CastleGuildRemoved(string guild)
        {
            if (_castle.Owner != null && string.Equals(_castle.Owner, guild, StringComparison.OrdinalIgnoreCase)) CastleLost();
        }

        private void CastleLost()
        {
            _castle.Owner = null;
            _castle.TaxPercent = 0;
            CastleChanged();
        }

        /// <summary>Grava o castelo e põe a cópia na saída do passo (o <see cref="FlushGuild"/> entrega a todos os World).</summary>
        private void CastleChanged()
        {
            try { _realmState?.SaveRealmState(CastleState.Key, MiniJson.Write(_castle.ToJson(), pretty: false)); }
            catch (Exception e) { Console.Error.WriteLine("[Kezor] cerco: falha ao gravar o castelo: " + e.Message); }
            _guildCopies.Add(CastleUpdate.Of(_castle));   // sai com as cópias do passo, depois da GuildRemoved (FlushGuild)
        }
    }
}
