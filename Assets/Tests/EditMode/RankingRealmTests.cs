// Story: production/epics/guildas-compartilhadas/story-002-ranking-no-realm.md (ADR-0016, Decisão 14)
// Ranking único no Realm: dois canais somam os heróis no mesmo ranking, apagar tira do ranking pelo Realm e o Realm grava
// quando muda, no máximo a cada 60 s; o canal ligado ao Realm não grava por cima.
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
using NUnit.Framework;

namespace Kezor.Tests
{
    public class RankingRealmTests
    {
        private const string Pass = "segredo123";

        private static ServerOptions Options(int channel) =>
            new ServerOptions { RequireAccounts = true, AllowGm = true, PasswordIterations = 1000, EventFirstDelay = 99999, AutosaveSeconds = 0, Channel = channel };

        /// <summary>Heróis em memória que também guardam o ranking e contam as gravações.</summary>
        private sealed class RankRepo : ICharacterRepository, IRankingRepository
        {
            private readonly InMemoryCharacterRepository _chars = new InMemoryCharacterRepository();
            public List<RankingEntry> Saved = new List<RankingEntry>();
            public int Saves;
            public Character? Load(string name) => _chars.Load(name);
            public void Save(Character c) => _chars.Save(c);
            public void Delete(string name) => _chars.Delete(name);
            public IEnumerable<RankingEntry> LoadRanking() => Saved.ToList();
            public void SaveRanking(IEnumerable<RankingEntry> entries) { Saves++; Saved = entries.Select(e => new RankingEntry { Name = e.Name, Class = e.Class, Level = e.Level, Rebirths = e.Rebirths, Experience = e.Experience }).ToList(); }
        }

        private sealed class TwoChannels
        {
            public readonly RankRepo Repo;
            public readonly InMemoryAccountRepository Accounts = new InMemoryAccountRepository();
            public readonly InMemoryGuildRepository GuildRepo = new InMemoryGuildRepository();
            public readonly GameServer W1, W2;
            public readonly Realm Realm;
            private readonly Dictionary<(GameServer, int), List<string>> _seen = new Dictionary<(GameServer, int), List<string>>();

            public TwoChannels(RankRepo? repo = null)
            {
                Repo = repo ?? new RankRepo();
                W1 = new GameServer(new SystemRandom(1), Repo, Options(1), Accounts, GuildRepo);
                W2 = new GameServer(new SystemRandom(2), Repo, Options(2), Accounts, GuildRepo);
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

            public string LastRank(GameServer w, int session) => Lines(w, session).Last(l => l.StartsWith("@RANK "));

            public Character Hero(GameServer w, int session, string name, int level)
            {
                StringAssert.StartsWith("OK", Ask(w, session, $"REGISTER {name.ToLowerInvariant()} {Pass}"));
                StringAssert.StartsWith("OK criado", Ask(w, session, $"CREATE {name} GUA"));
                StringAssert.StartsWith("OK", Ask(w, session, $"PLAY {name}"));
                StringAssert.StartsWith("OK", Ask(w, session, $"GM LEVEL {level}"));
                Round();
                return w.GetCharacter(session) ?? throw new AssertionException("herói não entrou");
            }
        }

        [Test]
        public void ArenaRanking_PointsSentByOneChannel_ShowInTheOther()
        {
            var t = new TwoChannels();
            t.Hero(t.W1, 1, "Ana", 150);
            t.Hero(t.W2, 1, "Bia", 150);

            t.Realm.Post(new ArenaPointsSubmit(1, "Ana", (int)CharacterClass.Warden, t.W1.ArenaWeekNow, 17));
            t.Round();
            var reply = t.Ask(t.W2, 1, "RANKING ARENA");

            Assert.AreEqual("OK você ainda não pontuou na Arena desta semana", reply);
            StringAssert.StartsWith("@RANK ARENA|1;Ana;", t.LastRank(t.W2, 1));
            StringAssert.Contains(";17;", t.LastRank(t.W2, 1));
        }

        [Test]
        public void ArenaChampion_ComesFromTheRealm_ToBothChannels()
        {
            // Arrange: Ana (Canal 1) venceu a semana passada; Bia joga no Canal 2
            var t = new TwoChannels();
            t.Hero(t.W1, 1, "Ana", 150);
            t.Hero(t.W2, 1, "Bia", 150);
            t.Realm.Post(new ArenaPointsSubmit(1, "Ana", (int)CharacterClass.Warden, t.W1.ArenaWeekNow - 1, 30));
            t.Round();

            // Act: o Realm confere o campeão (uma vez por segundo)
            t.Realm.AdvanceGuildTime(1.1);
            t.Round(); t.Round();

            // Assert
            Assert.AreEqual("Ana", t.Realm.ArenaChampionNow);
            Assert.AreEqual("Ana", t.W1.ArenaChampion);
            Assert.AreEqual("Ana", t.W2.ArenaChampion);
            Assert.Contains("@EV CHAMP;Ana", t.Lines(t.W2, 1));
        }

        [Test]
        public void Ranking_SumsHeroesFromBothChannels()
        {
            // Arrange: Ana nível 120 no Canal 1, Bia nível 130 no Canal 2
            var t = new TwoChannels();
            t.Hero(t.W1, 1, "Ana", 120);
            t.Hero(t.W2, 1, "Bia", 130);

            // Act: Ana pergunta no Canal 1
            var reply = t.Ask(t.W1, 1, "RANKING");

            // Assert: a Bia, do outro canal, está à frente; o canal sozinho não a conhece
            Assert.AreEqual("OK você está em 2º lugar", reply);
            var line = t.LastRank(t.W1, 1);
            StringAssert.StartsWith("@RANK GERAL|1;Bia;", line);
            StringAssert.Contains("|2;Ana;", line);
            Assert.IsNull(t.W1.Ranking.Get("Bia"), "o ranking veio do Realm, não da cópia do canal");
            Assert.AreEqual(130, t.Realm.Ranking.Get("Bia")?.Level);
        }

        [Test]
        public void RankingClassAndGuilds_ComeFromTheRealm()
        {
            var t = new TwoChannels();
            var ana = t.Hero(t.W1, 1, "Ana", 120);
            var bia = t.Hero(t.W2, 1, "Bia", 130);
            foreach (var (w, c) in new[] { (t.W1, ana), (t.W2, bia) })
            {
                c.Gold = 2_000_000;
                var hadrik = w.Map.Npcs.Single(n => n.Role == "guild");
                c.X = hadrik.X + 1.5f; c.Z = hadrik.Z;
            }
            StringAssert.StartsWith("OK guilda Lobos criada", t.Ask(t.W1, 1, "GUILD CREATE Lobos"));
            StringAssert.StartsWith("OK guilda Corvos criada", t.Ask(t.W2, 1, "GUILD CREATE Corvos"));

            // ranking da classe: a coluna de guilda vem do Realm
            Assert.AreEqual("OK você está em 2º lugar", t.Ask(t.W1, 1, "RANKING GUA"));
            StringAssert.Contains("|1;Bia;0;130;0;Corvos", t.LastRank(t.W1, 1));

            // ranking de guildas: as duas, a do outro canal com mais pontos
            Assert.AreEqual("OK ranking de guildas", t.Ask(t.W1, 1, "RANKING GUILDAS"));
            StringAssert.StartsWith("@RANK GUILDAS|1;Corvos;130;1;0;0;0|2;Lobos;120;1;0;0;0", t.LastRank(t.W1, 1));

            // tipo inválido: o canal responde sem perguntar ao Realm
            StringAssert.StartsWith("ERR use RANKING", t.W1.Handle(1, "RANKING XYZ"));
        }

        [Test]
        public void DeleteHero_LeavesTheRealmRanking()
        {
            var t = new TwoChannels();
            t.Hero(t.W1, 1, "Ana", 120);
            t.Hero(t.W2, 1, "Bia", 130);
            Assert.IsNotNull(t.Realm.Ranking.Get("Bia"));

            StringAssert.StartsWith("OK", t.Ask(t.W2, 1, "SELECT"));
            StringAssert.StartsWith("OK Bia foi apagado", t.Ask(t.W2, 1, "DELCHAR Bia Bia"));

            Assert.IsNull(t.Realm.Ranking.Get("Bia"));
            Assert.AreEqual("OK você está em 1º lugar", t.Ask(t.W1, 1, "RANKING"));
        }

        [Test]
        public void RealmSavesWhenChanged_AtMostEvery60Seconds_ChannelsDoNotSave()
        {
            // Arrange: o banco já tem um herói antigo; o Realm carrega dele
            var repo = new RankRepo();
            repo.Saved.Add(new RankingEntry { Name = "Velho", Class = CharacterClass.Warden, Level = 300 });
            var t = new TwoChannels(repo);
            t.Hero(t.W1, 1, "Ana", 120);
            Assert.AreEqual(300, t.Realm.Ranking.Get("Velho")?.Level, "o Realm carregou o ranking do banco");

            // Act + Assert: o canal ligado ao Realm não grava o ranking
            t.W1.SaveAll(); t.W2.SaveAll();
            Assert.AreEqual(0, repo.Saves, "canal com Realm não grava por cima");

            t.Realm.AdvanceGuildTime(30);
            Assert.AreEqual(0, repo.Saves, "antes de 60 s não grava");
            t.Realm.AdvanceGuildTime(31);
            Assert.AreEqual(1, repo.Saves, "mudou e passou 60 s: grava");
            CollectionAssert.AreEquivalent(new[] { "Velho", "Ana" }, repo.Saved.Select(e => e.Name).ToArray());

            t.Realm.AdvanceGuildTime(61);
            Assert.AreEqual(1, repo.Saves, "sem mudança não grava");

            StringAssert.StartsWith("OK", t.Ask(t.W1, 1, "GM LEVEL 140"));
            t.Realm.SaveRanking();   // desligamento
            Assert.AreEqual(2, repo.Saves);
            Assert.AreEqual(140, repo.Saved.Single(e => e.Name == "Ana").Level);
        }

        [Test]
        public void WithoutRealm_RankingIsLocalAndUnchanged()
        {
            var repo = new RankRepo();
            var w = new GameServer(new SystemRandom(1), repo, Options(1), new InMemoryAccountRepository(), new InMemoryGuildRepository());
            StringAssert.StartsWith("OK", w.Handle(1, $"REGISTER ana {Pass}"));
            StringAssert.StartsWith("OK criado", w.Handle(1, "CREATE Ana GUA"));
            StringAssert.StartsWith("OK", w.Handle(1, "PLAY Ana"));
            w.DrainOutbox(1);

            Assert.AreEqual("OK você está em 1º lugar", w.Handle(1, "RANKING"));
            StringAssert.StartsWith("@RANK GERAL|1;Ana;0;1;0;", w.DrainOutbox(1)!.Last(l => l.StartsWith("@RANK ")));
            w.SaveAll();
            Assert.AreEqual(1, repo.Saves, "sem Realm o canal grava o ranking");
        }
    }
}
