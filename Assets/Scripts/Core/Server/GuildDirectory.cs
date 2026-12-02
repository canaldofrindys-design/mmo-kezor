#nullable enable
using System;
using System.Collections.Generic;
using Kezor.Core.Server.Realm;

namespace Kezor.Core.Server
{
    /// <summary>
    /// No World: as cópias de leitura das guildas e das guerras, com o índice herói → guilda. Atualizado só na thread do World,
    /// a cada <see cref="GuildView"/>, <see cref="GuildRemoved"/> e <see cref="WarUpdate"/>.
    /// <example><code>
    /// var dir = new GuildDirectory();
    /// dir.Set(view);                       // chegou do Realm
    /// bool amigo = dir.SameGuild("Ana", "Bia");
    /// </code></example>
    /// </summary>
    public sealed class GuildDirectory
    {
        private readonly Dictionary<string, GuildView> _byName = new Dictionary<string, GuildView>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _byHero = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<WarUpdate> _wars = new List<WarUpdate>();

        public IReadOnlyDictionary<string, GuildView> All => _byName;
        public IReadOnlyList<WarUpdate> Wars => _wars;

        public void Set(GuildView v)
        {
            if (_byName.TryGetValue(v.Name, out var old))
            {
                if (old.Version > v.Version) return;   // cópia velha chegando depois
                foreach (var m in old.Members.Keys) if (_byHero.TryGetValue(m, out var g) && string.Equals(g, old.Name, StringComparison.OrdinalIgnoreCase)) _byHero.Remove(m);
            }
            _byName[v.Name] = v;
            foreach (var m in v.Members.Keys) _byHero[m] = v.Name;
        }

        public void Remove(string name)
        {
            if (!_byName.TryGetValue(name, out var old)) return;
            _byName.Remove(name);
            foreach (var m in old.Members.Keys) if (_byHero.TryGetValue(m, out var g) && string.Equals(g, old.Name, StringComparison.OrdinalIgnoreCase)) _byHero.Remove(m);
            _wars.RemoveAll(w => string.Equals(w.GuildA, name, StringComparison.OrdinalIgnoreCase) || string.Equals(w.GuildB, name, StringComparison.OrdinalIgnoreCase));
        }

        public void SetWar(WarUpdate w)
        {
            _wars.RemoveAll(x => SamePair(x, w.GuildA, w.GuildB));
            if (w.Active) _wars.Add(w);
        }

        private static bool SamePair(WarUpdate x, string a, string b) =>
            (string.Equals(x.GuildA, a, StringComparison.OrdinalIgnoreCase) && string.Equals(x.GuildB, b, StringComparison.OrdinalIgnoreCase)) ||
            (string.Equals(x.GuildA, b, StringComparison.OrdinalIgnoreCase) && string.Equals(x.GuildB, a, StringComparison.OrdinalIgnoreCase));

        public GuildView? Get(string guild) => _byName.TryGetValue(guild, out var v) ? v : null;
        public GuildView? GuildOf(string hero) => _byHero.TryGetValue(hero, out var g) ? Get(g) : null;

        /// <summary>Mesma guilda (fogo amigo).</summary>
        public bool SameGuild(string heroA, string heroB)
        {
            var a = GuildOf(heroA);
            return a != null && GuildOf(heroB) is GuildView b && string.Equals(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Guildas aliadas (sem fogo amigo, ADR-0016 Decisão 11): as duas com a mesma principal.</summary>
        public bool SameAlliance(string heroA, string heroB)
        {
            var a = GuildOf(heroA)?.Alliance;
            return a != null && GuildOf(heroB)?.Alliance is string b && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Guerra ativa entre as guildas dos dois heróis, se houver.</summary>
        public WarUpdate? WarBetween(string heroA, string heroB)
        {
            var a = GuildOf(heroA); var b = GuildOf(heroB);
            if (a == null || b == null || string.Equals(a.Name, b.Name, StringComparison.OrdinalIgnoreCase)) return null;
            foreach (var w in _wars) if (SamePair(w, a.Name, b.Name)) return w;
            return null;
        }
    }
}
