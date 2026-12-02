// Story: production/epics/guildas-compartilhadas/story-003-entrada-herdeiro-limite.md (ADR-0016, Decisões 9 e 10)
// Entrada de cada membro (GuildSave v2), herdeiro pelo mais antigo e limite de membros pelo nível do líder.
#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Server;
using Kezor.Core.Time;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class GuildMembershipTests
    {
        private static readonly DateTime Founded = new DateTime(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc);

        /// <summary>Todos estão no jogo (canal 1); o ranking de cada herói é o que o teste puser.</summary>
        private sealed class Presence : IGuildPresence
        {
            public readonly Dictionary<string, RankingEntry> Rows = new Dictionary<string, RankingEntry>(StringComparer.OrdinalIgnoreCase);
            public int ChannelOf(string hero) => 1;
            public RankingEntry? RankingOf(string hero) => Rows.TryGetValue(hero, out var e) ? e : null;
            public void Set(string hero, int level, CharacterClass cls = CharacterClass.Warden, int command = 0) =>
                Rows[hero] = new RankingEntry { Name = hero, Level = level, Class = cls, Command = command };
        }

        private sealed class Events : IGuildEvents
        {
            public readonly List<Guild> Changed = new List<Guild>();
            public void ToHero(string hero, string line) { }
            public void Notice(string text) { }
            public void GuildChanged(Guild g) => Changed.Add(g);
            public void GuildRemoved(string name) { }
            public void WarChanged(GuildWar w) { }
        }

        private static (GuildService Svc, Presence P, FakeClock Clock) Service(int leaderLevel)
        {
            var p = new Presence();
            p.Set("Lider", leaderLevel);
            var clock = new FakeClock(new DateTimeOffset(Founded));
            var svc = new GuildService(p, new Events(), null, clock);
            Assert.AreEqual("OK guilda Lobos criada", svc.Create("Lider", "Lobos", Founded));
            return (svc, p, clock);
        }

        private static string Join(GuildService svc, string hero)
        {
            var r = svc.Command("Lider", "INVITE", hero);
            return r.StartsWith("ERR") ? r : svc.Command(hero, "ACCEPT", null);
        }

        // ------------------------------------------------------------ GuildSave v2

        [Test]
        public void Version1File_LoadsWithJoinedEqualToCreated_InFileOrder()
        {
            // Arrange: arquivo da versão 1 (sem "joined"), membros fora da ordem alfabética
            var json = "{\"v\":1,\"name\":\"Lobos\",\"created\":\"2026-11-01T12:00:00.0000000Z\",\"wins\":2,\"losses\":0,\"draws\":1,\"members\":[" +
                       "{\"name\":\"Zeca\",\"rank\":\"Leader\"},{\"name\":\"Bia\",\"rank\":\"Member\"},{\"name\":\"Ana\",\"rank\":\"Officer\"}]}";

            // Act
            var g = GuildSave.FromJson((IDictionary<string, object?>)MiniJson.Read(json)!);

            // Assert
            CollectionAssert.AreEqual(new[] { "Zeca", "Bia", "Ana" }, g.MemberOrder.ToArray());
            foreach (var m in g.MemberOrder) Assert.AreEqual(Founded, g.JoinedOf(m));
            Assert.AreEqual(2, g.Wins);
        }

        [Test]
        public void Version2_RoundTripsJoinedAndOrder()
        {
            var g = new Guild { Name = "Lobos", Created = Founded };
            g.AddMember("Zeca", GuildRank.Leader, Founded);
            g.AddMember("Bia", GuildRank.Member, Founded.AddDays(3));
            g.AddMember("Ana", GuildRank.Officer, Founded.AddDays(1));

            var o = GuildSave.ToJson(g);
            var back = GuildSave.FromJson((IDictionary<string, object?>)MiniJson.Read(MiniJson.Write(o, pretty: false))!);

            Assert.AreEqual(2, o["v"]);
            CollectionAssert.AreEqual(new[] { "Zeca", "Bia", "Ana" }, back.MemberOrder.ToArray());
            Assert.AreEqual(Founded.AddDays(3), back.JoinedOf("Bia"));
            Assert.AreEqual(GuildRank.Officer, back.Members["Ana"]);
        }

        // ------------------------------------------------------------ herdeiro

        [Test]
        public void LeaderLeaves_OldestOfficerInherits_NotTheFirstInTheFile()
        {
            // Arrange: Bia sai e Eva entra depois; no dicionário a Eva ocupa a vaga da Bia e aparece antes do Cid
            var (svc, _, clock) = Service(300);
            foreach (var h in new[] { "Bia", "Cid", "Dan" }) { clock.Advance(TimeSpan.FromDays(1)); Assert.AreEqual("OK você entrou na guilda Lobos", Join(svc, h)); }
            svc.Command("Bia", "LEAVE", null);
            clock.Advance(TimeSpan.FromDays(1));
            Join(svc, "Eva");
            svc.Command("Lider", "PROMOTE", "Eva");
            svc.Command("Lider", "PROMOTE", "Cid");

            // Act
            Assert.AreEqual("OK você saiu da guilda", svc.Command("Lider", "LEAVE", null));

            // Assert: Cid é o oficial mais antigo (Dan é mais antigo que a Eva, mas é membro)
            Assert.AreEqual("Cid", svc.GuildOf("Dan")!.Leader);
        }

        [Test]
        public void LeaderLeaves_NoOfficer_OldestMemberInherits_TieByFileOrder()
        {
            // Arrange: guilda da versão 1 (todos com a hora da fundação): o desempate é a ordem do arquivo
            var p = new Presence();
            var g = new Guild { Name = "Lobos", Created = Founded };
            g.AddMember("Lider", GuildRank.Leader, Founded);
            g.AddMember("Zeca", GuildRank.Member, Founded);
            g.AddMember("Ana", GuildRank.Member, Founded);
            var svc = new GuildService(p, new Events(), new[] { g }, new FakeClock(new DateTimeOffset(Founded)));

            svc.Command("Lider", "LEAVE", null);

            Assert.AreEqual("Zeca", svc.GuildOf("Ana")!.Leader, "empate de hora: vale o primeiro do arquivo");
        }

        [Test]
        public void NewMember_GetsTheClockTimeAsJoined()
        {
            var (svc, _, clock) = Service(300);
            clock.Advance(TimeSpan.FromHours(5));
            Join(svc, "Bia");
            Assert.AreEqual(Founded.AddHours(5), svc.GuildOf("Bia")!.JoinedOf("Bia"));
        }

        // ------------------------------------------------------------ limite

        [TestCase(50, CharacterClass.Warden, 0, 5)]
        [TestCase(120, CharacterClass.Commander, 300, 42)]
        [TestCase(120, CharacterClass.Warden, 300, 12)]          // Comando só conta no Comandante
        [TestCase(400, CharacterClass.Commander, 2000, Guild.MemberCap)]
        [TestCase(1, CharacterClass.Warden, 0, 0)]               // líder que renasceu
        public void MemberLimit_IsLevelOver10_PlusCommandOver10ForCommander_UpTo80(int level, CharacterClass cls, int command, int expected)
        {
            Assert.AreEqual(expected, Guild.MemberLimit(level, cls, command));
        }

        [Test]
        public void Invite_RefusedWhenTheGuildIsAtTheLeadersLimit()
        {
            var (svc, _, _) = Service(30);   // limite 3
            Join(svc, "Bia");
            Join(svc, "Cid");
            Assert.AreEqual("ERR a guilda está cheia (3)", svc.Command("Lider", "INVITE", "Dan"));
        }

        [Test]
        public void Accept_ChecksTheLimitAgain_The31stIsRefusedEvenWithAnEarlierInvite()
        {
            // Arrange: líder no nível 300 (limite 30), com 29 membros; dois convites feitos com vaga
            var (svc, _, _) = Service(300);
            for (int i = 0; i < 28; i++) StringAssert.StartsWith("OK você entrou", Join(svc, "M" + i));
            Assert.AreEqual(29, svc.GuildOf("Lider")!.Members.Count);
            StringAssert.StartsWith("OK convite", svc.Command("Lider", "INVITE", "Ana"));
            StringAssert.StartsWith("OK convite", svc.Command("Lider", "INVITE", "Bia"));

            // Act
            var first = svc.Command("Ana", "ACCEPT", null);
            var second = svc.Command("Bia", "ACCEPT", null);

            // Assert
            StringAssert.StartsWith("OK você entrou", first);
            Assert.AreEqual("ERR a guilda está cheia (30)", second);
            Assert.IsNull(svc.GuildOf("Bia"));
        }

        [Test]
        public void LeaderRebirth_KicksNobody_ButBlocksNewMembers()
        {
            var (svc, p, _) = Service(40);   // limite 4
            Join(svc, "Bia"); Join(svc, "Cid");
            StringAssert.StartsWith("OK convite", svc.Command("Lider", "INVITE", "Dan"));

            p.Set("Lider", 1);   // renasceu: nível 1, limite 0

            Assert.AreEqual("ERR a guilda está cheia (0)", svc.Command("Dan", "ACCEPT", null));
            Assert.AreEqual(3, svc.GuildOf("Lider")!.Members.Count, "ninguém foi expulso");
            Assert.AreEqual("ERR a guilda está cheia (0)", svc.Command("Lider", "INVITE", "Eva"));
        }

        [Test]
        public void UnknownLeaderRow_FallsBackToMaxMembers()
        {
            var svc = new GuildService(new Presence(), new Events(), null, new FakeClock(new DateTimeOffset(Founded)));
            svc.Create("Lider", "Lobos", Founded);
            Assert.AreEqual(Guild.MaxMembers, svc.MemberLimit(svc.GuildOf("Lider")!));
        }
    }
}
