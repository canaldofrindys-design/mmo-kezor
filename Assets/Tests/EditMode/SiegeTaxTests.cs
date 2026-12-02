// Story: production/epics/cerco-ao-castelo/story-009-imposto.md (castle-siege.md §3.7; ADR-0016 Decisão 6)
// A dona escolhe o imposto (0–10%) de 2 h depois do cerco até o próximo; a loja e a Forja Arcana cobram por cima do preço e o ouro
// vai para o cofre da dona pelo Realm (sempre aceito; sem dona ou na batalha, vira dreno). Baú e Hadrik são isentos.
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
    public class SiegeTaxTests
    {
        /// <summary>Hora de Brasília (UTC−3) em dezembro de 2026: 6 = domingo, 12 = sábado.</summary>
        private static DateTimeOffset Brt(int day, int hour, int minute) =>
            new DateTimeOffset(2026, 12, day, hour, minute, 0, TimeSpan.FromHours(-3)).ToUniversalTime();

        /// <summary>Heróis, ranking e estado do Realm em memória; conta as gravações.</summary>
        private sealed class Repo : ICharacterRepository, IRealmStateRepository, IRankingRepository
        {
            private readonly InMemoryCharacterRepository _chars = new InMemoryCharacterRepository();
            public readonly InMemoryRealmStateRepository State = new InMemoryRealmStateRepository();
            public readonly List<RankingEntry> Rank = new List<RankingEntry>();
            public int StateSaves;
            public Character? Load(string name) => _chars.Load(name);
            /// <summary>Ouro de cada herói na última gravação (o repositório em memória guarda o próprio objeto, que muda depois).</summary>
            public readonly Dictionary<string, long> SavedGold = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            public void Save(Character c) { SavedGold[c.Name] = c.Gold; _chars.Save(c); }
            public void Delete(string name) => _chars.Delete(name);
            public string? LoadRealmState(string key) => State.LoadRealmState(key);
            public void SaveRealmState(string key, string json) { StateSaves++; State.SaveRealmState(key, json); }
            public IEnumerable<RankingEntry> LoadRanking() => Rank.ToList();
            public void SaveRanking(IEnumerable<RankingEntry> entries) { }
        }

        private sealed class Setup
        {
            public readonly FakeClock Clock;
            public readonly Repo Repo;
            public readonly IGuildRepository Guilds;
            public readonly GameServer W1, W2;
            public readonly Realm Realm;
            private readonly Dictionary<(GameServer, int), List<string>> _seen = new Dictionary<(GameServer, int), List<string>>();

            public Setup(DateTimeOffset start, Repo? repo = null, IGuildRepository? guilds = null, bool _ = false)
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

        /// <summary>Guarda o ouro que o herói tinha gravado no instante em que o cofre de cada guilda foi gravado.</summary>
        private sealed class WatchedGuilds : IGuildRepository
        {
            private readonly InMemoryGuildRepository _inner = new InMemoryGuildRepository();
            public Repo? Heroes;
            public string Hero = "";
            public readonly List<(long Vault, long? HeroGoldOnDisk)> Saves = new List<(long, long?)>();
            public IEnumerable<Guild> LoadAllGuilds() => _inner.LoadAllGuilds();
            public void SaveGuild(Guild g) { Saves.Add((g.VaultGold, Heroes != null && Heroes.SavedGold.TryGetValue(Hero, out var gold) ? gold : (long?)null)); _inner.SaveGuild(g); }
            public void DeleteGuild(string name) => _inner.DeleteGuild(name);
        }

        /// <summary>Lobos é a dona (Ana líder, Lobos1 membro), imposto <paramref name="tax"/>; Ana no Canal 1 com o Capitão; Bia (sem guilda) no Canal 2.</summary>
        private static (Setup T, Character Ana, Character Bia) Owner(int tax, DateTimeOffset at, IGuildRepository? watched = null)
        {
            var guilds = watched ?? new InMemoryGuildRepository();
            var t0 = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
            var g = new Guild { Name = "Lobos", Created = t0 };
            g.AddMember("Ana", GuildRank.Leader, t0); g.AddMember("Lobos1", GuildRank.Member, t0);
            guilds.SaveGuild(g);
            var repo = new Repo();
            repo.State.SaveRealmState(CastleState.Key, MiniJson.Write(new CastleState { Owner = "Lobos", TaxPercent = tax }.ToJson(), pretty: false));
            var t = new Setup(at, repo, guilds);
            var ana = t.Hero(t.W1, 1, "Ana", 210);
            var bia = t.Hero(t.W2, 1, "Bia", 50);
            bia.Gold = 1_000_000;
            return (t, ana, bia);
        }

        [Test]
        public void SetTax_TheOwnerLeaderChoosesFrom0To10_AndEveryChannelGetsIt()
        {
            var (t, _, _) = Owner(0, Brt(6, 10, 0));
            t.Hero(t.W2, 2, "Lobos1", 210);

            StringAssert.Contains("0 a 10", t.Ask(t.W1, 1, "SIEGE TAX 11"));
            StringAssert.Contains("só o líder", t.Ask(t.W2, 2, "SIEGE TAX 5"));
            Assert.AreEqual("OK imposto da Fortaleza em 5% na loja da Tália e na Forja Arcana", t.Ask(t.W1, 1, "SIEGE TAX 5"));

            Assert.AreEqual(5, t.Realm.Castle.TaxPercent);
            Assert.AreEqual(5, t.W2.Castle.TaxPercent);
            StringAssert.Contains("\"tax\":5", t.Repo.State.LoadRealmState(CastleState.Key));
        }

        [Test]
        public void SetTax_FrozenFromTheBattleUntil2HoursAfter()
        {
            var (t, _, _) = Owner(3, Brt(12, 22, 0));
            StringAssert.Contains("2 h depois do cerco", t.Ask(t.W1, 1, "SIEGE TAX 7"));

            t.Clock.Set(Brt(12, 23, 10)); t.Round();
            StringAssert.StartsWith("OK", t.Ask(t.W1, 1, "SIEGE TAX 7"));
            Assert.AreEqual(7, t.Realm.Castle.TaxPercent);
        }

        [Test]
        public void ShopPurchase_PaysTheTaxOnTop_AndItGoesToTheOwnerVault()
        {
            // Arrange: imposto 10%, domingo; Bia compra 10 Poções Rubras (40 cada) no Canal 2
            var (t, _, bia) = Owner(10, Brt(6, 10, 0));

            // Act
            var reply = t.Ask(t.W2, 1, $"BUY {ItemDatabase.HealthPotion.Id} 10");
            t.Round(); t.Round();

            // Assert: 400 + 40 de imposto; o cofre dos Lobos recebeu 40 e foi gravado
            Assert.AreEqual("OK comprou Poção Rubra x10 por 440 ouro (imposto 40)", reply);
            Assert.AreEqual(1_000_000 - 440, bia.Gold);
            Assert.AreEqual(40, t.Guild("Lobos").VaultGold);
            Assert.AreEqual(40, t.Guilds.LoadAllGuilds().Single(g => g.Name == "Lobos").VaultGold);
        }

        [Test]
        public void TaxedPurchase_SavesTheBuyerBeforeTheOwnerVault_SoACrashNeverDuplicatesTheTax()
        {
            // Arrange: o cofre dos Lobos é gravado num repositório que olha o ouro da Bia já gravado naquele instante
            var watched = new WatchedGuilds { Hero = "Bia" };
            var (t, _, bia) = Owner(10, Brt(6, 10, 0), watched);
            watched.Heroes = t.Repo;
            watched.Saves.Clear();

            // Act
            t.Ask(t.W2, 1, $"BUY {ItemDatabase.HealthPotion.Id} 10");
            t.Round(); t.Round();

            // Assert: quando o cofre (com os 40 de imposto) foi gravado, a Bia já estava gravada sem os 440
            var save = watched.Saves.Single(x => x.Vault == 40);
            Assert.AreEqual(1_000_000 - 440, save.HeroGoldOnDisk,
                "o herói tem de estar gravado antes do cofre: uma queda entre os dois não pode devolver o ouro ao herói e deixar o imposto no cofre");
        }

        [Test]
        public void SingleServerWithoutRealm_TaxGoesToTheLocalOwnerVault_AfterTheBuyerIsSaved()
        {
            // Arrange: o servidor que o cliente sobe no editor (sem Realm, guildas locais); Lobos é a dona com 10%
            var watched = new WatchedGuilds { Hero = "Bia" };
            var t0 = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
            var lobos = new Guild { Name = "Lobos", Created = t0 };
            lobos.AddMember("Ana", GuildRank.Leader, t0);
            watched.SaveGuild(lobos);
            var repo = new Repo();
            repo.State.SaveRealmState(CastleState.Key, MiniJson.Write(new CastleState { Owner = "Lobos", TaxPercent = 10 }.ToJson(), pretty: false));
            watched.Heroes = repo;
            var w = new GameServer(new SystemRandom(4), repo,
                new ServerOptions { AllowGm = true, EventFirstDelay = 99999, AutosaveSeconds = 0, Clock = new FakeClock(Brt(6, 10, 0)) }, null, watched);
            StringAssert.StartsWith("OK", w.Handle(1, "CREATE Bia GUA"));
            var bia = w.GetCharacter(1)!;
            bia.Gold = 1_000_000;
            watched.Saves.Clear();

            // Act
            var reply = w.Handle(1, $"BUY {ItemDatabase.HealthPotion.Id} 10");
            w.Tick(0f);

            // Assert: o imposto entrou no cofre local e o cofre só foi gravado depois da Bia sem os 440
            Assert.AreEqual("OK comprou Poção Rubra x10 por 440 ouro (imposto 40)", reply);
            Assert.AreEqual(40, watched.LoadAllGuilds().Single(g => g.Name == "Lobos").VaultGold);
            Assert.AreEqual(1_000_000 - 440, watched.Saves.Single(x => x.Vault == 40).HeroGoldOnDisk);
        }

        [Test]
        public void DuringTheBattle_ThereIsNoTax()
        {
            var (t, _, bia) = Owner(10, Brt(12, 21, 5));

            Assert.AreEqual("OK comprou Poção Rubra x10 por 400 ouro", t.Ask(t.W2, 1, $"BUY {ItemDatabase.HealthPotion.Id} 10"));
            t.Round();
            Assert.AreEqual(0, t.Guild("Lobos").VaultGold);
        }

        [Test]
        public void Forge_PaysTheTaxOnTheRecipeCost()
        {
            // Arrange: Bia com uma Lâmina +9 e os ingredientes do Refino Superior; imposto 10%
            var (t, _, bia) = Owner(10, Brt(6, 10, 0));
            bia.Gold = 100_000_000;
            bia.Inventory.TryAdd(new Item(ItemDatabase.StormBlade, 9), out var w);
            bia.Inventory.TryAdd(new Item(ItemDatabase.RuneOfDawn), out var b);
            bia.Inventory.TryAdd(new Item(ItemDatabase.RuneOfEclipse), out var s);
            bia.Inventory.TryAdd(new Item(ItemDatabase.VortexCrystal), out var ch);
            var preview = t.W2.Handle(1, $"FORGEPREVIEW {w},{b},{s},{ch}");
            long cost = long.Parse(preview.Split(" custo ")[1].Split(' ')[0]);

            // Act
            t.W2.Handle(1, $"FORGE {w},{b},{s},{ch}");
            t.Round(); t.Round();

            // Assert
            Assert.AreEqual(100_000_000 - cost - cost / 10, bia.Gold);
            Assert.AreEqual(cost / 10, t.Guild("Lobos").VaultGold);
        }

        [Test]
        public void TaxWithoutOwner_IsDrained_NeverReturned()
        {
            var (t, _, _) = Owner(0, Brt(6, 10, 0));
            t.Realm.Guilds!.Guilds["Lobos"].VaultGold = 0;
            t.Realm.Castle.Owner = null;

            t.Realm.Post(new TaxCreditRequest(2, 123));
            t.Round();

            Assert.AreEqual(123, t.Realm.TaxDrained);
            Assert.AreEqual(0, t.Guild("Lobos").VaultGold);
        }

        [Test]
        public void TaxOf_RoundsDown()
        {
            Assert.AreEqual(0, SiegeTax.Of(9, 10));
            Assert.AreEqual(1, SiegeTax.Of(10, 10));
            Assert.AreEqual(0, SiegeTax.Of(1000, 0));
        }
    }
}
