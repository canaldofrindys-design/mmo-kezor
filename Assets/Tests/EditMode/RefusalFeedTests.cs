// Recusa visível (design/ux/interaction-patterns.md, "Erro do servidor"): a recusa de algo que o jogador fez aparece na HUD
// com som; a de um comando que o cliente manda sozinho fica só no chat; a mesma recusa repetida não vira uma rajada de sons.
using Kezor.Core.Net;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class RefusalFeedTests
    {
        [Test]
        public void PlayerAction_Refused_ShowsCapitalizedReasonAndAsksForSound()
        {
            var f = new RefusalFeed();
            Assert.IsTrue(f.Push("SKILL 3 12", "ERR mana insuficiente", now: 10));
            Assert.IsTrue(f.Visible(10));
            Assert.AreEqual("Mana insuficiente", f.Display);
        }

        [Test]
        public void OkAndFail_AreNotRefusals()
        {
            var f = new RefusalFeed();
            Assert.IsFalse(f.Push("BUY 5", "OK comprou Poção", 1));
            Assert.IsFalse(f.Push("FORGE 3,4", "FAIL Runa do Eclipse (60%): falhou", 1), "falha da Forja é resultado, não recusa");
            Assert.IsFalse(f.Visible(1));
        }

        [TestCase("GUILD INFO")]
        [TestCase("SIEGE LIST")]
        [TestCase("SHOP MINE")]
        [TestCase("ASC INFO")]
        [TestCase("PING")]
        [TestCase("REFRESH")]
        [TestCase("FORGEPREVIEW 3,4")]
        [TestCase("SELECT Herói")]
        [TestCase("")]
        public void QuietCommands_StayInChatOnly(string cmd)
        {
            var f = new RefusalFeed();
            Assert.IsFalse(f.Push(cmd, "ERR você não está numa guilda", 1));
            Assert.IsFalse(f.Visible(1));
        }

        [Test]
        public void SameRefusalRepeated_CountsUp_AndSoundWaitsForTheGap()
        {
            var f = new RefusalFeed();
            Assert.IsTrue(f.Push("MOVE 1 2", "ERR você está caído", 0));
            Assert.IsFalse(f.Push("MOVE 1 3", "ERR você está caído", 0.5), "segundo clique logo depois: sem som");
            Assert.AreEqual("Você está caído  (×2)", f.Display);
            Assert.IsTrue(f.Push("MOVE 1 4", "ERR você está caído", 0 + RefusalFeed.SoundGap + 0.1), "passou o intervalo: toca de novo");
            Assert.AreEqual(3, f.Repeats);
        }

        [Test]
        public void DifferentRefusal_ResetsCounterAndPlaysSound()
        {
            var f = new RefusalFeed();
            f.Push("MOVE 1 2", "ERR você está caído", 0);
            f.Push("MOVE 1 2", "ERR você está caído", 0.2);
            Assert.IsTrue(f.Push("BUY 5", "ERR ouro insuficiente", 0.4));
            Assert.AreEqual("Ouro insuficiente", f.Display);
        }

        [Test]
        public void Line_GoesAwayAfterShowSeconds_AndCounterRestarts()
        {
            var f = new RefusalFeed();
            f.Push("BUY 5", "ERR ouro insuficiente", 0);
            Assert.IsTrue(f.Visible(RefusalFeed.ShowSeconds - 0.01));
            Assert.IsFalse(f.Visible(RefusalFeed.ShowSeconds));
            Assert.IsTrue(f.Push("BUY 5", "ERR ouro insuficiente", RefusalFeed.ShowSeconds + 1));
            Assert.AreEqual(1, f.Repeats);
        }

        [Test]
        public void Clear_HidesTheLine()
        {
            var f = new RefusalFeed();
            f.Push("BUY 5", "ERR ouro insuficiente", 0);
            f.Clear();
            Assert.IsFalse(f.Visible(0.1));
        }
    }
}
