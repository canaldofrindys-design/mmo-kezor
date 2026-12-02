#nullable enable
using System;
using System.Collections.Generic;

namespace Kezor.Core.Server.Realm
{
    /// <summary>
    /// Cofre da guilda no Realm (ADR-0016, Decisão 6). Toda operação tem um <c>OpId</c> do canal; o Realm guarda a decisão até o canal
    /// confirmar (<see cref="GuildGoldAck"/>) ou mandar o resgate (<see cref="GoldRescue"/>), e grava guilda e herói no mesmo lote
    /// (<see cref="IGuildGoldStore"/>). O ouro nunca duplica nem some, inclusive quando um canal cai no meio.
    /// Story: production/epics/guildas-compartilhadas/story-004-cofre-da-guilda.md
    /// </summary>
    public sealed partial class Realm
    {
        private enum GoldStatus { Applied, Refused, Reserved, Committed }

        private IGuildGoldStore? _goldStore;
        private readonly Dictionary<(int World, long Op), (GoldKind Kind, GoldStatus Status)> _goldOps = new Dictionary<(int, long), (GoldKind, GoldStatus)>();

        /// <summary>Operações de ouro com decisão guardada (testes: volta a 0 quando os canais confirmam).</summary>
        public int OpenGoldOps => _goldOps.Count;

        private static string OpKey(int world, long op) => world + ":" + op;

        private bool HandleGold(RealmRequest r)
        {
            switch (r)
            {
                case GuildGoldRequest q: GoldRequest(q); return true;
                case GuildGoldCommit c: GoldCommit(c); return true;
                case GuildGoldCancel x: GoldCancel(x); return true;
                case GuildGoldAck a: _goldOps.Remove((a.WorldId, a.OpId)); return true;
                case GoldRescue rs: Rescue(rs); return true;
            }
            return false;
        }

        private void GoldRequest(GuildGoldRequest q)
        {
            var key = (q.WorldId, q.OpId);
            var hero = HeroOf(q);
            if (_guildSvc == null || hero == null)
            {
                _goldOps[key] = (q.Kind, GoldStatus.Refused);
                Reply(new GoldReply(q.WorldId, q.SessionId, q.OpId, GoldOutcome.Refused, _guildSvc == null ? "ERR guildas indisponíveis" : "ERR faça LOGIN ou CREATE primeiro"));
                return;
            }
            if (q.Kind == GoldKind.Upgrade)
            {   // melhoria do castelo (cerco story 006): runas do herói, ouro do cofre e o nível novo num lote só
                Guild? ug = null;
                var utext = _siegeCal == null ? "ERR o cerco está indisponível"
                    : SiegeUpgrades.Apply(_guildSvc, _castle, hero, (int)Math.Min(int.MaxValue, q.Gold), q.Detail, _siegePhase, out ug);
                _goldOps[key] = (q.Kind, ug != null ? GoldStatus.Applied : GoldStatus.Refused);
                if (ug != null)
                {
                    var castleJson = MiniJson.Write(_castle.ToJson(), pretty: false);
                    try
                    {
                        if (_goldStore != null) _goldStore.SaveGuildHeroAndRealmState(ug, q.HeroSnap, CastleState.Key, castleJson);
                        else { _guildRepo?.SaveGuild(ug); _realmState?.SaveRealmState(CastleState.Key, castleJson); }
                    }
                    catch (Exception e) { Console.Error.WriteLine($"[Kezor] falha ao gravar a melhoria do castelo: {e.Message}"); }
                    _guildCopies.Add(CastleUpdate.Of(_castle));
                }
                FlushGuild();
                Reply(new GoldReply(q.WorldId, q.SessionId, q.OpId, ug != null ? GoldOutcome.Done : GoldOutcome.Refused, utext));
                return;
            }
            if (q.Kind == GoldKind.Deposit || q.Kind == GoldKind.Insignia)
            {
                Guild? g;
                var text = q.Kind == GoldKind.Deposit ? _guildSvc.Deposit(hero, q.Gold, out g)
                    : _siegeCal == null ? Refuse("ERR o cerco está indisponível", out g)
                    : SiegeRegistry.HandIn(_guildSvc, hero, (int)Math.Min(int.MaxValue, q.Gold), SiegeWeek, _siegePhase, out g);   // Insígnias: o mesmo caminho do depósito (cerco story 002)
                bool ok = !text.StartsWith("ERR");
                _goldOps[key] = (q.Kind, ok ? GoldStatus.Applied : GoldStatus.Refused);
                if (ok) SaveGold(g!, q.HeroSnap, heroFirst: true);   // cofre e herói sem o ouro, no mesmo lote (sem transação, o herói antes)
                FlushGuild();
                Reply(new GoldReply(q.WorldId, q.SessionId, q.OpId, ok ? GoldOutcome.Done : GoldOutcome.Refused, text));
                return;
            }
            var err = _guildSvc.ReserveWithdraw(OpKey(q.WorldId, q.OpId), hero, q.Gold);
            _goldOps[key] = (q.Kind, err == null ? GoldStatus.Reserved : GoldStatus.Refused);
            Reply(new GoldReply(q.WorldId, q.SessionId, q.OpId, err == null ? GoldOutcome.Granted : GoldOutcome.Refused, err ?? ""));
        }

        private void GoldCommit(GuildGoldCommit c)
        {
            var key = (c.WorldId, c.OpId);
            if (!_goldOps.TryGetValue(key, out var op) || op.Status != GoldStatus.Reserved) return;
            var g = _guildSvc?.CommitWithdraw(OpKey(c.WorldId, c.OpId), c.Hero);
            _goldOps[key] = (op.Kind, GoldStatus.Committed);
            if (g != null) SaveGold(g, c.HeroSnap);   // cofre sem o ouro e herói com ele, no mesmo lote
            FlushGuild();
            var session = _heroes.TryGetValue(c.Hero, out var o) && o.WorldId == c.WorldId ? o.SessionId : 0;
            Reply(new GoldReply(c.WorldId, session, c.OpId, GoldOutcome.Done,
                g == null ? "OK" : $"OK sacou do cofre da guilda {g.Name} (saldo {g.VaultGold:N0})"));
        }

        private void GoldCancel(GuildGoldCancel x)
        {
            var key = (x.WorldId, x.OpId);
            if (!_goldOps.TryGetValue(key, out var op) || op.Status != GoldStatus.Reserved) return;
            _guildSvc?.CancelWithdraw(OpKey(x.WorldId, x.OpId));
            _goldOps[key] = (op.Kind, GoldStatus.Refused);
            Reply(new GoldReply(x.WorldId, 0, x.OpId, GoldOutcome.Refused, "ERR o saque foi desfeito"));
        }

        /// <summary>Canal parando com a operação aberta: grava a foto que bate com a decisão (a fila é FIFO: o Realm já decidiu).</summary>
        private void Rescue(GoldRescue rs)
        {
            var key = (rs.WorldId, rs.OpId);
            if (!_goldOps.TryGetValue(key, out var op)) return;   // nunca chegou um pedido com este número: nada a gravar pelo Realm
            _goldOps.Remove(key);
            try
            {
                switch (op.Status)
                {
                    case GoldStatus.Applied:
                    case GoldStatus.Committed:
                        _goldStore?.SaveHero(rs.IfApplied);
                        break;
                    case GoldStatus.Refused:
                        _goldStore?.SaveHero(rs.IfNotApplied);
                        break;
                    case GoldStatus.Reserved:   // saque reservado e nunca confirmado: o ouro volta ao cofre, o herói fica sem ele
                        var g = _guildSvc?.CancelWithdraw(OpKey(rs.WorldId, rs.OpId));
                        if (g != null) _goldStore?.SaveGuildAndHero(g, rs.IfNotApplied);
                        else _goldStore?.SaveHero(rs.IfNotApplied);
                        break;
                }
            }
            catch (Exception e) { Console.Error.WriteLine($"[Kezor] resgate do ouro {rs.WorldId}:{rs.OpId}: {e.Message}"); }
        }

        /// <summary>
        /// Canal parado: as decisões dele somem. Saque ainda reservado (sem resgate, porque o canal não chegou a mandar) volta ao
        /// cofre: o herói não foi gravado com o ouro.
        /// </summary>
        private void GoldWorldStopped(int worldId)
        {
            var mine = new List<(int, long)>();
            foreach (var kv in _goldOps) if (kv.Key.World == worldId) mine.Add(kv.Key);
            foreach (var k in mine)
            {
                if (_goldOps[k].Status == GoldStatus.Reserved)
                {
                    var g = _guildSvc?.CancelWithdraw(OpKey(k.Item1, k.Item2));
                    if (g != null) SaveGold(g, null);
                }
                _goldOps.Remove(k);
            }
        }

        private static string Refuse(string text, out Guild? g) { g = null; return text; }

        private void SaveGold(Guild g, object? hero, bool heroFirst = false)
        {
            try
            {
                if (_goldStore != null) _goldStore.SaveGuildAndHero(g, hero, heroFirst);
                else _guildRepo?.SaveGuild(g);
            }
            catch (Exception e) { Console.Error.WriteLine($"[Kezor] falha ao salvar o cofre de {g.Name}: {e.Message}"); }
        }
    }
}
