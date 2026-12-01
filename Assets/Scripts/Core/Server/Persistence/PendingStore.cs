#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Kezor.Core.Server.Persistence
{
    // Story: production/epics/persistencia/story-003-falha-e-pendentes.md (ADR-0011, Decisões 7 e 9)

    /// <summary>Lote que não foi gravado e ficou guardado fora do banco (<c>data/pending/</c>).</summary>
    public sealed record PendingEntry(string Id, SaveBatch Batch);

    /// <summary>
    /// Onde o gravador guarda o lote que o banco não aceitou. Passageiro que venceu o prazo: <c>Park(..., permanent: false)</c>,
    /// importado no próximo boot. Erro permanente: <c>permanent: true</c>, só para análise (nunca importado).
    /// </summary>
    public interface IPendingStore
    {
        void Park(SaveBatch batch, string reason, bool permanent);
        /// <summary>Os lotes a importar (sem os permanentes), do mais velho para o mais novo.</summary>
        IReadOnlyList<PendingEntry> List();
        void Remove(PendingEntry entry);
        /// <summary>Troca o lote guardado (o gravador tira os itens que já ficaram velhos).</summary>
        void Replace(PendingEntry entry, SaveBatch batch);
    }

    /// <summary>Guarda em memória (testes e servidor do editor sem disco).</summary>
    public sealed class InMemoryPendingStore : IPendingStore
    {
        private readonly List<PendingEntry> _items = new List<PendingEntry>();
        public readonly List<(SaveBatch batch, string reason)> Failed = new List<(SaveBatch, string)>();
        private int _seq;

        public void Park(SaveBatch batch, string reason, bool permanent)
        {
            lock (_items)
            {
                if (permanent) Failed.Add((batch, reason));
                else _items.Add(new PendingEntry((++_seq).ToString("D8"), batch));
            }
        }

        public IReadOnlyList<PendingEntry> List() { lock (_items) return _items.ToList(); }
        public void Remove(PendingEntry entry) { lock (_items) _items.RemoveAll(e => e.Id == entry.Id); }
        public void Replace(PendingEntry entry, SaveBatch batch)
        {
            lock (_items)
            {
                int i = _items.FindIndex(e => e.Id == entry.Id);
                if (i >= 0) _items[i] = new PendingEntry(entry.Id, batch);
            }
        }
    }

    /// <summary>
    /// Um arquivo JSON por lote em <c>dir</c> (<c>data/pending/</c>); os permanentes vão para <c>dir/failed/</c>.
    /// Grava num arquivo temporário e renomeia: um arquivo pela metade nunca é lido.
    /// </summary>
    public sealed class PendingFileStore : IPendingStore
    {
        private readonly string _dir;
        private readonly object _gate = new object();
        private long _seq;

        public PendingFileStore(string dir) { _dir = dir; }

        public string Directory => _dir;

        public void Park(SaveBatch batch, string reason, bool permanent)
        {
            lock (_gate)
            {
                string dir = permanent ? Path.Combine(_dir, "failed") : _dir;
                System.IO.Directory.CreateDirectory(dir);
                string id = $"{DateTime.UtcNow.Ticks:D19}-{++_seq:D6}";
                WriteAtomic(Path.Combine(dir, id + ".json"), PendingJson.Write(batch, reason));
            }
        }

        public IReadOnlyList<PendingEntry> List()
        {
            lock (_gate)
            {
                if (!System.IO.Directory.Exists(_dir)) return Array.Empty<PendingEntry>();
                var list = new List<PendingEntry>();
                foreach (var f in System.IO.Directory.GetFiles(_dir, "*.json").OrderBy(f => f, StringComparer.Ordinal))
                {
                    var b = PendingJson.Read(File.ReadAllText(f));
                    if (b != null) list.Add(new PendingEntry(Path.GetFileNameWithoutExtension(f), b));
                }
                return list;
            }
        }

        public void Remove(PendingEntry entry)
        {
            lock (_gate)
            {
                string f = Path.Combine(_dir, entry.Id + ".json");
                if (File.Exists(f)) File.Delete(f);
            }
        }

        public void Replace(PendingEntry entry, SaveBatch batch)
        {
            lock (_gate) WriteAtomic(Path.Combine(_dir, entry.Id + ".json"), PendingJson.Write(batch, "itens velhos retirados"));
        }

        private static void WriteAtomic(string path, string text)
        {
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, text);
            if (File.Exists(path)) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
        }
    }

    /// <summary>Lote ↔ JSON (formato dos arquivos de <c>data/pending/</c>).</summary>
    public static class PendingJson
    {
        public const int FormatVersion = 1;

        public static string Write(SaveBatch b, string reason)
        {
            var items = new List<object?>();
            foreach (var it in b.Items)
            {
                var o = new Dictionary<string, object?>();
                switch (it)
                {
                    case CharacterItem c:
                        o["t"] = "char"; o["name"] = c.Snap.Name; o["json"] = c.Snap.Json; o["v"] = c.Version;
                        o["acct"] = c.Index.Account; o["cls"] = c.Index.Class; o["lvl"] = c.Index.Level; o["res"] = c.Index.Resets; o["look"] = c.Index.Appearance;
                        break;
                    case AccountItem a:
                        o["t"] = "acct"; o["name"] = a.Snap.Name; o["json"] = a.Snap.Json; o["v"] = a.Version;
                        o["hash"] = a.Index.PasswordHash; o["created"] = a.Index.Created.ToString("O", CultureInfo.InvariantCulture);
                        o["ban"] = a.Index.BannedUntil?.ToString("O", CultureInfo.InvariantCulture);
                        break;
                    case GuildItem g: o["t"] = "guild"; o["name"] = g.Snap.Name; o["json"] = g.Snap.Json; o["v"] = g.Version; break;
                    case RankingItem r: o["t"] = "ranking"; o["json"] = r.Json; o["v"] = r.Version; break;
                    case RealmStateItem s: o["t"] = "realm"; o["name"] = s.StateKey; o["json"] = s.Json; o["v"] = s.Version; break;
                    case DeleteItem d: o["t"] = "delete"; o["name"] = d.DeleteKey; o["v"] = d.Version; break;
                    case BackupItem: continue;                       // backup não se repete no outro boot
                }
                items.Add(o);
            }
            return MiniJson.Write(new Dictionary<string, object?>
            {
                ["format"] = FormatVersion, ["owner"] = b.Owner, ["ch"] = b.ReplyChannel, ["sess"] = b.ReplySession,
                ["reason"] = reason, ["items"] = items,
            });
        }

        public static SaveBatch? Read(string json)
        {
            if (!(MiniJson.Read(json) is IDictionary<string, object?> o)) return null;
            var items = new List<SnapshotItem>();
            foreach (var x in o.A("items"))
            {
                if (!(x is IDictionary<string, object?> i)) continue;
                string name = i.S("name"), js = i.S("json");
                long v = i.L("v");
                switch (i.S("t"))
                {
                    case "char":
                        items.Add(new CharacterItem(new CharacterSnapshot(name, js, v),
                            new CharacterIndex(name, i.S("acct"), i.I("cls"), i.I("lvl"), i.I("res"), i.S("look"))));
                        break;
                    case "acct":
                        var ban = i.S("ban");
                        items.Add(new AccountItem(new AccountSnapshot(name, js, v), new AccountIndex(i.S("hash"),
                            DateTimeOffset.Parse(i.S("created"), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                            ban.Length == 0 ? (DateTimeOffset?)null : DateTimeOffset.Parse(ban, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind))));
                        break;
                    case "guild": items.Add(new GuildItem(new GuildSnapshot(name, js, v))); break;
                    case "ranking": items.Add(new RankingItem(js, v)); break;
                    case "realm": items.Add(new RealmStateItem(name, js, v)); break;
                    case "delete": items.Add(new DeleteItem(name, v)); break;
                }
            }
            return new SaveBatch(o.S("owner"), items.ToArray(), o.I("ch"), o.I("sess"));
        }
    }
}
