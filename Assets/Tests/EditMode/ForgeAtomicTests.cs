// Story: production/epics/itens-runas-forja/story-004-forja-atomica.md
// A Forja só mexe no herói (ouro, itens consumidos e item resultante), e o herói é gravado numa linha só: a próxima gravação leva as
// três mudanças juntas, e uma gravação que falha não deixa nenhuma no banco.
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
    public class ForgeAtomicTests
    {
        /// <summary>Guarda o herói como JSON (cópia, não o mesmo objeto) e conta as gravações; pode falhar de propósito.</summary>
        private sealed class JsonRepo : ICharacterRepository
        {
            private readonly Dictionary<string, string> _db = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            public int Saves;
            public bool Fail;
            public Character? Load(string name) =>
                _db.TryGetValue(name, out var j) && MiniJson.Read(j) is IDictionary<string, object?> o ? SaveData.CharacterFromJson(o, 99) : null;
            public void Save(Character c)
            {
                if (Fail) throw new InvalidOperationException("banco caiu");
                Saves++;
                _db[c.Name] = MiniJson.Write(SaveData.CharacterToJson(c, includeVault: true), pretty: false);
            }
        }

        private static (GameServer gs, JsonRepo repo, Character c, int w, int b, int s, int ch) Smith(int roll)
        {
            var repo = new JsonRepo();
            var gs = new GameServer(new FixedRandom(roll), repo, new ServerOptions { EventFirstDelay = 99999, AutosaveSeconds = 0 });
            gs.Handle(1, "CREATE Smith GUA");
            var c = gs.GetCharacter(1)!;
            c.Gold = 100_000_000;
            c.Inventory.TryAdd(new Item(ItemDatabase.StormBlade, 9), out var w);
            c.Inventory.TryAdd(new Item(ItemDatabase.RuneOfDawn), out var b);
            c.Inventory.TryAdd(new Item(ItemDatabase.RuneOfEclipse), out var s);
            c.Inventory.TryAdd(new Item(ItemDatabase.VortexCrystal), out var ch);
            repo.Save(c);   // estado de antes da Forja no banco
            repo.Saves = 0;
            return (gs, repo, c, w, b, s, ch);
        }

        private static int Count(Character c, ItemDefinition d) => Enumerable.Range(0, c.Inventory.Capacity).Count(i => c.Inventory.Get(i)?.Def == d);

        [TestCase(0, "OK")]
        [TestCase(99, "FAIL")]
        public void Forge_NextSaveCarriesGoldConsumedAndResultTogether(int roll, string expected)
        {
            // Arrange
            var (gs, repo, c, w, b, s, ch) = Smith(roll);

            // Act: a Forja não grava sozinha; a gravação seguinte (sair) leva tudo
            StringAssert.StartsWith(expected, gs.Handle(1, $"FORGE {w},{b},{s},{ch}"));
            Assert.AreEqual(0, repo.Saves, "a Forja não grava no meio");
            long gold = c.Gold; int blades = Count(c, ItemDatabase.StormBlade), dawn = Count(c, ItemDatabase.RuneOfDawn);
            int level = c.Inventory.Get(w)?.Level ?? -1;
            gs.Disconnect(1);

            // Assert: uma gravação e o salvo é igual ao herói depois da Forja
            Assert.AreEqual(1, repo.Saves);
            var saved = repo.Load("Smith")!;
            Assert.AreEqual(gold, saved.Gold);
            Assert.Less(saved.Gold, 100_000_000L, "o custo saiu");
            Assert.AreEqual(blades, Count(saved, ItemDatabase.StormBlade));
            Assert.AreEqual(dawn, Count(saved, ItemDatabase.RuneOfDawn));
            Assert.AreEqual(0, Count(saved, ItemDatabase.VortexCrystal), "os ingredientes saíram");
            Assert.AreEqual(level, saved.Inventory.Get(w)?.Level ?? -1);
        }

        [Test]
        public void Forge_SaveFails_DatabaseKeepsEverythingAsBefore()
        {
            // Arrange
            var (gs, repo, c, w, b, s, ch) = Smith(0);
            StringAssert.StartsWith("OK", gs.Handle(1, $"FORGE {w},{b},{s},{ch}"));
            repo.Fail = true;

            // Act: a gravação falha (o servidor registra e segue)
            gs.Disconnect(1);

            // Assert: nem o ouro, nem os ingredientes, nem o item novo mudaram no banco
            repo.Fail = false;
            var saved = repo.Load("Smith")!;
            Assert.AreEqual(100_000_000L, saved.Gold);
            Assert.AreEqual(1, Count(saved, ItemDatabase.VortexCrystal));
            Assert.AreEqual(1, Count(saved, ItemDatabase.RuneOfDawn));
            Assert.AreEqual(9, saved.Inventory.Get(w)!.Level);
        }
    }
}
