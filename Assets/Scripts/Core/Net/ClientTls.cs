#nullable enable
using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using Kezor.Core.Server.Security;

namespace Kezor.Core.Net
{
    /// <summary>
    /// TLS do cliente (ADR-0012 Decisões 2 e 3): servidor com pins na lista embutida → <c>SslStream</c> TLS 1.2 e aceita só se o
    /// pin SPKI do certificado está na lista (ignora cadeia e nome, porque o certificado é próprio; nunca aceita pela CA nem
    /// por clique do jogador). Servidor sem pins → texto puro, só para endereço de loopback quando
    /// <see cref="RequireTlsForRemote"/> está ligado.
    /// </summary>
    public static class ClientTls
    {
        /// <summary>Mensagem do pin errado (a tela de login mostra).</summary>
        public const string Insecure = "conexão não segura";

        /// <summary>
        /// Liga a regra "texto puro só para loopback". **Desligado até o servidor do VPS ter certificado** e o servers.json
        /// embutido ter o pin (ver docs/SERVIDOR-ONLINE.md); senão o jogo deixaria de entrar no servidor atual.
        /// Ao ligar, ligar também <c>RefusePlaintext</c> no Build/Headless/Program.cs.
        /// </summary>
        public const bool RequireTlsForRemote = false;

        public static bool IsLoopback(string host)
        {
            host = (host ?? "").Trim();
            if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase)) return true;
            if (host.StartsWith("[") && host.EndsWith("]")) host = host.Substring(1, host.Length - 2);
            return IPAddress.TryParse(host, out var ip) && IPAddress.IsLoopback(ip);
        }

        /// <summary>Pode falar texto puro com este servidor?</summary>
        public static bool PlaintextAllowed(string host, string[]? pins, bool requireTlsForRemote = RequireTlsForRemote) =>
            (pins == null || pins.Length == 0) && (!requireTlsForRemote || IsLoopback(host));

        /// <summary>O pin está na lista?</summary>
        public static bool PinAccepted(X509Certificate? cert, string[] pins)
        {
            if (cert == null) return false;
            string pin;
            try { pin = SpkiPin.Of(cert.GetRawCertData()); }
            catch (FormatException) { return false; }
            return pins.Contains(pin);
        }

        /// <summary>
        /// Embrulha o stream do socket já conectado. Com pins faz o handshake (bloqueia; o chamador já está numa thread ou tarefa).
        /// Lança <see cref="AuthenticationException"/> com <see cref="Insecure"/> se o pin não bate ou se não pode texto puro.
        /// </summary>
        public static Stream Open(NetworkStream raw, string host, string[]? pins, bool requireTlsForRemote = RequireTlsForRemote)
        {
            if (pins == null || pins.Length == 0)
            {
                if (!PlaintextAllowed(host, pins, requireTlsForRemote)) throw new AuthenticationException(Insecure);
                return raw;
            }
            var accepted = pins;
            var ssl = new SslStream(raw, false, (_, cert, _, _) => PinAccepted(cert, accepted));
            try
            {
                ssl.AuthenticateAsClient(host, null, SslProtocols.Tls12, false);
                return ssl;
            }
            catch (AuthenticationException) { ssl.Dispose(); throw new AuthenticationException(Insecure); }
            catch { ssl.Dispose(); throw; }
        }
    }
}
