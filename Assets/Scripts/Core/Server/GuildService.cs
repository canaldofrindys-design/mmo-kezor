#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using static Kezor.Core.Server.Protocol;

namespace Kezor.Core.Server
{
    /// <summary>Onde está um herói para a guilda: canal (0 = fora do jogo). O Realm sabe pelo <c>PresenceUpdate</c>; sem Realm, o próprio canal.</summary>
    public interface IGuildPresence
    {
        /// <summary>Canal em que o herói está jogando agora; 0 = fora do jogo.</summary>
        int ChannelOf(string hero);
        /// <summary>Última linha de ranking do herói (nível, classe, Comando), para o limite de membros; null = não se sabe.</summary>
        RankingEntry? RankingOf(string hero) => null;
    }

    /// <summary>O que sai das regras de guilda: linhas para heróis, avisos, guilda mudada ou removida e guerra mudada.</summary>
    public interface IGuildEvents
    {
        /// <summary>Linha pronta (<c>@GUILD …</c>, <c>@EV …</c>) para um herói que está no jogo.</summary>
        void ToHero(string hero, string line);
        /// <summary>Aviso do sistema para o servidor inteiro (todos os canais).</summary>
        void Notice(string text);
        /// <summary>A guilda mudou: atualizar as cópias de leitura e gravar.</summary>
        void GuildChanged(Guild g);
        /// <summary>A guilda foi dissolvida: tirar das cópias e apagar.</summary>
        void GuildRemoved(string name);
        /// <summary>Guerra começou, mudou de placar ou acabou (<c>Active</c> false).</summary>
        void WarChanged(GuildWar w);
    }

    /// <summary>Guerra por abates entre duas guildas (ADR-0016, Decisão 13). Só em memória.</summary>
    public sealed class GuildWar
    {
        public string A = "", B = "";
        public int ScoreA, ScoreB;
        /// <summary>Fim, no tempo de jogo de quem conta a guerra (segundos somados pelo laço).</summary>
        public double EndsAt;
        public bool Active = true;
        public bool Involves(string g) => string.Equals(A, g, StringComparison.OrdinalIgnoreCase) || string.Equals(B, g, StringComparison.OrdinalIgnoreCase);
        public string Enemy(string g) => string.Equals(A, g, StringComparison.OrdinalIgnoreCase) ? B : A;
    }

    /// <summary>
    /// Regras de guilda e guerra por abates num lugar só (<c>guilds-and-war.md</c> §3.1–3.3, ADR-0016 Decisões 1, 4, 5, 8, 9, 13).
    /// Quem roda é o dono das guildas: o <c>Realm</c> com vários canais, ou o próprio <see cref="GameServer"/> sem Realm (testes e
    /// "Servidor deste PC"). Os heróis são conhecidos só pelo nome; quem chama faz antes as checagens que dependem do mapa e do
    /// herói (perto do Hadrik, nível, ouro, área segura, mute). Não é thread-safe: uma thread só (a do dono).
    /// <example><code>
    /// var guilds = new GuildService(presence, events, repo.LoadAllGuilds());
    /// string resposta = guilds.Invite("Ana", "Bia");   // "OK convite enviado para Bia" e @EV GINVITE para a Bia
    /// guilds.Tick(dt);                                  // fim das guerras e das declarações vencidas
    /// </code></example>
    /// </summary>
    public sealed class GuildService
    {
        public const float WarInviteSeconds = 120f;

        private readonly Dictionary<string, Guild> _guilds = new Dictionary<string, Guild>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _guildOfHero = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _invites = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);   // herói → guilda
        private readonly List<GuildWar> _wars = new List<GuildWar>();
        private readonly Dictionary<string, (string from, double expires)> _warInvites = new Dictionary<string, (string, double)>(StringComparer.OrdinalIgnoreCase);
        private readonly IGuildPresence _presence;
        private readonly IGuildEvents _events;
        private double _time;

        /// <summary>Duração de uma guerra aceita, em segundos de jogo (padrão 10 min).</summary>
        public float WarDuration = 600f;

        private readonly Time.IClock _clock;

        /// <param name="clock">Hora de entrada de cada membro (ADR-0013). Null = relógio do sistema.</param>
        public GuildService(IGuildPresence presence, IGuildEvents events, IEnumerable<Guild>? initial = null, Time.IClock? clock = null)
        {
            _presence = presence; _events = events; _clock = clock ?? new Time.SystemClock();
            if (initial != null)
                foreach (var g in initial)
                    if (g.Members.Count > 0) { _guilds[g.Name] = g; foreach (var m in g.Members.Keys) _guildOfHero[m] = g.Name; }
            FixAlliances();
        }

        public IReadOnlyDictionary<string, Guild> Guilds => _guilds;
        public IReadOnlyList<GuildWar> Wars => _wars;
        public double Time => _time;

        public Guild? GuildOf(string hero) => _guildOfHero.TryGetValue(hero, out var g) && _guilds.TryGetValue(g, out var guild) ? guild : null;
        public GuildWar? WarOf(string guild) => _wars.FirstOrDefault(w => w.Involves(guild));
        public bool HasInvite(string hero) => _invites.ContainsKey(hero);

        /// <summary>
        /// Limite de membros pela última linha de ranking do líder (ADR-0016, Decisão 9); sem linha, <see cref="Guild.MaxMembers"/>.
        /// Renascer baixa o limite mas não expulsa: só trava convite e entrada novos.
        /// </summary>
        public int MemberLimit(Guild g)
        {
            var e = _presence.RankingOf(g.Leader);
            return e == null ? Guild.MaxMembers : Guild.MemberLimit(e.Level, e.Class, e.Command);
        }

        // ------------------------------------------------------------ fundar (o ouro é de quem chama)

        /// <summary>Confere se dá para fundar (antes de cobrar o ouro). null = pode.</summary>
        public string? CanCreate(string hero, string name)
        {
            if (GuildOf(hero) != null) return "ERR você já está numa guilda";
            if (!Guild.ValidName(name)) return "ERR o nome da guilda deve ter 3-14 letras/números";
            if (_guilds.ContainsKey(name)) return "ERR já existe uma guilda com esse nome";
            return null;
        }

        /// <summary>Funda a guilda (o ouro já foi cobrado por quem chama). Devolve a resposta; ERR = nada mudou (devolver o ouro).</summary>
        public string Create(string hero, string name, DateTime createdUtc)
        {
            var err = CanCreate(hero, name);
            if (err != null) return err;
            var g = new Guild { Name = name, Created = createdUtc };
            g.AddMember(hero, GuildRank.Leader, createdUtc);
            _guilds[g.Name] = g;
            _guildOfHero[hero] = g.Name;
            _invites.Remove(hero);
            _events.GuildChanged(g);
            SendGuild(g);
            _events.Notice($"A guilda {g.Name} foi fundada por {hero}!");
            return $"OK guilda {g.Name} criada";
        }

        // ------------------------------------------------------------ comandos sem ouro

        /// <summary>
        /// Um subcomando de <c>GUILD</c> que não mexe em ouro: INVITE, ACCEPT, DECLINE, LEAVE, KICK, PROMOTE, DEMOTE, DISBAND, INFO, WAR,
        /// WARACCEPT, WARDECLINE, WARINFO. <paramref name="arg"/> é o nome (herói ou guilda) quando o subcomando pede.
        /// </summary>
        public string Command(string hero, string op, string? arg)
        {
            var g = GuildOf(hero);
            if (LockedOp(op, g, arg)) return SiegeLockedText;
            switch (op.ToUpperInvariant())
            {
                case "INVITE": return Invite(hero, g, arg);
                case "ACCEPT": return Accept(hero, g);
                case "DECLINE": _invites.Remove(hero); return "OK";
                case "LEAVE": return Leave(hero, g);
                case "KICK": return Kick(hero, g, arg);
                case "PROMOTE": return SetRank(hero, g, arg, GuildRank.Officer);
                case "DEMOTE": return SetRank(hero, g, arg, GuildRank.Member);
                case "DISBAND":
                    if (g == null) return "ERR você não está numa guilda";
                    if (g.RankOf(hero) != GuildRank.Leader) return "ERR só o líder dissolve a guilda";
                    if (g.VaultTotal > 0) return VaultNotEmpty;
                    GuildSys(g, $"A guilda {g.Name} foi dissolvida.");
                    Disband(g);
                    return "OK guilda dissolvida";
                case "ALLYINVITE": return AllyInvite(hero, g, arg);
                case "ALLYACCEPT": return AllyAccept(hero, g);
                case "ALLYDECLINE":
                    if (g == null || g.RankOf(hero) != GuildRank.Leader) return "ERR só o líder responde à aliança";
                    return _allyInvites.Remove(g.Name) ? "OK convite de aliança recusado" : "ERR nenhum convite de aliança";
                case "ALLYLEAVE": return AllyLeave(hero, g);
                case "ALLYKICK": return AllyKick(hero, g, arg);
                case "VAULT":
                    if (g == null) return "ERR você não está numa guilda";
                    return $"OK cofre da guilda {g.Name}: {g.VaultGold:N0} de ouro";
                case "INFO":
                    if (g == null) { NoGuild(hero); return "OK sem guilda"; }
                    SendGuild(g, onlyTo: hero);
                    return $"OK {g.Name}: {g.Members.Count} membros, líder {g.Leader}";
                case "WAR": return DeclareWar(hero, g, arg);
                case "WARACCEPT": return AcceptWar(hero, g);
                case "WARDECLINE":
                    if (g == null) return "ERR você não está numa guilda";
                    if (!_warInvites.Remove(g.Name)) return "ERR nenhuma declaração";
                    return "OK guerra recusada";
                case "WARINFO":
                {
                    if (g == null) return "ERR você não está numa guilda";
                    var w = WarOf(g.Name);
                    if (w == null) return $"OK sem guerra — histórico: {g.Wins} vitórias, {g.Losses} derrotas, {g.Draws} empates";
                    SendWar(w, onlyTo: hero);
                    return $"OK {w.A} {w.ScoreA} x {w.ScoreB} {w.B} — faltam {Math.Max(0, w.EndsAt - _time):0} s";
                }
                default: return "ERR subcomando desconhecido";
            }
        }

        private string Invite(string hero, Guild? g, string? target)
        {
            if (g == null) return "ERR você não está numa guilda";
            if (g.RankOf(hero) < GuildRank.Officer) return "ERR só líder e oficiais convidam";
            int limit = MemberLimit(g);
            if (g.Members.Count >= limit) return $"ERR a guilda está cheia ({limit})";
            if (string.IsNullOrEmpty(target) || _presence.ChannelOf(target!) == 0) return "ERR jogador não encontrado";
            if (GuildOf(target!) != null) return "ERR o jogador já está numa guilda";
            _invites[target!] = g.Name;
            _events.ToHero(target!, $"@EV GINVITE;{g.Name};{hero}");
            return $"OK convite enviado para {target}";
        }

        private string Accept(string hero, Guild? g)
        {
            if (g != null) return "ERR você já está numa guilda";
            if (!_invites.TryGetValue(hero, out var gname) || !_guilds.TryGetValue(gname, out var ig)) return "ERR nenhum convite";
            _invites.Remove(hero);
            int limit = MemberLimit(ig);   // confere de novo: o líder pode ter renascido depois do convite (Decisão 8)
            if (ig.Members.Count >= limit) return $"ERR a guilda está cheia ({limit})";
            ig.AddMember(hero, GuildRank.Member, _clock.UtcNow.UtcDateTime);
            _guildOfHero[hero] = ig.Name;
            _events.GuildChanged(ig);
            GuildSys(ig, $"{hero} entrou na guilda.");
            SendGuild(ig);
            return $"OK você entrou na guilda {ig.Name}";
        }

        private string Leave(string hero, Guild? g)
        {
            if (g == null) return "ERR você não está numa guilda";
            bool leader = g.RankOf(hero) == GuildRank.Leader;
            if (g.Members.Count == 1 && g.VaultTotal > 0) return VaultNotEmpty;   // o último membro dissolveria a guilda
            g.RemoveMember(hero);
            _guildOfHero.Remove(hero);
            if (g.Members.Count == 0) { Disband(g); NoGuild(hero); return "OK você saiu e a guilda foi dissolvida"; }
            if (leader)
            {   // herdeiro: o oficial mais antigo; sem oficial, o membro mais antigo (ADR-0016, Decisão 10)
                var heir = g.Heir() ?? g.MemberOrder[0];
                g.Members[heir] = GuildRank.Leader;
                GuildSys(g, $"{heir} agora lidera a guilda.");
            }
            _events.GuildChanged(g);
            GuildSys(g, $"{hero} saiu da guilda.");
            SendGuild(g);
            NoGuild(hero);
            return "OK você saiu da guilda";
        }

        private string Kick(string hero, Guild? g, string? target)
        {
            if (g == null) return "ERR você não está numa guilda";
            var name = target != null ? g.Members.Keys.FirstOrDefault(k => string.Equals(k, target, StringComparison.OrdinalIgnoreCase)) : null;
            if (name == null) return "ERR não é membro";
            var mine = g.RankOf(hero); var theirs = g.RankOf(name);
            if (string.Equals(name, hero, StringComparison.OrdinalIgnoreCase)) return "ERR use LEAVE para sair";
            if (mine < GuildRank.Officer || theirs >= mine) return "ERR você não pode expulsar este membro";
            g.RemoveMember(name);
            _guildOfHero.Remove(name);
            _events.GuildChanged(g);
            GuildSys(g, $"{name} foi expulso da guilda.");
            SendGuild(g);
            if (_presence.ChannelOf(name) != 0)
            {
                NoGuild(name);
                _events.ToHero(name, "@EV SYS;" + Clean($"Você foi expulso da guilda {g.Name}."));
            }
            return "OK";
        }

        private string SetRank(string hero, Guild? g, string? target, GuildRank rank)
        {
            if (g == null) return "ERR você não está numa guilda";
            if (g.RankOf(hero) != GuildRank.Leader) return "ERR só o líder muda cargos";
            var name = target != null ? g.Members.Keys.FirstOrDefault(k => string.Equals(k, target, StringComparison.OrdinalIgnoreCase)) : null;
            if (name == null || string.Equals(name, hero, StringComparison.OrdinalIgnoreCase)) return "ERR membro inválido";
            g.Members[name] = rank;
            _events.GuildChanged(g);
            GuildSys(g, $"{name} agora é {Guild.RankName(rank)}.");
            SendGuild(g);
            return "OK";
        }

        private void Disband(Guild g)
        {
            if (g.Alliance != null) { if (g.IsPrincipal) BreakAlliance(g, $"A aliança de {g.Name} foi desfeita.", skip: g); else LeaveAlliance(g, $"A guilda {g.Name} saiu da aliança.", dissolving: true); }
            _allyInvites.Remove(g.Name);
            foreach (var k in _allyInvites.Where(kv => string.Equals(kv.Value, g.Name, StringComparison.OrdinalIgnoreCase)).Select(kv => kv.Key).ToList()) _allyInvites.Remove(k);
            var members = g.Members.Keys.ToList();
            g.Members.Clear();
            _guilds.Remove(g.Name);
            foreach (var m in members) { _guildOfHero.Remove(m); if (_presence.ChannelOf(m) != 0) NoGuild(m); }
            foreach (var k in _invites.Where(kv => string.Equals(kv.Value, g.Name, StringComparison.OrdinalIgnoreCase)).Select(kv => kv.Key).ToList()) _invites.Remove(k);
            _events.GuildRemoved(g.Name);
        }

        /// <summary>O herói saiu do jogo (não vale para troca de canal): o convite dele some (ADR-0016, Decisão 8).</summary>
        public void HeroLeftGame(string hero)
        {
            _invites.Remove(hero);
            var g = GuildOf(hero);   // o convite de aliança some quando o líder convidado sai (Decisão 8)
            if (g != null && g.RankOf(hero) == GuildRank.Leader) _allyInvites.Remove(g.Name);
        }

        /// <summary>O herói foi apagado: sai da guilda e do convite. O líder não pode ser apagado (quem chama confere antes).</summary>
        public void HeroDeleted(string hero)
        {
            _invites.Remove(hero);
            var g = GuildOf(hero);
            if (g == null) return;
            g.RemoveMember(hero);
            _guildOfHero.Remove(hero);
            if (g.Members.Count == 0) Disband(g);
            else { _events.GuildChanged(g); SendGuild(g); }
        }

        // ------------------------------------------------------------ cofre (ADR-0016, Decisão 6)

        /// <summary>Resposta de quem tenta dissolver com ouro no cofre (decidido por Alex Lima em 2026-11-29).</summary>
        public const string VaultNotEmpty = "ERR Saque o cofre antes de dissolver a guilda.";

        private readonly Dictionary<string, (string Guild, long Gold)> _reservations = new Dictionary<string, (string, long)>(StringComparer.Ordinal);

        /// <summary>Saques reservados ainda abertos (testes e status).</summary>
        public int OpenReservations => _reservations.Count;

        /// <summary>
        /// Depósito: o ouro já saiu do herói (quem chama tirou). Soma no cofre e devolve a guilda para gravar junto com o herói;
        /// ERR = nada mudou (quem chama devolve o ouro).
        /// </summary>
        /// <summary>Resposta das travas da semana do cerco (castle-siege.md §3.1).</summary>
        public const string SiegeLockedText = "ERR bloqueado na semana do cerco";

        /// <summary>
        /// Travas da semana do cerco (ADR-0016 Decisão 12): true = a guilda está travada agora (de quinta 12:00 a sábado 21:10, se for
        /// a dona, aliada dela ou de uma aliança atacante). Quem é dono das guildas liga (Realm, ou o canal sem Realm).
        /// </summary>
        public Func<string, bool>? SiegeLocked;

        private bool Locked(string? guild) => guild != null && SiegeLocked != null && SiegeLocked(guild);

        /// <summary>Sair, expulsar, dissolver e mudar de aliança ficam travados; convidar membro novo continua livre.</summary>
        private bool LockedOp(string op, Guild? g, string? arg)
        {
            switch (op.ToUpperInvariant())
            {
                case "LEAVE": case "KICK": case "DISBAND": case "ALLYLEAVE": case "ALLYKICK":
                    return Locked(g?.Name);
                case "ALLYINVITE":   // entrar na aliança: nenhuma das duas pode estar travada
                    return Locked(g?.Name) || Locked(arg);
                case "ALLYACCEPT":
                    return Locked(g?.Name) || (g != null && _allyInvites.TryGetValue(g.Name, out var principal) && Locked(principal));
                default:
                    return false;
            }
        }

        /// <summary>Guilda mudou por fora dos comandos daqui (inscrição no cerco): grava e manda a cópia.</summary>
        public void Changed(Guild g) => _events.GuildChanged(g);

        public string Deposit(string hero, long gold, out Guild? guild)
        {
            guild = GuildOf(hero);
            if (guild == null) return "ERR você não está numa guilda";
            if (gold <= 0) return "ERR valor inválido";
            if (guild.VaultGold > long.MaxValue / 2 - gold) return "ERR o cofre está cheio";
            guild.VaultGold += gold;
            GuildSys(guild, $"{hero} depositou {gold:N0} de ouro no cofre.");
            return $"OK depositou {gold:N0} de ouro no cofre da guilda {guild.Name} (saldo {guild.VaultGold:N0})";
        }

        /// <summary>
        /// Saque, passo 1: só o líder, até <see cref="Guild.MaxWithdraw"/> e até o saldo. Tira do saldo e guarda a reserva por
        /// <paramref name="opKey"/> (o arquivo continua contando o ouro até o <see cref="CommitWithdraw"/>). null = reservado.
        /// </summary>
        public string? ReserveWithdraw(string opKey, string hero, long gold)
        {
            var g = GuildOf(hero);
            if (g == null) return "ERR você não está numa guilda";
            if (g.RankOf(hero) != GuildRank.Leader) return "ERR só o líder saca do cofre";
            if (gold <= 0) return "ERR valor inválido";
            if (gold > Guild.MaxWithdraw) return $"ERR o saque máximo é {Guild.MaxWithdraw:N0} de ouro por vez";
            if (gold > g.VaultGold) return $"ERR o cofre tem só {g.VaultGold:N0} de ouro";
            if (_reservations.ContainsKey(opKey)) return "ERR operação repetida";
            g.VaultGold -= gold;
            g.VaultReserved += gold;
            _reservations[opKey] = (g.Name, gold);
            return null;
        }

        /// <summary>Saque, passo 2: o ouro entrou no herói. A reserva vira saída de verdade; devolve a guilda para gravar com o herói.</summary>
        public Guild? CommitWithdraw(string opKey, string hero)
        {
            if (!_reservations.TryGetValue(opKey, out var r)) return null;
            _reservations.Remove(opKey);
            if (!_guilds.TryGetValue(r.Guild, out var g)) return null;   // não acontece: guilda com reserva não se dissolve
            g.VaultReserved -= r.Gold;
            GuildSys(g, $"{hero} sacou {r.Gold:N0} de ouro do cofre.");
            return g;
        }

        /// <summary>Saque desistido (o herói não pôde receber, ou o canal caiu antes de confirmar): o ouro volta ao saldo.</summary>
        public Guild? CancelWithdraw(string opKey)
        {
            if (!_reservations.TryGetValue(opKey, out var r)) return null;
            _reservations.Remove(opKey);
            if (!_guilds.TryGetValue(r.Guild, out var g)) return null;
            g.VaultReserved -= r.Gold;
            g.VaultGold += r.Gold;
            return g;
        }

        // ------------------------------------------------------------ chat

        /// <summary><c>/g</c>: a mensagem (já limpa e com o mute conferido por quem chama) vai a todos os membros no jogo, em qualquer canal.</summary>
        public string Chat(string hero, string text)
        {
            var g = GuildOf(hero);
            if (g == null) return "ERR você não está numa guilda";
            text = Clean(text);
            if (text.Length == 0) return "ERR mensagem vazia";
            if (text.Length > 120) text = text.Substring(0, 120);
            foreach (var n in g.Members.Keys) if (_presence.ChannelOf(n) != 0) _events.ToHero(n, $"@EV CHAT;guild;{hero};{text}");
            return "OK";
        }

        private void GuildSys(Guild g, string text)
        {
            foreach (var n in g.Members.Keys) if (_presence.ChannelOf(n) != 0) _events.ToHero(n, "@EV CHAT;guild;Guilda;" + Clean(text));
        }

        /// <summary>
        /// <c>@GUILD nome|meuCargo|membro;cargo;online;canal|…</c> para os membros no jogo (cada um com o seu cargo). O campo canal
        /// (0 = fora) é novo (ADR-0016, Decisão 18): o cliente antigo lê só os três primeiros.
        /// </summary>
        public void SendGuild(Guild g, string? onlyTo = null)
        {
            var members = g.Members.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase)
                .Select(kv => (kv.Key, kv.Value, Channel: _presence.ChannelOf(kv.Key))).ToList();
            foreach (var (n, _, ch) in members)
            {
                if (ch == 0) continue;
                if (onlyTo != null && !string.Equals(onlyTo, n, StringComparison.OrdinalIgnoreCase)) continue;
                var sb = new StringBuilder("@GUILD ").Append(g.Name).Append(ListSep).Append((int)g.RankOf(n));
                foreach (var (mn, mr, mch) in members)
                    sb.Append(ListSep).Append(mn).Append(Sep).Append((int)mr).Append(Sep).Append(mch != 0 ? 1 : 0).Append(Sep).Append(mch);
                _events.ToHero(n, sb.ToString());
                _events.ToHero(n, AllyLine(g));
            }
        }

        /// <summary><c>@GUILD NONE</c> e <c>@ALLY NONE</c> para quem ficou sem guilda.</summary>
        private void NoGuild(string hero)
        {
            _events.ToHero(hero, "@GUILD NONE");
            _events.ToHero(hero, "@ALLY NONE");
        }

        // ------------------------------------------------------------ aliança (ADR-0016, Decisão 11; GDD §3.6)

        private readonly Dictionary<string, string> _allyInvites = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);   // convidada → principal

        /// <summary>As guildas da aliança da guilda, a principal primeiro (vazio = sem aliança).</summary>
        public IReadOnlyList<Guild> AllianceOf(Guild g)
        {
            if (g.Alliance == null || !_guilds.TryGetValue(g.Alliance, out var p)) return Array.Empty<Guild>();
            return p.Allies.Select(n => _guilds.TryGetValue(n, out var a) ? a : null).Where(a => a != null).Select(a => a!).ToList();
        }

        public bool HasAllyInvite(string guild) => _allyInvites.ContainsKey(guild);

        private bool Allied(Guild a, Guild b) => a.Alliance != null && string.Equals(a.Alliance, b.Alliance, StringComparison.OrdinalIgnoreCase);

        /// <summary><c>@ALLY principal|g1,g2,g3</c> ou <c>@ALLY NONE</c> (ADR-0016, Decisão 18).</summary>
        private string AllyLine(Guild g)
        {
            var list = AllianceOf(g);
            return list.Count == 0 ? "@ALLY NONE" : "@ALLY " + list[0].Name + ListSep + string.Join(",", list.Select(a => a.Name));
        }

        /// <summary>Guerra ativa ou declaração pendente entre as duas.</summary>
        private bool WarOrDeclaration(Guild a, Guild b)
        {
            foreach (var w in _wars) if (w.Involves(a.Name) && w.Involves(b.Name)) return true;
            return (_warInvites.TryGetValue(a.Name, out var x) && string.Equals(x.from, b.Name, StringComparison.OrdinalIgnoreCase))
                || (_warInvites.TryGetValue(b.Name, out var y) && string.Equals(y.from, a.Name, StringComparison.OrdinalIgnoreCase));
        }

        private string AllyInvite(string hero, Guild? g, string? targetName)
        {
            if (g == null) return "ERR você não está numa guilda";
            if (g.RankOf(hero) != GuildRank.Leader) return "ERR só o líder convida para a aliança";
            if (g.Alliance != null && !g.IsPrincipal) return "ERR só a guilda principal da aliança convida";
            if (targetName == null || !_guilds.TryGetValue(targetName, out var target)) return "ERR guilda não encontrada";
            if (string.Equals(target.Name, g.Name, StringComparison.OrdinalIgnoreCase)) return "ERR escolha outra guilda";
            if (target.Alliance != null) return "ERR essa guilda já está numa aliança";
            if (g.IsPrincipal && g.Allies.Count >= Guild.MaxAllies) return $"ERR a aliança já tem {Guild.MaxAllies} guildas";
            if (WarOrDeclaration(g, target)) return "ERR saiam da guerra antes de se aliar";
            if (_presence.ChannelOf(target.Leader) == 0) return $"ERR o líder da guilda {target.Name} não está no jogo";
            _allyInvites[target.Name] = g.Name;
            _events.ToHero(target.Leader, $"@EV ALLYINVITE;{g.Name};{hero}");
            return $"OK convite de aliança enviado para {target.Name}";
        }

        private string AllyAccept(string hero, Guild? g)
        {
            if (g == null) return "ERR você não está numa guilda";
            if (g.RankOf(hero) != GuildRank.Leader) return "ERR só o líder responde à aliança";
            if (!_allyInvites.TryGetValue(g.Name, out var pname) || !_guilds.TryGetValue(pname, out var p)) return "ERR nenhum convite de aliança";
            _allyInvites.Remove(g.Name);
            // confere de novo (ADR-0016, Decisão 11)
            if (g.Alliance != null) return "ERR sua guilda já está numa aliança";
            if (p.Alliance != null && !p.IsPrincipal) return "ERR a guilda que convidou entrou em outra aliança";
            if (p.IsPrincipal && p.Allies.Count >= Guild.MaxAllies) return $"ERR a aliança já tem {Guild.MaxAllies} guildas";
            var members = p.IsPrincipal ? AllianceOf(p) : new[] { p };
            foreach (var a in members) if (WarOrDeclaration(a, g)) return "ERR saiam da guerra antes de se aliar";
            if (!p.IsPrincipal) { p.Alliance = p.Name; p.Allies.Clear(); p.Allies.Add(p.Name); }
            p.Allies.Add(g.Name);
            g.Alliance = p.Name;
            AllianceChanged(p, $"A guilda {g.Name} entrou na aliança de {p.Name}.");
            return $"OK sua guilda entrou na aliança de {p.Name}";
        }

        private string AllyLeave(string hero, Guild? g)
        {
            if (g == null) return "ERR você não está numa guilda";
            if (g.RankOf(hero) != GuildRank.Leader) return "ERR só o líder tira a guilda da aliança";
            if (g.Alliance == null) return "ERR sua guilda não está numa aliança";
            if (g.IsPrincipal) { BreakAlliance(g, $"A aliança de {g.Name} foi desfeita."); return "OK aliança desfeita"; }
            LeaveAlliance(g, $"A guilda {g.Name} saiu da aliança.");
            return "OK sua guilda saiu da aliança";
        }

        private string AllyKick(string hero, Guild? g, string? targetName)
        {
            if (g == null) return "ERR você não está numa guilda";
            if (g.RankOf(hero) != GuildRank.Leader || !g.IsPrincipal) return "ERR só o líder da guilda principal expulsa da aliança";
            var name = targetName == null ? null : g.Allies.FirstOrDefault(a => string.Equals(a, targetName, StringComparison.OrdinalIgnoreCase));
            if (name == null || string.Equals(name, g.Name, StringComparison.OrdinalIgnoreCase) || !_guilds.TryGetValue(name, out var target))
                return "ERR essa guilda não é aliada";
            LeaveAlliance(target, $"A guilda {target.Name} foi expulsa da aliança.");
            return "OK";
        }

        /// <summary>Uma aliada (não a principal) sai; se só a principal sobra, a aliança acaba.</summary>
        private void LeaveAlliance(Guild g, string text, bool dissolving = false)
        {
            if (g.Alliance == null || !_guilds.TryGetValue(g.Alliance, out var p)) { g.Alliance = null; return; }
            GuildSysAll(p, text);
            p.Allies.RemoveAll(a => string.Equals(a, g.Name, StringComparison.OrdinalIgnoreCase));
            g.Alliance = null;
            if (!dissolving) { _events.GuildChanged(g); SendGuild(g); }
            if (p.Allies.Count <= 1) { BreakAlliance(p, null); return; }
            AllianceChanged(p, null);
        }

        /// <summary>Desfaz a aliança inteira (a principal saiu ou foi dissolvida).</summary>
        private void BreakAlliance(Guild p, string? text, Guild? skip = null)
        {
            var all = AllianceOf(p).ToList();
            if (text != null) foreach (var a in all) GuildSys(a, text);
            p.Allies.Clear();
            foreach (var a in all) { a.Alliance = null; a.Allies.Clear(); }
            if (!all.Contains(p)) { p.Alliance = null; all.Add(p); }
            foreach (var a in all) if (a != skip && _guilds.ContainsKey(a.Name)) { _events.GuildChanged(a); SendGuild(a); }
        }

        /// <summary>A lista mudou para todas: grava e manda a cópia e o @ALLY de cada guilda da aliança.</summary>
        private void AllianceChanged(Guild p, string? text)
        {
            var all = AllianceOf(p);
            if (text != null) foreach (var a in all) GuildSys(a, text);
            foreach (var a in all) { _events.GuildChanged(a); SendGuild(a); }
        }

        private void GuildSysAll(Guild p, string text) { foreach (var a in AllianceOf(p)) GuildSys(a, text); }

        /// <summary><c>/a</c> (ASAY): a mensagem vai a todos os membros das guildas aliadas no jogo, em qualquer canal.</summary>
        public string AllianceChat(string hero, string text)
        {
            var g = GuildOf(hero);
            if (g == null) return "ERR você não está numa guilda";
            var all = AllianceOf(g);
            if (all.Count == 0) return "ERR sua guilda não está numa aliança";
            text = Clean(text);
            if (text.Length == 0) return "ERR mensagem vazia";
            if (text.Length > 120) text = text.Substring(0, 120);
            foreach (var a in all) foreach (var n in a.Members.Keys) if (_presence.ChannelOf(n) != 0) _events.ToHero(n, $"@EV CHAT;alliance;{hero};{text}");
            return "OK";
        }

        /// <summary>Ao carregar: aliança que aponta para principal que não existe (ou não a lista) é desfeita.</summary>
        private void FixAlliances()
        {
            foreach (var g in _guilds.Values)
            {
                if (g.IsPrincipal) g.Allies.RemoveAll(a => !_guilds.TryGetValue(a, out var x) || !string.Equals(x.Alliance, g.Name, StringComparison.OrdinalIgnoreCase));
                if (g.Alliance == null) continue;
                if (!_guilds.TryGetValue(g.Alliance, out var p) || !p.Allies.Contains(g.Name, StringComparer.OrdinalIgnoreCase)) { g.Alliance = null; g.Allies.Clear(); }
            }
            foreach (var g in _guilds.Values) if (g.IsPrincipal && g.Allies.Count <= 1) { g.Alliance = null; g.Allies.Clear(); }
        }

        /// <summary>Herói entrou no jogo (ou mudou de canal): manda o @GUILD dele e o placar da guerra, e avisa os outros membros.</summary>
        public void HeroEntered(string hero)
        {
            var g = GuildOf(hero);
            if (g == null) return;
            SendGuild(g);
            var w = WarOf(g.Name);
            if (w != null) SendWar(w, onlyTo: hero);
        }

        // ------------------------------------------------------------ guerra

        private string DeclareWar(string hero, Guild? g, string? targetName)
        {
            if (g == null) return "ERR você não está numa guilda";
            if (g.RankOf(hero) != GuildRank.Leader) return "ERR só o líder declara guerra";
            if (targetName == null || !_guilds.TryGetValue(targetName, out var target)) return "ERR guilda não encontrada";
            if (string.Equals(target.Name, g.Name, StringComparison.OrdinalIgnoreCase)) return "ERR escolha outra guilda";
            if (Allied(g, target)) return "ERR não dá para declarar guerra a uma guilda aliada";
            if (WarOf(g.Name) != null || WarOf(target.Name) != null) return "ERR uma das guildas já está em guerra";
            _warInvites[target.Name] = (g.Name, _time + WarInviteSeconds);
            GuildSys(target, $"A guilda {g.Name} declarou guerra! O líder aceita com GUILD WARACCEPT (2 min).");
            foreach (var n in target.Members.Keys) if (_presence.ChannelOf(n) != 0) _events.ToHero(n, $"@EV WARINVITE;{g.Name}");
            GuildSys(g, $"Declaração de guerra enviada para {target.Name}.");
            return $"OK guerra declarada a {target.Name}; esperando aceitar";
        }

        private string AcceptWar(string hero, Guild? g)
        {
            if (g == null) return "ERR você não está numa guilda";
            if (g.RankOf(hero) != GuildRank.Leader) return "ERR só o líder aceita a guerra";
            if (!_warInvites.TryGetValue(g.Name, out var inv) || inv.expires < _time || !_guilds.TryGetValue(inv.from, out var attacker))
                return "ERR nenhuma declaração de guerra válida";
            _warInvites.Remove(g.Name);
            if (WarOf(g.Name) != null || WarOf(attacker.Name) != null) return "ERR uma das guildas já está em guerra";
            if (Allied(g, attacker)) return "ERR não dá para guerrear com uma guilda aliada";
            var w = new GuildWar { A = attacker.Name, B = g.Name, EndsAt = _time + WarDuration };
            _wars.Add(w);
            _events.WarChanged(w);
            _events.Notice($"Guerra de guildas: {w.A} x {w.B} por {(WarDuration >= 60 ? $"{WarDuration / 60:0} minutos" : $"{WarDuration:0} segundos")}! Abates fora da vila valem pontos.");
            SendWar(w);
            return "OK guerra iniciada";
        }

        /// <summary>
        /// Abate entre heróis (quem chama já conferiu que foi fora da área segura e que o canal conta guerra). Soma o ponto se as
        /// guildas dos dois estão em guerra entre si agora. true = contou (sem infâmia).
        /// </summary>
        public bool WarKill(string killer, string victim)
        {
            var gk = GuildOf(killer); var gv = GuildOf(victim);
            if (gk == null || gv == null || string.Equals(gk.Name, gv.Name, StringComparison.OrdinalIgnoreCase)) return false;
            var w = WarOf(gk.Name);
            if (w == null || !w.Involves(gv.Name)) return false;
            if (string.Equals(gk.Name, w.A, StringComparison.OrdinalIgnoreCase)) w.ScoreA++; else w.ScoreB++;
            _events.WarChanged(w);
            SendWar(w);
            foreach (var gn in new[] { w.A, w.B })
                if (_guilds.TryGetValue(gn, out var gg)) GuildSys(gg, $"{killer} abateu {victim}! Placar: {w.A} {w.ScoreA} x {w.ScoreB} {w.B}");
            return true;
        }

        /// <summary>Passa o tempo de jogo: termina as guerras vencidas (grava vitória, derrota ou empate) e as declarações velhas.</summary>
        public void Tick(double dt)
        {
            _time += dt;
            if (_wars.Count > 0)
                foreach (var w in _wars.ToList())
                {
                    if (_time < w.EndsAt && _guilds.ContainsKey(w.A) && _guilds.ContainsKey(w.B)) continue;
                    _wars.Remove(w);
                    w.Active = false;
                    _guilds.TryGetValue(w.A, out var a); _guilds.TryGetValue(w.B, out var b);
                    string result;
                    if (a == null || b == null) result = $"A guerra {w.A} x {w.B} terminou sem vencedor (guilda dissolvida).";
                    else if (w.ScoreA == w.ScoreB) { a.Draws++; b.Draws++; result = $"Guerra {w.A} x {w.B} terminou empatada em {w.ScoreA} x {w.ScoreB}."; }
                    else
                    {
                        var (win, lose) = w.ScoreA > w.ScoreB ? (a, b) : (b, a);
                        win.Wins++; lose.Losses++;
                        result = $"A guilda {win.Name} venceu a guerra contra {lose.Name} ({Math.Max(w.ScoreA, w.ScoreB)} x {Math.Min(w.ScoreA, w.ScoreB)})!";
                    }
                    if (a != null) _events.GuildChanged(a);
                    if (b != null) _events.GuildChanged(b);
                    _events.WarChanged(w);
                    _events.Notice(result);
                    foreach (var g in new[] { a, b })
                        if (g != null) foreach (var n in g.Members.Keys) if (_presence.ChannelOf(n) != 0) _events.ToHero(n, "@EV WAREND");
                }
            if (_warInvites.Count > 0)
                foreach (var k in _warInvites.Where(kv => kv.Value.expires < _time).Select(kv => kv.Key).ToList()) _warInvites.Remove(k);
        }

        /// <summary><c>@EV WAR;A;B;pontosA;pontosB;segundosRestantes</c> para os membros das duas guildas no jogo.</summary>
        private void SendWar(GuildWar w, string? onlyTo = null)
        {
            var msg = WarLine(w, _time);
            if (onlyTo != null) { _events.ToHero(onlyTo, msg); return; }
            foreach (var gname in new[] { w.A, w.B })
                if (_guilds.TryGetValue(gname, out var g))
                    foreach (var n in g.Members.Keys) if (_presence.ChannelOf(n) != 0) _events.ToHero(n, msg);
        }

        public static string WarLine(GuildWar w, double now) => $"@EV WAR;{w.A};{w.B};{w.ScoreA};{w.ScoreB};{Math.Max(0, w.EndsAt - now):0}";
    }
}
