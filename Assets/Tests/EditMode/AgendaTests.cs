// Story: production/epics/mapas-e-portais/story-002-eventos-com-horario-fixo.md (comando EVENTOS: a agenda dentro do jogo)
using System;
using Kezor.Core;
using Kezor.Core.Server;
using Kezor.Core.Time;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class AgendaTests
    {
        /// <summary>Hora de Brasília (UTC−3) num dia de dezembro de 2026 (1 = terça, 5 = sábado).</summary>
        private static DateTimeOffset Brt(int day, int hour, int minute) =>
            new DateTimeOffset(2026, 12, day, hour, minute, 0, TimeSpan.FromHours(-3)).ToUniversalTime();

        private static GameServer Server(FakeClock clock) =>
            new GameServer(new SystemRandom(5), options: new ServerOptions { AutosaveSeconds = 0, Clock = clock });

        [Test]
        public void Eventos_ShowsTheNextStartOfEachEvent_InBrasiliaTime_WithTheTimeLeft()
        {
            var gs = Server(new FakeClock(Brt(1, 14, 14)));
            gs.Handle(1, "CREATE Agenda GUA");

            var r = gs.Handle(1, "EVENTOS");

            Assert.AreEqual("OK eventos (hora de Brasília): Invasão 15:00 (em 46 min) | Fenda 15:30 (em 1 h 16 min) | Vigília 14:45 (em 31 min) | " +
                            "Arena 15:15 (em 1 h 1 min) | Cerco sáb 21:00 (em 4 d 6 h)", r);
            Assert.AreEqual(r, gs.Handle(1, "agenda"), "AGENDA é o mesmo comando");
        }

        [Test]
        public void Eventos_OnSaturdayNight_SkipsTheInvasionOfTheSiege_AndSaysTheBattleIsOn()
        {
            var clock = new FakeClock(Brt(5, 20, 59));
            var gs = Server(clock);

            var before = gs.Handle(1, "EVENTOS");   // também sem herói (tela de seleção)
            StringAssert.Contains("Invasão 22:00 (em 1 h 1 min)", before, "a Invasão das 21:00 não acontece na batalha do cerco");
            StringAssert.EndsWith("Cerco sáb 21:00 (em 1 min)", before);

            clock.Advance(TimeSpan.FromMinutes(5));
            StringAssert.EndsWith("Cerco: batalha agora", gs.Handle(1, "EVENTOS"));
            clock.Advance(TimeSpan.FromMinutes(10));
            StringAssert.EndsWith("Cerco sáb 21:00 (em 6 d 23 h)", gs.Handle(1, "EVENTOS"), "depois da batalha mostra a da semana seguinte");
        }
    }
}
