#nullable enable
using System.Collections.Generic;
using Kezor.Core.Characters;
using Kezor.Core.Server.Realm;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Guerra de guildas do lado do canal (ADR-0016, Decisão 13). Declarar, aceitar e o placar são do dono das guildas
    /// (<see cref="GuildService"/>, no Realm ou local). O canal sabe quem é inimigo de guerra pela cópia (<see cref="WarUpdate"/>):
    /// o abate entre inimigos fora da vila não dá infâmia e vira um pedido de ponto, que o dono confere antes de somar.
    /// </summary>
    public sealed partial class GameServer
    {
        public const float WarInviteSeconds = GuildService.WarInviteSeconds;

        /// <summary>Guerras ativas que este canal enxerga.</summary>
        public IReadOnlyList<WarUpdate> Wars => _guildDir.Wars;

        /// <summary>Guerra ativa de uma guilda, pela cópia deste canal.</summary>
        public WarUpdate? WarOf(string guild)
        {
            foreach (var w in _guildDir.Wars)
                if (string.Equals(w.GuildA, guild, System.StringComparison.OrdinalIgnoreCase) || string.Equals(w.GuildB, guild, System.StringComparison.OrdinalIgnoreCase)) return w;
            return null;
        }

        /// <summary>Abate entre heróis: se as guildas estão em guerra, conta o ponto (sem infâmia). true = era guerra.</summary>
        private bool CountWarKill(Character killer, Character victim)
        {
            if (_guildDir.WarBetween(killer.Name, victim.Name) == null) return false;
            if (_localGuilds != null) _localGuilds.WarKill(killer.Name, victim.Name);
            else if (_realm != null && SessionOf(killer.Id) is Session ks) _realm.Post(new AddWarPointsRequest(WorldId, ks.Id, victim.Name));
            return true;
        }

        /// <summary>Tempo de jogo das guerras locais (sem Realm, o canal conta; com Realm, o Realm conta no laço dele).</summary>
        private void TickWars(float dt) { _localGuilds?.Tick(dt); TickSiegeLocal(); }
    }
}
