// Conservação de itens e ouro (ADR-0004, "o servidor valida tudo"): nenhuma sequência de comandos que só MOVE coisas (troca, baú,
// loja pessoal, chão, equipar) pode criar um item, duplicar uma pilha ou aumentar o ouro somado dos dois heróis. O total pode cair
// (item que some do chão depois de 90 s), nunca subir; e o mesmo objeto de item nunca está em dois lugares ao mesmo tempo.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.Server;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class ItemConservationFuzzTests
    {
        private static readonly string[] Amounts = { "1", "2", "5", "20", "100", "5000", "999999", "0", "-1", "-5000", "2147483647", "9223372036854775807", "abc" };
        private static readonly string[] SlotNames = { "RightHand", "LeftHand", "Helm", "Armor", "Ring1", "Pet", "x" };

        // Uma linha com a forma certa de cada comando que move coisas, com casas e ids de verdade na maior parte das vezes.
        private static string Line(Random rng, GameServer gs, Character me, Character other)
        {
            string Inv() => rng.Next(6) == 0 ? Amounts[rng.Next(Amounts.Length)] : (me.Inventory.Items().Select(x => x.slot).DefaultIfEmpty(0).ElementAt(rng.Next(Math.Max(1, me.Inventory.Items().Count())))).ToString();
            string Vlt() => rng.Next(6) == 0 ? Amounts[rng.Next(Amounts.Length)] : (me.Vault.Items.Items().Select(x => x.slot).DefaultIfEmpty(0).ElementAt(rng.Next(Math.Max(1, me.Vault.Items.Items().Count())))).ToString();
            string Oth() => (other.Inventory.Items().Select(x => x.slot).DefaultIfEmpty(0).ElementAt(rng.Next(Math.Max(1, other.Inventory.Items().Count())))).ToString();
            string Amt() => Amounts[rng.Next(Amounts.Length)];
            string Cell() => rng.Next(64).ToString();
            string Opt() => rng.Next(2) == 0 ? "" : " " + Amt();
            string Price() => rng.Next(2) == 0 ? "100" : "5000";
            string Runes() => new[] { "", "", " 1 aurora", " 2 aurora 1 eclipse", " aurora:1,vital:1" }[rng.Next(5)];
            switch (rng.Next(26))
            {
                case 0: return "TRADE " + other.Name;
                case 1: return "TRADE ACCEPT";
                case 2: case 3: return "TRADE ADD " + Inv();
                case 4: return "TRADE REMOVE " + Inv();
                case 5: return "TRADE GOLD " + Amt();
                case 6: return "TRADE LOCK";
                case 7: return "TRADE CONFIRM";
                case 8: return rng.Next(2) == 0 ? "TRADE CANCEL" : "TRADE DECLINE";
                case 9: return "VAULT";
                case 10: return "VPUT " + Inv() + Opt() + (rng.Next(3) == 0 ? " " + Cell() : "");
                case 11: return "VTAKE " + Vlt() + Opt() + (rng.Next(3) == 0 ? " " + Cell() : "");
                case 12: return "VMOVE " + Vlt() + " " + Cell();
                case 13: return "IMOVE " + Inv() + " " + Cell();
                case 14: return "VGOLDIN " + Amt();
                case 15: return "VGOLDOUT " + Amt();
                case 16: return "EQUIP " + Inv();
                case 17: return "UNEQUIP " + SlotNames[rng.Next(SlotNames.Length)];
                case 18: return "DROP " + Inv() + Opt();
                case 19: return gs.GroundItems.Count > 0 ? "PICK " + gs.GroundItems.Keys.ElementAt(rng.Next(gs.GroundItems.Count)) : "PICK " + Amt();
                case 20: return rng.Next(3) == 0 ? "SHOP ADD " + Inv() + " " + Amt() : "SHOP ADD " + Inv() + " " + Price() + Runes();
                case 21: return "SHOP OPEN Barraca";
                case 22: return rng.Next(2) == 0 ? "SHOP CLOSE" : "SHOP REMOVE " + Inv();
                case 23: case 24: return rng.Next(4) == 0 ? $"SHOP BUY {other.Name} {Oth()} {Amt()}" : $"SHOP BUY {other.Name} {Oth()} {Price()}{Runes()}";
                default: return rng.Next(3) == 0 ? "VCLOSE" : "USE " + Inv();
            }
        }

        [Test]
        public void MovingCommandsOnly_NeverCreateItemsOrGold_AndNoItemIsInTwoPlacesAtOnce()
        {
            var guilds = new InMemoryGuildRepository();
            Run(new GameServer(new SystemRandom(21), options: new ServerOptions { EventFirstDelay = 99999, AutosaveSeconds = 0 }, guilds: guilds), guilds, relog: false, lines: 30000);
        }

        [Test]
        public void MovingCommandsWithQuitsAndRelogsOnDisk_NeverCreateItemsOrGold()
        {
            // O herói sai do jogo (queda ou troca de personagem) no meio de troca, loja e baú e volta lido do disco
            var dir = Path.Combine(Path.GetTempPath(), "kezor-conserva-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var repo = new JsonFileRepository(dir);
                Run(new GameServer(new SystemRandom(22), repo, new ServerOptions { EventFirstDelay = 99999, AutosaveSeconds = 0 }, repo, repo), repo, relog: true, lines: 20000);
            }
            finally { try { Directory.Delete(dir, true); } catch { } }
        }

        [Test]
        public void TwoHeroesPerAccount_SwitchingAndQuittingMidVaultTradeAndShop_NeverCreateItemsOrGold()
        {
            // Arrange: duas contas com dois heróis cada (o baú é da conta); quem joga troca de herói ou cai no meio e volta do disco
            var dir = Path.Combine(Path.GetTempPath(), "kezor-conserva-contas-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var repo = new JsonFileRepository(dir);
                var gs = new GameServer(new SystemRandom(23), repo, new ServerOptions { RequireAccounts = true, PasswordIterations = 1000, EventFirstDelay = 99999, AutosaveSeconds = 0 }, repo);
                string[] accounts = { "contaum", "contadois" };
                string[][] pairs = { new[] { "Ana", "Ani" }, new[] { "Beto", "Bia" } };
                var playing = new[] { 0, 0 };
                for (int k = 0; k < 2; k++)
                {
                    int sid = k + 1;
                    StringAssert.StartsWith("OK", gs.Handle(sid, $"REGISTER {accounts[k]} segredo1"));
                    StringAssert.StartsWith("OK", gs.Handle(sid, $"CREATE {pairs[k][1]} GUA"));
                    StringAssert.StartsWith("OK", gs.Handle(sid, $"CREATE {pairs[k][0]} GUA"));
                    StringAssert.StartsWith("OK", gs.Handle(sid, $"PLAY {pairs[k][1]}"));
                    Stock(gs.GetCharacter(sid)!, vault: false);
                    StringAssert.StartsWith("OK", gs.Handle(sid, "SELECT"));
                    StringAssert.StartsWith("OK", gs.Handle(sid, $"PLAY {pairs[k][0]}"));
                    Stock(gs.GetCharacter(sid)!, vault: true);
                }
                Character Hero(int k) => gs.GetCharacter(k + 1)!;
                int town = Hero(0).MapId;
                var keeper = gs.Maps[town].Npcs.First(n => n.Role == "vault");
                void Place() { for (int k = 0; k < 2; k++) { var c = Hero(k); c.MapId = town; c.X = keeper.X + 1 + k * 0.5f; c.Z = keeper.Z + k * 0.5f; } }
                Place();
                (long, Dictionary<int, int>) Count()
                {
                    var online = new[] { Hero(0), Hero(1) };
                    var offline = Enumerable.Range(0, 2).Select(k => repo.Load(pairs[k][1 - playing[k]])!).ToArray();
                    return Totals(gs, online, offline);
                }
                var (gold0, items0) = Count();
                var rng = new Random(2027);
                var log = new List<string>();
                int switches = 0, relogs = 0;
                var script = new Queue<(int sid, Func<string> make)>();

                // Act + Assert: 20 000 linhas; 1 em 20 troca de herói (SELECT + PLAY) ou cai (Disconnect + AUTH + PLAY)
                for (int i = 0; i < 20000; i++)
                {
                    int k = rng.Next(2), sid = k + 1;
                    int roll = rng.Next(40);
                    if (script.Count == 0 && rng.Next(15) == 0) Episode(rng, script, n => Hero(n - 1));
                    string line;
                    if (script.Count > 0 && roll > 1 && rng.Next(5) != 0) { var (who, make) = script.Dequeue(); sid = who; k = who - 1; line = make(); }
                    else line = roll == 0 ? "SWITCH" : roll == 1 ? "QUIT" : Line(rng, gs, Hero(k), Hero(1 - k));
                    log.Add($"{sid}: {line}");
                    try
                    {
                        if (line == "SWITCH")
                        {
                            if (gs.Handle(sid, "SELECT").StartsWith("OK")) { playing[k] = 1 - playing[k]; switches++; }
                        }
                        else if (line == "QUIT") { gs.Disconnect(sid); if (gs.GetSession(sid) == null) gs.Handle(sid, $"AUTH {accounts[k]} segredo1"); }
                        else gs.Handle(sid, line);
                        gs.Tick(0.05f);
                        if (gs.GetCharacter(sid) == null && gs.GetSession(sid)?.Account != null)
                        { StringAssert.StartsWith("OK", gs.Handle(sid, "PLAY " + pairs[k][playing[k]]), "volta ao jogo"); relogs++; }
                    }
                    catch (Exception e) when (!(e is AssertionException)) { Assert.Fail($"{e.GetType().Name} em '{line}': {e.Message}"); }
                    if (gs.GetCharacter(1) == null || gs.GetCharacter(2) == null) continue;   // fechando depois de uma operação de ouro
                    Place();
                    var (gold, items) = Count();
                    string Last() => string.Join("\n", log.Skip(Math.Max(0, log.Count - 12)));
                    if (gold > gold0) Assert.Fail($"o ouro subiu de {gold0} para {gold} depois de:\n{Last()}");
                    foreach (var kv in items)
                        if (kv.Value > (items0.TryGetValue(kv.Key, out var before) ? before : 0))
                            Assert.Fail($"item {kv.Key} subiu de {(items0.TryGetValue(kv.Key, out var b) ? b : 0)} para {kv.Value} depois de:\n{Last()}");
                    gold0 = gold; items0 = items;
                }
                Assert.Greater(switches, 200, "trocou de herói de verdade");
                Assert.Greater(relogs, 400, "voltou ao jogo de verdade (troca e queda)");
            }
            finally { try { Directory.Delete(dir, true); } catch { } }
        }

        private static void Stock(Character c, bool vault)
        {
            c.Gold = 100_000;
            c.Inventory.TryAdd(new Item(ItemDatabase.HealthPotion) { Quantity = 20 }, out _);
            c.Inventory.TryAdd(new Item(ItemDatabase.RuneOfDawn), out _);
            c.Inventory.TryAdd(new Item(ItemDatabase.WarAxe, 3), out _);
            c.Inventory.TryAdd(new Item(ItemDatabase.ScaleHelm, 2), out _);
            if (vault) { c.Vault.AddGold(50_000, out _); c.Vault.Items.TryAdd(new Item(ItemDatabase.ManaPotion) { Quantity = 10 }, out _); }
        }

        private static void Run(GameServer gs, IGuildRepository guilds, bool relog, int lines)
        {
            // Arrange: dois heróis na vila e na mesma guilda, com ouro, pilhas, runa, arma e elmo
            StringAssert.StartsWith("OK", gs.Handle(1, "CREATE Ana GUA"));
            StringAssert.StartsWith("OK", gs.Handle(2, "CREATE Beto GUA"));
            var heroes = new[] { gs.GetCharacter(1)!, gs.GetCharacter(2)! };
            foreach (var c in heroes)
            {
                c.Gold = 100_000; c.Vault.AddGold(50_000, out _);
                var stack = new Item(ItemDatabase.HealthPotion) { Quantity = 20 };
                c.Inventory.TryAdd(stack, out _);
                for (int r = 0; r < 4; r++) c.Inventory.TryAdd(new Item(ItemDatabase.RuneOfDawn), out _);
                c.Inventory.TryAdd(new Item(ItemDatabase.RuneOfEclipse), out _);
                c.Inventory.TryAdd(new Item(ItemDatabase.VitalRune), out _);
                c.Inventory.TryAdd(new Item(ItemDatabase.WarAxe, 3), out _);
                c.Inventory.TryAdd(new Item(ItemDatabase.ScaleHelm, 2), out _);
                c.Vault.Items.TryAdd(new Item(ItemDatabase.ManaPotion) { Quantity = 10 }, out _);
            }
            var keeper = gs.Maps[heroes[0].MapId].Npcs.First(n => n.Role == "vault");
            var hadrik = gs.Maps[heroes[0].MapId].Npcs.First(n => n.Role == "guild");
            bool atGuild = false;
            void Place() { var n = atGuild ? hadrik : keeper; heroes[0].X = n.X + 1; heroes[0].Z = n.Z; heroes[1].X = n.X + 1.5f; heroes[1].Z = n.Z + 0.5f; }
            atGuild = true; Place();
            foreach (var c in heroes) while (c.Level < Guild.CreateMinLevel) c.GainExperience(1_000_000);
            StringAssert.StartsWith("OK", gs.Handle(1, "GUILD CREATE Lobos"));
            StringAssert.StartsWith("OK", gs.Handle(1, "GUILD INVITE Beto"));
            StringAssert.StartsWith("OK", gs.Handle(2, "GUILD ACCEPT"));
            StringAssert.StartsWith("OK", gs.Handle(1, "GUILD DEPOSIT 10000"));
            Assert.AreEqual(10_000, GuildGold(guilds), "o cofre da guilda entra na conta");
            atGuild = false; Place();
            long GuildGold(IGuildRepository r) => r.LoadAllGuilds().Sum(g => g.VaultGold);
            var (gold0, items0) = Totals(gs, heroes);
            gold0 += GuildGold(guilds);
            var rng = new Random(2026);
            var log = new List<string>();

            // Act + Assert: linhas sorteadas, os dois ao lado da guardiã do baú; depois de cada uma, nada subiu
            string[] names = { "Ana", "Beto" };
            var script = new Queue<(int sid, Func<string> make)>();
            int trades = 0, buys = 0;
            for (int i = 0; i < lines; i++)
            {
                int sid = 1 + rng.Next(2);
                if (script.Count == 0 && rng.Next(15) == 0) Episode(rng, script, k => heroes[k - 1]);
                string line;
                if (script.Count > 0 && rng.Next(5) != 0) { var (who, make) = script.Dequeue(); sid = who; line = make(); }   // passo do roteiro
                else line = relog && rng.Next(25) == 0 ? (rng.Next(2) == 0 ? "QUIT" : "SELECT") : Line(rng, gs, heroes[sid - 1], heroes[2 - sid]);   // interferência
                if (rng.Next(12) == 0)
                {   // cofre da guilda; quase sempre fecha antes a troca e a loja, que bloqueiam o cofre
                    line = (rng.Next(2) == 0 ? "GUILD DEPOSIT " : "GUILD WITHDRAW ") + (rng.Next(4) == 0 ? Amounts[rng.Next(Amounts.Length)] : (1 + rng.Next(30000)).ToString());
                    if (rng.Next(4) != 0) { gs.Handle(sid, "TRADE CANCEL"); gs.Handle(sid, "SHOP CLOSE"); log.Add($"{sid}: TRADE CANCEL + SHOP CLOSE"); }
                }
                atGuild = line.StartsWith("GUILD") || (atGuild && rng.Next(3) == 0); Place();
                log.Add($"{sid}: {line}");
                try
                {
                    if (line == "QUIT") gs.Disconnect(sid);
                    else
                    {
                        var r = gs.Handle(sid, line);
                        if (r == "OK troca concluída") trades++;
                        if (line.StartsWith("SHOP BUY") && r.StartsWith("OK")) buys++;
                    }
                    gs.Tick(0.05f);
                    if (gs.GetCharacter(sid) == null) StringAssert.StartsWith("OK", gs.Handle(sid, "LOGIN " + names[sid - 1]), "volta ao jogo");
                }
                catch (Exception e) when (!(e is AssertionException)) { Assert.Fail($"{e.GetType().Name} em '{line}': {e.Message}"); }
                heroes = new[] { gs.GetCharacter(1)!, gs.GetCharacter(2)! };
                Place();
                var (gold, items) = Totals(gs, heroes);
                gold += GuildGold(guilds);
                string Last() => string.Join("\n", log.Skip(Math.Max(0, log.Count - 12)));
                if (gold > gold0) Assert.Fail($"o ouro subiu de {gold0} para {gold} depois de:\n{Last()}");
                foreach (var kv in items)
                    if (kv.Value > (items0.TryGetValue(kv.Key, out var before) ? before : 0))
                        Assert.Fail($"item {kv.Key} subiu de {(items0.TryGetValue(kv.Key, out var b) ? b : 0)} para {kv.Value} depois de:\n{Last()}");
                gold0 = gold; items0 = items;   // o que sumiu do chão não volta a contar
            }
            Assert.Greater(trades, lines / 1000, "trocas chegaram ao fim de verdade");
            Assert.Greater(buys, lines / 1000, "compras na loja chegaram ao fim de verdade");
        }

        // Roteiro de uma troca completa ou de uma compra na loja; as linhas são montadas na hora (casas de verdade naquele momento)
        // e o laço mistura interferência entre os passos.
        private static void Episode(Random rng, Queue<(int, Func<string>)> script, Func<int, Character> hero)
        {
            int a = 1 + rng.Next(2), b = 3 - a;
            Character A() => hero(a);
            Character B() => hero(b);
            string Slot(Character c) { var l = c.Inventory.Items().Select(x => x.slot).ToList(); return l.Count == 0 ? "0" : l[rng.Next(l.Count)].ToString(); }
            foreach (var who in new[] { a, b }) { script.Enqueue((who, () => "TRADE CANCEL")); script.Enqueue((who, () => "SHOP CLOSE")); }
            if (rng.Next(2) == 0)
            {
                script.Enqueue((a, () => "TRADE " + B().Name));
                script.Enqueue((b, () => "TRADE ACCEPT"));
                for (int n = rng.Next(3); n >= 0; n--) script.Enqueue((a, () => "TRADE ADD " + Slot(A())));
                for (int n = rng.Next(3); n >= 0; n--) script.Enqueue((b, () => "TRADE ADD " + Slot(B())));
                if (rng.Next(2) == 0) script.Enqueue((a, () => "TRADE GOLD " + (1 + rng.Next(5000))));
                script.Enqueue((a, () => "TRADE LOCK")); script.Enqueue((b, () => "TRADE LOCK"));
                script.Enqueue((a, () => "TRADE CONFIRM")); script.Enqueue((b, () => "TRADE CONFIRM"));
            }
            else
            {
                string slot = "0", price = rng.Next(2) == 0 ? "100" : "5000", runes = new[] { "", "", " 1 aurora", " 1 aurora 1 eclipse" }[rng.Next(4)];
                script.Enqueue((a, () => { slot = Slot(A()); return $"SHOP ADD {slot} {price}{runes}"; }));
                script.Enqueue((a, () => "SHOP OPEN Barraca"));
                RunePrice.TryParse(runes, out var rp, out _);   // a compra repete o preço no formato do protocolo, como o cliente
                var proto = rp.ToProtocol();
                script.Enqueue((b, () => $"SHOP BUY {A().Name} {slot} {price}{(proto == "" ? "" : " " + proto)}"));
            }
        }

        // Ouro dos heróis e dos baús; itens por definição (pilha conta a quantidade) no inventário, baú, equipamento e chão.
        private static (long gold, Dictionary<int, int> items) Totals(GameServer gs, Character[] heroes, Character[]? offline = null)
        {
            long gold = 0;
            var items = new Dictionary<int, int>();
            var seen = new HashSet<Item>(SameObject.Instance);
            void Count(Item it, string where)
            {
                if (!seen.Add(it)) Assert.Fail($"o mesmo item ({it.Def.Name}) está em dois lugares ({where})");
                items[it.Def.Id] = (items.TryGetValue(it.Def.Id, out var n) ? n : 0) + it.Quantity;
            }
            foreach (var c in heroes)
            {
                gold += c.Gold + c.Vault.Gold;
                foreach (var (_, it) in c.Inventory.Items()) Count(it, $"inventário de {c.Name}");
                foreach (var (_, it) in c.Vault.Items.Items()) Count(it, $"baú de {c.Name}");
                foreach (var it in c.Equipment.Values) Count(it, $"equipamento de {c.Name}");
            }
            foreach (var c in offline ?? Array.Empty<Character>())   // herói fora do jogo, lido do disco: o baú é o da conta (já contado)
            {
                gold += c.Gold;
                foreach (var (_, it) in c.Inventory.Items()) Count(it, $"inventário de {c.Name} (gravado)");
                foreach (var it in c.Equipment.Values) Count(it, $"equipamento de {c.Name} (gravado)");
            }
            foreach (var g in gs.GroundItems.Values) Count(g.Item, "chão");
            return (gold, items);
        }
    
        /// <summary>Compara por objeto (o ReferenceEqualityComparer do .NET 5 não existe no .NET Standard 2.1 do Unity).</summary>
        private sealed class SameObject : IEqualityComparer<Item>
        {
            public static readonly SameObject Instance = new SameObject();
            public bool Equals(Item? a, Item? b) => ReferenceEquals(a, b);
            public int GetHashCode(Item it) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(it);
        }
    }
}
