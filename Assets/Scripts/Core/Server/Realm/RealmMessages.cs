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

    /// <summary>
    /// CREATE: reserva o nome do herói em todos os canais enquanto o World confere o banco e grava (Persistência 007, AC-2).
    /// Sem isso, dois canais podiam ver o nome livre ao mesmo tempo e os dois gravavam (o segundo sobrescrevia o primeiro).
    /// </summary>
    public sealed record CharNameRequest(int WorldId, int SessionId, string Name) : RealmRequest(WorldId, SessionId);

    /// <summary>O World gravou (ou desistiu): o nome deixa de estar reservado; daqui em diante quem responde é o banco.</summary>
    public sealed record CharNameRelease(int WorldId, string Name) : RealmRequest(WorldId, 0);

    /// <summary>
    /// A sessão quer mexer no baú da conta (inventario-e-bau story 002, ADR-0010): o Realm dá o lease só à sessão dona da conta
    /// e só se ninguém mais o tiver. O World mantém o lease enquanto usa e o solta ao fechar, sair de perto, ficar 120 s parado,
    /// voltar para a seleção ou sair.
    /// </summary>
    public sealed record VaultLeaseRequest(int WorldId, int SessionId, string Account) : RealmRequest(WorldId, SessionId);

    /// <summary>O World soltou o lease do baú. Só vale se o número do lease for o atual.</summary>
    public sealed record VaultLeaseRelease(int WorldId, int SessionId, string Account, long LeaseId) : RealmRequest(WorldId, SessionId);

    /// <summary>O canal parou (desligado ou caiu): o Realm solta as contas dele (realm-e-canais story 006).</summary>
    public sealed record WorldStopped(int WorldId) : RealmRequest(WorldId, 0);

    /// <summary>Moderação que mexe na conta (seguranca-login-tls story 007). Quem aplica é o canal dono da conta online.</summary>
    public enum GmAction { Kick, Ban, Unban, Mute, Unmute, SetPassword }

    /// <summary>
    /// Pedido de moderação: o Realm confere se quem pede é GM (ou o console), apaga o código de volta quando é BAN ou senha
    /// nova e manda aplicar no canal dono da conta (<see cref="GmApply"/>) ou responde <see cref="GmReply.ApplyHere"/>.
    /// <paramref name="Secret"/>: senha temporária do <c>resetpass</c> (o worker faz o hash); escondida no <c>ToString</c>.
    /// </summary>
    public sealed record GmCommandRequest(int WorldId, int SessionId, string By, bool Console, GmAction Action, string Account, int Amount, string Reason, string? Secret = null) : RealmRequest(WorldId, SessionId)
    {
        public override string ToString() => $"GmCommandRequest {{ WorldId = {WorldId}, SessionId = {SessionId}, By = {By}, Action = {Action}, Account = {Account} }}";
    }

    /// <summary>PASS: confere a senha atual e gera o hash da nova no worker. Senhas escondidas no <c>ToString</c>.</summary>
    public sealed record PasswordChangeRequest(int WorldId, int SessionId, string Account, string Ip, string OldPassword, string NewPassword, string StoredHash) : RealmRequest(WorldId, SessionId)
    {
        public override string ToString() => $"PasswordChangeRequest {{ WorldId = {WorldId}, SessionId = {SessionId}, Account = {Account} }}";
    }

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

    /// <summary>Aplica a moderação na conta online deste World (ele é o dono do objeto da conta, que grava ao sair).</summary>
    public sealed record GmApply(int WorldId, int SessionId, GmAction Action, string Account, int Amount, string Reason, string By, string? Hash) : RealmReply(WorldId, SessionId)
    {
        public override string ToString() => $"GmApply {{ WorldId = {WorldId}, SessionId = {SessionId}, Action = {Action}, Account = {Account} }}";
    }

    /// <summary>
    /// Resposta ao GM. <c>ApplyHere</c> = a conta não está online: o canal que pediu aplica no banco. <c>Hash</c> = senha nova
    /// já com hash (resetpass).
    /// </summary>
    public sealed record GmReply(int WorldId, int SessionId, bool Ok, string Text, bool ApplyHere, GmAction Action, string Account, int Amount, string Reason, string By, string? Hash) : RealmReply(WorldId, SessionId)
    {
        public override string ToString() => $"GmReply {{ WorldId = {WorldId}, SessionId = {SessionId}, Ok = {Ok}, Text = {Text}, Action = {Action}, Account = {Account} }}";
    }

    /// <summary>Resultado do PASS: <c>NewHash</c> para gravar com a conta, ou o erro.</summary>
    public sealed record PasswordReply(int WorldId, int SessionId, bool Ok, string Error, string? NewHash) : RealmReply(WorldId, SessionId)
    {
        public override string ToString() => $"PasswordReply {{ WorldId = {WorldId}, SessionId = {SessionId}, Ok = {Ok}, Error = {Error} }}";
    }

    /// <summary>Resposta da reserva de nome: <c>Ok</c> = o nome é deste World até o <see cref="CharNameRelease"/>.</summary>
    public sealed record CharNameReply(int WorldId, int SessionId, string Name, bool Ok) : RealmReply(WorldId, SessionId);

    /// <summary>Resposta do lease do baú: <c>Ok</c> com o número do lease, ou recusado (outra sessão tem o baú).</summary>
    public sealed record VaultLeaseReply(int WorldId, int SessionId, string Account, bool Ok, long LeaseId) : RealmReply(WorldId, SessionId);

    /// <summary>Linha de anúncio já pronta (<c>@EV CHAT;notice;…</c>) para todas as sessões do World.</summary>
    public sealed record AnnounceReply(int WorldId, string Line) : RealmReply(WorldId, 0);
}
