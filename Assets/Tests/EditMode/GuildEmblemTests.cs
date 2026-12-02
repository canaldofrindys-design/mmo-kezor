using System.Collections.Generic;
using System.Linq;
using Kezor.Core.Visual;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>Brasão da guilda tirado do nome (art bible §4).</summary>
    public class GuildEmblemTests
    {
        [Test]
        public void SameName_GivesTheSameEmblem_IgnoringCase()
        {
            var a = GuildEmblem.Of("Alvorada");
            var b = GuildEmblem.Of("ALVORADA");
            Assert.AreEqual((a.Field, a.Field2, a.Division, a.Charge, a.ChargeColor), (b.Field, b.Field2, b.Division, b.Charge, b.ChargeColor));
        }

        [Test]
        public void EveryEmblem_UsesPaletteColors_AndTwoDifferentFields()
        {
            var seen = new HashSet<(int, int, GuildEmblem.DivisionKind, GuildEmblem.ChargeKind, int)>();
            for (int i = 0; i < 500; i++)
            {
                var e = GuildEmblem.Of("Guilda" + i);
                Assert.That(e.Field, Is.InRange(0, KezorPalette.Interface.BrasaoCampo.Length - 1));
                Assert.That(e.Field2, Is.InRange(0, KezorPalette.Interface.BrasaoCampo.Length - 1));
                Assert.AreNotEqual(e.Field, e.Field2, "a partição se vê");
                Assert.That(e.ChargeColor, Is.InRange(0, KezorPalette.Interface.BrasaoCarga.Length - 1));
                seen.Add((e.Field, e.Field2, e.Division, e.Charge, e.ChargeColor));
            }
            Assert.Greater(seen.Count, 300, "500 nomes dão brasões bem variados");
        }
    }
}
