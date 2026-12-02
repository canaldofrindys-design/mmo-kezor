#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Estado do castelo que sobrevive ao reinício (<c>realm:cerco</c>, castle-siege.md §3.3 e §3.7; TR-siege-005): a dona, os níveis
    /// comprados das estruturas e o imposto. O cofre é da guilda (fica no JSON dela). Só o Realm muda.
    /// Story: production/epics/cerco-ao-castelo/story-001-estado-do-castelo-e-fases.md
    /// </summary>
    public sealed class CastleState
    {
        /// <summary>Chave em <c>realm_state</c>.</summary>
        public const string Key = "cerco";

        /// <summary>Guilda dona (null = castelo sem dono: no primeiro cerco todas as atacantes lutam entre si).</summary>
        public string? Owner;
        /// <summary>Níveis de melhoria 0–3 (castle-siege.md §3.3). Ficam com o castelo quando a dona muda ou some.</summary>
        public int GateHp, GateDefense, StatueHp, StatueDefense;
        /// <summary>Imposto da loja e da forja, 0–10% (§3.7). A nova dona começa em 0.</summary>
        public int TaxPercent;

        public Dictionary<string, object?> ToJson() => new Dictionary<string, object?>
        {
            ["v"] = 1, ["owner"] = Owner, ["gateHp"] = GateHp, ["gateDef"] = GateDefense, ["statueHp"] = StatueHp, ["statueDef"] = StatueDefense,
            ["tax"] = TaxPercent,
        };

        public static CastleState FromJson(IDictionary<string, object?> o)
        {
            static int Lv(IDictionary<string, object?> o, string k) => Math.Max(0, Math.Min(3, o.I(k)));
            var owner = o.S("owner");
            return new CastleState
            {
                Owner = owner == "" ? null : owner,
                GateHp = Lv(o, "gateHp"), GateDefense = Lv(o, "gateDef"), StatueHp = Lv(o, "statueHp"), StatueDefense = Lv(o, "statueDef"),
                TaxPercent = Math.Max(0, Math.Min(10, o.I("tax"))),
            };
        }
    }

    /// <summary>
    /// Estado do Realm que não é herói, conta nem guilda (<c>realm:&lt;chave&gt;</c>, ADR-0011): castelo e semana do cerco.
    /// O <c>WriterRepository</c> grava pelo gravador; sem ele, fica em memória (some no reinício: o servidor avisa no log).
    /// </summary>
    /// <example><code>repo.SaveRealmState(CastleState.Key, MiniJson.Write(castle.ToJson(), pretty: false));</code></example>
    public interface IRealmStateRepository
    {
        string? LoadRealmState(string key);
        void SaveRealmState(string key, string json);
    }

    public sealed class InMemoryRealmStateRepository : IRealmStateRepository
    {
        private readonly Dictionary<string, string> _db = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public string? LoadRealmState(string key) => _db.TryGetValue(key, out var j) ? j : null;
        public void SaveRealmState(string key, string json) => _db[key] = json;
    }

    /// <summary>Horário de Brasília para o jogador ("sábado 21:00").</summary>
    public static class SiegeText
    {
        private static readonly string[] Days = { "domingo", "segunda", "terça", "quarta", "quinta", "sexta", "sábado" };

        public static string When(TimeZoneInfo zone, DateTimeOffset utc)
        {
            var l = Time.ServerZone.ToLocal(zone, utc);
            return Days[(int)l.DayOfWeek] + " " + l.ToString("HH:mm", CultureInfo.InvariantCulture);
        }
    }
}
