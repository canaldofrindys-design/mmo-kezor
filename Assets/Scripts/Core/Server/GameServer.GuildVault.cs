#nullable enable
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.Server.Realm;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Cofre da guilda do lado do canal (ADR-0016, Decisão 6; GDD guilds-and-war §3.7). <c>GUILD DEPOSIT</c> (qualquer membro) e
    /// <c>GUILD WITHDRAW</c> (só o líder, até 50 000 000 por saque), perto do Hadrik. Com Realm, cada operação tem um <c>OpId</c> e o herói
    /// fica pendente até a resposta: não entra no save periódico e, se a conexão cair, só sai do mundo depois dela. Guilda e herói são
    /// gravados no mesmo lote (<see cref="IGuildGoldStore"/>). Canal parando com operação aberta manda <see cref="GoldRescue"/>.
    /// Story: production/epics/guildas-compartilhadas/story-004-cofre-da-guilda.md
    /// </summary>
    public sealed partial class GameServer
    {
        private sealed class GoldOp
        {
            public long Id;
            public Session Session = null!;
            public Character Hero = null!;
            public GoldKind Kind;
            public long Gold;
            /// <summary>Saque: o Realm reservou e o ouro já entrou no herói (o commit foi mandado).</summary>
            public bool Granted;
        }

        private readonly Dictionary<long, GoldOp> _goldOps = new Dictionary<long, GoldOp>();
        private long _nextGoldOp;
        private IGuildGoldStore? _goldStore;

        /// <summary>Onde guilda e herói são gravados juntos: o gravador, se o repositório for ele; senão, um depois do outro.</summary>
        private IGuildGoldStore GoldStore => _goldStore ??= _guildRepo as IGuildGoldStore ?? _repo as IGuildGoldStore ?? new RepoGuildGoldStore(_guildRepo, _repo);

        /// <summary>Operações de cofre abertas neste canal (testes).</summary>
        public int OpenGoldOps => _goldOps.Count;

        private bool HasGoldOp(Character c)
        {
            foreach (var op in _goldOps.Values) if (ReferenceEquals(op.Hero, c)) return true;
            return false;
        }

        private string GuildGold(Session s, Character c, GoldKind kind, string? arg)
        {
            var usage = "ERR use GUILD DEPOSIT <ouro> | GUILD WITHDRAW <ouro>";
            if (GuildOf(c.Name) == null) return "ERR você não está numa guilda";
            var near = NearGuildMaster(c); if (near != "") return near;
            if (arg == null || !long.TryParse(arg, NumberStyles.None, CultureInfo.InvariantCulture, out var gold) || gold <= 0) return usage;
            if (HasGoldOp(c)) return "ERR espere a operação anterior do cofre";
            if (_tradeOf.ContainsKey(s.Id) || _shops.ContainsKey(s.Id)) return "ERR feche a troca e a loja antes de usar o cofre";
            if (kind == GoldKind.Deposit && c.Gold < gold) return "ERR ouro insuficiente";
            if (kind == GoldKind.Withdraw && gold > Guild.MaxWithdraw) return $"ERR o saque máximo é {Guild.MaxWithdraw:N0} de ouro por vez";

            if (_localGuilds != null) return LocalGold(c, kind, gold);
            if (_realm == null) return "ERR guildas indisponíveis";

            var op = new GoldOp { Id = ++_nextGoldOp, Session = s, Hero = c, Kind = kind, Gold = gold };
            object? snap = null;
            if (kind != GoldKind.Withdraw)
            {   // o ouro (ou as Insígnias) sai agora; a foto vai sem ele (recusa devolve)
                Redo(op);
                snap = GoldStore.SnapshotHero(c);
            }
            _goldOps[op.Id] = op;
            return BeginGuild(s, new GuildGoldRequest(WorldId, s.Id, op.Id, kind, gold, snap));
        }

        /// <summary>Sem Realm o canal é o dono do cofre: tudo na hora, guilda e herói gravados juntos.</summary>
        private string LocalGold(Character c, GoldKind kind, long gold)
        {
            var svc = _localGuilds!;
            if (kind == GoldKind.Deposit)
            {
                c.Gold -= gold; c.Inventory.Touch();
                var text = svc.Deposit(c.Name, gold, out var g);
                if (g == null || text.StartsWith("ERR")) { c.Gold += gold; return text; }
                GoldStore.SaveGuildAndHero(g, GoldStore.SnapshotHero(c), heroFirst: true);   // o herói pagou: grava antes
                return text;
            }
            var key = "local:" + (++_nextGoldOp);
            var err = svc.ReserveWithdraw(key, c.Name, gold);
            if (err != null) return err;
            c.Gold += gold; c.Inventory.Touch();
            var guild = svc.CommitWithdraw(key, c.Name)!;
            GoldStore.SaveGuildAndHero(guild, GoldStore.SnapshotHero(c), heroFirst: false);   // o cofre pagou: grava antes
            return $"OK sacou do cofre da guilda {guild.Name} (saldo {guild.VaultGold:N0})";
        }

        /// <summary>Faz o efeito da operação no herói: depósito tira o ouro, saque soma, Insígnias saem do inventário.</summary>
        private void Redo(GoldOp op)
        {
            var c = op.Hero;
            switch (op.Kind)
            {
                case GoldKind.Deposit: c.Gold -= op.Gold; break;
                case GoldKind.Withdraw: c.Gold += op.Gold; break;
                case GoldKind.Insignia: TakeItems(c, ItemDatabase.FortressInsignia, (int)op.Gold); break;
                case GoldKind.Upgrade: TakeItems(c, ItemDatabase.RuneOfTheWall, (int)op.Gold); break;
            }
            c.Inventory.Touch();
        }

        /// <summary>Desfaz o efeito. Insígnias sem lugar no inventário vão para o chão, reservadas ao dono (só com <paramref name="dropIfFull"/>).</summary>
        private void Undo(GoldOp op, bool dropIfFull)
        {
            var c = op.Hero;
            switch (op.Kind)
            {
                case GoldKind.Deposit: c.Gold += op.Gold; break;
                case GoldKind.Withdraw: c.Gold -= op.Gold; break;
                case GoldKind.Insignia: ReturnItems(c, ItemDatabase.FortressInsignia, (int)op.Gold, dropIfFull); break;
                case GoldKind.Upgrade: ReturnItems(c, ItemDatabase.RuneOfTheWall, (int)op.Gold, dropIfFull); break;
            }
            c.Inventory.Touch();
        }

        /// <summary>Resposta do Realm: saque reservado (soma e confirma), feito, ou recusado (depósito devolve o ouro).</summary>
        private void FinishGold(GoldReply r)
        {
            if (!_goldOps.TryGetValue(r.OpId, out var op)) return;
            var c = op.Hero;
            if (r.Outcome == GoldOutcome.Granted)
            {
                c.Gold += op.Gold; c.Inventory.Touch();
                op.Granted = true;
                _realm!.Post(new GuildGoldCommit(WorldId, op.Id, c.Name, GoldStore.SnapshotHero(c)));
                return;   // espera o "feito" (o herói continua pendente)
            }
            if (r.Outcome == GoldOutcome.Refused && (op.Kind != GoldKind.Withdraw || op.Granted))
                Undo(op, dropIfFull: true);   // depósito e Insígnias voltam; saque desfeito depois de somado sai de novo
            _goldOps.Remove(op.Id);
            _realm?.Post(new GuildGoldAck(WorldId, op.Id));
            var s = op.Session;
            if (s.CloseAfterGold) { s.CloseAfterGold = false; Disconnect(s.Id); return; }   // agora grava o herói e solta a conta
            if (_sessions.ContainsKey(s.Id) && _pendingLogin.TryGetValue(s.Id, out var p) && p.Kind == LoginKind.Guild)
                CompletePending(s, p, r.Text);
        }

        /// <summary>
        /// Canal parando (desligamento ou queda): quem tem operação de cofre aberta não é gravado direto; vai ao Realm o resgate com as
        /// duas fotos (com e sem o efeito), e o Realm grava a que bate com o que decidiu. Depois, salva os outros como sempre.
        /// </summary>
        public void SaveAllStopping()
        {
            if (_realm != null)
                foreach (var op in _goldOps.Values.ToList())
                {
                    var c = op.Hero;
                    // depósito e Insígnias: já saíram do herói; saque: o ouro só entrou se foi concedido
                    bool applied = op.Kind != GoldKind.Withdraw || op.Granted;
                    object now = GoldStore.SnapshotHero(c);
                    if (applied) Undo(op, dropIfFull: false); else Redo(op);   // a outra foto
                    object other = GoldStore.SnapshotHero(c);
                    if (applied) Redo(op); else Undo(op, dropIfFull: false);
                    _realm.Post(applied ? new GoldRescue(WorldId, op.Id, now, other) : new GoldRescue(WorldId, op.Id, other, now));
                }
            if (WorldId == SiegeWorldId) SaveGuestsStopping();   // batalha do cerco: todos na Fonte de Brasas (ADR-0015 Decisão 11)
            SaveAll();
        }
    }
}
