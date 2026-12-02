#nullable enable
using System;
using System.Collections.Generic;

namespace Kezor.Core.Server.Realm
{
    /// <summary>
    /// O Realm como dono das guildas, dos convites e da guerra por abates (ADR-0016, Decisões 1 a 5, 8 e 13). As regras são as do
    /// <see cref="GuildService"/>; aqui fica quem é quem (sessão ↔ herói, pelo <see cref="PresenceUpdate"/>) e a entrega: primeiro as
    /// cópias (<see cref="GuildView"/>, <see cref="GuildRemoved"/>, <see cref="WarUpdate"/>) para todos os World, depois as
    /// <see cref="SessionLines"/> e a resposta de quem pediu (Decisão 5). Tudo na thread do Realm.
    /// Story: production/epics/guildas-compartilhadas/story-001-guildas-no-realm.md
    /// </summary>
    public sealed partial class Realm
    {
        private GuildService? _guildSvc;
        private IGuildRepository? _guildRepo;
        private long _guildViewVersion;
        private readonly Dictionary<string, Owner> _heroes = new Dictionary<string, Owner>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<(int World, int Session), string> _sessionHero = new Dictionary<(int, int), string>();
        /// <summary>Nome de guilda reservado por um "fundar" em andamento, com o canal que reservou.</summary>
        private readonly Dictionary<string, int> _guildNames = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        // saída do passo atual, entregue em ordem por FlushGuild
        private readonly List<RealmReply> _guildCopies = new List<RealmReply>();
        private readonly List<((int World, int Session) To, string Line)> _guildLines = new List<((int, int), string)>();
        private readonly List<string> _guildNotices = new List<string>();

        /// <summary>Regras de guilda do Realm (testes e status). Null até o primeiro World ligar com o repositório.</summary>
        public GuildService? Guilds => _guildSvc;

        /// <summary>Heróis no jogo, em qualquer canal (testes).</summary>
        public int HeroesInGame => _heroes.Count;

        /// <summary>
        /// Um World ligou (<c>GameServer.AttachRealm</c>, na montagem, antes das threads): o primeiro traz o repositório de guildas e o
        /// Realm carrega todas; cada World recebe as cópias de todas as guildas e guerras antes de abrir a porta (Decisão 2).
        /// </summary>
        public void AttachGuilds(IWorld world, IGuildRepository repo, IRankingRepository? rankRepo = null, IGuildGoldStore? goldStore = null)
        {
            _goldStore ??= goldStore;
            AttachRanking(rankRepo);
            if (_guildSvc == null)
            {
                _guildRepo = repo;
                _guildSvc = new GuildService(new Presence(this), new Events(this), repo.LoadAllGuilds(), _clock);
            }
            foreach (var g in _guildSvc.Guilds.Values) world.Deliver(GuildView.Of(g, ++_guildViewVersion));
            foreach (var w in _guildSvc.Wars) world.Deliver(new WarUpdate(w.A, w.B, w.ScoreA, w.ScoreB, true));
        }

        /// <summary>Passa o tempo de jogo das guerras (o laço do Realm chama com o tempo real decorrido; ADR-0013 Decisão 6).</summary>
        public void AdvanceGuildTime(double dt)
        {
            AdvanceRankingTime(dt);
            AdvanceSiege();
            if (_guildSvc == null) return;
            _guildSvc.Tick(dt);
            FlushGuild();
        }

        private string? HeroOf(RealmRequest r) => _sessionHero.TryGetValue((r.WorldId, r.SessionId), out var h) ? h : null;

        private bool HandleGuild(RealmRequest r)
        {
            switch (r)
            {
                case PresenceUpdate p: Presence_(p); return true;
                case GuildCommandRequest c:
                {
                    var hero = HeroOf(c);
                    string text = _guildSvc == null ? "ERR guildas indisponíveis" : hero == null ? "ERR faça LOGIN ou CREATE primeiro" : _guildSvc.Command(hero, c.Op, c.Arg);
                    FlushGuild();
                    Reply(new GuildReply(c.WorldId, c.SessionId, text));
                    return true;
                }
                case GuildCreateRequest cr:
                {
                    var hero = HeroOf(cr);
                    string? err = _guildSvc == null ? "ERR guildas indisponíveis" : hero == null ? "ERR faça LOGIN ou CREATE primeiro"
                        : _guildSvc.CanCreate(hero, cr.Name) ?? (_guildNames.ContainsKey(cr.Name) ? "ERR já existe uma guilda com esse nome" : null);
                    if (err != null) { Reply(new GuildReply(cr.WorldId, cr.SessionId, err)); return true; }
                    _guildNames[cr.Name] = cr.WorldId;
                    Reply(new GuildReply(cr.WorldId, cr.SessionId, "", Reserved: true, Name: cr.Name));
                    return true;
                }
                case GuildCreateCommit cm:
                {
                    _guildNames.Remove(cm.Name);
                    string text = _guildSvc == null ? "ERR guildas indisponíveis" : _guildSvc.Create(cm.Hero, cm.Name, _clock.UtcNow.UtcDateTime);
                    FlushGuild();
                    Reply(new GuildReply(cm.WorldId, cm.SessionId, text));
                    return true;
                }
                case GuildCreateCancel cc:
                    if (_guildNames.TryGetValue(cc.Name, out var by) && by == cc.WorldId) _guildNames.Remove(cc.Name);
                    return true;
                case GuildChatRequest ch:
                {
                    var hero = HeroOf(ch);
                    string text = _guildSvc == null ? "ERR guildas indisponíveis" : hero == null ? "ERR faça LOGIN ou CREATE primeiro" : _guildSvc.Chat(hero, ch.Text);
                    FlushGuild();
                    Reply(new GuildReply(ch.WorldId, ch.SessionId, text));
                    return true;
                }
                case AllianceChatRequest ac:
                {
                    var hero = HeroOf(ac);
                    string text = _guildSvc == null ? "ERR guildas indisponíveis" : hero == null ? "ERR faça LOGIN ou CREATE primeiro" : _guildSvc.AllianceChat(hero, ac.Text);
                    FlushGuild();
                    Reply(new GuildReply(ac.WorldId, ac.SessionId, text));
                    return true;
                }
                case AddWarPointsRequest wp:
                {
                    var hero = HeroOf(wp);
                    if (_guildSvc != null && hero != null) _guildSvc.WarKill(hero, wp.Victim);   // o Realm confere a guerra; ponto velho não soma
                    FlushGuild();
                    return true;
                }
                case GuildHeroDeleted hd:
                    _guildSvc?.HeroDeleted(hd.Hero);
                    FlushGuild();
                    return true;
            }
            return false;
        }

        private void Presence_(PresenceUpdate p)
        {
            var key = (p.WorldId, p.SessionId);
            if (p.Hero != null)
            {
                _heroes[p.Hero] = new Owner(p.WorldId, p.SessionId);
                _sessionHero[key] = p.Hero;
                _guildSvc?.HeroEntered(p.Hero);
            }
            else if (_sessionHero.TryGetValue(key, out var hero))
            {
                _sessionHero.Remove(key);
                if (_heroes.TryGetValue(hero, out var o) && o.WorldId == p.WorldId && o.SessionId == p.SessionId) _heroes.Remove(hero);
                if (_guildSvc != null)
                {
                    if (p.LeftGame) _guildSvc.HeroLeftGame(hero);
                    var g = _guildSvc.GuildOf(hero);
                    if (g != null) _guildSvc.SendGuild(g);   // os colegas veem que ele saiu
                }
            }
            FlushGuild();
        }

        /// <summary>Canal parado: os heróis dele saem do jogo para a guilda e as reservas de nome dele somem.</summary>
        private void GuildWorldStopped(int worldId)
        {
            GoldWorldStopped(worldId);
            var gone = new List<(int, int)>();
            foreach (var kv in _sessionHero) if (kv.Key.World == worldId) gone.Add(kv.Key);
            foreach (var k in gone) Presence_(new PresenceUpdate(k.Item1, k.Item2, null));
            var names = new List<string>();
            foreach (var kv in _guildNames) if (kv.Value == worldId) names.Add(kv.Key);
            foreach (var n in names) _guildNames.Remove(n);
        }

        /// <summary>Entrega a saída do passo: cópias para todos os World, depois as linhas por sessão, depois os avisos gerais.</summary>
        private void FlushGuild()
        {
            if (_guildCopies.Count > 0)
            {
                foreach (var copy in _guildCopies) foreach (var w in _worlds.Values) w.Deliver(copy);   // o mesmo objeto para todos
                _guildCopies.Clear();
            }
            if (_guildLines.Count > 0)
            {
                var bySession = new Dictionary<(int, int), List<string>>();
                var order = new List<(int, int)>();
                foreach (var (to, line) in _guildLines)
                {
                    if (!bySession.TryGetValue(to, out var list)) { bySession[to] = list = new List<string>(); order.Add(to); }
                    list.Add(line);
                }
                _guildLines.Clear();
                foreach (var to in order) Reply(new SessionLines(to.Item1, to.Item2, bySession[to].ToArray()));
            }
            if (_guildNotices.Count > 0)
            {
                foreach (var line in _guildNotices) foreach (var w in _worlds.Values) w.Deliver(new AnnounceReply(w.WorldId, line));
                _guildNotices.Clear();
            }
        }

        private sealed class Presence : IGuildPresence
        {
            private readonly Realm _r;
            public Presence(Realm r) { _r = r; }
            public int ChannelOf(string hero) => _r._heroes.TryGetValue(hero, out var o) ? o.WorldId : 0;
            public RankingEntry? RankingOf(string hero) => _r._ranking.Get(hero);
        }

        private sealed class Events : IGuildEvents
        {
            private readonly Realm _r;
            public Events(Realm r) { _r = r; }
            public void ToHero(string hero, string line)
            {
                if (_r._heroes.TryGetValue(hero, out var o)) _r._guildLines.Add(((o.WorldId, o.SessionId), line));
            }
            public void Notice(string text) => _r._guildNotices.Add("@EV SYS;" + Protocol.Clean(text));
            public void GuildChanged(Guild g)
            {
                _r._guildCopies.Add(GuildView.Of(g, ++_r._guildViewVersion));
                try { _r._guildRepo?.SaveGuild(g); } catch (Exception e) { Console.Error.WriteLine($"[Kezor] falha ao salvar guilda {g.Name}: {e.Message}"); }
            }
            public void GuildRemoved(string name)
            {
                _r._guildCopies.Add(new GuildRemoved(name));
                try { _r._guildRepo?.DeleteGuild(name); } catch (Exception e) { Console.Error.WriteLine($"[Kezor] falha ao apagar guilda {name}: {e.Message}"); }
                _r.CastleGuildRemoved(name);   // dona dissolvida perde o castelo (cerco story 001)
            }
            public void WarChanged(GuildWar w) => _r._guildCopies.Add(new WarUpdate(w.A, w.B, w.ScoreA, w.ScoreB, w.Active));
        }
    }
}
