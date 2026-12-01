using System.Collections.Generic;
using System.Linq;
using Kezor.Core.Characters;
using Kezor.Core.Server;

namespace Kezor.Server.Data
{
    /// <summary>
    /// Repositório compartilhado por vários canais no mesmo processo (realm-e-canais story 005): uma chamada de cada vez.
    /// Os canais rodam em threads próprias e o JSON/SQLite não foram feitos para gravações simultâneas. Provisório até o
    /// épico Persistência pôr todas as gravações na thread do <c>PersistenceWriter</c> (story 007).
    /// </summary>
    public sealed class SynchronizedRepository : ICharacterRepository, IAccountRepository, IGuildRepository, IRankingRepository, IAtomicSaver
    {
        private readonly ICharacterRepository _inner;
        private readonly object _gate = new object();

        public SynchronizedRepository(ICharacterRepository inner) { _inner = inner; }

        public ICharacterRepository Inner => _inner;

        public Character? Load(string name) { lock (_gate) return _inner.Load(name); }
        public void Save(Character c) { lock (_gate) _inner.Save(c); }
        public void Delete(string name) { lock (_gate) _inner.Delete(name); }

        public void SaveTogether(IReadOnlyList<Character> characters, IReadOnlyList<Account> accounts)
        {
            lock (_gate)
            {
                if (_inner is IAtomicSaver atomic) { atomic.SaveTogether(characters, accounts); return; }
                foreach (var c in characters) _inner.Save(c);
                if (_inner is IAccountRepository ar) foreach (var a in accounts) ar.Save(a);
            }
        }

        Account? IAccountRepository.Load(string name) { lock (_gate) return (_inner as IAccountRepository)?.Load(name); }
        public void Save(Account account) { lock (_gate) (_inner as IAccountRepository)?.Save(account); }

        public IEnumerable<Guild> LoadAllGuilds() { lock (_gate) return (_inner as IGuildRepository)?.LoadAllGuilds().ToList() ?? new List<Guild>(); }
        public void SaveGuild(Guild g) { lock (_gate) (_inner as IGuildRepository)?.SaveGuild(g); }
        public void DeleteGuild(string name) { lock (_gate) (_inner as IGuildRepository)?.DeleteGuild(name); }

        public IEnumerable<RankingEntry> LoadRanking() { lock (_gate) return (_inner as IRankingRepository)?.LoadRanking().ToList() ?? new List<RankingEntry>(); }
        public void SaveRanking(IEnumerable<RankingEntry> entries) { lock (_gate) (_inner as IRankingRepository)?.SaveRanking(entries.ToList()); }
    }
}
