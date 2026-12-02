using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.Server;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>Item no chão (monsters-and-drops.md §3.1): reservado ao dono por 30 s, some aos 90 s.</summary>
    public class GroundItemTests
    {
        private static (GameServer gs, Character dono, Character outro, int groundId) DroppedSword()
        {
            var gs = new GameServer(new SystemRandom(11), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999, AutosaveSeconds = 0 });
            gs.Handle(1, "CREATE Dono GUA"); gs.Handle(2, "CREATE Outro GUA");
            var a = gs.GetCharacter(1)!; var b = gs.GetCharacter(2)!;
            b.X = a.X + 0.5f; b.Z = a.Z;
            a.Inventory.TryAdd(new Item(ItemDatabase.StormBlade), out var slot);
            StringAssert.StartsWith("OK", gs.Handle(1, $"DROP {slot}"));
            var g = gs.GroundItems.Values.Single(x => x.Item.Def == ItemDatabase.StormBlade);
            return (gs, a, b, g.Id);
        }

        private static int Swords(Character c) => c.Inventory.Items().Count(x => x.item.Def == ItemDatabase.StormBlade);

        [Test]
        public void OtherHeroCannotPickDuringTheReservation_ButCanAfter30Seconds()
        {
            // Arrange
            var (gs, _, b, id) = DroppedSword();

            // Act: o outro tenta pegar logo
            gs.Handle(2, $"PICK {id}");
            for (int i = 0; i < 10; i++) gs.Tick(0.1f);

            // Assert: continua no chão; depois da reserva ele pega
            Assert.IsTrue(gs.GroundItems.ContainsKey(id), "reservado ao dono");
            Assert.AreEqual(0, Swords(b));
            for (int i = 0; i < 300; i++) gs.Tick(0.1f);   // +30 s
            gs.Handle(2, $"PICK {id}");
            for (int i = 0; i < 10; i++) gs.Tick(0.1f);
            Assert.IsFalse(gs.GroundItems.ContainsKey(id));
            Assert.AreEqual(1, Swords(b));
        }

        [Test]
        public void ItemNobodyPicks_DisappearsAfter90Seconds()
        {
            var (gs, _, _, id) = DroppedSword();
            for (int i = 0; i < (int)(GameServer.GroundItemSeconds * 10) - 5; i++) gs.Tick(0.1f);
            Assert.IsTrue(gs.GroundItems.ContainsKey(id), "ainda no chão antes dos 90 s");
            for (int i = 0; i < 10; i++) gs.Tick(0.1f);
            Assert.IsFalse(gs.GroundItems.ContainsKey(id), "sumiu aos 90 s");
        }
    }
}
