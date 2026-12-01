#nullable enable
namespace Kezor.Core.Server.Realm
{
    /// <summary>O que um World enxerga do Realm: a caixa de entrada (ADR-0010) e se o hash de senha é dele (ADR-0012).</summary>
    public interface IRealm
    {
        /// <summary>Enfileira um pedido. Pode ser chamado de qualquer thread; o Realm trata no próprio passo.</summary>
        void Post(RealmRequest request);

        /// <summary>
        /// true = o Realm tem um <c>PasswordWorker</c>: AUTH e REGISTER vão com a senha (<see cref="AuthRequest"/>,
        /// <see cref="RegisterRequest"/>) e o World não faz hash. false = o World confere a senha e manda <see cref="LoginRequest"/>.
        /// </summary>
        bool HashesPasswords { get; }
    }
}
