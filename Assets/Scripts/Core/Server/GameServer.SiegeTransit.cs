#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Kezor.Core.Characters;
using Kezor.Core.Server.Realm;
using Kezor.Core.Time;
using Kezor.Core.World;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Trânsito entre um canal e o <c>World</c> da batalha do cerco (ADR-0015 Decisões 5–8; maps-and-events.md §3.4). O canal grava o
    /// herói, tira do mapa, para de escrever na sessão e pede ao Realm; o Realm aceita (o herói entra na batalha por <see cref="HeroTicket"/>)
    /// ou devolve. A conexão continua no canal: as linhas passam pelo <see cref="SessionRouter"/>. Na batalha, quem cai é gravado na
    /// Fonte de Brasas; no fim (21:10) todos voltam ao canal de origem pelo Realm, que escolhe o lugar.
    /// Story: production/epics/cerco-ao-castelo/story-007-instancia-e-transito.md
    /// </summary>
    public sealed partial class GameServer
    {
        /// <summary>Id do World da batalha do cerco (canal 0).</summary>
        public const int SiegeWorldId = 0;

        private SessionRouter? _router;
        private SiegePhase _lastSiegePhaseSeen = (SiegePhase)(-1);

        /// <summary>Herói em trânsito ou na batalha a partir deste canal (testes).</summary>
        public bool IsRouted(int sessionId) => _sessions.TryGetValue(sessionId, out var s) && (s.RoutedTo >= 0 || s.InTransit);

        // ------------------------------------------------------------ canal de origem

        /// <summary>Linha de uma conexão em trânsito (descartada) ou ligada à batalha (vai para lá).</summary>
        private bool RouteLine(Session s, string line)
        {
            if (s.RoutedTo >= 0 && _router != null) { _router.SendIn(s.RoutedTo, SessionRouter.GuestId(WorldId, s.Id), line); return true; }
            return s.InTransit;
        }

        /// <summary>Conexão caiu com o herói fora daqui: a batalha (ou o Realm, no trânsito) grava e solta a conta.</summary>
        private bool DisconnectRouted(Session s)
        {
            if (s.OriginWorld >= 0) { GuestDisconnect(s); return true; }
            if (s.RoutedTo < 0 && !s.InTransit) return false;
            HoldSlotIfSiege(s);   // a vaga no canal de origem fica guardada até 21:15
            if (_router != null)
            {
                if (s.RoutedTo >= 0) _router.SendIn(s.RoutedTo, SessionRouter.GuestId(WorldId, s.Id), SessionRouter.DisconnectLine);
                else _router.MarkClosed(WorldId, s.Id);
            }
            TokenAfterDisconnect(s);
            _sessions.Remove(s.Id);   // sem LogoutNotice: quem tem o herói solta a conta depois de gravar
            return true;
        }

        /// <summary>Portal do Vale na batalha: o herói vai para a instância se o Realm aceitar (ADR-0015 Decisão 5.1).</summary>
        private void EnterSiegeFromPortal(Session s, Character c)
        {
            if (_realm == null || s.Account == null) { Sys(s, "A batalha do cerco precisa do Realm."); return; }
            SendToSiege(s, c, SiegeEnterKind.Enter);
        }

        private void SendToSiege(Session s, Character c, SiegeEnterKind kind)
        {
            if (s.VaultOpen) Push(s, "@VAULT CLOSE");
            Push(s, "@TRADE CLOSE");
            Push(s, "@EV PARTY;0;");
            Push(s, "@EV TRANSIT;cerco");
            // gravado no ponto de chegada do portal no Vale: recusa, queda no trânsito ou falha da batalha voltam para cá
            c.MapId = MapDefinition.ValeId; c.X = FortressLayout.ValePortalX + 4f; c.Z = FortressLayout.ValePortalZ;
            var account = s.Account!.Name;
            LeaveWorld(s);   // grava (com o baú da conta), sai do grupo, da troca e da loja
            string json = MiniJson.Write(SaveData.CharacterToJson(c, includeVault: false), pretty: false);
            s.InTransit = true;
            _realm!.Post(new SiegeEnterRequest(WorldId, s.Id, account, c.Name, json, kind, WorldId));
        }

        /// <summary>Ficha chegou do Realm: na batalha, convidado novo; no canal, a volta (recusa, fim, queda).</summary>
        private void AdmitTicket(HeroTicket t)
        {
            if (t.OriginWorld != WorldId) { AdmitGuest(t); return; }
            if (!_sessions.TryGetValue(t.OriginSession, out var s))
            {   // a conexão caiu no caminho: o herói já está gravado; solta a conta
                _router?.TakeClosed(WorldId, t.OriginSession);
                _realm?.Post(new LogoutNotice(WorldId, t.OriginSession, t.Account));
                return;
            }
            s.InTransit = false; s.RoutedTo = -1;
            if (s.Character != null) return;
            if (!(MiniJson.Read(t.HeroJson) is IDictionary<string, object?> o)) { Sys(s, "Falha ao voltar o herói; entre de novo."); return; }
            var c = SaveData.CharacterFromJson(o, _ids.Next());
            c.AccountName = s.Account?.Name ?? t.Account;
            if (s.Account != null) c.Vault = s.Account.Vault;
            PlaceBySpawn(c, t.Spawn);
            EnterWorld(s, c, keepPosition: true);
            if (!string.IsNullOrEmpty(t.Notice)) Sys(s, t.Notice!);
        }

        private void PlaceBySpawn(Character c, SiegeSpawn spawn)
        {
            switch (spawn)
            {
                case SiegeSpawn.PortalArrival: c.MapId = MapDefinition.ValeId; c.X = FortressLayout.ValePortalX + 4f; c.Z = FortressLayout.ValePortalZ; break;
                case SiegeSpawn.FortressCommon: c.MapId = MapDefinition.FortressId; c.X = FortressLayout.ArrivalX + _rng.Range(-2, 2); c.Z = FortressLayout.ArrivalZ + _rng.Range(-1, 1); break;
                case SiegeSpawn.EmberFont: c.MapId = MapDefinition.ValeId; c.X = Map.RespawnX + _rng.Range(-2, 2); c.Z = Map.RespawnZ + _rng.Range(-2, 2); break;
                case SiegeSpawn.SideRespawn:
                {
                    c.MapId = MapDefinition.FortressBattleId;
                    var (_, x, z) = _pvp.RespawnPoint(c);
                    c.X = x + _rng.Range(-1.5f, 1.5f); c.Z = z + _rng.Range(-1.5f, 1.5f);
                    break;
                }
            }
        }

        /// <summary>
        /// Às 21:00 (fase <c>Battle</c>) a Fortaleza comum se esvazia para a Fonte de Brasas e fica fechada até 21:10 (ADR-0015 Decisão 8).
        /// Também quem entra salvo no mapa 5 nessa hora aparece na Fonte (<see cref="EnterWorld"/> chama).
        /// </summary>
        private void EvacuateFortressIfBattle()
        {
            var phase = SiegePhaseNow;
            if (phase == _lastSiegePhaseSeen) return;
            _lastSiegePhaseSeen = phase;
            if (phase != SiegePhase.Battle || WorldId == SiegeWorldId) return;
            foreach (var s in _sessions.Values.ToList())
            {
                var c = s.Character;
                if (c == null || c.MapId != MapDefinition.FortressId) continue;
                Transfer(s, c, Map, Map.RespawnX + _rng.Range(-2, 2), Map.RespawnZ + _rng.Range(-2, 2));
                Sys(s, "A batalha do cerco começou: a Fortaleza fica fechada até 21:10.");
            }
        }

        /// <summary>Login no mapa 5 durante a batalha: aparece na Fonte de Brasas.</summary>
        private void FixFortressLogin(Character c)
        {
            if (c.MapId == MapDefinition.FortressId && WorldId != SiegeWorldId && SiegePhaseNow == SiegePhase.Battle)
            { c.MapId = MapDefinition.ValeId; c.X = Map.RespawnX; c.Z = Map.RespawnZ; }
        }

        // ------------------------------------------------------------ World da batalha

        /// <summary>Caixa do roteador, lado do canal de origem: respostas da batalha para as conexões daqui.</summary>
        private void PumpRouterOut()
        {
            if (_router == null) return;
            while (_router.TryTakeOut(WorldId, out var o))
            {
                if (!_sessions.TryGetValue(o.Session, out var s) || s.Character != null) continue;
                // a primeira linha da batalha (o @WELCOME) mostra que o herói entrou: daqui em diante as linhas vão para lá
                if (s.InTransit) { s.InTransit = false; s.RoutedTo = SiegeWorldId; }
                if (s.RoutedTo >= 0) s.Outbox.Add(o.Line);
            }
        }

        private void PumpRouterIn()
        {
            if (_router == null) return;
            while (_router.TryTakeIn(WorldId, out var m))
            {
                if (!_sessions.TryGetValue(m.Session, out var g) || g.OriginWorld < 0) continue;
                if (m.Line == SessionRouter.DisconnectLine) { GuestDisconnect(g); continue; }
                var reply = Handle(m.Session, m.Line);
                if (!ReferenceEquals(reply, Deferred)) g.Outbox.Add(reply);
            }
            FlushGuests();
        }

        /// <summary>Saída dos convidados volta à conexão no canal de origem.</summary>
        private void FlushGuests()
        {
            if (_router == null) return;
            foreach (var s in _sessions.Values)
            {
                if (s.OriginWorld < 0 || s.Outbox.Count == 0) continue;
                foreach (var l in s.Outbox) _router.SendOut(s.OriginWorld, s.OriginSession, l);
                s.Outbox.Clear();
            }
        }

        /// <summary>Admit (ADR-0015 Decisão 5.3): id novo, lado, <c>@WELCOME</c>, ficha e <c>@S !</c>; conexão que caiu no caminho = queda.</summary>
        private void AdmitGuest(HeroTicket t)
        {
            int gid = SessionRouter.GuestId(t.OriginWorld, t.OriginSession);
            if (!(MiniJson.Read(t.HeroJson) is IDictionary<string, object?> o)) return;
            var c = SaveData.CharacterFromJson(o, _ids.Next());
            c.AccountName = t.Account;
            var acc = _accounts.Load(t.Account);
            if (acc != null) c.Vault = acc.Vault;
            if (_router != null && _router.TakeClosed(t.OriginWorld, t.OriginSession))
            {   // caiu entre o pedido e a entrada: grava na Fonte de Brasas e solta a conta
                SaveAtEmberFont(c, acc);
                _realm?.Post(new SiegeLeaveRequest(WorldId, gid, t.OriginWorld, t.OriginSession, t.Account, c.Name, HeroJson(c), SiegeLeaveReason.Disconnect));
                _realm?.Post(new LogoutNotice(t.OriginWorld, t.OriginSession, t.Account));
                return;
            }
            var s = Connect(gid);
            s.OriginWorld = t.OriginWorld; s.OriginSession = t.OriginSession; s.Account = acc;
            PlaceBySpawn(c, t.Spawn == SiegeSpawn.Keep ? SiegeSpawn.SideRespawn : t.Spawn);
            EnterWorld(s, c, keepPosition: true);
            if (_siegeBattle?.Setup != null) Push(s, SidesLine());
            if (!string.IsNullOrEmpty(t.Notice)) Sys(s, t.Notice!);
            FlushGuests();
        }

        private static string HeroJson(Character c) => MiniJson.Write(SaveData.CharacterToJson(c, includeVault: false), pretty: false);

        /// <summary>O World da batalha grava sempre com a posição da Fonte de Brasas (ADR-0015, Implementation Guidelines).</summary>
        private void SaveAtEmberFont(Character c, Account? acc)
        {
            c.MapId = MapDefinition.ValeId; c.X = Map.RespawnX; c.Z = Map.RespawnZ;
            try { _repo.Save(c); if (acc != null) _accounts.Save(acc); }
            catch (Exception e) { Console.Error.WriteLine($"[Kezor] cerco: falha ao gravar {c.Name}: {e.Message}"); }
        }

        /// <summary>Convidado caiu: grava na Fonte de Brasas, marca a queda no Realm e solta a conta.</summary>
        private void GuestDisconnect(Session g)
        {
            var c = g.Character;
            string account = g.Account?.Name ?? c?.AccountName ?? "";
            if (c != null)
            {
                _siegeBattle?.OnHeroLeft(c);
                LeaveParty(c);
                GuildHeroLeft(g, c.Name);
                g.Character = null;
                SaveAtEmberFont(c, g.Account);
                _realm?.Post(new SiegeLeaveRequest(WorldId, g.Id, g.OriginWorld, g.OriginSession, account, c.Name, HeroJson(c), SiegeLeaveReason.Disconnect));
                BroadcastExcept(g, $"@EV SYS;{Protocol.Clean(c.Name)} saiu da batalha.");
            }
            _realm?.Post(new LogoutNotice(g.OriginWorld, g.OriginSession, account));
            _sessions.Remove(g.Id);
        }

        /// <summary>Fim da batalha: cada convidado sai (gravado na Fonte de Brasas) e o Realm diz para onde ele volta (Decisão 7).</summary>
        private void ReleaseGuests()
        {
            foreach (var g in _sessions.Values.Where(x => x.OriginWorld >= 0).ToList())
            {
                var c = g.Character;
                if (c == null) continue;
                Push(g, "@EV TRANSIT;volta");
                FlushGuests();
                g.Character = null;
                LeaveParty(c);
                GuildHeroLeft(g, c.Name);
                SaveAtEmberFont(c, g.Account);
                _realm?.Post(new SiegeLeaveRequest(WorldId, g.Id, g.OriginWorld, g.OriginSession, g.Account?.Name ?? c.AccountName, c.Name, HeroJson(c), SiegeLeaveReason.BattleEnd));
                _sessions.Remove(g.Id);
            }
        }

        /// <summary>Desligando o World da batalha: todos gravados na Fonte de Brasas (Decisão 11); o canal de origem é avisado pelo Realm.</summary>
        private void SaveGuestsStopping()
        {
            foreach (var g in _sessions.Values.Where(x => x.OriginWorld >= 0 && x.Character != null).ToList())
                SaveAtEmberFont(g.Character!, g.Account);
        }
    }
}
