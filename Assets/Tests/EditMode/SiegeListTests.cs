// Story: production/epics/cerco-ao-castelo/story-003-listas-de-25.md (castle-siege.md §3.2; ADR-0015 Decisões 4–5)
// Listas de 25 por aliança e seladores: só o líder da principal, só de quinta 12:00 a sábado 20:59, um herói numa lista só,
// ninguém que entrou depois de quinta 12:00; sem lista, entram os 25 de maior nível online.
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
    public class SiegeListTests
    {
        private static readonly DateTime Before = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
        /// <summary>Quinta 10/12/2026 12:00 de Brasília.</summary>
        private static readonly DateTimeOffset LocksStart = new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.FromHours(-3));

        private sealed class NoPresence : IGuildPresence { public int ChannelOf(string hero) => 1; }
        private sealed class NoEvents : IGuildEvents
        {
            public void ToHero(string hero, string line) { }
            public void Notice(string text) { }
            public void GuildChanged(Guild g) { }
            public void GuildRemoved(string name) { }
            public void WarChanged(GuildWar w) { }
        }

        private static Guild NewGuild(string name, string leader, int members, string? alliance, params string[] allies)
        {
            var g = new Guild { Name = name, Created = Before, Alliance = alliance };
            g.AddMember(leader, GuildRank.Leader, Before);
            for (int i = 1; i < members; i++) g.AddMember($"{name}{i}", GuildRank.Member, Before);
            foreach (var a in allies) g.Allies.Add(a);
            return g;
        }

        /// <summary>Lobos (principal, aliada Corvos) ataca; Ursos é a dona, sem aliança; Raposas está fora.</summary>
        private static (GuildService Svc, List<SiegeAttacker> Attackers) World()
        {
            var lobos = NewGuild("Lobos", "Ana", 30, "Lobos", "Lobos", "Corvos");
            lobos.Members["Lobos1"] = GuildRank.Officer;
            lobos.AddMember("Novato", GuildRank.Member, LocksStart.UtcDateTime.AddMinutes(1));
            var corvos = NewGuild("Corvos", "Bia", 5, "Lobos");
            corvos.Members["Corvos1"] = GuildRank.Officer;
            var ursos = NewGuild("Ursos", "Cid", 30, null);
            var raposas = NewGuild("Raposas", "Eli", 3, null);
            var svc = new GuildService(new NoPresence(), new NoEvents(), new[] { lobos, corvos, ursos, raposas });
            return (svc, new List<SiegeAttacker> { new SiegeAttacker("Lobos", 100, 5, new[] { "Corvos" }) });
        }

        private static string Cmd(SiegeLists l, GuildService svc, List<SiegeAttacker> att, string hero, string op, string? arg, SiegePhase phase = SiegePhase.Preparation) =>
            l.Command(svc, hero, op, arg, phase, att, "Ursos", LocksStart, out _);

        [Test]
        public void OnlyThePrincipalLeader_AddsHeroesOfTheAlliance()
        {
            // Arrange
            var (svc, att) = World();
            var lists = new SiegeLists();

            // Act + Assert
            Assert.AreEqual("OK Corvos2 na lista (1/25)", Cmd(lists, svc, att, "Ana", "ADD", "corvos2"));
            Assert.AreEqual("OK Lobos3 na lista (2/25)", Cmd(lists, svc, att, "Ana", "ADD", "Lobos3"));
            StringAssert.Contains("só o líder da guilda principal", Cmd(lists, svc, att, "Bia", "ADD", "Corvos3"));
            StringAssert.Contains("só o líder da guilda principal", Cmd(lists, svc, att, "Lobos1", "ADD", "Lobos4"));
            StringAssert.Contains("não é da sua aliança", Cmd(lists, svc, att, "Ana", "ADD", "Raposas1"));
            StringAssert.Contains("não está no cerco", Cmd(lists, svc, att, "Eli", "ADD", "Raposas1"));
            StringAssert.Contains("já está na lista", Cmd(lists, svc, att, "Ana", "ADD", "Lobos3"));
            StringAssert.Contains("depois de quinta 12:00", Cmd(lists, svc, att, "Ana", "ADD", "Novato"));
            Assert.AreEqual("OK Lobos3 saiu da lista (1/25)", Cmd(lists, svc, att, "Ana", "REMOVE", "Lobos3"));
            CollectionAssert.AreEqual(new[] { "Corvos2" }, lists.Of("Lobos")!.Heroes);
            StringAssert.StartsWith("OK lista de Lobos (1/25): Corvos2", Cmd(lists, svc, att, "Corvos3", "SHOW", null));
        }

        [Test]
        public void TheListHoldsAtMost25_AndTheOwnerSideHasItsOwn()
        {
            var (svc, att) = World();
            var lists = new SiegeLists();
            for (int i = 1; i <= 25; i++) StringAssert.StartsWith("OK", Cmd(lists, svc, att, "Ana", "ADD", "Lobos" + i));

            StringAssert.Contains("já tem 25", Cmd(lists, svc, att, "Ana", "ADD", "Lobos26"));
            Assert.AreEqual("OK Ursos1 na lista (1/25)", Cmd(lists, svc, att, "Cid", "ADD", "Ursos1"), "a dona marca a lista dela");
        }

        [Test]
        public void AHeroOnlyInOneList()
        {
            // Arrange: arquivo da semana com Ursos1 na lista dos Lobos (restaurado à mão: na semana a troca de guilda é travada)
            var (svc, att) = World();
            var lists = SiegeLists.FromJson(new Dictionary<string, object?>
                { ["Lobos"] = new Dictionary<string, object?> { ["heroes"] = new List<object?> { "Ursos1" } } });

            // Act + Assert: a dona não põe o mesmo herói na lista dela
            StringAssert.Contains("lista de outra aliança", Cmd(lists, svc, att, "Cid", "ADD", "Ursos1"));
        }

        [Test]
        public void Sealers_TheLeaderAndOneOfficerOfThePrincipal()
        {
            var (svc, att) = World();
            var lists = new SiegeLists();
            Cmd(lists, svc, att, "Ana", "ADD", "Ana");
            Cmd(lists, svc, att, "Ana", "ADD", "Lobos1");
            Cmd(lists, svc, att, "Ana", "ADD", "Corvos1");
            Cmd(lists, svc, att, "Ana", "ADD", "Lobos2");

            StringAssert.Contains("oficial da guilda principal", Cmd(lists, svc, att, "Ana", "SEALER", "Corvos1"), "oficial de aliada não sela");
            StringAssert.Contains("oficial da guilda principal", Cmd(lists, svc, att, "Ana", "SEALER", "Lobos2"), "membro comum não sela");
            StringAssert.Contains("na lista antes", Cmd(lists, svc, att, "Ana", "SEALER", "Lobos3"));
            Assert.AreEqual("OK seladores: Ana e Lobos1", Cmd(lists, svc, att, "Ana", "SEALER", "Lobos1"));
            CollectionAssert.AreEqual(new[] { "Ana", "Lobos1" }, lists.Sealers("Lobos", svc, lists.Of("Lobos")!.Heroes));

            // tirar o oficial da lista tira o selador
            Cmd(lists, svc, att, "Ana", "REMOVE", "Lobos1");
            CollectionAssert.AreEqual(new[] { "Ana" }, lists.Sealers("Lobos", svc, lists.Of("Lobos")!.Heroes));
        }

        [Test]
        public void OutsideThursdayToSaturday2059_TheListDoesNotChange()
        {
            var (svc, att) = World();
            var lists = new SiegeLists();

            StringAssert.Contains("quinta 12:00 até sábado 20:59", Cmd(lists, svc, att, "Ana", "ADD", "Lobos1", SiegePhase.Closed));
            StringAssert.Contains("travada desde as 21:00", Cmd(lists, svc, att, "Ana", "ADD", "Lobos1", SiegePhase.Battle));
            Assert.IsNull(lists.Of("Lobos"));
        }

        [Test]
        public void WithoutAMarkedList_The25HighestOnlineGoIn()
        {
            // Arrange: 30 membros online da aliança Lobos+Corvos, níveis 100..129, e um da Raposas nível 400
            var (svc, att) = World();
            var lists = new SiegeLists();
            var online = Enumerable.Range(1, 29).Select(i => ($"Lobos{i}", 100 + i)).ToList();
            online.Add(("Corvos1", 500));
            online.Add(("Raposas1", 400));

            // Act
            var roster = lists.Roster("Lobos", svc, online);

            // Assert: 25, o Corvos1 primeiro, ninguém de fora
            Assert.AreEqual(25, roster.Count);
            Assert.AreEqual("Corvos1", roster[0]);
            Assert.AreEqual("Lobos29", roster[1]);
            CollectionAssert.DoesNotContain(roster, "Raposas1");
            CollectionAssert.DoesNotContain(roster, "Lobos1", "os de menor nível ficam de fora");

            // com lista marcada, vale a lista
            Cmd(lists, svc, att, "Ana", "ADD", "Lobos1");
            CollectionAssert.AreEqual(new[] { "Lobos1" }, lists.Roster("Lobos", svc, online));
        }

        [Test]
        public void ListThroughTheRealm_IsSavedWithTheWeek_AndSurvivesARestart()
        {
            // Arrange: sexta 10:00, Lobos inscrita e já anunciada ao ligar; Ana (líder) no Canal 1 ao lado do Capitão
            var clock = new FakeClock(new DateTimeOffset(2026, 12, 11, 10, 0, 0, TimeSpan.FromHours(-3)));
            var guildRepo = new InMemoryGuildRepository();
            var lobos = NewGuild("Lobos", "Ana", 20, "Lobos", "Lobos", "Corvos"); lobos.SiegeWeek = "2026-W50";
            guildRepo.SaveGuild(lobos); guildRepo.SaveGuild(NewGuild("Corvos", "Bia", 3, "Lobos"));
            var state = new InMemoryRealmStateRepository();
            var (w, realm) = Start(clock, guildRepo, state);
            var created = w.Handle(1, "CREATE Ana GUA");
            if (ReferenceEquals(created, GameServer.Deferred)) created = Pump(w, realm, 1);
            StringAssert.StartsWith("OK criado", created);
            realm.Pump(); w.Tick(0f); w.DrainOutbox(1);
            var ana = w.GetCharacter(1)!;
            var cap = w.Maps[ana.MapId].Npcs.Single(n => n.Role == "siege");
            ana.X = cap.X + 1; ana.Z = cap.Z;

            // Act
            w.Handle(1, "SIEGE LIST ADD Corvos2");
            var reply = Pump(w, realm, 1);

            // Assert: gravada; um Realm novo lê a mesma lista
            Assert.AreEqual("OK Corvos2 na lista (1/25)", reply);
            var (_, realm2) = Start(clock, guildRepo, state);
            CollectionAssert.AreEqual(new[] { "Corvos2" }, realm2.SiegeLists.Of("Lobos")!.Heroes);
            CollectionAssert.AreEqual(new[] { "Corvos2" }, realm2.SiegeRoster("Lobos"));
        }

        private sealed class Chars : ICharacterRepository, IRealmStateRepository
        {
            private readonly InMemoryCharacterRepository _c = new InMemoryCharacterRepository();
            private readonly InMemoryRealmStateRepository _s;
            public Chars(InMemoryRealmStateRepository s) { _s = s; }
            public Character? Load(string name) => _c.Load(name);
            public void Save(Character c) => _c.Save(c);
            public void Delete(string name) => _c.Delete(name);
            public string? LoadRealmState(string key) => _s.LoadRealmState(key);
            public void SaveRealmState(string key, string json) => _s.SaveRealmState(key, json);
        }

        private static (GameServer, Realm) Start(FakeClock clock, InMemoryGuildRepository guilds, InMemoryRealmStateRepository state)
        {
            var w = new GameServer(new SystemRandom(1), new Chars(state), new ServerOptions { AllowGm = true, EventFirstDelay = 99999, AutosaveSeconds = 0, Clock = clock }, null, guilds);
            var realm = new RealmBuilder().WithClock(clock).AddWorld(w).Build();
            w.AttachRealm(realm);
            realm.Pump(); w.Tick(0f);
            return (w, realm);
        }

        /// <summary>Roda Realm e canal até a primeira resposta sem "@" da sessão.</summary>
        private static string Pump(GameServer w, Realm realm, int session)
        {
            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < 5000)
            {
                realm.Pump(); realm.AdvanceGuildTime(0.1); w.Tick(0f);
                var o = w.DrainOutbox(session)?.FirstOrDefault(l => !l.StartsWith("@"));
                if (o != null) return o;
                Thread.Sleep(1);
            }
            Assert.Fail("sem resposta"); return "";
        }
    }
}
