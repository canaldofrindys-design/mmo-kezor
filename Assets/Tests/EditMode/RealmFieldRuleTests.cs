// Story: production/epics/realm-e-canais/story-003-regra-de-campos.md (ADR-0010, Validation Criteria)
// Nenhum World (GameServer) guarda referência mutável do Realm: só records, a interface IRealm ou filas.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kezor.Core.Server;
using Kezor.Core.Server.Realm;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class RealmFieldRuleTests
    {
        private const string RealmNamespace = "Kezor.Core.Server.Realm";

        private static bool IsRecord(Type t) => t.GetMethod("<Clone>$", BindingFlags.Public | BindingFlags.Instance) != null;

        /// <summary>Tipos do namespace do Realm que aparecem no tipo do campo (inclusive nos argumentos genéricos e arrays).</summary>
        private static IEnumerable<Type> RealmTypesIn(Type t)
        {
            if (t.IsArray) { foreach (var x in RealmTypesIn(t.GetElementType()!)) yield return x; yield break; }
            if (t.Namespace == RealmNamespace) yield return t;
            if (t.IsGenericType) foreach (var a in t.GetGenericArguments()) foreach (var x in RealmTypesIn(a)) yield return x;
        }

        internal static List<string> Violations(Type world)
        {
            var bad = new List<string>();
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            for (var t = world; t != null && t != typeof(object); t = t.BaseType)
                foreach (var f in t.GetFields(all))
                {
                    // a fila em si é permitida (o tipo dentro dela também precisa ser record ou IRealm)
                    foreach (var rt in RealmTypesIn(f.FieldType))
                        if (!IsRecord(rt) && rt != typeof(IRealm))
                            bad.Add($"{t.Name}.{f.Name}: {f.FieldType.Name} usa {rt.Name}");
                }
            return bad;
        }

        [Test]
        public void GameServerHoldsNoMutableRealmReference()
        {
            var bad = Violations(typeof(GameServer));
            Assert.IsEmpty(bad, "campos proibidos (ADR-0010): " + string.Join("; ", bad));
        }

        // Prova de que a regra pega um campo errado.
        private sealed class BadWorld { private Realm? _realm = null; public Realm? Get() => _realm; }
        private sealed class GoodWorld
        {
            private IRealm? _realm = null;
            private readonly System.Collections.Concurrent.ConcurrentQueue<RealmReply> _inbox = new System.Collections.Concurrent.ConcurrentQueue<RealmReply>();
            public object? Get() => (object?)_realm ?? _inbox;
        }

        [Test]
        public void TheRuleCatchesAConcreteRealmField()
        {
            var bad = Violations(typeof(BadWorld));
            Assert.AreEqual(1, bad.Count);
            StringAssert.Contains("_realm", bad[0]);
            Assert.IsEmpty(Violations(typeof(GoodWorld)));
        }
    }
}
