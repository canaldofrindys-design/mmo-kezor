using System;
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.Server;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>Crafting por receitas (design/gdd/crafting.md, Direção 2.0).</summary>
    public class CraftingTests
    {
        private static Character Crafter(Race race = Race.Human, CharacterClass cls = CharacterClass.Warden)
        {
            var c = new Character(1, "Ferreiro", cls, race) { Gold = 10_000_000 };
            while (c.Inventory.Items().Any()) c.Inventory.Remove(c.Inventory.Items().First().slot);
            return c;
        }

        private static void Give(Character c, ItemDefinition d, int qty) => Assert.IsTrue(c.Inventory.TryAdd(new Item(d) { Quantity = qty }, out _));

        [Test]
        public void CatalogHasBaseRecipesAndOneRecipePerMidGear()
        {
            Assert.IsNotNull(CraftingCatalog.Get(1));
            Assert.AreEqual(CraftingCatalog.All.Count, CraftingCatalog.All.Select(r => r.Id).Distinct().Count());
            var gear = CraftingCatalog.All.Where(r => r.IsGear).ToList();
            Assert.Greater(gear.Count, 20);   // só o equipamento do Guardião Rúnico (classe única desde 2026-12-10)
            Assert.IsTrue(gear.All(r => r.Result.DropLevel >= 15 && r.Result.DropLevel <= 65 && !r.Result.Epic));
            Assert.IsTrue(gear.All(r => r.SuccessPercent >= 55 && r.SuccessPercent <= 90));
            // mais alto pede mais ofício
            Assert.IsTrue(gear.Where(r => r.Result.DropLevel > 45).All(r => r.MinTier == 2));
        }

        [Test]
        public void RefiningIsSureAndConsumesMaterialsAndGold()
        {
            var c = Crafter();
            Give(c, ItemDatabase.BlackIronOre, 9);
            var r = CraftingCatalog.Get(1)!;
            Assert.AreEqual("", Crafting.Check(c, r, 2));
            StringAssert.Contains("faltam", Crafting.Check(c, r, 3));
            long gold = c.Gold;
            var made = Crafting.Craft(c, r, 2, new SystemRandom(1), out int ok);
            Assert.AreEqual(2, ok);
            Assert.AreEqual(2, Crafting.Count(c, ItemDatabase.RuneSteelIngot));
            Assert.AreEqual(1, Crafting.Count(c, ItemDatabase.BlackIronOre));
            Assert.AreEqual(gold - 2 * r.GoldCost, c.Gold);
        }

        [Test]
        public void GearCanFailAndFailureConsumesEverything()
        {
            var c = Crafter();
            c.RestoreProgress(30, 0, 0, 0);
            var r = CraftingCatalog.All.First(x => x.IsGear && x.MinTier == 0 && x.SuccessPercent < 100);
            foreach (var (item, qty) in r.Inputs) Give(c, item, qty);
            var made = Crafting.Craft(c, r, 1, new FixedRandom(99), out int ok);   // rolagem 99: falha
            Assert.AreEqual(0, ok);
            Assert.IsEmpty(made);
            foreach (var (item, _) in r.Inputs) Assert.AreEqual(0, Crafting.Count(c, item));
            // e com rolagem 0 dá certo (e sai obra-prima: 0 < 10%)
            foreach (var (item, qty) in r.Inputs) Give(c, item, qty);
            made = Crafting.Craft(c, r, 1, new FixedRandom(0), out ok);
            Assert.AreEqual(1, ok);
            Assert.AreEqual(r.Result, made[0].Def);
            Assert.IsTrue(made[0].Luck, "obra-prima");
        }

        [Test]
        public void RochanGetsTheCraftBonusAndTiersGateRecipes()
        {
            var r = CraftingCatalog.All.First(x => x.IsGear && x.MinTier == 2);
            var human = Crafter(Race.Human);
            var rochan = Crafter(Race.Rochan);
            Assert.AreEqual(r.SuccessPercent + 10, Crafting.ChanceFor(rochan, r));
            Assert.AreEqual(r.SuccessPercent, Crafting.ChanceFor(human, r));
            foreach (var (item, qty) in r.Inputs) Give(rochan, item, qty);
            StringAssert.Contains("2º ofício", Crafting.Check(rochan, r, 1));
            rochan.RestoreProgress(50, 0, 0, 0);
            Assert.AreEqual("", rochan.ChangeProfession(ProfessionCatalog.IdOf(CharacterClass.Warden, 1, 1)));
            Assert.AreEqual("", rochan.ChangeProfession(ProfessionCatalog.IdOf(CharacterClass.Warden, 1, 2)));
            Assert.AreEqual("", Crafting.Check(rochan, r, 1));
            StringAssert.Contains("um de cada vez", Crafting.Check(rochan, r, 2));
        }

        [Test]
        public void MonstersDropMaterialsOfTheirLevel()
        {
            var low = MonsterCatalog.All.First(m => m.Level < 20 && !m.Boss);
            int found = 0;
            for (int seed = 0; seed < 400; seed++)
                foreach (var it in DropSystem.Roll(low, new SystemRandom(seed)))
                    if (ItemDatabase.CraftDrops.Contains(it.Def)) { found++; Assert.LessOrEqual(it.Def.DropLevel, low.Level); }
            Assert.Greater(found, 20, "cerca de 15% dos abates");
        }

        [Test]
        public void CraftMasterStandsOnFreeGroundInsideTown()
        {
            var vale = MapDefinition.Get(MapDefinition.ValeId);
            var npc = vale.Npcs.Single(n => n.Role == "craft");
            Assert.IsFalse(vale.IsBlocked(npc.X, npc.Z), "a Mestra não pode ficar dentro de um prédio");
            Assert.IsTrue(vale.InSafeZone(npc.X, npc.Z), "a bancada fica na vila (CRAFT MAKE pede a vila)");
            Assert.AreEqual(vale.Npcs.Count, vale.Npcs.Select(n => n.Id).Distinct().Count());
        }

        [Test]
        public void CraftBenchSitsBehindTheMasterWithoutTouchingOtherObstacles()
        {
            var vale = MapDefinition.Get(MapDefinition.ValeId);
            var npc = vale.Npcs.Single(n => n.Role == "craft");
            float bx = MapDefinition.CraftBenchX, bz = MapDefinition.CraftBenchZ;
            Assert.IsTrue(vale.IsBlocked(bx, bz), "a bancada bloqueia a passagem");
            Assert.IsTrue(vale.InSafeZone(bx, bz));
            float d = MathK.Dist(npc.X, npc.Z, bx, bz);
            Assert.That(d, Is.InRange(MapDefinition.CraftBenchRadius + 0.5f, 2.5f), "perto da Mestra, sem engolir ela");
            float center = MapDefinition.ValeCenter;
            Assert.Greater(MathK.Dist(center, center, bx, bz), MathK.Dist(center, center, npc.X, npc.Z), "a bancada fica atrás, do lado de fora");
            var others = vale.Obstacles.Where(o => !(Math.Abs(o.X - bx) < 1e-3f && Math.Abs(o.Z - bz) < 1e-3f));
            foreach (var o in others)
                Assert.Greater(MathK.Dist(o.X, o.Z, bx, bz), o.R + MapDefinition.CraftBenchRadius - 0.05f, "não encosta em outro obstáculo");
        }

        [Test]
        public void CraftCommandNeedsTownAndReportsFailure()
        {
            var gs = new GameServer(new SystemRandom(2), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999 });
            gs.Handle(1, "CREATE Artesao GUA ROC");
            var c = gs.GetCharacter(1)!;
            c.Inventory.TryAdd(new Item(ItemDatabase.BlackIronOre) { Quantity = 4 }, out _);
            StringAssert.StartsWith("OK receitas", gs.Handle(1, "CRAFT LIST"));
            StringAssert.Contains("pronto", gs.Handle(1, "CRAFT INFO 1"));
            float x = c.X, z = c.Z;
            c.X = 5; c.Z = 5;
            StringAssert.StartsWith("ERR", gs.Handle(1, "CRAFT MAKE 1"));
            c.X = x; c.Z = z;
            StringAssert.StartsWith("OK criado", gs.Handle(1, "CRAFT MAKE 1"));
            Assert.AreEqual(1, Crafting.Count(c, ItemDatabase.RuneSteelIngot));
            StringAssert.StartsWith("ERR", gs.Handle(1, "CRAFT MAKE 999999"));
        }
    }
}
