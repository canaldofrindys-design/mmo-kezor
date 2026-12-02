// Story: production/epics/cerco-ao-castelo/story-011-carga.md (castle-siege.md Acceptance Criteria; ADR-0014 orçamento do tick e banda)
// Cenário "cerco" no próprio processo: o World 0 com 4 lados × 25 heróis brigando no pátio do portão externo, todos à vista uns dos
// outros (pior caso da AOI), 60 s de jogo a 30 Hz. Mede o tick (p99 ≤ 33 ms) e a banda por cliente (média ≤ 32 KB/s).
// Os números da rodada vão para production/qa/evidence/soak-baseline.md (seção do cerco).
#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Server;
using Kezor.Core.Server.Realm;
using Kezor.Core.Time;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class SiegeLoadTests
    {
        private const int Sides = 4, PerSide = 25, Hz = 30, Seconds = 60, WarmupSeconds = 2;
        private const double TickBudgetMs = 33.0, BandwidthBudgetKBps = 32.0;
        private static readonly DateTimeOffset Start = new DateTimeOffset(2026, 12, 12, 21, 0, 0, TimeSpan.FromHours(-3));
        private static readonly string[] Classes = { "GUA", "ARC", "PAT", "LAM", "COM", "INV", "PUN" };
        private static readonly string[] Guilds = { "Ursos", "Lobos", "Corvos", "Raposas" };

        /// <summary>Resultado de uma rodada (impresso no log do teste para a evidência).</summary>
        private sealed class Run
        {
            public double TickP50, TickP99, TickMax, KBpsPerClient, KBpsP99;
            public int Kills, Ticks;
        }

        private static Run Simulate()
        {
            var clock = new FakeClock(Start);
            var w = new GameServer(new SystemRandom(11), options: new ServerOptions
            {
                AllowGm = true, AutosaveSeconds = 0, EventFirstDelay = 99999, Clock = clock, MaxPlayers = 500,
                World = new WorldOptions { MapIds = new[] { MapDefinition.FortressBattleId }, Events = false },
            });
            var rng = new Random(5);
            var heroes = new List<(int Sid, Character C, int Side)>();
            var sides = new List<SiegeSide>();
            int sid = 1;
            for (int side = 0; side < Sides; side++)
            {
                var roster = new List<string>();
                var members = new Dictionary<string, GuildRank>();
                for (int i = 0; i < PerSide; i++)
                {
                    string name = $"{Guilds[side]}{i:00}";
                    w.Handle(sid, $"CREATE {name} {Classes[(side * PerSide + i) % Classes.Length]}");
                    w.Handle(sid, "GM LEVEL 200"); w.Handle(sid, "ADD VIT 400"); w.Handle(sid, "ADD STR 400");
                    var c = w.GetCharacter(sid)!;
                    // todos no pátio do portão externo: cada lado num canto, a 10–20 m uns dos outros
                    c.MapId = MapDefinition.FortressBattleId;
                    c.X = 80 + (side % 2) * 40 + (float)rng.NextDouble() * 6; c.Z = 16 + (side / 2) * 12 + (float)rng.NextDouble() * 6;
                    heroes.Add((sid, c, side));
                    roster.Add(name); members[name] = i == 0 ? GuildRank.Leader : GuildRank.Member;
                    sid++;
                }
                w.GuildDirectory.Set(new GuildView(Guilds[side], members, 0, 0, 0, 1, null));
                sides.Add(new SiegeSide(side, Guilds[side], new[] { Guilds[side] }, side, roster.ToArray(), new[] { roster[0] }));
            }
            w.StartSiegeBattle(new SiegeSetup(Guilds[0], sides.ToArray(), new StructureLevels(0, 0, 0, 0), Start.AddMinutes(10)));
            var gate = w.SiegeField!.All.First(s => s.Kind == StructureKind.Gate).Body;
            foreach (var h in heroes) w.DrainOutbox(h.Sid);

            var ticks = new List<double>();
            var perClientSecond = new List<double>();
            long bytesWindow = 0; int kills = 0;
            float dt = 1f / Hz;
            var sw = new Stopwatch();
            for (int t = 0; t < Hz * Seconds; t++)
            {
                // a cada segundo, cada herói escolhe um alvo: um herói de outro lado (vivo) ou o portão
                if (t % Hz == 0)
                    foreach (var h in heroes)
                    {
                        if (h.C.IsDead) continue;
                        int target = h.Side != 0 && rng.Next(4) == 0 ? gate.Id : heroes[rng.Next(heroes.Count)] is var o && o.Side != h.Side && !o.C.IsDead ? o.C.Id : 0;
                        if (target != 0) w.Handle(h.Sid, $"ATTACK {target}");
                    }
                clock.Advance(TimeSpan.FromSeconds(dt));
                sw.Restart();
                w.Tick(dt);
                sw.Stop();
                bool measured = t >= Hz * WarmupSeconds;
                if (measured) ticks.Add(sw.Elapsed.TotalMilliseconds);
                foreach (var h in heroes)
                {
                    var lines = w.DrainOutbox(h.Sid);
                    if (lines == null) continue;
                    foreach (var l in lines)
                    {
                        if (measured) bytesWindow += Encoding.UTF8.GetByteCount(l) + 1;
                        if (l.StartsWith("@EV DIE;", StringComparison.Ordinal)) kills++;
                    }
                }
                if (measured && (t + 1) % Hz == 0) { perClientSecond.Add(bytesWindow / 1024.0 / heroes.Count); bytesWindow = 0; }
            }
            ticks.Sort(); perClientSecond.Sort();
            double P(List<double> l, double q) => l[Math.Min(l.Count - 1, (int)Math.Ceiling(q * l.Count) - 1)];
            return new Run
            {
                TickP50 = P(ticks, 0.50), TickP99 = P(ticks, 0.99), TickMax = ticks[ticks.Count - 1],
                KBpsPerClient = perClientSecond.Average(), KBpsP99 = P(perClientSecond, 0.99), Kills = kills / heroes.Count, Ticks = ticks.Count,
            };
        }

        [Test]
        [Category("Perf")]
        public void SiegeWith100Heroes_TickAndBandwidthStayInBudget()
        {
            // Arrange + Act
            var r = Simulate();
            TestContext.WriteLine($"cerco 4×25, {Seconds} s a {Hz} Hz: tick p50 {r.TickP50:0.00} ms, p99 {r.TickP99:0.00} ms, máx {r.TickMax:0.00} ms; " +
                                  $"banda por cliente média {r.KBpsPerClient:0.0} KB/s, p99 {r.KBpsP99:0.0} KB/s; mortes vistas por cliente {r.Kills}");

            // Assert
            Assert.Greater(r.Kills, 0, "houve luta de verdade (alguém morreu)");
            Assert.LessOrEqual(r.TickP99, TickBudgetMs, "p99 do tick do World 0 com 100 heróis");
            Assert.LessOrEqual(r.KBpsPerClient, BandwidthBudgetKBps, "banda média por cliente");
        }
    }
}
