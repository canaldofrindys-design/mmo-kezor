#nullable enable
namespace Kezor.Core.Server.Realm
{
    /// <summary>
    /// Mensagens entre os <see cref="IWorld"/> (canais) e o <see cref="Realm"/> (ADR-0010). São records imutáveis com
    /// dados copiados: nenhuma referência mutável atravessa threads. Os que levam senha ou código de volta escondem esse
    /// campo no <c>ToString</c> (nada de senha em log, ADR-0012).
    /// </summary>
    public abstract record RealmRequest(int WorldId, int SessionId);

    /// <summary>Resposta ou aviso do Realm para um World.</summary>
    public abstract record RealmReply(int WorldId, int SessionId);

    /// <summary>A sessão quer entrar com esta conta e a senha já foi conferida pelo World (sem <c>PasswordWorker</c>).</summary>
    public sealed record LoginRequest(int WorldId, int SessionId, string Account) : RealmRequest(WorldId, SessionId);

    /// <summary>
    /// AUTH com o hash fora das threads do jogo (seguranca-login-tls story 005): o Realm pede ao <c>PasswordWorker</c> e só
    /// depois confere a sessão única. <paramref name="StoredHash"/> null = conta não existe (confere contra um hash falso).
    /// </summary>
    public sealed record AuthRequest(int WorldId, int SessionId, string Account, string Ip, string Password, string? StoredHash) : RealmRequest(WorldId, SessionId)
    {
        public override string ToString() => $"AuthRequest {{ WorldId = {WorldId}, SessionId = {SessionId}, Account = {Account}, Ip = {Ip} }}";
    }

    /// <summary>REGISTER: o Realm reserva o nome enquanto o hash roda e devolve o hash novo no <see cref="LoginReply.NewHash"/>.</summary>
    public sealed record RegisterRequest(int WorldId, int SessionId, string Account, string Ip, string Password) : RealmRequest(WorldId, SessionId)
    {
        public override string ToString() => $"RegisterRequest {{ WorldId = {WorldId}, SessionId = {SessionId}, Account = {Account}, Ip = {Ip} }}";
    }

    /// <summary>RESUME com o código de volta emitido pelo Realm (vale em qualquer canal; seguranca-login-tls story 006).</summary>
    public sealed record ResumeRequest(int WorldId, int SessionId, string Account, string Token) : RealmRequest(WorldId, SessionId)
    {
        public override string ToString() => $"ResumeRequest {{ WorldId = {WorldId}, SessionId = {SessionId}, Account = {Account} }}";
    }

    /// <summary>A sessão saiu (logout, queda, troca de servidor). Só libera a conta se a sessão for a dona.</summary>
    public sealed record LogoutNotice(int WorldId, int SessionId, string Account) : RealmRequest(WorldId, SessionId);

    /// <summary>O código de volta da conta deixa de valer (banimento, troca de senha).</summary>
    public sealed record RevokeResume(int WorldId, string Account) : RealmRequest(WorldId, 0);

    /// <summary>Anúncio para todos os canais (realm-e-canais story 004). Volta para todos, inclusive para quem pediu.</summary>
    public sealed record AnnounceRequest(int WorldId, string Line) : RealmRequest(WorldId, 0);

    /// <summary>O canal parou (desligado ou caiu): o Realm solta as contas dele (realm-e-canais story 006).</summary>
    public sealed record WorldStopped(int WorldId) : RealmRequest(WorldId, 0);

    /// <summary>
    /// Resultado do login (AUTH, REGISTER, RESUME ou LoginRequest): <c>Ok</c> ou o texto do erro que vai para o cliente.
    /// </summary>
    public sealed record LoginReply(int WorldId, int SessionId, string Account, bool Ok, string Error) : RealmReply(WorldId, SessionId)
    {
        /// <summary>Hash novo para gravar com a conta (REGISTER, ou senha certa com menos iterações que as configuradas).</summary>
        public string? NewHash { get; init; }
        /// <summary>Código de volta novo (uso único), emitido pelo Realm em todo login aceito.</summary>
        public string? ResumeToken { get; init; }
        /// <summary>Senha ou código errado: o World conta a tentativa no bloqueio por IP.</summary>
        public bool BadCredentials { get; init; }

        public override string ToString() => $"LoginReply {{ WorldId = {WorldId}, SessionId = {SessionId}, Account = {Account}, Ok = {Ok}, Error = {Error} }}";
    }

    /// <summary>Derruba uma sessão deste World (a conta entrou de novo em outra conexão, talvez em outro canal).</summary>
    public sealed record KickNotice(int WorldId, int SessionId, string Message, string Reason) : RealmReply(WorldId, SessionId);

    /// <summary>Linha de anúncio já pronta (<c>@EV CHAT;notice;…</c>) para todas as sessões do World.</summary>
    public sealed record AnnounceReply(int WorldId, string Line) : RealmReply(WorldId, 0);
}
