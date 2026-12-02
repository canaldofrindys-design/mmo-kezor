#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Kezor.Core.Items
{
    /// <summary>
    /// Preço em runas de um anúncio da loja pessoal (social-economy.md §3.6, decidido por Alex Lima em 2026-11-29): como no MU, as
    /// joias que fazem papel de moeda (aqui Aurora, Eclipse, Vital e Cristal do Vórtice) entram no preço junto do ouro.
    /// </summary>
    /// <example><code>
    /// RunePrice.TryParse("2 aurora 1 eclipse", out var p, out var err);   // ou "AURORA:2,ECLIPSE:1"
    /// p.ToProtocol();   // "AURORA:2,ECLIPSE:1" (ordem fixa, o servidor compara este texto)
    /// p.Describe();     // "2 Runa da Aurora + 1 Runa do Eclipse"
    /// </code></example>
    public sealed class RunePrice
    {
        /// <summary>Runas aceitas, na ordem do protocolo, com o código de cada uma.</summary>
        public static readonly (string Code, ItemDefinition Def)[] Accepted =
        {
            ("AURORA", ItemDatabase.RuneOfDawn), ("ECLIPSE", ItemDatabase.RuneOfEclipse),
            ("VITAL", ItemDatabase.VitalRune), ("VORTICE", ItemDatabase.VortexCrystal),
        };
        /// <summary>Máximo de cada runa num anúncio (cabe numa mochila com folga).</summary>
        public const int MaxPerKind = 50;

        private readonly int[] _counts = new int[Accepted.Length];

        public static readonly RunePrice None = new RunePrice();

        /// <summary>Quantas runas do tipo <paramref name="index"/> (posição em <see cref="Accepted"/>).</summary>
        public int Count(int index) => _counts[index];
        public bool IsEmpty { get { foreach (var n in _counts) if (n > 0) return false; return true; } }
        public int Total { get { int t = 0; foreach (var n in _counts) t += n; return t; } }

        /// <summary>Lê "2 aurora 1 eclipse", "aurora:2,eclipse:1" ou "1000:2" (id do item). Vazio = sem runas.</summary>
        public static bool TryParse(string? text, out RunePrice price, out string error)
        {
            price = new RunePrice(); error = "";
            if (string.IsNullOrWhiteSpace(text)) return true;
            var tokens = new List<string>();
            foreach (var raw in text!.Split(new[] { ' ', ',', '+', ';' }, StringSplitOptions.RemoveEmptyEntries)) tokens.Add(raw);
            for (int i = 0; i < tokens.Count; i++)
            {
                string t = tokens[i];
                int colon = t.IndexOf(':');
                int idx, qty;
                if (colon > 0)
                {
                    idx = IndexOf(t.Substring(0, colon));
                    if (!int.TryParse(t.Substring(colon + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out qty)) { error = $"quantidade inválida em \"{t}\""; return false; }
                }
                else if (int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out qty) && i + 1 < tokens.Count) idx = IndexOf(tokens[++i]);
                else { error = $"use \"2 aurora 1 eclipse\" (não entendi \"{t}\")"; return false; }
                if (idx < 0) { error = "runas aceitas: aurora, eclipse, vital, vórtice"; return false; }
                if (qty <= 0 || price._counts[idx] + qty > MaxPerKind) { error = $"de 1 a {MaxPerKind} de cada runa"; return false; }
                price._counts[idx] += qty;
            }
            return true;
        }

        private static int IndexOf(string name)
        {
            var n = name.Trim().ToUpperInvariant().Replace("Ó", "O");
            for (int i = 0; i < Accepted.Length; i++)
            {
                var (code, def) = Accepted[i];
                if (n == code || n == def.Id.ToString(CultureInfo.InvariantCulture)) return i;
            }
            if (n == "CRISTAL" || n == "VORTEX") return 3;
            return -1;
        }

        /// <summary>Texto do protocolo, em ordem fixa: "AURORA:2,ECLIPSE:1"; "" sem runas.</summary>
        public string ToProtocol()
        {
            var sb = new StringBuilder();
            for (int i = 0; i < Accepted.Length; i++)
                if (_counts[i] > 0) { if (sb.Length > 0) sb.Append(','); sb.Append(Accepted[i].Code).Append(':').Append(_counts[i]); }
            return sb.ToString();
        }

        /// <summary>Para o jogador: "2 Runa da Aurora + 1 Runa do Eclipse"; "" sem runas.</summary>
        public string Describe()
        {
            var parts = new List<string>();
            for (int i = 0; i < Accepted.Length; i++) if (_counts[i] > 0) parts.Add($"{_counts[i]} {Accepted[i].Def.Name}");
            return string.Join(" + ", parts);
        }

        /// <summary>Espaços da mochila com as runas do preço (as primeiras de cada tipo); null se faltar alguma.</summary>
        public List<int>? PickSlots(Inventory inv)
        {
            var slots = new List<int>();
            for (int i = 0; i < Accepted.Length; i++)
            {
                int need = _counts[i];
                if (need == 0) continue;
                foreach (var (slot, it) in inv.Items())
                {
                    if (need == 0) break;
                    if (it.Def != Accepted[i].Def || it.Quantity != 1) continue;
                    slots.Add(slot); need--;
                }
                if (need > 0) return null;
            }
            return slots;
        }
    }
}
