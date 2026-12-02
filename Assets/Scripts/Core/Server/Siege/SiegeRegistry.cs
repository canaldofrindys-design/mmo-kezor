#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Kezor.Core.Time;

namespace Kezor.Core.Server
{
    /// <summary>Uma guilda atacante do anúncio de quinta (castle-siege.md §3.2), com as aliadas dela.</summary>
    public sealed record SiegeAttacker(string Guild, int Points, int Insignias, string[] Allies);

    /// <summary>
    /// Regras da inscrição no cerco (castle-siege.md §3.2; ADR-0015 Decisão 4). Funções puras sobre as guildas do dono delas
    /// (<see cref="GuildService"/>, no Realm ou no canal sem Realm). A inscrição e as Insígnias ficam na própria guilda
    /// (<see cref="Guild.SiegeWeek"/>, <see cref="Guild.SiegeInsignias"/>): o cofre de insígnias grava junto com o herói, como o de ouro.
    /// Story: production/epics/cerco-ao-castelo/story-002-inscricao-insignias-anuncio.md
    /// </summary>
    /// <example><code>
    /// var text = SiegeRegistry.Register(guilds, "Ana", 210, cal.WeekKey(now), cal.PhaseAt(now), castle.Owner, out var g);
    /// var atacantes = SiegeRegistry.Classify(guilds.Guilds.Values, semana, lider => ranking.Get(lider)?.Level ?? 0);
    /// </code></example>
    public static class SiegeRegistry
    {
        public const int MinLeaderLevel = 200, MinMembers = 20, AttackerCount = 3, PointsPerInsignia = 5, LeaderLevelDivisor = 4;
        /// <summary>Insígnias por entrega (uma pilha cheia).</summary>
        public const int MaxInsigniasPerHandIn = 100;

        /// <summary>Classificação: <c>insígnias × 5 + membros + nível do líder ÷ 4</c>.</summary>
        public static int Points(Guild g, int leaderLevel) => g.SiegeInsignias * PointsPerInsignia + g.Members.Count + leaderLevel / LeaderLevelDivisor;

        /// <summary>SIEGE REGISTER: só na Inscrição, pelo líder da principal de uma aliança, nível 200+, 20+ membros; a dona e a aliança dela não.</summary>
        public static string Register(GuildService svc, string hero, int heroLevel, string week, SiegePhase phase, string? owner, out Guild? guild)
        {
            guild = null;
            if (phase != SiegePhase.Registration) return "ERR a inscrição no cerco é de domingo 00:00 a segunda 23:59";
            var g = svc.GuildOf(hero);
            if (g == null) return "ERR você não está numa guilda";
            if (g.RankOf(hero) != GuildRank.Leader) return "ERR só o líder inscreve a guilda";
            if (!g.IsPrincipal || g.Allies.Count < 2) return "ERR só a guilda principal de uma aliança se inscreve (com pelo menos uma aliada)";
            if (heroLevel < MinLeaderLevel) return $"ERR o líder precisa de nível {MinLeaderLevel}";
            if (g.Members.Count < MinMembers) return $"ERR a guilda precisa de {MinMembers} membros";
            if (owner != null && g.Allies.Any(a => string.Equals(a, owner, StringComparison.OrdinalIgnoreCase)))
                return "ERR a dona do castelo e as aliadas dela defendem: não se inscrevem";
            if (g.SiegeWeek == week) return "ERR sua guilda já está inscrita neste cerco";
            g.SiegeWeek = week;
            g.SiegeInsignias = 0;
            guild = g;
            return $"OK a guilda {g.Name} está inscrita no cerco de sábado";
        }

        /// <summary>SIEGE INSIGNIA: só nas Insígnias, por qualquer membro de guilda inscrita nesta semana.</summary>
        public static string HandIn(GuildService svc, string hero, int count, string week, SiegePhase phase, out Guild? guild)
        {
            guild = null;
            if (phase != SiegePhase.Insignias) return "ERR as Insígnias são entregues na terça (00:00 a 23:59)";
            var g = svc.GuildOf(hero);
            if (g == null) return "ERR você não está numa guilda";
            if (g.SiegeWeek != week) return "ERR sua guilda não está inscrita neste cerco";
            if (count <= 0 || count > MaxInsigniasPerHandIn) return $"ERR entregue de 1 a {MaxInsigniasPerHandIn} Insígnias por vez";
            g.SiegeInsignias += count;
            guild = g;
            return $"OK {count} Insígnia(s) entregue(s); a guilda {g.Name} tem {g.SiegeInsignias}";
        }

        /// <summary>As 3 maiores inscritas da semana; empate: mais Insígnias, depois o nome.</summary>
        public static List<SiegeAttacker> Classify(IEnumerable<Guild> guilds, string week, Func<string, int> leaderLevel) =>
            guilds.Where(g => g.SiegeWeek == week)
                .Select(g => new SiegeAttacker(g.Name, Points(g, leaderLevel(g.Leader)), g.SiegeInsignias, g.Allies.Where(a => !string.Equals(a, g.Name, StringComparison.OrdinalIgnoreCase)).ToArray()))
                .OrderByDescending(a => a.Points).ThenByDescending(a => a.Insignias).ThenBy(a => a.Guild, StringComparer.OrdinalIgnoreCase)
                .Take(AttackerCount).ToList();

        /// <summary>
        /// Guildas travadas na semana (ADR-0016 Decisão 12): a dona e a aliança dela, e cada atacante com as aliadas.
        /// </summary>
        public static List<string> LockedGuilds(IReadOnlyList<SiegeAttacker> attackers, string? owner, Func<string, Guild?> find)
        {
            var set = new List<string>();
            void Add(string n) { if (!set.Contains(n, StringComparer.OrdinalIgnoreCase)) set.Add(n); }
            if (owner != null)
            {
                Add(owner);
                var og = find(owner);
                var principal = og?.Alliance != null ? find(og.Alliance) : null;
                if (principal != null) foreach (var a in principal.Allies) Add(a);
            }
            foreach (var a in attackers) { Add(a.Guild); foreach (var x in a.Allies) Add(x); }
            return set;
        }

        /// <summary>Texto do anúncio para todos os canais.</summary>
        public static string Announcement(IReadOnlyList<SiegeAttacker> attackers, string? owner)
        {
            if (attackers.Count == 0)
                return owner == null ? "[Cerco] Nenhuma guilda se inscreveu: não há cerco neste sábado." : $"[Cerco] Nenhuma guilda se inscreveu: a {owner} segue com a Fortaleza.";
            var names = string.Join(", ", attackers.Select(a => $"{a.Guild} ({a.Points})"));
            return owner == null
                ? $"[Cerco] Sábado às 21:00 a Fortaleza de Cinzarrubra, sem dona, será disputada por: {names}."
                : $"[Cerco] Sábado às 21:00 a {owner} defende a Fortaleza de Cinzarrubra contra: {names}.";
        }

        /// <summary>Hora do anúncio atrasado: da quinta 12:00 até o fim da batalha (ADR-0013: quem liga depois anuncia).</summary>
        public static bool AnnounceDue(SiegePhase phase) => phase == SiegePhase.Preparation || phase == SiegePhase.Battle || phase == SiegePhase.Aftermath;

        /// <summary>JSON de <c>realm:siege:&lt;semana&gt;</c>.</summary>
        public static Dictionary<string, object?> WeekToJson(string week, IReadOnlyList<SiegeAttacker> attackers, IReadOnlyList<string> locked) => new Dictionary<string, object?>
        {
            ["v"] = 1, ["week"] = week, ["announced"] = true, ["locked"] = locked.Select(x => (object?)x).ToList(),
            ["attackers"] = attackers.Select(a => (object?)new Dictionary<string, object?>
                { ["guild"] = a.Guild, ["points"] = a.Points, ["insignias"] = a.Insignias, ["allies"] = a.Allies.Select(x => (object?)x).ToList() }).ToList(),
        };

        public static List<SiegeAttacker> AttackersFromJson(IDictionary<string, object?> o) =>
            o.A("attackers").OfType<IDictionary<string, object?>>()
                .Select(a => new SiegeAttacker(a.S("guild"), a.I("points"), a.I("insignias"), a.A("allies").OfType<string>().ToArray())).ToList();

        public static List<string> LockedFromJson(IDictionary<string, object?> o) => o.A("locked").OfType<string>().ToList();

        /// <summary>Chave do estado da semana: <c>siege:2026-W49</c>.</summary>
        public static string WeekStateKey(string week) => "siege:" + week.ToLowerInvariant();
    }
}
