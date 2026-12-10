using System.Collections.Generic;
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Net;
using Kezor.Core.Server;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>Raças e profissões (design/gdd/racas-e-profissoes.md, Direção 2.0).</summary>
    public class RaceProfessionTests
    {
        private static GameServer NewServer() =>
            new GameServer(new SystemRandom(3), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999 });

        private static Character RoundTrip(Character c) =>
            SaveData.CharacterFromJson((IDictionary<string, object?>)MiniJson.Read(MiniJson.Write(SaveData.CharacterToJson(c, includeVault: false)))!, c.Id);

        [Test]
        public void FivePlayableRacesCoverEveryClass()
        {
            Assert.AreEqual(5, RaceDefinition.Playable.Length);
            Assert.AreEqual(5, RaceDefinition.Playable.Select(r => r.Code).Distinct().Count());
            foreach (var cd in ClassDefinition.All)
                Assert.IsTrue(RaceDefinition.Playable.Any(r => r.Allows(cd.Class)), cd.Class.ToString());
            foreach (var cd in ClassDefinition.All)
                Assert.IsTrue(RaceDefinition.Get(RaceDefinition.DefaultFor(cd.Class)).Allows(cd.Class));
            Assert.IsTrue(RaceDefinition.TryParse("roc", out var r) && r == Race.Rochan);
            Assert.IsFalse(RaceDefinition.TryParse("XYZ", out _));
        }

        [Test]
        public void RaceStatBonusIsAddedAtCreationAndOnRebirth()
        {
            var c = new Character(1, "Pedra", CharacterClass.Warden, Race.Rochan);
            var b = ClassDefinition.Warden.BaseStats;
            Assert.AreEqual(b.Strength + 3, c.Stats.Strength);
            Assert.AreEqual(b.Vitality + 5, c.Stats.Vitality);
            var plain = new Character(2, "Plano", CharacterClass.Warden);
            Assert.AreEqual(Race.None, plain.Race);
            Assert.AreEqual(b.Strength, plain.Stats.Strength);
            // vida: +5% do Rochano em cima da vida já maior pela vitalidade
            Assert.Greater(c.MaxHp, plain.MaxHp);
        }

        [Test]
        public void CommanderKeepsCommandWithRaceBonus()
        {
            var c = new Character(1, "Bandeira", CharacterClass.Commander, Race.Cinzan);
            Assert.AreEqual(ClassDefinition.InitialCommand, c.Stats.Command);
        }

        [Test]
        public void CreateAcceptsRaceAndRefusesForbiddenPairs()
        {
            var gs = NewServer();
            StringAssert.StartsWith("ERR", gs.Handle(1, "CREATE Arcrocha ARC ROC"));
            StringAssert.StartsWith("ERR", gs.Handle(1, "CREATE Arcxyz ARC XYZ"));
            StringAssert.Contains("Silvano", gs.Handle(1, "CREATE Folha ARC SIL"));
            Assert.AreEqual(Race.Silvan, gs.GetCharacter(1)!.Race);
            gs.Handle(2, "CREATE Punho PUN");
            Assert.AreEqual(RaceDefinition.DefaultFor(CharacterClass.EmberFist), gs.GetCharacter(2)!.Race);
        }

        [Test]
        public void FortyTwoProfessionsInThreeTiers()
        {
            Assert.AreEqual(42, ProfessionCatalog.All.Count);
            Assert.AreEqual(42, ProfessionCatalog.All.Select(p => p.Name).Distinct().Count());
            foreach (var cd in ClassDefinition.All)
            {
                var mine = ProfessionCatalog.All.Where(p => p.Class == cd.Class).ToList();
                Assert.AreEqual(6, mine.Count, cd.Class.ToString());
                Assert.AreEqual(2, mine.Count(p => p.Tier == 1));
                foreach (var p in mine.Where(p => p.Tier > 1))
                    Assert.AreEqual(p.Tier - 1, ProfessionCatalog.Get(p.ParentId)!.Tier);
            }
            // os nomes não repetem os das classes de base
            foreach (var cd in ClassDefinition.All) Assert.IsFalse(ProfessionCatalog.All.Any(p => p.Name == cd.DisplayName));
        }

        [Test]
        public void ProfessionChangeChecksLevelGoldAndPath()
        {
            var c = new Character(1, "Muro", CharacterClass.Warden, Race.Human);
            var choices = ProfessionCatalog.Choices(c);
            Assert.AreEqual(2, choices.Count);
            var bal = choices.First(p => p.Path == 1);
            StringAssert.Contains("nível 20", ProfessionCatalog.CanChange(c, bal));
            c.RestoreProgress(20, 0, 0, 0);
            StringAssert.Contains("ouro", ProfessionCatalog.CanChange(c, bal));
            c.Gold = bal.GoldCost + 5;
            int hpBefore = c.MaxHp;
            Assert.AreEqual("", c.ChangeProfession(bal.Id));
            Assert.AreEqual(5, c.Gold);
            Assert.AreEqual(bal.Id, c.ProfessionId);
            Assert.Greater(c.MaxHp, hpBefore);
            // agora só o próximo do mesmo caminho
            var next = ProfessionCatalog.Choices(c);
            Assert.AreEqual(1, next.Count);
            Assert.AreEqual(bal.Id, next[0].ParentId);
            // pular para o 2º ofício do outro caminho é recusado
            var other = ProfessionCatalog.All.First(p => p.Class == CharacterClass.Warden && p.Path == 2 && p.Tier == 2);
            c.RestoreProgress(60, 0, 0, 0); c.Gold = 10_000_000;
            StringAssert.Contains("não segue", ProfessionCatalog.CanChange(c, other));
            // profissão de outra classe
            var arc = ProfessionCatalog.All.First(p => p.Class == CharacterClass.Arcanist);
            StringAssert.Contains("outra classe", ProfessionCatalog.CanChange(c, arc));
        }

        [Test]
        public void ThirdTierIsTheLast()
        {
            var c = new Character(1, "Final", CharacterClass.Ranger, Race.Silvan);
            c.RestoreProgress(70, 0, 0, 0); c.Gold = 100_000_000;
            for (int t = 1; t <= 3; t++) Assert.AreEqual("", c.ChangeProfession(ProfessionCatalog.Choices(c).First().Id));
            Assert.AreEqual(3, c.Profession!.Tier);
            Assert.AreEqual(0, ProfessionCatalog.Choices(c).Count);
        }

        [Test]
        public void ProfCommandNeedsTownAndAnnounces()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Ofício GUA HUM");
            var c = gs.GetCharacter(1)!;
            gs.Handle(1, "GM LEVEL 25");
            gs.Handle(1, "GM GOLD 50000");
            var list = gs.Handle(1, "PROF LIST");
            Assert.AreEqual(2, list.Split('|').Length - 1, list);
            int id = ProfessionCatalog.Choices(c)[0].Id;
            float x = c.X, z = c.Z;
            c.X = 5; c.Z = 5;   // canto do Vale, fora da vila
            StringAssert.StartsWith("ERR", gs.Handle(1, $"PROF CHANGE {id}"));
            c.X = x; c.Z = z;
            StringAssert.StartsWith("OK", gs.Handle(1, $"PROF CHANGE {id}"));
            StringAssert.Contains(c.Profession!.Name, gs.Handle(1, "PROF INFO"));
        }

        [Test]
        public void SaveKeepsRaceAndProfessionAndMigratesOldSaves()
        {
            var c = new Character(1, "Salvo", CharacterClass.Invoker, Race.Umbral);
            c.RestoreProgress(45, 0, 0, 0); c.Gold = 1_000_000;
            c.ChangeProfession(ProfessionCatalog.IdOf(CharacterClass.Invoker, 1, 1));
            var back = RoundTrip(c);
            Assert.AreEqual(Race.Umbral, back.Race);
            Assert.AreEqual(c.ProfessionId, back.ProfessionId);
            Assert.AreEqual(c.MaxHp, back.MaxHp);
            // save antigo (sem "race"): recebe a raça padrão da classe
            var json = SaveData.CharacterToJson(c, includeVault: false);
            json.Remove("race"); json["prof"] = 999;   // profissão inexistente vira classe de base
            var old = SaveData.CharacterFromJson((IDictionary<string, object?>)MiniJson.Read(MiniJson.Write(json))!, 2);
            Assert.AreEqual(RaceDefinition.DefaultFor(CharacterClass.Invoker), old.Race);
            Assert.AreEqual(0, old.ProfessionId);
        }

        [Test]
        public void BodyProportionsAreVisualOnlyAndReadable()
        {
            Assert.AreEqual(1f, RaceDefinition.Human.BodyHeight); Assert.AreEqual(1f, RaceDefinition.Unbound.BodyHeight);
            foreach (var r in RaceDefinition.Playable)
            {
                Assert.That(r.BodyHeight, Is.InRange(0.8f, 1.15f), r.DisplayName);
                Assert.That(r.BodyWidth, Is.InRange(0.85f, 1.15f), r.DisplayName);
            }
            Assert.AreEqual(RaceDefinition.Rochan, RaceDefinition.Playable.OrderBy(r => r.BodyHeight).First(), "rochanos são os mais baixos");
            Assert.AreEqual(RaceDefinition.Cinzan, RaceDefinition.Playable.OrderBy(r => r.BodyHeight).Last(), "cinzanos são os maiores");
        }

        [Test]
        public void OtherHeroesSeeRaceAndProfessionInTheSnapshot()
        {
            var gs = new GameServer(new SystemRandom(1), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999, AutosaveSeconds = 0 });
            StringAssert.StartsWith("OK", gs.Handle(1, "CREATE Rocha GUA ROC"));
            var c = gs.GetCharacter(1)!;
            for (int i = 0; i < 3; i++) gs.Tick(1f / 30);
            var plus = gs.SnapEntry(c.Id)!.Plus;
            var cs = new ClientState();
            cs.Process("@S 1|" + plus);
            var e = cs.Entities[c.Id];
            Assert.AreEqual(Race.Rochan, e.Race);
            Assert.AreEqual(0, e.ProfessionId);
            Assert.AreEqual(-1, e.Side, "fora do cerco o lado continua −1");
            StringAssert.StartsWith(RaceDefinition.Get(Race.Rochan).DisplayName + " · ", e.TitleName);

            int prof = ProfessionCatalog.Choices(c).First().Id;
            c.RestoreProgress(ProfessionCatalog.Get(prof)!.MinLevel, 0, 0, 0); c.Gold = 10_000_000;
            Assert.AreEqual("", c.ChangeProfession(prof));
            for (int i = 0; i < 3; i++) gs.Tick(1f / 30);
            cs.Process("@S 2|" + gs.SnapEntry(c.Id)!.Plus);
            Assert.AreEqual(prof, cs.Entities[c.Id].ProfessionId, "trocar de ofício refaz a ficha");
            StringAssert.EndsWith(ProfessionCatalog.Get(prof)!.Name, cs.Entities[c.Id].TitleName);
        }
    }
}
