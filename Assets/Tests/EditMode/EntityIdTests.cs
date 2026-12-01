// Story: production/epics/rede-protocolo-tick/story-004-ids-unicos-por-world.md (ADR-0014 Decisão 3)
using System;
using System.Collections.Generic;
using System.Linq;
using Kezor.Core;
using Kezor.Core.Server;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class EntityIdTests
    {
        [Test]
        public void CounterOnlyGoesUp()
        {
            var ids = new EntityIds();
            Assert.AreEqual(1, ids.Next());
            Assert.AreEqual(2, ids.Next());
            Assert.AreEqual(2, ids.Last);
            var full = new EntityIds(int.MaxValue);
            Assert.AreEqual(int.MaxValue, full.Next());
            Assert.Throws<InvalidOperationException>(() => full.Next(), "esgotou: lança em vez de repetir");
        }

        [Test]
        public void TwentyThousandEntriesNeverRepeatAnIdAmongLiveEntities()
        {
            var gs = new GameServer(new SystemRandom(3), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999, AutosaveSeconds = 0 });
            int maxMonsterAtStart = gs.Monsters.Keys.Max();
            var heroIds = new HashSet<int>();
            for (int i = 0; i < 20000; i++)
            {
                int session = 100 + i;
                gs.Connect(session);
                StringAssert.StartsWith("OK", gs.Handle(session, $"CREATE Her{i} GUA"));
                int id = gs.GetCharacter(session)!.Id;
                Assert.IsTrue(heroIds.Add(id), $"id {id} repetido entre heróis");
                Assert.Greater(id, maxMonsterAtStart, "herói nunca ganha id de monstro");
                if (i % 500 == 0)
                {   // alguns drops no chão e ticks no meio
                    var c = gs.GetCharacter(session)!;
                    int slot = Enumerable.Range(0, 64).FirstOrDefault(s => c.Inventory.Get(s) != null && Kezor.Core.Items.ItemRules.CanLeaveOwner(c.Inventory.Get(s)!, Kezor.Core.Items.LeaveReason.Drop, out _));
                    gs.Handle(session, "DROP " + slot);
                    gs.Tick(0.05f);
                }
                if (i % 100 != 0) gs.Disconnect(session);   // quase todos saem (200 ficam)
            }
            var live = gs.Monsters.Keys.Concat(gs.GroundItems.Keys)
                .Concat(Enumerable.Range(100, 20000).Select(s => gs.GetCharacter(s)).Where(c => c != null).Select(c => c!.Id))
                .ToList();
            Assert.AreEqual(live.Count, live.Distinct().Count(), "nenhum id repetido entre heróis, monstros e drops vivos");
            Assert.Greater(gs.GroundItems.Count, 0, "o teste largou itens no chão");
        }
    }
}
