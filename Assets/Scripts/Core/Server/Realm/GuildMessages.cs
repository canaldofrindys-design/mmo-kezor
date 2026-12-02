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

    /// <summary><c>/a</c> (ASAY): o World já conferiu o mute. Vai para os membros de todas as guildas da aliança.</summary>
    public sealed record AllianceChatRequest(int WorldId, int SessionId, string Text) : RealmRequest(WorldId, SessionId);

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
    public sealed record GuildView(string Name, IReadOnlyDictionary<string, GuildRank> Members, int Wins, int Losses, int Draws, long Version, string? Alliance = null) : RealmReply(0, 0)
    {
        public string Leader => Members.FirstOrDefault(kv => kv.Value == GuildRank.Leader).Key ?? "";
        public GuildRank RankOf(string hero) => Members.TryGetValue(hero, out var r) ? r : GuildRank.Member;

        /// <summary>Cópia da guilda agora (os membros vão num dicionário novo que ninguém mais muda).</summary>
        public static GuildView Of(Guild g, long version) =>
            new GuildView(g.Name, new Dictionary<string, GuildRank>(g.Members, StringComparer.OrdinalIgnoreCase), g.Wins, g.Losses, g.Draws, version, g.Alliance);
    }

    /// <summary>A guilda foi dissolvida.</summary>
    public sealed record GuildRemoved(string Name) : RealmReply(0, 0);

    /// <summary>Guerra por abates começou, mudou ou acabou (<c>Active</c> false). O World usa para o abate sem infâmia.</summary>
    public sealed record WarUpdate(string GuildA, string GuildB, int ScoreA, int ScoreB, bool Active) : RealmReply(0, 0);

    // Ranking único no Realm (ADR-0016, Decisão 14). Story: production/epics/guildas-compartilhadas/story-002-ranking-no-realm.md

    /// <summary>Linha do ranking de um herói, como o canal a vê (classe pelo número do enum).</summary>
    public sealed record RankingRow(string Name, int Class, int Level, int Rebirths, long Experience, int Command = 0, int Ascension = 0)
    {
        public static RankingRow Of(Characters.Character c) => new RankingRow(c.Name, (int)c.Class, c.Level, c.Rebirths, c.Experience, c.Stats.Command, c.Ascension.Level);
    }

    /// <summary>A linha do herói mudou (entrou, subiu de nível, renasceu, foi gravado). O Realm guarda a última.</summary>
    public sealed record RankingSubmit(int WorldId, RankingRow Row) : RealmRequest(WorldId, 0);

    /// <summary>Pontos de uma Arena do Crepúsculo com prêmio, para o ranking semanal (event-arena.md §3.8).</summary>
    /// <summary>Realm → todos os Worlds: o campeão da Arena desta semana mudou ("" = nenhum). event-arena.md §3.8.</summary>
    public sealed record ArenaChampionNotice(string Hero) : RealmReply(0, 0);

    public sealed record ArenaPointsSubmit(int WorldId, string Hero, int Class, int Week, int Points) : RealmRequest(WorldId, 0);

    /// <summary>Herói apagado: sai do ranking do Realm.</summary>
    public sealed record RankingRemove(int WorldId, string Hero) : RealmRequest(WorldId, 0);

    /// <summary>
    /// <c>RANKING [tipo]</c>: o Realm responde com <see cref="SessionLines"/> (<c>@RANK ...</c>) e depois <see cref="GuildReply"/>
    /// com a posição do herói. O canal manda antes os <see cref="RankingSubmit"/> de quem está online nele (mesma fila, em ordem).
    /// </summary>
    public sealed record RankingQuery(int WorldId, int SessionId, string Hero, int HeroClass, string Kind, int ArenaWeek = 0) : RealmRequest(WorldId, SessionId);

    // Cofre da guilda (ADR-0016, Decisão 6). Story: production/epics/guildas-compartilhadas/story-004-cofre-da-guilda.md

    public enum GoldKind { Deposit, Withdraw, Insignia, Upgrade }

    /// <summary>
    /// Depósito ou saque. <c>OpId</c> é do canal (único com o <c>WorldId</c>). Depósito: o ouro já saiu do herói e
    /// <c>HeroSnap</c> é a foto dele sem o ouro (<see cref="IGuildGoldStore.SnapshotHero"/>). Saque: sem foto.
    /// </summary>
    public sealed record GuildGoldRequest(int WorldId, int SessionId, long OpId, GoldKind Kind, long Gold, object? HeroSnap, string? Detail = null) : RealmRequest(WorldId, SessionId);

    /// <summary>Saque, passo 2: o ouro entrou no herói; <c>HeroSnap</c> é a foto com o ouro. O Realm grava guilda e herói juntos.</summary>
    public sealed record GuildGoldCommit(int WorldId, long OpId, string Hero, object HeroSnap) : RealmRequest(WorldId, 0);

    /// <summary>Saque desistido pelo canal: a reserva volta ao cofre.</summary>
    public sealed record GuildGoldCancel(int WorldId, long OpId) : RealmRequest(WorldId, 0);

    /// <summary>O canal tratou a resposta final da operação: o Realm pode esquecer a decisão.</summary>
    public sealed record GuildGoldAck(int WorldId, long OpId) : RealmRequest(WorldId, 0);

    /// <summary>
    /// Canal parando (queda ou desligamento) com a operação aberta: as duas fotos do herói, com e sem o efeito. O Realm já decidiu
    /// (a fila é FIFO) e grava a certa; saque reservado sem confirmação volta ao cofre.
    /// </summary>
    public sealed record GoldRescue(int WorldId, long OpId, object IfApplied, object IfNotApplied) : RealmRequest(WorldId, 0);

    public enum GoldOutcome { Done, Refused, Granted }

    /// <summary>Resposta do Realm: feito, recusado (o canal devolve o ouro) ou, no saque, reservado (o canal soma e confirma).</summary>
    public sealed record GoldReply(int WorldId, int SessionId, long OpId, GoldOutcome Outcome, string Text) : RealmReply(WorldId, SessionId);
}
