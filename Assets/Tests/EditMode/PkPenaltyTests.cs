using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.Server;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>Punição do PK (party-and-pk.md §3.7): sem /warp e chance de deixar cair um item ao morrer.</summary>
    public class PkPenaltyTests
    {
        private static GameServer NewServer(IRandom rng) =>
            new GameServer(rng, options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999, AutosaveSeconds = 0 });

        [Test]
        public void DropChance_ByPkGrade_Is0_10_25_50()
        {
            var c = new Character(1, "Rubro", CharacterClass.Warden);
            Assert.AreEqual(0, PkPenalty.ChanceFor(c), "inocente não perde item");
            c.Karma = 100; c.PkCount = 1;
            Assert.AreEqual(PkPenalty.BaseChance + PkPenalty.ChancePerPk, PkPenalty.ChanceFor(c));
            c.PkCount = 1000;
            Assert.AreEqual(PkPenalty.MaxChance, PkPenalty.ChanceFor(c), "a chance tem teto");
            c.Karma = 0;
            Assert.AreEqual(0, PkPenalty.ChanceFor(c), "karma pago: nada cai");
        }

        [Test]
        public void Pick_NeverChoosesABoundItem_AndFailsAboveTheChance()
        {
            // Arrange: herói grau 3 só com um item vinculado e uma poção
            var c = new Character(1, "Rubro", CharacterClass.Warden) { Karma = 2000, PkCount = 20 };   // chance no teto (60%)
            c.Equipment.Clear();
            while (c.Inventory.Items().Any()) c.Inventory.Remove(c.Inventory.Items().First().slot);
            c.Inventory.TryAdd(new Item(ItemDatabase.LifeStone), out _);
            c.Inventory.TryAdd(new Item(ItemDatabase.HealthPotion), out _);

            // Act / Assert: rolagem 0 (dentro dos 50%) sempre escolhe a poção; 50 (fora) não tira nada
            for (int i = 0; i < 2; i++)
                Assert.AreEqual(ItemDatabase.HealthPotion, PkPenalty.Pick(c, new FixedRandom(0, i))!.Value.Item.Def);
            Assert.IsNull(PkPenalty.Pick(c, new FixedRandom(PkPenalty.MaxChance)));
            c.Karma = 0;
            Assert.IsNull(PkPenalty.Pick(c, new FixedRandom(0)), "sem PK nada cai");
        }

        [Test]
        public void PkHero_CannotWarp_ButInnocentCan()
        {
            var gs = NewServer(new SystemRandom(7));
            gs.Handle(1, "CREATE Rubro GUA");
            gs.Handle(1, "GM LEVEL 46");
            var c = gs.GetCharacter(1)!;
            c.Gold = 1_000_000;
            c.Karma = 1;
            StringAssert.Contains("caóticos", gs.Handle(1, "WARP CRIPTA"));
            c.Karma = 0;
            StringAssert.StartsWith("OK", gs.Handle(1, "WARP CRIPTA"));
        }

        [Test]
        public void PkHeroKilledByMonster_LeavesOneItemOnTheGround_WithoutOwner()
        {
            // Arrange: assassino grau 3 na Cripta, com 1 de vida, ao lado da sentinela; a rolagem 0 garante a queda
            var gs = NewServer(new FixedRandom(0));
            gs.Handle(1, "CREATE Rubro GUA");
            gs.Handle(1, "GM LEVEL 46");
            var c = gs.GetCharacter(1)!;
            c.Gold = 1_000_000;
            StringAssert.StartsWith("OK", gs.Handle(1, "WARP CRIPTA"));
            c.Karma = 2000; c.PkCount = 20;
            int before = c.Equipment.Count + c.Inventory.Items().Count();
            var sentinel = gs.Monsters.Values.First(m => m.Def == MonsterCatalog.GlassSentinel);
            c.X = sentinel.X + 1; c.Z = sentinel.Z; c.Hp = 1;
            sentinel.State = MonsterState.Chase; sentinel.TargetId = c.Id;

            // Act
            for (int i = 0; i < 200 && c.MapId == MapDefinition.CryptId; i++) gs.Tick(0.1f);

            // Assert: despertou na vila, um item a menos, e ele está no chão da Cripta sem dono e sem reserva
            Assert.AreEqual(MapDefinition.ValeId, c.MapId);
            Assert.AreEqual(before - 1, c.Equipment.Count + c.Inventory.Items().Count());
            var g = gs.GroundItems.Values.Single(x => x.MapId == MapDefinition.CryptId && x.OwnerId == 0);
            Assert.LessOrEqual(g.ReservedUntil, g.ExpiresAt - GameServer.GroundItemSeconds + 0.001);
        }
    }
}
