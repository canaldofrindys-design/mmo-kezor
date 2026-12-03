// Próximo evento na HUD (design/ux/hud.md item 19, ADR-0013 Decisão 9): o servidor manda "@EV NEXT;nome;segundos;hora" na entrada
// no mundo e quando um evento começa; o cliente só conta para baixo e mostra nos últimos 10 minutos.
using System;
using System.Linq;
using Kezor.Core;
using Kezor.Core.Net;
using Kezor.Core.Server;
using Kezor.Core.Time;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class NextEventTests
    {
        /// <summary>Hora de Brasília (UTC−3) num dia de dezembro de 2026 (1 = terça).</summary>
        private static DateTimeOffset Brt(int day, int hour, int minute, int second = 0) =>
            new DateTimeOffset(2026, 12, day, hour, minute, second, TimeSpan.FromHours(-3)).ToUniversalTime();

        private static GameServer Server(FakeClock clock) =>
            new GameServer(new SystemRandom(5), options: new ServerOptions { AllowGm = true, AutosaveSeconds = 0, Clock = clock });

        [Test]
        public void EnteringTheWorld_SendsTheSoonestEvent_WithSecondsAndBrasiliaTime()
        {
            var gs = Server(new FakeClock(Brt(1, 14, 14)));   // Vigília 14:45 é a primeira (Invasão 15:00, Arena 15:15)

            gs.Handle(1, "CREATE Proximo GUA");

            var line = gs.DrainOutbox(1)!.Single(l => l.StartsWith("@EV NEXT;"));
            Assert.AreEqual("@EV NEXT;Vigília;1860;14:45", line);
        }

        [Test]
        public void WhenAnEventStarts_EveryoneGetsTheNextOne()
        {
            var clock = new FakeClock(Brt(1, 13, 59, 50));
            var gs = Server(clock);
            gs.Handle(1, "CREATE Proximo GUA");
            gs.DrainOutbox(1);

            for (int i = 0; i < 20; i++) { clock.Advance(TimeSpan.FromSeconds(0.5)); gs.Tick(0.5f); }   // passa das 14:00

            var next = gs.DrainOutbox(1)!.Where(l => l.StartsWith("@EV NEXT;")).ToList();
            Assert.AreEqual(1, next.Count, "um aviso por horário que começa, não um por tick");
            StringAssert.StartsWith("@EV NEXT;Vigília;", next[0], "depois da Invasão das 14:00 vem a Vigília das 14:45");
            StringAssert.EndsWith(";14:45", next[0]);
        }

        [Test]
        public void Client_ShowsCountdownOnlyInTheLastTenMinutes()
        {
            var view = new ClientState();
            view.Process("@EV NEXT;Invasão;900;15:00");
            Assert.AreEqual("", view.NextEventCountdown(), "15 min antes: ainda não");

            view.LocalTime += 300;                       // faltam 600 s
            Assert.AreEqual("Invasão em 10:00", view.NextEventCountdown());
            view.LocalTime += 527.5;                     // faltam 72,5 s
            Assert.AreEqual("Invasão em 1:13", view.NextEventCountdown());
            Assert.AreEqual("15:00", view.NextEventClock);
        }

        [Test]
        public void Client_HidesCountdown_WhenTimeIsUp_OrAnEventIsRunning_OrThereIsNoEvent()
        {
            var view = new ClientState();
            view.Process("@EV NEXT;Fenda;60;15:30");
            view.Process("@EV EVENT;1;Invasão das Cinzas");
            Assert.AreEqual("", view.NextEventCountdown(), "com evento em andamento vale a faixa do evento");
            view.Process("@EV EVENT;0;");
            Assert.AreEqual("Fenda em 1:00", view.NextEventCountdown());
            view.LocalTime += 61;
            Assert.AreEqual("", view.NextEventCountdown(), "passou da hora");
            view.Process("@EV NEXT;;0;");
            Assert.AreEqual("", view.NextEventCountdown(), "sem evento na agenda");
        }
    }
}
