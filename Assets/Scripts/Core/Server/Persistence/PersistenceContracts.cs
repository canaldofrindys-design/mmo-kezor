#nullable enable
using System;
using System.Collections.Generic;

namespace Kezor.Core.Server.Persistence
{
    // Contratos do ADR-0011 (seção Key Interfaces). Story: production/epics/persistencia/story-001-contratos-e-memoria.md

    /// <summary>Unidade de trabalho: junta as gravações de um lote. Sem <see cref="Commit"/>, o <c>Dispose</c> desfaz.</summary>
    public interface IUnitOfWork : IDisposable
    {
        void Upsert(AccountItem a);
        void Upsert(CharacterItem c);
        /// <summary>Criar personagem: falha se o nome existe (sem UPSERT).</summary>
        void Insert(CharacterItem c);
        /// <summary>Criar conta: falha se o nome existe.</summary>
        void Insert(AccountItem a);
        void Upsert(GuildItem g);
        void Upsert(RankingItem r);
        void Upsert(RealmStateItem s);
        void Delete(DeleteItem d);
        void Commit();
    }

    public interface IUnitOfWorkFactory { IUnitOfWork Begin(); }

    /// <summary>Um por banco (SqlRepository no host, JsonFileRepository, InMemory). Só JSON e colunas: o objeto e o Id de runtime são do World.</summary>
    public interface IRepositorySet : IUnitOfWorkFactory
    {
        string? LoadCharacter(string name);
        IReadOnlyList<CharacterIndex> LoadCharacterList(string account);
        string? LoadAccount(string name);
        IReadOnlyList<string> LoadAllGuilds();
        string? LoadRanking();
        string? LoadRealmState(string key);
        void Backup(string targetFile);
    }

    public sealed record CharacterSnapshot(string Name, string Json, long Version);
    public sealed record AccountSnapshot(string Name, string Json, long Version);
    public sealed record GuildSnapshot(string Name, string Json, long Version);

    /// <summary>Item de um lote. Key: "char:nome", "acct:nome", "guild:nome", "ranking", "realm:chave" (nome em minúsculas).</summary>
    public abstract record SnapshotItem(string Key, long Version);
    public sealed record CharacterItem(CharacterSnapshot Snap, CharacterIndex Index) : SnapshotItem("char:" + Snap.Name.ToLowerInvariant(), Snap.Version);
    public sealed record AccountItem(AccountSnapshot Snap, AccountIndex Index) : SnapshotItem("acct:" + Snap.Name.ToLowerInvariant(), Snap.Version);
    public sealed record GuildItem(GuildSnapshot Snap) : SnapshotItem("guild:" + Snap.Name.ToLowerInvariant(), Snap.Version);
    public sealed record RankingItem(string Json, long Version) : SnapshotItem("ranking", Version);
    public sealed record RealmStateItem(string StateKey, string Json, long Version) : SnapshotItem("realm:" + StateKey, Version);
    public sealed record DeleteItem(string DeleteKey, long Version) : SnapshotItem(DeleteKey, Version);
    public sealed record BackupItem(string TargetFile) : SnapshotItem("backup", 0);

    /// <summary>Colunas de busca do personagem (tela de seleção sem abrir o JSON).</summary>
    public sealed record CharacterIndex(string Name, string Account, int Class, int Level, int Resets, string Appearance);
    public sealed record AccountIndex(string PasswordHash, DateTimeOffset Created, DateTimeOffset? BannedUntil);

    /// <summary>Lote que vai numa transação. <c>Items</c> é uma cópia do produtor. <c>ReplyChannel</c> 0 = Realm.</summary>
    public sealed record SaveBatch(string Owner, SnapshotItem[] Items, int ReplyChannel, int ReplySession);
    public sealed record SaveResult(string Owner, int ReplySession, bool Ok, string? Error);
    /// <summary>"char:nome", "acct:nome", "charlist:conta"…</summary>
    public sealed record LoadRequest(string Key, int ReplyChannel, int ReplySession);
    public sealed record LoadResult(string Key, int ReplySession, bool Ok, string? Json, IReadOnlyList<CharacterIndex>? List);

    public interface IPersistenceWriter
    {
        /// <summary>Thread-safe.</summary>
        void Enqueue(SaveBatch batch);
        /// <summary>Thread-safe; a resposta vai por mensagem ao canal <c>ReplyChannel</c>.</summary>
        void RequestLoad(LoadRequest request);
        /// <summary>Idempotente; false = sobrou lote.</summary>
        bool DrainAndStop(TimeSpan timeout);
        int Pending { get; }
    }

    /// <summary>Para onde o gravador manda as respostas (o host liga ao World do canal ou ao Realm).</summary>
    public interface IPersistenceReplySink
    {
        void Deliver(int channel, SaveResult result);
        void Deliver(int channel, LoadResult result);
    }

    /// <summary>Erro passageiro (conexão caiu, banco ocupado): o gravador repete o lote. Qualquer outra exceção é permanente.</summary>
    public sealed class TransientPersistenceException : Exception
    {
        public TransientPersistenceException(string message) : base(message) { }
    }
}
