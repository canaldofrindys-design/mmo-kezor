using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kezor.Core.Characters;

namespace Kezor.Core.Server
{
    /// <summary>Linha do ranking: o servidor guarda um resumo de cada personagem (atualizado ao salvar e ao subir de nível).</summary>
    public sealed class RankingEntry
    {
        public string Name = "";
        public CharacterClass Class;
        public int Level, Rebirths;
        public long Experience;
        /// <summary>Comando (só o Comandante): entra no limite de membros da guilda que ele lidera.</summary>
        public int Command;
        /// <summary>Nível de Ascensão (progression.md §3.1): cada um vale 100 pontos.</summary>
        public int Ascension;
        /// <summary>
        /// Pontuação (social-economy.md §3.4): 400 por renascimento + nível + 100 por nível de Ascensão. Renascer vale mais que qualquer
        /// nível; a Ascensão desempata o topo, onde todos estão no 400.
        /// </summary>
        public long Score => Rebirths * 400L + Level + Ascension * 100L;
        /// <summary>Arena do Crepúsculo: semana (<see cref="Ranking.ArenaWeekOf"/>) e pontos somados nela (event-arena.md §3.8).</summary>
        public int ArenaWeek, ArenaPoints;
        /// <summary>Pontos da Arena na semana pedida (0 se a linha é de outra semana).</summary>
        public int ArenaPointsIn(int week) => ArenaWeek == week ? ArenaPoints : 0;
        /// <summary>Semana em que o herói foi o 1º da Arena (-1 = nunca): dá o título de campeão na semana seguinte (event-arena.md §3.8).</summary>
        public int ChampionWeek = -1;
    }

    public sealed class GuildRankingEntry
    {
        public string Name = "";
        public int Members, Wins, Losses, Draws;
        /// <summary>Soma da pontuação dos membros + 1000 por vitória em guerra.</summary>
        public long Score;
    }

    /// <summary>Ranking calculado no servidor: top por pontuação, por classe e de guildas.</summary>
    public sealed class Ranking
    {
        private readonly Dictionary<string, RankingEntry> _entries = new Dictionary<string, RankingEntry>(StringComparer.OrdinalIgnoreCase);
        public IReadOnlyCollection<RankingEntry> Entries => _entries.Values;
        public bool Dirty { get; private set; }

        /// <summary>Atualiza a linha do herói. true = mudou (ou é nova).</summary>
        public bool Update(Character c) => Update(c.Name, c.Class, c.Level, c.Rebirths, c.Experience, c.Stats.Command, c.Ascension.Level);

        /// <summary>Atualiza a linha de um herói pelos números (o Realm recebe só a linha, ADR-0016 Decisão 14). true = mudou.</summary>
        public bool Update(string name, CharacterClass cls, int level, int rebirths, long exp, int command = 0, int ascension = 0)
        {
            bool isNew = !_entries.TryGetValue(name, out var e);
            if (isNew) _entries[name] = e = new RankingEntry { Name = name };
            if (!isNew && e!.Class == cls && e.Level == level && e.Rebirths == rebirths && e.Experience == exp && e.Command == command && e.Ascension == ascension) return false;
            e!.Class = cls; e.Level = level; e.Rebirths = rebirths; e.Experience = exp; e.Command = command; e.Ascension = ascension;
            Dirty = true;
            return true;
        }

        /// <summary>
        /// Soma pontos da Arena na semana <paramref name="week"/> (a semana anterior zera). Herói sem linha ganha uma.
        /// Story: production/epics/arena-do-crepusculo/story-004-ranking-semanal.md
        /// </summary>
        public void AddArena(string name, CharacterClass cls, int week, int points)
        {
            if (points <= 0) return;
            SealArenaWeek(week);   // fecha o campeão da semana anterior antes de zerar os pontos dela
            if (!_entries.TryGetValue(name, out var e)) _entries[name] = e = new RankingEntry { Name = name, Class = cls };
            if (e.ArenaWeek != week) { e.ArenaWeek = week; e.ArenaPoints = 0; }
            e.ArenaPoints += points;
            Dirty = true;
        }

        private int _sealedFor = int.MinValue;

        /// <summary>
        /// Campeão da Arena que vale na semana <paramref name="currentWeek"/>: o 1º da semana anterior (event-arena.md §3.8).
        /// null quando ninguém pontuou na semana anterior. O título dura a semana inteira, mesmo que ele volte a lutar.
        /// </summary>
        public string? ArenaChampion(int currentWeek)
        {
            SealArenaWeek(currentWeek);
            foreach (var e in _entries.Values) if (e.ChampionWeek == currentWeek - 1) return e.Name;
            return null;
        }

        /// <summary>
        /// Guarda o 1º da semana anterior a <paramref name="currentWeek"/> na linha dele (<see cref="RankingEntry.ChampionWeek"/>), antes que
        /// os pontos dessa semana sejam zerados por uma Arena nova. Uma vez por semana; depois de reiniciar, refaz a conta, que dá o mesmo.
        /// </summary>
        private void SealArenaWeek(int currentWeek)
        {
            if (_sealedFor == currentWeek) return;
            _sealedFor = currentWeek;
            int prev = currentWeek - 1;
            foreach (var e in _entries.Values) if (e.ChampionWeek == prev) return;
            var top = ArenaTop(prev, 1).FirstOrDefault();
            if (top == null) return;
            top.ChampionWeek = prev;
            Dirty = true;
        }

        /// <summary>Top da Arena na semana: mais pontos, depois a pontuação geral, depois o nome.</summary>
        public List<RankingEntry> ArenaTop(int week, int n = 10) => _entries.Values.Where(e => e.ArenaPointsIn(week) > 0)
            .OrderByDescending(e => e.ArenaPoints).ThenByDescending(e => e.Score).ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase).Take(n).ToList();

        /// <summary>Semana da Arena: começa na segunda 00:00 do horário de Brasília. Número de semanas desde 01/01/2024 (uma segunda).</summary>
        public static int ArenaWeekOf(DateTime brasiliaLocal) => (int)Math.Floor((brasiliaLocal.Date - new DateTime(2024, 1, 1)).TotalDays / 7);

        public void Load(IEnumerable<RankingEntry> entries) { foreach (var e in entries) _entries[e.Name] = e; _sealedFor = int.MinValue; }
        /// <summary>Tira do ranking um personagem apagado.</summary>
        public void Remove(string name) { if (_entries.Remove(name)) Dirty = true; }
        public void MarkSaved() => Dirty = false;
        public RankingEntry? Get(string name) => _entries.TryGetValue(name, out var e) ? e : null;

        private static IEnumerable<RankingEntry> Ordered(IEnumerable<RankingEntry> src) =>
            src.OrderByDescending(e => e.Score).ThenByDescending(e => e.Experience).ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase);

        public List<RankingEntry> Top(int n = 10, CharacterClass? cls = null) =>
            Ordered(cls == null ? _entries.Values : _entries.Values.Where(e => e.Class == cls.Value)).Take(n).ToList();

        /// <summary>Posição (1 = primeiro) no ranking geral ou da classe; 0 se não está no ranking.</summary>
        public int PositionOf(string name, CharacterClass? cls = null)
        {
            int i = 1;
            foreach (var e in Ordered(cls == null ? _entries.Values : _entries.Values.Where(x => x.Class == cls.Value)))
            {
                if (string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase)) return i;
                i++;
            }
            return 0;
        }

        /// <summary>Ranking de guildas a partir das cópias de leitura (ADR-0016).</summary>
        public List<GuildRankingEntry> Guilds(IEnumerable<Realm.GuildView> guilds, int n = 10) => guilds
            .Select(g => new GuildRankingEntry
            {
                Name = g.Name, Members = g.Members.Count, Wins = g.Wins, Losses = g.Losses, Draws = g.Draws,
                Score = g.Members.Keys.Sum(m => Get(m)?.Score ?? 0) + g.Wins * 1000L,
            })
            .OrderByDescending(x => x.Score).ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase).Take(n).ToList();

        public List<GuildRankingEntry> Guilds(IEnumerable<Guild> guilds, int n = 10) => guilds
            .Select(g => new GuildRankingEntry
            {
                Name = g.Name, Members = g.Members.Count, Wins = g.Wins, Losses = g.Losses, Draws = g.Draws,
                Score = g.Members.Keys.Sum(m => Get(m)?.Score ?? 0) + g.Wins * 1000L,
            })
            .OrderByDescending(x => x.Score).ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase).Take(n).ToList();

        /// <summary>
        /// Resposta de <c>RANKING [GERAL|GUILDAS|classe]</c>, igual com ou sem Realm: <paramref name="line"/> recebe a linha
        /// <c>@RANK tipo|...</c> (null quando o tipo é inválido) e o retorno é a resposta ao herói.
        /// </summary>
        /// <example><code>var reply = ranking.Answer("GERAL", "Ana", CharacterClass.Warden, h => dir.GuildOf(h)?.Name, guilds, out var line);</code></example>
        public string Answer(string kind, string hero, CharacterClass heroClass, Func<string, string?> guildOf,
            IEnumerable<GuildRankingEntry> guilds, out string? line, int arenaWeek = 0)
        {
            const char Sep = Protocol.Sep, ListSep = Protocol.ListSep;
            kind = kind.ToUpperInvariant();
            var sb = new System.Text.StringBuilder("@RANK ");
            if (kind == "ARENA")
            {   // @RANK ARENA|pos;nome;classe;pontos;guilda
                sb.Append("ARENA");
                int pos = 1, mine = 0;
                foreach (var e in ArenaTop(arenaWeek))
                {
                    if (string.Equals(e.Name, hero, StringComparison.OrdinalIgnoreCase)) mine = pos;
                    sb.Append(ListSep).Append(pos++).Append(Sep).Append(e.Name).Append(Sep).Append((int)e.Class).Append(Sep).Append(e.ArenaPoints)
                      .Append(Sep).Append(guildOf(e.Name) ?? "");
                }
                line = sb.ToString();
                int pts = Get(hero)?.ArenaPointsIn(arenaWeek) ?? 0;
                return mine > 0 ? $"OK você está em {mine}º na Arena desta semana ({pts} pontos)"
                     : pts > 0 ? $"OK você tem {pts} pontos na Arena desta semana" : "OK você ainda não pontuou na Arena desta semana";
            }
            if (kind == "GUILDAS" || kind == "GUILDS")
            {
                sb.Append("GUILDAS");
                int pos = 1;
                foreach (var g in guilds)
                    sb.Append(ListSep).Append(pos++).Append(Sep).Append(g.Name).Append(Sep).Append(g.Score).Append(Sep).Append(g.Members)
                      .Append(Sep).Append(g.Wins).Append(Sep).Append(g.Losses).Append(Sep).Append(g.Draws);
                line = sb.ToString();
                return "OK ranking de guildas";
            }
            CharacterClass? cls = null;
            if (kind != "GERAL" && ClassDefinition.TryParse(kind, out var parsed)) cls = parsed;
            else if (kind != "GERAL") { line = null; return "ERR use RANKING GERAL|GUILDAS|ARENA|GUA"; }
            sb.Append(cls == null ? "GERAL" : kind);
            int i = 1;
            foreach (var e in Top(10, cls))
                sb.Append(ListSep).Append(i++).Append(Sep).Append(e.Name).Append(Sep).Append((int)e.Class).Append(Sep).Append(e.Level)
                  .Append(Sep).Append(e.Rebirths).Append(Sep).Append(guildOf(e.Name) ?? "");
            line = sb.ToString();
            int me = PositionOf(hero, cls);
            if (me <= 0) return cls != null && cls != heroClass ? $"OK ranking de {ClassDefinition.Get(cls.Value).DisplayName} (seu herói é de outra classe)" : "OK você ainda não está no ranking";
            return $"OK você está em {me}º lugar";
        }

        /// <summary>true se <paramref name="kind"/> é um tipo de ranking conhecido (o canal confere antes de perguntar ao Realm).</summary>
        public static bool ValidKind(string kind)
        {
            kind = kind.ToUpperInvariant();
            return kind == "GERAL" || kind == "GUILDAS" || kind == "GUILDS" || kind == "ARENA" || ClassDefinition.TryParse(kind, out _);
        }

        public static Dictionary<string, object?> ToJson(RankingEntry e) => new Dictionary<string, object?>
        { ["name"] = e.Name, ["class"] = e.Class.ToString(), ["level"] = e.Level, ["rebirths"] = e.Rebirths, ["exp"] = e.Experience, ["cmd"] = e.Command, ["asc"] = e.Ascension,
          ["aw"] = e.ArenaWeek, ["ap"] = e.ArenaPoints, ["cw"] = e.ChampionWeek };

        public static RankingEntry FromJson(IDictionary<string, object?> o)
        {
            Enum.TryParse<CharacterClass>(o.S("class"), out var cls);
            return new RankingEntry { Name = o.S("name"), Class = ClassDefinition.FromSaved((int)cls), Level = o.I("level", 1), Rebirths = o.I("rebirths"), Experience = o.L("exp"), Command = o.I("cmd"), Ascension = o.I("asc"),
                                     ArenaWeek = o.I("aw"), ArenaPoints = o.I("ap"), ChampionWeek = o.I("cw", -1) };
        }
    }

    public interface IRankingRepository
    {
        IEnumerable<RankingEntry> LoadRanking();
        void SaveRanking(IEnumerable<RankingEntry> entries);
    }

    public sealed partial class JsonFileRepository : IRankingRepository
    {
        private string RankingFile => Path.Combine(Path.GetDirectoryName(_chars)!, "ranking.json");

        /// <summary>Lê ranking.json; se não existir, monta a partir dos personagens salvos.</summary>
        public IEnumerable<RankingEntry> LoadRanking()
        {
            if (File.Exists(RankingFile) && MiniJson.Read(File.ReadAllText(RankingFile)) is IDictionary<string, object?> root)
                return root.A("entries").OfType<IDictionary<string, object?>>().Select(Ranking.FromJson).ToList();
            var list = new List<RankingEntry>();
            foreach (var f in Directory.GetFiles(_chars, "*.json"))
                if (MiniJson.Read(File.ReadAllText(f)) is IDictionary<string, object?> o)
                {
                    Enum.TryParse<CharacterClass>(o.S("class"), out var cls);
                    list.Add(new RankingEntry { Name = o.S("name"), Class = ClassDefinition.FromSaved((int)cls), Level = o.I("level", 1), Rebirths = o.I("rebirths"), Experience = o.L("exp") });
                }
            return list;
        }

        public void SaveRanking(IEnumerable<RankingEntry> entries)
        {
            var root = new Dictionary<string, object?> { ["v"] = 1, ["entries"] = entries.Select(e => (object?)Ranking.ToJson(e)).ToList() };
            var tmp = RankingFile + ".tmp";
            File.WriteAllText(tmp, MiniJson.Write(root, pretty: false), new System.Text.UTF8Encoding(false));
            if (File.Exists(RankingFile)) File.Replace(tmp, RankingFile, null); else File.Move(tmp, RankingFile);
        }
    }
}
