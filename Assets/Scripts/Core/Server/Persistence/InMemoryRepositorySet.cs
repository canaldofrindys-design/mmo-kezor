#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Kezor.Core.Server.Persistence
{
    /// <summary>
    /// Repositório em memória com transação de verdade (o lote inteiro ou nada). Para testes e para o servidor do editor
    /// sem disco. <see cref="FailOnItem"/> faz a próxima unidade de trabalho falhar no N-ésimo item (1 = primeiro).
    /// </summary>
    public sealed class InMemoryRepositorySet : IRepositorySet
    {
        private readonly Dictionary<string, string> _rows = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, CharacterIndex> _charIndex = new Dictionary<string, CharacterIndex>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Gancho de teste: falha no N-ésimo item da próxima unidade de trabalho (0 = não falha).</summary>
        public int FailOnItem;
        /// <summary>Gancho de teste: a falha é passageira (o gravador repete) em vez de permanente.</summary>
        public bool FailTransient;
        /// <summary>Gancho de teste: o banco está fora do ar (toda unidade falha com erro passageiro).</summary>
        public bool Offline;
        /// <summary>Quantos commits deram certo.</summary>
        public int Commits { get; private set; }

        public IUnitOfWork Begin() => new Uow(this);

        public string? LoadCharacter(string name) => Get("char:" + name);
        public string? LoadAccount(string name) => Get("acct:" + name);
        public string? LoadRanking() => Get("ranking");
        public string? LoadRealmState(string key) => Get("realm:" + key);
        public IReadOnlyList<string> LoadAllGuilds() => _rows.Where(kv => kv.Key.StartsWith("guild:")).Select(kv => kv.Value).ToList();
        public IReadOnlyList<CharacterIndex> LoadCharacterList(string account) =>
            _charIndex.Values.Where(i => string.Equals(i.Account, account, StringComparison.OrdinalIgnoreCase)).OrderBy(i => i.Name).ToList();
        public void Backup(string targetFile) { }

        private string? Get(string key)
        {
            if (Offline) throw new TransientPersistenceException("banco fora do ar");
            return _rows.TryGetValue(key, out var v) ? v : null;
        }

        private sealed class Uow : IUnitOfWork
        {
            private readonly InMemoryRepositorySet _db;
            private readonly List<Action> _ops = new List<Action>();
            private readonly HashSet<string> _inserted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            private int _n;
            private bool _done;

            public Uow(InMemoryRepositorySet db) { _db = db; }

            private void Step()
            {
                _n++;
                if (_db.Offline) throw new TransientPersistenceException("banco fora do ar");
                if (_db.FailOnItem > 0 && _n == _db.FailOnItem)
                {
                    _db.FailOnItem = 0;
                    if (_db.FailTransient) throw new TransientPersistenceException($"falha de teste no item {_n}");
                    throw new InvalidOperationException($"falha de teste no item {_n}");
                }
            }

            private void Put(string key, string json, CharacterIndex? idx = null)
            {
                Step();
                _ops.Add(() =>
                {
                    _db._rows[key] = json;
                    if (idx != null) _db._charIndex[idx.Name] = idx;
                });
            }

            private void Create(string key, string json, CharacterIndex? idx = null)
            {
                Step();
                if (_db._rows.ContainsKey(key) || !_inserted.Add(key)) throw new InvalidOperationException("nome em uso");
                _ops.Add(() =>
                {
                    _db._rows[key] = json;
                    if (idx != null) _db._charIndex[idx.Name] = idx;
                });
            }

            public void Upsert(AccountItem a) => Put(a.Key, a.Snap.Json);
            public void Upsert(CharacterItem c) => Put(c.Key, c.Snap.Json, c.Index);
            public void Insert(CharacterItem c) => Create(c.Key, c.Snap.Json, c.Index);
            public void Insert(AccountItem a) => Create(a.Key, a.Snap.Json);
            public void Upsert(GuildItem g) => Put(g.Key, g.Snap.Json);
            public void Upsert(RankingItem r) => Put(r.Key, r.Json);
            public void Upsert(RealmStateItem s) => Put(s.Key, s.Json);

            public void Delete(DeleteItem d)
            {
                Step();
                _ops.Add(() =>
                {
                    _db._rows.Remove(d.DeleteKey);
                    if (d.DeleteKey.StartsWith("char:")) _db._charIndex.Remove(d.DeleteKey.Substring(5));
                });
            }

            public void Commit()
            {
                if (_done) throw new InvalidOperationException("unidade de trabalho já fechada");
                foreach (var op in _ops) op();
                _done = true;
                _db.Commits++;
            }

            public void Dispose() { _ops.Clear(); _done = true; }   // sem Commit: nada foi aplicado
        }
    }
}
