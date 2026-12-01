// Story: production/epics/persistencia/story-009-conservacao-com-queda.md (conservação) e inventario-e-bau 002/003.
// Comandos que só mudam ouro e itens de lugar (baú, troca, loja de jogador, mover na grade), com argumentos hostis (negativos,
// enormes, texto), não podem criar nem destruir ouro ou item, nem deixar quantidade ou ouro negativo, nem lançar exceção.
using System;
using System.Collections.Generic;
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.Server;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class EconomyFuzzTests
    {
        private const string Pass = "segredo123";
        private static readonly string[] Args =
            { "-1", "0", "1", "2", "5", "63", "64", "119", "120", "999", "100000", "-100000", "9223372036854775807",
              "-9223372036854775808", "99999999999999999999", "abc", "1e5", "0x10", "1,2", "" };
        private static readonly string[] Commands =
            { "VAULT", "VGOLDIN {0}", "VGOLDOUT {0}", "VPUT {0} {1}", "VTAKE {0} {1}", "VMOVE {0} {1}", "IMOVE {0} {1}",
              "TRADE {P}", "TRADE ACCEPT", "TRADE ADD {0}", "TRADE REMOVE {0}", "TRADE GOLD {0}", "TRADE LOCK", "TRADE CONFIRM",
              "TRADE CANCEL", "SHOP OPEN loja", "SHOP ADD {0} {1}", "SHOP REMOVE {0}", "SHOP CLOSE", "SHOP VIEW {P}",
              "SHOP BUY {P} {0} {1}", "VCLOSE" };

        private static (long gold, Dictionary<string, long> items) Totals(IEnumerable<Character> chars)
        {
            long gold = 0;
            var items = new Dictionary<string, long>();
            void Count(Item it)
            {
                Assert.Greater(it.Quantity, 0, $"quantidade inválida em {it.Def.Name}");
                var k = it.Def.Name + "+" + it.Level;
                items[k] = items.TryGetValue(k, out var n) ? n + it.Quantity : it.Quantity;
            }
            foreach (var c in chars)
            {
                Assert.GreaterOrEqual(c.Gold, 0L, $"ouro negativo em {c.Name}");
                Assert.GreaterOrEqual(c.Vault.Gold, 0L, $"ouro do baú negativo em {c.Name}");
                gold += c.Gold + c.Vault.Gold;
                foreach (var (_, it) in c.Inventory.Items()) Count(it);
                foreach (var (_, it) in c.Vault.Items.Items()) Count(it);
                foreach (var it in c.Equipment.Values) if (it != null) Count(it);
            }
            return (gold, items);
        }

        [Test]
        public void HostileTransferCommands_NeverCreateOrDestroyGoldOrItems()
        {
            // Arrange: dois heróis ao lado da guardiã do baú (cada um com a sua conta), com ouro e itens dos dois lados
            var gs = new GameServer(new SystemRandom(5), new InMemoryCharacterRepository(),
                new ServerOptions { RequireAccounts = true, PasswordIterations = 1000, EventFirstDelay = 99999, AutosaveSeconds = 0 },
                new InMemoryAccountRepository());
            var npc = gs.Map.Npcs.Single(n => n.Role == "vault");
            var heroes = new List<Character>();
            foreach (var (sid, acc, hero) in new[] { (1, "alex", "Ana"), (2, "bia", "Beto") })
            {
                StringAssert.StartsWith("OK", gs.Handle(sid, $"REGISTER {acc} {Pass}"));
                StringAssert.StartsWith("OK", gs.Handle(sid, $"CREATE {hero} GUA"));
                StringAssert.StartsWith("OK", gs.Handle(sid, $"PLAY {hero}"));
                var c = gs.GetCharacter(sid)!;
                c.X = npc.X - 1.5f + sid * 0.5f; c.Z = npc.Z;
                c.Gold = 50_000;
                c.Inventory.TryAdd(new Item(ItemDatabase.ScaleArmor, 4), out _);
                c.Inventory.TryAdd(new Item(ItemDatabase.RuneOfDawn), out _);
                heroes.Add(c);
            }
            var before = Totals(heroes);
            var rng = new Random(20261201);   // fixo: a sequência é sempre a mesma

            // Act: 10 000 comandos sorteados, alternando as duas sessões
            var log = new List<string>();
            var oks = new Dictionary<string, int>();
            for (int i = 0; i < 10000; i++)
            {
                int sid = 1 + rng.Next(2);
                int roll = rng.Next(100);   // 2% volta para a seleção, 2% cai a conexão (no meio de troca, baú ou loja)
                string cmd = (roll < 2 ? "SELECT" : roll < 4 ? "#QUIT" : Commands[rng.Next(Commands.Length)])
                    .Replace("{P}", sid == 1 ? "Beto" : "Ana")
                    .Replace("{0}", Args[rng.Next(Args.Length)])
                    .Replace("{1}", Args[rng.Next(Args.Length)]);
                log.Add($"{sid}: {cmd}");
                string reply;
                if (cmd == "#QUIT") { gs.Disconnect(sid); reply = "OK saiu"; }
                else try { reply = gs.Handle(sid, cmd); }
                catch (Exception e) { Assert.Fail($"exceção em '{cmd}': {e.Message}\n" + string.Join("\n", log.Skip(Math.Max(0, log.Count - 20)))); return; }
                gs.Tick(0.05f);
                // saiu ou voltou para a seleção: entra de novo, ao lado da guardiã
                for (int k = 1; k <= 2; k++)
                {
                    if (gs.GetCharacter(k) != null) continue;
                    if (gs.GetSession(k)?.Account == null) StringAssert.StartsWith("OK", gs.Handle(k, $"AUTH {(k == 1 ? "alex" : "bia")} {Pass}"));
                    StringAssert.StartsWith("OK", gs.Handle(k, $"PLAY {(k == 1 ? "Ana" : "Beto")}"));
                    var back = gs.GetCharacter(k)!;
                    Assert.AreSame(heroes[k - 1], back, "o repositório em memória devolve o mesmo herói");
                    back.X = npc.X - 1.5f + k * 0.5f; back.Z = npc.Z;
                }
                if (reply.StartsWith("OK")) { var k = cmd.Split(' ')[0] + (cmd.Contains(' ') ? " " + cmd.Split(' ')[1] : ""); oks[k] = oks.TryGetValue(k, out var n0) ? n0 + 1 : 1; }

                // Assert (a cada passo): nada criado nem destruído
                var now = Totals(heroes);
                if (now.gold != before.gold || !now.items.OrderBy(x => x.Key).SequenceEqual(before.items.OrderBy(x => x.Key)))
                    Assert.Fail($"conservação quebrou em '{cmd}' → {reply}: ouro {before.gold} → {now.gold}; itens " +
                        string.Join(", ", now.items.Where(x => !before.items.TryGetValue(x.Key, out var v) || v != x.Value).Select(x => $"{x.Key}={x.Value}")) +
                        "\n" + string.Join("\n", log.Skip(Math.Max(0, log.Count - 20))));
            }
            TestContext.WriteLine(string.Join(" | ", oks.OrderBy(x => x.Key).Select(x => $"{x.Key}:{x.Value}")));
        }
    }
}
