#nullable enable
namespace Kezor.Core.Server.Realm
{
    /// <summary>Um canal (ou a instância do cerco): dono exclusivo dos seus mapas, heróis e sessões (ADR-0010).</summary>
    public interface IWorld
    {
        int WorldId { get; }

        /// <summary>Entrega uma resposta do Realm. Chamado da thread do Realm: o World só enfileira e trata no próprio tick.</summary>
        void Deliver(RealmReply reply);
    }
}
