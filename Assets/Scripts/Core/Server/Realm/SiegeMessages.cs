#nullable enable
using System;
using Kezor.Core.Time;

namespace Kezor.Core.Server.Realm
{
    /// <summary>
    /// Fase da semana do cerco mudou (ADR-0013 Decisão 4). O Realm manda a todos os World quando muda, ao ligar e quando um World
    /// se registra. <paramref name="LocksActive"/> = travas de guilda da semana (castle-siege.md §3.1).
    /// </summary>
    public sealed record SiegePhaseChanged(SiegePhase Phase, bool LocksActive, DateTimeOffset NextChangeUtc) : RealmReply(0, 0);

    /// <summary>Cópia do estado do castelo para os World (dona, imposto e níveis; castle-siege.md §3.3 e §3.7).</summary>
    public sealed record CastleUpdate(string? Owner, int TaxPercent, int GateHp, int GateDefense, int StatueHp, int StatueDefense) : RealmReply(0, 0)
    {
        public static CastleUpdate Of(CastleState c) => new CastleUpdate(c.Owner, c.TaxPercent, c.GateHp, c.GateDefense, c.StatueHp, c.StatueDefense);
    }

    /// <summary>SIEGE REGISTER (o canal já conferiu o Capitão; o nível do líder vai junto). Resposta: <see cref="GuildReply"/>.</summary>
    public sealed record SiegeRegisterRequest(int WorldId, int SessionId, int HeroLevel) : RealmRequest(WorldId, SessionId);

    /// <summary>Atacantes anunciados da semana (cópia para os canais; vazio = sem anúncio ainda ou sem inscritas).</summary>
    /// <paramref name="Locked"/>: guildas travadas na semana (dona, aliadas e alianças atacantes; ADR-0016 Decisão 12).
    public sealed record SiegeAttackersUpdate(string Week, SiegeAttacker[] Attackers, string[]? Locked = null) : RealmReply(0, 0);

    /// <summary>SIEGE LIST / SIEGE SEALER (Op = SHOW, ADD, REMOVE ou SEALER). Resposta: <see cref="GuildReply"/>.</summary>
    public sealed record SiegeListRequest(int WorldId, int SessionId, string Op, string? Hero) : RealmRequest(WorldId, SessionId);
}
