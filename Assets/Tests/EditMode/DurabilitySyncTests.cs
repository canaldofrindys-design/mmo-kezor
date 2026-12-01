// Story: production/epics/itens-runas-forja/story-005-durabilidade-chega-ao-cliente.md
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.Server;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class DurabilitySyncTests
    {
        private static GameServer NewServer() =>
            new GameServer(new SystemRandom(1), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999, AutosaveSeconds = 0 });

        private static (GameServer gs, Character c, Item sword) Armed(int level = 0)
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Ferreiro GUA");
            gs.Handle(1, "GM LEVEL 100");
            var c = gs.GetCharacter(1)!;
            c.Stats.Strength = 500; c.Stats.Agility = 500;
            var sword = new Item(ItemDatabase.StormBlade, level);
            Assert.IsTrue(c.Inventory.TryAdd(sword, out var slot));
            Assert.IsTrue(c.Equip(slot, out var err), err);
            gs.Tick(0.2f);
            gs.DrainOutbox(1);
            return (gs, c, sword);
        }

        /// <summary>Primeira durabilidade abaixo de 20% (a regra do código: dur × 5 &lt; máximo).</summary>
        private static int FirstLow(Item it) => (it.MaxDurability - 1) / 5;

        /// <summary>3 ticks: o snapshot (e o @INV que vai com ele) sai a cada 3 ticks (ADR-0014).</summary>
        private static void Snap(GameServer gs) { for (int i = 0; i < 3; i++) gs.Tick(0.05f); }

        private static bool SentInventory(GameServer gs) { Snap(gs); return gs.DrainOutbox(1)!.Any(l => l.StartsWith("@INV ")); }

        [Test]
        public void CrossingTwentyPercentSendsTheLineInTheSameTick()
        {
            var (gs, c, sword) = Armed();
            sword.Durability = FirstLow(sword) + 1;                       // último ponto ainda em 20%+
            Assert.AreEqual(2, Character.DurabilityBand(sword));
            c.WearEquipment(true, new FixedRandom(0));
            Assert.AreEqual(1, Character.DurabilityBand(sword));
            Snap(gs);
            var inv = gs.DrainOutbox(1)!.Where(l => l.StartsWith("@INV ")).ToList();
            Assert.AreEqual(1, inv.Count, "uma linha só");
            StringAssert.Contains(";" + FirstLow(sword) + ";", inv[0].Split('|').First(x => x.StartsWith("E;")) + ";", "a linha de equipamento leva a durabilidade nova");
        }

        [Test]
        public void SpendingInsideABandSendsNothingButReachingZeroDoes()
        {
            var (gs, c, sword) = Armed();
            Assert.AreEqual(sword.MaxDurability, sword.Durability);
            c.WearEquipment(true, new FixedRandom(0));
            Assert.AreEqual(sword.MaxDurability - 1, sword.Durability);
            Assert.IsFalse(SentInventory(gs), "sem linha por golpe");

            sword.Durability = 1;
            c.WearEquipment(true, new FixedRandom(0));
            Assert.AreEqual(0, sword.Durability);
            Assert.IsTrue(SentInventory(gs), "chegar a 0 avisa");
        }

        [Test]
        public void RepairBackAboveTwentyPercentAlsoSends()
        {
            var (gs, c, sword) = Armed();
            sword.Durability = FirstLow(sword);
            c.Gold = 100_000_000;
            c.X = gs.Map.SafeX; c.Z = gs.Map.SafeZ;
            StringAssert.StartsWith("OK", gs.Handle(1, "REPAIR"));
            Assert.AreEqual(sword.MaxDurability, sword.Durability);
            Assert.IsTrue(SentInventory(gs));
        }

        [Test]
        public void EffectiveStatsAreNotSavedAndComeBackTheSame()
        {
            var (gs, c, sword) = Armed(9);
            sword.Durability = FirstLow(sword);                           // gasta: metade dos status
            int dmg = c.GetCombatStats().MaxDamage;
            var json = SaveData.CharacterToJson(c, includeVault: false);
            var text = MiniJson.Write(json);
            StringAssert.DoesNotContain("damage", text.ToLowerInvariant(), "o JSON não guarda status calculado");
            var back = SaveData.CharacterFromJson(json, 2);
            back.Stats = c.Stats;
            Assert.AreEqual(dmg, back.GetCombatStats().MaxDamage);
            Assert.AreEqual(sword.Durability, back.Equipment[EquipSlot.RightHand].Durability);
        }
    }
}
