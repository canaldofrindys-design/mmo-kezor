using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kezor.Core.Characters;

namespace Kezor.Core.Server
{
    public enum GuildRank { Member = 0, Officer = 1, Leader = 2 }

    /// <summary>Guilda: nome, membros por nome de personagem com cargo (líder, oficial, membro).</summary>
    public sealed class Guild
    {
        /// <summary>Limite quando não se sabe o nível do líder (sem linha de ranking).</summary>
        public const int MaxMembers = 30;
        /// <summary>Teto do limite de membros, mesmo com Comando alto (GDD guilds-and-war §3.5).</summary>
        public const int MemberCap = 80;
        /// <summary>
        /// Ouro para fundar: nada, como no MU (OpenMU: <c>TalkNpcAction.IsPlayedAllowedToCreateGuildAsync</c> só pede nível 100 e
        /// <c>GuildCreateAction</c> não cobra). Fica a constante para um ajuste futuro (guilds-and-war §3.5).
        /// </summary>
        public const long CreateCost = 0;
        /// <summary>Nível para fundar no NPC da guilda: 100, como no MU (OpenMU <c>TalkNpcAction</c>).</summary>
        public const int CreateMinLevel = 100;
        /// <summary>Nível para entrar numa guilda: 6, como no MU (OpenMU <c>GuildRequestAction</c>, <c>MinimumLevel6</c>).</summary>
        public const int JoinMinLevel = 6;
        public string Name = "";
        public readonly Dictionary<string, GuildRank> Members = new Dictionary<string, GuildRank>(StringComparer.OrdinalIgnoreCase);
        /// <summary>Quando a guilda foi criada (UTC). Quem cria preenche pelo relógio do servidor (ADR-0013).</summary>
        public DateTime Created;
        /// <summary>Resultado das guerras de guilda.</summary>
        public int Wins, Losses, Draws;
        /// <summary>Saque máximo do cofre por vez (GDD guilds-and-war §3.7).</summary>
        public const long MaxWithdraw = 50_000_000;
        /// <summary>Ouro do cofre que pode ser sacado agora (GDD §3.7; ADR-0016, Decisão 6).</summary>
        public long VaultGold;
        /// <summary>
        /// Ouro de saques reservados que ainda não foram confirmados (só em memória). O arquivo grava
        /// <see cref="VaultGold"/> + reservado: uma queda no meio do saque nunca tira o ouro do cofre sem pôr no herói.
        /// </summary>
        public long VaultReserved;
        /// <summary>Aliança (ADR-0016, Decisão 11): nome da guilda principal; null = sem aliança. A principal aponta para si mesma.</summary>
        public string? Alliance;
        /// <summary>Só na principal: as guildas da aliança, ela primeiro (até <see cref="MaxAllies"/>).</summary>
        public readonly List<string> Allies = new List<string>();
        /// <summary>Guildas por aliança, a principal inclusa (GDD guilds-and-war §3.6).</summary>
        public const int MaxAllies = 3;
        /// <summary>Semana do cerco em que a guilda se inscreveu (<c>SiegeCalendar.WeekKey</c>, ex. "2026-W49"); "" = nenhuma (castle-siege.md §3.2).</summary>
        public string SiegeWeek = "";
        /// <summary>Insígnias da Fortaleza entregues para a inscrição de <see cref="SiegeWeek"/>.</summary>
        public int SiegeInsignias;
        public bool IsPrincipal => Alliance != null && string.Equals(Alliance, Name, StringComparison.OrdinalIgnoreCase);

        /// <summary>Saldo que o arquivo guarda (disponível + reservado).</summary>
        public long VaultTotal => VaultGold + VaultReserved;
        public string Leader => Members.FirstOrDefault(kv => kv.Value == GuildRank.Leader).Key ?? "";
        /// <summary>Quando cada membro entrou (UTC). Quem falta (guilda montada à mão) conta como <see cref="Created"/>.</summary>
        public readonly Dictionary<string, DateTime> Joined = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _order = new List<string>();

        /// <summary>Membros na ordem do arquivo (a de entrada); desempata o herdeiro (ADR-0016, Decisão 10).</summary>
        public IReadOnlyList<string> MemberOrder
        {
            get
            {
                var list = new List<string>(Members.Count);
                foreach (var n in _order) if (Members.ContainsKey(n)) list.Add(n);
                foreach (var n in Members.Keys) if (!list.Contains(n, StringComparer.OrdinalIgnoreCase)) list.Add(n);
                return list;
            }
        }

        public DateTime JoinedOf(string name) => Joined.TryGetValue(name, out var t) ? t : Created;

        /// <summary>Põe o membro no fim da ordem, com a hora de entrada.</summary>
        public void AddMember(string name, GuildRank rank, DateTime joinedUtc)
        {
            Members[name] = rank;
            Joined[name] = joinedUtc;
            _order.RemoveAll(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
            _order.Add(name);
        }

        public bool RemoveMember(string name)
        {
            Joined.Remove(name);
            _order.RemoveAll(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
            return Members.Remove(name);
        }

        /// <summary>
        /// Quem herda a liderança (o líder já saiu): o oficial mais antigo; sem oficial, o membro mais antigo; empate pela ordem do
        /// arquivo. null = guilda vazia.
        /// </summary>
        public string? Heir()
        {
            var order = MemberOrder;   // OrderBy é estável: no empate de hora fica a ordem do arquivo
            return order.Where(n => Members[n] == GuildRank.Officer).OrderBy(JoinedOf).FirstOrDefault()
                ?? order.Where(n => Members[n] != GuildRank.Leader).OrderBy(JoinedOf).FirstOrDefault();
        }

        /// <summary>
        /// Limite de membros pelo líder: nível ÷ 10, mais Comando ÷ 10 no Comandante, até <see cref="MemberCap"/> (GDD guilds-and-war §3.5).
        /// </summary>
        /// <example><code>Guild.MemberLimit(120, CharacterClass.Commander, 300) // 12 + 30 = 42</code></example>
        public static int MemberLimit(int leaderLevel, CharacterClass leaderClass, int leaderCommand) =>
            Math.Min(MemberCap, Math.Max(0, leaderLevel) / 10 + (leaderClass == CharacterClass.Commander ? Math.Max(0, leaderCommand) / 10 : 0));
        public GuildRank RankOf(string name) => Members.TryGetValue(name, out var r) ? r : GuildRank.Member;

        public static bool ValidName(string n) => n.Length >= 3 && n.Length <= 14 && n.All(char.IsLetterOrDigit);
        public static string RankName(GuildRank r) => r switch { GuildRank.Leader => "Líder", GuildRank.Officer => "Oficial", _ => "Membro" };
    }

    public interface IGuildRepository
    {
        IEnumerable<Guild> LoadAllGuilds();
        void SaveGuild(Guild g);
        void DeleteGuild(string name);
    }

    public sealed class InMemoryGuildRepository : IGuildRepository
    {
        private readonly Dictionary<string, Guild> _db = new Dictionary<string, Guild>(StringComparer.OrdinalIgnoreCase);
        public IEnumerable<Guild> LoadAllGuilds() => _db.Values.ToList();
        public void SaveGuild(Guild g) => _db[g.Name] = g;
        public void DeleteGuild(string name) => _db.Remove(name);
    }

    public static class GuildSave
    {
        public static Dictionary<string, object?> ToJson(Guild g) => new Dictionary<string, object?>
        {
            ["v"] = 2, ["name"] = g.Name, ["created"] = g.Created.ToString("o"), ["wins"] = g.Wins, ["losses"] = g.Losses, ["draws"] = g.Draws, ["vault"] = g.VaultTotal,
            ["siegeWeek"] = g.SiegeWeek == "" ? null : g.SiegeWeek, ["insignias"] = g.SiegeInsignias,
            ["alliance"] = g.Alliance, ["allies"] = g.IsPrincipal ? g.Allies.Select(a => (object?)a).ToList() : null,
            ["members"] = g.MemberOrder.Select(n => (object?)new Dictionary<string, object?>
                { ["name"] = n, ["rank"] = g.Members[n].ToString(), ["joined"] = g.JoinedOf(n).ToString("o") }).ToList(),
        };

        public static Guild FromJson(IDictionary<string, object?> o)
        {
            var g = new Guild { Name = o.S("name"), Wins = o.I("wins"), Losses = o.I("losses"), Draws = o.I("draws"), VaultGold = Math.Max(0, o.L("vault")) };
            g.SiegeWeek = o.S("siegeWeek");
            g.SiegeInsignias = Math.Max(0, o.I("insignias"));
            var alliance = o.S("alliance");
            if (alliance != "") g.Alliance = alliance;
            foreach (var a in o.A("allies")) if (a is string s && s != "") g.Allies.Add(s);
            if (DateTime.TryParse(o.S("created"), null, System.Globalization.DateTimeStyles.RoundtripKind, out var dt)) g.Created = dt;
            // versão 1 não tem "joined": todos entram na hora da fundação, na ordem do arquivo (ADR-0016, Decisão 10)
            foreach (var m in o.A("members").OfType<IDictionary<string, object?>>())
                if (Enum.TryParse<GuildRank>(m.S("rank"), out var r))
                {
                    var joined = DateTime.TryParse(m.S("joined"), null, System.Globalization.DateTimeStyles.RoundtripKind, out var j) ? j : g.Created;
                    g.AddMember(m.S("name"), r, joined);
                }
            return g;
        }
    }

    public sealed partial class JsonFileRepository : IGuildRepository
    {
        private string GuildDir { get { var d = Path.Combine(Path.GetDirectoryName(_chars)!, "guilds"); Directory.CreateDirectory(d); return d; } }

        public IEnumerable<Guild> LoadAllGuilds()
        {
            var list = new List<Guild>();
            foreach (var f in Directory.GetFiles(GuildDir, "*.json"))
                if (MiniJson.Read(File.ReadAllText(f)) is IDictionary<string, object?> o) list.Add(GuildSave.FromJson(o));
            return list;
        }

        public void SaveGuild(Guild g)
        {
            var path = Path.Combine(GuildDir, g.Name.ToLowerInvariant() + ".json");
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, MiniJson.Write(GuildSave.ToJson(g)), new System.Text.UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path);
        }

        public void DeleteGuild(string name)
        {
            var path = Path.Combine(GuildDir, name.ToLowerInvariant() + ".json");
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
