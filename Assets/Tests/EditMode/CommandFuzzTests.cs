// Segurança do protocolo (ADR-0004, "o servidor valida tudo"): nenhum comando com argumentos hostis pode lançar exceção para fora do
// Handle (no host isso derrubaria a linha do canal) nem deixar ouro, vida ou quantidade negativos.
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
    public class CommandFuzzTests
    {
        private static readonly string[] Words =
        {
            "ADD", "ASC", "ATTACK", "BUY", "DROP", "EQUIP", "FORGE", "FORGEPREVIEW", "GSAY", "GUILD", "IMOVE", "INV", "LOOK", "MOUNT",
            "MOVE", "ONLINE", "PARTY", "PICK", "QUICK", "RANKING", "REBIRTH", "REPAIR", "RUNE", "SAY", "SELL", "SHOP", "SKILL",
            "SKILLBAR", "STATS", "STOP", "TRADE", "UNEQUIP", "USE", "USEQ", "VAULT", "VCLOSE", "VGOLDIN", "VGOLDOUT", "VMOVE", "VPUT",
            "VTAKE", "W", "WARP", "WHISPER", "CHARS", "REFRESH", "HELP", "STATUS", "SELECT", "PLAY", "CREATE", "DELCHAR", "PASS", "RESUME",
            "ASAY", "MST", "SIEGE", "PING", "EVENTOS", "AGENDA", "RITMO",
        };
        private static readonly string[] Args =
        {
            "-1", "0", "1", "2", "3", "7", "63", "64", "119", "999", "-100000", "2147483647", "-2147483648", "9223372036854775807",
            "99999999999999999999", "NaN", "Infinity", "-0", "1e9", "abc", "0,0", "1,2,3", ",", ";", "|", "@S", "Ana", "Beto", "ana",
            "STR", "VIT", "RightHand", "Helm", "Mount", "OPEN", "ADD", "BUY", "VIEW", "CREATE", "INVITE", "ACCEPT", "LEAVE", "KICK",
            "CONFIRM", "LOCK", "GOLD", "GUA", "ARC", "PAT", "é", "x".PadRight(300, 'x'),
            // comandos novos (Maestria, cerco, ranking da Arena, mapas e eventos do roteiro)
            "INFO", "LEARN", "RESET", "REGISTER", "INSIGNIA", "LIST", "SEALER", "UPGRADE", "PORTAO", "ESTATUA", "VIDA", "DEFESA", "TAX",
            "SEAL", "STONE", "ARENA", "GERAL", "GUILDAS", "VIGILIA", "CATACUMBAS", "CIDADELA", "FORTALEZA", "VALE", "ZERAR",
        };

        [Test]
        public void HostileCommands_NeverThrowOutOfHandle()
        {
            // Arrange: dois heróis na vila, com ouro e alguns itens
            var gs = new GameServer(new SystemRandom(9), options: new ServerOptions { EventFirstDelay = 99999, AutosaveSeconds = 0 });
            StringAssert.StartsWith("OK", gs.Handle(1, "CREATE Ana GUA"));
            StringAssert.StartsWith("OK", gs.Handle(2, "CREATE Beto GUA"));
            var heroes = new[] { gs.GetCharacter(1)!, gs.GetCharacter(2)! };
            foreach (var c in heroes) { c.Gold = 1_000_000; c.Inventory.TryAdd(new Item(ItemDatabase.RuneOfDawn), out _); }
            heroes[1].X = heroes[0].X + 1; heroes[1].Z = heroes[0].Z;
            var rng = new Random(424242);
            var log = new List<string>();

            // Act + Assert: 20 000 linhas sorteadas
            for (int i = 0; i < 20000; i++)
            {
                int sid = 1 + rng.Next(2);
                int n = rng.Next(4);
                var line = Words[rng.Next(Words.Length)] + string.Concat(Enumerable.Range(0, n).Select(_ => " " + Args[rng.Next(Args.Length)]));
                log.Add($"{sid}: {line}");
                try { gs.Handle(sid, line); gs.Tick(0.05f); }
                catch (Exception e) { Assert.Fail($"{e.GetType().Name} em '{line}': {e.Message}\n{e.StackTrace}\n" + string.Join("\n", log.Skip(Math.Max(0, log.Count - 8)))); }
                foreach (var c in heroes)
                {
                    if (c.Gold < 0 || c.Vault.Gold < 0) Assert.Fail($"ouro negativo depois de '{line}'");
                    foreach (var (_, it) in c.Inventory.Items()) if (it.Quantity <= 0) Assert.Fail($"quantidade {it.Quantity} depois de '{line}'");
                }
                // herói apagado ou de volta à seleção: entra de novo para seguir mexendo
                for (int k = 0; k < 2; k++)
                    if (gs.GetCharacter(k + 1) == null) { gs.Handle(k + 1, $"CREATE {(k == 0 ? "Ana" : "Beto")} GUA"); gs.Handle(k + 1, $"LOGIN {(k == 0 ? "Ana" : "Beto")}"); }
                heroes = new[] { gs.GetCharacter(1) ?? heroes[0], gs.GetCharacter(2) ?? heroes[1] };
            }
        }
        [Test]
        public void HostileCommands_AtLevel400WithAscensionAndGm_NeverThrowOutOfHandle()
        {
            // Arrange: heróis no 400 com Ascensão (Árvore e Maestria liberadas) e GM ligado, para os caminhos que o nível 1 não alcança
            var gs = new GameServer(new SystemRandom(11), options: new ServerOptions { EventFirstDelay = 99999, AutosaveSeconds = 0, AllowGm = true });
            StringAssert.StartsWith("OK", gs.Handle(1, "CREATE Ana GUA"));
            StringAssert.StartsWith("OK", gs.Handle(2, "CREATE Beto GUA"));
            void Raise(int sid) { gs.Handle(sid, "GM LEVEL 400"); gs.Handle(sid, "GM ASC 120"); gs.GetCharacter(sid)!.Gold = 500_000_000; }
            Raise(1); Raise(2);
            Assert.AreEqual(Character.MaxLevel, gs.GetCharacter(1)!.Level);
            var words = Words.Concat(new[] { "GM" }).ToArray();
            var rng = new Random(77);

            // Act + Assert: 8 000 linhas; GM pode tudo, mas nada pode lançar exceção nem deixar ouro negativo
            for (int i = 0; i < 8000; i++)
            {
                int sid = 1 + rng.Next(2);
                var line = words[rng.Next(words.Length)] + string.Concat(Enumerable.Range(0, rng.Next(4)).Select(_ => " " + Args[rng.Next(Args.Length)]));
                try { gs.Handle(sid, line); gs.Tick(0.05f); }
                catch (Exception e) { Assert.Fail($"{e.GetType().Name} em '{line}': {e.Message}\n{e.StackTrace}"); }
                for (int k = 1; k <= 2; k++)
                {
                    var c = gs.GetCharacter(k);
                    if (c == null) { gs.Handle(k, $"CREATE {(k == 1 ? "Ana" : "Beto")} GUA"); gs.Handle(k, $"LOGIN {(k == 1 ? "Ana" : "Beto")}"); if (gs.GetCharacter(k) != null) Raise(k); continue; }
                    if (c.Gold < 0 || c.Vault.Gold < 0) Assert.Fail($"ouro negativo depois de '{line}'");
                    if (c.Ascension.Mastery.Values.Any(r => r < 0 || r > SkillMastery.MaxRank)) Assert.Fail($"rank de Maestria fora de 0–20 depois de '{line}'");
                }
            }
        }

        [Test]
        public void HostileCommands_DuringArenaVigilAndRift_NeverThrowOutOfHandle()
        {
            // Arrange: três heróis no 400 com GM; a Arena começa com os três, a Vigília e a Fenda abertas ao mesmo tempo
            var gs = new GameServer(new SystemRandom(13), options: new ServerOptions { EventFirstDelay = 99999, AutosaveSeconds = 0, AllowGm = true });
            string[] names = { "Ana", "Beto", "Caio" };
            void Raise(int sid) { gs.Handle(sid, "GM LEVEL 400"); gs.GetCharacter(sid)!.Gold = 500_000_000; }
            for (int k = 1; k <= 3; k++) { StringAssert.StartsWith("OK", gs.Handle(k, $"CREATE {names[k - 1]} GUA")); Raise(k); }
            StringAssert.StartsWith("OK", gs.Handle(1, "GM ARENA"));
            for (int k = 1; k <= 3; k++) StringAssert.StartsWith("OK", gs.Handle(k, "WARP ARENA"));
            StringAssert.StartsWith("OK", gs.Handle(1, "GM ARENA"));
            Assert.IsTrue(gs.ArenaInRound, "a Arena começou");
            gs.Handle(1, "GM VIGIL"); gs.Handle(1, "GM RIFT");
            var words = Words.Concat(new[] { "GM", "WARP", "ATTACK", "SKILL" }).ToArray();
            var extra = Args.Concat(new[] { "ARENA", "VIGILIA", "ESCARPA", "RIFT", "VIGIL", "EVENT" }).ToArray();
            var rng = new Random(31337);

            // Act + Assert: 10 000 linhas com os eventos andando; nada lança exceção nem deixa ouro ou vida negativos
            for (int i = 0; i < 10000; i++)
            {
                int sid = 1 + rng.Next(3);
                string line;
                if (rng.Next(3) == 0 && gs.Monsters.Count > 0)
                {   // golpe num alvo de verdade (monstro ou outro herói), para os caminhos de morte dos eventos
                    var ids = gs.Monsters.Keys.Concat(Enumerable.Range(1, 3).Select(k => gs.GetCharacter(k)?.Id ?? 0)).ToList();
                    line = (rng.Next(2) == 0 ? "ATTACK " : "SKILL " + rng.Next(60) + " ") + ids[rng.Next(ids.Count)];
                }
                else line = words[rng.Next(words.Length)] + string.Concat(Enumerable.Range(0, rng.Next(4)).Select(_ => " " + extra[rng.Next(extra.Length)]));
                try { gs.Handle(sid, line); gs.Tick(0.05f); }
                catch (Exception e) { Assert.Fail($"{e.GetType().Name} em '{line}': {e.Message}\n{e.StackTrace}"); }
                for (int k = 1; k <= 3; k++)
                {
                    var c = gs.GetCharacter(k);
                    if (c == null) { gs.Handle(k, $"CREATE {names[k - 1]} GUA"); gs.Handle(k, $"LOGIN {names[k - 1]}"); if (gs.GetCharacter(k) != null) Raise(k); continue; }
                    if (c.Gold < 0 || c.Vault.Gold < 0) Assert.Fail($"ouro negativo depois de '{line}'");
                    if (c.Hp < 0 || c.Hp > c.MaxHp) Assert.Fail($"vida {c.Hp}/{c.MaxHp} depois de '{line}'");
                }
            }
        }
    }
}
