#nullable enable
using System;
using System.Collections.Generic;
using Kezor.Core.Characters;
using Kezor.Core.Server.Realm;
using Kezor.Core.Time;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Cerco do lado do canal (ADR-0015): a fase da semana e o castelo chegam do Realm por cópia (<see cref="SiegePhaseChanged"/>,
    /// <see cref="CastleUpdate"/>). Sem Realm (testes, "Servidor deste PC" antigo), o canal lê o próprio calendário e o castelo do banco.
    /// Story: production/epics/cerco-ao-castelo/story-001-estado-do-castelo-e-fases.md
    /// </summary>
    public sealed partial class GameServer
    {
        private SiegePhaseChanged? _siegeCopy;
        private CastleUpdate? _castleCopy;

        /// <summary>Fase do cerco que este canal enxerga.</summary>
        public SiegePhase SiegePhaseNow => _siegeCopy?.Phase ?? _schedule.Siege.PhaseAt(_opt.Clock.UtcNow);

        /// <summary>Travas de guilda da semana do cerco ativas (castle-siege.md §3.1).</summary>
        public bool SiegeLocksActive => _siegeCopy?.LocksActive ?? _schedule.Siege.LocksActive(_opt.Clock.UtcNow);

        /// <summary>Castelo que este canal enxerga (cópia do Realm, ou o do banco sem Realm).</summary>
        public CastleUpdate Castle => _castleCopy ??= LocalCastle();

        private CastleUpdate LocalCastle()
        {
            try
            {
                var json = (_repo as IRealmStateRepository)?.LoadRealmState(CastleState.Key);
                if (json != null && MiniJson.Read(json) is IDictionary<string, object?> o) return CastleUpdate.Of(CastleState.FromJson(o));
            }
            catch (Exception e) { LogLine("cerco: " + e.Message); }
            return CastleUpdate.Of(new CastleState());
        }

        /// <summary>SIEGE INFO: fase, dona e a próxima fase no horário de Brasília. Os outros subcomandos vêm nas próximas stories.</summary>
        private string SiegeCmd(Session s, Character c, string[] p)
        {
            var sub = p.Length > 1 ? p[1].ToUpperInvariant() : "INFO";
            switch (sub)
            {
                case "INFO": return SiegeInfo();
                default: return "ERR use SIEGE INFO";
            }
        }

        private string SiegeInfo()
        {
            var cal = _schedule.Siege;
            var now = _opt.Clock.UtcNow;
            var next = _siegeCopy?.NextChangeUtc ?? cal.NextChange(now);
            var castle = Castle;
            string owner = castle.Owner == null ? "sem dona" : $"dona {castle.Owner} (imposto {castle.TaxPercent}%)";
            return $"OK cerco: fase {SiegeCalendar.PhaseName(SiegePhaseNow)} · {owner} · próxima fase: {SiegeCalendar.PhaseName(cal.PhaseAt(next))} {SiegeText.When(cal.Zone, next)}";
        }
    }
}
