// Story: production/epics/cerco-ao-castelo/story-006-melhorias.md (castle-siege.md §3.3; ADR-0015 Decisão 4)
// Melhorias de portões e estátuas: só o líder da dona, só na Preparação, com o Capitão; Runas da Muralha do inventário e ouro do
// cofre da guilda; níveis 0–3 em realm:cerco, gravados no mesmo lote da guilda e do herói.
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
    public class SiegeUpgradeTests
    {
        /// <summary>Hora de Brasília (UTC−3) em dezembro de 2026: 9 = quarta, 10 = quinta.</summary>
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
            public void Save(Character c) => _chars.Save(c);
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
            public readonly InMemoryGuildRepository Guilds;
            public readonly GameServer W1, W2;
            public readonly Realm Realm;
            private readonly Dictionary<(GameServer, int), List<string>> _seen = new Dictionary<(GameServer, int), List<string>>();

            public Setup(DateTimeOffset start, Repo? repo = null, InMemoryGuildRepository? guilds = null, bool _ = false)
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

        private static int Runes(Character c) => c.Inventory.Items().Where(x => x.item.Def == ItemDatabase.RuneOfTheWall).Sum(x => x.item.Quantity);

        /// <summary>Lobos é a dona (Ana líder, Lobos1 membro), cofre com <paramref name="vault"/>; quinta 13:00 (Preparação).</summary>
        private static (Setup T, Character Ana) Owner(long vault, int runes, int gateHp = 0, DateTimeOffset? at = null)
        {
            var guilds = new InMemoryGuildRepository();
            var t0 = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
            var g = new Guild { Name = "Lobos", Created = t0, VaultGold = vault };
            g.AddMember("Ana", GuildRank.Leader, t0); g.AddMember("Lobos1", GuildRank.Member, t0);
            guilds.SaveGuild(g);
            var repo = new Repo();
            repo.State.SaveRealmState(CastleState.Key, MiniJson.Write(new CastleState { Owner = "Lobos", GateHp = gateHp }.ToJson(), pretty: false));
            var t = new Setup(at ?? Brt(10, 13, 0), repo, guilds);
            var ana = t.Hero(t.W1, 1, "Ana", 210);
            if (runes > 0) ana.Inventory.TryAdd(new Item(ItemDatabase.RuneOfTheWall) { Quantity = runes }, out _);
            return (t, ana);
        }

        [Test]
        public void Upgrade_TakesRunesAndVaultGold_RaisesTheLevel_AndSavesItAll()
        {
            // Arrange
            var (t, ana) = Owner(vault: 5_000_000, runes: 10);

            // Act
            var reply = t.Ask(t.W1, 1, "SIEGE UPGRADE PORTAO VIDA");

            // Assert: 2 runas e 1 000 000 do cofre; nível 1 no Realm, gravado e copiado para os canais
            Assert.AreEqual("OK portões (vida) no nível 1 (2 Runas da Muralha e 1.000.000 de ouro do cofre)", reply.Replace(",", "."));
            Assert.AreEqual(8, Runes(ana));
            Assert.AreEqual(4_000_000, t.Guild("Lobos").VaultGold);
            Assert.AreEqual(1, t.Realm.Castle.GateHp);
            StringAssert.Contains("\"gateHp\":1", t.Repo.State.LoadRealmState(CastleState.Key));
            Assert.AreEqual(4_000_000, t.Guilds.LoadAllGuilds().Single().VaultGold);
            Assert.AreEqual(8, Runes(t.Repo.Load("Ana")!), "o herói foi gravado sem as runas");
            Assert.AreEqual(1, t.W2.Castle.GateHp);

            // a próxima pede 3 runas e 3 000 000 para a defesa da estátua: 3 runas no nível 1
            StringAssert.StartsWith("OK estátuas (defesa) no nível 1", t.Ask(t.W1, 1, "SIEGE UPGRADE ESTATUA DEFESA"));
            Assert.AreEqual(5, Runes(ana));
            Assert.AreEqual(1_000_000, t.Guild("Lobos").VaultGold);
        }

        [Test]
        public void Upgrade_VaultShort_IsRefused_AndTheRunesComeBack()
        {
            var (t, ana) = Owner(vault: 999_999, runes: 4);

            StringAssert.Contains("cofre da guilda precisa de", t.Ask(t.W1, 1, "SIEGE UPGRADE PORTAO VIDA"));
            t.Round();

            Assert.AreEqual(4, Runes(ana));
            Assert.AreEqual(0, t.Realm.Castle.GateHp);
            Assert.AreEqual(999_999, t.Guild("Lobos").VaultGold);
            Assert.AreEqual(0, t.Realm.OpenGoldOps + t.W1.OpenGoldOps);
        }

        [Test]
        public void Upgrade_OnlyTheOwnerLeader_InPreparation_UpToLevel3()
        {
            // membro da dona: o canal deixa passar (a cópia não diz o posto), o Realm recusa e devolve as runas
            var (t, _) = Owner(vault: 50_000_000, runes: 0, gateHp: 2);
            var membro = t.Hero(t.W2, 1, "Lobos1", 210);
            membro.Inventory.TryAdd(new Item(ItemDatabase.RuneOfTheWall) { Quantity = 4 }, out _);
            StringAssert.Contains("só o líder", t.Ask(t.W2, 1, "SIEGE UPGRADE PORTAO VIDA"));
            Assert.AreEqual(4, Runes(membro));

            // nível 3 é o máximo
            var (t3, ana3) = Owner(vault: 50_000_000, runes: 20, gateHp: 3);
            StringAssert.Contains("já estão no nível 3", t3.Ask(t3.W1, 1, "SIEGE UPGRADE PORTAO VIDA"));
            Assert.AreEqual(20, Runes(ana3));

            // fora da Preparação (quarta)
            var (tq, anaq) = Owner(vault: 50_000_000, runes: 20, at: Brt(9, 13, 0));
            StringAssert.Contains("quinta 12:00", tq.Ask(tq.W1, 1, "SIEGE UPGRADE ESTATUA VIDA"));
            Assert.AreEqual(20, Runes(anaq));

            // runas a menos: o canal recusa sem mexer no inventário
            var (tr, anar) = Owner(vault: 50_000_000, runes: 2);
            StringAssert.Contains("pede 3 Runas", tr.Ask(tr.W1, 1, "SIEGE UPGRADE ESTATUA VIDA"));
            Assert.AreEqual(2, Runes(anar));
        }

        [Test]
        public void Upgrade_CostTable_FromTheGdd()
        {
            CollectionAssert.AreEqual(new[] { 2, 3, 4 }, new[] { 1, 2, 3 }.Select(l => SiegeUpgrades.Runes(SiegeStructure.Gate, l)).ToArray());
            CollectionAssert.AreEqual(new[] { 3, 5, 7 }, new[] { 1, 2, 3 }.Select(l => SiegeUpgrades.Runes(SiegeStructure.Statue, l)).ToArray());
            Assert.AreEqual(1_000_000, SiegeUpgrades.Gold(SiegeStat.Hp));
            Assert.AreEqual(3_000_000, SiegeUpgrades.Gold(SiegeStat.Defense));
        }

        [Test]
        public void WallRuneDrop_OnlyFromLevel80Monsters_AboutOnePerThousand()
        {
            var high = new MonsterDefinition { Id = 900, Name = "Teste80", Level = 80 };
            var low = new MonsterDefinition { Id = 901, Name = "Teste79", Level = 79 };
            var rng = new SystemRandom(43);
            int fromHigh = 0, fromLow = 0;
            for (int i = 0; i < 30000; i++)
            {
                fromHigh += DropSystem.Roll(high, rng).Count(d => d.Def == ItemDatabase.RuneOfTheWall);
                fromLow += DropSystem.Roll(low, rng).Count(d => d.Def == ItemDatabase.RuneOfTheWall);
            }
            Assert.AreEqual(0, fromLow);
            Assert.That(fromHigh, Is.InRange(12, 50), "1‰ de 30 000 = 30");
        }
    }
}
