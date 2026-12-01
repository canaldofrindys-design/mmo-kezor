#nullable enable
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.IO;
using System.Linq;
using Kezor.Core.Server.Persistence;
using Microsoft.Data.Sqlite;
using MySqlConnector;

namespace Kezor.Server.Data
{
    /// <summary>
    /// O <see cref="SqlRepository"/> como <see cref="IRepositorySet"/> do ADR-0011: cada lote numa conexão com uma transação
    /// (<c>BeginTransaction</c> passada a cada comando), criar é <c>INSERT</c> puro (nome repetido falha), o resto é UPSERT.
    /// Erro de banco ocupado vira <see cref="TransientPersistenceException"/> (o gravador repete). E a versão do esquema:
    /// tabela <c>schema_version</c> (sem linha = 1); a 2 cria <c>realm_state</c> e a coluna <c>characters.appearance</c>.
    /// Story: production/epics/persistencia/story-005-sql-com-transacao.md
    /// </summary>
    public sealed partial class SqlRepository : IRepositorySet
    {
        public const int CurrentSchemaVersion = 2;

        /// <summary>Versão do esquema gravada no banco (sem linha = 1).</summary>
        public int SchemaVersion
        {
            get
            {
                using var c = Connect();
                var rows = Query(c, "SELECT version FROM schema_version");
                return rows.Count == 0 ? 1 : Convert.ToInt32(rows[0][0]);
            }
        }

        private void MigrateSchema()
        {
            using var c = Connect();
            string tail = Provider == Kind.MySql ? " ENGINE=InnoDB DEFAULT CHARSET=utf8mb4" : "";
            Exec(c, $"CREATE TABLE IF NOT EXISTS schema_version (version INT NOT NULL){tail}");
            var rows = Query(c, "SELECT version FROM schema_version");
            int v = rows.Count == 0 ? 1 : Convert.ToInt32(rows[0][0]);
            if (v < 2)
            {
                Exec(c, $@"CREATE TABLE IF NOT EXISTS realm_state (
                    state_key VARCHAR(64) NOT NULL PRIMARY KEY,
                    data {Text} NOT NULL){tail}");
                if (!HasColumn(c, "characters", "appearance"))
                    Exec(c, "ALTER TABLE characters ADD COLUMN appearance VARCHAR(200) NOT NULL DEFAULT ''");
                if (rows.Count == 0) Exec(c, "INSERT INTO schema_version (version) VALUES (2)");
                else Exec(c, "UPDATE schema_version SET version = 2");
            }
        }

        private bool HasColumn(DbConnection c, string table, string column) => Provider == Kind.Sqlite
            ? Query(c, $"PRAGMA table_info({table})").Any(r => string.Equals(Convert.ToString(r[1]), column, StringComparison.OrdinalIgnoreCase))
            : Query(c, "SELECT 1 FROM information_schema.columns WHERE table_schema = DATABASE() AND table_name = @t AND column_name = @c", ("@t", table), ("@c", column)).Count > 0;

        /// <summary>Banco ocupado ou conexão caída: passageiro (o gravador repete). Resto: permanente.</summary>
        internal static Exception Classify(Exception e)
        {
            if (e is TransientPersistenceException) return e;
            if (e is SqliteException se && (se.SqliteErrorCode == 5 || se.SqliteErrorCode == 6))   // SQLITE_BUSY, SQLITE_LOCKED
                return new TransientPersistenceException("SQLite ocupado: " + se.Message);
            if (e is MySqlException me && (me.Number == 1205 || me.Number == 1213 || me.ErrorCode == MySqlErrorCode.UnableToConnectToHost))
                return new TransientPersistenceException("MySQL: " + me.Message);
            return e;
        }

        private T Read<T>(Func<DbConnection, T> f)
        {
            try { using var c = Connect(); return f(c); }
            catch (Exception e) { var x = Classify(e); if (ReferenceEquals(x, e)) throw; throw x; }
        }

        private static string? FirstText(List<object?[]> rows) => rows.Count == 0 ? null : (string?)rows[0][0];

        public IUnitOfWork Begin()
        {
            try { return new SqlUow(this); }
            catch (Exception e) { var x = Classify(e); if (ReferenceEquals(x, e)) throw; throw x; }
        }

        public string? LoadCharacter(string name) => Read(c => FirstText(Query(c, "SELECT data FROM characters WHERE name = @n", ("@n", Key(name)))));
        public string? LoadAccount(string name) => Read(c => FirstText(Query(c, "SELECT data FROM accounts WHERE name = @n", ("@n", Key(name)))));
        IReadOnlyList<string> IRepositorySet.LoadAllGuilds() => Read(c => Query(c, "SELECT data FROM guilds ORDER BY name").Select(r => (string)r[0]!).ToList());
        string? IRepositorySet.LoadRanking() => Read(c => FirstText(Query(c, "SELECT data FROM ranking WHERE id = 1")));
        public string? LoadRealmState(string key) => Read(c => FirstText(Query(c, "SELECT data FROM realm_state WHERE state_key = @k", ("@k", key))));

        /// <summary>Só das colunas, sem abrir o JSON (ADR-0011).</summary>
        public IReadOnlyList<CharacterIndex> LoadCharacterList(string account) => Read(c =>
            (IReadOnlyList<CharacterIndex>)Query(c, "SELECT name, account, class, level, rebirths, appearance FROM characters WHERE account = @a ORDER BY name", ("@a", Key(account)))
                .Select(r => new CharacterIndex((string)r[0]!, (string)r[1]!, Convert.ToInt32(r[2]), Convert.ToInt32(r[3]), Convert.ToInt32(r[4]), (string?)r[5] ?? ""))
                .ToList());

        /// <summary>SQLite: <c>VACUUM INTO</c> no arquivo pedido; MySQL: não faz nada (mysqldump).</summary>
        void IRepositorySet.Backup(string targetFile)
        {
            if (Provider != Kind.Sqlite) return;
            var dir = Path.GetDirectoryName(Path.GetFullPath(targetFile));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            if (File.Exists(targetFile)) File.Delete(targetFile);
            Read(c => Exec(c, "VACUUM INTO @f", ("@f", targetFile)));
        }

        private sealed class SqlUow : IUnitOfWork
        {
            private readonly SqlRepository _repo;
            private readonly DbConnection _c;
            private readonly DbTransaction _tx;
            private bool _done;

            public SqlUow(SqlRepository repo)
            {
                _repo = repo;
                _c = repo.Connect();
                try { _tx = _c.BeginTransaction(); }
                catch { _c.Dispose(); throw; }
            }

            private void Run(string sql, params (string, object?)[] ps)
            {
                if (_done) throw new InvalidOperationException("unidade de trabalho já fechada");
                try
                {
                    using var cmd = _c.CreateCommand();
                    cmd.Transaction = _tx;
                    cmd.CommandText = sql;
                    foreach (var (n, v) in ps) { var p = cmd.CreateParameter(); p.ParameterName = n; p.Value = v ?? DBNull.Value; cmd.Parameters.Add(p); }
                    cmd.ExecuteNonQuery();
                }
                catch (Exception e) { var x = Classify(e); if (ReferenceEquals(x, e)) throw; throw x; }
            }

            private static string Stamp(DateTimeOffset d) => d.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss");

            private void Character(CharacterItem ch, bool create)
            {
                var cols = new[] { "account", "class", "level", "rebirths", "appearance", "updated", "data" };
                var sql = create
                    ? "INSERT INTO characters (name, account, class, level, rebirths, appearance, updated, data) VALUES (@name, @account, @class, @level, @rebirths, @appearance, @updated, @data)"
                    : _repo.Upsert("characters", "name", cols);
                Run(sql, ("@name", Key(ch.Index.Name)), ("@account", Key(ch.Index.Account)), ("@class", ch.Index.Class), ("@level", ch.Index.Level),
                    ("@rebirths", ch.Index.Resets), ("@appearance", ch.Index.Appearance ?? ""), ("@updated", Now()), ("@data", ch.Snap.Json));
            }

            private void Account(AccountItem a, bool create)
            {
                var cols = new[] { "password_hash", "created", "banned_until", "data" };
                var sql = create
                    ? "INSERT INTO accounts (name, password_hash, created, banned_until, data) VALUES (@name, @password_hash, @created, @banned_until, @data)"
                    : _repo.Upsert("accounts", "name", cols);
                Run(sql, ("@name", Key(a.Snap.Name)), ("@password_hash", a.Index.PasswordHash), ("@created", Stamp(a.Index.Created)),
                    ("@banned_until", a.Index.BannedUntil.HasValue ? Stamp(a.Index.BannedUntil.Value) : null), ("@data", a.Snap.Json));
            }

            public void Upsert(CharacterItem c) => Character(c, false);
            public void Insert(CharacterItem c) => Character(c, true);
            public void Upsert(AccountItem a) => Account(a, false);
            public void Insert(AccountItem a) => Account(a, true);
            public void Upsert(GuildItem g) => Run(_repo.Upsert("guilds", "name", "data"), ("@name", g.Snap.Name.ToLowerInvariant()), ("@data", g.Snap.Json));
            public void Upsert(RankingItem r) => Run(_repo.Upsert("ranking", "id", "data"), ("@id", 1), ("@data", r.Json));
            public void Upsert(RealmStateItem s) => Run(_repo.Upsert("realm_state", "state_key", "data"), ("@state_key", s.StateKey), ("@data", s.Json));

            public void Delete(DeleteItem d)
            {
                int colon = d.DeleteKey.IndexOf(':');
                string kind = colon < 0 ? d.DeleteKey : d.DeleteKey.Substring(0, colon), name = colon < 0 ? "" : d.DeleteKey.Substring(colon + 1);
                switch (kind)
                {
                    case "char": Run("DELETE FROM characters WHERE name = @n", ("@n", Key(name))); break;
                    case "acct": Run("DELETE FROM accounts WHERE name = @n", ("@n", Key(name))); break;
                    case "guild": Run("DELETE FROM guilds WHERE name = @n", ("@n", name.ToLowerInvariant())); break;
                    case "realm": Run("DELETE FROM realm_state WHERE state_key = @n", ("@n", name)); break;
                    default: throw new ArgumentException("chave desconhecida: " + d.DeleteKey);
                }
            }

            public void Commit()
            {
                if (_done) throw new InvalidOperationException("unidade de trabalho já fechada");
                try { _tx.Commit(); }
                catch (Exception e) { var x = Classify(e); if (ReferenceEquals(x, e)) throw; throw x; }
                finally { _done = true; }
            }

            public void Dispose()
            {
                _done = true;
                _tx.Dispose();   // sem Commit: desfaz
                _c.Dispose();
            }
        }
    }
}
