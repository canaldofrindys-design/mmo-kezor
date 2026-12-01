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
        /// <summary>Mochila cheia: só o equipamento, as penas e a runa da receita, e poções em todas as outras casas.</summary>
        private static (GameServer gs, Character c, string slots) FullBagWings()
        {
            var gs = new GameServer(new FixedRandom(0), new JsonRepo(), new ServerOptions { EventFirstDelay = 99999, AutosaveSeconds = 0 });
            gs.Handle(1, "CREATE Smith GUA");
            var c = gs.GetCharacter(1)!;
            c.Gold = 100_000_000;
            foreach (var (slot, _) in c.Inventory.Items().ToList()) c.Inventory.Remove(slot);
            Assert.IsTrue(c.Inventory.Put(0, new Item(ItemDatabase.StormBlade, 9)));
            Assert.IsTrue(c.Inventory.Put(1, new Item(ItemDatabase.EmberFeather) { Quantity = WingsRecipe.Feathers[1] }));
            Assert.IsTrue(c.Inventory.Put(2, new Item(ItemDatabase.RuneOfDawn)));
            for (int i = 0; i < c.Inventory.Capacity; i++) if (c.Inventory.AnchorAt(i) < 0) c.Inventory.Put(i, new Item(ItemDatabase.HealthPotion));
            Assert.AreEqual(0, c.Inventory.FreeSlots);
            return (gs, c, "0,1,2");
        }

        [Test]
        public void Forge_NewItemDoesNotFitInTheBag_IsRefusedAndNothingIsSpent()
        {
            // Arrange: as asas (3×2) não cabem no lugar da espada (1×4), das penas e da runa
            var (gs, c, slots) = FullBagWings();
            long gold = c.Gold;

            // Act
            var r = gs.Handle(1, $"FORGE {slots}");

            // Assert: recusado antes de cobrar; nada some
            StringAssert.StartsWith("ERR", r);
            StringAssert.Contains("espaço", r);
            Assert.AreEqual(gold, c.Gold);
            Assert.AreEqual(ItemDatabase.StormBlade, c.Inventory.Get(0)!.Def);
            Assert.AreEqual(9, c.Inventory.Get(0)!.Level);
            Assert.AreEqual(WingsRecipe.Feathers[1], c.Inventory.Get(1)!.Quantity);
            Assert.AreEqual(ItemDatabase.RuneOfDawn, c.Inventory.Get(2)!.Def);
        }

        [Test]
        public void Forge_NewItemFitsAfterFreeingSpace_CreatesIt()
        {
            // Arrange: mesma mochila, com uma área 3×2 livre
            var (gs, c, slots) = FullBagWings();
            foreach (var cell in new[] { 5, 6, 7, 13, 14, 15 }) c.Inventory.Remove(c.Inventory.AnchorAt(cell));

            // Act
            StringAssert.StartsWith("OK", gs.Handle(1, $"FORGE {slots}"));

            // Assert
            Assert.AreEqual(1, Count(c, ItemDatabase.AshWings));
            Assert.AreEqual(0, Count(c, ItemDatabase.StormBlade));
        }
    }
}
