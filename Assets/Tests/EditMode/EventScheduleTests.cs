// Stories: production/epics/mapas-e-portais/story-002-eventos-com-horario-fixo.md (agenda, ADR-0013) e story-003-invasao-nivel-20.md
using System;
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Server;
using Kezor.Core.Time;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class EventScheduleTests
    {
        private static GameServer NewServer() =>
            new GameServer(new SystemRandom(5), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999, AutosaveSeconds = 0 });

        private static Character Hero(GameServer gs, int session, int level)
        {
            gs.Handle(session, $"CREATE Inv{session}x{level} GUA");
            if (level > 1) gs.Handle(session, $"GM LEVEL {level}");
            var c = gs.GetCharacter(session)!;
            Assert.AreEqual(level, c.Level);
            return c;
        }

        private static Monster FirstAshling(GameServer gs) =>
            gs.Monsters.Values.First(m => m.Def == MonsterCatalog.Ashling && !m.IsDead);

        [Test]
        public void InvasionMonstersNeedLevelTwenty()
        {
            Assert.AreEqual(20, MonsterCatalog.InvasionMinLevel);
            Assert.AreEqual(20, MonsterCatalog.Ashling.MinAttackerLevel);
            Assert.AreEqual(20, MonsterCatalog.AshHerald.MinAttackerLevel);
            Assert.AreEqual(0, MonsterCatalog.MossSlime.MinAttackerLevel, "monstro comum não tem limite");
        }

        [Test]
        public void LevelNineteenDealsZeroDamageGetsTheMessageAndIsIgnored()
        {
            var gs = NewServer();
            var low = Hero(gs, 1, 19);
            gs.StartInvasionNow();
            var cria = FirstAshling(gs);
            low.X = cria.X + 1.2f; low.Z = cria.Z;
            gs.DrainOutbox(1);
            int hp = cria.Hp;
            StringAssert.StartsWith("OK", gs.Handle(1, $"ATTACK {cria.Id}"));
            for (int i = 0; i < 40; i++) { gs.Tick(0.05f); low.Hp = low.MaxHp; }
            Assert.AreEqual(hp, cria.Hp, "dano 0");
            var outbox = gs.DrainOutbox(1)!;
            Assert.IsTrue(outbox.Any(l => l.Contains("nível 20")), "mensagem de nível mínimo");
            Assert.AreEqual(1, outbox.Count(l => l.Contains("nível 20")), "uma mensagem, não uma por golpe");
            Assert.IsFalse(gs.Monsters.Values.Any(m => m.Def.MinAttackerLevel > 0 && m.TargetId == low.Id), "nenhuma Cria o escolhe como alvo");
        }

        [Test]
        public void LevelTwentyDealsNormalDamageAndIsChosenAsTarget()
        {
            var gs = NewServer();
            var hero = Hero(gs, 1, 20);
            gs.StartInvasionNow();
            var cria = FirstAshling(gs);
            hero.X = cria.X + 1.2f; hero.Z = cria.Z;
            int hp = cria.Hp;
            gs.Handle(1, $"ATTACK {cria.Id}");
            for (int i = 0; i < 80 && cria.Hp == hp; i++) { gs.Tick(0.05f); hero.Hp = hero.MaxHp; }
            Assert.Less(cria.Hp, hp, "nível 20 fere");
            Assert.AreEqual(hero.Id, cria.TargetId);
        }

        [Test]
        public void AreaSkillAndEchoOfALowHeroDoNotHurtInvasionMonsters()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Baixo INV");
            var inv = gs.GetCharacter(1)!;
            gs.Handle(1, "GM LEVEL 19"); gs.Handle(1, "GM SKILLS");
            inv.Stats.Energy = 200; inv.Mp = inv.MaxMp;
            gs.StartInvasionNow();
            var cria = FirstAshling(gs);
            inv.X = cria.X + 2; inv.Z = cria.Z;
            gs.Handle(1, "SKILL 23 0");
            gs.Handle(1, $"ATTACK {cria.Id}");
            for (int i = 0; i < 100; i++) { gs.Tick(0.05f); inv.Hp = inv.MaxHp; }
            Assert.AreEqual(cria.Def.Hp, cria.Hp, "nem o eco do herói 19 fere a Cria");
        }

        [Test]
        public void InvasionWithACriaAliveAtThreeHundredSecondsEndsWithoutWinner()
        {
            var gs = NewServer();
            Hero(gs, 1, 1);
            gs.StartInvasionNow();
            Assert.IsTrue(gs.EventActive);
            gs.DrainOutbox(1);
            for (int i = 0; i < 300 * 20 + 20; i++) gs.Tick(0.05f);
            Assert.IsFalse(gs.EventActive);
            Assert.IsFalse(gs.Monsters.Values.Any(m => m.Def == MonsterCatalog.Ashling || m.Def == MonsterCatalog.AshHerald), "os monstros somem");
            Assert.IsTrue(gs.DrainOutbox(1)!.Any(l => l.Contains("terminou sem vencedor")));
        }
        // ---------------------------------------------------------------- agenda com horário fixo (story 002)

        /// <summary>Hora de Brasília (UTC−3) num dia de dezembro de 2026 (1 = terça, 5 = sábado).</summary>
        private static DateTimeOffset Brt(int day, int hour, int minute, int second = 0) =>
            new DateTimeOffset(2026, 12, day, hour, minute, second, TimeSpan.FromHours(-3)).ToUniversalTime();

        private static GameServer ScheduledServer(FakeClock clock) =>
            new GameServer(new SystemRandom(5), options: new ServerOptions { AllowGm = true, AutosaveSeconds = 0, Clock = clock });

        /// <summary>Anda o relógio e o tick juntos (passos de 0,5 s).</summary>
        private static void Run(GameServer gs, FakeClock clock, double seconds)
        {
            for (double t = 0; t < seconds - 1e-6; t += 0.5) { clock.Advance(TimeSpan.FromSeconds(0.5)); gs.Tick(0.5f); }
        }

        private static EventSchedule DefaultSchedule()
        {
            var zone = ServerZone.Resolve();
            return EventSchedule.Default(zone, new SiegeCalendar(zone));
        }

        [Test]
        public void IntervalOptionsAreGone()
        {
            Assert.IsNull(typeof(ServerOptions).GetField("EventInterval"));
            Assert.IsNull(typeof(ServerOptions).GetField("RiftInterval"));
            Assert.IsNull(typeof(ServerOptions).GetField("RiftFirstDelay"));
        }

        [Test]
        public void ServerZoneIsBrasilia()
        {
            Assert.AreEqual(TimeSpan.FromHours(-3), ServerZone.Resolve().GetUtcOffset(Brt(1, 12, 0)));
        }

        [Test]
        public void InvasionWarnsAtThirteenFiftyNineThirtyAndStartsAtFourteen()
        {
            var clock = new FakeClock(Brt(1, 13, 59, 0));
            var gs = ScheduledServer(clock);
            Hero(gs, 1, 20);
            gs.DrainOutbox(1);
            Run(gs, clock, 29.5);                                                 // 13:59:29,5
            Assert.IsFalse(gs.DrainOutbox(1)!.Any(l => l.Contains("começa em 30 segundos")));
            Run(gs, clock, 0.5);                                                  // 13:59:30
            var warn = gs.DrainOutbox(1)!;
            Assert.IsTrue(warn.Any(l => l.Contains("Invasão das Cinzas começa em 30 segundos") && l.Contains("nível 20+")));
            Run(gs, clock, 29.5);
            Assert.IsFalse(gs.EventActive, "ainda não são 14:00");
            Run(gs, clock, 0.5);                                                  // 14:00:00
            Assert.IsTrue(gs.EventActive);
            var herald = gs.Monsters.Values.Single(m => m.Def == MonsterCatalog.AshHerald);
            Assert.AreEqual(gs.Map.SafeX, herald.SpawnX, 0.01f);                         // no caminho do sul, fora da clareira
            Assert.AreEqual(gs.Map.SafeZ - gs.Map.SafeRadius - 10f, herald.SpawnZ, 0.1f);
            Assert.AreEqual(8, gs.Monsters.Values.Count(m => m.Def == MonsterCatalog.Ashling));
        }

        [Test]
        public void RiftWarnsWithWarpAtFifteenTwentyNineThirtyAndOpensAtFifteenThirty()
        {
            var clock = new FakeClock(Brt(1, 15, 29, 0));
            var gs = ScheduledServer(clock);
            Hero(gs, 1, 1);
            gs.DrainOutbox(1);
            Run(gs, clock, 30);                                                   // 15:29:30
            Assert.IsTrue(gs.DrainOutbox(1)!.Any(l => l.Contains("se abre em 30 segundos") && l.Contains("/warp ESCARPA")));
            Assert.IsFalse(gs.RiftActive);
            Run(gs, clock, 30);                                                   // 15:30:00
            Assert.IsTrue(gs.RiftActive);
            Assert.AreEqual(1, gs.RiftWave);
            Assert.AreEqual(GameServer.RiftWaveSize, gs.Monsters.Values.Count(m => m.Def == MonsterCatalog.RiftShard && !m.IsDead));
        }

        [Test]
        public void NoInvasionAtSaturdayTwentyOneButOnOtherDays()
        {
            var s = DefaultSchedule();
            bool StartsAt(DateTimeOffset at) => s.Due(at.AddSeconds(-1), at).Any(o => o.EventId == EventSchedule.Invasion && !o.IsWarning);
            bool WarnsAt(DateTimeOffset at) => s.Due(at.AddSeconds(-1), at).Any(o => o.EventId == EventSchedule.Invasion && o.IsWarning);
            Assert.IsFalse(StartsAt(Brt(5, 21, 0)), "sábado 21:00: hora da batalha do cerco");
            Assert.IsFalse(WarnsAt(Brt(5, 20, 59, 30)), "nem o aviso");
            Assert.IsTrue(StartsAt(Brt(5, 20, 0)));
            Assert.IsTrue(StartsAt(Brt(5, 22, 0)));
            for (int day = 1; day <= 4; day++) Assert.IsTrue(StartsAt(Brt(day, 21, 0)), $"dia {day}");
            Assert.IsTrue(StartsAt(Brt(6, 21, 0)), "domingo");

            // no servidor também
            var clock = new FakeClock(Brt(5, 20, 59, 0));
            var gs = ScheduledServer(clock);
            Run(gs, clock, 90);
            Assert.IsFalse(gs.EventActive);
        }

        [Test]
        public void StartingAtFourteenOhTenSkipsTheFourteenInvasionAndTheNextIsFifteen()
        {
            var clock = new FakeClock(Brt(1, 14, 0, 10));
            var gs = ScheduledServer(clock);
            Run(gs, clock, 60);
            Assert.IsFalse(gs.EventActive, "o das 14:00 já passou quando ligou");
            Assert.AreEqual(Brt(1, 15, 0), gs.NextEventStart(EventSchedule.Invasion));
            clock.Set(Brt(1, 14, 59, 50));
            Run(gs, clock, 10);
            Assert.IsTrue(gs.EventActive, "15:00 começa");
        }

        [Test]
        public void RiftSlotsAreOddHalfHoursTwelveTimesADay()
        {
            var s = DefaultSchedule();
            var day = s.Due(Brt(2, 0, 0), Brt(3, 0, 0)).Where(o => o.EventId == EventSchedule.Rift && !o.IsWarning).ToList();
            Assert.AreEqual(12, day.Count);
            Assert.AreEqual(Brt(2, 1, 30), day.First().StartUtc);
            Assert.AreEqual(Brt(2, 23, 30), day.Last().StartUtc);
            Assert.AreEqual(24, s.Due(Brt(2, 0, 0), Brt(3, 0, 0)).Count(o => o.EventId == EventSchedule.Invasion && !o.IsWarning));
        }

        [Test]
        public void CursorNeverRepeatsWhenTheClockGoesBackAndCatchesUpOnlyTheLastAfterAJump()
        {
            var s = DefaultSchedule();
            var cur = new ScheduleCursor(Brt(1, 13, 59, 50));
            Assert.AreEqual(1, cur.Advance(s, Brt(1, 14, 0, 0)).Count(o => !o.IsWarning));
            Assert.IsEmpty(cur.Advance(s, Brt(1, 13, 59, 55)), "relógio voltou (NTP): nada");
            Assert.IsEmpty(cur.Advance(s, Brt(1, 14, 0, 0)), "14:00 não dispara de novo");

            // pulo de 3 h: só o último horário de cada evento dentro dos 120 s finais
            var jump = cur.Advance(s, Brt(1, 17, 0, 30), msg => { });
            Assert.AreEqual(1, jump.Count, "só a Invasão das 17:00 (a Fenda das 15:30 ficou para trás)");
            Assert.AreEqual(Brt(1, 17, 0), jump[0].StartUtc);

            // aviso e início no mesmo passo: só o início
            var both = new ScheduleCursor(Brt(1, 17, 59, 0)).Advance(s, Brt(1, 18, 0, 0));
            Assert.AreEqual(1, both.Count);
            Assert.IsFalse(both[0].IsWarning);
        }

        [Test]
        public void SiegeCalendarPhasesFollowTheWeek()
        {
            var cal = new SiegeCalendar(ServerZone.Resolve());
            Assert.AreEqual(SiegePhase.Registration, cal.PhaseAt(Brt(6, 0, 0)));        // domingo
            Assert.AreEqual(SiegePhase.Insignias, cal.PhaseAt(Brt(1, 10, 0)));          // terça
            Assert.AreEqual(SiegePhase.Closed, cal.PhaseAt(Brt(2, 10, 0)));             // quarta
            Assert.AreEqual(SiegePhase.Closed, cal.PhaseAt(Brt(3, 11, 59)));
            Assert.AreEqual(SiegePhase.Preparation, cal.PhaseAt(Brt(3, 12, 0)));        // quinta 12:00
            Assert.AreEqual(SiegePhase.Battle, cal.PhaseAt(Brt(5, 21, 0)));
            Assert.AreEqual(SiegePhase.Aftermath, cal.PhaseAt(Brt(5, 21, 10)));
            Assert.AreEqual(SiegePhase.Closed, cal.PhaseAt(Brt(5, 21, 15)));
            Assert.IsTrue(cal.LocksActive(Brt(5, 21, 9)));
            Assert.IsFalse(cal.LocksActive(Brt(5, 21, 10)));
            Assert.AreEqual(Brt(5, 21, 0), cal.BattleStart(Brt(1, 9, 0)));
            Assert.AreEqual(Brt(3, 12, 0), cal.NextChange(Brt(2, 10, 0)));
            Assert.AreEqual("2026-W49", cal.WeekKey(Brt(1, 9, 0)));
        }

        [Test]
        public void GmEventStillOpensTheInvasionAndTheScheduleSkipsWhileItIsOpen()
        {
            var clock = new FakeClock(Brt(1, 13, 58, 0));
            var gs = ScheduledServer(clock);
            Hero(gs, 1, 20);
            StringAssert.StartsWith("OK", gs.Handle(1, "GM EVENT"));
            Assert.IsTrue(gs.EventActive);
            int monsters = gs.Monsters.Values.Count(m => m.Def == MonsterCatalog.Ashling);
            Run(gs, clock, 130);                                                  // passa das 14:00 com a do GM aberta
            Assert.AreEqual(monsters, gs.Monsters.Values.Count(m => m.Def == MonsterCatalog.Ashling), "não abriu outra por cima");
        }
    }
}
