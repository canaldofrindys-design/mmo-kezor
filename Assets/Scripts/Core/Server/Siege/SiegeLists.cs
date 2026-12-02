#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Kezor.Core.Time;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Listas de 25 e seladores do cerco (castle-siege.md §3.2, 3ª revisão cruzada; ADR-0015 Decisões 4–5). Cada aliança no cerco
    /// (a dona e as atacantes) tem uma lista, marcada pelo líder da guilda principal com o Capitão de quinta 12:00 até sábado 20:59.
    /// Um herói só numa lista; quem entrou na guilda depois de quinta 12:00 não entra. Seladores: o líder da principal e um oficial
    /// dela. Sem lista marcada, às 21:00 entram os 25 membros online de maior nível (<see cref="Roster"/>).
    /// Uma thread só (a do dono das guildas: o Realm, ou o canal sem Realm).
    /// Story: production/epics/cerco-ao-castelo/story-003-listas-de-25.md
    /// </summary>
    /// <example><code>
    /// var text = lists.Command(guilds, "Ana", "ADD", "Bia", SiegePhase.Preparation, attackers, castle.Owner, cal.LocksStart(now), out var changed);
    /// var entram = lists.Roster("Lobos", guilds, onlineComNivel);   // às 21:00
    /// </code></example>
    public sealed class SiegeLists
    {
        public const int MaxPerAlliance = 25;
        public const string Usage = "ERR use SIEGE LIST | SIEGE LIST ADD <herói> | SIEGE LIST REMOVE <herói> | SIEGE SEALER <herói>";

        public sealed class SideList
        {
            public readonly List<string> Heroes = new List<string>();
            /// <summary>Oficial da principal marcado como selador (o líder sela sempre que está na lista).</summary>
            public string? Officer;
        }

        private readonly Dictionary<string, SideList> _sides = new Dictionary<string, SideList>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Lista marcada de um lado (nome da principal), ou null.</summary>
        public SideList? Of(string side) => _sides.TryGetValue(side, out var l) ? l : null;

        public IEnumerable<string> Sides => _sides.Keys;

        /// <summary>Principal da aliança de uma guilda (ela mesma sem aliança).</summary>
        public static string SideOf(Guild g) => g.Alliance ?? g.Name;

        /// <summary>Lados do cerco desta semana: as principais atacantes e a principal da dona.</summary>
        public static List<string> SidesInSiege(GuildService svc, IReadOnlyList<SiegeAttacker> attackers, string? owner)
        {
            var list = attackers.Select(a => a.Guild).ToList();
            if (owner != null && svc.Guilds.TryGetValue(owner, out var og)) list.Add(SideOf(og));
            return list;
        }

        /// <summary>SIEGE LIST [ADD|REMOVE herói] e SIEGE SEALER herói (<paramref name="op"/> = SHOW, ADD, REMOVE ou SEALER).</summary>
        public string Command(GuildService svc, string hero, string op, string? arg, SiegePhase phase, IReadOnlyList<SiegeAttacker> attackers, string? owner,
            DateTimeOffset locksStartUtc, out bool changed)
        {
            changed = false;
            var g = svc.GuildOf(hero);
            if (g == null) return "ERR você não está numa guilda";
            var side = SideOf(g);
            if (!SidesInSiege(svc, attackers, owner).Contains(side, StringComparer.OrdinalIgnoreCase)) return "ERR sua aliança não está no cerco desta semana";
            op = op.ToUpperInvariant();
            if (op == "SHOW") return Show(side);
            if (!string.Equals(side, g.Name, StringComparison.OrdinalIgnoreCase) || g.RankOf(hero) != GuildRank.Leader)
                return "ERR só o líder da guilda principal marca a lista";
            if (phase != SiegePhase.Preparation)
                return phase == SiegePhase.Battle || phase == SiegePhase.Aftermath ? "ERR a lista está travada desde as 21:00" : "ERR a lista é marcada de quinta 12:00 até sábado 20:59";
            if (string.IsNullOrWhiteSpace(arg)) return Usage;
            var tg = svc.GuildOf(arg!);
            if (tg == null || !string.Equals(SideOf(tg), side, StringComparison.OrdinalIgnoreCase)) return $"ERR {arg} não é da sua aliança";
            var target = tg.Members.Keys.First(k => string.Equals(k, arg, StringComparison.OrdinalIgnoreCase));   // grafia do arquivo
            if (!_sides.TryGetValue(side, out var list)) _sides[side] = list = new SideList();
            int at = list.Heroes.FindIndex(h => string.Equals(h, target, StringComparison.OrdinalIgnoreCase));
            switch (op)
            {
                case "ADD":
                    if (at >= 0) return $"ERR {target} já está na lista";
                    if (tg.JoinedOf(target) > locksStartUtc.UtcDateTime) return $"ERR {target} entrou na guilda depois de quinta 12:00";
                    foreach (var kv in _sides)
                        if (kv.Value.Heroes.Contains(target, StringComparer.OrdinalIgnoreCase)) return $"ERR {target} já está na lista de outra aliança";
                    if (list.Heroes.Count >= MaxPerAlliance) return $"ERR a lista já tem {MaxPerAlliance} heróis";
                    list.Heroes.Add(target);
                    changed = true;
                    return $"OK {target} na lista ({list.Heroes.Count}/{MaxPerAlliance})";
                case "REMOVE":
                    if (at < 0) return $"ERR {target} não está na lista";
                    list.Heroes.RemoveAt(at);
                    if (string.Equals(list.Officer, target, StringComparison.OrdinalIgnoreCase)) list.Officer = null;
                    changed = true;
                    return $"OK {target} saiu da lista ({list.Heroes.Count}/{MaxPerAlliance})";
                case "SEALER":
                    if (at < 0) return $"ERR ponha {target} na lista antes";
                    if (string.Equals(target, hero, StringComparison.OrdinalIgnoreCase)) return "OK o líder sela sempre que está na lista";
                    if (!string.Equals(tg.Name, g.Name, StringComparison.OrdinalIgnoreCase) || tg.RankOf(target) != GuildRank.Officer)
                        return "ERR o segundo selador é um oficial da guilda principal";
                    list.Officer = target;
                    changed = true;
                    return $"OK seladores: {hero} e {target}";
                default:
                    return Usage;
            }
        }

        private string Show(string side)
        {
            var l = Of(side);
            if (l == null || l.Heroes.Count == 0) return $"OK lista de {side}: vazia (às 21:00 entram os {MaxPerAlliance} de maior nível online)";
            return $"OK lista de {side} ({l.Heroes.Count}/{MaxPerAlliance}): {string.Join(", ", l.Heroes)}" + (l.Officer != null ? $" · selador oficial: {l.Officer}" : "");
        }

        /// <summary>Seladores de um lado: o líder da principal (se estiver na lista) e o oficial marcado.</summary>
        public List<string> Sealers(string side, GuildService svc, IReadOnlyCollection<string> roster)
        {
            var list = new List<string>();
            if (svc.Guilds.TryGetValue(side, out var principal) && roster.Contains(principal.Leader, StringComparer.OrdinalIgnoreCase)) list.Add(principal.Leader);
            var officer = Of(side)?.Officer;
            if (officer != null && roster.Contains(officer, StringComparer.OrdinalIgnoreCase)) list.Add(officer);
            return list;
        }

        /// <summary>
        /// Quem entra às 21:00: a lista marcada; sem ela, os 25 membros online de maior nível da aliança (empate: nome).
        /// <paramref name="online"/> = heróis no jogo com o nível.
        /// </summary>
        public List<string> Roster(string side, GuildService svc, IEnumerable<(string Hero, int Level)> online)
        {
            var marked = Of(side);
            if (marked != null && marked.Heroes.Count > 0) return marked.Heroes.ToList();
            return online.Where(o => svc.GuildOf(o.Hero) is Guild g && string.Equals(SideOf(g), side, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(o => o.Level).ThenBy(o => o.Hero, StringComparer.OrdinalIgnoreCase)
                .Take(MaxPerAlliance).Select(o => o.Hero).ToList();
        }

        public Dictionary<string, object?> ToJson() => _sides.ToDictionary(kv => kv.Key, kv => (object?)new Dictionary<string, object?>
            { ["heroes"] = kv.Value.Heroes.Select(h => (object?)h).ToList(), ["officer"] = kv.Value.Officer });

        public static SiegeLists FromJson(IDictionary<string, object?>? o)
        {
            var lists = new SiegeLists();
            if (o == null) return lists;
            foreach (var kv in o)
                if (kv.Value is IDictionary<string, object?> side)
                {
                    var l = new SideList();
                    foreach (var h in side.A("heroes")) if (h is string s && s != "" && l.Heroes.Count < MaxPerAlliance) l.Heroes.Add(s);
                    var off = side.S("officer");
                    l.Officer = off == "" ? null : off;
                    lists._sides[kv.Key] = l;
                }
            return lists;
        }
    }
}
