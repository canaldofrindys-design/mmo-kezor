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
        };
        private static readonly string[] Args =
        {
            "-1", "0", "1", "2", "3", "7", "63", "64", "119", "999", "-100000", "2147483647", "-2147483648", "9223372036854775807",
            "99999999999999999999", "NaN", "Infinity", "-0", "1e9", "abc", "0,0", "1,2,3", ",", ";", "|", "@S", "Ana", "Beto", "ana",
            "STR", "VIT", "RightHand", "Helm", "Mount", "OPEN", "ADD", "BUY", "VIEW", "CREATE", "INVITE", "ACCEPT", "LEAVE", "KICK",
            "CONFIRM", "LOCK", "GOLD", "GUA", "ARC", "PAT", "é", "x".PadRight(300, 'x'),
        };

        [Test]
        public void HostileCommands_NeverThrowOutOfHandle()
        {
            // Arrange: dois heróis na vila, com ouro e alguns itens
            var gs = new GameServer(new SystemRandom(9), options: new ServerOptions { EventFirstDelay = 99999, AutosaveSeconds = 0 });
            StringAssert.StartsWith("OK", gs.Handle(1, "CREATE Ana GUA"));
            StringAssert.StartsWith("OK", gs.Handle(2, "CREATE Beto ARC"));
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
    }
}
