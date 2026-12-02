#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Kezor.Core.Characters;
using Kezor.Core.Server.Realm;
using static Kezor.Core.Server.Protocol;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Guildas do lado do canal (ADR-0016). As regras ficam no <see cref="GuildService"/>: com Realm ligado, quem roda é o Realm
    /// (uma guilda só para todos os canais); sem Realm (testes, servidor do editor antigo), o próprio canal roda um
    /// <see cref="GuildService"/> local. Nos dois casos o canal só lê o <see cref="GuildDirectory"/> (cópias de leitura) para
    /// fogo amigo, nome no snapshot, guerra e ranking, e faz antes as checagens que dependem do mapa e do herói: Hadrik a 6,5 m,
    /// nível, ouro, área segura e mute no chat.
    /// Story: production/epics/guildas-compartilhadas/story-001-guildas-no-realm.md
    /// </summary>
    public sealed partial class GameServer
    {
        private readonly GuildDirectory _guildDir = new GuildDirectory();
        private GuildService? _localGuilds;            // só sem Realm
        private IGuildRepository _guildRepo = new InMemoryGuildRepository();
        private long _localViewVersion;

        /// <summary>Guildas que este canal enxerga (cópias de leitura), por nome.</summary>
        public IReadOnlyDictionary<string, GuildView> Guilds => _guildDir.All;
        public GuildDirectory GuildDirectory => _guildDir;
        /// <summary>Onde as guildas são gravadas (o Realm usa o do primeiro canal ligado a ele).</summary>
        public IGuildRepository GuildRepository => _guildRepo;

        private void InitGuilds(IGuildRepository? repo)
        {
            _guildRepo = repo ?? new InMemoryGuildRepository();
            _localGuilds = new GuildService(new LocalPresence(this), new LocalEvents(this), _guildRepo.LoadAllGuilds(), _opt.Clock);
            foreach (var g in _localGuilds.Guilds.Values) _guildDir.Set(GuildView.Of(g, ++_localViewVersion));
        }

        /// <summary>Ligado ao Realm: as guildas passam a ser dele; este canal só recebe as cópias.</summary>
        private void GuildsToRealm()
        {
            _localGuilds = null;
            foreach (var name in _guildDir.All.Keys.ToList()) _guildDir.Remove(name);
        }

        public GuildView? GuildOf(string charName) => _guildDir.GuildOf(charName);

        /// <summary>Duração da guerra por abates (só sem Realm; com Realm vale a do Realm).</summary>
        public float WarDuration
        {
            get => _localGuilds?.WarDuration ?? 600f;
            set { if (_localGuilds != null) _localGuilds.WarDuration = value; }
        }

        private string NearGuildMaster(Character c)
        {
            var map = MapOf(c.MapId);
            if (!map.InSafeZone(c.X, c.Z)) return "ERR só é possível na vila";
            foreach (var n in map.Npcs) if (n.Role == "guild" && MathK.Dist(c.X, c.Z, n.X, n.Z) <= 6.5f) return "";
            return "ERR fale com o Hadrik, o Arauto das Guildas";
        }

        private string GuildCmd(Session s, Character c, string[] p)
        {
            if (p.Length < 2) return "ERR use GUILD CREATE <nome>|INVITE <nome>|ACCEPT|DECLINE|LEAVE|KICK <nome>|PROMOTE <nome>|DEMOTE <nome>|DISBAND|INFO|VAULT|DEPOSIT <ouro>|WITHDRAW <ouro>";
            var op = p[1].ToUpperInvariant();
            var arg = p.Length > 2 ? p[2] : null;
            if (op == "ALLY")
            {   // GUILD ALLY INVITE <guilda>|ACCEPT|DECLINE|LEAVE|KICK <guilda> (ADR-0016, Decisão 11)
                var sub = arg?.ToUpperInvariant();
                if (sub != "INVITE" && sub != "ACCEPT" && sub != "DECLINE" && sub != "LEAVE" && sub != "KICK")
                    return "ERR use GUILD ALLY INVITE <guilda>|ACCEPT|DECLINE|LEAVE|KICK <guilda>";
                op = "ALLY" + sub;
                arg = p.Length > 3 ? p[3] : null;
            }
            if (op == "CREATE") return GuildCreate(s, c, arg);
            if (op == "ACCEPT" && c.Level < Guild.JoinMinLevel) return $"ERR requer nível {Guild.JoinMinLevel} para entrar numa guilda";
            if (op == "DEPOSIT") return GuildGold(s, c, GoldKind.Deposit, arg);
            if (op == "WITHDRAW") return GuildGold(s, c, GoldKind.Withdraw, arg);
            if (_localGuilds != null) return _localGuilds.Command(c.Name, op, arg);
            if (_realm == null) return "ERR guildas indisponíveis";
            return BeginGuild(s, new GuildCommandRequest(WorldId, s.Id, op, arg));
        }

        /// <summary>Checagens do canal para fundar (Hadrik, nível, ouro) e as que dá para adiantar com a cópia; a palavra final é do dono.</summary>
        private string GuildCreate(Session s, Character c, string? name)
        {
            if (GuildOf(c.Name) != null) return "ERR você já está numa guilda";
            var near = NearGuildMaster(c); if (near != "") return near;
            if (name == null || !Guild.ValidName(name)) return "ERR o nome da guilda deve ter 3-14 letras/números";
            if (_guildDir.Get(name) != null) return "ERR já existe uma guilda com esse nome";
            if (c.Level < Guild.CreateMinLevel) return $"ERR requer nível {Guild.CreateMinLevel}";
            if (Guild.CreateCost > 0 && c.Gold < Guild.CreateCost) return $"ERR custa {Guild.CreateCost:N0} de ouro";
            if (_localGuilds != null)
            {
                var err = _localGuilds.CanCreate(c.Name, name);
                if (err != null) return err;
                c.Gold -= Guild.CreateCost; c.Inventory.Touch();
                return _localGuilds.Create(c.Name, name, WallNow);
            }
            if (_realm == null) return "ERR guildas indisponíveis";
            var r = BeginGuild(s, new GuildCreateRequest(WorldId, s.Id, name));
            _pendingLogin[s.Id].CharName = name;
            return r;
        }

        /// <summary>Manda o pedido de guilda ao Realm; a sessão espera a resposta (as linhas seguintes ficam guardadas, em ordem).</summary>
        private string BeginGuild(Session s, RealmRequest request)
        {
            _pendingLogin[s.Id] = new PendingLogin { Kind = LoginKind.Guild, Account = s.Account?.Name ?? "", Created = WallNow };
            _realm!.Post(request);
            return Deferred;
        }

        /// <summary>
        /// Resposta do Realm a um pedido de guilda. Fundar tem dois passos: com o nome reservado, o canal cobra o ouro, grava o herói
        /// e confirma (<see cref="GuildCreateCommit"/>); a resposta final chega depois das cópias e do @GUILD.
        /// </summary>
        private void FinishGuild(GuildReply r)
        {
            if (!_sessions.TryGetValue(r.SessionId, out var s) || !_pendingLogin.TryGetValue(r.SessionId, out var p) || p.Kind != LoginKind.Guild)
            {   // a sessão caiu enquanto esperava: o nome reservado fica livre
                if (r.Reserved) _realm?.Post(new GuildCreateCancel(WorldId, r.Name));
                return;
            }
            if (r.Reserved)
            {
                var c = s.Character;
                if (c == null || c.Gold < Guild.CreateCost)
                {
                    _realm?.Post(new GuildCreateCancel(WorldId, r.Name));
                    CompletePending(s, p, c == null ? "ERR faça LOGIN ou CREATE primeiro" : $"ERR custa {Guild.CreateCost:N0} de ouro");
                    return;
                }
                c.Gold -= Guild.CreateCost; c.Inventory.Touch();
                SaveCharacter(s);   // o ouro sai e é gravado antes de a guilda existir: nunca há guilda de graça
                p.Line = "pago";
                _realm!.Post(new GuildCreateCommit(WorldId, s.Id, r.Name, c.Name));
                return;   // continua esperando a resposta final
            }
            if (p.Line == "pago" && r.Text.StartsWith("ERR") && s.Character != null)
            {   // o Realm recusou depois da cobrança: devolve o ouro e grava
                s.Character.Gold += Guild.CreateCost; s.Character.Inventory.Touch();
                SaveCharacter(s);
            }
            CompletePending(s, p, r.Text);
        }

        /// <summary>Linhas do Realm para sessões deste canal (@GUILD, @EV …).</summary>
        private void DeliverSessionLines(SessionLines l)
        {
            if (!_sessions.TryGetValue(l.SessionId, out var s)) return;
            foreach (var line in l.Lines) Push(s, line);
        }

        private string GuildSay(Session s, Character c, string text)
        {
            if (_localGuilds != null) return _localGuilds.Chat(c.Name, text);
            if (_realm == null) return "ERR guildas indisponíveis";
            if (GuildOf(c.Name) == null) return "ERR você não está numa guilda";
            return BeginGuild(s, new GuildChatRequest(WorldId, s.Id, text));
        }

        /// <summary><c>/a</c> (ASAY): chat das guildas aliadas, em todos os canais.</summary>
        private string AllianceSay(Session s, Character c, string text)
        {
            if (_localGuilds != null) return _localGuilds.AllianceChat(c.Name, text);
            if (_realm == null) return "ERR guildas indisponíveis";
            if (GuildOf(c.Name)?.Alliance == null) return "ERR sua guilda não está numa aliança";
            return BeginGuild(s, new AllianceChatRequest(WorldId, s.Id, text));
        }

        /// <summary>Herói entrou no mundo: @GUILD (dele e dos colegas, com quem está online) e placar da guerra.</summary>
        private void GuildHeroEntered(Session s, Character c)
        {
            if (GuildOf(c.Name) == null) { Push(s, "@GUILD NONE"); Push(s, "@ALLY NONE"); }
            if (_localGuilds != null) _localGuilds.HeroEntered(c.Name);
            else _realm?.Post(new PresenceUpdate(WorldId, s.Id, c.Name, LeftGame: false));
        }

        /// <summary>Herói saiu do mundo (SELECT, queda, saída): o convite some e os colegas veem que ele saiu.</summary>
        private void GuildHeroLeft(Session s, string hero)
        {
            if (_localGuilds != null)
            {
                _localGuilds.HeroLeftGame(hero);
                var g = _localGuilds.GuildOf(hero);
                if (g != null) _localGuilds.SendGuild(g);
            }
            else _realm?.Post(new PresenceUpdate(WorldId, s.Id, null));
        }

        /// <summary>Herói apagado: sai da guilda (o líder já foi recusado antes).</summary>
        private void GuildHeroDeleted(string hero)
        {
            if (_localGuilds != null) _localGuilds.HeroDeleted(hero);
            else _realm?.Post(new GuildHeroDeleted(WorldId, hero));
        }

        // ------------------------------------------------------------ sem Realm: o canal é o dono

        private sealed class LocalPresence : IGuildPresence
        {
            private readonly GameServer _gs;
            public LocalPresence(GameServer gs) { _gs = gs; }
            public int ChannelOf(string hero) => _gs.CharByName(hero) != null ? Math.Max(1, _gs.WorldId) : 0;
            public RankingEntry? RankingOf(string hero)
            {
                var c = _gs.CharByName(hero);
                if (c != null) _gs._ranking.Update(c);   // online: a linha de agora
                return _gs._ranking.Get(hero);
            }
        }

        private sealed class LocalEvents : IGuildEvents
        {
            private readonly GameServer _gs;
            public LocalEvents(GameServer gs) { _gs = gs; }
            public void ToHero(string hero, string line) { var c = _gs.CharByName(hero); if (c != null) _gs.Push(c, line); }
            public void Notice(string text) => _gs.SysRealm(text);
            public void GuildChanged(Guild g)
            {
                _gs._guildDir.Set(GuildView.Of(g, ++_gs._localViewVersion));
                try { _gs._guildRepo.SaveGuild(g); } catch (Exception e) { Console.Error.WriteLine($"[Kezor] falha ao salvar guilda {g.Name}: {e.Message}"); }
            }
            public void GuildRemoved(string name)
            {
                _gs._guildDir.Remove(name);
                try { _gs._guildRepo.DeleteGuild(name); } catch (Exception e) { Console.Error.WriteLine($"[Kezor] falha ao apagar guilda {name}: {e.Message}"); }
            }
            public void WarChanged(GuildWar w) => _gs._guildDir.SetWar(new WarUpdate(w.A, w.B, w.ScoreA, w.ScoreB, w.Active));
        }
    }
}
