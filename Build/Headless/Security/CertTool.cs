#nullable enable
using System;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Kezor.Server.Security
{
    /// <summary>
    /// <c>Kezor.Server --gen-cert &lt;arquivo.pfx&gt; [--force]</c> (ADR-0012 Decisão 1): certificado próprio ECDSA P-256, validade
    /// começando um dia antes (relógios desencontrados), gravado em PFX fora do repositório. Imprime o pin SPKI que vai no
    /// <c>servers.json</c> embutido no cliente. Só no servidor dedicado: o Core nunca carrega certificado nem chave privada.
    /// </summary>
    public static class CertTool
    {
        public const int ValidYears = 10;

        public static X509Certificate2 Create(string subjectName, DateTimeOffset now, bool rsa = false)
        {
            var subject = new X500DistinguishedName("CN=" + subjectName);
            var notBefore = now.AddDays(-1);
            var notAfter = now.AddYears(ValidYears);
            if (rsa)
            {
                using var key = RSA.Create(2048);
                var req = new CertificateRequest(subject, key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
                AddExtensions(req);
                return req.CreateSelfSigned(notBefore, notAfter);
            }
            using (var key = ECDsa.Create(ECCurve.NamedCurves.nistP256))
            {
                var req = new CertificateRequest(subject, key, HashAlgorithmName.SHA256);
                AddExtensions(req);
                return req.CreateSelfSigned(notBefore, notAfter);
            }
        }

        private static void AddExtensions(CertificateRequest req)
        {
            req.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
            req.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(new OidCollection { new Oid("1.3.6.1.5.5.7.3.1") }, false));
        }

        /// <summary>O pin pelo .NET 8 (<c>ExportSubjectPublicKeyInfo</c>), para conferir o <c>SpkiPin</c> do Core.</summary>
        public static string PinOf(X509Certificate2 cert)
        {
            byte[] spki = cert.PublicKey.ExportSubjectPublicKeyInfo();
            return Convert.ToBase64String(SHA256.HashData(spki));
        }

        /// <summary>Gera e grava o PFX. Devolve o pin, ou null com <paramref name="error"/> preenchido.</summary>
        public static string? Generate(string path, bool force, string? password, out string error, string subjectName = "kezor-server")
        {
            error = "";
            if (File.Exists(path) && !force) { error = $"{path} já existe (use --force para trocar a chave; o cliente precisa do pin novo)"; return null; }
            var dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            using var cert = Create(subjectName, DateTimeOffset.UtcNow);
            File.WriteAllBytes(path, cert.Export(X509ContentType.Pfx, password));
            return PinOf(cert);
        }

        /// <summary>Como guardar a chave do certificado do servidor: EphemeralKeySet no Linux; no Windows o SChannel não aceita chave
        /// efêmera e MachineKeySet pede administrador ("Acesso negado"), então UserKeySet (a chave fica no perfil de quem roda o servidor).</summary>
        public static X509KeyStorageFlags ServerKeyFlags => OperatingSystem.IsWindows() ? X509KeyStorageFlags.UserKeySet : X509KeyStorageFlags.EphemeralKeySet;

        /// <summary>Carrega o PFX para o TLS com <see cref="ServerKeyFlags"/> (ADR-0012).</summary>
        public static X509Certificate2 Load(string path, string? password)
            => new X509Certificate2(File.ReadAllBytes(path), password, ServerKeyFlags);
    }
}
