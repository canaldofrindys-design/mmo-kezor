using System;
using System.Collections.Generic;
using System.Linq;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.World;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Evento "Fenda da Geada Rubra" na Escarpa (nível 80+): nas meias horas ímpares (agenda, ADR-0013) uma fenda se abre no planalto central.
    /// Saem duas ondas de Estilhaços e depois o Colosso da Geada Rubra. Quem mais causou dano no evento inteiro
    /// ganha prêmio (runas e ouro) direto no inventário, mesmo que não tenha dado o último golpe.
    /// </summary>
    public sealed partial class GameServer
    {
        public const string RiftName = "Fenda da Geada Rubra";
        public const int RiftWaveSize = 8, RiftRewardedPlayers = 5;

        private bool _riftActive;
        private int _riftWave;
        private double _riftEnds;
        private readonly HashSet<int> _riftMonsters = new HashSet<int>();
        private readonly Dictionary<int, long> _riftDamage = new Dictionary<int, long>();

        private double _riftBoardAt;
        private readonly List<KeyValuePair<int, long>> _riftOrder = new List<KeyValuePair<int, long>>();

        public bool RiftActive => _riftActive;
        public int RiftWave => _riftWave;

        private void TickRift(float dt)
        {
            if (!_maps.ContainsKey(MapDefinition.EscarpId)) return;
            if (!_riftActive) return;   // quando abre vem da agenda (TickSchedule) ou do GM
            _riftMonsters.RemoveWhere(id => !_monsters.ContainsKey(id));
            if (_time >= _riftEnds) { EndRift(null); return; }
            if (_time >= _riftBoardAt) { _riftBoardAt = _time + 1.0; SendRiftBoard(); }
            if (_riftMonsters.Count == 0)
            {
                if (_riftWave < 2) SpawnRiftWave(_riftWave + 1);
                else if (_riftWave == 2) SpawnRiftWave(3);
            }
        }

        /// <summary>Abre a fenda agora (GM RIFT ou o relógio do evento).</summary>
        public void StartRift()
        {
            if (_riftActive || !_maps.ContainsKey(MapDefinition.EscarpId)) return;
            _riftActive = true; _riftWave = 0;
            _riftDamage.Clear(); _riftMonsters.Clear();
            _riftEnds = _time + _opt.RiftDuration;
            _riftBoardAt = _time;
            SpawnRiftWave(1);
            SysAll($"[Evento] A {RiftName} se abriu no centro da Escarpa! Feche-a antes que o gelo tome tudo.");
            Broadcast("@EV EVENT;1;" + RiftName);
        }

        private void SpawnRiftWave(int wave)
        {
            _riftWave = wave;
            if (wave >= 3)
            {
                var boss = Spawn(MonsterCatalog.CrimsonFrostColossus, MapDefinition.EscarpId, MapDefinition.RiftX, MapDefinition.RiftZ);
                boss.WanderRadius = 4;
                _riftMonsters.Add(boss.Id);
                SysAll($"[Evento] O {boss.Name} saiu da fenda! Quem mais ferir os inimigos da fenda ganha o prêmio.");
                return;
            }
            for (int i = 0; i < RiftWaveSize; i++)
            {
                float a = i * (float)(Math.PI * 2 / RiftWaveSize) + wave * 0.4f;
                var m = Spawn(MonsterCatalog.RiftShard, MapDefinition.EscarpId,
                    MapDefinition.RiftX + (float)Math.Cos(a) * 6f, MapDefinition.RiftZ + (float)Math.Sin(a) * 6f);
                m.WanderRadius = 6;
                _riftMonsters.Add(m.Id);
            }
            if (wave > 1) SysAll($"[Evento] Segunda onda de Estilhaços saindo da {RiftName}!");
        }

        /// <summary>
        /// Chamado quando um monstro morre: soma o dano de cada jogador nos monstros da fenda. <paramref name="owner"/> é nulo quando
        /// a chaga de um herói que já saiu do jogo dá o golpe final: o Colosso caiu do mesmo jeito.
        /// </summary>
        private void CountRiftKill(Monster m, Character? owner)
        {
            if (!_riftActive || !_riftMonsters.Remove(m.Id)) return;
            foreach (var kv in m.DamageBy)
                _riftDamage[kv.Key] = (_riftDamage.TryGetValue(kv.Key, out var d) ? d : 0) + kv.Value;
            if (m.Def == MonsterCatalog.CrimsonFrostColossus) EndRift(owner, colossusDown: true);
        }

        /// <summary>
        /// Uma vez por segundo, a quem está na Escarpa: onda, o lugar dele no placar, o dano dele, o tempo que falta e quantos estão no placar
        /// (<c>@EV RIFT;onda;lugar;dano;segundos;noPlacar</c>; lugar 0 = ainda sem dano). Só mostra: o prêmio sai do servidor no fim.
        /// </summary>
        private void SendRiftBoard()
        {
            _riftOrder.Clear();
            _riftOrder.AddRange(_riftDamage);
            _riftOrder.Sort((a, b) => b.Value.CompareTo(a.Value));
            int left = Math.Max(0, (int)Math.Ceiling(_riftEnds - _time));
            foreach (var s in _sessions.Values)
            {
                var c = s.Character;
                if (c == null || c.MapId != MapDefinition.EscarpId) continue;
                int place = 0; long dmg = 0;
                for (int i = 0; i < _riftOrder.Count; i++) if (_riftOrder[i].Key == c.Id) { place = i + 1; dmg = _riftOrder[i].Value; break; }
                Push(s, $"@EV RIFT;{_riftWave};{place};{dmg};{left};{_riftOrder.Count}");
            }
        }

        /// <summary>Quanto cada jogador já contribuiu no evento atual (dano em monstros da fenda).</summary>
        public long RiftContribution(int characterId) => _riftDamage.TryGetValue(characterId, out var d) ? d : 0;

        private void EndRift(Character? killer, bool colossusDown = false)
        {
            foreach (var id in _riftMonsters) _monsters.Remove(id);
            _riftMonsters.Clear();
            _riftActive = false; _riftWave = 0;
            Broadcast("@EV EVENT;0;" + RiftName);
            foreach (var s in _sessions.Values) if (s.Character != null && s.Character.MapId == MapDefinition.EscarpId) Push(s, "@EV RIFT;0;0;0;0;0");
            if (!colossusDown)
            {
                SysAll($"[Evento] A {RiftName} se fechou sozinha... ninguém derrotou o Colosso desta vez.");
                _riftDamage.Clear();
                return;
            }
            SysRealm(killer != null ? $"[Evento] {killer.Name} derrubou o Colosso da Geada Rubra! A fenda se fechou."
                : "[Evento] O Colosso da Geada Rubra caiu! A fenda se fechou.");
            int place = 0;
            foreach (var kv in _riftDamage.OrderByDescending(kv => kv.Value))
            {
                var c = CharById(kv.Key);
                if (c == null) continue;            // saiu do jogo antes do fim: sem prêmio
                place++;
                int runes = place == 1 ? 3 : place <= 3 ? 2 : 1;
                long gold = place == 1 ? 3_000_000 : place <= 3 ? 1_500_000 : 700_000;
                c.Gold += gold;
                Push(c, $"@EV GOLD;{gold}");
                for (int i = 0; i < runes; i++) GiveOrDrop(c, DropSystem.RandomRune(_rng));
                Sys(c, $"Prêmio da {RiftName}: {place}º lugar em dano ({kv.Value:N0}). +{gold:N0} de ouro e {runes} runa(s).");
                LogLine($"fenda: {place}º {c.Name} dano {kv.Value} ouro {gold} runas {runes}");
                if (place >= RiftRewardedPlayers) break;
            }
            _riftDamage.Clear();
        }

        /// <summary>Põe o item no inventário; se estiver cheio, deixa no chão aos pés do jogador (reservado para ele).</summary>
        private void GiveOrDrop(Character c, Item it)
        {
            if (c.Inventory.TryAdd(it, out _)) return;
            var g = new GroundItem
            {
                Id = _ids.Next(), Item = it, MapId = c.MapId, X = c.X, Z = c.Z,
                OwnerId = c.Id, OwnerPartyId = 0, ReservedUntil = _time + 120, ExpiresAt = _time + 300
            };
            _ground[g.Id] = g;
            Sys(c, "Inventário cheio: o prêmio ficou no chão aos seus pés.");
        }
    }
}
