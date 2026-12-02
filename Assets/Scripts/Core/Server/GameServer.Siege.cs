#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.Server.Realm;
using Kezor.Core.Time;
using Kezor.Core.World;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Cerco do lado do canal (ADR-0015): a fase da semana e o castelo chegam do Realm por cópia (<see cref="SiegePhaseChanged"/>,
    /// <see cref="CastleUpdate"/>). Sem Realm (testes, "Servidor deste PC" antigo), o canal lê o próprio calendário e o castelo do banco.
    /// Story: production/epics/cerco-ao-castelo/story-001-estado-do-castelo-e-fases.md
    /// </summary>
    public sealed partial class GameServer
    {
        private SiegePhaseChanged? _siegeCopy;
        private CastleUpdate? _castleCopy;
        private SiegeAttackersUpdate? _attackersCopy;
        /// <summary>Sem Realm: semana já anunciada por este canal (só em memória).</summary>
        private string _localAnnouncedWeek = "";
        private double _nextLocalSiegeCheck;

        /// <summary>Distância máxima do Capitão da Fortaleza para os comandos do cerco.</summary>
        public const float CaptainRange = 6.5f;

        /// <summary>Atacantes anunciados que este canal enxerga (vazio antes de quinta 12:00).</summary>
        public IReadOnlyList<SiegeAttacker> SiegeAttackers => _attackersCopy?.Attackers ?? (IReadOnlyList<SiegeAttacker>)_localAttackers;
        private List<SiegeAttacker> _localAttackers = new List<SiegeAttacker>();

        /// <summary>Fase do cerco que este canal enxerga.</summary>
        public SiegePhase SiegePhaseNow => _siegeCopy?.Phase ?? _schedule.Siege.PhaseAt(_opt.Clock.UtcNow);

        /// <summary>Travas de guilda da semana do cerco ativas (castle-siege.md §3.1).</summary>
        public bool SiegeLocksActive => _siegeCopy?.LocksActive ?? _schedule.Siege.LocksActive(_opt.Clock.UtcNow);

        /// <summary>Castelo que este canal enxerga (cópia do Realm, ou o do banco sem Realm).</summary>
        public CastleUpdate Castle => _castleCopy ??= LocalCastle();

        private CastleUpdate LocalCastle()
        {
            try
            {
                var json = (_repo as IRealmStateRepository)?.LoadRealmState(CastleState.Key);
                if (json != null && MiniJson.Read(json) is IDictionary<string, object?> o) return CastleUpdate.Of(CastleState.FromJson(o));
            }
            catch (Exception e) { LogLine("cerco: " + e.Message); }
            return CastleUpdate.Of(new CastleState());
        }

        /// <summary>SIEGE INFO: fase, dona e a próxima fase no horário de Brasília. Os outros subcomandos vêm nas próximas stories.</summary>
        private string SiegeCmd(Session s, Character c, string[] p)
        {
            var sub = p.Length > 1 ? p[1].ToUpperInvariant() : "INFO";
            switch (sub)
            {
                case "INFO": return SiegeInfo();
                case "REGISTER": return SiegeRegister(s, c);
                case "INSIGNIA": return SiegeInsignia(s, c, p.Length > 2 ? p[2] : null);
                case "LIST":
                {
                    var op = p.Length > 2 ? p[2].ToUpperInvariant() : "SHOW";
                    if (op != "SHOW" && op != "ADD" && op != "REMOVE") return SiegeLists.Usage;
                    return SiegeListCmd(s, c, op, p.Length > 3 ? p[3] : null);
                }
                case "SEALER": return SiegeListCmd(s, c, "SEALER", p.Length > 2 ? p[2] : null);
                case "UPGRADE": return SiegeUpgrade(s, c, p.Length > 2 ? p[2] : null, p.Length > 3 ? p[3] : null);
                case "TAX": return SiegeTaxCmd(s, c, p.Length > 2 ? p[2] : null);
                case "SEAL": case "SELO": return SiegeBattleCmd(c, "SEAL");
                case "STONE": case "PEDRA": return SiegeBattleCmd(c, "STONE");
                default: return "ERR use SIEGE INFO | SIEGE REGISTER | SIEGE INSIGNIA <quantidade> | SIEGE LIST [ADD|REMOVE <herói>] | SIEGE SEALER <herói> | SIEGE UPGRADE <PORTAO|ESTATUA> <VIDA|DEFESA> | SIEGE TAX <0-10> | SIEGE SEAL | SIEGE STONE";
            }
        }

        private string NearCaptain(Character c)
        {
            var map = MapOf(c.MapId);
            foreach (var n in map.Npcs) if (n.Role == "siege" && MathK.Dist(c.X, c.Z, n.X, n.Z) <= CaptainRange) return "";
            return "ERR fale com o Capitão Varek, da Fortaleza (no Salão das Guildas)";
        }

        private SiegeLists _localLists = new SiegeLists();

        /// <summary>SIEGE LIST / SIEGE SEALER: ver a lista vale em qualquer lugar; mudar, só com o Capitão.</summary>
        private string SiegeListCmd(Session s, Character c, string op, string? hero)
        {
            if (op != "SHOW") { var near = NearCaptain(c); if (near != "") return near; }
            if (_localGuilds != null)
            {
                if (_localAnnouncedWeek != SiegeWeekNow) return "ERR as listas abrem no anúncio de quinta 12:00";
                return _localLists.Command(_localGuilds, c.Name, op, hero, SiegePhaseNow, _localAttackers, Castle.Owner, _schedule.Siege.LocksStart(_opt.Clock.UtcNow), out _);
            }
            if (_realm == null) return "ERR o cerco está indisponível";
            return BeginGuild(s, new SiegeListRequest(WorldId, s.Id, op, hero));
        }

        private string SiegeWeekNow => _schedule.Siege.WeekKey(_opt.Clock.UtcNow);

        /// <summary>SIEGE REGISTER: o canal confere o Capitão e o nível; o dono das guildas confere o resto.</summary>
        private string SiegeRegister(Session s, Character c)
        {
            var near = NearCaptain(c); if (near != "") return near;
            if (SiegePhaseNow != SiegePhase.Registration) return "ERR a inscrição no cerco é de domingo 00:00 a segunda 23:59";
            if (c.Level < SiegeRegistry.MinLeaderLevel) return $"ERR o líder precisa de nível {SiegeRegistry.MinLeaderLevel}";
            if (_localGuilds != null)
            {
                var text = SiegeRegistry.Register(_localGuilds, c.Name, c.Level, SiegeWeekNow, SiegePhaseNow, Castle.Owner, out var g);
                if (g != null) _localGuilds.Changed(g);
                return text;
            }
            if (_realm == null) return "ERR o cerco está indisponível";
            return BeginGuild(s, new SiegeRegisterRequest(WorldId, s.Id, c.Level));
        }

        /// <summary>
        /// SIEGE INSIGNIA n: as Insígnias saem do inventário e entram na inscrição da guilda pelo mesmo caminho do depósito no cofre
        /// (operação com número, herói pendente, guilda e herói no mesmo lote, resgate se o canal parar).
        /// </summary>
        private string SiegeInsignia(Session s, Character c, string? arg)
        {
            var near = NearCaptain(c); if (near != "") return near;
            if (arg == null || !int.TryParse(arg, NumberStyles.None, CultureInfo.InvariantCulture, out var n) || n <= 0 || n > SiegeRegistry.MaxInsigniasPerHandIn)
                return $"ERR use SIEGE INSIGNIA <1 a {SiegeRegistry.MaxInsigniasPerHandIn}>";
            if (SiegePhaseNow != SiegePhase.Insignias) return "ERR as Insígnias são entregues na terça (00:00 a 23:59)";
            if (GuildOf(c.Name) == null) return "ERR você não está numa guilda";
            if (CountInsignias(c) < n) return "ERR você não tem essa quantidade de Insígnias da Fortaleza";
            if (HasGoldOp(c)) return "ERR espere a operação anterior";
            if (_tradeOf.ContainsKey(s.Id) || _shops.ContainsKey(s.Id)) return "ERR feche a troca e a loja antes";
            if (_localGuilds != null)
            {
                TakeItems(c, ItemDatabase.FortressInsignia, n);
                var text = SiegeRegistry.HandIn(_localGuilds, c.Name, n, SiegeWeekNow, SiegePhaseNow, out var g);
                if (g == null) { ReturnItems(c, ItemDatabase.FortressInsignia, n, dropIfFull: true); return text; }
                GoldStore.SaveGuildAndHero(g, GoldStore.SnapshotHero(c), heroFirst: true);   // o herói entregou: grava antes
                return text;
            }
            if (_realm == null) return "ERR o cerco está indisponível";
            var op = new GoldOp { Id = ++_nextGoldOp, Session = s, Hero = c, Kind = GoldKind.Insignia, Gold = n };
            Redo(op);
            var snap = GoldStore.SnapshotHero(c);
            _goldOps[op.Id] = op;
            return BeginGuild(s, new GuildGoldRequest(WorldId, s.Id, op.Id, GoldKind.Insignia, n, snap));
        }

        /// <summary>
        /// SIEGE UPGRADE estrutura atributo: o canal confere o Capitão, a fase e as runas pela cópia do castelo; as runas saem pelo
        /// caminho do cofre (operação com número) e o Realm confere dona, líder, nível e ouro, e grava tudo num lote.
        /// </summary>
        private string SiegeUpgrade(Session s, Character c, string? structure, string? stat)
        {
            var near = NearCaptain(c); if (near != "") return near;
            if (!SiegeUpgrades.TryParse(structure, stat, out var st, out var at)) return "ERR use SIEGE UPGRADE <PORTAO|ESTATUA> <VIDA|DEFESA>";
            if (SiegePhaseNow != SiegePhase.Preparation) return "ERR as melhorias são feitas de quinta 12:00 até sábado 20:59";
            var castle = Castle;
            var g = GuildOf(c.Name);
            if (g == null || castle.Owner == null || !string.Equals(g.Name, castle.Owner, StringComparison.OrdinalIgnoreCase)) return "ERR só a guilda dona da Fortaleza melhora as estruturas";
            int level = st == SiegeStructure.Gate ? (at == SiegeStat.Hp ? castle.GateHp : castle.GateDefense) : (at == SiegeStat.Hp ? castle.StatueHp : castle.StatueDefense);
            if (level >= SiegeUpgrades.MaxLevel) return $"ERR {SiegeUpgrades.Name(st, at)} já estão no nível {SiegeUpgrades.MaxLevel}";
            int need = SiegeUpgrades.Runes(st, level + 1);
            if (CountItems(c, ItemDatabase.RuneOfTheWall) < need) return $"ERR o nível {level + 1} pede {need} Runas da Muralha";
            if (HasGoldOp(c)) return "ERR espere a operação anterior";
            if (_tradeOf.ContainsKey(s.Id) || _shops.ContainsKey(s.Id)) return "ERR feche a troca e a loja antes";
            if (_realm == null) return "ERR as melhorias do castelo pedem o servidor com Realm";
            var op = new GoldOp { Id = ++_nextGoldOp, Session = s, Hero = c, Kind = GoldKind.Upgrade, Gold = need };
            Redo(op);
            var snap = GoldStore.SnapshotHero(c);
            _goldOps[op.Id] = op;
            return BeginGuild(s, new GuildGoldRequest(WorldId, s.Id, op.Id, GoldKind.Upgrade, need, snap, SiegeUpgrades.Key(st, at)));
        }

        // ------------------------------------------------------------ imposto (cerco story 009)

        private long _taxOwed;
        /// <summary>Imposto cobrado neste canal desde que ligou (testes e status).</summary>
        public long TaxCollected { get; private set; }

        /// <summary>Taxa cobrada agora: a da dona, 0 sem dona e 0 na batalha.</summary>
        public int TaxRateNow => SiegePhaseNow == SiegePhase.Battle || Castle.Owner == null ? 0 : Castle.TaxPercent;

        /// <summary>Quem pagou imposto neste tick: grava antes de o ouro ir ao cofre da dona (<see cref="FlushTax"/>).</summary>
        private readonly List<Character> _taxPayers = new List<Character>();

        /// <summary>Soma o imposto de uma compra; vai ao dono das guildas no fim do tick (<see cref="FlushTax"/>).</summary>
        private void ChargeTax(Character payer, long tax)
        {
            if (tax <= 0) return;
            TaxCollected += tax;
            _taxOwed += tax;
            if (!_taxPayers.Contains(payer)) _taxPayers.Add(payer);
        }

        /// <summary>Manda o imposto do tick: ao Realm (sempre aceito) ou, sem Realm, direto ao cofre da dona.</summary>
        private void FlushTax()
        {
            if (_taxOwed <= 0) return;
            long gold = _taxOwed;
            _taxOwed = 0;
            // Quem pagou grava primeiro: o gravador é uma fila, então o débito do herói chega ao banco antes do crédito no cofre.
            // Uma queda entre os dois perde o imposto (dreno), nunca o duplica (o herói voltaria com o ouro e o cofre com o imposto).
            foreach (var payer in _taxPayers)
                foreach (var ps in _sessions.Values)
                    if (ReferenceEquals(ps.Character, payer)) { SaveCharacter(ps); break; }
            _taxPayers.Clear();
            if (_realm != null) { _realm.Post(new TaxCreditRequest(WorldId, gold)); return; }
            var owner = Castle.Owner;
            if (_localGuilds != null && owner != null && _localGuilds.Guilds.TryGetValue(owner, out var g))
            {
                g.VaultGold += gold;
                try { _guildRepo.SaveGuild(g); } catch (Exception e) { LogLine("imposto: " + e.Message); }
            }
            else LogLine($"imposto de {gold:N0} sem dona para receber: dreno");
        }

        /// <summary>SIEGE TAX n: o líder da dona escolhe a taxa com o Capitão.</summary>
        private string SiegeTaxCmd(Session s, Character c, string? arg)
        {
            var near = NearCaptain(c); if (near != "") return near;
            if (arg == null || !int.TryParse(arg, NumberStyles.None, CultureInfo.InvariantCulture, out var rate) || rate > SiegeTax.MaxPercent)
                return $"ERR use SIEGE TAX <0 a {SiegeTax.MaxPercent}>";
            if (_realm == null) return "ERR o imposto pede o servidor com Realm";
            return BeginGuild(s, new SiegeTaxRequest(WorldId, s.Id, rate));
        }

        private static int CountInsignias(Character c) =>
            CountItems(c, ItemDatabase.FortressInsignia);

        private static int CountItems(Character c, ItemDefinition def) => c.Inventory.Items().Where(x => x.item.Def == def).Sum(x => x.item.Quantity);

        /// <summary>Tira <paramref name="n"/> itens empilháveis do inventário (pilhas menores primeiro). Quem chama já conferiu que há.</summary>
        private static void TakeItems(Character c, ItemDefinition def, int n)
        {
            foreach (var (slot, it) in c.Inventory.Items().Where(x => x.item.Def == def).OrderBy(x => x.item.Quantity).ToList())
            {
                if (n <= 0) break;
                int take = Math.Min(n, it.Quantity);
                n -= take;
                if (take == it.Quantity) c.Inventory.Remove(slot); else it.Quantity -= take;
            }
            c.Inventory.Touch();
        }

        /// <summary>Devolve itens empilháveis ao inventário; sem lugar, vão para o chão aos pés do herói, reservados a ele.</summary>
        private void ReturnItems(Character c, ItemDefinition def, int n, bool dropIfFull)
        {
            var it = new Item(def) { Quantity = n };
            if (c.Inventory.TryAdd(it, out _)) { c.Inventory.Touch(); return; }
            if (!dropIfFull) return;
            var g = new GroundItem
            {
                Id = _ids.Next(), Item = it, MapId = c.MapId, X = c.X, Z = c.Z,
                OwnerId = c.Id, OwnerPartyId = 0, ReservedUntil = _time + ReservedSeconds, ExpiresAt = _time + GroundItemSeconds
            };
            _ground[g.Id] = g;
        }

        private HashSet<string> _localLocked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Guilda travada na semana do cerco, pela cópia deste canal (ou pelas regras locais sem Realm).</summary>
        public bool IsSiegeLocked(string guild)
        {
            if (!SiegeLocksActive) return false;
            if (_attackersCopy != null)
                return _attackersCopy.Week == SiegeWeekNow && _attackersCopy.Locked != null
                    && _attackersCopy.Locked.Any(x => string.Equals(x, guild, StringComparison.OrdinalIgnoreCase));
            return _localAnnouncedWeek == SiegeWeekNow && _localLocked.Contains(guild);
        }

        /// <summary>Sem Realm, o canal anuncia os atacantes (mesma regra do Realm; o anúncio não é gravado).</summary>
        private void TickSiegeLocal()
        {
            if (_localGuilds == null || !_opt.World.Events || _time < _nextLocalSiegeCheck) return;
            _nextLocalSiegeCheck = _time + 1;   // uma conferência por segundo
            var phase = SiegePhaseNow;
            if (!SiegeRegistry.AnnounceDue(phase)) return;
            var week = SiegeWeekNow;
            if (_localAnnouncedWeek == week) return;
            _localAnnouncedWeek = week;
            _localAttackers = SiegeRegistry.Classify(_localGuilds.Guilds.Values, week, leader => _ranking.Get(leader)?.Level ?? 0);
            var svc = _localGuilds;
            _localLocked = new HashSet<string>(SiegeRegistry.LockedGuilds(_localAttackers, Castle.Owner, n => svc.Guilds.TryGetValue(n, out var g) ? g : null), StringComparer.OrdinalIgnoreCase);
            svc.SiegeLocked = IsSiegeLocked;
            _localLists = new SiegeLists();
            SysAll(SiegeRegistry.Announcement(_localAttackers, Castle.Owner));
        }

        private string SiegeInfo()
        {
            var cal = _schedule.Siege;
            var now = _opt.Clock.UtcNow;
            var next = _siegeCopy?.NextChangeUtc ?? cal.NextChange(now);
            var castle = Castle;
            string owner = castle.Owner == null ? "sem dona" : $"dona {castle.Owner} (imposto {castle.TaxPercent}%)";
            var text = $"OK cerco: fase {SiegeCalendar.PhaseName(SiegePhaseNow)} · {owner} · próxima fase: {SiegeCalendar.PhaseName(cal.PhaseAt(next))} {SiegeText.When(cal.Zone, next)}";
            if (SiegeAttackers.Count > 0) text += " · atacantes: " + string.Join(", ", SiegeAttackers.Select(a => a.Guild));
            return text;
        }
    }
}
