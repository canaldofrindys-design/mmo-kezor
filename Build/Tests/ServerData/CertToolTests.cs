// Story: production/epics/seguranca-login-tls/story-001-pin-spki-e-gen-cert.md (ADR-0012, Verification Required 4)
using System;
using System.IO;
using Kezor.Core.Server.Security;
using Kezor.Server.Security;
using NUnit.Framework;

namespace Kezor.Tests.ServerData
{
    public class CertToolTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void CorePinEqualsDotNetPin(bool rsa)
        {
            using var cert = CertTool.Create("teste", DateTimeOffset.UtcNow, rsa);
            Assert.AreEqual(CertTool.PinOf(cert), SpkiPin.Of(cert.RawData));
        }

        [Test]
        public void GenCertWritesPfxPrintsPinAndStartsOneDayBefore()
        {
            var dir = Path.Combine(Path.GetTempPath(), "kezor-cert-" + Guid.NewGuid().ToString("N"));
            var path = Path.Combine(dir, "server.pfx");
            try
            {
                var pin = CertTool.Generate(path, force: false, password: null, out var error);
                Assert.IsNotNull(pin, error);
                Assert.IsTrue(SpkiPin.IsValid(pin!));
                using var loaded = CertTool.Load(path, null);
                Assert.IsTrue(loaded.HasPrivateKey);
                Assert.AreEqual(pin, SpkiPin.Of(loaded.RawData), "o pin impresso é o do arquivo");
                var startsBefore = DateTime.UtcNow - loaded.NotBefore.ToUniversalTime();
                Assert.That(startsBefore.TotalHours, Is.InRange(23.0, 25.0));

                Assert.IsNull(CertTool.Generate(path, force: false, password: null, out error), "não sobrescreve sem --force");
                StringAssert.Contains("--force", error);
                var pin2 = CertTool.Generate(path, force: true, password: null, out error);
                Assert.IsNotNull(pin2);
                Assert.AreNotEqual(pin, pin2, "--force gera chave nova");
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }
    }
}
