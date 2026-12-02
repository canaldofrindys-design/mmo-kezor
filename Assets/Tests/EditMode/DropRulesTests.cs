// Opções dos itens que caem seguindo o MU (regras do OpenMU; design/balance/drops-mu.md e monsters-and-drops.md §3.1).
using System.Collections.Generic;
using System.Linq;
using Kezor.Core;
using Kezor.Core.Items;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class DropRulesTests
    {
        private static List<Item> Equipment(MonsterDefinition m, int kills, int seed)
        {
            var rng = new SystemRandom(seed);
            var all = new List<Item>();
            for (int i = 0; i < kills; i++) all.AddRange(DropSystem.Roll(m, rng).Where(d => d.Def.IsUpgradable && !d.Def.IsJewel));
            return all;
        }

        [Test]
        public void DroppedItems_HaveLuck25AndSkill50AndOptionUpTo3_LikeMu()
        {
            // Arrange + Act: 40 000 mortes do Lince da Geada (nível 82) dão uns 4 800 itens
            var items = Equipment(MonsterCatalog.FrostLynx, 40000, 21);
            Assume.That(items.Count, Is.GreaterThan(3000));

            // Assert: proporções do MU com folga de 3 pontos; opção de 1 a 3, e o 3 aparece
            double luck = items.Count(i => i.Luck) / (double)items.Count;
            var withSkill = items.Where(i => i.Def.WeaponSkill != 0 && i.Ascended == AscendedOption.None).ToList();
            double skill = withSkill.Count(i => i.Skill) / (double)withSkill.Count;
            double option = items.Count(i => i.AdditionalOption > 0) / (double)items.Count;
            Assert.That(luck, Is.InRange(0.22, 0.28), "sorte");
            Assert.That(skill, Is.InRange(0.47, 0.53), "skill");
            Assert.That(option, Is.InRange(0.22, 0.28), "opção adicional");
            Assert.That(items.Max(i => i.AdditionalOption), Is.EqualTo(DropSystem.MaxDroppedOption));
            Assert.IsFalse(items.Any(i => i.Skill && i.Def.WeaponSkill == 0), "skill em item que não tem skill");
        }

        [Test]
        public void ExcellentDrop_ComesWithoutRefineAndWithTheWeaponSkill()
        {
            // Arrange + Act: chefe (20% dos itens dele são excelentes)
            var items = Equipment(MonsterCatalog.BlackGlassSovereign, 3000, 5);
            var excellent = items.Where(i => i.Ascended != AscendedOption.None).ToList();
            Assume.That(excellent.Count, Is.GreaterThan(100));

            // Assert
            Assert.IsTrue(excellent.All(i => i.Level == 0), "excelente com refino");
            Assert.IsTrue(excellent.Where(i => i.Def.WeaponSkill != 0).All(i => i.Skill), "excelente sem a skill da arma");
            Assert.IsTrue(items.Any(i => i.Ascended == AscendedOption.None && i.Level > 0), "os comuns continuam caindo com refino");
        }
    }
}
