// Story: production/epics/cerco-ao-castelo/story-001-estado-do-castelo-e-fases.md (ADR-0015 Decisões 4, 9 e 11; ADR-0013 Decisão 4)
// O Realm guarda o castelo em realm:cerco, acompanha a fase da semana pelo relógio (sem voltar quando o relógio volta), avisa
// todos os canais e tira o castelo da dona que se dissolve. SIEGE INFO mostra fase, dona e próxima fase em horário de Brasília.
#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Server;
using Kezor.Core.Server.Realm;
using Kezor.Core.Time;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class SiegeStateTests
    {
        /// <summary>Hora de Brasília (UTC−3) num dia de dezembro de 2026 (1 = terça, 3 = quinta, 5 = sábado, 6 = domingo).</summary>
        private static DateTimeOffset Brt(int day, int hour, int minute) =>
            new DateTimeOffset(2026, 12, day, hour, minute, 0, TimeSpan.FromHours(-3)).ToUniversalTime();

        /// <summary>Heróis em memória que também guardam o estado do Realm e contam as gravações do castelo.</summary>
        private sealed class StateRepo : ICharacterRepository, IRealmStateRepository
        {
            private readonly InMemoryCharacterRepository _chars = new InMemoryCharacterRepository();
            public readonly InMemoryRealmStateRepository State = new InMemoryRealmStateRepository();
            public int Saves;
            public Character? Load(string name) => _chars.Load(name);
            public void Save(Character c) => _chars.Save(c);
            public void Delete(string name) => _chars.Delete(name);
            public string? LoadRealmState(string key) => State.LoadRealmState(key);
            public void SaveRealmState(string key, string json) { Saves++; State.SaveRealmState(key, json); }

            public CastleState Saved() => CastleState.FromJson((IDictionary<string, object?>)MiniJson.Read(State.LoadRealmState(CastleState.Key)!)!);
        }

        private static string CastleJson(string? owner, int tax, int gateHp) =>
            MiniJson.Write(new CastleState { Owner = owner, TaxPercent = tax, GateHp = gateHp, StatueDefense = 1 }.ToJson(), pretty: false);

        private sealed class Setup
        {
            public readonly FakeClock Clock;
            public readonly StateRepo Repo = new StateRepo();
            public readonly InMemoryGuildRepository Guilds = new InMemoryGuildRepository();
            public readonly GameServer W1, W2;
            public readonly Realm Realm;

            public Setup(DateTimeOffset start, string? castleJson = null, params (string Guild, string Leader)[] guilds)
            {
                Clock = new FakeClock(start);
                if (castleJson != null) Repo.State.SaveRealmState(CastleState.Key, castleJson);
                foreach (var (g, leader) in guilds)
                {
                    var guild = new Guild { Name = g, Created = start.UtcDateTime };
                    guild.AddMember(leader, GuildRank.Leader, start.UtcDateTime);
                    Guilds.SaveGuild(guild);
                }
                W1 = new GameServer(new SystemRandom(1), Repo, Opt(1), null, Guilds);
                W2 = new GameServer(new SystemRandom(2), Repo, Opt(2), null, Guilds);
                Realm = new RealmBuilder().WithClock(Clock).AddWorld(W1).AddWorld(W2).Build();
                W1.AttachRealm(Realm); W2.AttachRealm(Realm);
                Round();
            }

            private ServerOptions Opt(int channel) =>
                new ServerOptions { AllowGm = true, EventFirstDelay = 99999, AutosaveSeconds = 0, Channel = channel, Clock = Clock };

            /// <summary>Um passo do Realm (com o tempo de jogo, que confere a fase) e um tick de cada canal.</summary>
            public void Round() { Realm.Pump(); Realm.AdvanceGuildTime(0.1); W1.Tick(0f); W2.Tick(0f); }

            public string Ask(GameServer w, int session, string line)
            {
                var r = w.Handle(session, line);
                if (!ReferenceEquals(r, GameServer.Deferred)) { Round(); return r; }
                var sw = Stopwatch.StartNew();
                while (sw.ElapsedMilliseconds < 5000)
                {
                    Round();
                    var o = w.DrainOutbox(session);
                    var answer = o?.FirstOrDefault(l => !l.StartsWith("@"));
                    if (answer != null) return answer;
                    Thread.Sleep(1);
                }
                Assert.Fail("sem resposta para " + line); return "";
            }
        }

        [Test]
        public void Attach_LoadsTheCastleAndEveryChannelGetsPhaseAndCastle()
        {
            // Arrange: castelo gravado da guilda Lobos, imposto 4%, portão vida 2; terça 12:00 (Insígnias)
            var t = new Setup(Brt(1, 12, 0), CastleJson("Lobos", 4, 2), ("Lobos", "Ana"));

            // Assert: o Realm carregou e os dois canais têm a cópia antes de abrir a porta
            Assert.AreEqual("Lobos", t.Realm.Castle.Owner);
            Assert.AreEqual(2, t.Realm.Castle.GateHp);
            Assert.AreEqual(SiegePhase.Insignias, t.Realm.SiegePhase);
            foreach (var w in new[] { t.W1, t.W2 })
            {
                Assert.AreEqual("Lobos", w.Castle.Owner);
                Assert.AreEqual(4, w.Castle.TaxPercent);
                Assert.AreEqual(1, w.Castle.StatueDefense);
                Assert.AreEqual(SiegePhase.Insignias, w.SiegePhaseNow);
                Assert.IsFalse(w.SiegeLocksActive);
            }
            Assert.AreEqual(0, t.Repo.Saves, "carregar não grava");
        }

        [Test]
        public void Phase_ChangesOnTheClock_ReachesBothChannels_AndNeverGoesBack()
        {
            var t = new Setup(Brt(1, 23, 59));
            Assert.AreEqual(SiegePhase.Insignias, t.W2.SiegePhaseNow);

            // Act: quarta 00:00 → Fechado
            t.Clock.Set(Brt(2, 0, 0)); t.Round();
            Assert.AreEqual(SiegePhase.Closed, t.W1.SiegePhaseNow);
            Assert.AreEqual(SiegePhase.Closed, t.W2.SiegePhaseNow);

            // Act: o relógio volta 1 minuto (acerto de NTP): a fase não desfaz
            t.Clock.Set(Brt(1, 23, 59)); t.Round();
            Assert.AreEqual(SiegePhase.Closed, t.Realm.SiegePhase);
            Assert.AreEqual(SiegePhase.Closed, t.W1.SiegePhaseNow);

            // Act: quinta 12:00 → Preparação, com as travas de guilda
            t.Clock.Set(Brt(3, 12, 0)); t.Round();
            Assert.AreEqual(SiegePhase.Preparation, t.W1.SiegePhaseNow);
            Assert.IsTrue(t.W1.SiegeLocksActive);
            Assert.IsTrue(t.W2.SiegeLocksActive);

            // Act: sábado 21:00 → Batalha; 21:15 → Fechado, sem travas
            t.Clock.Set(Brt(5, 21, 0)); t.Round();
            Assert.AreEqual(SiegePhase.Battle, t.W2.SiegePhaseNow);
            t.Clock.Set(Brt(5, 21, 15)); t.Round();
            Assert.AreEqual(SiegePhase.Closed, t.W2.SiegePhaseNow);
            Assert.IsFalse(t.W2.SiegeLocksActive);
        }

        [Test]
        public void OwnerGuildDisbands_CastleHasNoOwner_LevelsStay_AndItIsSaved()
        {
            // Arrange: Lobos é a dona, com imposto 4% e portão vida 2
            var t = new Setup(Brt(1, 12, 0), CastleJson("Lobos", 4, 2), ("Lobos", "Ana"), ("Corvos", "Bia"));

            // Act: outra guilda se dissolve: nada muda
            Assert.AreEqual("OK guilda dissolvida", t.Realm.Guilds!.Command("Bia", "DISBAND", null));
            t.Round();
            Assert.AreEqual("Lobos", t.W1.Castle.Owner);
            Assert.AreEqual(0, t.Repo.Saves);

            // Act: a dona se dissolve
            Assert.AreEqual("OK guilda dissolvida", t.Realm.Guilds.Command("Ana", "DISBAND", null));
            t.Round();

            // Assert: sem dona e sem imposto; os níveis ficam com o castelo; gravado e copiado para os canais
            Assert.IsNull(t.Realm.Castle.Owner);
            var saved = t.Repo.Saved();
            Assert.IsNull(saved.Owner);
            Assert.AreEqual(0, saved.TaxPercent);
            Assert.AreEqual(2, saved.GateHp);
            Assert.AreEqual(1, saved.StatueDefense);
            Assert.IsNull(t.W1.Castle.Owner);
            Assert.IsNull(t.W2.Castle.Owner);
            Assert.AreEqual(2, t.W2.Castle.GateHp);
        }

        [Test]
        public void OwnerMissingAtStart_CastleIsFreed()
        {
            // Arrange: o banco caiu entre apagar a guilda e gravar o castelo: o castelo aponta para uma guilda que não existe
            var t = new Setup(Brt(1, 12, 0), CastleJson("Sumida", 3, 1));

            Assert.IsNull(t.Realm.Castle.Owner);
            Assert.IsNull(t.Repo.Saved().Owner);
            Assert.AreEqual(1, t.Repo.Saved().GateHp);
            Assert.IsNull(t.W1.Castle.Owner);
        }

        [Test]
        public void SiegeInfo_ShowsPhaseOwnerAndNextPhaseInBrasiliaTime()
        {
            // Arrange: segunda 10:00 (Inscrição), castelo dos Lobos
            var t = new Setup(Brt(7, 10, 0), CastleJson("Lobos", 5, 0), ("Lobos", "Ana"));
            StringAssert.StartsWith("OK", t.Ask(t.W1, 1, "CREATE Duda GUA"));

            // Act
            var reply = t.Ask(t.W1, 1, "SIEGE INFO");

            // Assert: a próxima fase é a de Insígnias, terça 00:00 de Brasília
            Assert.AreEqual("OK cerco: fase Inscrição · dona Lobos (imposto 5%) · próxima fase: Insígnias terça 00:00", reply);
        }

        [Test]
        public void SiegeInfo_WithoutRealm_UsesTheChannelCalendar()
        {
            var clock = new FakeClock(Brt(5, 21, 5));
            var gs = new GameServer(new SystemRandom(3), options: new ServerOptions { AllowGm = true, AutosaveSeconds = 0, Clock = clock });
            gs.Handle(1, "CREATE Eli GUA");

            Assert.AreEqual("OK cerco: fase Batalha · sem dona · próxima fase: Fim da batalha sábado 21:10", gs.Handle(1, "SIEGE INFO"));
        }
    }
}
