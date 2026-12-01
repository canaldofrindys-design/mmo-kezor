#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Kezor.Core.Characters;
using Kezor.Core.Items;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Soma tudo o que tem valor no banco: ouro dos heróis, ouro dos baús e cada item (por tipo e nível, contando a pilha) nas
    /// mochilas, no corpo e nos baús. É a conferência de conservação da Persistência 009 (matar o servidor no meio de trocas e
    /// baús e ver se nada some nem duplica) e serve para o operador conferir o banco antes e depois de uma manutenção.
    ///
    /// Uso: <c>var t = EconomyAudit.Of(contas, nome => repo.Load(nome)); Console.WriteLine(t.Describe());</c>
    /// Dois bancos com o mesmo <see cref="Totals.Fingerprint"/> têm exatamente as mesmas somas.
    /// </summary>
    public static class EconomyAudit
    {
        /// <summary>Somas de um banco.</summary>
        public sealed class Totals
        {
            public int Accounts, Characters;
            public long HeroGold, VaultGold;
            /// <summary>Quantidade por item: chave "id+nível".</summary>
            public readonly SortedDictionary<string, long> Items = new SortedDictionary<string, long>(StringComparer.Ordinal);
            /// <summary>Heróis listados numa conta que não existem no banco.</summary>
            public readonly List<string> Missing = new List<string>();

            public long TotalGold => HeroGold + VaultGold;
            public long TotalItems { get { long n = 0; foreach (var v in Items.Values) n += v; return n; } }

            /// <summary>Resumo das somas (SHA-256 das linhas, 16 dígitos): igual = mesmas somas.</summary>
            public string Fingerprint
            {
                get
                {
                    var sb = new StringBuilder();
                    sb.Append("gold=").Append(TotalGold).Append('\n');
                    foreach (var kv in Items) sb.Append(kv.Key).Append('=').Append(kv.Value).Append('\n');
                    using var sha = SHA256.Create();
                    var h = sha.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()));
                    return BitConverter.ToString(h, 0, 8).Replace("-", "").ToLowerInvariant();
                }
            }

            public string Describe() =>
                $"{Accounts} conta(s), {Characters} herói(s) · ouro: {TotalGold} (heróis {HeroGold}, baús {VaultGold}) · " +
                $"itens: {TotalItems} em {Items.Count} tipo(s)/nível(is) · resumo {Fingerprint}" +
                (Missing.Count > 0 ? $" · {Missing.Count} herói(s) listado(s) sem save: {string.Join(", ", Missing.Take(10))}" : "");
        }

        /// <summary>Soma as contas e os heróis de cada uma (carregados por <paramref name="loadCharacter"/>).</summary>
        public static Totals Of(IEnumerable<Account> accounts, Func<string, Character?> loadCharacter)
        {
            var t = new Totals();
            foreach (var a in accounts)
            {
                t.Accounts++;
                t.VaultGold += a.Vault.Gold;
                AddAll(t, a.Vault.Items);
                foreach (var name in a.Characters)
                {
                    var c = loadCharacter(name);
                    if (c == null) { t.Missing.Add(name); continue; }
                    t.Characters++;
                    t.HeroGold += c.Gold;
                    AddAll(t, c.Inventory);
                    foreach (var it in c.Equipment.Values) Add(t, it);
                }
            }
            return t;
        }

        private static void AddAll(Totals t, Inventory inv) { foreach (var (_, it) in inv.Items()) Add(t, it); }

        private static void Add(Totals t, Item it)
        {
            var key = it.Def.Id + "+" + it.Level;
            t.Items.TryGetValue(key, out var n);
            t.Items[key] = n + Math.Max(1, it.Quantity);
        }
    }
}
