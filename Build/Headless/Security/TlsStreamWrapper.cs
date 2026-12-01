#nullable enable
using System;
using System.IO;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Tasks;
using Kezor.Core.Server;

namespace Kezor.Server.Security
{
    /// <summary>
    /// TLS na conexão do jogo (ADR-0012 Decisões 1 e 4): <c>SslStream</c> com TLS 1.2 e 1.3, sem certificado de cliente,
    /// um <c>SslStreamCertificateContext</c> reaproveitado por todas as conexões. O cliente confere o pin SPKI.
    /// </summary>
    public sealed class TlsStreamWrapper : IStreamWrapper
    {
        private readonly SslServerAuthenticationOptions _options;
        public string Pin { get; }

        public TlsStreamWrapper(X509Certificate2 certificate)
        {
            if (!certificate.HasPrivateKey) throw new ArgumentException("o certificado do TLS precisa da chave privada (PFX)", nameof(certificate));
            Pin = CertTool.PinOf(certificate);
            _options = new SslServerAuthenticationOptions
            {
                ServerCertificateContext = SslStreamCertificateContext.Create(certificate, null, offline: true),
                EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
                ClientCertificateRequired = false,
                CertificateRevocationCheckMode = X509RevocationMode.NoCheck,
            };
        }

        public bool Secure => true;

        public async Task<Stream> WrapAsync(NetworkStream raw, CancellationToken timeout)
        {
            var ssl = new SslStream(raw, leaveInnerStreamOpen: false);
            try
            {
                await ssl.AuthenticateAsServerAsync(_options, timeout).ConfigureAwait(false);
                return ssl;
            }
            catch
            {
                ssl.Dispose();
                throw;
            }
        }
    }
}
