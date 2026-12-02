#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Kezor.Core.Server.Realm
{
    // Guildas e guerra no Realm (ADR-0016). O Realm é o dono das guildas; os World mandam pedidos e recebem cópias de leitura.
    // Story: production/epics/guildas-compartilhadas/story-001-guildas-no-realm.md

    /// <summary>
    /// O herói da sessão entrou no jogo (<c>Hero</c>) ou saiu dele (<c>Hero</c> null: SELECT, queda, saída). O Realm liga sessão e
    /// herói por aqui (ADR-0016, Decisão 3). <paramref name="LeftGame"/> false = só trocou de canal (o convite de guilda continua).
    /// </summary>
    public sealed record PresenceUpdate(int WorldId, int SessionId, string? Hero, bool LeftGame = true) : RealmRequest(WorldId, SessionId);

    /// <summary>Subcomando de <c>GUILD</c> que não mexe em ouro (INVITE, ACCEPT, LEAVE, KICK, WAR…). O herói sai do registro de sessões.</summary>
    public sealed record GuildCommandRequest(int WorldId, int SessionId, string Op, string? Arg) : RealmRequest(WorldId, SessionId);

    /// <summary>
    /// Fundar, passo 1: o World já conferiu Hadrik, nível e ouro, e pede ao Realm para reservar o nome. Resposta
    /// <see cref="GuildReply"/> com <c>Reserved</c>; aí o World cobra o ouro, grava o herói e manda <see cref="GuildCreateCommit"/>.
    /// </summary>
    public sealed record GuildCreateRequest(int WorldId, int SessionId, string Name) : RealmRequest(WorldId, SessionId);

    /// <summary>Fundar, passo 2: o ouro foi cobrado e o herói gravado; o Realm funda a guilda reservada.</summary>
    public sealed record GuildCreateCommit(int WorldId, int SessionId, string Name, string Hero) : RealmRequest(WorldId, SessionId);

    /// <summary>Fundar desistido (a sessão caiu ou o ouro sumiu enquanto esperava): o nome reservado fica livre.</summary>
    public sealed record GuildCreateCancel(int WorldId, string Name) : RealmRequest(WorldId, 0);

    /// <summary><c>/g</c> (GSAY): o World já conferiu o mute. Vai para os membros em todos os canais.</summary>
    public sealed record GuildChatRequest(int WorldId, int SessionId, string Text) : RealmRequest(WorldId, SessionId);

    /// <summary>Abate de inimigo de guerra fora da área segura. O Realm confere a guerra e soma o ponto (ADR-0016, Decisão 13).</summary>
    public sealed record AddWarPointsRequest(int WorldId, int SessionId, string Victim) : RealmRequest(WorldId, SessionId);

    /// <summary>Herói apagado (DELCHAR): o Realm tira da guilda e do convite. O World já recusou o líder.</summary>
    public sealed record GuildHeroDeleted(int WorldId, string Hero) : RealmRequest(WorldId, 0);

    /// <summary>Resposta a um pedido de guilda: o texto que vai para o cliente. <c>Reserved</c>: nome reservado para fundar.</summary>
    public sealed record GuildReply(int WorldId, int SessionId, string Text, bool Reserved = false, string Name = "") : RealmReply(WorldId, SessionId);

    /// <summary>Linhas prontas para sessões deste World (<c>@GUILD</c>, <c>@EV …</c>), mandadas antes da resposta do mesmo passo.</summary>
    public sealed record SessionLines(int WorldId, int SessionId, IReadOnlyList<string> Lines) : RealmReply(WorldId, SessionId);

    /// <summary>
    /// Cópia de leitura de uma guilda (ADR-0016, Decisão 2): o mesmo objeto vai a todos os World. Sem cofre. Comparar guildas por
    /// <see cref="Name"/> (sem diferença de maiúsculas), nunca pelo record.
    /// </summary>
    public sealed record GuildView(string Name, IReadOnlyDictionary<string, GuildRank> Members, int Wins, int Losses, int Draws, long Version) : RealmReply(0, 0)
    {
        public string Leader => Members.FirstOrDefault(kv => kv.Value == GuildRank.Leader).Key ?? "";
        public GuildRank RankOf(string hero) => Members.TryGetValue(hero, out var r) ? r : GuildRank.Member;

        /// <summary>Cópia da guilda agora (os membros vão num dicionário novo que ninguém mais muda).</summary>
        public static GuildView Of(Guild g, long version) =>
            new GuildView(g.Name, new Dictionary<string, GuildRank>(g.Members, StringComparer.OrdinalIgnoreCase), g.Wins, g.Losses, g.Draws, version);
    }

    /// <summary>A guilda foi dissolvida.</summary>
    public sealed record GuildRemoved(string Name) : RealmReply(0, 0);

    /// <summary>Guerra por abates começou, mudou ou acabou (<c>Active</c> false). O World usa para o abate sem infâmia.</summary>
    public sealed record WarUpdate(string GuildA, string GuildB, int ScoreA, int ScoreB, bool Active) : RealmReply(0, 0);
}
