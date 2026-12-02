// Story: production/epics/cerco-ao-castelo/story-002-inscricao-insignias-anuncio.md (castle-siege.md §3.1–3.2; ADR-0015 Decisão 4)
// Inscrição com o Capitão da Fortaleza, Insígnias pelo mesmo caminho seguro do cofre e o anúncio dos 3 atacantes na quinta
// 12:00, inclusive atrasado quando o servidor liga depois. Dois canais e relógio falso.
#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.Server;
using Kezor.Core.Server.Realm;
using Kezor.Core.Time;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class SiegeRegistrationTests
    {
        /// <summary>Hora de Brasília (UTC−3) em dezembro de 2026: 6 = domingo, 7 = segunda, 8 = terça, 10 = quinta, 11 = sexta.</summary>
        private static DateTimeOffset Brt(int day, int hour, int minute) =>
            new DateTimeOffset(2026, 12, day, hour, minute, 0, TimeSpan.FromHours(-3)).ToUniversalTime();

        private const string Week = "2026-W50";

        /// <summary>Heróis, ranking e estado do Realm em memória; conta as gravações.</summary>
        private sealed class Repo : ICharacterRepository, IRealmStateRepository, IRankingRepository
        {
            private readonly InMemoryCharacterRepository _chars = new InMemoryCharacterRepository();
            public readonly InMemoryRealmStateRepository State = new InMemoryRealmStateRepository();
            public readonly List<RankingEntry> Rank = new List<RankingEntry>();
            public int StateSaves;
            /// <summary>Insígnias no inventário de cada herói no momento em que foi gravado (o repositório em memória guarda o objeto vivo).</summary>
            public readonly Dictionary<string, int> SavedInsignias = new Dictionary<string, int>();
            public Character? Load(string name) => _chars.Load(name);
            public void Save(Character c) { SavedInsignias[c.Name] = Insignias(c); _chars.Save(c); }
            public void Delete(string name) => _chars.Delete(name);
            public string? LoadRealmState(string key) => State.LoadRealmState(key);
            public void SaveRealmState(string key, string json) { StateSaves++; State.SaveRealmState(key, json); }
            public IEnumerable<RankingEntry> LoadRanking() => Rank.ToList();
            public void SaveRanking(IEnumerable<RankingEntry> entries) { }
        }

        /// <summary>Guildas gravadas como JSON: o que está no "disco" é o que foi gravado, não o objeto vivo.</summary>
        private sealed class JsonGuilds : IGuildRepository
        {
            private readonly Dictionary<string, string> _db = new Dictionary<string, string>();
            public IEnumerable<Guild> LoadAllGuilds() => _db.Values.Select(j => GuildSave.FromJson((IDictionary<string, object?>)MiniJson.Read(j)!)).ToList();
            public void SaveGuild(Guild g) => _db[g.Name] = MiniJson.Write(GuildSave.ToJson(g), pretty: false);
            public void DeleteGuild(string name) => _db.Remove(name);
        }

        /// <summary>Guilda principal de aliança com <paramref name="members"/> membros e uma aliada de 1 membro.</summary>
        private static void Alliance(IGuildRepository repo, string name, string leader, int members, string ally, int insignias = 0, string week = "")
        {
            var t = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
            var g = new Guild { Name = name, Created = t, Alliance = name, SiegeWeek = week, SiegeInsignias = insignias };
            g.AddMember(leader, GuildRank.Leader, t);
            for (int i = 1; i < members; i++) g.AddMember($"{name}{i}", GuildRank.Member, t);
            g.Allies.Add(name); g.Allies.Add(ally);
            var a = new Guild { Name = ally, Created = t, Alliance = name };
            a.AddMember(ally + "Chefe", GuildRank.Leader, t);
            repo.SaveGuild(g); repo.SaveGuild(a);
        }

        private sealed class Setup
        {
            public readonly FakeClock Clock;
            public readonly Repo Repo;
            public readonly InMemoryGuildRepository Guilds;
            public readonly GameServer W1, W2;
            public readonly Realm Realm;
            private readonly Dictionary<(GameServer, int), List<string>> _seen = new Dictionary<(GameServer, int), List<string>>();

            public Setup(DateTimeOffset start, Repo? repo = null, InMemoryGuildRepository? guilds = null)
            {
                Clock = new FakeClock(start);
                Repo = repo ?? new Repo();
                Guilds = guilds ?? new InMemoryGuildRepository();
                W1 = new GameServer(new SystemRandom(1), Repo, Opt(1), null, Guilds);
                W2 = new GameServer(new SystemRandom(2), Repo, Opt(2), null, Guilds);
                Realm = new RealmBuilder().WithClock(Clock).AddWorld(W1).AddWorld(W2).Build();
                W1.AttachRealm(Realm); W2.AttachRealm(Realm);
                Round();
            }

            private ServerOptions Opt(int channel) =>
                new ServerOptions { AllowGm = true, EventFirstDelay = 99999, AutosaveSeconds = 0, Channel = channel, Clock = Clock };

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

            /// <summary>Herói no jogo, no nível pedido, ao lado do Capitão.</summary>
            public Character Hero(GameServer w, int session, string name, int level)
            {
                StringAssert.StartsWith("OK", Ask(w, session, $"CREATE {name} GUA"));
                StringAssert.StartsWith("OK", Ask(w, session, $"GM LEVEL {level}"));
                var c = w.GetCharacter(session)!;
                var cap = w.Maps[c.MapId].Npcs.Single(n => n.Role == "siege");
                c.X = cap.X + 1f; c.Z = cap.Z;
                Round();
                return c;
            }

            public Guild Guild(string name) => Realm.Guilds!.Guilds[name];
        }

        private static int Insignias(Character c) => c.Inventory.Items().Where(x => x.item.Def == ItemDatabase.FortressInsignia).Sum(x => x.item.Quantity);

        [Test]
        public void Register_OnlyTheAllianceLeaderWithLevelAndMembers_DuringRegistration()
        {
            // Arrange: domingo 10:00 (Inscrição). Lobos: 20 membros, aliada Corvos. Ursos: 19 membros. Raposas: sem aliança.
            var guilds = new InMemoryGuildRepository();
            Alliance(guilds, "Lobos", "Ana", 20, "Corvos");
            Alliance(guilds, "Ursos", "Bia", 19, "Cervos");
            var t0 = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
            var solo = new Guild { Name = "Raposas", Created = t0 };
            solo.AddMember("Cid", GuildRank.Leader, t0);
            for (int i = 1; i < 25; i++) solo.AddMember("Raposas" + i, GuildRank.Member, t0);
            guilds.SaveGuild(solo);
            var t = new Setup(Brt(6, 10, 0), guilds: guilds);
            var ana = t.Hero(t.W1, 1, "Ana", 199);
            t.Hero(t.W2, 1, "Bia", 250);
            t.Hero(t.W2, 2, "Cid", 250);
            t.Hero(t.W1, 2, "Lobos1", 250);

            // Act + Assert: cada recusa, depois a inscrição
            StringAssert.Contains("nível 200", t.Ask(t.W1, 1, "SIEGE REGISTER"));
            StringAssert.StartsWith("OK", t.Ask(t.W1, 1, "GM LEVEL 210"));
            StringAssert.Contains("20 membros", t.Ask(t.W2, 1, "SIEGE REGISTER"));
            StringAssert.Contains("principal de uma aliança", t.Ask(t.W2, 2, "SIEGE REGISTER"));
            StringAssert.Contains("só o líder", t.Ask(t.W1, 2, "SIEGE REGISTER"));
            ana.X += 20; t.Round();
            StringAssert.Contains("Capitão", t.Ask(t.W1, 1, "SIEGE REGISTER"));
            ana.X -= 20; t.Round();
            Assert.AreEqual("OK a guilda Lobos está inscrita no cerco de sábado", t.Ask(t.W1, 1, "SIEGE REGISTER"));
            StringAssert.Contains("já está inscrita", t.Ask(t.W1, 1, "SIEGE REGISTER"));

            // a inscrição fica gravada na guilda
            Assert.AreEqual(Week, guilds.LoadAllGuilds().Single(g => g.Name == "Lobos").SiegeWeek);

            // fora da Inscrição (terça) ninguém se inscreve
            t.Clock.Set(Brt(8, 0, 0)); t.Round();
            StringAssert.Contains("domingo 00:00 a segunda 23:59", t.Ask(t.W2, 1, "SIEGE REGISTER"));
        }

        [Test]
        public void Register_TheOwnerAndItsAlliesDefend()
        {
            var guilds = new InMemoryGuildRepository();
            Alliance(guilds, "Lobos", "Ana", 20, "Corvos");
            var repo = new Repo();
            repo.State.SaveRealmState(CastleState.Key, MiniJson.Write(new CastleState { Owner = "Corvos" }.ToJson(), pretty: false));
            var t = new Setup(Brt(7, 20, 0), repo, guilds);
            t.Hero(t.W1, 1, "Ana", 210);

            StringAssert.Contains("defendem", t.Ask(t.W1, 1, "SIEGE REGISTER"));
        }

        [Test]
        public void Insignias_LeaveTheInventoryOnTuesday_AndARefusalGivesThemBack()
        {
            // Arrange: Lobos inscrita nesta semana; Ursos não. Terça 09:00.
            var guilds = new InMemoryGuildRepository();
            Alliance(guilds, "Lobos", "Ana", 20, "Corvos", week: Week);
            Alliance(guilds, "Ursos", "Bia", 20, "Cervos");
            var t = new Setup(Brt(8, 9, 0), guilds: guilds);
            var ana = t.Hero(t.W1, 1, "Ana", 210);
            var bia = t.Hero(t.W2, 1, "Bia", 210);
            ana.Inventory.TryAdd(new Item(ItemDatabase.FortressInsignia) { Quantity = 7 }, out _);
            bia.Inventory.TryAdd(new Item(ItemDatabase.FortressInsignia) { Quantity = 4 }, out _);

            // Act: Ana entrega 5; Bia tenta entregar 3 sem inscrição
            StringAssert.Contains("não tem essa quantidade", t.Ask(t.W1, 1, "SIEGE INSIGNIA 8"));
            Assert.AreEqual("OK 5 Insígnia(s) entregue(s); a guilda Lobos tem 5", t.Ask(t.W1, 1, "SIEGE INSIGNIA 5"));
            StringAssert.Contains("não está inscrita", t.Ask(t.W2, 1, "SIEGE INSIGNIA 3"));

            // Assert: Ana ficou com 2, a guilda tem 5 e foi gravada junto com o herói; Bia recebeu as dela de volta
            Assert.AreEqual(2, Insignias(ana));
            Assert.AreEqual(5, t.Guild("Lobos").SiegeInsignias);
            Assert.AreEqual(5, guilds.LoadAllGuilds().Single(g => g.Name == "Lobos").SiegeInsignias);
            Assert.AreEqual(2, Insignias(t.Repo.Load("Ana")!), "o herói foi gravado sem as Insígnias entregues");
            Assert.AreEqual(4, Insignias(bia));
            Assert.AreEqual(0, t.W1.OpenGoldOps + t.W2.OpenGoldOps);
            t.Round();   // a confirmação do canal chega ao Realm
            Assert.AreEqual(0, t.Realm.OpenGoldOps);

            // fora da terça, o canal recusa sem mexer no inventário
            t.Clock.Set(Brt(9, 0, 0)); t.Round();
            StringAssert.Contains("terça", t.Ask(t.W1, 1, "SIEGE INSIGNIA 1"));
            Assert.AreEqual(2, Insignias(ana));
        }

        [Test]
        public void Insignias_ChannelStopsMidHandIn_TheRealmSavesTheMatchingSnapshot()
        {
            // Arrange
            var guilds = new InMemoryGuildRepository();
            Alliance(guilds, "Lobos", "Ana", 20, "Corvos", week: Week);
            var t = new Setup(Brt(8, 9, 0), guilds: guilds);
            var ana = t.Hero(t.W1, 1, "Ana", 210);
            ana.Inventory.TryAdd(new Item(ItemDatabase.FortressInsignia) { Quantity = 9 }, out _);

            // Act: o pedido sai e o canal para antes da resposta (o Realm decide pela ordem da fila)
            Assert.AreSame(GameServer.Deferred, t.W1.Handle(1, "SIEGE INSIGNIA 6"));
            ana.Gold += 77;   // progresso depois do pedido: só o resgate grava
            t.W1.SaveAllStopping();
            t.Realm.Pump(); t.Realm.Pump();

            // Assert: guilda com 6, herói gravado com 3 e com o ouro novo
            Assert.AreEqual(6, t.Guild("Lobos").SiegeInsignias);
            var saved = t.Repo.Load("Ana")!;
            Assert.AreEqual(3, Insignias(saved));
            Assert.AreEqual(ana.Gold, saved.Gold);
        }

        [Test]
        public void Announcement_OnThursdayNoon_PicksTheTopThree_SavesTheWeek_AndTellsBothChannels()
        {
            // Arrange: quatro inscritas; pontos = insígnias × 5 + membros + nível do líder ÷ 4
            var guilds = new InMemoryGuildRepository();
            Alliance(guilds, "Lobos", "Ana", 20, "Corvos", insignias: 10, week: Week);   // 50 + 20 + 52 = 122
            Alliance(guilds, "Ursos", "Bia", 30, "Cervos", insignias: 2, week: Week);    // 10 + 30 + 50 = 90
            Alliance(guilds, "Linces", "Cid", 25, "Gansos", insignias: 4, week: Week);   // 20 + 25 + 50 = 95
            Alliance(guilds, "Touros", "Duda", 20, "Patos", insignias: 1, week: Week);   //  5 + 20 + 50 = 75
            Alliance(guilds, "Velhos", "Eli", 40, "Bodes", insignias: 50, week: "2026-W49");   // semana passada: não conta
            var repo = new Repo();
            repo.Rank.Add(new RankingEntry { Name = "Ana", Level = 208 });
            foreach (var n in new[] { "Bia", "Cid", "Duda", "Eli" }) repo.Rank.Add(new RankingEntry { Name = n, Level = 200 });
            var t = new Setup(Brt(10, 11, 59), repo, guilds);
            t.Hero(t.W1, 1, "Fia", 10);
            t.Hero(t.W2, 1, "Gil", 10);
            Assert.AreEqual(0, t.Realm.SiegeAttackers.Count, "antes de quinta 12:00 não há anúncio");

            // Act
            t.Clock.Set(Brt(10, 12, 0)); t.Round(); t.Round();

            // Assert: os 3 maiores, gravados e anunciados nos dois canais
            CollectionAssert.AreEqual(new[] { "Lobos", "Linces", "Ursos" }, t.Realm.SiegeAttackers.Select(a => a.Guild).ToArray());
            Assert.AreEqual(122, t.Realm.SiegeAttackers[0].Points);
            CollectionAssert.AreEqual(new[] { "Corvos" }, t.Realm.SiegeAttackers[0].Allies);
            var saved = repo.State.LoadRealmState("siege:" + Week.ToLowerInvariant());
            Assert.IsNotNull(saved);
            StringAssert.Contains("Linces", saved);
            foreach (var w in new[] { t.W1, t.W2 })
            {
                CollectionAssert.AreEqual(new[] { "Lobos", "Linces", "Ursos" }, w.SiegeAttackers.Select(a => a.Guild).ToArray());
                StringAssert.Contains("Lobos (122), Linces (95), Ursos (90)", t.Lines(w, 1).Single(l => l.Contains("[Cerco]")));
            }
            StringAssert.Contains("atacantes: Lobos, Linces, Ursos", t.Ask(t.W1, 1, "SIEGE INFO"));

            // mais um passo não repete o anúncio
            t.Clock.Set(Brt(10, 13, 0)); t.Round();
            Assert.AreEqual(1, t.Lines(t.W1, 1).Count(l => l.Contains("[Cerco]")));
        }

        [Test]
        public void Announcement_ServerStartsOnFriday_AnnouncesLate_ButOnlyOnce()
        {
            // Arrange: sexta 10:00, Lobos inscrita, sem anúncio gravado
            var guilds = new InMemoryGuildRepository();
            Alliance(guilds, "Lobos", "Ana", 20, "Corvos", insignias: 3, week: Week);
            var repo = new Repo();

            // Act: liga
            var t = new Setup(Brt(11, 10, 0), repo, guilds);

            // Assert: anunciou ao ligar e gravou
            CollectionAssert.AreEqual(new[] { "Lobos" }, t.Realm.SiegeAttackers.Select(a => a.Guild).ToArray());
            CollectionAssert.AreEqual(new[] { "Lobos" }, t.W2.SiegeAttackers.Select(a => a.Guild).ToArray());
            int saves = repo.StateSaves;
            Assert.Greater(saves, 0);

            // Act: reinicia na mesma semana: o anúncio gravado é lido, não refeito
            var again = new Setup(Brt(11, 11, 0), repo, guilds);
            CollectionAssert.AreEqual(new[] { "Lobos" }, again.W1.SiegeAttackers.Select(a => a.Guild).ToArray());
            Assert.AreEqual(saves, repo.StateSaves);
        }

        [Test]
        public void SingleServerWithoutRealm_RegistersHandsInInsigniasAndAnnounces_WithTheSameRules()
        {
            // Arrange: o servidor que o próprio cliente sobe no editor não tem Realm; as guildas são locais. Domingo 10:00.
            var guilds = new JsonGuilds();
            Alliance(guilds, "Lobos", "Ana", 20, "Corvos");
            var clock = new FakeClock(Brt(6, 10, 0));
            var repo = new Repo();
            var w = new GameServer(new SystemRandom(3), repo,
                new ServerOptions { AllowGm = true, EventFirstDelay = 99999, AutosaveSeconds = 0, Clock = clock }, null, guilds);
            var lines = new List<string>();
            string Ask(string line) { var r = w.Handle(1, line); w.Tick(0f); var o = w.DrainOutbox(1); if (o != null) lines.AddRange(o); return r; }
            StringAssert.StartsWith("OK", Ask("CREATE Ana GUA"));
            StringAssert.StartsWith("OK", Ask("GM LEVEL 210"));
            var ana = w.GetCharacter(1)!;
            var cap = w.Maps[ana.MapId].Npcs.Single(n => n.Role == "siege");
            ana.X = cap.X + 1f; ana.Z = cap.Z;

            // Act + Assert: inscrição no domingo, Insígnias na terça (fora dela, recusa), anúncio na quinta 12:00
            Assert.AreEqual("OK a guilda Lobos está inscrita no cerco de sábado", Ask("SIEGE REGISTER"));
            Assert.AreEqual(Week, guilds.LoadAllGuilds().Single(g => g.Name == "Lobos").SiegeWeek, "a inscrição foi gravada");
            ana.Inventory.TryAdd(new Item(ItemDatabase.FortressInsignia) { Quantity = 7 }, out _);
            StringAssert.Contains("terça", Ask("SIEGE INSIGNIA 5"));
            clock.Set(Brt(8, 9, 0));
            Assert.AreEqual("OK 5 Insígnia(s) entregue(s); a guilda Lobos tem 5", Ask("SIEGE INSIGNIA 5"));
            Assert.AreEqual(2, Insignias(ana));
            Assert.AreEqual(5, guilds.LoadAllGuilds().Single(g => g.Name == "Lobos").SiegeInsignias, "a guilda foi gravada com as Insígnias");
            Assert.AreEqual(2, repo.SavedInsignias["Ana"], "e o herói, sem elas");
            Assert.IsFalse(w.IsSiegeLocked("Lobos"), "antes do anúncio ninguém está travado");

            clock.Set(Brt(10, 12, 1));
            Ask("SIEGE INFO"); w.Tick(1.1f);
            var o2 = w.DrainOutbox(1); if (o2 != null) lines.AddRange(o2);
            Assert.IsTrue(lines.Any(l => l.Contains("disputada por: Lobos")), "o anúncio sai no chat: " + string.Join(" / ", lines.Where(l => l.Contains("SYS")).TakeLast(3)));
            Assert.IsTrue(w.IsSiegeLocked("Lobos"), "a atacante fica travada na semana do cerco");
            Assert.AreEqual(GuildService.SiegeLockedText, Ask("GUILD DISBAND"), "e o comando de guilda respeita a trava");
        }

        [Test]
        public void InsigniaDrop_OnlyFromLevel80Monsters_AboutThreePerThousand()
        {
            // Arrange: mesma semente, monstro nível 80 e nível 79
            var high = new MonsterDefinition { Id = 900, Name = "Teste80", Level = 80 };
            var low = new MonsterDefinition { Id = 901, Name = "Teste79", Level = 79 };
            var rng = new SystemRandom(42);

            // Act
            int fromHigh = 0, fromLow = 0;
            for (int i = 0; i < 20000; i++)
            {
                fromHigh += DropSystem.Roll(high, rng).Count(d => d.Def == ItemDatabase.FortressInsignia);
                fromLow += DropSystem.Roll(low, rng).Count(d => d.Def == ItemDatabase.FortressInsignia);
            }

            // Assert: 3‰ de 20 000 = 60
            Assert.AreEqual(0, fromLow);
            Assert.That(fromHigh, Is.InRange(35, 90));
        }
    }
}
