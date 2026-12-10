// Story: production/epics/itens-runas-forja/story-003-vinculado-checagem-unica.md (TR-items-009)
using System.IO;
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.Server;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class BoundItemTests
    {
        private static readonly ItemDefinition QuestSeal = new ItemDefinition { Id = 98001, Name = "Selo do Teste", Kind = ItemKind.Material, Bound = true, MaxStack = 5 };

        [Test]
        public void TheSingleCheckRefusesBoundAndAllowsTheRest()
        {
            var bound = new Item(QuestSeal);
            var normal = new Item(ItemDatabase.IronBlade);
            foreach (LeaveReason why in System.Enum.GetValues(typeof(LeaveReason)))
            {
                Assert.IsFalse(ItemRules.CanLeaveOwner(bound, why, out var err), why.ToString());
                Assert.IsNotEmpty(err);
                Assert.IsTrue(ItemRules.CanLeaveOwner(normal, why, out err), why.ToString());
                Assert.IsEmpty(err);
            }
            Assert.IsFalse(ItemRules.CanLeaveOwner(new Item(QuestSeal) { Quantity = 3 }, LeaveReason.Trade), "empilhável vinculado também");
        }

        private static (GameServer gs, Character a, int slot) Hero()
        {
            var gs = new GameServer(new SystemRandom(5), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999 });
            gs.Handle(1, "CREATE Ana GUA");
            gs.Handle(2, "CREATE Beto GUA");
            var a = gs.GetCharacter(1)!; var b = gs.GetCharacter(2)!;
            a.X = MapDefinition.ValeCenter - 2; a.Z = MapDefinition.ValeCenter - 7; b.X = MapDefinition.ValeCenter - 0.5f; b.Z = MapDefinition.ValeCenter - 7;
            Assert.IsTrue(a.Inventory.TryAdd(new Item(QuestSeal), out var slot));
            return (gs, a, slot);
        }

        [Test]
        public void EveryPathRefusesTheBoundItemWithItsMessage()
        {
            var (gs, a, slot) = Hero();
            StringAssert.Contains("não pode ser largado", gs.Handle(1, $"DROP {slot}"));
            StringAssert.Contains("não pode ser vendido", gs.Handle(1, $"SHOP ADD {slot} 1000"));
            StringAssert.StartsWith("OK", gs.Handle(1, "TRADE Beto"));
            StringAssert.StartsWith("OK", gs.Handle(2, "TRADE ACCEPT"));
            StringAssert.Contains("não pode ser trocado", gs.Handle(1, $"TRADE ADD {slot}"));
            Assert.IsFalse(new Vault().CanStore(a.Inventory.Get(slot)!, out var err));
            StringAssert.Contains("baú", err);
            Assert.IsNotNull(a.Inventory.Get(slot), "o item continua com o dono");
        }

        /// <summary>Raiz do projeto: sobe a partir da pasta atual (Unity: raiz do projeto; dotnet test: bin/…).</summary>
        private static string? CoreDir()
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
                for (var d = new DirectoryInfo(start); d != null; d = d.Parent)
                {
                    var core = Path.Combine(d.FullName, "Assets", "Scripts", "Core");
                    if (Directory.Exists(core)) return core;
                }
            return null;
        }

        [Test]
        public void NoOtherBoundCheckInTheCore()
        {
            var core = CoreDir();
            if (core == null) Assert.Ignore("código-fonte do Core não encontrado a partir da pasta do teste");
            var offenders = Directory.GetFiles(core!, "*.cs", SearchOption.AllDirectories)
                .Where(f => !f.EndsWith("ItemRules.cs") && !f.EndsWith("ItemDatabase.cs"))
                .SelectMany(f => File.ReadAllLines(f).Select((l, i) => (f, i, l)))
                .Where(x => !x.l.TrimStart().StartsWith("//") && x.l.Contains("Def.Bound"))
                .Select(x => $"{Path.GetFileName(x.f)}:{x.i + 1}")
                .ToList();
            Assert.IsEmpty(offenders, "use ItemRules.CanLeaveOwner: " + string.Join(", ", offenders));
        }
    }
}
