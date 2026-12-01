#nullable enable
using System;
using System.Security.Cryptography;

namespace Kezor.Core.Server.Security
{
    /// <summary>
    /// Pin da chave do servidor (ADR-0012 Decisão 2): base64(SHA-256(SubjectPublicKeyInfo DER)), o mesmo formato do openssl
    /// (<c>openssl x509 -pubkey | openssl pkey -pubin -outform der | openssl dgst -sha256 -binary | base64</c>).
    /// netstandard2.1 não tem <c>ExportSubjectPublicKeyInfo</c>, por isso um leitor DER pequeno tira o SPKI do certificado.
    /// </summary>
    public static class SpkiPin
    {
        /// <summary>O pin do certificado X.509 em DER (<c>X509Certificate.GetRawCertData()</c>). DER inválido lança <see cref="FormatException"/>.</summary>
        public static string Of(byte[] rawCertData)
        {
            if (rawCertData == null) throw new ArgumentNullException(nameof(rawCertData));
            var spki = SubjectPublicKeyInfo(rawCertData);
            using var sha = SHA256.Create();
            return Convert.ToBase64String(sha.ComputeHash(rawCertData, spki.Offset, spki.Count));
        }

        /// <summary>Os bytes do SubjectPublicKeyInfo inteiro (tag, tamanho e conteúdo) dentro do certificado.</summary>
        public static ArraySegment<byte> SubjectPublicKeyInfo(byte[] der)
        {
            // Certificate ::= SEQUENCE { tbsCertificate, signatureAlgorithm, signature }
            int pos = 0;
            var cert = Read(der, ref pos, der.Length, 0x30);
            int c = cert.ContentStart;
            // TBSCertificate ::= SEQUENCE { [0] version OPTIONAL, serialNumber, signature, issuer, validity, subject, subjectPublicKeyInfo, ... }
            var tbs = Read(der, ref c, cert.End, 0x30);
            int t = tbs.ContentStart;
            if (t < tbs.End && der[t] == 0xA0) Read(der, ref t, tbs.End, 0xA0);   // version
            Read(der, ref t, tbs.End, 0x02);   // serialNumber
            Read(der, ref t, tbs.End, 0x30);   // signature (AlgorithmIdentifier)
            Read(der, ref t, tbs.End, 0x30);   // issuer
            Read(der, ref t, tbs.End, 0x30);   // validity
            Read(der, ref t, tbs.End, 0x30);   // subject
            int start = t;
            var spki = Read(der, ref t, tbs.End, 0x30);
            return new ArraySegment<byte>(der, start, spki.End - start);
        }

        private readonly struct Tlv
        {
            public readonly int ContentStart, End;
            public Tlv(int contentStart, int end) { ContentStart = contentStart; End = end; }
        }

        private static Tlv Read(byte[] der, ref int pos, int limit, byte expectedTag)
        {
            if (pos >= limit) throw new FormatException("certificado DER truncado");
            if (der[pos] != expectedTag) throw new FormatException($"certificado DER: esperado 0x{expectedTag:X2}, veio 0x{der[pos]:X2}");
            pos++;
            if (pos >= limit) throw new FormatException("certificado DER truncado");
            int len = der[pos++];
            if (len >= 0x80)
            {
                int n = len & 0x7F;
                if (n == 0 || n > 3) throw new FormatException("certificado DER: tamanho inválido");
                if (pos + n > limit) throw new FormatException("certificado DER truncado");
                len = 0;
                for (int i = 0; i < n; i++) len = (len << 8) | der[pos++];
            }
            int start = pos, end = pos + len;
            if (end > limit || end < start) throw new FormatException("certificado DER truncado");
            pos = end;
            return new Tlv(start, end);
        }

        /// <summary>O texto parece um pin (base64 de 32 bytes)?</summary>
        public static bool IsValid(string pin)
        {
            if (string.IsNullOrEmpty(pin) || pin.Length != 44) return false;
            try { return Convert.FromBase64String(pin).Length == 32; }
            catch (FormatException) { return false; }
        }
    }
}
