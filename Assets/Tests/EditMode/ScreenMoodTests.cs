// Guia de arte (design/art/art-bible.md, seção 2: Mood & Atmosphere) e Core/Visual/ScreenMood.cs
using System.Linq;
using Kezor.Core;
using Kezor.Core.Net;
using Kezor.Core.Server;
using Kezor.Core.Visual;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>
    /// O clima da tela segue a tabela do guia de arte: morte dessatura com vinheta, a Invasão puxa para a brasa só no Vale,
    /// a masmorra tem mais contraste, a Forja pulsa quente no acerto e fria na perda, e tudo volta ao neutro.
    /// </summary>
    public class ScreenMoodTests
    {
        private static readonly MoodLook Neutral = MoodLook.Neutral;

        [Test]
        public void Death_DesaturatesToGrayWithStrongerVignette_AndWinsOverTheInvasion()
        {
            var dead = ScreenMood.Target(dead: true, invasionHere: true, artMapId: MapDefinition.ValeId);

            Assert.LessOrEqual(dead.Saturation, -80f, "a tela quase perde a cor");
            Assert.Greater(dead.Vignette, Neutral.Vignette);
            Assert.AreEqual(1f, dead.FilterR, 1e-4, "sem o filtro de brasa da Invasão");
            Assert.AreEqual(dead.FilterR, dead.FilterB, 1e-4);
        }

        [Test]
        public void Invasion_PullsTowardEmber_OnlyOnTheValeWithTheInvasionEvent()
        {
            Assert.IsTrue(ScreenMood.InvasionHere(true, "Invasão das Cinzas", MapDefinition.ValeId));
            Assert.IsFalse(ScreenMood.InvasionHere(true, "Invasão das Cinzas", MapDefinition.CryptId), "longe da vila não muda");
            Assert.IsFalse(ScreenMood.InvasionHere(true, "Arena do Crepúsculo", MapDefinition.ValeId), "outro evento não é a Invasão");
            Assert.IsFalse(ScreenMood.InvasionHere(false, "Invasão das Cinzas", MapDefinition.ValeId));

            var inv = ScreenMood.Target(false, true, MapDefinition.ValeId);
            Assert.Greater(inv.FilterR, inv.FilterB, "filtro quente (laranja-carvão)");
            Assert.Greater(inv.Contrast, 0f, "contraste alto");
            Assert.Greater(inv.Vignette, Neutral.Vignette);
        }

        [Test]
        public void OpenWorldIsSober_DungeonsAreColderAndHarder()
        {
            var vale = ScreenMood.Base(MapDefinition.ValeId);
            Assert.Less(vale.Saturation, 0f, "Direção 2.0: o mundo aberto é mais sóbrio que a tela crua");
            Assert.Greater(vale.Saturation, -30f, "sóbrio, não cinza");
            Assert.Greater(vale.Contrast, 0f);
            Assert.AreEqual(ScreenMood.BaseVignette, vale.Vignette);
            foreach (int id in new[] { MapDefinition.CryptId, MapDefinition.CatacombsId })
            {
                var d = ScreenMood.Base(id);
                Assert.Greater(d.Contrast, vale.Contrast, "a masmorra tem mais contraste que o mundo aberto");
                Assert.Less(d.Saturation, vale.Saturation, "a masmorra é mais fria que o mundo aberto");
            }
        }

        [Test]
        public void ForgeReply_PulsesWarmOnSuccess_ColdOnFailure_AndFadesOut()
        {
            Assert.AreEqual(ScreenMood.Pulse.ForgeSuccess, ScreenMood.FromReply("OK Asas (80%): sucesso"));
            Assert.AreEqual(ScreenMood.Pulse.ForgeFail, ScreenMood.FromReply("FAIL a runa falhou -> Espada +6"));
            Assert.AreEqual(ScreenMood.Pulse.None, ScreenMood.FromReply("ERR slots inválidos"));

            var ok = ScreenMood.WithPulse(Neutral, ScreenMood.Pulse.ForgeSuccess, 0f);
            Assert.Greater(ok.Exposure, 0f, "flash quente");
            Assert.Greater(ok.FilterR, ok.FilterB);

            var fail = ScreenMood.WithPulse(Neutral, ScreenMood.Pulse.ForgeFail, 0.1f);
            Assert.Less(fail.Exposure, 0f, "a luz se apaga");
            Assert.Less(fail.Saturation, 0f, "a cor esfria");

            var after = ScreenMood.WithPulse(Neutral, ScreenMood.Pulse.ForgeFail, ScreenMood.FailSeconds + 0.01f);
            Assert.AreEqual(0f, after.Exposure, 1e-5);
            Assert.AreEqual(0f, after.Saturation, 1e-5);
        }

        [Test]
        public void Approach_MovesTowardTarget_AndArrivesAfterAFewSeconds()
        {
            var dead = ScreenMood.Target(true, false, MapDefinition.ValeId);
            var step = ScreenMood.Approach(Neutral, dead, 0.1f, entering: true);
            Assert.Less(step.Saturation, 0f);
            Assert.Greater(step.Saturation, dead.Saturation, "não salta de uma vez");

            var now = Neutral;
            for (int i = 0; i < 60; i++) now = ScreenMood.Approach(now, dead, 0.1f, true);
            Assert.AreEqual(dead.Saturation, now.Saturation, 0.5f);
            Assert.AreEqual(dead.Vignette, now.Vignette, 0.01f);
        }

        [Test]
        public void MoodColors_ComeFromThePalette_AndAreNotRuneColors()
        {
            var reserved = new[]
            {
                KezorPalette.ReservadoItens.Runa7, KezorPalette.ReservadoItens.Runa9, KezorPalette.ReservadoItens.Runa11,
                KezorPalette.ReservadoItens.Runa13, KezorPalette.ReservadoItens.Runa15, KezorPalette.ReservadoItens.Ascendente,
                KezorPalette.ReservadoItens.Epico
            }.Select(MoodLook.Rgb).ToList();
            foreach (var c in new[] { ScreenMood.VignetteRgb, ScreenMood.InvasionFilterRgb, ScreenMood.InvasionVignetteRgb, ScreenMood.SuccessFilterRgb, ScreenMood.FailFilterRgb })
                CollectionAssert.DoesNotContain(reserved, c);
        }

        [Test]
        public void InvasionTimeout_TellsClientsTheEventEnded()
        {
            // Arrange: Invasão curta, ninguém mata o Arauto
            var gs = new GameServer(new SystemRandom(3), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999, EventDuration = 2f });
            gs.Handle(1, "CREATE Vigia GUA");
            gs.Handle(1, "GM EVENT");
            for (int i = 0; i < 2; i++) gs.Tick(0.05f);
            Assert.IsTrue(gs.EventActive);
            var view = new ClientState();
            foreach (var l in gs.DrainOutbox(1) ?? new System.Collections.Generic.List<string>()) view.Process(l);
            Assert.IsTrue(view.EventRunning);

            // Act: o tempo acaba
            for (int i = 0; i < 60; i++) gs.Tick(0.05f);

            // Assert: o cliente também fica sabendo (senão o céu de cinza ficaria ligado)
            Assert.IsFalse(gs.EventActive);
            foreach (var l in gs.DrainOutbox(1) ?? new System.Collections.Generic.List<string>()) view.Process(l);
            Assert.IsFalse(view.EventRunning);
        }
    }
}
