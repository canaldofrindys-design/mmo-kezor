// Story: production/epics/guildas-compartilhadas/story-004-cofre-da-guilda.md (ADR-0016, Decisões 6 e 7)
// Cofre da guilda com dois canais no mesmo Realm: depósito de qualquer membro, saque só do líder, herói pendente até a resposta,
// guilda e herói gravados juntos, resgate do canal que cai e conservação do ouro com operações e quedas aleatórias.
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
    public class GuildVaultTests
    {
        private const string Pass = "segredo123";

        private static ServerOptions Options(int channel) =>
            new ServerOptions { RequireAccounts = true, AllowGm = true, PasswordIterations = 1000, EventFirstDelay = 99999, AutosaveSeconds = 0, Channel = channel };

        /// <summary>Heróis gravados como JSON (o que está no "banco", não o objeto vivo), contando as gravações.</summary>
        private sealed class JsonChars : ICharacterRepository
        {
            public readonly Dictionary<string, string> Db = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            public readonly Dictionary<string, int> Saves = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            public Character? Load(string name) =>
                Db.TryGetValue(name, out var j) ? SaveData.CharacterFromJson((IDictionary<string, object?>)MiniJson.Read(j)!, 0) : null;
            public void Save(Character c)
            {
                Db[c.Name] = MiniJson.Write(SaveData.CharacterToJson(c, includeVault: c.AccountName == ""), pretty: false);
                Saves[c.Name] = SavesOf(c.Name) + 1;
            }
            public void Delete(string name) => Db.Remove(name);
            public int SavesOf(string name) => Saves.TryGetValue(name, out var n) ? n : 0;
            public long GoldOf(string name) => Load(name)!.Gold;
        }

        /// <summary>Guildas gravadas como JSON.</summary>
        private sealed class JsonGuilds : IGuildRepository
        {
            public readonly Dictionary<string, string> Db = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            public IEnumerable<Guild> LoadAllGuilds() => Db.Values.Select(j => GuildSave.FromJson((IDictionary<string, object?>)MiniJson.Read(j)!)).ToList();
            public void SaveGuild(Guild g) => Db[g.Name] = MiniJson.Write(GuildSave.ToJson(g), pretty: false);
            public void DeleteGuild(string name) => Db.Remove(name);
            public long VaultOf(string name) => LoadAllGuilds().Single(g => g.Name == name).VaultGold;
        }

        private sealed class TwoChannels
        {
            public readonly JsonChars Chars = new JsonChars();
            public readonly JsonGuilds GuildRepo = new JsonGuilds();
            public readonly InMemoryAccountRepository Accounts = new InMemoryAccountRepository();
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
                Drain();
            }

            public void Drain()
            {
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

            /// <summary>Herói nível 120, com ouro, perto do Hadrik, gravado.</summary>
            public Character Hero(GameServer w, int session, string name, long gold = 100_000_000)
            {
                StringAssert.StartsWith("OK", Ask(w, session, $"REGISTER {name.ToLowerInvariant()} {Pass}"));
                StringAssert.StartsWith("OK criado", Ask(w, session, $"CREATE {name} GUA"));
                StringAssert.StartsWith("OK", Ask(w, session, $"PLAY {name}"));
                StringAssert.StartsWith("OK", Ask(w, session, "GM LEVEL 120"));
                var c = w.GetCharacter(session) ?? throw new AssertionException("herói não entrou");
                c.Gold = gold;
                var hadrik = w.Map.Npcs.Single(n => n.Role == "guild");
                c.X = hadrik.X + 1.5f; c.Z = hadrik.Z;
                w.SaveAll();
                Round();
                return c;
            }

            /// <summary>Ana (líder, Canal 1) e Bia (membro, Canal 2) na guilda Lobos.</summary>
            public (Character Ana, Character Bia) Guild()
            {
                var ana = Hero(W1, 1, "Ana");
                var bia = Hero(W2, 1, "Bia");
                StringAssert.StartsWith("OK guilda Lobos criada", Ask(W1, 1, "GUILD CREATE Lobos"));
                Ask(W1, 1, "GUILD INVITE Bia");
                StringAssert.StartsWith("OK você entrou", Ask(W2, 1, "GUILD ACCEPT"));
                W1.SaveAll(); W2.SaveAll();
                return (ana, bia);
            }
        }

        [Test]
        public void MemberDeposits_LeaderWithdraws_GuildAndHeroSavedTogether()
        {
            // Arrange
            var t = new TwoChannels();
            var (ana, bia) = t.Guild();
            long biaBefore = bia.Gold, anaBefore = ana.Gold;

            // Act + Assert: a Bia (membro, Canal 2) deposita
            StringAssert.StartsWith("OK depositou 1.000.000", t.Ask(t.W2, 1, "GUILD DEPOSIT 1000000").Replace(",", "."));
            Assert.AreEqual(biaBefore - 1_000_000, bia.Gold);
            Assert.AreEqual(1_000_000, t.GuildRepo.VaultOf("Lobos"), "cofre gravado");
            Assert.AreEqual(biaBefore - 1_000_000, t.Chars.GoldOf("Bia"), "herói gravado junto, sem o ouro");

            // só o líder saca, até 50 000 000 e até o saldo
            StringAssert.StartsWith("ERR só o líder", t.Ask(t.W2, 1, "GUILD WITHDRAW 10"));
            StringAssert.StartsWith("ERR o saque máximo", t.Ask(t.W1, 1, "GUILD WITHDRAW 60000000"));
            StringAssert.StartsWith("ERR o cofre tem só", t.Ask(t.W1, 1, "GUILD WITHDRAW 2000000"));
            StringAssert.StartsWith("OK sacou", t.Ask(t.W1, 1, "GUILD WITHDRAW 400000"));
            Assert.AreEqual(anaBefore + 400_000, ana.Gold);
            Assert.AreEqual(600_000, t.GuildRepo.VaultOf("Lobos"));
            Assert.AreEqual(anaBefore + 400_000, t.Chars.GoldOf("Ana"));
            StringAssert.Contains("600", t.Ask(t.W2, 1, "GUILD VAULT"));
            Assert.AreEqual(0, t.Realm.OpenGoldOps, "o Realm esqueceu as decisões confirmadas");
            Assert.AreEqual(0, t.W1.OpenGoldOps + t.W2.OpenGoldOps);
        }

        [Test]
        public void TradeAndShopWaitForAPendingVaultOp_SoTheRealmSnapshotNeverWritesAnItemThatLeft()
        {
            // Arrange: Ana (líder) e Caio no Canal 1, ao lado; Ana tem uma espada gravada
            var t = new TwoChannels();
            var ana = t.Hero(t.W1, 1, "Ana");
            t.Hero(t.W1, 2, "Caio");
            StringAssert.StartsWith("OK guilda Lobos criada", t.Ask(t.W1, 1, "GUILD CREATE Lobos"));
            ana.Inventory.TryAdd(new Kezor.Core.Items.Item(Kezor.Core.Items.ItemDatabase.StormBlade), out var sword);
            t.W1.SaveAll();
            int Swords(string name) => t.Chars.Load(name)!.Inventory.Items().Count(x => x.item.Def == Kezor.Core.Items.ItemDatabase.StormBlade);

            // Act: Ana deposita (a foto dela vai ao Realm com a espada) e, no mesmo lote, tenta trocar a espada com o Caio
            Assert.AreSame(GameServer.Deferred, t.W1.Handle(1, "GUILD DEPOSIT 1000"));
            var replies = new List<string>
            {
                t.W1.Handle(1, "TRADE Caio"), t.W1.Handle(2, "TRADE ACCEPT"), t.W1.Handle(1, $"TRADE ADD {sword}"),
                t.W1.Handle(1, "TRADE LOCK"), t.W1.Handle(2, "TRADE LOCK"), t.W1.Handle(1, "TRADE CONFIRM"), t.W1.Handle(2, "TRADE CONFIRM"),
                t.W1.Handle(1, "SHOP ADD " + sword + " 100"),
            };
            for (int i = 0; i < 50 && t.W1.OpenGoldOps > 0; i++) { t.Round(); Thread.Sleep(1); }

            // Assert: a troca e a loja de Ana esperaram o cofre; no banco a espada está num lugar só
            Assert.AreEqual(0, t.W1.OpenGoldOps, "o depósito terminou");
            Assert.AreSame(GameServer.Deferred, replies[0], "a troca de quem tem cofre pendente espera a resposta do Realm");
            Assert.AreSame(GameServer.Deferred, replies[7], "a loja também espera");
            Assert.LessOrEqual(Swords("Ana") + Swords("Caio"), 1, "a espada não fica no banco dos dois");
        }

        /// <summary>Heróis e guildas sem transação (JSON, servidor local), anotando a ordem das gravações.</summary>
        private sealed class OrderedSaves : ICharacterRepository, IGuildRepository
        {
            public readonly List<string> Log = new List<string>();
            private readonly InMemoryCharacterRepository _chars = new InMemoryCharacterRepository();
            private readonly InMemoryGuildRepository _guilds = new InMemoryGuildRepository();
            public Character? Load(string name) => _chars.Load(name);
            public void Save(Character c) { Log.Add("herói"); _chars.Save(c); }
            public IEnumerable<Guild> LoadAllGuilds() => _guilds.LoadAllGuilds();
            public void SaveGuild(Guild g) { Log.Add("guilda"); _guilds.SaveGuild(g); }
            public void DeleteGuild(string name) => _guilds.DeleteGuild(name);
        }

        [Test]
        public void SingleServerWithoutTransactions_WhoPaysIsSavedFirst_DepositHeroThenGuild_WithdrawGuildThenHero()
        {
            // Arrange: servidor sem Realm e sem gravador; Ana (líder) perto do Hadrik
            var db = new OrderedSaves();
            var gs = new GameServer(new SystemRandom(4), db, new ServerOptions { EventFirstDelay = 99999, AutosaveSeconds = 0 }, guilds: db);
            StringAssert.StartsWith("OK", gs.Handle(1, "CREATE Ana GUA"));
            var ana = gs.GetCharacter(1)!;
            while (ana.Level < Guild.CreateMinLevel) ana.GainExperience(1_000_000);
            ana.Gold = 1_000_000;
            var hadrik = gs.Map.Npcs.Single(n => n.Role == "guild");
            ana.X = hadrik.X + 1.5f; ana.Z = hadrik.Z;
            StringAssert.StartsWith("OK guilda Lobos criada", gs.Handle(1, "GUILD CREATE Lobos"));

            // Act + Assert: no depósito o herói (que pagou) grava antes; no saque, a guilda
            db.Log.Clear();
            StringAssert.StartsWith("OK", gs.Handle(1, "GUILD DEPOSIT 5000"));
            CollectionAssert.AreEqual(new[] { "herói", "guilda" }, db.Log, "depósito: uma queda no meio perde o ouro, nunca o duplica");
            db.Log.Clear();
            StringAssert.StartsWith("OK", gs.Handle(1, "GUILD WITHDRAW 2000"));
            CollectionAssert.AreEqual(new[] { "guilda", "herói" }, db.Log, "saque: a guilda que pagou grava antes");
        }

        [Test]
        public void Deposit_RefusedBeforeTheRealm_WithoutGoldOrFarFromHadrik()
        {
            var t = new TwoChannels();
            var (_, bia) = t.Guild();
            Assert.AreEqual("ERR ouro insuficiente", t.Ask(t.W2, 1, "GUILD DEPOSIT 999999999999"));
            StringAssert.StartsWith("ERR use GUILD DEPOSIT", t.Ask(t.W2, 1, "GUILD DEPOSIT -5"));
            bia.X += 40;
            StringAssert.StartsWith("ERR", t.Ask(t.W2, 1, "GUILD DEPOSIT 10"));
            Assert.AreEqual(0, t.GuildRepo.VaultOf("Lobos"));
        }

        [Test]
        public void Disband_WithGoldInTheVault_IsRefused()
        {
            var t = new TwoChannels();
            var ana = t.Hero(t.W1, 1, "Ana");
            t.Ask(t.W1, 1, "GUILD CREATE Lobos");
            t.Ask(t.W1, 1, "GUILD DEPOSIT 500");

            Assert.AreEqual("ERR Saque o cofre antes de dissolver a guilda.", t.Ask(t.W1, 1, "GUILD DISBAND"));
            Assert.AreEqual("ERR Saque o cofre antes de dissolver a guilda.", t.Ask(t.W1, 1, "GUILD LEAVE"), "o último membro também");

            t.Ask(t.W1, 1, "GUILD WITHDRAW 500");
            Assert.AreEqual("OK guilda dissolvida", t.Ask(t.W1, 1, "GUILD DISBAND"));
        }

        [Test]
        public void PendingHero_IsNotSavedPeriodically_AndDisconnectWaitsForTheAnswer()
        {
            // Arrange
            var t = new TwoChannels();
            var (_, bia) = t.Guild();
            int saves = t.Chars.SavesOf("Bia");
            long before = bia.Gold;

            // Act: o pedido sai, o Realm ainda não respondeu
            Assert.AreSame(GameServer.Deferred, t.W2.Handle(1, "GUILD DEPOSIT 1000"));
            t.W2.SaveAll();                // autosave / comando "salvar"
            t.W2.Disconnect(1);            // a conexão cai

            // Assert: nada gravado e o herói continua no mundo até a resposta
            Assert.AreEqual(saves, t.Chars.SavesOf("Bia"), "herói pendente não entra no save periódico");
            Assert.IsNotNull(t.W2.GetCharacter(1), "só sai depois da resposta");
            t.Round(); t.Round();
            Assert.IsNull(t.W2.GetSession(1), "saiu depois da resposta");
            Assert.AreEqual(before - 1000, t.Chars.GoldOf("Bia"));
            Assert.AreEqual(1000, t.GuildRepo.VaultOf("Lobos"));
        }

        [Test]
        public void ChannelStopsWithDepositOpen_RealmSavesTheMatchingHero()
        {
            var t = new TwoChannels();
            var (_, bia) = t.Guild();
            long before = bia.Gold;

            Assert.AreSame(GameServer.Deferred, t.W2.Handle(1, "GUILD DEPOSIT 7000"));
            bia.Gold += 123;                        // pegou ouro do chão enquanto esperava: o progresso também tem de ser gravado
            t.W2.SaveAllStopping();                 // o canal cai antes de ler a resposta
            t.Realm.Post(new WorldStopped(2));
            t.Realm.Pump();

            Assert.AreEqual(7000, t.GuildRepo.VaultOf("Lobos"));
            Assert.AreEqual(before - 7000 + 123, t.Chars.GoldOf("Bia"), "depósito aceito: herói sem o ouro e com o que pegou depois");
            Assert.AreEqual(0, t.Realm.OpenGoldOps);
        }

        [Test]
        public void ChannelStopsAfterWithdrawGranted_ReservationReturnsToTheVault()
        {
            var t = new TwoChannels();
            var (ana, _) = t.Guild();
            t.Ask(t.W2, 1, "GUILD DEPOSIT 90000");
            long before = ana.Gold;

            Assert.AreSame(GameServer.Deferred, t.W1.Handle(1, "GUILD WITHDRAW 50000"));
            t.Realm.Pump();                         // o Realm reserva e responde; o Canal 1 cai antes de ler
            ana.Gold += 77;
            t.W1.SaveAllStopping();
            t.Realm.Post(new WorldStopped(1));
            t.Realm.Pump();

            Assert.AreEqual(90000, t.GuildRepo.VaultOf("Lobos"), "a reserva voltou ao cofre");
            Assert.AreEqual(before + 77, t.Chars.GoldOf("Ana"), "o herói ficou sem o ouro do saque");
            Assert.AreEqual(90000, t.Realm.Guilds!.Guilds["Lobos"].VaultGold);
        }

        [Test]
        public void ChannelDiesWithWithdrawReserved_WithoutRescue_GoldReturnsToTheVault()
        {
            var t = new TwoChannels();
            var (ana, _) = t.Guild();
            t.Ask(t.W2, 1, "GUILD DEPOSIT 90000");
            t.W1.SaveAll();
            long saved = t.Chars.GoldOf("Ana");

            Assert.AreSame(GameServer.Deferred, t.W1.Handle(1, "GUILD WITHDRAW 50000"));
            t.Realm.Pump();                         // o Realm reserva; o processo do Canal 1 morre sem mandar o resgate
            t.Realm.Post(new WorldStopped(1));
            t.Realm.Pump();

            Assert.AreEqual(90000, t.Realm.Guilds!.Guilds["Lobos"].VaultGold, "a reserva voltou ao cofre na memória");
            Assert.AreEqual(90000, t.GuildRepo.VaultOf("Lobos"), "e no disco");
            Assert.AreEqual(saved, t.Chars.GoldOf("Ana"), "o herói fica com o último save, sem o saque");
            Assert.AreEqual(0, t.Realm.OpenGoldOps);
        }

        [Test]
        public void WithdrawCancelledByTheChannel_GoldReturnsToTheVault_AndALateCommitIsIgnored()
        {   // o canal ainda não manda o cancelamento (o herói não tem teto de ouro), mas o Realm já o trata (ADR-0016)
            var t = new TwoChannels();
            var (ana, _) = t.Guild();
            t.Ask(t.W2, 1, "GUILD DEPOSIT 90000");

            Assert.AreSame(GameServer.Deferred, t.W1.Handle(1, "GUILD WITHDRAW 50000"));
            t.Realm.Pump();                         // reservado: o cofre mostra 40 000
            Assert.AreEqual(40000, t.Realm.Guilds!.Guilds["Lobos"].VaultGold);
            t.Realm.Post(new GuildGoldCancel(1, 1));
            t.Realm.Post(new GuildGoldCommit(1, 1, "Ana", new object()));
            t.Realm.Pump();

            Assert.AreEqual(90000, t.Realm.Guilds.Guilds["Lobos"].VaultGold, "o cancelamento devolve, e o commit atrasado não tira de novo");
        }

        [Test]
        public void ChannelStopsAfterWithdrawCommitted_HeroKeepsTheGold()
        {
            var t = new TwoChannels();
            var (ana, _) = t.Guild();
            t.Ask(t.W2, 1, "GUILD DEPOSIT 90000");
            long before = ana.Gold;

            Assert.AreSame(GameServer.Deferred, t.W1.Handle(1, "GUILD WITHDRAW 50000"));
            t.Realm.Pump();
            t.W1.PumpRealmReplies();                // soma e manda o commit; cai antes do "feito"
            ana.Gold += 77;
            t.W1.SaveAllStopping();
            t.Realm.Post(new WorldStopped(1));
            t.Realm.Pump();

            Assert.AreEqual(40000, t.GuildRepo.VaultOf("Lobos"));
            Assert.AreEqual(before + 50000 + 77, t.Chars.GoldOf("Ana"));
        }

        [Test]
        public void Conservation_RandomDepositsWithdrawsDisconnectsAndStops([Values(1, 2, 3, 4, 5, 6, 7, 8)] int seed)
        {
            // Arrange
            var t = new TwoChannels();
            var (ana, bia) = t.Guild();
            var cid = t.Hero(t.W2, 2, "Cid");
            t.Ask(t.W1, 1, "GUILD INVITE Cid");
            t.Ask(t.W2, 2, "GUILD ACCEPT");
            t.W1.SaveAll(); t.W2.SaveAll();
            long Total() => t.Chars.GoldOf("Ana") + t.Chars.GoldOf("Bia") + t.Chars.GoldOf("Cid") + t.GuildRepo.LoadAllGuilds().Sum(g => g.VaultGold);
            long start = Total();
            var rng = new Random(seed);
            var who = new (GameServer W, int S, string Name)[] { (t.W1, 1, "Ana"), (t.W2, 1, "Bia"), (t.W2, 2, "Cid") };

            // Act: operações misturadas, com o Realm e os canais andando em passos aleatórios
            for (int i = 0; i < 150; i++)
            {
                var (w, s, _) = who[rng.Next(who.Length)];
                if (w.GetSession(s) == null) continue;
                var cmd = rng.Next(3) == 0 ? "GUILD WITHDRAW " + rng.Next(1, 3_000_000) : "GUILD DEPOSIT " + rng.Next(1, 2_000_000);
                w.Handle(s, cmd);
                int step = rng.Next(4);
                if (step == 0) t.Realm.Pump();
                else if (step == 1) { t.Realm.Pump(); t.W1.PumpRealmReplies(); t.W2.PumpRealmReplies(); }
                else if (step == 2) t.Round();
                if (rng.Next(10) == 0) { t.W1.SaveAll(); t.W2.SaveAll(); }   // autosave no meio
                t.Drain();
            }
            if (rng.Next(2) == 0) t.W2.Disconnect(rng.Next(1, 3));   // uma conexão cai com algo aberto
            t.Realm.Pump();
            // os dois canais param em pontos diferentes: um lê as respostas antes, o outro não
            t.W1.PumpRealmReplies();
            t.W1.SaveAllStopping(); t.Realm.Post(new WorldStopped(1));
            t.W2.SaveAllStopping(); t.Realm.Post(new WorldStopped(2));
            t.Realm.Pump();

            // Assert: Σ heróis + Σ cofres gravados igual ao começo
            Assert.AreEqual(start, Total(), $"semente {seed}");
            Assert.AreEqual(0, t.Realm.Guilds!.OpenReservations, "nenhuma reserva ficou presa");
        }
    }
}
