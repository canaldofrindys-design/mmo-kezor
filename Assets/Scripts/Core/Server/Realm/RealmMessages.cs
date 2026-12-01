#nullable enable
namespace Kezor.Core.Server.Realm
{
    /// <summary>
    /// Mensagens entre os <see cref="IWorld"/> (canais) e o <see cref="Realm"/> (ADR-0010). São records imutáveis com
    /// dados copiados: nenhuma referência mutável atravessa threads.
    /// </summary>
    public abstract record RealmRequest(int WorldId, int SessionId);

    /// <summary>Resposta ou aviso do Realm para um World.</summary>
    public abstract record RealmReply(int WorldId, int SessionId);

    /// <summary>A sessão quer entrar com esta conta (a senha já foi conferida pelo World).</summary>
    public sealed record LoginRequest(int WorldId, int SessionId, string Account) : RealmRequest(WorldId, SessionId);

    /// <summary>Resultado do login: <c>Ok</c> ou o texto do erro que vai para o cliente.</summary>
    public sealed record LoginReply(int WorldId, int SessionId, string Account, bool Ok, string Error) : RealmReply(WorldId, SessionId);

    /// <summary>A sessão saiu (logout, queda, troca de servidor). Só libera a conta se a sessão for a dona.</summary>
    public sealed record LogoutNotice(int WorldId, int SessionId, string Account) : RealmRequest(WorldId, SessionId);
}
