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

    /// <summary>SIEGE TAX n (o canal já conferiu o Capitão). Resposta: <see cref="GuildReply"/>; a taxa nova chega a todos em <see cref="CastleUpdate"/>.</summary>
    public sealed record SiegeTaxRequest(int WorldId, int SessionId, int Rate) : RealmRequest(WorldId, SessionId);

    /// <summary>
    /// Imposto cobrado num canal (soma de um tick). Sempre aceito (ADR-0016 Decisão 6): sem dona, dona sumida ou na batalha, o ouro
    /// vira dreno no log e nunca volta.
    /// </summary>
    public sealed record TaxCreditRequest(int WorldId, long Gold) : RealmRequest(WorldId, 0);
    /// <summary>Níveis de melhoria (0–3) com que as estruturas da batalha são montadas (ADR-0015 Key Interfaces).</summary>
    public sealed record StructureLevels(int GateHp, int GateDefense, int StatueHp, int StatueDefense)
    {
        public static StructureLevels Of(CastleUpdate c) => new StructureLevels(c.GateHp, c.GateDefense, c.StatueHp, c.StatueDefense);
    }

    /// <summary>
    /// Um lado da batalha (ADR-0015 Key Interfaces): 0 = defensor (a dona e as aliadas; vazio no primeiro cerco), 1–3 = cada aliança
    /// atacante na ordem da classificação. <paramref name="Color"/> = índice da cor do lado (0 azul, 1 vermelha, 2 âmbar, 3 violeta).
    /// </summary>
    public sealed record SiegeSide(int SideId, string MainGuild, string[] Guilds, int Color, string[] Roster25, string[] Sealers);

    /// <summary>Às 21:00 o Realm manda ao World da batalha: dona, lados com listas e seladores, níveis das estruturas e o fim.</summary>
    public sealed record SiegeSetup(string? OwnerGuild, SiegeSide[] Sides, StructureLevels Levels, DateTimeOffset BattleEndUtc) : RealmReply(0, 0);

    /// <summary>Resultado da batalha (World da batalha → Realm): a guilda com o selo (ou a dona antiga) e o registro.</summary>
    public sealed record SiegeResult(int WorldId, string? Owner, string? SealedBy, string Log) : RealmRequest(WorldId, 0);
}
