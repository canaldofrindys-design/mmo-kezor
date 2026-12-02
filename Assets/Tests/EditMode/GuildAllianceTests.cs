// Story: production/epics/guildas-compartilhadas/story-005-alianca.md (ADR-0016, Decisões 11 e 18)
// Aliança de até 3 guildas com dois canais: convite e aceite entre canais, sem guerra nem fogo amigo entre aliadas, ALLY LEAVE da
// principal desfaz, chat /a para todos os membros das aliadas e @ALLY junto com o @GUILD.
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
    public class GuildAllianceTests
    {
        private const string Pass = "segredo123";

        private static ServerOptions Options(int channel) =>
            new ServerOptions { RequireAccounts = true, AllowGm = true, PasswordIterations = 1000, EventFirstDelay = 99999, AutosaveSeconds = 0, Channel = channel };

        private sealed class TwoChannels
        {
            public readonly InMemoryAccountRepository Accounts = new InMemoryAccountRepository();
            public readonly InMemoryCharacterRepository Chars = new InMemoryCharacterRepository();
            public readonly InMemoryGuildRepository GuildRepo = new InMemoryGuildRepository();
            public readonly GameServer W1, W2;
            public readonly Realm Realm;
            private readonly Dictionary<(GameServer, int), List<string>> _seen = new Dictionary<(GameServer, int), List<string>>();

            public TwoChannels()
            {
                W1 = new GameServer(new SystemRandom(1), Chars, Options(1), Accounts, GuildRepo);
                W2 = new GameServer(new SystemRandom(2), Chars, Options(2), Accounts, GuildRepo);
                Realm = new RealmBuilder().AddWorld(W1).AddWorld(W2).Build();
                W1.AttachRealm(Realm); W2.AttachRealm(Realm);
            }

            public List<string> Lines(GameServer w, int session) => _seen.TryGetValue((w, session), out var l) ? l : _seen[(w, session)] = new List<string>();

            public void Round()
            {
                Realm.Pump(); W1.Tick(0f); W2.Tick(0f);
                foreach (var w in new[] { W1, W2 })
                    foreach (var id in w.SessionIds.ToList()) { var o = w.DrainOutbox(id); if (o != null) Lines(w, id).AddRange(o); }
            }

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

            /// <summary>Líder nível 120 com uma guilda nova, perto do Hadrik.</summary>
            public Character Leader(GameServer w, int session, string name, string guild)
            {
                StringAssert.StartsWith("OK", Ask(w, session, $"REGISTER {name.ToLowerInvariant()} {Pass}"));
                StringAssert.StartsWith("OK criado", Ask(w, session, $"CREATE {name} GUA"));
                StringAssert.StartsWith("OK", Ask(w, session, $"PLAY {name}"));
                StringAssert.StartsWith("OK", Ask(w, session, "GM LEVEL 120"));
                var c = w.GetCharacter(session)!;
                c.Gold = 2_000_000;
                var hadrik = w.Map.Npcs.Single(n => n.Role == "guild");
                c.X = hadrik.X + 1.5f; c.Z = hadrik.Z;
                StringAssert.StartsWith($"OK guilda {guild} criada", Ask(w, session, $"GUILD CREATE {guild}"));
                return c;
            }

            /// <summary>Lobos (Ana, Canal 1) chama Corvos (Bia, Canal 2) para a aliança.</summary>
            public void LobosAndCorvos()
            {
                StringAssert.StartsWith("OK convite de aliança enviado", Ask(W1, 1, "GUILD ALLY INVITE Corvos"));
                StringAssert.StartsWith("OK sua guilda entrou na aliança de Lobos", Ask(W2, 1, "GUILD ALLY ACCEPT"));
            }
        }

        [Test]
        public void InviteAcrossChannels_FormsAlliance_BothChannelsSeeIt_AndAllyLineFollowsGuild()
        {
            // Arrange
            var t = new TwoChannels();
            t.Leader(t.W1, 1, "Ana", "Lobos");
            t.Leader(t.W2, 1, "Bia", "Corvos");

            // Act
            StringAssert.StartsWith("OK convite", t.Ask(t.W1, 1, "GUILD ALLY INVITE Corvos"));
            Assert.IsTrue(t.Lines(t.W2, 1).Contains("@EV ALLYINVITE;Lobos;Ana"), "o convite chegou ao líder no outro canal");
            StringAssert.StartsWith("OK sua guilda entrou", t.Ask(t.W2, 1, "GUILD ALLY ACCEPT"));

            // Assert: as cópias dos dois canais sabem da aliança; o @ALLY vem logo depois do @GUILD
            foreach (var w in new[] { t.W1, t.W2 })
            {
                Assert.AreEqual("Lobos", w.Guilds["Lobos"].Alliance);
                Assert.AreEqual("Lobos", w.Guilds["Corvos"].Alliance);
            }
            var bia = t.Lines(t.W2, 1);
            int guildAt = bia.FindLastIndex(l => l.StartsWith("@GUILD Corvos"));
            Assert.AreEqual("@ALLY Lobos|Lobos,Corvos", bia[guildAt + 1]);
            var view = new ClientState();
            foreach (var l in bia) view.Process(l);
            Assert.AreEqual("Lobos", view.AllyPrincipal);
            CollectionAssert.AreEqual(new[] { "Lobos", "Corvos" }, view.AllyGuilds);
        }

        [Test]
        public void FourthGuild_IsRefused_ThirdIsAccepted()
        {
            var t = new TwoChannels();
            t.Leader(t.W1, 1, "Ana", "Lobos");
            t.Leader(t.W2, 1, "Bia", "Corvos");
            t.Leader(t.W1, 2, "Cid", "Ursos");
            t.Leader(t.W2, 2, "Dan", "Gatos");
            t.LobosAndCorvos();

            // convites para duas guildas; a primeira que aceita entra, a segunda encontra a aliança cheia
            t.Ask(t.W1, 1, "GUILD ALLY INVITE Ursos");
            t.Ask(t.W1, 1, "GUILD ALLY INVITE Gatos");
            StringAssert.StartsWith("OK", t.Ask(t.W1, 2, "GUILD ALLY ACCEPT"));
            Assert.AreEqual("ERR a aliança já tem 3 guildas", t.Ask(t.W2, 2, "GUILD ALLY ACCEPT"));
            Assert.AreEqual("ERR a aliança já tem 3 guildas", t.Ask(t.W1, 1, "GUILD ALLY INVITE Gatos"));
            Assert.IsNull(t.W1.Guilds["Gatos"].Alliance);
            Assert.AreEqual(3, t.Realm.Guilds!.AllianceOf(t.Realm.Guilds.Guilds["Lobos"]).Count);
        }

        [Test]
        public void OnlyPrincipalLeaderInvitesAndKicks()
        {
            var t = new TwoChannels();
            t.Leader(t.W1, 1, "Ana", "Lobos");
            t.Leader(t.W2, 1, "Bia", "Corvos");
            t.Leader(t.W1, 2, "Cid", "Ursos");
            t.LobosAndCorvos();

            Assert.AreEqual("ERR só a guilda principal da aliança convida", t.Ask(t.W2, 1, "GUILD ALLY INVITE Ursos"));
            Assert.AreEqual("ERR só o líder da guilda principal expulsa da aliança", t.Ask(t.W2, 1, "GUILD ALLY KICK Lobos"));
            Assert.AreEqual("OK", t.Ask(t.W1, 1, "GUILD ALLY KICK Corvos"));
            Assert.IsNull(t.W2.Guilds["Lobos"].Alliance, "com só a principal sobrando, a aliança acaba");
            Assert.IsTrue(t.Lines(t.W2, 1).Last(l => l.StartsWith("@ALLY")) == "@ALLY NONE");
        }

        [Test]
        public void NoWarBetweenAllies_AndNoAllianceWhileAtWar()
        {
            var t = new TwoChannels();
            t.Leader(t.W1, 1, "Ana", "Lobos");
            t.Leader(t.W2, 1, "Bia", "Corvos");
            t.Leader(t.W1, 2, "Cid", "Ursos");
            t.LobosAndCorvos();

            Assert.AreEqual("ERR não dá para declarar guerra a uma guilda aliada", t.Ask(t.W2, 1, "GUILD WAR Lobos"));

            // Ursos declara guerra aos Corvos; com a declaração pendente, as duas não se aliam
            StringAssert.StartsWith("OK guerra declarada", t.Ask(t.W1, 2, "GUILD WAR Corvos"));
            t.Ask(t.W1, 1, "GUILD ALLY KICK Corvos");
            Assert.AreEqual("ERR saiam da guerra antes de se aliar", t.Ask(t.W1, 2, "GUILD ALLY INVITE Corvos"));
        }

        [Test]
        public void PrincipalLeaves_AllianceIsUndone_ForEveryGuild()
        {
            var t = new TwoChannels();
            t.Leader(t.W1, 1, "Ana", "Lobos");
            t.Leader(t.W2, 1, "Bia", "Corvos");
            t.Leader(t.W1, 2, "Cid", "Ursos");
            t.LobosAndCorvos();
            t.Ask(t.W1, 1, "GUILD ALLY INVITE Ursos"); t.Ask(t.W1, 2, "GUILD ALLY ACCEPT");

            Assert.AreEqual("OK aliança desfeita", t.Ask(t.W1, 1, "GUILD ALLY LEAVE"));

            foreach (var g in new[] { "Lobos", "Corvos", "Ursos" })
            {
                Assert.IsNull(t.W1.Guilds[g].Alliance, g);
                Assert.IsNull(t.W2.Guilds[g].Alliance, g);
                Assert.IsNull(t.GuildRepo.LoadAllGuilds().Single(x => x.Name == g).Alliance, "gravado: " + g);
            }
        }

        [Test]
        public void AlliesCannotAttackEachOther()
        {
            var t = new TwoChannels();
            t.Leader(t.W1, 1, "Ana", "Lobos");
            var bia = t.Leader(t.W2, 1, "Bia", "Corvos");
            t.Leader(t.W1, 2, "Cid", "Ursos");
            // o Cid (Ursos) entra no Canal 2 ao lado da Bia
            t.LobosAndCorvos();
            t.Ask(t.W1, 1, "GUILD ALLY INVITE Ursos"); t.Ask(t.W1, 2, "GUILD ALLY ACCEPT");
            t.Ask(t.W1, 2, "SELECT");
            t.W1.Disconnect(2); t.Round();
            t.Ask(t.W2, 2, $"AUTH cid {Pass}");
            StringAssert.StartsWith("OK", t.Ask(t.W2, 2, "PLAY Cid"));
            var cid = t.W2.GetCharacter(2)!;
            bia.X = 60; bia.Z = 60; cid.X = 60.5f; cid.Z = 60;

            StringAssert.Contains("guilda aliada", t.Ask(t.W2, 1, $"ATTACK {cid.Id}"));
        }

        [Test]
        public void AllianceChat_ReachesMembersOfEveryAlliedGuild_OnBothChannels()
        {
            var t = new TwoChannels();
            t.Leader(t.W1, 1, "Ana", "Lobos");
            t.Leader(t.W2, 1, "Bia", "Corvos");
            t.Leader(t.W2, 2, "Dan", "Gatos");   // fora da aliança
            t.LobosAndCorvos();

            Assert.AreEqual("OK", t.Ask(t.W2, 1, "ASAY bom dia, aliados"));

            Assert.IsTrue(t.Lines(t.W1, 1).Contains("@EV CHAT;alliance;Bia;bom dia, aliados"), "chegou à principal no Canal 1");
            Assert.IsTrue(t.Lines(t.W2, 1).Contains("@EV CHAT;alliance;Bia;bom dia, aliados"));
            Assert.IsFalse(t.Lines(t.W2, 2).Any(l => l.Contains(";alliance;")), "quem não é aliado não recebe");
            Assert.AreEqual("ERR sua guilda não está numa aliança", t.Ask(t.W2, 2, "ASAY oi"));
        }

        [Test]
        public void GuildSaveV2_KeepsTheAlliance_AndALoneOrBrokenAllianceIsCleanedOnLoad()
        {
            var lobos = new Guild { Name = "Lobos", Alliance = "Lobos" }; lobos.Allies.Add("Lobos"); lobos.Allies.Add("Corvos");
            lobos.Members["Ana"] = GuildRank.Leader;
            var corvos = new Guild { Name = "Corvos", Alliance = "Lobos" }; corvos.Members["Bia"] = GuildRank.Leader;
            var orfa = new Guild { Name = "Orfa", Alliance = "Sumida" }; orfa.Members["Eva"] = GuildRank.Leader;
            Guild RoundTrip(Guild g) => GuildSave.FromJson((IDictionary<string, object?>)MiniJson.Read(MiniJson.Write(GuildSave.ToJson(g), pretty: false))!);

            var svc = new GuildService(new NoPresence(), new NoEvents(), new[] { RoundTrip(lobos), RoundTrip(corvos), RoundTrip(orfa) });

            Assert.AreEqual(2, svc.AllianceOf(svc.Guilds["Corvos"]).Count);
            Assert.IsNull(svc.Guilds["Orfa"].Alliance, "principal que não existe: aliança desfeita");
        }

        private sealed class NoPresence : IGuildPresence { public int ChannelOf(string hero) => 0; }
        private sealed class NoEvents : IGuildEvents
        {
            public void ToHero(string hero, string line) { }
            public void Notice(string text) { }
            public void GuildChanged(Guild g) { }
            public void GuildRemoved(string name) { }
            public void WarChanged(GuildWar w) { }
        }
    }
}
