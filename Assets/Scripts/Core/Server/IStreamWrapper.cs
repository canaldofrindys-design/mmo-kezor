#nullable enable
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Kezor.Core.Server
{
    /// <summary>
    /// "Embrulho" do stream de cada conexão aceita (ADR-0012 Decisão 4). O servidor dedicado implementa com <c>SslStream</c>
    /// (TLS); o editor e os testes usam <see cref="PlainStreamWrapper"/>. Assim o Core nunca carrega certificado nem chave.
    /// Roda na tarefa da conexão, nunca no laço de aceite; <paramref name="timeout"/> cancela o handshake no prazo.
    /// </summary>
    public interface IStreamWrapper
    {
        /// <summary>true = TLS; false = texto puro (só loopback ou teste).</summary>
        bool Secure { get; }
        Task<Stream> WrapAsync(NetworkStream raw, CancellationToken timeout);
    }

    /// <summary>Sem TLS: devolve o próprio <see cref="NetworkStream"/>.</summary>
    public sealed class PlainStreamWrapper : IStreamWrapper
    {
        public static readonly PlainStreamWrapper Instance = new PlainStreamWrapper();
        public bool Secure => false;
        public Task<Stream> WrapAsync(NetworkStream raw, CancellationToken timeout) => Task.FromResult<Stream>(raw);
    }
}
