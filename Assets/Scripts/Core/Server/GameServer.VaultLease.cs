#nullable enable
using System;
using Kezor.Core.Characters;
using Kezor.Core.Server.Realm;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Baú da conta com um dono por vez no Realm (inventario-e-bau story 002, ADR-0010). Com Realm ligado, o primeiro comando
    /// de baú perto da guardiã pede o lease (<see cref="VaultLeaseRequest"/>); a sessão espera com as linhas seguintes
    /// guardadas, e o comando roda quando o lease chega. Enquanto a sessão tem o lease, os comandos rodam na hora.
    ///
    /// O lease cai (o World manda <see cref="VaultLeaseRelease"/>) em <c>VCLOSE</c>, ao sair dos <see cref="VaultRange"/> m,
    /// depois de <see cref="VaultLeaseSeconds"/> s sem <c>VAULT</c>/<c>VPUT</c>/<c>VTAKE</c>/<c>VMOVE</c>/<c>VGOLD*</c>, ao voltar
    /// para a seleção ou sair (o Realm também solta quando a conta sai ou o canal para). Para o cliente nada muda: as mesmas
    /// respostas, na mesma ordem. Sem Realm (testes, "Servidor deste PC"), o baú funciona como antes.
    /// </summary>
    public sealed partial class GameServer
    {
        /// <summary>Segundos sem mexer no baú até o lease cair (ADR-0010).</summary>
        public const double VaultLeaseSeconds = 120;

        /// <summary>Resposta quando outra sessão tem o baú da conta.</summary>
        public const string VaultBusy = "ERR o baú da conta está aberto em outra sessão";

        private double _vaultCheckAcc;

        private static bool IsVaultCommand(string cmd) =>
            cmd == "VAULT" || cmd == "VPUT" || cmd == "VTAKE" || cmd == "VMOVE" || cmd == "VGOLDIN" || cmd == "VGOLDOUT";

        /// <summary>true = a sessão tem o lease do baú da conta (testes).</summary>
        public bool HasVaultLease(int sessionId) => _sessions.TryGetValue(sessionId, out var s) && s.VaultLeaseId != 0;

        /// <summary>
        /// Chamado antes de rodar um comando de baú. Devolve <see cref="Deferred"/> quando foi pedir o lease (o comando roda
        /// quando ele chegar), ou null para rodar agora.
        /// </summary>
        private string? VaultLeaseGate(Session s, Character c, string cmd, string line)
        {
            if (_realm == null || s.Account == null || !IsVaultCommand(cmd)) return null;
            if (s.VaultLeaseId != 0) { s.VaultLeaseUsed = WallNow; return null; }
            if (NearVault(c) != "") return null;   // longe: o próprio comando responde o erro, sem pedir lease
            _pendingLogin[s.Id] = new PendingLogin { Kind = LoginKind.Vault, Account = s.Account.Name, Created = WallNow, Line = line };
            _realm.Post(new VaultLeaseRequest(WorldId, s.Id, s.Account.Name));
            return Deferred;
        }

        private void FinishVaultLease(VaultLeaseReply r)
        {
            if (!_sessions.TryGetValue(r.SessionId, out var s) || !_pendingLogin.TryGetValue(r.SessionId, out var p) || p.Kind != LoginKind.Vault)
            {   // a sessão saiu enquanto esperava: devolve o lease
                if (r.Ok) _realm?.Post(new VaultLeaseRelease(WorldId, r.SessionId, r.Account, r.LeaseId));
                return;
            }
            _pendingLogin.Remove(r.SessionId);
            string answer;
            if (!r.Ok) answer = VaultBusy;
            else
            {
                s.VaultLeaseId = r.LeaseId;
                s.VaultLeaseUsed = WallNow;
                var a = Handle(s.Id, p.Line);
                answer = ReferenceEquals(a, Deferred) ? "ERR tente de novo" : a;
            }
            CompletePending(s, p, answer);
        }

        /// <summary>Solta o lease do baú (se a sessão tiver) e fecha a janela do baú.</summary>
        private void ReleaseVaultLease(Session s, bool notifyClient)
        {
            if (notifyClient && s.VaultOpen) Push(s, "@VAULT CLOSE");
            s.VaultOpen = false;
            if (s.VaultLeaseId == 0) return;
            if (s.Account != null) _realm?.Post(new VaultLeaseRelease(WorldId, s.Id, s.Account.Name, s.VaultLeaseId));
            s.VaultLeaseId = 0;
        }

        /// <summary>Uma vez por segundo: solta o lease de quem saiu de perto da guardiã ou ficou 120 s sem mexer no baú. Não aloca.</summary>
        private void TickVaultLeases(float dt)
        {
            if (_realm == null) return;
            _vaultCheckAcc += dt;
            if (_vaultCheckAcc < 1) return;
            _vaultCheckAcc = 0;
            var now = WallNow;
            foreach (var s in _sessions.Values)
            {
                if (s.VaultLeaseId == 0) continue;
                bool idle = (now - s.VaultLeaseUsed).TotalSeconds >= VaultLeaseSeconds;
                bool away = s.Character == null || NearVault(s.Character) != "";
                if (idle || away) ReleaseVaultLease(s, notifyClient: true);
            }
        }
    }
}
