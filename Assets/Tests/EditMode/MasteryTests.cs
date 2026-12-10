using System.Collections.Generic;
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Combat;
using Kezor.Core.Net;
using Kezor.Core.Server;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>Maestria de skills (design/gdd/master-skills.md): pontos do nível de Ascensão, custo por faixa e efeito nas skills.</summary>
    public class MasteryTests
    {
        private static GameServer Server() => new GameServer(new SystemRandom(4), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999 });

        private static Character Ascended(CharacterClass cls, int ascLevel)
        {
            var c = new Character(1, "Mestre", cls);
            c.Ascension.Unlocked = true; c.Ascension.Level = ascLevel;
            return c;
        }

        [Test]
        public void RankCostGrowsEveryFiveRanksAndTwentyCostsFifty()
        {
            Assert.AreEqual(new[] { 1, 1, 1, 1, 1, 2, 2, 2, 2, 2, 3, 3, 3, 3, 3, 4, 4, 4, 4, 4 }, Enumerable.Range(1, 20).Select(SkillMastery.CostOf).ToArray());
            Assert.AreEqual(50, SkillMastery.TotalCost(SkillMastery.MaxRank));
            Assert.AreEqual(15, SkillMastery.TotalCost(10));
            Assert.AreEqual(4, AscensionTree.MaxLevel / SkillMastery.TotalCost(SkillMastery.MaxRank), "os 200 pontos dominam 4 skills");
        }

        [Test]
        public void MasteryPointsComeFromTheAscensionLevelAndAreSeparateFromTheTree()
        {
            var c = Ascended(CharacterClass.Warden, 10);
            for (int i = 0; i < 5; i++) Assert.IsTrue(c.Ascension.Learn(c.Class, 1000, out _));
            Assert.AreEqual(5, c.Ascension.Points);
            Assert.AreEqual(10, c.Ascension.MasteryPoints, "gastar na Árvore não tira da Maestria");
            for (int i = 0; i < 5; i++) Assert.IsTrue(c.Ascension.LearnMastery(c, 1, out var e), e);   // Corte Rúnico (inata)
            Assert.AreEqual(5, c.Ascension.MasteryPoints);
            Assert.AreEqual(5, c.Ascension.Points, "e vice-versa");
            for (int i = 0; i < 2; i++) Assert.IsTrue(c.Ascension.LearnMastery(c, 1, out _));   // ranks 6 e 7 custam 2
            Assert.AreEqual(1, c.Ascension.MasteryPoints);
            Assert.IsFalse(c.Ascension.LearnMastery(c, 1, out var err));
            StringAssert.Contains("pede 2", err);
        }

        [Test]
        public void OnlyKnownSkillsOfTheClassAfterTheUnlock()
        {
            var locked = new Character(1, "Novato", CharacterClass.Warden);
            Assert.IsFalse(locked.Ascension.LearnMastery(locked, 1, out var e0)); StringAssert.Contains("nível 400", e0);
            var c = Ascended(CharacterClass.Warden, 50);
            Assert.IsFalse(c.Ascension.LearnMastery(c, 2, out var e1), "Ciclone de Aço é de livro e não foi aprendida"); StringAssert.Contains("aprenda", e1);
            Assert.IsFalse(c.Ascension.LearnMastery(c, 0, out _), "o ataque básico não tem Maestria");
            c.LearnedSkills.Add(2);
            Assert.IsTrue(c.Ascension.LearnMastery(c, 2, out _));
            for (int i = 1; i < SkillMastery.MaxRank; i++) Assert.IsTrue(c.Ascension.LearnMastery(c, 2, out _));
            Assert.IsFalse(c.Ascension.LearnMastery(c, 2, out var e3)); StringAssert.Contains("máximo", e3);
        }

        [Test]
        public void ManaCostDropsOnePercentPerRank()
        {
            var c = Ascended(CharacterClass.Warden, 50);
            var cyclone = SkillCatalog.Find(2)!;   // Ciclone de Aço, 10 de mana
            c.LearnedSkills.Add(2);
            Assert.AreEqual(10, c.ManaCostOf(cyclone));
            for (int i = 0; i < 10; i++) c.Ascension.LearnMastery(c, 2, out _);
            Assert.AreEqual(9, c.ManaCostOf(cyclone));
        }

        [Test]
        public void DamageRisesTwoPercentPerRankOnTheSameRoll()
        {
            var c = Ascended(CharacterClass.Warden, 50);
            var skill = SkillCatalog.Find(1)!;
            c.Stats = new Attributes { Strength = 2000, Agility = 800, Vitality = 100, Energy = 100 };
            var target = new Monster(9, MonsterCatalog.All.Where(m => !m.Boss).OrderBy(m => m.Level).First(), 10, 10);
            int Hit(int seed) { target.Hp = 1_000_000; return CombatResolver.Resolve(c, target, skill, new SystemRandom(seed)).Damage; }
            int seedHit = Enumerable.Range(1, 200).First(sd => Hit(sd) > 50);
            int before = Hit(seedHit);
            for (int i = 0; i < 10; i++) c.Ascension.LearnMastery(c, 1, out _);
            int after = Hit(seedHit);
            Assert.AreEqual(before * 1.2, after, before * 0.012 + 1, "rank 10: +20% no mesmo sorteio");
        }

        [Test]
        public void ProtocolPersistenceAndRespec()
        {
            var gs = Server();
            gs.Handle(1, "CREATE Mestra GUA");
            var c = gs.GetCharacter(1)!;
            StringAssert.StartsWith("ERR", gs.Handle(1, "MST LEARN 1"), "trancada antes do 400");
            gs.Handle(1, "GM LEVEL 400"); gs.Handle(1, "GM ASC 12");
            for (int i = 0; i < 7; i++) StringAssert.StartsWith("OK", gs.Handle(1, "MST LEARN 1"));   // 5×1 + 2×2 = 9
            StringAssert.Contains("Corte Rúnico 7/20", gs.Handle(1, "MST INFO"));
            var view = new ClientState();
            gs.Tick(0.2f);
            foreach (var l in gs.DrainOutbox(1)!) view.Process(l);
            Assert.AreEqual(3, view.MasteryPoints);
            Assert.AreEqual(7, view.MasteryRanks[1]);
            Assert.AreEqual(12, view.AscPoints, "a Árvore continua com os seus 12");
            var back = SaveData.CharacterFromJson((IDictionary<string, object?>)MiniJson.Read(MiniJson.Write(SaveData.CharacterToJson(c, includeVault: false)))!, 2);
            Assert.AreEqual(7, back.Ascension.MasteryRank(1));
            c.Gold = 0;
            StringAssert.Contains("ouro insuficiente", gs.Handle(1, "MST RESET"));
            c.Gold = AscensionTree.ResetCost(9);
            StringAssert.StartsWith("OK", gs.Handle(1, "MST RESET"));
            Assert.AreEqual(0, c.Gold);
            Assert.AreEqual(12, c.Ascension.MasteryPoints);
        }

        [Test]
        public void SaveWithMoreMasteryThanLevelsGivesThePointsBack()
        {
            var c = Ascended(CharacterClass.Warden, 30);
            for (int i = 0; i < 12; i++) c.Ascension.LearnMastery(c, 1, out _);   // 5 + 10 + 6 = 21
            var json = SaveData.CharacterToJson(c, includeVault: false);
            ((Dictionary<string, object?>)json["asc"]!)["level"] = 10L;
            var back = SaveData.CharacterFromJson((IDictionary<string, object?>)MiniJson.Read(MiniJson.Write(json))!, 2);
            Assert.LessOrEqual(back.Ascension.MasterySpent, 10);
        }
    }
}
