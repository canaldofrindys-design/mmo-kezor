#nullable enable
using System;
using System.Collections.Generic;
using Kezor.Core.Time;

namespace Kezor.Core.Server.Realm
{
    /// <summary>
    /// O Realm como dono do castelo e do relógio do cerco (ADR-0015 Decisões 4, 9 e 11; ADR-0013 Decisão 4). Guarda o
    /// <see cref="CastleState"/> em <c>realm:cerco</c> e acompanha a fase com <c>PhaseAt(max(último, agora))</c>: o relógio que volta
    /// não desfaz uma fase. As mudanças vão a todos os World como <see cref="SiegePhaseChanged"/> e <see cref="CastleUpdate"/>.
    /// Story: production/epics/cerco-ao-castelo/story-001-estado-do-castelo-e-fases.md
    /// </summary>
    public sealed partial class Realm
    {
        private SiegeCalendar? _siegeCal;
        private IRealmStateRepository? _realmState;
        private CastleState _castle = new CastleState();
        private SiegePhase _siegePhase;
        private DateTimeOffset _siegeSeen;
        private string _announcedWeek = "";
        private List<SiegeAttacker> _attackers = new List<SiegeAttacker>();
        private HashSet<string> _locked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private SiegeLists _lists = new SiegeLists();

        /// <summary>Listas de 25 da semana (cerco story 003).</summary>
        public SiegeLists SiegeLists => _lists;

        /// <summary>Quem entra às 21:00 por um lado: a lista marcada, ou os 25 de maior nível online da aliança.</summary>
        public List<string> SiegeRoster(string side)
        {
            if (_guildSvc == null) return new List<string>();
            var online = new List<(string, int)>();
            foreach (var h in _heroes.Keys) online.Add((h, _ranking.Get(h)?.Level ?? 0));
            return _lists.Roster(side, _guildSvc, online);
        }

        /// <summary>Guilda travada agora (semana do cerco anunciada e entre quinta 12:00 e sábado 21:10).</summary>
        public bool IsSiegeLocked(string guild) =>
            _siegeCal != null && _announcedWeek == SiegeWeek && _siegeCal.LocksActive(_siegeSeen) && _locked.Contains(guild);

        /// <summary>Atacantes anunciados da semana (vazio antes de quinta 12:00).</summary>
        public IReadOnlyList<SiegeAttacker> SiegeAttackers => _attackers;

        /// <summary>Semana do cerco pelo relógio do Realm ("2026-W49").</summary>
        public string SiegeWeek => _siegeCal?.WeekKey(_siegeSeen) ?? "";

        /// <summary>Estado do castelo (testes e status; só a thread do Realm muda).</summary>
        public CastleState Castle => _castle;

        /// <summary>Fase atual do cerco pelo relógio do Realm.</summary>
        public SiegePhase SiegePhase => _siegePhase;

        /// <summary>
        /// Um World ligou (<c>GameServer.AttachRealm</c>, na montagem): o primeiro traz o calendário e o repositório, e o Realm carrega
        /// o castelo. Cada World recebe a fase e o castelo antes de abrir a porta.
        /// </summary>
        public void AttachSiege(IWorld world, SiegeCalendar calendar, IRealmStateRepository? repo)
        {
            if (_siegeCal == null)
            {
                _siegeCal = calendar;
                if (_guildSvc != null) _guildSvc.SiegeLocked = IsSiegeLocked;   // travas da semana (guildas story 006)
                _realmState = repo;
                if (repo == null) Console.Error.WriteLine("[Kezor] cerco: sem banco para o castelo, o estado fica em memória (some no reinício)");
                else
                {
                    try { var json = repo.LoadRealmState(CastleState.Key); if (json != null && MiniJson.Read(json) is System.Collections.Generic.IDictionary<string, object?> o) _castle = CastleState.FromJson(o); }
                    catch (Exception e) { Console.Error.WriteLine("[Kezor] cerco: " + e.Message); }
                }
                _siegeSeen = _clock.UtcNow;
                _siegePhase = calendar.PhaseAt(_siegeSeen);
                LoadWeek();
                CancelInterruptedBattle();
                FixCastleOwner();
                TryAnnounce();   // ligou depois de quinta 12:00 sem o anúncio gravado: anuncia agora (ADR-0013)
                FlushGuild();
            }
            world.Deliver(PhaseMessage());
            world.Deliver(CastleUpdate.Of(_castle));
            world.Deliver(new SiegeAttackersUpdate(_announcedWeek, _attackers.ToArray(), new List<string>(_locked).ToArray()));
        }

        private void LoadWeek()
        {
            if (_realmState == null) return;
            var week = SiegeWeek;
            try
            {
                var json = _realmState.LoadRealmState(SiegeRegistry.WeekStateKey(week));
                if (json != null && MiniJson.Read(json) is IDictionary<string, object?> o && o.B("announced"))
                {
                    _announcedWeek = week;
                    _attackers = SiegeRegistry.AttackersFromJson(o);
                    _locked = new HashSet<string>(SiegeRegistry.LockedFromJson(o), StringComparer.OrdinalIgnoreCase);
                    _lists = SiegeLists.FromJson(o.TryGetValue("lists", out var l) ? l as IDictionary<string, object?> : null);
                    _battleState = o.TryGetValue("battle", out var b) && b is string bs ? bs : "";
                }
            }
            catch (Exception e) { Console.Error.WriteLine("[Kezor] cerco: semana " + week + ": " + e.Message); }
        }

        /// <summary>
        /// Anúncio dos atacantes (castle-siege.md §3.1–3.2): na virada para a Preparação, ou depois dela se ainda não houve. Grava
        /// <c>realm:siege:&lt;semana&gt;</c> e avisa todos os canais.
        /// </summary>
        private void TryAnnounce()
        {
            if (_siegeCal == null || _guildSvc == null || !SiegeRegistry.AnnounceDue(_siegePhase)) return;
            var week = SiegeWeek;
            if (_announcedWeek == week) return;
            _announcedWeek = week;
            _attackers = SiegeRegistry.Classify(_guildSvc.Guilds.Values, week, leader => _ranking.Get(leader)?.Level ?? 0);
            var svc = _guildSvc;
            var locked = SiegeRegistry.LockedGuilds(_attackers, _castle.Owner, n => svc.Guilds.TryGetValue(n, out var g) ? g : null);
            _locked = new HashSet<string>(locked, StringComparer.OrdinalIgnoreCase);
            _lists = new SiegeLists();
            SaveWeek();
            _guildCopies.Add(new SiegeAttackersUpdate(week, _attackers.ToArray(), locked.ToArray()));
            _guildNotices.Add("@EV SYS;" + Protocol.Clean(SiegeRegistry.Announcement(_attackers, _castle.Owner)));
        }

        /// <summary>Grava <c>realm:siege:&lt;semana&gt;</c>: atacantes, travadas e listas.</summary>
        private void SaveWeek()
        {
            var week = _announcedWeek;
            var json = SiegeRegistry.WeekToJson(week, _attackers, new List<string>(_locked));
            json["lists"] = _lists.ToJson();
            if (_battleState != "") json["battle"] = _battleState;
            try { _realmState?.SaveRealmState(SiegeRegistry.WeekStateKey(week), MiniJson.Write(json, pretty: false)); }
            catch (Exception e) { Console.Error.WriteLine("[Kezor] cerco: falha ao gravar a semana: " + e.Message); }
        }

        private bool HandleSiege(RealmRequest r)
        {
            if (r is SiegeListRequest lq) { SiegeList(lq); return true; }
            if (r is TaxCreditRequest tc) { TaxCredit(tc); return true; }
            if (r is SiegeResult sr) { SiegeResultIn(sr); BattleFinished(); return true; }
            if (r is SiegeEnterRequest se) { SiegeEnter(se); return true; }
            if (r is SiegeLeaveRequest sl) { SiegeLeave(sl); return true; }
            if (r is SiegeTaxRequest tq)
            {
                var who = HeroOf(tq);
                string tt;
                if (_guildSvc == null || _siegeCal == null) tt = "ERR o cerco está indisponível";
                else if (who == null) tt = "ERR faça LOGIN ou CREATE primeiro";
                else
                {
                    tt = SiegeTax.Set(_guildSvc, _castle, who, tq.Rate, SiegeTax.CanChange(_siegeCal, _siegeSeen));
                    if (!tt.StartsWith("ERR")) CastleChanged();
                }
                FlushGuild();
                Reply(new GuildReply(tq.WorldId, tq.SessionId, tt));
                return true;
            }
            if (r is not SiegeRegisterRequest q) return false;
            var hero = HeroOf(q);
            string text;
            if (_guildSvc == null || _siegeCal == null) text = "ERR o cerco está indisponível";
            else if (hero == null) text = "ERR faça LOGIN ou CREATE primeiro";
            else
            {
                text = SiegeRegistry.Register(_guildSvc, hero, q.HeroLevel, SiegeWeek, _siegePhase, _castle.Owner, out var g);
                if (g != null) _guildSvc.Changed(g);
            }
            FlushGuild();
            Reply(new GuildReply(q.WorldId, q.SessionId, text));
            return true;
        }

        private SiegePhaseChanged PhaseMessage() =>
            new SiegePhaseChanged(_siegePhase, _siegeCal!.LocksActive(_siegeSeen), _siegeCal.NextChange(_siegeSeen));

        private void SiegeList(SiegeListRequest q)
        {
            var hero = HeroOf(q);
            string text;
            if (_guildSvc == null || _siegeCal == null) text = "ERR o cerco está indisponível";
            else if (hero == null) text = "ERR faça LOGIN ou CREATE primeiro";
            else if (_announcedWeek != SiegeWeek) text = "ERR as listas abrem no anúncio de quinta 12:00";
            else
            {
                text = _lists.Command(_guildSvc, hero, q.Op, q.Hero, _siegePhase, _attackers, _castle.Owner, _siegeCal.LocksStart(_siegeSeen), out var changed);
                if (changed) SaveWeek();
            }
            Reply(new GuildReply(q.WorldId, q.SessionId, text));
        }

        /// <summary>Ouro de imposto ganho pela dona (soma no cofre e grava); sem dona ou na batalha, vira dreno no log.</summary>
        public long TaxDrained { get; private set; }

        private void TaxCredit(TaxCreditRequest t)
        {
            if (t.Gold <= 0) return;
            Guild? g = null;
            if (_castle.Owner != null && _siegePhase != SiegePhase.Battle) _guildSvc?.Guilds.TryGetValue(_castle.Owner, out g);
            if (g == null)
            {
                TaxDrained += t.Gold;
                Console.Error.WriteLine($"[Kezor] imposto de {t.Gold:N0} do canal {t.WorldId} sem dona para receber: dreno");
                return;
            }
            g.VaultGold += t.Gold;
            SaveGold(g, null);
        }

        /// <summary>Confere a fase (o laço do Realm chama pelo <see cref="AdvanceGuildTime"/>).</summary>
        private void AdvanceSiege()
        {
            if (_siegeCal == null) return;
            var now = _clock.UtcNow;
            if (now > _siegeSeen) _siegeSeen = now;
            var p = _siegeCal.PhaseAt(_siegeSeen);
            if (p == _siegePhase) return;
            _siegePhase = p;
            var msg = PhaseMessage();
            foreach (var w in _worlds.Values) w.Deliver(msg);
            TryAnnounce();
            if (p == SiegePhase.Battle) StartBattle();
            FlushGuild();
        }

        /// <summary>
        /// Dona que não existe mais perde o castelo (guilda dissolvida ou banco gravado pela metade numa queda entre o lote da
        /// guilda e o do castelo). Os níveis ficam com o castelo; sem dona, sem imposto.
        /// </summary>
        private void FixCastleOwner()
        {
            if (_castle.Owner == null || _guildSvc == null || _guildSvc.Guilds.ContainsKey(_castle.Owner)) return;
            CastleLost();
        }

        /// <summary>Guilda dissolvida (evento do <see cref="GuildService"/>): se era a dona, o castelo fica sem dona.</summary>
        private void CastleGuildRemoved(string guild)
        {
            if (_castle.Owner != null && string.Equals(_castle.Owner, guild, StringComparison.OrdinalIgnoreCase)) CastleLost();
        }

        /// <summary>
        /// Resultado da batalha (ADR-0015 Decisão 9): a guilda do selo vira a dona (com os níveis de melhoria do castelo; o cofre não muda
        /// de mãos). Dona nova começa com imposto 0. Dona que não existe mais (dissolvida no meio) deixa o castelo sem dono.
        /// </summary>
        private void SiegeResultIn(SiegeResult r)
        {
            var owner = r.Owner;
            if (owner != null && _guildSvc != null && !_guildSvc.Guilds.ContainsKey(owner)) owner = null;
            bool changed = !string.Equals(owner, _castle.Owner, StringComparison.OrdinalIgnoreCase);
            Console.WriteLine($"[Kezor] cerco: resultado de {SiegeWeek}: dona {owner ?? "nenhuma"} (selo: {r.SealedBy ?? "ninguém"})");
            if (changed) { _castle.Owner = owner; _castle.TaxPercent = 0; }
            CastleChanged();
            FlushGuild();
        }

        private void CastleLost()
        {
            _castle.Owner = null;
            _castle.TaxPercent = 0;
            CastleChanged();
        }

        /// <summary>Grava o castelo e põe a cópia na saída do passo (o <see cref="FlushGuild"/> entrega a todos os World).</summary>
        private void CastleChanged()
        {
            try { _realmState?.SaveRealmState(CastleState.Key, MiniJson.Write(_castle.ToJson(), pretty: false)); }
            catch (Exception e) { Console.Error.WriteLine("[Kezor] cerco: falha ao gravar o castelo: " + e.Message); }
            _guildCopies.Add(CastleUpdate.Of(_castle));   // sai com as cópias do passo, depois da GuildRemoved (FlushGuild)
        }
    }
}
