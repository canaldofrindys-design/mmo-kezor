using Kezor.Core.Server;
using Kezor.Core.Server.Realm;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>Quadro de ocupação dos canais: o canal com mais vagas (maps-and-events.md §3.4).</summary>
    public class ChannelBoardTests
    {
        [Test]
        public void MostRoom_PicksTheChannelWithMostFreeSlots_SkippingTheAskerAndTheBattle()
        {
            // Arrange
            var b = new ChannelBoard();
            b.Report(1, online: 500, max: 500);
            b.Report(2, online: 300, max: 500);
            b.Report(3, online: 100, max: 500);
            b.Report(GameServer.SiegeWorldId, online: 0, max: 500);

            // Act + Assert
            Assert.AreEqual(3, b.MostRoom(except: 1));
            Assert.AreEqual(2, b.MostRoom(except: 3), "sem contar quem pergunta");
            Assert.AreEqual(0, b.FreeSlots(1));
            Assert.AreEqual(-1, b.FreeSlots(9), "canal que nunca escreveu");
        }

        [Test]
        public void MostRoom_EveryOtherChannelFull_ReturnsMinusOne_AndTieGoesToTheLowestNumber()
        {
            var b = new ChannelBoard();
            b.Report(1, 500, 500); b.Report(2, 500, 500);
            Assert.AreEqual(-1, b.MostRoom(except: 1));
            b.Report(3, 400, 500); b.Report(4, 400, 500);
            Assert.AreEqual(3, b.MostRoom(except: 1));
        }
    }
}
