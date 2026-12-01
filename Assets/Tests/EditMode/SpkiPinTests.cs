// Story: production/epics/seguranca-login-tls/story-001-pin-spki-e-gen-cert.md (ADR-0012 Decisão 2)
using System;
using Kezor.Core.Net;
using Kezor.Core.Server.Security;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class SpkiPinTests
    {
        // Certificados públicos de teste (sem chave privada), gerados com openssl; os pins esperados vêm de
        // "openssl x509 -pubkey | openssl pkey -pubin -outform der | openssl dgst -sha256 -binary | base64".
        private const string EcCert = "MIIBgjCCASegAwIBAgIUG2nV2GkvERgc55CSF2qMsZB11W8wCgYIKoZIzj0EAwIwFjEUMBIGA1UEAwwLa2V6b3ItdGVzdGUwHhcNMjYxMTMwMTQxOTM5WhcNMzYxMTI3MTQxOTM5WjAWMRQwEgYDVQQDDAtrZXpvci10ZXN0ZTBZMBMGByqGSM49AgEGCCqGSM49AwEHA0IABDV4lun0U0zQHgTCgRjQGNqbmtnDfCSglz9LCrVqypdrinm05ZEYfheMEWGewut40UUAye4g3hHvZa1gZD4p2cKjUzBRMB0GA1UdDgQWBBQrcsc7bTgz8Edd/PBxkzmTwRg9qzAfBgNVHSMEGDAWgBQrcsc7bTgz8Edd/PBxkzmTwRg9qzAPBgNVHRMBAf8EBTADAQH/MAoGCCqGSM49BAMCA0kAMEYCIQCR6FOVV0W2ZSgKHRmasP520/UslpWGHvEk01GMN9NaQAIhAIK9B6euUA4nK9FlFtxcTy8cW1NWoIMpvU3SY8gf+fg4";
        private const string EcPin = "BQZKJr4c2i9L/VDctSNDHlwSCAhWX7054t3zxwqBtTA=";
        private const string RsaCert = "MIIDFTCCAf2gAwIBAgIUJN9kuDz0gGu2UDhDHod7hoAX7PAwDQYJKoZIhvcNAQELBQAwGjEYMBYGA1UEAwwPa2V6b3ItdGVzdGUtcnNhMB4XDTI2MTEzMDE0MTk0NFoXDTM2MTEyNzE0MTk0NFowGjEYMBYGA1UEAwwPa2V6b3ItdGVzdGUtcnNhMIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAznmia65xfV9yRqXjHtjKUbsXpqlItLMx5/9aVZpASB47zr4roqp/E9x8rDhTfdjBy1V+1q72xB3w/MqEj/6EnVMsWwrztDX7qpy2Qo/7sxeiT9X5cwOMRC4p4ixUBPbsbuo5U4BOm9v2mOcIE8cWnaRUDQ2Yj78vQx3roOP9qFCEH6fgWK9FISh1Cy2hyph1NK048Rk/9TrWSSSgnAHGBfluCa8ijaWih/Fov5T0s5Rmkf592t6JEre34S4R3TpTVoWypJnlPUwgThJT42/oWqgzNF0xE9UIYi02z24MuCyjDoQDlkhMU2GUhFTN1pWxk80crEv96l2skyptlYY3hwIDAQABo1MwUTAdBgNVHQ4EFgQUKaF+RYiEbwmeBb8pC9JKg0VLQoIwHwYDVR0jBBgwFoAUKaF+RYiEbwmeBb8pC9JKg0VLQoIwDwYDVR0TAQH/BAUwAwEB/zANBgkqhkiG9w0BAQsFAAOCAQEAsWCYM/ivowqy4NFHfX4FqCFpoLedjTIucVSfRGLU8BP3aYXblKhTseHs+vEgG7sH8r6b24tkaiSS+aWAiakYzhvDDQ211aK7JgjwZQhvy360pTjghcn92g1rsaIXoMH2xXE+muIgVIjKtSkiTTJjit83yTFgjFyFIbq+ReJGc/L/bKaKK7vIGa34MnHIG8ijwQzfTpuu++8TtKduAXPlhV/Kcxj7Gk3j3k5HMM8G2stdeeIeFkwFVAr+Bgn18T1GJe3PxOtdS47/FHhTgcnwB7mo7QoNZOEs5iB6Z5j291VanKvbALNpqN5uiPe65UVpzepsWgx3avcmGZsn+HUpPw==";
        private const string RsaPin = "PX83pEjSMSTcvLwuGw18uw5xqZw+lNx1nuDizm6myWk=";

        [Test]
        public void PinMatchesOpensslForEcdsaAndRsa()
        {
            Assert.AreEqual(EcPin, SpkiPin.Of(Convert.FromBase64String(EcCert)));
            Assert.AreEqual(RsaPin, SpkiPin.Of(Convert.FromBase64String(RsaCert)), "RSA 2048 usa tamanhos DER longos (0x82)");
        }

        [Test]
        public void BrokenDerThrowsFormatException()
        {
            var der = Convert.FromBase64String(EcCert);
            Assert.Throws<FormatException>(() => SpkiPin.Of(new byte[] { 1, 2, 3 }));
            Assert.Throws<FormatException>(() => SpkiPin.Of(der.AsSpan(0, 60).ToArray()), "truncado no meio do TBS");
            Assert.Throws<FormatException>(() => SpkiPin.Of(Array.Empty<byte>()));
        }

        [Test]
        public void PinValidityCheck()
        {
            Assert.IsTrue(SpkiPin.IsValid(EcPin));
            Assert.IsFalse(SpkiPin.IsValid("abc"));
            Assert.IsFalse(SpkiPin.IsValid(""));
            Assert.IsFalse(SpkiPin.IsValid(new string('!', 44)));
        }

        [Test]
        public void ServersJsonReadsUpToTwoPins()
        {
            string json = "{\"servers\":[{\"name\":\"A\",\"host\":\"a.exemplo\",\"pins\":[\"" + EcPin + "\",\"" + RsaPin + "\"]},"
                        + "{\"name\":\"B\",\"host\":\"b.exemplo\"}]}";
            var list = ServerList.Parse(json, out var error);
            Assert.AreEqual("", error);
            Assert.AreEqual(2, list.Count);
            CollectionAssert.AreEqual(new[] { EcPin, RsaPin }, list[0].Pins);
            Assert.AreEqual(0, list[1].Pins.Length, "sem pins continua válido (servidor local)");
        }

        [Test]
        public void MoreThanTwoPinsIsReportedAndCut()
        {
            string other = Convert.ToBase64String(new byte[32]);
            string json = "{\"servers\":[{\"name\":\"A\",\"host\":\"a.exemplo\",\"pins\":[\"" + EcPin + "\",\"" + RsaPin + "\",\"" + other + "\",\"lixo\"]}]}";
            var list = ServerList.Parse(json, out var error);
            StringAssert.Contains("pins", error);
            CollectionAssert.AreEqual(new[] { EcPin, RsaPin }, list[0].Pins);
        }
    }
}
