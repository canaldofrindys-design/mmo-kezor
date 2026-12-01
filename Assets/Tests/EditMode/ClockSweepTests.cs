// Story: production/epics/rede-protocolo-tick/story-008-relogio-varredura-e-ban.md (ADR-0013)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Kezor.Core;
using Kezor.Core.Server;
using Kezor.Core.Time;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class ClockSweepTests
    {
        /// <summary>
        /// Onde o relógio do sistema ainda pode ser lido: o próprio <c>SystemClock</c> e a E/S, que mede prazo de socket e de disco
        /// (inatividade, flood, espera da fila de gravação, nome único de arquivo), não horário de jogo. Recomendação aplicada.
        /// </summary>
        private static readonly string[] Allowed =
        {
            "Time/Clock.cs", "Server/TcpServerHost.cs", "Server/Persistence/PendingStore.cs", "Server/Persistence/PersistenceWriter.cs",
        };

        private static string? CoreDir()
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
                for (var d = new DirectoryInfo(start); d != null; d = d.Parent)
                {
                    var core = Path.Combine(d.FullName, "Assets", "Scripts", "Core");
                    if (Directory.Exists(core)) return core;
                }
            return null;
        }

        [Test]
        public void NoWallClockReadsInTheCoreOutsideTheClock()
        {
            var core = CoreDir();
            if (core == null) Assert.Ignore("código-fonte do Core não encontrado a partir da pasta do teste");
            var forbidden = new Regex(@"\bDateTime\.(Now|UtcNow|Today)\b|\bDateTimeOffset\.(Now|UtcNow)\b|\bTimeZoneInfo\.Local\b|\.ToLocalTime\(\)");
            var offenders = new List<string>();
            foreach (var f in Directory.GetFiles(core!, "*.cs", SearchOption.AllDirectories))
            {
                var rel = f.Substring(core!.Length + 1).Replace('\\', '/');
                if (Allowed.Contains(rel)) continue;
                var lines = File.ReadAllLines(f);
                for (int i = 0; i < lines.Length; i++)
                {
                    var code = lines[i];
                    int cmt = code.IndexOf("//", StringComparison.Ordinal);
                    if (cmt >= 0) code = code.Substring(0, cmt);
                    if (forbidden.IsMatch(code)) offenders.Add($"{rel}:{i + 1}");
                }
            }
            Assert.IsEmpty(offenders, "hora de parede só pelo IClock (ADR-0013): " + string.Join(", ", offenders));
        }

        [Test]
        public void BanForOneDayEndsAfterTwentyFourHoursOnTheServerClock()
        {
            var dir = Path.Combine(Path.GetTempPath(), "kezor-ban-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var clock = new FakeClock(new DateTimeOffset(2026, 12, 1, 15, 0, 0, TimeSpan.Zero));
                var gs = new GameServer(new SystemRandom(7), new JsonFileRepository(dir),
                    new ServerOptions { RequireAccounts = true, PasswordIterations = 1000, EventFirstDelay = 99999, AutosaveSeconds = 0, Clock = clock });
                gs.Connect(1);
                StringAssert.StartsWith("OK", gs.Handle(1, "REGISTER alvo senha123"));
                gs.Disconnect(1);
                StringAssert.StartsWith("OK", gs.AdminBan("alvo", 1, "teste", "console"));

                gs.Connect(2);
                StringAssert.Contains("banida", gs.Handle(2, "AUTH alvo senha123"));
                gs.Disconnect(2);

                clock.Advance(TimeSpan.FromHours(24) - TimeSpan.FromSeconds(1));
                gs.Connect(3);
                StringAssert.Contains("banida", gs.Handle(3, "AUTH alvo senha123"), "ainda falta 1 s");
                gs.Disconnect(3);

                clock.Advance(TimeSpan.FromSeconds(2));
                gs.Connect(4);
                StringAssert.StartsWith("OK", gs.Handle(4, "AUTH alvo senha123"), "24 h + 1 s depois, entra");
            }
            finally { Directory.Delete(dir, true); }
        }

        [Test]
        public void PermanentBanIgnoresTheClock()
        {
            var dir = Path.Combine(Path.GetTempPath(), "kezor-ban-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var clock = new FakeClock(new DateTimeOffset(2026, 12, 1, 15, 0, 0, TimeSpan.Zero));
                var gs = new GameServer(new SystemRandom(7), new JsonFileRepository(dir),
                    new ServerOptions { RequireAccounts = true, PasswordIterations = 1000, EventFirstDelay = 99999, AutosaveSeconds = 0, Clock = clock });
                gs.Connect(1);
                gs.Handle(1, "REGISTER perm senha123");
                gs.Disconnect(1);
                gs.AdminBan("perm", 0, "", "console");
                clock.Advance(TimeSpan.FromDays(3650));
                gs.Connect(2);
                StringAssert.Contains("para sempre", gs.Handle(2, "AUTH perm senha123"));
            }
            finally { Directory.Delete(dir, true); }
        }

        [Test]
        public void UnknownTimeZoneFallsBackToMinusThreeWithAWarning()
        {
            var log = new List<string>();
            var z = ServerZone.ResolveFrom(log.Add, "Nada/Nenhum", "Tambem/Nao");
            Assert.AreEqual(TimeSpan.FromHours(-3), z.BaseUtcOffset);
            Assert.IsTrue(log.Any(l => l.Contains("não encontrado") && l.Contains("−03:00")));
        }

        [Test]
        public void GmEventAtThirteenFiftyEightSkipsTheFourteenOClockSlotWithALog()
        {
            var clock = new FakeClock(new DateTimeOffset(2026, 12, 1, 13, 58, 0, TimeSpan.FromHours(-3)).ToUniversalTime());
            var log = new List<string>();
            var gs = new GameServer(new SystemRandom(5), options: new ServerOptions { AllowGm = true, AutosaveSeconds = 0, Clock = clock, Log = log.Add });
            gs.Tick(0.1f);
            gs.StartInvasionNow();
            Assert.IsTrue(gs.EventActive);
            int herald = gs.Monsters.Values.Count(m => m.Def == Kezor.Core.World.MonsterCatalog.AshHerald);
            for (int i = 0; i < 260; i++) { clock.Advance(TimeSpan.FromSeconds(0.5)); gs.Tick(0.1f); }   // até 14:00:10
            Assert.IsTrue(log.Any(l => l.Contains("Invasão já aberta, horário pulado")), "o horário das 14:00 é pulado com log");
            Assert.AreEqual(herald, gs.Monsters.Values.Count(m => m.Def == Kezor.Core.World.MonsterCatalog.AshHerald), "não abriu uma segunda Invasão");
        }

        [Test]
        public void ClockGoingBackDoesNotFireTheSameSlotAgain()
        {
            var clock = new FakeClock(new DateTimeOffset(2026, 12, 1, 17, 59, 50, TimeSpan.FromHours(-3)).ToUniversalTime());
            var gs = new GameServer(new SystemRandom(5), options: new ServerOptions { AllowGm = true, AutosaveSeconds = 0, Clock = clock });
            for (int i = 0; i < 30; i++) { clock.Advance(TimeSpan.FromSeconds(0.5)); gs.Tick(0.1f); }   // 18:00:05
            Assert.IsTrue(gs.EventActive);
            for (int i = 0; i < 3010 && gs.EventActive; i++) { clock.Advance(TimeSpan.FromSeconds(0.1)); gs.Tick(0.1f); }   // 300 s de jogo
            Assert.IsFalse(gs.EventActive, "a Invasão terminou sem vencedor (~18:05)");
            clock.Set(clock.UtcNow - TimeSpan.FromMinutes(6));                                        // ~17:59
            for (int i = 0; i < 1000; i++) { clock.Advance(TimeSpan.FromSeconds(0.1)); gs.Tick(0.1f); } // passa de novo pelas 18:00
            Assert.IsFalse(gs.EventActive, "a Invasão das 18:00 não dispara de novo");
        }
    }
}
