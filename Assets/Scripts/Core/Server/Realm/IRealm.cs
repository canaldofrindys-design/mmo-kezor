#nullable enable
namespace Kezor.Core.Server.Realm
{
    /// <summary>O que um World enxerga do Realm: só a caixa de entrada (ADR-0010).</summary>
    public interface IRealm
    {
        /// <summary>Enfileira um pedido. Pode ser chamado de qualquer thread; o Realm trata no próprio passo.</summary>
        void Post(RealmRequest request);
    }
}
