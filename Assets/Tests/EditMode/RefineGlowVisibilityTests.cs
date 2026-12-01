// Story: production/epics/itens-runas-forja/story-006-brilho-no-heroi.md (AC-2, parte de dados)
// O brilho é desenhado no cliente (Gear.RuneTier, ADR-0007) a partir do nível de runa que chega no @S. Estes testes
// conferem o caminho até o 2º cliente: equipar, refinar e trocar a arma chegam ao ClientState de quem olha.
// A cor na tela e a assinatura do Alex (AC-1 e AC-3) só se conferem na Unity.
using System.Collections.Generic;
using System.Linq;
using Kezor.Core;
using Kezor.Core.Items;
using Kezor.Core.Net;
using Kezor.Core.Server;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class RefineGlowVisibilityTests
    {
        private static GameServer NewServer() =>
            new GameServer(new SystemRandom(1), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999, AutosaveSeconds = 0 });

        /// <summary>Roda até o próximo snapshot e entrega as linhas da sessão 2 ao cliente dela.</summary>
        private static void SnapTo(GameServer gs, ClientState viewer)
        {
            for (int i = 0; i < 3; i++) gs.Tick(1f / 30);
            gs.DrainOutbox(1);
            foreach (var l in gs.DrainOutbox(2) ?? new List<string>()) viewer.Process(l);
        }

        /// <summary>Dá ao herói da sessão 1 uma Lâmina de Ferro no nível pedido e equipa pela linha de comando.</summary>
        private static void EquipBlade(GameServer gs, int level)
        {
            var c = gs.GetCharacter(1)!;
            c.Stats.Strength = 500;   // arma alta pede mais força; aqui só interessa o que chega ao outro cliente
            StringAssert.StartsWith("OK", gs.Handle(1, $"GM ITEM {ItemDatabase.IronBlade.Id} {level}"));
            int slot = c.Inventory.Items().First(x => x.item.Def.Id == ItemDatabase.IronBlade.Id && x.item.Level == level).slot;
            StringAssert.StartsWith("OK", gs.Handle(1, "EQUIP " + slot));
        }

        private static Appearance.Piece WeaponSeenBy(ClientState viewer, GameServer gs)
        {
            int id = gs.GetCharacter(1)!.Id;
            Assert.IsTrue(viewer.Entities.TryGetValue(id, out var e), "o 2º cliente vê o herói");
            return e!.Appearance[EquipSlot.RightHand];
        }

        [Test]
        public void SecondClient_SeesTheRuneLevelOfTheEquippedWeapon()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Brilhante GUA"); gs.Handle(2, "CREATE Olhador GUA");
            var viewer = new ClientState();
            EquipBlade(gs, 9);
            SnapTo(gs, viewer);
            var w = WeaponSeenBy(viewer, gs);
            Assert.AreEqual(ItemDatabase.IronBlade.Id, w.Id);
            Assert.AreEqual(9, w.Level, "+9 tem de chegar para o brilho dourado");
        }

        [Test]
        public void SecondClient_FollowsEachTierChangeWithoutAFullRefresh()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Trocador GUA"); gs.Handle(2, "CREATE Plateia GUA");
            var viewer = new ClientState();
            SnapTo(gs, viewer);
            foreach (int level in new[] { 6, 7, 9, 11, 13, 15 })
            {
                EquipBlade(gs, level);
                SnapTo(gs, viewer);
                Assert.AreEqual(level, WeaponSeenBy(viewer, gs).Level, $"+{level} chegou no snapshot de diferença");
            }
            Assert.IsFalse(viewer.RefreshWanted, "nada fora de sincronia");
        }

        [Test]
        public void SecondClient_SeesTheGlowGoWhenTheWeaponIsRemoved()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Desarmado GUA"); gs.Handle(2, "CREATE Testemunha GUA");
            var viewer = new ClientState();
            EquipBlade(gs, 13);
            SnapTo(gs, viewer);
            Assert.AreEqual(13, WeaponSeenBy(viewer, gs).Level);
            StringAssert.StartsWith("OK", gs.Handle(1, "UNEQUIP RightHand"));
            SnapTo(gs, viewer);
            Assert.IsTrue(WeaponSeenBy(viewer, gs).Empty, "sem arma, sem brilho");
        }
    }
}
