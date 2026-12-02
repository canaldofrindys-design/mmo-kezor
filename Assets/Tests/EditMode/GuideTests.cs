// Guia da primeira hora (design/gdd/first-hour-guide.md): passos que o servidor confere sozinho, do primeiro passo fora da vila
// até o nível 20, com prêmio pequeno a cada passo.
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Combat;
using Kezor.Core.Items;
using Kezor.Core.Net;
using Kezor.Core.Server;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class GuideTests
    {
        static (GameServer gs, Character c) NewHero(string cls = "GUA")
        {
            var gs = new GameServer(new SystemRandom(11), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999, AutosaveSeconds = 0 });
            StringAssert.StartsWith("OK", gs.Handle(1, $"CREATE Novato {cls}"));
            return (gs, gs.GetCharacter(1)!);
        }

        [Test]
        public void Progress_CountsOnlyTheSignalOfTheCurrentStep()
        {
            var g = new GuideProgress { Step = 1 };   // passo "derrote 3 monstros"
            Assert.IsNull(g.Signal(GuideSignal.Bought), "outro sinal não conta");
            Assert.IsNull(g.Signal(GuideSignal.Kill));
            Assert.IsNull(g.Signal(GuideSignal.Kill));
            Assert.AreSame(GuideCatalog.Steps[1], g.Signal(GuideSignal.Kill), "o terceiro abate fecha o passo");
            Assert.AreEqual(2, g.Step);
            Assert.AreEqual(0, g.Count, "o próximo passo começa do zero");
        }

        [Test]
        public void Progress_LevelStep_ClosesWhenTheLevelIsReached_EvenSkippingLevels()
        {
            int levelStep = System.Array.FindIndex(GuideCatalog.Steps, s => s.Signal == GuideSignal.Level);
            var g = new GuideProgress { Step = levelStep };
            Assert.IsNull(g.Signal(GuideSignal.Level, GuideCatalog.Steps[levelStep].Count - 1));
            Assert.IsNotNull(g.Signal(GuideSignal.Level, GuideCatalog.Steps[levelStep].Count + 3));
        }

        [Test]
        public void NewHero_SeesTheFirstStepOnEnter()
        {
            var (gs, _) = NewHero();
            var lines = gs.DrainOutbox(1)!;
            Assert.Contains(GameServerGuideLine(1), lines);
        }

        [Test]
        public void HeroAlreadyPastTheGuide_DropsItSilently_WithoutPrizes()
        {
            // Arrange
            var (gs, c) = NewHero();
            int lastLevel = GuideCatalog.Steps.Last(s => s.Signal == GuideSignal.Level).Count;
            gs.Handle(1, $"GM LEVEL {lastLevel + 1}");
            long gold0 = c.Gold;
            gs.DrainOutbox(1);

            // Act
            gs.Tick(0.1f);

            // Assert
            Assert.IsTrue(c.Guide.Done, "quem já passou do último nível do guia não precisa dele");
            Assert.AreEqual(gold0, c.Gold, "sem prêmio de passo pulado");
            Assert.Contains(GameServerGuideLine(0), gs.DrainOutbox(1)!, "o painel some no cliente");
        }

        [Test]
        public void ClientView_ShowsTheStepTheServerSent_AndHidesItWhenDone()
        {
            // Arrange
            var view = new ClientState();

            // Act
            view.Process(GameServerGuideLine(2));

            // Assert
            Assert.AreEqual(2, view.GuideStep);
            Assert.AreEqual(GuideCatalog.Steps.Length, view.GuideTotal);
            Assert.AreEqual(GuideCatalog.Steps[1].Text, view.GuideText);

            view.Process(GameServerGuideLine(0));
            Assert.AreEqual(0, view.GuideStep, "passo 0 esconde o painel");
        }

        [Test]
        public void EveryClass_CanFinishTheWholeGuide_AndGetsEveryPrize([Values("GUA", "ARC", "PAT", "LAM", "COM", "INV", "PUN")] string cls)
        {
            // Arrange
            var (gs, c) = NewHero(cls);
            long gold0 = c.Gold;
            var vale = MapDefinition.Get(1);

            // 1. sai da vila
            c.X = vale.SafeX + vale.SafeRadius + 6; c.Z = vale.SafeZ;
            gs.Tick(0.1f);
            Assert.AreEqual(2, c.Guide.Number, "saiu da vila");

            // 2. três abates (o monstro mais perto, com 1 de vida)
            for (int k = 0; k < 3; k++) KillOne(gs, c);
            Assert.AreEqual(3, c.Guide.Number, "três abates");

            // 3. pontos
            if (c.FreePoints == 0) gs.Handle(1, "GM LEVEL 2");
            StringAssert.StartsWith("OK", gs.Handle(1, "ADD VIT 1"));
            Assert.AreEqual(4, c.Guide.Number, "distribuiu pontos");

            // 4. skill num monstro
            var skill = SkillCatalog.ForClass(c.Class).Where(s => s.NeedsTarget && c.HasSkill(s) && s.MissingRequirement(c.Level, c.Stats) == "").OrderBy(s => s.Id).FirstOrDefault();
            Assert.IsNotNull(skill, $"{cls} tem uma skill de alvo no começo");
            var m = Nearest(gs, c);
            c.X = m.X + 1; c.Z = m.Z; c.Mp = c.MaxMp; c.Vigor = c.MaxVigor;
            StringAssert.StartsWith("OK", gs.Handle(1, $"SKILL {skill!.Id} {m.Id}"));
            Assert.AreEqual(5, c.Guide.Number, "usou a skill");

            // 5. poção pelo atalho Q
            c.Hp = c.MaxHp / 2;
            StringAssert.StartsWith("OK", gs.Handle(1, "USEQ 0"), "o herói novo tem poção no Q");
            Assert.AreEqual(6, c.Guide.Number, "bebeu a poção");

            // 6. equipa um item
            Assert.IsTrue(c.Inventory.TryAdd(new Item(ItemDatabase.All.First(d => d.Slot != EquipSlot.None && d.Slot != EquipSlot.Mount && d.Slot != EquipSlot.Pet && d.Slot != EquipSlot.RightHand && c.CanEquip(new Item(d), out _))), out var slot));
            StringAssert.StartsWith("OK", gs.Handle(1, $"EQUIP {slot}"));
            Assert.AreEqual(7, c.Guide.Number, "equipou");

            // 7. nível 6, 8. compra na vila, 9. nível 12, 10. nível 20
            gs.Handle(1, "GM LEVEL 6"); gs.Tick(0.1f);
            Assert.AreEqual(8, c.Guide.Number, "nível 6");
            c.X = vale.SafeX; c.Z = vale.SafeZ; gs.Tick(0.1f);
            StringAssert.StartsWith("OK", gs.Handle(1, $"BUY {ItemDatabase.HealthPotion.Id} 1"));
            Assert.AreEqual(9, c.Guide.Number, "comprou");
            gs.Handle(1, "GM LEVEL 12"); gs.Tick(0.1f);
            gs.Handle(1, "GM LEVEL 20"); gs.Tick(0.1f);

            // Assert
            Assert.IsTrue(c.Guide.Done, "guia concluído");
            long prizes = GuideCatalog.Steps.Sum(s => s.Gold);
            Assert.GreaterOrEqual(c.Gold, gold0 + prizes - ItemDatabase.HealthPotion.ShopPrice * 2, "recebeu o ouro de todos os passos");
            Assert.Contains(GameServerGuideLine(0), gs.DrainOutbox(1)!, "o cliente fica sabendo que acabou");
        }

        [Test]
        public void Save_KeepsTheStep_AndAnOldSaveWithoutTheGuideCountsAsDone()
        {
            var c = new Character(1, "Novato", CharacterClass.Warden) { Guide = new GuideProgress { Step = 3, Count = 0 } };
            var json = SaveData.CharacterToJson(c, false);
            Assert.AreEqual(4, SaveData.CharacterFromJson(json, 1).Guide.Number, "volta no mesmo passo");

            json.Remove("guide");
            Assert.IsTrue(SaveData.CharacterFromJson(json, 1).Guide.Done, "herói de antes do guia não recebe o guia");
        }

        static string GameServerGuideLine(int step)
            => step == 0 ? $"@EV GUIA;0;{GuideCatalog.Steps.Length};" : $"@EV GUIA;{step};{GuideCatalog.Steps.Length};{GuideCatalog.Steps[step - 1].Text.Replace(';', ',')}";

        static Monster Nearest(GameServer gs, Character c)
            => gs.Monsters.Values.Where(m => m.MapId == c.MapId && !m.IsDead && !m.Def.Boss && !MapDefinition.Get(c.MapId).InSafeZone(m.X, m.Z))
                 .OrderBy(m => (m.X - c.X) * (m.X - c.X) + (m.Z - c.Z) * (m.Z - c.Z)).First();

        static void KillOne(GameServer gs, Character c)
        {
            var m = Nearest(gs, c);
            for (int i = 0; i < 200 && !m.IsDead; i++) { c.X = m.X + 1; c.Z = m.Z; c.Hp = c.MaxHp; if (m.Hp > 1) m.Hp = 1; gs.Handle(1, $"ATTACK {m.Id}"); gs.Tick(0.1f); }
            Assert.IsTrue(m.IsDead, "o monstro caiu");
        }
    }
}
