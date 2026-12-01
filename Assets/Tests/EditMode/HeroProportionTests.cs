// Guia de arte (design/art/art-bible.md, seções 3 e 5): proporção dos heróis dentro do esqueleto atual
using Kezor.Core.Visual;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>
    /// O ajuste de proporção mexe só na malha: a cabeça encolhe em volta do pescoço, os membros afinam sem mudar de
    /// comprimento, as ombreiras abrem e o tronco fica onde está. Assim os ossos, as animações e as listas de pele
    /// escondida (posições do Blender) continuam valendo.
    /// </summary>
    public class HeroProportionTests
    {
        private const float Eps = 1e-5f;
        private static readonly HeroProportion P = HeroProportion.Default;

        [Test]
        public void Head_ShrinksAroundTheNeck()
        {
            var neck = P.Apply(HeroPart.Head, 0f, 0f, HeroProportion.NeckZ);
            var top = P.Apply(HeroPart.Head, 0f, 0f, 1.77f);

            Assert.AreEqual(HeroProportion.NeckZ, neck.z, Eps, "o pescoço não sai do lugar");
            Assert.AreEqual(HeroProportion.NeckZ + 0.30f * P.Head, top.z, Eps);
            Assert.Less(top.z, 1.77f);
        }

        [Test]
        public void Arm_TapersTowardTheWristWithoutChangingLength()
        {
            float x = HeroProportion.ArmX + 0.06f;
            var shoulder = P.Apply(HeroPart.Arm, x, 0.05f, HeroProportion.ArmTop);
            var wrist = P.Apply(HeroPart.Arm, x, 0.05f, HeroProportion.ArmBottom);

            Assert.AreEqual(x, shoulder.x, Eps, "no ombro a largura é a original");
            Assert.AreEqual(HeroProportion.ArmX + 0.06f * P.ArmEnd, wrist.x, Eps);
            Assert.AreEqual(0.05f * P.ArmEnd, wrist.y, Eps);
            Assert.AreEqual(HeroProportion.ArmBottom, wrist.z, Eps, "o comprimento do braço não muda");
        }

        [Test]
        public void Limbs_AreMirroredOnTheRightSide()
        {
            var left = P.Apply(HeroPart.Leg, HeroProportion.LegX + 0.05f, 0f, 0.3f);
            var right = P.Apply(HeroPart.Leg, -(HeroProportion.LegX + 0.05f), 0f, 0.3f);

            Assert.AreEqual(left.x, -right.x, Eps);
            Assert.AreEqual(left.z, right.z, Eps);
        }

        [Test]
        public void Shoulder_MovesOutAndUpButTheChestStays()
        {
            var pad = P.Apply(HeroPart.Shoulder, 0.40f, 0f, 1.40f);
            var chest = P.Apply(HeroPart.Shoulder, 0.10f, 0.1f, 1.30f);
            var belly = P.Apply(HeroPart.Shoulder, 0.35f, 0f, 1.00f);

            Assert.AreEqual(0.40f + P.ShoulderOut, pad.x, Eps);
            Assert.AreEqual(1.40f + P.ShoulderUp, pad.z, Eps);
            Assert.AreEqual((0.10f, 0.1f, 1.30f), chest);
            Assert.AreEqual((0.35f, 0f, 1.00f), belly);
        }

        [Test]
        public void OffAndNone_LeaveTheMeshUnchanged()
        {
            foreach (var part in new[] { HeroPart.Head, HeroPart.Arm, HeroPart.Leg, HeroPart.Shoulder })
            {
                var (x, y, z) = HeroProportion.Off.Apply(part, 0.33f, 0.04f, 1.30f);
                Assert.AreEqual(0.33f, x, Eps, part.ToString());
                Assert.AreEqual(0.04f, y, Eps, part.ToString());
                Assert.AreEqual(1.30f, z, Eps, part.ToString());
            }
            Assert.AreEqual((0.33f, 0.04f, 1.30f), P.Apply(HeroPart.None, 0.33f, 0.04f, 1.30f));
        }
    }
}
