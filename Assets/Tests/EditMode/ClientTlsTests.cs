// Story: production/epics/seguranca-login-tls/story-003-tls-no-cliente.md (ADR-0012 Decisão 3: texto puro só em loopback)
using Kezor.Core.Net;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class ClientTlsTests
    {
        [TestCase("127.0.0.1", true)]
        [TestCase("127.5.5.5", true)]
        [TestCase("localhost", true)]
        [TestCase("LOCALHOST", true)]
        [TestCase("::1", true)]
        [TestCase("[::1]", true)]
        [TestCase("192.168.0.10", false)]
        [TestCase("jogo.exemplo.com", false)]
        [TestCase("", false)]
        public void LoopbackDetection(string host, bool expected) => Assert.AreEqual(expected, ClientTls.IsLoopback(host));

        [Test]
        public void PlaintextOnlyToLoopbackWhenTheRuleIsOn()
        {
            Assert.IsTrue(ClientTls.PlaintextAllowed("127.0.0.1", null, requireTlsForRemote: true));
            Assert.IsFalse(ClientTls.PlaintextAllowed("jogo.exemplo.com", null, requireTlsForRemote: true));
            Assert.IsTrue(ClientTls.PlaintextAllowed("jogo.exemplo.com", null, requireTlsForRemote: false), "regra desligada até o VPS ter certificado");
            Assert.IsFalse(ClientTls.PlaintextAllowed("127.0.0.1", new[] { "pin" }, requireTlsForRemote: false), "com pin é sempre TLS");
        }

        [Test]
        public void NoCertificateIsNeverAccepted() => Assert.IsFalse(ClientTls.PinAccepted(null, new[] { "x" }));
    }
}
