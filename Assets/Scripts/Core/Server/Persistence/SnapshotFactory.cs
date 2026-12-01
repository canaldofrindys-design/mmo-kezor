#nullable enable
using System;
using System.Collections.Generic;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.Time;

namespace Kezor.Core.Server.Persistence
{
    /// <summary>
    /// Passo 1 do plano da Persistência 007 parte 2 (<c>production/epics/persistencia/plano-story-007-parte-2.md</c>): transforma o
    /// herói e a conta em snapshots imutáveis (JSON + colunas de busca) com uma versão que só cresce por chave. O JSON é tirado na
    /// hora da chamada: mudar o herói depois não muda o snapshot. O <see cref="PersistenceWriter"/> pula versão igual ou menor que a
    /// gravada, então um snapshot velho nunca sobrescreve um novo (ADR-0011).
    /// <para>Uma por World (thread do jogo); não é thread-safe.</para>
    /// <example><code>
    /// var snaps = new SnapshotFactory();
    /// var batch = snaps.Batch(conta.Name, new[] { heroi }, new[] { conta }, replyChannel: 1, replySession: s.Id);
    /// writer.Enqueue(batch);
    /// </code></example>
    /// </summary>
    public sealed class SnapshotFactory
    {
        private readonly Dictionary<string, long> _version = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        private readonly Func<long> _start;

        /// <param name="start">
        /// Primeira versão de cada chave. O padrão (ticks do relógio UTC do servidor, <see cref="SystemClock"/>, ADR-0013) faz um servidor reiniciado começar acima do que gravou antes,
        /// sem ler o banco.
        /// </param>
        public SnapshotFactory(Func<long>? start = null) { var clock = new SystemClock(); _start = start ?? (() => clock.UtcNow.UtcTicks); }

        /// <summary>Próxima versão da chave (<c>"char:ana"</c>, <c>"acct:alex"</c>…): sempre maior que a anterior.</summary>
        public long Next(string key)
        {
            long v = _version.TryGetValue(key, out var last) ? Math.Max(last + 1, _start()) : _start();
            _version[key] = v;
            return v;
        }

        public CharacterItem Of(Character c)
        {
            var json = MiniJson.Write(SaveData.CharacterToJson(c, includeVault: c.AccountName == ""), pretty: false);
            var snap = new CharacterSnapshot(c.Name, json, Next("char:" + c.Name.ToLowerInvariant()));
            return new CharacterItem(snap, new CharacterIndex(c.Name, c.AccountName, (int)c.Class, c.Level, c.Rebirths, Appearance.Encode(c)));
        }

        public AccountItem Of(Account a)
        {
            var json = MiniJson.Write(SaveData.AccountToJson(a), pretty: false);
            var snap = new AccountSnapshot(a.Name, json, Next("acct:" + a.Name.ToLowerInvariant()));
            DateTimeOffset? ban = a.BannedUntil.HasValue ? new DateTimeOffset(DateTime.SpecifyKind(a.BannedUntil.Value, DateTimeKind.Utc)) : (DateTimeOffset?)null;
            return new AccountItem(snap, new AccountIndex(a.PasswordHash, new DateTimeOffset(DateTime.SpecifyKind(a.Created, DateTimeKind.Utc)), ban));
        }

        /// <summary>Um lote (uma transação) com os heróis e as contas dados, na ordem: heróis primeiro.</summary>
        public SaveBatch Batch(string owner, IEnumerable<Character> characters, IEnumerable<Account> accounts, int replyChannel, int replySession)
        {
            var items = new List<SnapshotItem>();
            foreach (var c in characters) items.Add(Of(c));
            foreach (var a in accounts) items.Add(Of(a));
            return new SaveBatch(owner, items.ToArray(), replyChannel, replySession);
        }
    }
}
