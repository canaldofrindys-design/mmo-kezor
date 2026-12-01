#nullable enable
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using Kezor.Core.Server.Realm;
using static Kezor.Core.Server.Protocol;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Moderação e troca de senha pelo Realm (seguranca-login-tls story 007, ADR-0012). Com Realm, BAN, UNBAN, MUTE, UNMUTE,
    /// KICK e a senha temporária do console viram <see cref="GmCommandRequest"/>: o Realm confere se quem pede é GM e manda
    /// aplicar no canal dono da conta online (o único que pode gravar a conta sem perder a mudança quando o herói salvar) ou
    /// devolve para o canal que pediu aplicar no banco. PASS confere a senha atual e faz o hash da nova no worker.
    /// Sem Realm, tudo continua local como antes.
    /// </summary>
    public sealed partial class GameServer
    {
        /// <summary>Contas GM deste canal (o <c>RealmHost</c> copia para o Realm).</summary>
        public IEnumerable<string> GmAccountList => _opt.GmAccounts;

        /// <summary>true = GM liberado para todas as contas (servidor de teste).</summary>
        public bool AllowsAllGm => _opt.AllowGm;

        /// <summary>Sessão do GM que está dando o comando agora (null = console do servidor).</summary>
        private Session? _gmIssuer;
        /// <summary>true enquanto aplica uma moderação que já passou pelo Realm (não manda de novo).</summary>
        private bool _applyingRealm;

        /// <summary>
        /// Com Realm, manda a moderação ao Realm e devolve true com a resposta para quem pediu: <see cref="Deferred"/> no jogo
        /// (o resultado sai depois, na ordem) ou "OK pedido enviado" no console (o resultado vai para o registro).
        /// </summary>
        private bool RouteGm(GmAction action, string who, int amount, string reason, string by, out string result, string? secret = null)
        {
            result = "";
            if (_realm == null || _applyingRealm) return false;
            var a = FindAccount(who, out _);
            if (a == null) { result = $"ERR conta ou herói {Clean(who)} não encontrado"; return true; }
            var issuer = _gmIssuer;
            var req = new GmCommandRequest(WorldId, issuer?.Id ?? 0, issuer?.Account?.Name ?? by, issuer == null, action, a.Name, amount, reason ?? "", secret);
            if (issuer != null) { result = BeginRealmLogin(issuer, req, a.Name, LoginKind.Gm); return true; }
            _realm.Post(req);
            result = $"OK pedido enviado ao Realm: {action} {a.Name} (o resultado sai no registro)";
            return true;
        }

        /// <summary>Resposta do Realm a um pedido de moderação deste canal.</summary>
        private void FinishGm(GmReply r)
        {
            string answer;
            if (!r.Ok) answer = "ERR " + r.Text;
            else if (r.ApplyHere)
            {   // a conta está offline e travada no Realm até gravarmos; solta mesmo se a gravação falhar
                try { answer = ApplyAction(r.Action, r.Account, r.Amount, r.Reason, r.By, r.Hash); }
                finally { _realm?.Post(new LogoutNotice(WorldId, Realm.Realm.GmLockSession, r.Account)); }
            }
            else answer = $"OK {r.Account}: {r.Text}";
            if (r.SessionId == 0) { LogLine($"GM {r.By}: {answer}"); return; }
            if (_sessions.TryGetValue(r.SessionId, out var s) && _pendingLogin.TryGetValue(r.SessionId, out var p)) CompletePending(s, p, answer);
        }

        /// <summary>Este canal é dono da conta online: aplica, grava e (KICK, BAN, senha nova) derruba e salva o herói agora.</summary>
        private void ApplyGm(GmApply g)
        {
            var answer = ApplyAction(g.Action, g.Account, g.Amount, g.Reason, g.By, g.Hash);
            LogLine($"GM {g.By} (outro canal): {answer}");
            if ((g.Action == GmAction.Kick || g.Action == GmAction.Ban || g.Action == GmAction.SetPassword) && _sessions.ContainsKey(g.SessionId))
                Disconnect(g.SessionId);   // salva o herói e manda o LogoutNotice: só então a conta fica livre no Realm
        }

        private string ApplyAction(GmAction action, string account, int amount, string reason, string by, string? hash)
        {
            _applyingRealm = true;
            try
            {
                switch (action)
                {
                    case GmAction.Kick: return AdminKick(account, reason, by);
                    case GmAction.Ban: return AdminBan(account, amount, reason, by);
                    case GmAction.Unban: return AdminUnban(account, by);
                    case GmAction.Mute: return AdminMute(account, amount, by);
                    case GmAction.Unmute: return AdminUnmute(account, by);
                    case GmAction.SetPassword: return hash == null ? "ERR sem hash" : ApplyPasswordHash(account, hash, by);
                    default: return "ERR ação desconhecida";
                }
            }
            finally { _applyingRealm = false; }
        }

        private string ApplyPasswordHash(string who, string hash, string by)
        {
            var a = FindAccount(who, out var online);
            if (a == null) return $"ERR conta {Clean(who)} não encontrada";
            a.PasswordHash = hash;
            _accounts.Save(a);
            _tokens.Remove(a.Name);
            if (online != null) Kick(online, "Sua senha foi trocada por um GM. Entre de novo com a senha nova.", "senha trocada");
            LogLine($"GM {by}: senha temporária para a conta {a.Name}");
            return $"OK senha da conta {a.Name} trocada";
        }

        /// <summary>
        /// Console: <c>resetpass &lt;conta&gt;</c> gera uma senha temporária (12 letras e números). A senha sai em
        /// <paramref name="temporary"/> para o console mostrar na tela; o texto devolvido (que vai para o registro) não a contém.
        /// </summary>
        public string AdminResetPassword(string who, string by, out string temporary)
        {
            temporary = NewTemporaryPassword();
            if (RouteGm(GmAction.SetPassword, who, 0, "", by, out var routed, temporary)) return routed;
            return ApplyPasswordHash(who, PasswordHasher.Hash(temporary, _opt.PasswordIterations), by);
        }

        private static string NewTemporaryPassword()
        {
            const string chars = "abcdefghjkmnpqrstuvwxyz23456789";
            var sb = new System.Text.StringBuilder(12);
            for (int i = 0; i < 12; i++) sb.Append(chars[RandomNumberGenerator.GetInt32(chars.Length)]);   // sem viés de módulo
            return sb.ToString();
        }

        /// <summary>PASS atual nova: troca a senha da conta logada. O código de volta antigo deixa de valer.</summary>
        private string ChangePassword(Session s, string[] p)
        {
            if (s.Account == null) return "ERR entre na sua conta primeiro";
            if (p.Length < 3) return "ERR use PASS <senha atual> <senha nova>";
            if (p[2].Length < 6 || p[2].Length > 64) return "ERR a senha deve ter 6-64 caracteres";
            if (LoginBlocked(s) is string wait) return wait;
            var a = s.Account;
            if (_realm != null && _realm.HashesPasswords)
                return BeginRealmLogin(s, new PasswordChangeRequest(WorldId, s.Id, a.Name, IpKey(s), p[1], p[2], a.PasswordHash), a.Name, LoginKind.Pass);
            if (!PasswordHasher.Verify(p[1], a.PasswordHash)) { LoginFailed(s, a.Name); return "ERR " + Realm.Realm.WrongCurrentPassword; }
            a.PasswordHash = PasswordHasher.Hash(p[2], _opt.PasswordIterations);
            _accounts.Save(a);
            _tokens.Remove(a.Name);
            _realm?.Post(new RevokeResume(WorldId, a.Name));   // Realm sem worker de senha: o código de volta também cai
            LogLine($"senha trocada: {a.Name} (sessão {s.Id})");
            return "OK senha trocada";
        }

        private void FinishPassword(PasswordReply r)
        {
            if (!_sessions.TryGetValue(r.SessionId, out var s) || !_pendingLogin.TryGetValue(r.SessionId, out var p)) return;
            string answer;
            if (!r.Ok || r.NewHash == null || s.Account == null)
            {
                if (r.Error == Realm.Realm.WrongCurrentPassword && s.Account != null) LoginFailed(s, s.Account.Name);
                answer = "ERR " + r.Error;
            }
            else
            {
                s.Account.PasswordHash = r.NewHash;
                _accounts.Save(s.Account);
                LogLine($"senha trocada: {s.Account.Name} (sessão {s.Id})");
                answer = "OK senha trocada";
            }
            CompletePending(s, p, answer);
        }
    }
}
