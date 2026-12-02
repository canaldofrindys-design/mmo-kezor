// Story: production/epics/guildas-compartilhadas/story-001-guildas-no-realm.md (ADR-0016, Validation Criteria)
// Guildas com dois canais no mesmo Realm: uma guilda só, convite e chat entre canais, cópias iguais nos dois, guerra que conta
// abates de qualquer canal, fundar o mesmo nome nos dois canais ao mesmo tempo.
#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Net;
using Kezor.Core.Server;
using Kezor.Core.Server.Realm;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class GuildRealmTests
    {
        private const string Pass = "segredo123";

        private static ServerOptions Options(int channel) =>
            new ServerOptions { RequireAccounts = true, AllowGm = true, PasswordIterations = 1000, EventFirstDelay = 99999, AutosaveSeconds = 0, Channel = channel };

        /// <summary>Dois canais no mesmo Realm; guarda todas as linhas que cada sessão recebeu.</summary>
        private sealed class TwoChannels
        {
            public readonly InMemoryAccountRepository Accounts = new InMemoryAccountRepository();
            public readonly InMemoryCharacterRepository Chars = new InMemoryCharacterRepository();
            public readonly InMemoryGuildRepository GuildRepo = new InMemoryGuildRepository();
            public readonly GameServer W1, W2;
            public readonly Realm Realm;
            public readonly Dictionary<(GameServer, int), List<string>> Seen = new Dictionary<(GameServer, int), List<string>>();

            public TwoChannels()
            {
                W1 = new GameServer(new SystemRandom(1), Chars, Options(1), Accounts, GuildRepo);
                W2 = new GameServer(new SystemRandom(2), Chars, Options(2), Accounts, GuildRepo);
                Realm = new RealmBuilder().AddWorld(W1).AddWorld(W2).Build();
                W1.AttachRealm(Realm); W2.AttachRealm(Realm);
            }

            public List<string> Lines(GameServer w, int session) => Seen.TryGetValue((w, session), out var l) ? l : Seen[(w, session)] = new List<string>();

            public void Round()
            {
                Realm.Pump(); W1.Tick(0f); W2.Tick(0f);
                foreach (var w in new[] { W1, W2 })
                    foreach (var id in w.SessionIds.ToList()) { var o = w.DrainOutbox(id); if (o != null) Lines(w, id).AddRange(o); }
            }

            /// <summary>Manda a linha e devolve a resposta sem @ (bombeando o Realm e os canais).</summary>
            public string Ask(GameServer w, int session, string line)
            {
                int before = Lines(w, session).Count(l => !l.StartsWith("@"));
                var r = w.Handle(session, line);
                if (!ReferenceEquals(r, GameServer.Deferred)) { Round(); return r; }
                var sw = Stopwatch.StartNew();
                while (sw.ElapsedMilliseconds < 5000)
                {
                    Round();
                    var answers = Lines(w, session).Where(l => !l.StartsWith("@")).ToList();
                    if (answers.Count > before) return answers[before];
                    Thread.Sleep(1);
                }
                Assert.Fail("sem resposta para " + line); return "";
            }

            /// <summary>Conta, herói no nível 120 com ouro, perto do Hadrik.</summary>
            public Character Hero(GameServer w, int session, string name)
            {
                StringAssert.StartsWith("OK", Ask(w, session, $"REGISTER {name.ToLowerInvariant()} {Pass}"));
                StringAssert.StartsWith("OK criado", Ask(w, session, $"CREATE {name} GUA"));
                StringAssert.StartsWith("OK", Ask(w, session, $"PLAY {name}"));
                var c = w.GetCharacter(session) ?? throw new AssertionException("herói não entrou");
                StringAssert.StartsWith("OK", Ask(w, session, "GM LEVEL 120"));
                c.Gold = 2_000_000;
                var hadrik = w.Map.Npcs.Single(n => n.Role == "guild");
                c.X = hadrik.X + 1.5f; c.Z = hadrik.Z;
                Round();
                return c;
            }
        }

        [Test]
        public void LeaderOnChannel1InvitesHeroOnChannel2_OneGuildSeenByBothChannels()
        {
            // Arrange: líder no Canal 1 com guilda, herói no Canal 2
            var t = new TwoChannels();
            t.Hero(t.W1, 1, "Ana");
            t.Hero(t.W2, 1, "Bia");
            StringAssert.StartsWith("OK guilda Lobos criada", t.Ask(t.W1, 1, "GUILD CREATE Lobos"));

            // Act: convite atravessa o canal; o herói aceita no Canal 2
            StringAssert.StartsWith("OK convite enviado", t.Ask(t.W1, 1, "GUILD INVITE Bia"));
            Assert.IsTrue(t.Lines(t.W2, 1).Any(l => l == "@EV GINVITE;Lobos;Ana"), "o convite chegou ao outro canal");
            StringAssert.StartsWith("OK você entrou na guilda Lobos", t.Ask(t.W2, 1, "GUILD ACCEPT"));

            // Assert: uma guilda, os dois canais com a mesma cópia; o @GUILD do Canal 1 mostra a Bia online no Canal 2
            Assert.AreEqual(1, t.Realm.Guilds!.Guilds.Count);
            Assert.AreEqual("Lobos", t.W1.GuildOf("Bia")?.Name);
            Assert.AreEqual("Lobos", t.W2.GuildOf("Ana")?.Name);
            Assert.AreSame(t.W1.Guilds["Lobos"], t.W2.Guilds["Lobos"], "o mesmo objeto de cópia vai aos dois canais");
            var last = t.Lines(t.W1, 1).Last(l => l.StartsWith("@GUILD Lobos"));
            StringAssert.Contains("Bia;0;1;2", last, "membro, cargo, online e canal 2");
            var view = new ClientState();
            view.Process(last);
            Assert.AreEqual(2, view.GuildMembers.Count, "o cliente antigo lê os três primeiros campos");
        }

        [Test]
        public void Promote_BothChannelsHaveTheNewCopyBeforeTheAnswer()
        {
            var t = new TwoChannels();
            t.Hero(t.W1, 1, "Ana");
            t.Hero(t.W2, 1, "Bia");
            t.Ask(t.W1, 1, "GUILD CREATE Lobos");
            t.Ask(t.W1, 1, "GUILD INVITE Bia");
            t.Ask(t.W2, 1, "GUILD ACCEPT");

            // Act: só bombeia até a resposta chegar ao Canal 1
            Assert.AreSame(GameServer.Deferred, t.W1.Handle(1, "GUILD PROMOTE Bia"));
            t.Realm.Pump();
            t.W1.Tick(0f); t.W2.Tick(0f);

            // Assert: a resposta saiu e os dois canais já têm a Bia como oficial (mesma versão)
            Assert.IsTrue(t.W1.DrainOutbox(1)!.Contains("OK"));
            Assert.AreEqual(GuildRank.Officer, t.W1.Guilds["Lobos"].RankOf("Bia"));
            Assert.AreEqual(GuildRank.Officer, t.W2.Guilds["Lobos"].RankOf("Bia"));
            Assert.AreEqual(t.W1.Guilds["Lobos"].Version, t.W2.Guilds["Lobos"].Version);
        }

        [Test]
        public void GuildChat_ReachesMembersOnTheOtherChannel()
        {
            var t = new TwoChannels();
            t.Hero(t.W1, 1, "Ana");
            t.Hero(t.W2, 1, "Bia");
            t.Ask(t.W1, 1, "GUILD CREATE Lobos");
            t.Ask(t.W1, 1, "GUILD INVITE Bia");
            t.Ask(t.W2, 1, "GUILD ACCEPT");

            Assert.AreEqual("OK", t.Ask(t.W2, 1, "GSAY uivo na lua"));

            Assert.IsTrue(t.Lines(t.W1, 1).Contains("@EV CHAT;guild;Bia;uivo na lua"));
            Assert.IsTrue(t.Lines(t.W2, 1).Contains("@EV CHAT;guild;Bia;uivo na lua"));
        }

        [Test]
        public void InviteDisappearsWhenTheInvitedHeroLeavesTheGame()
        {
            var t = new TwoChannels();
            t.Hero(t.W1, 1, "Ana");
            t.Hero(t.W2, 1, "Bia");
            t.Ask(t.W1, 1, "GUILD CREATE Lobos");
            t.Ask(t.W1, 1, "GUILD INVITE Bia");
            Assert.IsTrue(t.Realm.Guilds!.HasInvite("Bia"));

            StringAssert.StartsWith("OK", t.Ask(t.W2, 1, "SELECT"));
            t.Round();

            Assert.IsFalse(t.Realm.Guilds!.HasInvite("Bia"), "saiu do jogo: o convite some (ADR-0016, Decisão 8)");
        }

        [Test]
        public void SameGuildNameFoundedOnTwoChannelsAtOnce_OnlyOneIsCreatedAndTheOtherKeepsTheGold()
        {
            // Arrange
            var t = new TwoChannels();
            var ana = t.Hero(t.W1, 1, "Ana");
            var bia = t.Hero(t.W2, 1, "Bia");

            // Act: os dois pedem antes de qualquer resposta
            Assert.AreSame(GameServer.Deferred, t.W1.Handle(1, "GUILD CREATE Lobos"));
            Assert.AreSame(GameServer.Deferred, t.W2.Handle(1, "GUILD CREATE LOBOS"));
            for (int i = 0; i < 6; i++) t.Round();

            // Assert: uma guilda; quem perdeu continua com o ouro
            var a = t.Lines(t.W1, 1).Last(l => !l.StartsWith("@"));
            var b = t.Lines(t.W2, 1).Last(l => !l.StartsWith("@"));
            Assert.AreEqual(1, new[] { a, b }.Count(x => x.StartsWith("OK guilda")), a + " | " + b);
            Assert.AreEqual(1, new[] { a, b }.Count(x => x == "ERR já existe uma guilda com esse nome"), a + " | " + b);
            Assert.AreEqual(1, t.Realm.Guilds!.Guilds.Count);
            var loser = a.StartsWith("OK") ? bia : ana;
            Assert.AreEqual(2_000_000, loser.Gold, "quem não fundou não paga");
            Assert.AreEqual(2_000_000 - Guild.CreateCost, (a.StartsWith("OK") ? ana : bia).Gold);
        }

        [Test]
        public void KillOnChannel2_CountsInTheWarDeclaredOnChannel1()
        {
            // Arrange: duas guildas declaram e aceitam a guerra no Canal 1; um membro de cada no Canal 2
            var t = new TwoChannels();
            t.Hero(t.W1, 1, "Ana"); t.Hero(t.W1, 2, "Caio");
            var bia = t.Hero(t.W2, 1, "Bia"); var davi = t.Hero(t.W2, 2, "Davi");
            t.Ask(t.W1, 1, "GUILD CREATE Lobos"); t.Ask(t.W1, 2, "GUILD CREATE Corvos");
            t.Ask(t.W1, 1, "GUILD INVITE Bia"); t.Ask(t.W2, 1, "GUILD ACCEPT");
            t.Ask(t.W1, 2, "GUILD INVITE Davi"); t.Ask(t.W2, 2, "GUILD ACCEPT");
            StringAssert.StartsWith("OK", t.Ask(t.W1, 1, "GUILD WAR Corvos"));
            StringAssert.StartsWith("OK guerra iniciada", t.Ask(t.W1, 2, "GUILD WARACCEPT"));
            Assert.IsNotNull(t.W2.WarOf("Lobos"), "o Canal 2 sabe da guerra");

            // Act: Bia derruba o Davi fora da vila, no Canal 2
            bia.X = 60; bia.Z = 60; davi.X = 60.5f; davi.Z = 60;
            davi.Hp = 1;
            t.W2.Handle(1, $"ATTACK {davi.Id}");
            for (int k = 0; k < 40 && davi.Hp > 0; k++) { t.W2.Tick(0.05f); t.Realm.Pump(); }
            for (int i = 0; i < 4; i++) t.Round();

            // Assert: o ponto está no Realm e nas cópias dos dois canais; sem infâmia
            Assert.AreEqual(1, t.Realm.Guilds!.WarOf("Lobos")!.ScoreA);
            Assert.AreEqual(1, t.W1.WarOf("Lobos")!.ScoreA);
            Assert.AreEqual(0, bia.Infamy, "abate de guerra não dá infâmia");
        }

        [Test]
        public void WarEndsByTheRealmGameTime_AndTheResultReachesBothChannels()
        {
            var t = new TwoChannels();
            t.Hero(t.W1, 1, "Ana"); t.Hero(t.W2, 1, "Caio");
            t.Ask(t.W1, 1, "GUILD CREATE Lobos"); t.Ask(t.W2, 1, "GUILD CREATE Corvos");
            t.Realm.Guilds!.WarDuration = 30f;
            t.Ask(t.W1, 1, "GUILD WAR Corvos");
            t.Ask(t.W2, 1, "GUILD WARACCEPT");

            t.Realm.AdvanceGuildTime(31);
            t.Round();

            Assert.IsNull(t.W1.WarOf("Lobos"));
            Assert.IsNull(t.W2.WarOf("Corvos"));
            Assert.AreEqual(1, t.W2.Guilds["Lobos"].Draws, "0 x 0 é empate, gravado nas duas");
            Assert.IsTrue(t.Lines(t.W2, 1).Contains("@EV WAREND"));
        }

        [Test]
        public void MembersOfTheSameGuildOnChannel2_CannotAttackEachOther()
        {
            var t = new TwoChannels();
            t.Hero(t.W1, 1, "Ana");
            var bia = t.Hero(t.W2, 1, "Bia"); var caio = t.Hero(t.W2, 2, "Caio");
            t.Ask(t.W1, 1, "GUILD CREATE Lobos");
            t.Ask(t.W1, 1, "GUILD INVITE Bia"); t.Ask(t.W2, 1, "GUILD ACCEPT");
            t.Ask(t.W1, 1, "GUILD INVITE Caio"); t.Ask(t.W2, 2, "GUILD ACCEPT");
            bia.X = 60; bia.Z = 60; caio.X = 60.5f; caio.Z = 60;

            StringAssert.Contains("sua guilda", t.Ask(t.W2, 1, $"ATTACK {caio.Id}"));
        }

        [Test]
        public void DeletedMember_LeavesTheGuildOnEveryChannel()
        {
            var t = new TwoChannels();
            t.Hero(t.W1, 1, "Ana");
            t.Hero(t.W2, 1, "Bia");
            t.Ask(t.W1, 1, "GUILD CREATE Lobos");
            t.Ask(t.W1, 1, "GUILD INVITE Bia"); t.Ask(t.W2, 1, "GUILD ACCEPT");

            StringAssert.StartsWith("OK", t.Ask(t.W2, 1, "SELECT"));
            StringAssert.StartsWith("OK Bia foi apagado", t.Ask(t.W2, 1, "DELCHAR Bia Bia"));
            t.Round();

            Assert.IsNull(t.W1.GuildOf("Bia"));
            Assert.AreEqual(1, t.Realm.Guilds!.Guilds["Lobos"].Members.Count);
            Assert.AreEqual(1, t.GuildRepo.LoadAllGuilds().Single().Members.Count, "gravado sem a Bia");
        }
    }
}
