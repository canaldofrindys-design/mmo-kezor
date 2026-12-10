// Story: persistencia 007 (GameServer grava e lê pelo gravador), parte 1: AC-2 (nome de herói em dois canais) e AC-3
// (autosave espalhado). ADR-0010, ADR-0011.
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
    public class PersistenceServerTests
    {
        private const string Pass = "segredo123";

        /// <summary>Conta as gravações de herói (para medir quantas caem em cada tick).</summary>
        private sealed class CountingRepository : ICharacterRepository
        {
            private readonly InMemoryCharacterRepository _inner = new InMemoryCharacterRepository();
            public int Saves;
            public readonly HashSet<string> SavedNames = new HashSet<string>();
            public Character? Load(string name) => _inner.Load(name);
            public void Save(Character c) { Saves++; SavedNames.Add(c.Name); _inner.Save(c); }
            public void Delete(string name) => _inner.Delete(name);
        }

        private static ServerOptions Options(int channel) =>
            new ServerOptions { RequireAccounts = true, PasswordIterations = 1000, EventFirstDelay = 99999, AutosaveSeconds = 0, Channel = channel };

        /// <summary>Dois canais no mesmo Realm, sem worker de senha (o hash roda no World, 1 000 iterações).</summary>
        private sealed class TwoChannels
        {
            public readonly InMemoryAccountRepository Accounts = new InMemoryAccountRepository();
            public readonly InMemoryCharacterRepository Chars = new InMemoryCharacterRepository();
            public readonly GameServer W1, W2;
            public readonly Realm Realm;

            public TwoChannels()
            {
                W1 = new GameServer(new SystemRandom(1), Chars, Options(1), Accounts);
                W2 = new GameServer(new SystemRandom(2), Chars, Options(2), Accounts);
                Realm = new RealmBuilder().AddWorld(W1).AddWorld(W2).Build();
                W1.AttachRealm(Realm); W2.AttachRealm(Realm);
            }

            public void Round() { Realm.Pump(); W1.Tick(0f); W2.Tick(0f); }

            /// <summary>Próxima resposta sem @ da sessão (bombeando Realm e canais), ou falha depois de 5 s.</summary>
            public string Wait(GameServer w, int session)
            {
                var sw = Stopwatch.StartNew();
                while (sw.ElapsedMilliseconds < 5000)
                {
                    Round();
                    var o = w.DrainOutbox(session);
                    if (o != null) foreach (var l in o) if (!l.StartsWith("@")) return l;
                    Thread.Sleep(1);
                }
                Assert.Fail("sem resposta"); return "";
            }

            public string Ask(GameServer w, int session, string line)
            {
                var r = w.Handle(session, line);
                return ReferenceEquals(r, GameServer.Deferred) ? Wait(w, session) : r;
            }
        }

        [Test]
        public void SameHeroNameCreatedOnTwoChannelsAtOnce_OnlyOneGetsIt()
        {
            // Arrange: uma conta em cada canal
            var t = new TwoChannels();
            StringAssert.StartsWith("OK", t.Ask(t.W1, 1, $"REGISTER alex {Pass}"));
            StringAssert.StartsWith("OK", t.Ask(t.W2, 1, $"REGISTER bia {Pass}"));

            // Act: os dois pedem o mesmo nome (com maiúsculas diferentes) antes de qualquer um gravar
            var a = t.W1.Handle(1, "CREATE Ana GUA");
            var b = t.W2.Handle(1, "CREATE ANA GUA");
            Assert.AreSame(GameServer.Deferred, a);
            Assert.AreSame(GameServer.Deferred, b);
            var ra = t.Wait(t.W1, 1);
            var rb = t.Wait(t.W2, 1);

            // Assert: um criou, o outro recebeu "nome em uso"; o herói gravado é de quem criou
            var answers = new[] { ra, rb };
            Assert.AreEqual(1, Array.FindAll(answers, x => x.StartsWith("OK criado")).Length, string.Join(" | ", answers));
            Assert.AreEqual(1, Array.FindAll(answers, x => x == "ERR nome em uso").Length, string.Join(" | ", answers));
            var owner = ra.StartsWith("OK") ? "alex" : "bia";
            Assert.AreEqual(owner, t.Chars.Load("ana")!.AccountName);
            t.Round();
            Assert.AreEqual(0, t.Realm.ReservedCharNames, "a reserva sai depois de gravar");
        }

        [Test]
        public void HeroNameAlreadySaved_IsRefusedOnTheOtherChannel()
        {
            var t = new TwoChannels();
            StringAssert.StartsWith("OK", t.Ask(t.W1, 1, $"REGISTER alex {Pass}"));
            StringAssert.StartsWith("OK", t.Ask(t.W2, 1, $"REGISTER bia {Pass}"));

            StringAssert.StartsWith("OK criado", t.Ask(t.W1, 1, "CREATE Ana GUA"));
            t.Round();

            Assert.AreEqual("ERR nome em uso", t.Ask(t.W2, 1, "CREATE ana GUA"));
        }

        [Test]
        public void LinesSentWhileCreateWaitsForTheRealm_AreAnsweredInOrder()
        {
            var t = new TwoChannels();
            StringAssert.StartsWith("OK", t.Ask(t.W1, 1, $"REGISTER alex {Pass}"));

            Assert.AreSame(GameServer.Deferred, t.W1.Handle(1, "CREATE Ana GUA"));
            Assert.AreSame(GameServer.Deferred, t.W1.Handle(1, "CHARS"));   // guardada até a reserva voltar
            Assert.AreSame(GameServer.Deferred, t.W1.Handle(1, "PLAY Ana"));

            var got = new List<string>();
            var sw = Stopwatch.StartNew();
            while (got.Count < 3 && sw.ElapsedMilliseconds < 5000)
            {
                t.Round();
                var o = t.W1.DrainOutbox(1);
                if (o != null) foreach (var l in o) if (!l.StartsWith("@")) got.Add(l);
            }
            Assert.AreEqual(3, got.Count, string.Join(" | ", got));
            StringAssert.StartsWith("OK criado Ana", got[0]);
            StringAssert.Contains("Ana", got[1]);
            StringAssert.StartsWith("OK", got[2]);
            Assert.IsNotNull(t.W1.GetCharacter(1));
        }

        [Test]
        public void SessionThatDropsWhileCreateWaits_ReleasesTheName()
        {
            var t = new TwoChannels();
            StringAssert.StartsWith("OK", t.Ask(t.W1, 1, $"REGISTER alex {Pass}"));
            Assert.AreSame(GameServer.Deferred, t.W1.Handle(1, "CREATE Ana GUA"));

            t.W1.Disconnect(1);
            for (int i = 0; i < 4; i++) t.Round();

            Assert.AreEqual(0, t.Realm.ReservedCharNames);
            Assert.IsNull(t.Chars.Load("Ana"));
        }

        [Test]
        public void Autosave_SpreadsTheSavesAcrossTicks()
        {
            // Arrange: 100 heróis online, autosave a cada 1 s espalhado em 10 ticks
            var repo = new CountingRepository();
            var opt = new ServerOptions { RequireAccounts = false, EventFirstDelay = 99999, AutosaveSeconds = 1f, AutosaveSpreadTicks = 10 };
            var gs = new GameServer(new SystemRandom(1), repo, opt);
            for (int i = 1; i <= 100; i++) StringAssert.StartsWith("OK", gs.Handle(i, $"CREATE Heroi{i:D3} GUA"));
            repo.Saves = 0;

            // Act: tick a tick até completar um ciclo
            var perTick = new List<int>();
            for (int tick = 0; tick < 40; tick++)
            {
                int before = repo.Saves;
                gs.Tick(0.1f);
                perTick.Add(repo.Saves - before);
            }

            // Assert: no máximo ceil(100/10) = 10 por tick, e todos os 100 gravados no ciclo
            Assert.LessOrEqual(perTick.Max(), 10, string.Join(",", perTick));
            Assert.GreaterOrEqual(repo.Saves, 100);
        }

        [Test]
        public void AutosaveShorterThanTheSpread_StillSavesEveryHeroEachCycle()
        {
            // 100 heróis, autosave a cada 0,5 s (5 ticks de 0,1 s) espalhado em 10 ticks: sem cuidado, os últimos nunca gravavam
            var repo = new CountingRepository();
            var opt = new ServerOptions { RequireAccounts = false, EventFirstDelay = 99999, AutosaveSeconds = 0.5f, AutosaveSpreadTicks = 10 };
            var gs = new GameServer(new SystemRandom(1), repo, opt);
            for (int i = 1; i <= 100; i++) StringAssert.StartsWith("OK", gs.Handle(i, $"CREATE Heroi{i:D3} GUA"));
            repo.Saves = 0; repo.SavedNames.Clear();

            for (int tick = 0; tick < 12; tick++) gs.Tick(0.1f);   // dois ciclos começam

            Assert.AreEqual(100, repo.SavedNames.Count, "todos gravados no primeiro ciclo");
        }
    }
}