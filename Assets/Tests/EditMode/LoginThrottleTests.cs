// Story: production/epics/seguranca-login-tls/story-004-login-throttle.md (ADR-0012 Decisão 7)
using Kezor.Core.Server.Security;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class LoginThrottleTests
    {
        [Test]
        public void FiveErrorsFromOneIpInAMinuteWaitThirtySeconds()
        {
            var t = new LoginThrottle();
            for (int i = 0; i < 4; i++) t.Failed("1.1.1.1", "conta" + i, i * 10);
            Assert.IsNull(t.Blocked("1.1.1.1", "outra", 40));
            t.Failed("1.1.1.1", "conta4", 59);
            StringAssert.StartsWith("ERR muitas tentativas erradas, espere 30 s", t.Blocked("1.1.1.1", "outra", 59));
            Assert.IsNull(t.Blocked("2.2.2.2", "outra", 59), "outro IP não é afetado");
            Assert.IsNull(t.Blocked("1.1.1.1", "outra", 89.5), "a espera conta a partir do último erro");
        }

        [Test]
        public void OldErrorsLeaveTheIpWindow()
        {
            var t = new LoginThrottle();
            t.Failed("1.1.1.1", "a", 0);
            for (int i = 1; i <= 4; i++) t.Failed("1.1.1.1", "a" + i, 60 + i);
            Assert.IsNull(t.Blocked("1.1.1.1", "x", 65), "o erro do segundo 0 já saiu da janela de 60 s");
        }

        [Test]
        public void FiveErrorsOnOneAccountFromManyIpsWaitSixtySeconds()
        {
            var t = new LoginThrottle();
            for (int i = 0; i < 5; i++) t.Failed("10.0.0." + i, i % 2 == 0 ? "Alex" : "alex", i * 200);
            var msg = t.Blocked("10.0.0.99", "ALEX", 800);
            Assert.IsNotNull(msg, "conta sem distinguir maiúsculas, vindo de qualquer IP");
            StringAssert.Contains("espere 60 s", msg);
            Assert.IsNull(t.Blocked("10.0.0.99", "bob", 800));
            Assert.IsNull(t.Blocked("10.0.0.99", "alex", 861), "nunca bloqueia a conta de vez");
        }

        [Test]
        public void MissingAccountsAreThrottledTheSameWay()
        {
            var t = new LoginThrottle();
            for (int i = 0; i < 5; i++) t.Failed("10.0.0." + i, "fantasma", i);
            Assert.IsNotNull(t.Blocked("9.9.9.9", "fantasma", 5));
        }

        [Test]
        public void AccountErrorsOlderThanFifteenMinutesDoNotCount()
        {
            var t = new LoginThrottle();
            t.Failed("10.0.0.1", "alex", 0);
            for (int i = 1; i <= 4; i++) t.Failed("10.0.0." + (i + 1), "alex", 901 + i);
            Assert.IsNull(t.Blocked("10.0.0.50", "alex", 906));
        }

        [Test]
        public void AtMostThreeNewAccountsPerIpPerHour()
        {
            var t = new LoginThrottle();
            Assert.IsTrue(t.CanRegister("1.1.1.1", 0));
            Assert.IsTrue(t.CanRegister("1.1.1.1", 10));
            Assert.IsTrue(t.CanRegister("1.1.1.1", 20));
            Assert.IsFalse(t.CanRegister("1.1.1.1", 30));
            Assert.IsTrue(t.CanRegister("2.2.2.2", 30), "outro IP");
            Assert.IsTrue(t.CanRegister("1.1.1.1", 3600), "uma hora depois do primeiro abre vaga");
            Assert.IsFalse(t.CanRegister("1.1.1.1", 3601));
        }

        [Test]
        public void OldEntriesAreForgotten()
        {
            var t = new LoginThrottle();
            for (int i = 0; i < 100000; i++) t.Failed("ip" + i, "conta" + i, 0);
            Assert.GreaterOrEqual(t.TrackedKeys, 200000);
            t.Failed("novo", "nova", 2 * 3600);
            Assert.AreEqual(2, t.TrackedKeys, "só o IP e a conta do erro novo continuam guardados");
        }
    }
}
