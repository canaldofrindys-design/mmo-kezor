#nullable enable
using System.Collections.Generic;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Ocupação de cada canal do Realm, para mandar quem acha o canal cheio ao canal com mais vagas (maps-and-events.md §3.4,
    /// castle-siege.md §3.2). Cada canal escreve a sua linha da própria thread (uma vez por segundo); qualquer canal lê.
    /// Thread-safe (como o <see cref="SessionRouter"/>, fica fora do namespace do Realm: o World pode guardar a referência, ADR-0010): um lock curto, poucas chamadas por segundo.
    /// <example><code>
    /// board.Report(1, online: 480, max: 500);
    /// board.Report(2, online: 120, max: 500);
    /// int melhor = board.MostRoom(except: 1);   // 2
    /// </code></example>
    /// </summary>
    public sealed class ChannelBoard
    {
        private readonly object _lock = new object();
        private readonly SortedDictionary<int, (int online, int max)> _load = new SortedDictionary<int, (int, int)>();

        /// <summary>O canal <paramref name="worldId"/> tem <paramref name="online"/> vagas ocupadas de <paramref name="max"/>.</summary>
        public void Report(int worldId, int online, int max)
        {
            lock (_lock) _load[worldId] = (online, max);
        }

        /// <summary>Vagas livres do canal (0 se cheio; -1 se o canal nunca escreveu).</summary>
        public int FreeSlots(int worldId)
        {
            lock (_lock) return _load.TryGetValue(worldId, out var l) ? System.Math.Max(0, l.max - l.online) : -1;
        }

        /// <summary>
        /// Canal com mais vagas livres, fora <paramref name="except"/> e o World da batalha (0). Empate: o de menor número.
        /// -1 quando nenhum outro canal tem vaga.
        /// </summary>
        public int MostRoom(int except)
        {
            lock (_lock)
            {
                int best = -1, bestFree = 0;
                foreach (var kv in _load)
                {
                    if (kv.Key == except || kv.Key == GameServer.SiegeWorldId) continue;
                    int free = kv.Value.max - kv.Value.online;
                    if (free > bestFree) { best = kv.Key; bestFree = free; }
                }
                return best;
            }
        }
    }
}
