#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Kezor.Core.Server.Persistence;

namespace Kezor.Core.Server
{
    /// <summary>
    /// O repositório JSON (servidor do editor) com transação (ADR-0011, Decisão 3): cada gravação vai para um <c>.tmp</c> na hora,
    /// e só no <see cref="IUnitOfWork.Commit"/> os arquivos são trocados com <c>File.Replace</c> (3 tentativas). Se uma troca
    /// falha, as já feitas voltam do <c>.bak</c>; <c>Dispose</c> sem <c>Commit</c> apaga os <c>.tmp</c>. Assim um arquivo nunca
    /// fica pela metade: ou o antigo, ou o novo.
    /// Story: production/epics/persistencia/story-004-json-com-transacao.md
    /// </summary>
    public sealed partial class JsonFileRepository : IRepositorySet
    {
        /// <summary>Tentativas de troca de cada arquivo (antivírus ou outro programa segurando o arquivo).</summary>
        public const int SwapAttempts = 3;
        /// <summary>Gancho de teste: chamado antes de cada tentativa de troca (lançar <see cref="IOException"/> simula arquivo preso).</summary>
        public Action<string>? BeforeSwap;
        private static int _uowSeq;

        private string Root => Path.GetDirectoryName(_chars)!;
        private string RealmDir { get { var d = Path.Combine(Root, "realm"); Directory.CreateDirectory(d); return d; } }

        private static string FileName(string name)
        {
            var bad = Path.GetInvalidFileNameChars();
            var s = new string(name.ToLowerInvariant().Select(ch => bad.Contains(ch) || ch == ':' ? '_' : ch).ToArray());
            if (s.Length == 0 || s.Trim('.').Length == 0) throw new ArgumentException("nome inválido");
            return s + ".json";
        }

        private string PathOf(string key)
        {
            int colon = key.IndexOf(':');
            string kind = colon < 0 ? key : key.Substring(0, colon), name = colon < 0 ? "" : key.Substring(colon + 1);
            return kind switch
            {
                "char" => Path.Combine(_chars, Safe(name)),
                "acct" => Path.Combine(_accounts, Safe(name)),
                "guild" => Path.Combine(GuildDir, FileName(name)),
                "ranking" => RankingFile,
                "realm" => Path.Combine(RealmDir, FileName(name)),
                _ => throw new ArgumentException("chave desconhecida: " + key),
            };
        }

        private static string? ReadText(string path) => File.Exists(path) ? File.ReadAllText(path) : null;

        public IUnitOfWork Begin() => new JsonUow(this);

        public string? LoadCharacter(string name) => name.All(char.IsLetterOrDigit) ? ReadText(Path.Combine(_chars, Safe(name))) : null;
        public string? LoadAccount(string name) => name.All(char.IsLetterOrDigit) ? ReadText(Path.Combine(_accounts, Safe(name))) : null;
        IReadOnlyList<string> IRepositorySet.LoadAllGuilds() =>
            Directory.GetFiles(GuildDir, "*.json").OrderBy(f => f, StringComparer.Ordinal).Select(File.ReadAllText).ToList();
        string? IRepositorySet.LoadRanking() => ReadText(RankingFile);
        public string? LoadRealmState(string key) => ReadText(Path.Combine(RealmDir, FileName(key)));

        /// <summary>No JSON não há colunas: lê os campos de busca de cada arquivo (é o servidor do editor, poucos heróis).</summary>
        public IReadOnlyList<CharacterIndex> LoadCharacterList(string account)
        {
            var list = new List<CharacterIndex>();
            foreach (var f in Directory.GetFiles(_chars, "*.json"))
            {
                if (!(MiniJson.Read(File.ReadAllText(f)) is IDictionary<string, object?> o)) continue;
                if (!string.Equals(o.S("account"), account, StringComparison.OrdinalIgnoreCase)) continue;
                int cls = Enum.TryParse<Characters.CharacterClass>(o.S("class"), out var c) ? (int)c : 0;
                list.Add(new CharacterIndex(o.S("name"), o.S("account"), cls, o.I("level", 1), o.I("rebirths"), o.S("appearance")));
            }
            return list.OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        /// <summary>Cópia da pasta de dados (só os .json) para <paramref name="targetFile"/> (uma pasta).</summary>
        public void Backup(string targetFile)
        {
            foreach (var f in Directory.GetFiles(Root, "*.json", SearchOption.AllDirectories))
            {
                var rel = f.Substring(Root.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                if (rel.StartsWith("pending")) continue;
                var dst = Path.Combine(targetFile, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
                File.Copy(f, dst, overwrite: true);
            }
        }

        private void Swap(string tmp, string path, string bak)
        {
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    BeforeSwap?.Invoke(path);
                    if (File.Exists(path)) File.Replace(tmp, path, bak);
                    else File.Move(tmp, path);
                    return;
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    if (attempt >= SwapAttempts) throw new TransientPersistenceException($"arquivo preso: {Path.GetFileName(path)} ({e.Message})");
                    Thread.Sleep(20 * attempt);
                }
            }
        }

        private sealed class JsonUow : IUnitOfWork
        {
            private readonly JsonFileRepository _repo;
            private readonly int _id = Interlocked.Increment(ref _uowSeq);
            private readonly List<(string path, string tmp)> _writes = new List<(string, string)>();
            private readonly List<string> _deletes = new List<string>();
            private readonly HashSet<string> _touched = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            private bool _done;

            public JsonUow(JsonFileRepository repo) { _repo = repo; }

            private void Open() { if (_done) throw new InvalidOperationException("unidade de trabalho já fechada"); }

            private void Write(string key, string json, bool create)
            {
                Open();
                var path = _repo.PathOf(key);
                if (create && (File.Exists(path) || _touched.Contains(path))) throw new InvalidOperationException("nome em uso");
                var tmp = $"{path}.{_id}.tmp";
                File.WriteAllText(tmp, json, new System.Text.UTF8Encoding(false));
                _writes.RemoveAll(w => { if (w.path != path) return false; TryDelete(w.tmp); return true; });
                _deletes.Remove(path);
                _writes.Add((path, tmp));
                _touched.Add(path);
            }

            public void Upsert(AccountItem a) => Write(a.Key, a.Snap.Json, false);
            public void Upsert(CharacterItem c) => Write(c.Key, c.Snap.Json, false);
            public void Insert(CharacterItem c) => Write(c.Key, c.Snap.Json, true);
            public void Insert(AccountItem a) => Write(a.Key, a.Snap.Json, true);
            public void Upsert(GuildItem g) => Write(g.Key, g.Snap.Json, false);
            public void Upsert(RankingItem r) => Write(r.Key, r.Json, false);
            public void Upsert(RealmStateItem s) => Write(s.Key, s.Json, false);

            public void Delete(DeleteItem d)
            {
                Open();
                var path = _repo.PathOf(d.DeleteKey);
                _writes.RemoveAll(w => { if (w.path != path) return false; TryDelete(w.tmp); return true; });
                if (!_deletes.Contains(path)) _deletes.Add(path);
                _touched.Add(path);
            }

            public void Commit()
            {
                Open();
                var swapped = new List<(string path, string bak, bool existed)>();
                try
                {
                    foreach (var (path, tmp) in _writes)
                    {
                        var bak = $"{path}.{_id}.bak";
                        bool existed = File.Exists(path);
                        _repo.Swap(tmp, path, bak);
                        swapped.Add((path, bak, existed));
                    }
                    foreach (var path in _deletes)
                    {
                        if (!File.Exists(path)) continue;
                        var bak = $"{path}.{_id}.bak";
                        File.Move(path, bak);
                        swapped.Add((path, bak, true));
                    }
                }
                catch
                {
                    // volta o que já trocou: o lote é tudo ou nada
                    for (int i = swapped.Count - 1; i >= 0; i--)
                    {
                        var (path, bak, existed) = swapped[i];
                        try
                        {
                            if (existed && File.Exists(bak)) { if (File.Exists(path)) File.Delete(path); File.Move(bak, path); }
                            else if (!existed && File.Exists(path)) File.Delete(path);
                        }
                        catch (Exception) { /* fica o .bak para recuperar à mão */ }
                    }
                    Cleanup();
                    _done = true;
                    throw;
                }
                foreach (var (_, bak, _) in swapped) TryDelete(bak);
                _done = true;
            }

            private void Cleanup()
            {
                foreach (var (_, tmp) in _writes) TryDelete(tmp);
                _writes.Clear();
            }

            private static void TryDelete(string path) { try { if (File.Exists(path)) File.Delete(path); } catch (Exception) { } }

            public void Dispose()
            {
                if (!_done) Cleanup();   // sem Commit: nada foi trocado, só some o .tmp
                _done = true;
            }
        }
    }
}
