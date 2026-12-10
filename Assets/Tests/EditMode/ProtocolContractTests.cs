// Story: production/epics/rede-protocolo-tick/story-009-contratos-do-protocolo.md (ADR-0004, ADR-0001; TR-combat-003, TR-platform-005)
using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Kezor.Core.Characters;
using Kezor.Core.Combat;
using Kezor.Core.Items;
using Kezor.Core.Server;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>
    /// Enums que vão como número no protocolo (snapshot, @EV, save): valor novo só no fim. Se este teste quebrar porque
    /// alguém inseriu um valor no meio, o cliente velho e os saves passam a ler outra coisa: ponha o valor novo no fim.
    /// </summary>
    public class ProtocolContractTests
    {
        private static void Pinned<T>(params string[] namesInOrder) where T : struct, Enum
        {
            for (int i = 0; i < namesInOrder.Length; i++)
            {
                Assert.IsTrue(Enum.TryParse<T>(namesInOrder[i], out var v), $"{typeof(T).Name}.{namesInOrder[i]} sumiu (não renomeie nem apague valor do protocolo)");
                Assert.AreEqual(i, Convert.ToInt32(v), $"{typeof(T).Name}.{namesInOrder[i]} mudou de número: valor novo só no fim");
            }
            int max = Enum.GetValues(typeof(T)).Cast<T>().Max(x => Convert.ToInt32(x));
            Assert.GreaterOrEqual(max, namesInOrder.Length - 1);
        }

        [Test]
        public void HitTypeNumbersAreFixed() => Pinned<HitType>("Miss", "Normal", "Critical", "Surge", "Combo", "Dot");

        [Test]
        public void OtherProtocolEnumsAreFixed()
        {
            Pinned<BuffKind>("None", "Damage", "Defense", "Speed", "FlatDamage");
            // 1 a 6 eram as classes removidas em 2026-12-10: não reaproveite esses números (saves e ranking antigos)
            Pinned<CharacterClass>("Warden");
            Assert.IsTrue(Enum.GetValues(typeof(CharacterClass)).Cast<CharacterClass>().All(c => (int)c == 0 || (int)c > 6), "1 a 6 ficam reservados");
            Pinned<GuildRank>("Member", "Officer", "Leader");
            Pinned<EquipSlot>("None", "RightHand", "LeftHand", "Helm", "Armor", "Pants", "Gloves", "Boots", "Wings", "Mount", "Pet", "Amulet", "Ring1", "Ring2");
            Pinned<ItemKind>("Sword", "Axe", "Staff", "Bow", "Shield", "Helm", "Armor", "Pants", "Gloves", "Boots", "Rune", "Potion", "Wings", "Mount", "Pet", "Material", "Lance", "Gauntlet", "Tome", "Ring", "Amulet", "SkillBook");
            Pinned<ItemRarity>("Normal", "Ascended");
            Pinned<StatType>("Strength", "Agility", "Vitality", "Energy", "Command");
        }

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
        public void CoreNeverTouchesUnityEngine()
        {
            var core = CoreDir();
            if (core == null) Assert.Ignore("código-fonte do Core não encontrado a partir da pasta do teste");
            var offenders = Directory.GetFiles(core!, "*.cs", SearchOption.AllDirectories)
                .SelectMany(f => File.ReadAllLines(f).Select((l, i) => (f, i, l)))
                .Where(x => !x.l.TrimStart().StartsWith("//") && !x.l.TrimStart().StartsWith("///") && Regex.IsMatch(x.l, @"\bUnityEngine\b"))
                .Select(x => $"{Path.GetFileName(x.f)}:{x.i + 1}")
                .ToList();
            Assert.IsEmpty(offenders, "o Core é C# puro (ADR-0001): " + string.Join(", ", offenders));
        }
    }
}
