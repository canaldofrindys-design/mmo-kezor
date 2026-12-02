#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Kezor.Core.Characters;

namespace Kezor.Core.Server.Persistence
{
    /// <summary>
    /// Persistência 007 parte 2 (ADR-0011): o <see cref="GameServer"/> continua falando com os repositórios de sempre, mas tudo passa
    /// pelo <see cref="PersistenceWriter"/>, o único que toca o banco.
    /// <list type="bullet">
    /// <item><b>Gravar</b> (<c>Save</c>, <c>SaveTogether</c>, guilda, ranking, apagar): o snapshot (JSON) é tirado na hora, na thread de
    /// quem chama (dona do herói), e vai num <see cref="SaveBatch"/> com versão crescente por chave. Quem chama não espera o banco.</item>
    /// <item><b>Ler</b> (login, lista, jogar, GM offline): <see cref="PersistenceWriter.LoadNow"/>, que roda na thread do gravador e enxerga o
    /// lote pendente: nunca devolve um save mais velho do que o que está na fila. Quem chama espera, como esperava o banco antes.</item>
    /// </list>
    /// Compartilhado pelos canais do processo (thread-safe: o <see cref="SnapshotFactory"/> fica sob trava).
    /// Story: production/epics/persistencia/story-007-gameserver-usa-o-gravador.md
    /// <example><code>
    /// var writer = new PersistenceWriter(sql, sink, new PersistenceOptions { PendingStore = new PendingFileStore(pasta) });
    /// writer.ImportPending(); writer.Start();
    /// var repo = new WriterRepository(writer);
    /// var game = new GameServer(repo: repo, options: options);
    /// </code></example>
    /// </summary>
    public sealed class WriterRepository : ICharacterRepository, IAccountRepository, IGuildRepository, IRankingRepository, IAtomicSaver, IGuildGoldStore, IRealmStateRepository
    {
        private readonly PersistenceWriter _writer;
        private readonly SnapshotFactory _snaps;
        private readonly object _gate = new object();
        private readonly TimeSpan? _readTimeout;
        private int _nextId = 1_000_000;   // ids de execução dos heróis carregados (o servidor reatribui ao entrar)

        public WriterRepository(PersistenceWriter writer, SnapshotFactory? snapshots = null, TimeSpan? readTimeout = null)
        {
            _writer = writer; _snaps = snapshots ?? new SnapshotFactory(); _readTimeout = readTimeout;
        }

        public PersistenceWriter Writer => _writer;

        private static bool ValidName(string name) => !string.IsNullOrEmpty(name) && name.All(char.IsLetterOrDigit);

        private string? Read(string key)
        {
            var r = _writer.LoadNow(key, _readTimeout);
            if (!r.Ok) throw new InvalidOperationException("o banco não respondeu a leitura de " + key);
            return r.Json;
        }

        private static IDictionary<string, object?>? Parse(string? json) => json == null ? null : MiniJson.Read(json) as IDictionary<string, object?>;

        private void Send(string owner, params SnapshotItem[] items) => _writer.Enqueue(new SaveBatch(owner, items, 0, 0));

        // ------------------------------------------------------------ heróis
        public Character? Load(string name)
        {
            if (!ValidName(name)) return null;
            var o = Parse(Read("char:" + name.ToLowerInvariant()));
            if (o == null) return null;
            int id;
            lock (_gate) id = _nextId++;
            return SaveData.CharacterFromJson(o, id);
        }

        public void Save(Character c)
        {
            CharacterItem item;
            lock (_gate) item = _snaps.Of(c);
            Send(item.Key, item);
        }

        public void Delete(string name)
        {
            if (!ValidName(name)) return;
            var key = "char:" + name.ToLowerInvariant();
            long v;
            lock (_gate) v = _snaps.Next(key);
            Send(key, new DeleteItem(key, v));
        }

        /// <summary>Heróis e contas num lote só (uma transação): baú, troca e loja de jogador não ficam pela metade.</summary>
        public void SaveTogether(IReadOnlyList<Character> characters, IReadOnlyList<Account> accounts)
        {
            var items = new List<SnapshotItem>(characters.Count + accounts.Count);
            lock (_gate)
            {
                foreach (var c in characters) items.Add(_snaps.Of(c));
                foreach (var a in accounts) items.Add(_snaps.Of(a));
            }
            if (items.Count > 0) _writer.Enqueue(new SaveBatch(items[0].Key, items.ToArray(), 0, 0));
        }

        // ------------------------------------------------------------ contas
        Account? IAccountRepository.Load(string name)
        {
            if (!ValidName(name)) return null;
            var o = Parse(Read("acct:" + name.ToLowerInvariant()));
            return o == null ? null : SaveData.AccountFromJson(o);
        }

        public void Save(Account a)
        {
            AccountItem item;
            lock (_gate) item = _snaps.Of(a);
            Send(item.Key, item);
        }

        // ------------------------------------------------------------ guildas
        public IEnumerable<Guild> LoadAllGuilds() =>
            _writer.RunNow(db => db.LoadAllGuilds(), _readTimeout)
                .Select(j => Parse(j)).Where(o => o != null).Select(o => GuildSave.FromJson(o!)).ToList();

        public void SaveGuild(Guild g)
        {
            var key = "guild:" + g.Name.ToLowerInvariant();
            var json = MiniJson.Write(GuildSave.ToJson(g), pretty: false);
            long v;
            lock (_gate) v = _snaps.Next(key);
            Send(key, new GuildItem(new GuildSnapshot(g.Name, json, v)));
        }

        public void DeleteGuild(string name)
        {
            var key = "guild:" + name.ToLowerInvariant();
            long v;
            lock (_gate) v = _snaps.Next(key);
            Send(key, new DeleteItem(key, v));
        }

        // ------------------------------------------------------------ cofre da guilda (ADR-0016, Decisão 6)

        /// <summary>Foto do herói com versão nova (na thread dona do herói).</summary>
        public object SnapshotHero(Character c) { lock (_gate) return _snaps.Of(c); }

        /// <summary>Guilda e herói num lote só: uma transação, nunca um sem o outro.</summary>
        public void SaveGuildAndHero(Guild g, object? hero)
        {
            var key = "guild:" + g.Name.ToLowerInvariant();
            var json = MiniJson.Write(GuildSave.ToJson(g), pretty: false);
            long v;
            lock (_gate) v = _snaps.Next(key);
            var guild = new GuildItem(new GuildSnapshot(g.Name, json, v));
            if (hero is CharacterItem h) Send(key, guild, h);
            else Send(key, guild);
        }

        public void SaveHero(object hero) { if (hero is CharacterItem h) Send(h.Key, h); }

        /// <summary>Guilda, herói e estado do Realm num lote só (melhoria do castelo: ouro do cofre, runas do herói e o nível novo).</summary>
        public void SaveGuildHeroAndRealmState(Guild g, object? hero, string key, string json)
        {
            var gk = "guild:" + g.Name.ToLowerInvariant();
            var sk = key.ToLowerInvariant();
            long gv, sv;
            lock (_gate) { gv = _snaps.Next(gk); sv = _snaps.Next("realm:" + sk); }
            var guild = new GuildItem(new GuildSnapshot(g.Name, MiniJson.Write(GuildSave.ToJson(g), pretty: false), gv));
            var state = new RealmStateItem(sk, json, sv);
            if (hero is CharacterItem h) Send(gk, guild, h, state);
            else Send(gk, guild, state);
        }

        // ------------------------------------------------------------ ranking
        public IEnumerable<RankingEntry> LoadRanking()
        {
            var root = Parse(Read("ranking"));
            if (root != null) return root.A("entries").OfType<IDictionary<string, object?>>().Select(Ranking.FromJson).ToList();
            // sem ranking salvo: o banco monta a partir dos heróis (mesma regra de antes), também na thread do gravador
            return _writer.RunNow(db => db is IRankingRepository r ? r.LoadRanking().ToList() : new List<RankingEntry>(), _readTimeout);
        }

        public void SaveRanking(IEnumerable<RankingEntry> entries)
        {
            var root = new Dictionary<string, object?> { ["v"] = 1, ["entries"] = entries.Select(e => (object?)Ranking.ToJson(e)).ToList() };
            var json = MiniJson.Write(root, pretty: false);
            long v;
            lock (_gate) v = _snaps.Next("ranking");
            Send("ranking", new RankingItem(json, v));
        }

        // ------------------------------------------------------------ estado do Realm (castelo, semana do cerco)
        public string? LoadRealmState(string key) => Read("realm:" + key.ToLowerInvariant());

        public void SaveRealmState(string key, string json)
        {
            var k = key.ToLowerInvariant();
            long v;
            lock (_gate) v = _snaps.Next("realm:" + k);
            Send("realm:" + k, new RealmStateItem(k, json, v));
        }

        /// <summary>Pede uma cópia do banco depois de tudo o que já está na fila (ADR-0011, Decisão 9).</summary>
        public void Backup(string targetFile) => Send("backup", new BackupItem(targetFile));
    }
}
