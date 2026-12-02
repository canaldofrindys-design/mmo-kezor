using System;
using System.Collections.Generic;
using System.Linq;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.World;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Evento "Vigília da Chama" no Santuário da Vigília (mapa 11, nível 150+; design/gdd/event-vigil.md): nas horas pares às :45
    /// (agenda, ADR-0013) o Santuário abre e saem 4 ondas de monstros pelos três portões, marchando até a Pira do centro; a 5ª onda
    /// traz o Devorador de Brasas. Cada monstro que chega à Pira tira chama; chama zero ou tempo esgotado = derrota. Derrubar o Devorador com a
    /// Pira acesa = vitória: prêmio por dano (como a Fenda), com o ouro proporcional à chama que sobrou. No fim, quem está no
    /// Santuário volta ao Vale.
    /// </summary>
    public sealed partial class GameServer
    {
        public const string VigilName = "Vigília da Chama";
        public const int VigilFlameMax = 100, VigilWaves = 5, VigilWaveSize = 12, VigilBossEscorts = 6, VigilRewardedPlayers = 5;
        /// <summary>Monstro comum que chega à Pira se joga nela (tira <see cref="VigilLeakFlame"/> e some); o Devorador fica batendo
        /// (<see cref="VigilBossHitFlame"/> por golpe). Uma onda inteira sem defesa tira 48: duas ondas perdidas apagam a Pira.</summary>
        public const int VigilLeakFlame = 4, VigilBossHitFlame = 10;
        /// <summary>Uma onda nova sai quando a atual acaba ou depois de tanto tempo, o que vier antes.</summary>
        public const double VigilWaveSeconds = 75, VigilDuration = 720, VigilEvacuateSeconds = 20;

        private static readonly MonsterDefinition[] VigilWaveMonsters =
            { MonsterCatalog.HungrySpark, MonsterCatalog.HollowCollier, MonsterCatalog.AshStoker, MonsterCatalog.SlagBrute };

        private bool _vigilActive, _vigilOpenForEntry;
        private int _vigilWave, _vigilFlame;
        private double _vigilEnds, _vigilNextWave, _vigilEvacuateAt = double.NaN;
        private readonly HashSet<int> _vigilMonsters = new HashSet<int>();
        private readonly Dictionary<int, long> _vigilDamage = new Dictionary<int, long>();

        public bool VigilActive => _vigilActive;
        public int VigilWave => _vigilWave;
        public int VigilFlame => _vigilFlame;
        /// <summary>O /warp VIGILIA aceita: do aviso de 30 s até o fim do evento.</summary>
        public bool VigilOpenForEntry => _vigilOpenForEntry || _vigilActive;
        public long VigilContribution(int characterId) => _vigilDamage.TryGetValue(characterId, out var d) ? d : 0;

        private bool HasVigil => _maps.ContainsKey(MapDefinition.VigilId);

        /// <summary>Aviso da agenda: abre a entrada 30 s antes.</summary>
        private void WarnVigil()
        {
            if (!HasVigil || _vigilActive) return;
            _vigilOpenForEntry = true;
            SysAll($"[Evento] A Pira do Santuário está se apagando... a {VigilName} começa em 30 segundos! (nível 150+, /warp VIGILIA)");
        }

        /// <summary>Começa a Vigília agora (agenda ou GM VIGIL).</summary>
        public void StartVigil()
        {
            if (_vigilActive || !HasVigil) return;
            _vigilActive = true; _vigilOpenForEntry = false; _vigilWave = 0; _vigilFlame = VigilFlameMax;
            _vigilDamage.Clear(); _vigilMonsters.Clear(); _vigilEvacuateAt = double.NaN;
            _vigilEnds = _time + VigilDuration;
            SpawnVigilWave(1);
            SysAll($"[Evento] A {VigilName} começou! Defendam a Pira do Santuário (/warp VIGILIA).");
            Broadcast("@EV EVENT;1;" + VigilName);
            PushVigilState();
        }

        private void TickVigil(float dt)
        {
            if (!HasVigil) return;
            if (!double.IsNaN(_vigilEvacuateAt) && _time >= _vigilEvacuateAt) { _vigilEvacuateAt = double.NaN; EvacuateVigil(); }
            if (!_vigilActive) return;
            _vigilMonsters.RemoveWhere(id => !_monsters.ContainsKey(id) || _monsters[id].IsDead);
            if (_time >= _vigilEnds) { EndVigil(false, "o tempo acabou antes do Devorador cair"); return; }
            if (_vigilWave < VigilWaves && (_vigilMonsters.Count == 0 || _time >= _vigilNextWave)) SpawnVigilWave(_vigilWave + 1);
        }

        private void SpawnVigilWave(int wave)
        {
            _vigilWave = wave;
            _vigilNextWave = _time + VigilWaveSeconds;
            var gates = MapDefinition.VigilGates;
            if (wave >= VigilWaves)
            {
                var g0 = gates[0];
                var boss = Spawn(MonsterCatalog.EmberDevourer, MapDefinition.VigilId, g0.x, g0.z);
                March(boss);
                for (int i = 0; i < VigilBossEscorts; i++)
                {
                    var g = gates[i % gates.Length];
                    March(Spawn(VigilWaveMonsters[VigilWaveMonsters.Length - 1], MapDefinition.VigilId, g.x + _rng.Range(-3f, 3f), g.z + _rng.Range(-3f, 3f)));
                }
                SysMap(MapDefinition.VigilId, "[Vigília] O Devorador de Brasas atravessou o portão norte! Derrubem-no antes que ele chegue à Pira.");
            }
            else
            {
                var def = VigilWaveMonsters[wave - 1];
                for (int i = 0; i < VigilWaveSize; i++)
                {
                    var g = gates[i % gates.Length];
                    March(Spawn(def, MapDefinition.VigilId, g.x + _rng.Range(-4f, 4f), g.z + _rng.Range(-4f, 4f)));
                }
                SysMap(MapDefinition.VigilId, $"[Vigília] Onda {wave} de {VigilWaves}: {def.Name} pelos três portões!");
            }
            PushVigilState();
        }

        private void March(Monster m)
        {
            m.Marching = true;
            m.MarchX = MapDefinition.PyreX; m.MarchZ = MapDefinition.PyreZ;
            m.MarchStop = MapDefinition.PyreRadius + m.Def.AttackRange * 0.9f;
            m.WanderRadius = 2;
            _vigilMonsters.Add(m.Id);
        }

        /// <summary>Um monstro em marcha chegou ao alvo (chamado pela IA). Só a Vigília usa marcha hoje.</summary>
        private void OnMarchHit(Monster m)
        {
            if (!_vigilActive || m.MapId != MapDefinition.VigilId) return;
            if (m.Def.Boss)
            {
                _vigilFlame = Math.Max(0, _vigilFlame - VigilBossHitFlame);
                BroadcastNear(m.MapId, m.X, m.Z, $"@EV HIT;{m.Id};0;0;0;0");
            }
            else
            {   // comum: some na Pira (sem exp nem drop)
                _vigilFlame = Math.Max(0, _vigilFlame - VigilLeakFlame);
                _vigilMonsters.Remove(m.Id);
                _monsters.Remove(m.Id);
                BroadcastNear(m.MapId, m.X, m.Z, $"@EV DIE;{m.Id}");
            }
            PushVigilState();
            if (_vigilFlame <= 0) EndVigil(false, "a Pira se apagou");
        }

        /// <summary>Morte de monstro: soma o dano de cada herói nos monstros da Vigília; o Devorador encerra com vitória.</summary>
        private void CountVigilKill(Monster m)
        {
            if (!_vigilActive || !_vigilMonsters.Remove(m.Id)) return;
            foreach (var kv in m.DamageBy)
                _vigilDamage[kv.Key] = (_vigilDamage.TryGetValue(kv.Key, out var d) ? d : 0) + kv.Value;
            if (m.Def == MonsterCatalog.EmberDevourer) EndVigil(true, "");
        }

        private void EndVigil(bool won, string why)
        {
            foreach (var id in _vigilMonsters) _monsters.Remove(id);
            foreach (var m in _monsters.Values.Where(m => m.MapId == MapDefinition.VigilId && m.Temporary).Select(m => m.Id).ToList()) _monsters.Remove(m);
            _vigilMonsters.Clear();
            _vigilActive = false; _vigilOpenForEntry = false;
            Broadcast("@EV EVENT;0;" + VigilName);
            PushVigilState();
            _vigilEvacuateAt = _time + VigilEvacuateSeconds;
            if (!won)
            {
                SysAll($"[Evento] A {VigilName} terminou: {why}. Ninguém foi premiado desta vez.");
                _vigilDamage.Clear();
                return;
            }
            SysRealm($"[Evento] A Pira resistiu com {_vigilFlame}% de chama: o Devorador de Brasas caiu e a {VigilName} terminou em vitória!");
            int place = 0;
            foreach (var kv in _vigilDamage.OrderByDescending(kv => kv.Value))
            {
                var c = CharById(kv.Key);
                if (c == null) continue;            // saiu do jogo antes do fim: sem prêmio
                place++;
                int runes = place == 1 ? 3 : place <= 3 ? 2 : 1;
                long gold = VigilGold(place, _vigilFlame);
                c.Gold += gold;
                Push(c, $"@EV GOLD;{gold}");
                for (int i = 0; i < runes; i++) GiveOrDrop(c, DropSystem.RandomRune(_rng));
                Sys(c, $"Prêmio da {VigilName}: {place}º lugar em dano ({kv.Value:N0}), Pira com {_vigilFlame}%. +{gold:N0} de ouro e {runes} runa(s).");
                LogLine($"vigília: {place}º {c.Name} dano {kv.Value} chama {_vigilFlame} ouro {gold} runas {runes}");
                if (place >= VigilRewardedPlayers) break;
            }
            _vigilDamage.Clear();
        }

        /// <summary>Ouro do prêmio: base pelo lugar × (50% + 50% da chama que sobrou).</summary>
        public static long VigilGold(int place, int flame)
        {
            long baseGold = place == 1 ? 3_500_000 : place <= 3 ? 1_800_000 : 800_000;
            return baseGold * (50 + 50 * Math.Max(0, Math.Min(VigilFlameMax, flame)) / VigilFlameMax) / 100;
        }

        /// <summary>Fim do evento + 20 s: todos no Santuário voltam ao Vale.</summary>
        private void EvacuateVigil()
        {
            var vale = MapOf(MapDefinition.ValeId);
            foreach (var s in Online.ToList())
            {
                var c = s.Character!;
                if (c.MapId != MapDefinition.VigilId) continue;
                Transfer(s, c, vale, vale.RespawnX + _rng.Range(-2f, 2f), vale.RespawnZ + _rng.Range(-2f, 2f));
            }
        }

        /// <summary>Estado da Pira para quem está no Santuário: <c>@EV VIGIL;chama;máx;onda;ondas;ativo</c>.</summary>
        private void PushVigilState()
        {
            string line = $"@EV VIGIL;{_vigilFlame};{VigilFlameMax};{_vigilWave};{VigilWaves};{(_vigilActive ? 1 : 0)}";
            foreach (var s in Online)
                if (s.Character!.MapId == MapDefinition.VigilId) Push(s, line);
        }

        /// <summary>Login dentro do Santuário fora do evento: aparece na vila.</summary>
        private void FixVigilLogin(Character c)
        {
            if (c.MapId == MapDefinition.VigilId && !_vigilActive)
            { c.MapId = MapDefinition.ValeId; c.X = Map.RespawnX; c.Z = Map.RespawnZ; }
        }

        /// <summary>Mensagem de sistema só para quem está num mapa.</summary>
        private void SysMap(int mapId, string text)
        {
            foreach (var s in Online)
                if (s.Character!.MapId == mapId) Sys(s, text);
        }
    }
}
