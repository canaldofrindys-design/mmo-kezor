// Espera da dica (interaction-patterns.md, Animation Standards): 250 ms antes da primeira dica, e sem espera para a próxima
// logo depois, para varrer a mochila continuar rápido.
using Kezor.Core.Visual;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class HoverDelayTests
    {
        private static readonly object SlotA = new object(), SlotB = new object();

        [Test]
        public void FirstTip_WaitsTheDelay()
        {
            var d = new HoverDelay();
            Assert.IsFalse(d.Ready(SlotA, 10.0));
            Assert.IsFalse(d.Ready(SlotA, 10.0 + HoverDelay.Seconds - 0.01));
            Assert.IsTrue(d.Ready(SlotA, 10.0 + HoverDelay.Seconds));
        }

        [Test]
        public void Remaining_CountsDownToZero()
        {
            var d = new HoverDelay();
            d.Ready(SlotA, 0);
            Assert.AreEqual(HoverDelay.Seconds - 0.1, d.Remaining(0.1), 1e-9);
            Assert.AreEqual(0, d.Remaining(1), 1e-9);
        }

        [Test]
        public void PassingOverWithoutStopping_NeverShows_AndNextStillWaits()
        {
            var d = new HoverDelay();
            Assert.IsFalse(d.Ready(SlotA, 0));
            d.Leave(0.1);
            Assert.IsFalse(d.Ready(SlotB, 0.15), "nenhuma dica abriu antes: a próxima também espera");
        }

        [Test]
        public void MovingToAnotherSlot_WhileTipIsOpen_ShowsAtOnce()
        {
            var d = new HoverDelay();
            d.Ready(SlotA, 0); Assert.IsTrue(d.Ready(SlotA, 0.3));
            Assert.IsTrue(d.Ready(SlotB, 0.31));
        }

        [Test]
        public void ShortlyAfterATipClosed_NextShowsAtOnce_LaterItWaitsAgain()
        {
            var d = new HoverDelay();
            d.Ready(SlotA, 0); d.Ready(SlotA, 0.3);
            d.Leave(0.4);
            Assert.IsTrue(d.Ready(SlotB, 0.4 + HoverDelay.WarmSeconds - 0.05));
            d.Leave(1.0);
            Assert.IsFalse(d.Ready(SlotA, 1.0 + HoverDelay.WarmSeconds + 0.1), "passou a janela: espera de novo");
        }
    }
}
