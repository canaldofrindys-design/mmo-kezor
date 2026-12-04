// Guia de arte (design/art/art-bible.md, seção 2: Mood & Atmosphere) e Core/Visual/MapGrade.cs
using Kezor.Core.Visual;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>
    /// O grading gótico vale para todo mapa: tira cor e sobe o contraste sem passar do ponto, a sombra fica mais fria que a luz
    /// (pedra fria embaixo, brasa em cima) e a vinheta extra continua discreta para o herói ler primeiro.
    /// </summary>
    public class MapGradeTests
    {
        private static readonly int[] Maps =
        {
            MapDefinition.ValeId, MapDefinition.SwampId, MapDefinition.CryptId, MapDefinition.EscarpId, MapDefinition.CatacombsId,
            MapDefinition.FrostPeakId, MapDefinition.SaltDunesId, MapDefinition.GloomMarshId, MapDefinition.BrokenCitadelId,
            MapDefinition.VigilId, MapDefinition.ArenaId, MapDefinition.FortressId,
        };

        [Test]
        public void EveryMap_IsDesaturatedAndContrasty_WithinLimits()
        {
            foreach (var id in Maps)
            {
                var g = MapGrade.For(id);
                Assert.That(g.Saturation, Is.InRange(-30f, -5f), $"mapa {id}");
                Assert.That(g.Contrast, Is.InRange(5f, 20f), $"mapa {id}");
                Assert.That(g.Vignette, Is.InRange(0f, 0.15f), $"mapa {id}");
                Assert.That(g.Balance, Is.InRange(-100f, 100f), $"mapa {id}");
            }
        }

        [Test]
        public void ShadowsAreColderThanHighlights()
        {
            foreach (var id in Maps)
            {
                var g = MapGrade.For(id);
                float warmShadow = g.Shadows.r - g.Shadows.b, warmLight = g.Highlights.r - g.Highlights.b;
                Assert.Less(warmShadow, warmLight, $"mapa {id}: a sombra deve ser mais fria que a luz");
            }
        }

        [Test]
        public void Tints_StayInRange_AndNoneIsNeutral()
        {
            foreach (var id in Maps)
            {
                var g = MapGrade.For(id);
                foreach (var c in new[] { g.Shadows, g.Highlights })
                {
                    Assert.That(c.r, Is.InRange(0f, 1f)); Assert.That(c.g, Is.InRange(0f, 1f)); Assert.That(c.b, Is.InRange(0f, 1f));
                }
            }
            Assert.AreEqual(0f, MapGrade.None.Saturation);
            Assert.AreEqual(0.5f, MapGrade.None.Shadows.r);
        }
    }
}
