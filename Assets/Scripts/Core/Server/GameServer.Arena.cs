using System;
using System.Collections.Generic;
using System.Linq;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.World;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Evento "Arena do Crepúsculo" (mapa 12, nível 100+; design/gdd/event-arena.md): PvP de todos contra todos em 3 rodadas. Nas horas
    /// ímpares às :15 (agenda, ADR-0013) a entrada abre 60 s antes; quem estiver na Arena no início luta. Em cada rodada todos começam
    /// no anel do fosso com vida cheia e o crepúsculo (um círculo) fecha até 4 m: fora dele, 8% da vida por segundo. Abate = 2 pontos;
    /// último de pé = 3 (ou 1 para cada vivo se o tempo acabar). Grupo e guilda não valem aqui; sem PK nem ponto de guerra.
    /// Quem cai desperta na arquibancada (segura) e espera a próxima rodada.
    /// </summary>
    public sealed partial class GameServer
    {
        public const string ArenaName = "Arena do Crepúsculo";
        public const int ArenaRounds = 3, ArenaMinFighters = 2, ArenaRewardMinFighters = 4;
        public const int ArenaKillPoints = 2, ArenaLastStandingPoints = 3, ArenaTimeoutPoints = 1;
        /// <summary>Dano do crepúsculo por segundo fora do círculo, em % da vida máxima.</summary>
        public const int ArenaTwilightPercent = 8;
        public const float ArenaMinRadius = 4f, ArenaSpawnRadius = 14f;
        /// <summary>Entrada pelo GM (a agenda usa o aviso de 60 s), rodada, fechamento do círculo, pausa entre rodadas e saída no fim.</summary>
        public const double ArenaEntrySeconds = 60, ArenaRoundSeconds = 120, ArenaShrinkSeconds = 90, ArenaPauseSeconds = 10, ArenaEvacuateSeconds = 20;

        /// <summary>Pontuação de um herói na Arena desta hora.</summary>
        public sealed class ArenaEntry
        {
            public int Points, Kills, Deaths;
            /// <summary>Nome e classe guardados no início, para o ranking semanal valer mesmo se o herói sair antes do fim.</summary>
            public string Name = "";
            public CharacterClass Class;
            /// <summary>Ainda de pé na rodada atual.</summary>
            public bool Alive;
            /// <summary>Saiu da Arena (portal ou jogo) depois do início: os pontos ficam, mas não volta às rodadas; se voltar, assiste.</summary>
            public bool Left;
        }

        private enum ArenaPhase { Closed, Entry, Round, Pause }

        private ArenaPhase _arenaPhase = ArenaPhase.Closed;
        private int _arenaRound;
        private double _arenaPhaseStart, _arenaPhaseEnds = double.NaN, _arenaNextBurn, _arenaEvacuateAt = double.NaN;
        private readonly Dictionary<int, ArenaEntry> _arena = new Dictionary<int, ArenaEntry>();

        public bool ArenaActive => _arenaPhase == ArenaPhase.Round || _arenaPhase == ArenaPhase.Pause;
        public bool ArenaInRound => _arenaPhase == ArenaPhase.Round;
        public int ArenaRound => _arenaRound;
        /// <summary>O /warp ARENA aceita lutadores: do aviso até o início da 1ª rodada.</summary>
        public bool ArenaOpenForEntry => _arenaPhase == ArenaPhase.Entry;
        /// <summary>Depois do início, quem entra só assiste da arquibancada (event-arena.md §3.7).</summary>
        public bool ArenaOpenForSpectators => ArenaActive;
        /// <summary>Herói na Arena que não luta (espectador ou lutador que saiu e voltou).</summary>
        public bool ArenaSpectator(Character c) => c.MapId == MapDefinition.ArenaId && ArenaActive && (!_arena.TryGetValue(c.Id, out var e) || e.Left);
        public ArenaEntry? ArenaScore(int characterId) => _arena.TryGetValue(characterId, out var e) ? e : null;
        public int ArenaAlive => _arena.Values.Count(e => e.Alive);

        /// <summary>Raio atual do crepúsculo: fecha de 20 m a 4 m nos primeiros 90 s da rodada.</summary>
        public float ArenaRadius => _arenaPhase != ArenaPhase.Round ? MapDefinition.ArenaStartRadius
            : ArenaRadiusAt(_time - _arenaPhaseStart);

        public static float ArenaRadiusAt(double secondsIntoRound)
        {
            double t = Math.Max(0, Math.Min(1, secondsIntoRound / ArenaShrinkSeconds));
            return (float)(MapDefinition.ArenaStartRadius + (ArenaMinRadius - MapDefinition.ArenaStartRadius) * t);
        }

        private bool HasArena => _maps.ContainsKey(MapDefinition.ArenaId);

        /// <summary>Mapa só de evento aberto agora para entrar (o /warp e os portais perguntam aqui).</summary>
        private bool EventMapOpen(MapDefinition dest) =>
            dest.Id == MapDefinition.VigilId ? VigilOpenForEntry : dest.Id == MapDefinition.ArenaId ? ArenaOpenForEntry || ArenaOpenForSpectators : !dest.EventOnly;

        /// <summary>Aviso da agenda (60 s antes): abre a entrada.</summary>
        private void WarnArena(double startsIn)
        {
            if (!HasArena || _arenaPhase != ArenaPhase.Closed) return;
            _arenaPhase = ArenaPhase.Entry; _arenaPhaseStart = _time; _arenaPhaseEnds = _time + startsIn;
            _arena.Clear(); _arenaRound = 0; _arenaEvacuateAt = double.NaN;
            SysAll($"[Evento] As arquibancadas se enchem... a {ArenaName} começa em {(int)startsIn} segundos! (nível 100+, /warp ARENA, todos contra todos)");
        }

        /// <summary>Fecha a entrada e começa a 1ª rodada com quem está na Arena (agenda, ou GM ARENA com a entrada aberta).</summary>
        public void StartArena()
        {
            if (!HasArena || ArenaActive) return;
            _arena.Clear();
            foreach (var s in Online)
                if (s.Character!.MapId == MapDefinition.ArenaId && !s.Character.IsDead)
                    _arena[s.Character.Id] = new ArenaEntry { Name = s.Character.Name, Class = s.Character.Class };
            if (_arena.Count < ArenaMinFighters)
            {
                _arenaPhase = ArenaPhase.Closed; _arenaPhaseEnds = double.NaN; _arena.Clear();
                SysMap(MapDefinition.ArenaId, $"[Arena] Menos de {ArenaMinFighters} heróis na arquibancada: a {ArenaName} foi cancelada.");
                LogLine("arena: cancelada por falta de heróis");
                _arenaEvacuateAt = _time + ArenaPauseSeconds;
                return;
            }
            SysAll($"[Evento] A {ArenaName} começou com {_arena.Count} heróis!");
            Broadcast("@EV EVENT;1;" + ArenaName);
            StartArenaRound(1);
        }

        private void StartArenaRound(int round)
        {
            _arenaRound = round;
            _arenaPhase = ArenaPhase.Round; _arenaPhaseStart = _time; _arenaPhaseEnds = _time + ArenaRoundSeconds; _arenaNextBurn = _time + 1;
            var here = ArenaFightersHere().ToList();
            for (int i = 0; i < here.Count; i++)
            {
                var (s, c, e) = here[i];
                double a = 2 * Math.PI * i / here.Count + _rng.Range(-0.15f, 0.15f);
                e.Alive = true;
                c.Hp = c.MaxHp; c.Mp = c.MaxMp;
                c.Dismount();
                s.ClearIntent();
                Teleport(s, c, MapDefinition.ArenaX + (float)Math.Cos(a) * ArenaSpawnRadius, MapDefinition.ArenaZ + (float)Math.Sin(a) * ArenaSpawnRadius);
            }
            SysMap(MapDefinition.ArenaId, $"[Arena] Rodada {round} de {ArenaRounds}: lutem! O crepúsculo fecha o fosso.");
            PushArenaState();
        }

        private void TickArena(float dt)
        {
            if (!HasArena) return;
            if (!double.IsNaN(_arenaEvacuateAt) && _time >= _arenaEvacuateAt) { _arenaEvacuateAt = double.NaN; EvacuateArena(); }
            switch (_arenaPhase)
            {
                case ArenaPhase.Entry:
                    if (!double.IsNaN(_arenaPhaseEnds) && _time >= _arenaPhaseEnds) { _arenaPhase = ArenaPhase.Closed; StartArena(); }
                    break;
                case ArenaPhase.Pause:
                    MarkArenaLeavers();
                    if (_time >= _arenaPhaseEnds) StartArenaRound(_arenaRound + 1);
                    break;
                case ArenaPhase.Round:
                    // quem saiu da Arena ou do jogo deixa a rodada (e não volta às próximas)
                    MarkArenaLeavers();
                    foreach (var kv in _arena)
                        if (kv.Value.Alive && (CharById(kv.Key) is not Character c || c.IsDead)) kv.Value.Alive = false;
                    if (_time >= _arenaNextBurn)
                    {
                        _arenaNextBurn += 1;
                        BurnOutsideTwilight();
                        KeepWatchersInStands();
                        PushArenaState();
                    }
                    int alive = ArenaAlive;
                    if (alive <= 1 || _time >= _arenaPhaseEnds) EndArenaRound(alive);
                    break;
            }
        }

        /// <summary>Lutador fora do mapa da Arena ou desconectado: sai das rodadas (os pontos ficam).</summary>
        private void MarkArenaLeavers()
        {
            foreach (var kv in _arena)
                if (!kv.Value.Left && (CharById(kv.Key) is not Character c || c.MapId != MapDefinition.ArenaId)) { kv.Value.Left = true; kv.Value.Alive = false; }
        }

        /// <summary>
        /// Uma vez por segundo na rodada: quem não está lutando (espectador, caído ou lutador que voltou) e saiu da arquibancada
        /// volta para ela. O fosso é só de quem está de pé.
        /// </summary>
        private void KeepWatchersInStands()
        {
            var stands = MapOf(MapDefinition.ArenaId);
            foreach (var s in Online.ToList())
            {
                var c = s.Character!;
                if (c.MapId != MapDefinition.ArenaId || c.IsDead) continue;
                if (_arena.TryGetValue(c.Id, out var e) && e.Alive) continue;
                if (stands.InSafeZone(c.X, c.Z)) continue;
                s.ClearIntent();
                Teleport(s, c, stands.RespawnX + _rng.Range(-1.5f, 1.5f), stands.RespawnZ + _rng.Range(-1.5f, 1.5f));
            }
        }

        /// <summary>Uma vez por segundo: quem está de pé fora do círculo perde 8% da vida (o crepúsculo não respeita a arquibancada).</summary>
        private void BurnOutsideTwilight()
        {
            float r = ArenaRadius;
            foreach (var (_, c, e) in ArenaFightersHere().ToList())
            {
                if (!e.Alive || MathK.Dist(c.X, c.Z, MapDefinition.ArenaX, MapDefinition.ArenaZ) <= r) continue;
                int dmg = Math.Max(1, c.MaxHp * ArenaTwilightPercent / 100);
                c.Hp = Math.Max(0, c.Hp - dmg);
                BroadcastNear(c.MapId, c.X, c.Z, $"@EV HIT;0;{c.Id};{(int)Combat.HitType.Dot};{dmg};0");
                if (c.Hp <= 0) OnPlayerKilled(c, null);
            }
        }

        private void EndArenaRound(int alive)
        {
            var standing = _arena.Where(kv => kv.Value.Alive).ToList();
            int bonus = alive == 1 ? ArenaLastStandingPoints : ArenaTimeoutPoints;
            foreach (var kv in standing) kv.Value.Points += bonus;
            string who = standing.Count == 0 ? "ninguém ficou de pé"
                : alive == 1 ? $"{CharById(standing[0].Key)?.Name} foi o último de pé (+{bonus})"
                : $"o tempo acabou com {alive} de pé (+{bonus} cada)";
            SysMap(MapDefinition.ArenaId, $"[Arena] Fim da rodada {_arenaRound}: {who}.");
            foreach (var kv in _arena) kv.Value.Alive = false;
            if (_arenaRound >= ArenaRounds) { EndArena(); return; }
            _arenaPhase = ArenaPhase.Pause; _arenaPhaseStart = _time; _arenaPhaseEnds = _time + ArenaPauseSeconds;
            foreach (var (s, c, _) in ArenaFightersHere().ToList())
            {   // todos voltam à arquibancada e se recuperam
                c.Hp = c.MaxHp; c.Mp = c.MaxMp;
                s.ClearIntent();
                Teleport(s, c, MapDefinition.StandsX + _rng.Range(-2f, 2f), MapDefinition.StandsZ + _rng.Range(-2f, 2f));
            }
            PushArenaState();
        }

        /// <summary>Herói caiu na Arena (abate ou crepúsculo): ponto para quem derrubou, desperta na arquibancada, sem PK nem guerra.</summary>
        private void OnArenaDeath(Character victim, Character? killer)
        {
            BroadcastNear(victim.MapId, victim.X, victim.Z, $"@EV DIE;{victim.Id}");
            if (_arena.TryGetValue(victim.Id, out var ve)) { ve.Deaths++; ve.Alive = false; }
            if (killer != null && killer != victim && _arena.TryGetValue(killer.Id, out var ke))
            {
                ke.Points += ArenaKillPoints; ke.Kills++;
                SysMap(MapDefinition.ArenaId, $"[Arena] {killer.Name} derrubou {victim.Name} (+{ArenaKillPoints}).");
            }
            else SysMap(MapDefinition.ArenaId, $"[Arena] {victim.Name} foi engolido pelo crepúsculo.");
            var vs = SessionOf(victim.Id);
            vs?.ClearIntent(); vs?.Combo.Reset(); vs?.Flow.Reset();
            victim.Dismount();
            victim.Hp = victim.MaxHp; victim.Mp = victim.MaxMp;
            if (vs != null) Teleport(vs, victim, MapDefinition.StandsX + _rng.Range(-2f, 2f), MapDefinition.StandsZ + _rng.Range(-2f, 2f));
            else { victim.X = MapDefinition.StandsX; victim.Z = MapDefinition.StandsZ; }
            PushArenaState();
        }

        /// <summary>PvP na Arena: só entre dois heróis de pé na rodada, fora da arquibancada. Grupo e guilda não protegem.</summary>
        private string ArenaCanAttack(Character a, Character b)
        {
            if (a == b) return "não pode atacar a si mesmo";
            if (a.MapId != b.MapId) return "alvo em outro mapa";
            if (_arenaPhase != ArenaPhase.Round) return "espere a rodada começar";
            if (!_arena.TryGetValue(a.Id, out var ea) || !ea.Alive) return "você está fora desta rodada";
            if (!_arena.TryGetValue(b.Id, out var eb) || !eb.Alive) return "esse herói está fora desta rodada";
            var map = MapOf(a.MapId);
            if (map.InSafeZone(a.X, a.Z) || map.InSafeZone(b.X, b.Z)) return "PvP proibido na arquibancada";
            return "";
        }

        /// <summary>Ordem final: pontos, depois abates, depois menos quedas.</summary>
        public IReadOnlyList<(int CharacterId, ArenaEntry Score)> ArenaRanking() =>
            _arena.OrderByDescending(kv => kv.Value.Points).ThenByDescending(kv => kv.Value.Kills).ThenBy(kv => kv.Value.Deaths)
                  .Select(kv => (kv.Key, kv.Value)).ToList();

        /// <summary>Prêmio por lugar (1º a 3º): runas e ouro. Só com <see cref="ArenaRewardMinFighters"/> heróis ou mais.</summary>
        public static (int runes, long gold) ArenaPrize(int place) =>
            place == 1 ? (3, 2_500_000) : place == 2 ? (2, 1_200_000) : place == 3 ? (1, 600_000) : (0, 0);

        private void EndArena()
        {
            var ranking = ArenaRanking();
            bool paid = _arena.Count >= ArenaRewardMinFighters;
            _arenaPhase = ArenaPhase.Closed; _arenaPhaseEnds = double.NaN;
            Broadcast("@EV EVENT;0;" + ArenaName);
            PushArenaState();
            _arenaEvacuateAt = _time + ArenaEvacuateSeconds;
            var podium = ranking.Take(3).Select((r, i) => $"{i + 1}º {CharById(r.CharacterId)?.Name ?? "?"} ({r.Score.Points})");
            SysRealm($"[Evento] A {ArenaName} terminou: " + string.Join(", ", podium) + ".");
            if (!paid)
            {
                SysMap(MapDefinition.ArenaId, $"[Arena] Com menos de {ArenaRewardMinFighters} heróis não há prêmio, só a glória.");
                return;
            }
            AddArenaWeek();
            int place = 0;
            foreach (var (id, score) in ranking)
            {
                var c = CharById(id);
                if (c == null) continue;           // saiu do jogo antes do fim: sem prêmio
                place++;
                var (runes, gold) = ArenaPrize(place);
                if (runes == 0) break;
                c.Gold += gold;
                Push(c, $"@EV GOLD;{gold}");
                for (int i = 0; i < runes; i++) GiveOrDrop(c, DropSystem.RandomRune(_rng));
                Sys(c, $"Prêmio da {ArenaName}: {place}º lugar com {score.Points} pontos ({score.Kills} abates). +{gold:N0} de ouro e {runes} runa(s).");
                LogLine($"arena: {place}º {c.Name} pontos {score.Points} abates {score.Kills} quedas {score.Deaths} ouro {gold} runas {runes}");
            }
        }

        private string _arenaChampion = "";
        private double _championCheckAt;

        /// <summary>Campeão da Arena desta semana: o 1º da semana anterior ("" = nenhum). Título ao lado do nome (event-arena.md §3.8).</summary>
        public string ArenaChampion => _arenaChampion;

        /// <summary>Sem Realm, o canal confere o próprio ranking uma vez por segundo; com Realm, o aviso vem de lá.</summary>
        private void TickArenaChampion()
        {
            if (_realm != null || _time < _championCheckAt) return;
            _championCheckAt = _time + 1.0;
            SetArenaChampion(_ranking.ArenaChampion(ArenaWeekNow) ?? "");
        }

        /// <summary>Troca o campeão e avisa todos (<c>@EV CHAMP;nome</c>, vazio = nenhum).</summary>
        private void SetArenaChampion(string hero)
        {
            if (hero == _arenaChampion) return;
            _arenaChampion = hero;
            Broadcast("@EV CHAMP;" + hero);
            if (hero != "") SysAll($"[Arena] {hero} é o campeão da {ArenaName} desta semana!");
        }

        /// <summary>Semana da Arena agora (segunda 00:00 de Brasília).</summary>
        public int ArenaWeekNow => Ranking.ArenaWeekOf(Kezor.Core.Time.ServerZone.ToLocal(Kezor.Core.Time.ServerZone.Resolve(), _opt.Clock.UtcNow));

        /// <summary>
        /// Arena com prêmio (4+ lutadores): os pontos de todos os lutadores, conectados ou não, vão para o ranking semanal
        /// (no Realm, com ele ligado). Arena sem prêmio não conta, pelo mesmo motivo do prêmio: alts.
        /// </summary>
        private void AddArenaWeek()
        {
            int week = ArenaWeekNow;
            foreach (var e in _arena.Values)
            {
                if (e.Points <= 0) continue;
                _ranking.AddArena(e.Name, e.Class, week, e.Points);
                _realm?.Post(new Realm.ArenaPointsSubmit(WorldId, e.Name, (int)e.Class, week, e.Points));
            }
        }

        /// <summary>Fim + 20 s: todos na Arena voltam ao Vale.</summary>
        private void EvacuateArena()
        {
            var vale = MapOf(MapDefinition.ValeId);
            foreach (var s in Online.ToList())
            {
                var c = s.Character!;
                if (c.MapId != MapDefinition.ArenaId) continue;
                Transfer(s, c, vale, vale.RespawnX + _rng.Range(-2f, 2f), vale.RespawnZ + _rng.Range(-2f, 2f));
            }
            _arena.Clear();
        }

        private IEnumerable<(Session s, Character c, ArenaEntry e)> ArenaFightersHere()
        {
            foreach (var s in Online)
            {
                var c = s.Character!;
                if (c.MapId == MapDefinition.ArenaId && _arena.TryGetValue(c.Id, out var e) && !e.Left) yield return (s, c, e);
            }
        }

        /// <summary>Estado para quem está na Arena: <c>@EV ARENA;rodada;rodadas;vivos;lutadores;raio;segundos;meus pontos;ativa</c>.</summary>
        private void PushArenaState()
        {
            int alive = ArenaAlive, total = _arena.Count;
            int left = double.IsNaN(_arenaPhaseEnds) ? 0 : Math.Max(0, (int)Math.Ceiling(_arenaPhaseEnds - _time));
            string head = $"@EV ARENA;{_arenaRound};{ArenaRounds};{alive};{total};{Protocol.F(ArenaRadius)};{left};";
            int active = ArenaActive ? 1 : 0;
            foreach (var s in Online)
            {
                var c = s.Character!;
                if (c.MapId != MapDefinition.ArenaId) continue;
                Push(s, head + (_arena.TryGetValue(c.Id, out var e) ? e.Points : 0) + ";" + active + ";" + (ArenaSpectator(c) ? 1 : 0));
            }
        }

        /// <summary>Move dentro do mesmo mapa (como o GM TP): o cliente vê a posição nova no próximo estado.</summary>
        private void Teleport(Session s, Character c, float x, float z)
        {
            var map = MapOf(c.MapId);
            c.X = map.ClampCoord(x); c.Z = map.ClampCoord(z);
            s.ClearIntent(); s.Path = null;
        }

        /// <summary>Login dentro da Arena fora do evento: aparece na vila.</summary>
        private void FixArenaLogin(Character c)
        {
            if (c.MapId == MapDefinition.ArenaId && _arenaPhase == ArenaPhase.Closed)
            { c.MapId = MapDefinition.ValeId; c.X = Map.RespawnX; c.Z = Map.RespawnZ; }
        }
    }
}
