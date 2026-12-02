#nullable enable
using System;
using System.Collections.Generic;
using Kezor.Core.Time;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Vaga guardada no canal de origem durante o cerco (maps-and-events.md §3.4; castle-siege.md, critério de aceite):
    /// quem está na batalha continua ocupando a vaga do canal de onde saiu, e quem caiu da batalha tem a vaga guardada até
    /// 21:15 (fim da fase <c>Aftermath</c>). Depois disso, quem acha o canal cheio é mandado ao canal com mais vagas.
    /// </summary>
    public sealed partial class GameServer
    {
        /// <summary>Contas com vaga guardada aqui (caíram da batalha); valem enquanto a fase for Battle ou Aftermath.</summary>
        private readonly HashSet<string> _heldSlots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private ChannelBoard? _board;
        private double _nextBoardReport;

        /// <summary>Vagas ocupadas: heróis no mundo, conexões que estão na batalha (ou a caminho) e vagas guardadas.</summary>
        public int OccupiedSlots
        {
            get
            {
                int n = 0;
                foreach (var s in _sessions.Values)
                    if (s.Character != null || (s.OriginWorld < 0 && (s.RoutedTo >= 0 || s.InTransit))) n++;
                return n + _heldSlots.Count;
            }
        }

        /// <summary>A conta tem vaga guardada neste canal (testes e status).</summary>
        public bool HasHeldSlot(string account) => _heldSlots.Contains(account ?? "");

        private static bool HoldsSlots(SiegePhase p) => p == SiegePhase.Battle || p == SiegePhase.Aftermath;

        /// <summary>Recusa do PLAY por canal cheio, ou null. Quem tem vaga guardada entra sempre.</summary>
        private string? ChannelFullFor(string account)
        {
            if (_heldSlots.Contains(account)) return null;
            if (OccupiedSlots < _opt.MaxPlayers) return null;
            int best = _board?.MostRoom(WorldId) ?? -1;
            return best > 0 ? $"ERR canal lotado: o Canal {best} tem mais vagas" : "ERR servidor lotado, tente outro canal";
        }

        /// <summary>Entrou no jogo: a vaga guardada vira a vaga dele.</summary>
        private void SlotTaken(string account) => _heldSlots.Remove(account);

        /// <summary>A conexão de quem estava na batalha caiu: a vaga fica guardada até 21:15.</summary>
        private void HoldSlotIfSiege(Session s)
        {
            if (s.Account != null && HoldsSlots(SiegePhaseNow)) _heldSlots.Add(s.Account.Name);
        }

        /// <summary>Uma vez por segundo: solta as vagas guardadas depois das 21:15 e conta a ocupação no quadro do Realm.</summary>
        private void TickChannelSlots()
        {
            if (_time < _nextBoardReport) return;
            _nextBoardReport = _time + 1.0;
            if (_heldSlots.Count > 0 && !HoldsSlots(SiegePhaseNow)) _heldSlots.Clear();
            _board?.Report(WorldId, OccupiedSlots, _opt.MaxPlayers);
        }
    }
}
