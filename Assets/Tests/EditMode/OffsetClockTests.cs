// Story: production/epics/mapas-e-portais/story-002-eventos-com-horario-fixo.md (relógio de teste do servidor dedicado, --relogio)
using System;
using Kezor.Core;
using Kezor.Core.Server;
using Kezor.Core.Time;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class OffsetClockTests
    {
        private static DateTimeOffset Brt(int day, int hour, int minute) =>
            new DateTimeOffset(2026, 12, day, hour, minute, 0, TimeSpan.FromHours(-3)).ToUniversalTime();

        [Test]
        public void StartingAt_MarksTheLocalHourAsked_AndWalksWithTheRealClock()
        {
            // Arrange: o relógio real está numa terça 14:00; o de teste começa no sábado 20:58 (Brasília)
            var real = new FakeClock(Brt(1, 14, 0));
            var clk = OffsetClock.StartingAt(new DateTime(2026, 12, 5, 20, 58, 0), ServerZone.Resolve(), real);
            var cal = new SiegeCalendar(ServerZone.Resolve());
            Assert.AreEqual(Brt(5, 20, 58), clk.UtcNow);
            Assert.AreNotEqual(SiegePhase.Battle, cal.PhaseAt(clk.UtcNow));

            // Act: passam 3 minutos de verdade
            real.Advance(TimeSpan.FromMinutes(3));

            // Assert: o de teste também andou 3 minutos e já é a batalha do cerco
            Assert.AreEqual(Brt(5, 21, 1), clk.UtcNow);
            Assert.AreEqual(SiegePhase.Battle, cal.PhaseAt(clk.UtcNow));
        }

        [Test]
        public void ServerWithTheTestClock_SeesTheSiegeBattle()
        {
            var real = new FakeClock(Brt(1, 14, 0));
            var clk = OffsetClock.StartingAt(new DateTime(2026, 12, 5, 21, 2, 0), ServerZone.Resolve(), real);
            var gs = new GameServer(new SystemRandom(5), options: new ServerOptions { AutosaveSeconds = 0, Clock = clk });

            StringAssert.EndsWith("Cerco: batalha agora", gs.Handle(1, "EVENTOS"));
        }
    }
}
