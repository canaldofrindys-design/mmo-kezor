using System.Linq;
using Kezor.Core;
using Kezor.Core.Server;
using Kezor.Core.Time;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>Vigília da Chama (design/gdd/event-vigil.md): Santuário só no evento, marcha até a Pira, chama, ondas e prêmio.</summary>
    public class VigilTests
    {
        private static GameServer NewServer(FakeClock? clock = null) =>
            new GameServer(new SystemRandom(5), options: clock == null ? new ServerOptions { AllowGm = true, EventFirstDelay = 99999 }
                                                                       : new ServerOptions { AllowGm = true, Clock = clock });

        private static bool IsVigil(Monster m) => m.MapId == MapDefinition.VigilId && m.Marching;

        [Test]
        public void SanctumIsAnEventOnlyMapWithThePyreInTheMiddle()
        {
            var m = MapDefinition.VigilSanctum();
            Assert.IsTrue(m.EventOnly);
            Assert.AreEqual(150, m.MinLevel);
            Assert.AreEqual(0, m.WarpCost, "entrar na Vigília é de graça");
            Assert.IsTrue(m.IsBlocked(MapDefinition.PyreX, MapDefinition.PyreZ), "a Pira é sólida");
            Assert.IsFalse(m.InSafeZone(m.RespawnX, m.RespawnZ), "sem área segura: os monstros alcançam todo o Santuário");
            foreach (var (x, z) in MapDefinition.VigilGates)
                Assert.IsTrue(m.LineClear(x, z, MapDefinition.PyreX + (x - MapDefinition.PyreX) * 0.2f, MapDefinition.PyreZ + (z - MapDefinition.PyreZ) * 0.2f), $"portão ({x},{z}) tem caminho até a Pira");
            Assert.IsTrue(m.Portals.Any(p => p.TargetMap == MapDefinition.ValeId), "portal de volta ao Vale");
        }

        [Test]
        public void WarpIsClosedOutsideTheEventAndOpenDuringIt()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Vela GUA");
            var c = gs.GetCharacter(1)!;
            gs.Handle(1, "GM LEVEL 170");
            StringAssert.StartsWith("ERR", gs.Handle(1, "WARP VIGILIA"), "fora do horário o Santuário está fechado");
            StringAssert.StartsWith("OK", gs.Handle(1, "GM VIGIL"));
            Assert.IsTrue(gs.VigilActive);
            StringAssert.StartsWith("OK", gs.Handle(1, "WARP VIGILIA"));
            Assert.AreEqual(MapDefinition.VigilId, c.MapId);
            StringAssert.StartsWith("ERR", gs.Handle(1, "GM VIGIL"), "não abre duas vezes");
        }

        [Test]
        public void FirstWaveMarchesToThePyreAndBurnsTheFlame()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Guarda GUA");
            gs.Handle(1, "GM LEVEL 170");
            gs.Handle(1, "GM VIGIL");
            var wave = gs.Monsters.Values.Where(IsVigil).ToList();
            Assert.AreEqual(GameServer.VigilWaveSize, wave.Count);
            Assert.IsTrue(wave.All(m => m.Def == MonsterCatalog.HungrySpark && m.Temporary));
            Assert.AreEqual(GameServer.VigilFlameMax, gs.VigilFlame);
            for (int i = 0; i < 900 && gs.VigilFlame == GameServer.VigilFlameMax; i++) gs.Tick(0.1f);   // o herói ficou no Vale
            Assert.Less(gs.VigilFlame, GameServer.VigilFlameMax, "os monstros chegaram à Pira");
            Assert.AreEqual(0, (GameServer.VigilFlameMax - gs.VigilFlame) % GameServer.VigilLeakFlame, "cada um que chega tira a mesma chama");
            Assert.Less(wave.Count(m => gs.Monsters.ContainsKey(m.Id)), wave.Count, "quem chega se joga na Pira e some");
        }

        [Test]
        public void FlameAtZeroEndsInDefeatAndEvacuatesTheSanctum()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Tocha GUA");
            var c = gs.GetCharacter(1)!;
            gs.Handle(1, "GM LEVEL 170");
            gs.Handle(1, "GM VIGIL");
            gs.Handle(1, "WARP VIGILIA");
            c.X = 14; c.Z = 72;   // canto noroeste, longe do caminho das ondas
            long gold = c.Gold;
            for (int i = 0; i < 6000 && gs.VigilActive; i++) { c.Hp = c.MaxHp; c.X = 14; c.Z = 72; gs.Tick(0.1f); }
            Assert.IsFalse(gs.VigilActive);
            Assert.AreEqual(0, gs.VigilFlame, "sem defesa a Pira se apaga");
            Assert.IsFalse(gs.Monsters.Values.Any(m => m.MapId == MapDefinition.VigilId && m.Temporary), "os monstros somem no fim");
            Assert.AreEqual(gold, c.Gold, "derrota não premia");
            for (int i = 0; i < 250; i++) gs.Tick(0.1f);
            Assert.AreEqual(MapDefinition.ValeId, c.MapId, "20 s depois do fim todos voltam ao Vale");
        }

        [Test]
        public void KillingTheDevourerWinsAndPaysByDamageAndFlame()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Chama GUA");
            var c = gs.GetCharacter(1)!;
            gs.Handle(1, "GM LEVEL 400");
            StringAssert.StartsWith("OK", gs.Handle(1, "ADD VIT 1500"));
            gs.Handle(1, "GM VIGIL");
            gs.Handle(1, "WARP VIGILIA");
            for (int wave = 1; wave <= GameServer.VigilWaves && gs.VigilActive; wave++)
            {
                Assert.AreEqual(wave, gs.VigilWave);
                foreach (var m in gs.Monsters.Values.Where(IsVigil).ToList())
                {
                    for (int i = 0; i < 400 && gs.Monsters.ContainsKey(m.Id) && !m.IsDead; i++)
                    {
                        c.Hp = c.MaxHp; c.Mp = c.MaxMp; c.X = m.X + 1; c.Z = m.Z;
                        foreach (var o in gs.Monsters.Values.Where(IsVigil)) if (o != m) { o.X = o.SpawnX; o.Z = o.SpawnZ; o.Path = null; }   // os outros defensores seguram o resto
                        if (m.Hp > 50) m.Hp = 50;
                        gs.Handle(1, $"ATTACK {m.Id}");
                        gs.Tick(0.1f);
                    }
                    if (!gs.VigilActive) break;
                }
                if (gs.VigilActive) gs.Tick(0.1f);   // onda limpa: a próxima sai no tick seguinte
            }
            Assert.IsFalse(gs.VigilActive, "o Devorador caiu e o evento acabou");
            Assert.Greater(gs.VigilFlame, 0);
            Assert.GreaterOrEqual(c.Runes(), 3, "1º lugar leva 3 runas");
        }

        [Test]
        public void GoldScalesWithPlaceAndRemainingFlame()
        {
            Assert.AreEqual(3_500_000, GameServer.VigilGold(1, 100));
            Assert.AreEqual(1_750_000, GameServer.VigilGold(1, 0));
            Assert.AreEqual(1_350_000, GameServer.VigilGold(2, 50));
            Assert.AreEqual(800_000, GameServer.VigilGold(5, 100));
            Assert.Greater(GameServer.VigilGold(1, 40), GameServer.VigilGold(2, 100), "com 40% de chama o 1º lugar ainda ganha mais que o 2º com a Pira cheia");
        }

        [Test]
        public void ScheduleOpensOnEvenHoursAtQuarterToWithWarning()
        {
            var clock = new FakeClock(new System.DateTimeOffset(2026, 12, 1, 4, 44, 0, System.TimeSpan.Zero));   // 01:44 em Brasília (hora ímpar)
            var gs = NewServer(clock);
            gs.Handle(1, "CREATE Agenda GUA");
            gs.Handle(1, "GM LEVEL 170");
            for (int i = 0; i < 1300; i++) { clock.Advance(System.TimeSpan.FromSeconds(0.1)); gs.Tick(0.1f); }
            Assert.IsFalse(gs.VigilActive, "hora ímpar: sem Vigília");
            clock.Set(new System.DateTimeOffset(2026, 12, 1, 5, 44, 20, System.TimeSpan.Zero));   // 02:44:20 em Brasília
            for (int i = 0; i < 150; i++) { clock.Advance(System.TimeSpan.FromSeconds(0.1)); gs.Tick(0.1f); }
            Assert.IsFalse(gs.VigilActive);
            Assert.IsTrue(gs.VigilOpenForEntry, "o aviso de 30 s já abre a entrada");
            StringAssert.StartsWith("OK", gs.Handle(1, "WARP VIGILIA"));
            for (int i = 0; i < 300; i++) { clock.Advance(System.TimeSpan.FromSeconds(0.1)); gs.Tick(0.1f); }
            Assert.IsTrue(gs.VigilActive, "02:45 em Brasília: a Vigília começa");
        }

        [Test]
        public void ClientReadsThePyreState()
        {
            var view = new Kezor.Core.Net.ClientState();
            view.Process("@EV VIGIL;76;100;3;5;1");
            Assert.AreEqual(76, view.VigilFlame); Assert.AreEqual(100, view.VigilFlameMax);
            Assert.AreEqual(3, view.VigilWave); Assert.AreEqual(5, view.VigilWaves);
            Assert.IsTrue(view.VigilActive);
            view.Process("@EV VIGIL;0;100;5;5;0");
            Assert.IsFalse(view.VigilActive);
            view.Process("@EV VIGIL;1");   // linha truncada: ignora
            Assert.AreEqual(0, view.VigilFlame);
        }

        [Test]
        public void LoginInsideTheSanctumOutsideTheEventLandsInTheVale()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Sombra GUA");
            var c = gs.GetCharacter(1)!;
            c.MapId = MapDefinition.VigilId;
            gs.Disconnect(1);
            StringAssert.StartsWith("OK", gs.Handle(2, "LOGIN Sombra"));
            Assert.AreEqual(MapDefinition.ValeId, gs.GetCharacter(2)!.MapId);
        }
    }
}
