// Story: production/epics/guildas-compartilhadas/story-006-travas-da-semana-do-cerco.md (ADR-0016 Decisão 12; castle-siege.md §3.1)
// De quinta 12:00 a sábado 21:10, a dona, as aliadas dela e as alianças atacantes não saem, não expulsam, não dissolvem, não
// mudam de aliança e não apagam membro. Convidar continua livre. Quem não está no cerco segue normal.
#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Kezor.Core;
using Kezor.Core.Server;
using Kezor.Core.Server.Realm;
using Kezor.Core.Time;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class GuildSiegeLockTests
    {
        private const string Pass = "segredo123";
        private const string Week = "2026-W50";
        private const string Locked = GuildService.SiegeLockedText;

        /// <summary>Hora de Brasília (UTC−3) em dezembro de 2026: 10 = quinta, 11 = sexta, 12 = sábado.</summary>
        private static DateTimeOffset Brt(int day, int hour, int minute) =>
            new DateTimeOffset(2026, 12, day, hour, minute, 0, TimeSpan.FromHours(-3)).ToUniversalTime();

        private static readonly DateTime T0 = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);

        private static Guild NewGuild(InMemoryGuildRepository repo, string name, string leader, int members, string? alliance = null, params string[] allies)
        {
            var g = new Guild { Name = name, Created = T0, Alliance = alliance };
            g.AddMember(leader, GuildRank.Leader, T0);
            for (int i = 1; i < members; i++) g.AddMember($"{name}{i}", GuildRank.Member, T0);
            foreach (var a in allies) g.Allies.Add(a);
            repo.SaveGuild(g);
            return g;
        }

        /// <summary>
        /// Lobos (inscrita, aliada Corvos) ataca a dona Ursos (aliada Cervos). Raposas fica de fora. O relógio começa na quinta 11:59.
        /// </summary>
        private sealed class Setup
        {
            public readonly FakeClock Clock = new FakeClock(Brt(10, 11, 59));
            public readonly InMemoryGuildRepository Guilds = new InMemoryGuildRepository();
            public readonly InMemoryCharacterRepository Chars = new InMemoryCharacterRepository();
            public readonly InMemoryAccountRepository Accounts = new InMemoryAccountRepository();
            public readonly GameServer W1, W2;
            public readonly Realm Realm;
            private readonly Dictionary<(GameServer, int), List<string>> _seen = new Dictionary<(GameServer, int), List<string>>();

            public Setup()
            {
                var lobos = NewGuild(Guilds, "Lobos", "Ana", 20, "Lobos", "Lobos", "Corvos");
                lobos.SiegeWeek = Week; Guilds.SaveGuild(lobos);
                NewGuild(Guilds, "Corvos", "Bia", 3, "Lobos");
                NewGuild(Guilds, "Ursos", "Cid", 5, "Ursos", "Ursos", "Cervos");
                NewGuild(Guilds, "Cervos", "Duda", 3, "Ursos");
                NewGuild(Guilds, "Raposas", "Eli", 3);
                var state = new InMemoryRealmStateRepository();
                state.SaveRealmState(CastleState.Key, MiniJson.Write(new CastleState { Owner = "Ursos" }.ToJson(), pretty: false));
                var repo = new StateChars(Chars, state);
                W1 = new GameServer(new SystemRandom(1), repo, Opt(1), Accounts, Guilds);
                W2 = new GameServer(new SystemRandom(2), repo, Opt(2), Accounts, Guilds);
                Realm = new RealmBuilder().WithClock(Clock).AddWorld(W1).AddWorld(W2).Build();
                W1.AttachRealm(Realm); W2.AttachRealm(Realm);
                Round();
            }

            private ServerOptions Opt(int channel) => new ServerOptions
                { RequireAccounts = true, AllowGm = true, PasswordIterations = 1000, EventFirstDelay = 99999, AutosaveSeconds = 0, Channel = channel, Clock = Clock };

            public void At(DateTimeOffset when) { Clock.Set(when); Round(); Round(); }

            public List<string> Lines(GameServer w, int session) => _seen.TryGetValue((w, session), out var l) ? l : _seen[(w, session)] = new List<string>();

            public void Round()
            {
                Realm.Pump(); Realm.AdvanceGuildTime(0.1); W1.Tick(0f); W2.Tick(0f);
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

            public string Cmd(string hero, string op, string? arg = null) => Realm.Guilds!.Command(hero, op, arg);
        }

        private sealed class StateChars : ICharacterRepository, IRealmStateRepository
        {
            private readonly InMemoryCharacterRepository _chars;
            private readonly InMemoryRealmStateRepository _state;
            public StateChars(InMemoryCharacterRepository chars, InMemoryRealmStateRepository state) { _chars = chars; _state = state; }
            public Kezor.Core.Characters.Character? Load(string name) => _chars.Load(name);
            public void Save(Kezor.Core.Characters.Character c) => _chars.Save(c);
            public void Delete(string name) => _chars.Delete(name);
            public string? LoadRealmState(string key) => _state.LoadRealmState(key);
            public void SaveRealmState(string key, string json) => _state.SaveRealmState(key, json);
        }

        [Test]
        public void BeforeTheAnnouncement_NothingIsLocked()
        {
            var t = new Setup();

            Assert.AreEqual("OK você saiu da guilda", t.Cmd("Lobos1", "LEAVE"));
            Assert.IsFalse(t.W1.IsSiegeLocked("Ursos"));
        }

        [Test]
        public void FromThursdayNoon_OwnerAttackersAndAlliesAreLocked_OthersAreFree()
        {
            // Arrange: o anúncio de quinta 12:00 trava as alianças do cerco
            var t = new Setup();
            t.At(Brt(11, 10, 0));

            // Act + Assert: sair, expulsar, dissolver e mexer na aliança: travado
            Assert.AreEqual(Locked, t.Cmd("Lobos1", "LEAVE"));
            Assert.AreEqual(Locked, t.Cmd("Ana", "KICK", "Lobos2"));
            Assert.AreEqual(Locked, t.Cmd("Cid", "DISBAND"));
            Assert.AreEqual(Locked, t.Cmd("Bia", "ALLYLEAVE"));
            Assert.AreEqual(Locked, t.Cmd("Cid", "ALLYKICK", "Cervos"));
            Assert.AreEqual(Locked, t.Cmd("Eli", "ALLYINVITE", "Cervos"), "convidar uma guilda travada para outra aliança");
            Assert.AreEqual(Locked, t.Cmd("Ana", "ALLYINVITE", "Raposas"), "aliança atacante não recebe guilda nova");

            // convidar membro novo continua livre; quem está fora do cerco segue normal
            Assert.AreEqual("ERR jogador não encontrado", t.Cmd("Ana", "INVITE", "Raposas1"), "o convite passa pela trava (só falha porque o herói está offline)");
            Assert.AreEqual("OK você saiu da guilda", t.Cmd("Raposas2", "LEAVE"));

            // as cópias dos canais sabem quem está travado
            foreach (var w in new[] { t.W1, t.W2 })
            {
                foreach (var g in new[] { "Lobos", "Corvos", "Ursos", "Cervos" }) Assert.IsTrue(w.IsSiegeLocked(g), g);
                Assert.IsFalse(w.IsSiegeLocked("Raposas"));
            }
        }

        [Test]
        public void AtSaturday2110_TheLocksEnd()
        {
            var t = new Setup();
            t.At(Brt(12, 21, 9));
            Assert.AreEqual(Locked, t.Cmd("Lobos1", "LEAVE"));

            t.At(Brt(12, 21, 10));

            Assert.AreEqual("OK você saiu da guilda", t.Cmd("Lobos1", "LEAVE"));
            Assert.IsFalse(t.W2.IsSiegeLocked("Ursos"));
        }

        [Test]
        public void GuildLeaveFromTheChannel_AndDeletingALockedMember_AreRefused()
        {
            // Arrange: a conta "corvos" tem o herói Corvos1 (membro dos Corvos) e entra no Canal 2 na sexta
            var t = new Setup();
            t.At(Brt(11, 10, 0));
            StringAssert.StartsWith("OK", t.Ask(t.W2, 1, $"REGISTER corvos {Pass}"));
            StringAssert.StartsWith("OK criado", t.Ask(t.W2, 1, "CREATE Corvos1 GUA"));
            StringAssert.StartsWith("OK criado", t.Ask(t.W2, 1, "CREATE Corvos2 ARC"));

            // Act + Assert: apagar o membro travado é recusado
            Assert.AreEqual(Locked, t.Ask(t.W2, 1, "DELCHAR Corvos1 Corvos1"));

            // e sair pelo comando do canal também
            StringAssert.StartsWith("OK", t.Ask(t.W2, 1, "PLAY Corvos2"));
            t.Realm.Guilds!.Guilds["Corvos"].AddMember("Corvos2", GuildRank.Member, T0);
            t.Realm.Guilds.Changed(t.Realm.Guilds.Guilds["Corvos"]); t.Round();
            Assert.AreEqual(Locked, t.Ask(t.W2, 1, "GUILD LEAVE"));
        }
    }
}
