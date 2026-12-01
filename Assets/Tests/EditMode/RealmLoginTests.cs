// Stories: seguranca-login-tls 005 (PasswordWorker no Realm) e 006 (RESUME no Realm); realm-e-canais 004 (anúncio),
// 005 (dois canais) e 006 (canal que cai). ADR-0010, ADR-0012.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading;
using Kezor.Core;
using Kezor.Core.Server;
using Kezor.Core.Server.Realm;
using Kezor.Core.Server.Security;
using Kezor.Core.Time;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>
    /// Dois canais (World 1 e 2) no mesmo Realm, sem threads de canal: o teste bombeia o Realm e os Worlds. O hash de senha
    /// roda num <see cref="PasswordWorker"/> de verdade (1 000 iterações) ou num falso que só termina quando o teste manda.
    /// </summary>
    public class RealmLoginTests
    {
        private const string Pass = "segredo123";
        private static readonly DateTimeOffset T0 = new DateTimeOffset(2026, 12, 1, 15, 0, 0, TimeSpan.Zero);

        /// <summary>Worker falso: guarda os pedidos e só responde quando o teste chama <see cref="Finish"/>.</summary>
        private sealed class FakeWorker : IPasswordWorker
        {
            public readonly List<(long id, int session, string ip, string password, string? stored, PasswordJobKind kind)> Calls = new List<(long, int, string, string, string?, PasswordJobKind)>();
            private readonly Queue<PasswordResult> _done = new Queue<PasswordResult>();
            public int Total = 32, PerIp = 2;
            private int Pending => Calls.Count - _finished;
            private int _finished;
            public bool TryVerify(long requestId, int session, string ip, string password, string? storedHash) => Add(requestId, session, ip, password, storedHash, PasswordJobKind.Verify);
            public bool TryHash(long requestId, int session, string ip, string password) => Add(requestId, session, ip, password, null, PasswordJobKind.Hash);
            private bool Add(long id, int session, string ip, string pw, string? stored, PasswordJobKind kind)
            {
                if (Pending >= Total || Calls.Skip(_finished).Count(c => c.ip == ip) >= PerIp) return false;
                Calls.Add((id, session, ip, pw, stored, kind)); return true;
            }
            /// <summary>Termina o pedido mais antigo com o resultado dado.</summary>
            public void Finish(bool ok, string? newHash = null)
            {
                var c = Calls[_finished++];
                _done.Enqueue(new PasswordResult(c.id, c.session, c.kind, ok, newHash));
            }
            public bool TryTake(out PasswordResult result)
            {
                if (_done.Count > 0) { result = _done.Dequeue(); return true; }
                result = null!; return false;
            }
            public void Dispose() { }
        }

        private sealed class Rig : IDisposable
        {
            public readonly InMemoryAccountRepository Accounts = new InMemoryAccountRepository();
            public readonly InMemoryCharacterRepository Chars = new InMemoryCharacterRepository();
            public readonly GameServer W1, W2;
            public readonly Realm Realm;
            public readonly IPasswordWorker Worker;
            public readonly FakeClock Clock = new FakeClock(T0);

            /// <param name="realmGm">Lista de GMs do Realm. <paramref name="worldGm"/>: lista dos canais (o jogo só aceita o comando GM de quem está nela).</param>
            public Rig(IPasswordWorker? worker = null, string[]? realmGm = null, string[]? worldGm = null)
            {
                Worker = worker ?? new PasswordWorker(iterations: 1000);
                W1 = new GameServer(new SystemRandom(1), Chars, Options(1, Clock, worldGm ?? realmGm), Accounts);
                W2 = new GameServer(new SystemRandom(2), Chars, Options(2, Clock, worldGm ?? realmGm), Accounts);
                Realm = new RealmBuilder().AddWorld(W1).AddWorld(W2).WithPasswords(Worker).WithClock(Clock).WithGm(realmGm).Build();
                W1.AttachRealm(Realm); W2.AttachRealm(Realm);
            }

            private static ServerOptions Options(int channel, IClock clock, string[]? gm)
            {
                var o = new ServerOptions { RequireAccounts = true, PasswordIterations = 1000, EventFirstDelay = 99999, AutosaveSeconds = 0, Channel = channel, Clock = clock };
                if (gm != null) foreach (var g in gm) o.GmAccounts.Add(g);
                return o;
            }

            /// <summary>Realm e Worlds trabalham até a condição valer (o worker de verdade roda em outra thread).</summary>
            public void Until(Func<bool> done, int maxMs = 5000)
            {
                var sw = Stopwatch.StartNew();
                while (sw.ElapsedMilliseconds < maxMs)
                {
                    Realm.Pump(); W1.Tick(0f); W2.Tick(0f);
                    if (done()) return;
                    Thread.Sleep(2);
                }
                Assert.Fail("o Realm não respondeu a tempo");
            }

            public void Round() { Realm.Pump(); W1.Tick(0f); W2.Tick(0f); }

            /// <summary>Manda o comando e espera a resposta (que pode ter sido adiada pelo Realm).</summary>
            public string Ask(GameServer w, int session, string line)
            {
                var r = w.Handle(session, line);
                if (!ReferenceEquals(r, GameServer.Deferred)) return r;
                string? got = null;
                Until(() => (got = Reply(w, session)) != null);
                return got!;
            }

            private readonly Dictionary<(GameServer, int), List<string>> _seen = new Dictionary<(GameServer, int), List<string>>();

            /// <summary>Próxima resposta (sem @) já recebida pela sessão, ou null.</summary>
            public string? Reply(GameServer w, int session)
            {
                if (!_seen.TryGetValue((w, session), out var list)) _seen[(w, session)] = list = new List<string>();
                var o = w.DrainOutbox(session);
                if (o != null) list.AddRange(o);
                int i = list.FindIndex(l => !l.StartsWith("@"));
                if (i < 0) return null;
                var r = list[i]; list.RemoveRange(0, i + 1);
                return r;
            }

            /// <summary>Último @TOKEN que a sessão recebeu (lido da fila já drenada).</summary>
            public string Token(GameServer w, int session)
            {
                var o = w.DrainOutbox(session);
                if (o != null) { if (!_seen.TryGetValue((w, session), out var l)) _seen[(w, session)] = l = new List<string>(); l.AddRange(o); }
                return _seen[(w, session)].Last(l => l.StartsWith("@TOKEN ")).Substring(7);
            }

            public void Dispose() => Worker.Dispose();
        }

        // ------------------------------------------------------------ Login seguro 005

        [Test]
        public void RegisterAndAuth_HashRunsInTheWorkerAndLoginWorks()
        {
            using var r = new Rig();
            StringAssert.StartsWith("OK conta alex criada", r.Ask(r.W1, 1, $"REGISTER alex {Pass}"));
            Assert.IsNotNull(r.Accounts.Load("alex"), "a conta é criada com o hash do worker");
            r.W1.Disconnect(1);
            r.Round();

            StringAssert.StartsWith("OK chars", r.Ask(r.W1, 2, $"AUTH alex {Pass}"));
            Assert.AreEqual("ERR " + Realm.BadPassword, r.Ask(r.W1, 3, "AUTH alex errada99"));
        }

        [Test]
        public void AuthOfMissingAccount_HashesOnceAgainstTheFakeHashAndAnswersLikeWrongPassword()
        {
            var fake = new FakeWorker();
            using var r = new Rig(fake);

            Assert.AreSame(GameServer.Deferred, r.W1.Handle(1, "AUTH fantasma qualquer1"));
            r.Round();
            Assert.AreEqual(1, fake.Calls.Count, "um TryVerify");
            Assert.IsNull(fake.Calls[0].stored, "conta inexistente vai com hash nulo (o worker usa o hash falso)");
            fake.Finish(false);
            r.Round();

            Assert.AreEqual("ERR conta ou senha incorretas", r.Reply(r.W1, 1), "mesma mensagem da senha errada");
        }

        [Test]
        public void LoginBlockedByThrottle_AnswersBeforeAnyHash()
        {
            var fake = new FakeWorker();
            using var r = new Rig(fake);
            for (int i = 0; i < GameServer.MaxLoginFailures; i++)
            {
                Assert.AreSame(GameServer.Deferred, r.W1.Handle(1, "AUTH fantasma errada99"));
                r.Round(); fake.Finish(false); r.Round();
                Assert.AreEqual("ERR conta ou senha incorretas", r.Reply(r.W1, 1));
            }
            int calls = fake.Calls.Count;

            StringAssert.StartsWith("ERR muitas tentativas", r.W1.Handle(1, "AUTH fantasma errada99"));
            Assert.AreEqual(calls, fake.Calls.Count, "bloqueado não chega ao worker");
        }

        [Test]
        public void WorkerLimits_AnswerServerBusy()
        {
            var fake = new FakeWorker { Total = 2, PerIp = 1 };
            using var r = new Rig(fake);
            var s1 = r.W1.Connect(1, "1.1.1.1"); var s2 = r.W1.Connect(2, "1.1.1.1"); var s3 = r.W1.Connect(3, "2.2.2.2"); var s4 = r.W1.Connect(4, "3.3.3.3");

            r.W1.Handle(1, "AUTH a1 senha123"); r.W1.Handle(2, "AUTH a2 senha123");
            r.W1.Handle(3, "AUTH a3 senha123"); r.W1.Handle(4, "AUTH a4 senha123");
            r.Round();

            Assert.AreEqual(PasswordWorker.BusyMessage, r.Reply(r.W1, 2), "2º do mesmo IP");
            Assert.AreEqual(PasswordWorker.BusyMessage, r.Reply(r.W1, 4), "acima do total");
            Assert.IsNull(r.Reply(r.W1, 1)); Assert.IsNull(r.Reply(r.W1, 3));
            fake.Finish(false); r.Round();
            Assert.AreEqual("ERR conta ou senha incorretas", r.Reply(r.W1, 1));
            r.W1.Handle(4, "AUTH a4 senha123"); r.Round();
            Assert.IsNull(r.Reply(r.W1, 4), "quando um termina, abre vaga");
        }

        [Test]
        public void HundredAuthsInOneTick_DoNotRunTheHashOnTheWorldThread()
        {
            // Arrange: contas com hash pesado (50 000 iterações: ~10-50 ms cada se rodasse na thread do World)
            using var r = new Rig(new PasswordWorker(iterations: 50_000));
            string heavy = PasswordHasher.Hash(Pass, 50_000);
            for (int i = 0; i < 100; i++) r.Accounts.Save(new Account { Name = "conta" + i, PasswordHash = heavy });

            // Act: 100 AUTH no mesmo tick
            var sw = Stopwatch.StartNew();
            for (int i = 0; i < 100; i++) r.W1.Handle(100 + i, $"AUTH conta{i} {Pass}");
            r.W1.Tick(0.033f);
            sw.Stop();

            // Assert: o World só enfileira (100 hashes na thread dele levariam segundos)
            Assert.Less(sw.ElapsedMilliseconds, 300, "o tick do World não pode esperar o hash");
            r.Until(() => r.Realm.PendingPasswordJobs == 0, 20000);
        }

        [Test]
        public void AfterALogin_NoRealmFieldHoldsThePassword()
        {
            using var r = new Rig();
            const string secret = "SenhaUnica987";
            StringAssert.StartsWith("OK", r.Ask(r.W1, 1, $"REGISTER alex {secret}"));
            r.W1.Disconnect(1); r.Round();
            StringAssert.StartsWith("OK chars", r.Ask(r.W1, 2, $"AUTH alex {secret}"));

            foreach (var f in typeof(Realm).GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
            {
                var v = f.GetValue(r.Realm);
                Assert.IsFalse(Contains(v, secret), $"o campo {f.Name} guarda a senha");
            }
        }

        private static bool Contains(object? v, string secret)
        {
            if (v == null) return false;
            if (v is string s) return s.Contains(secret);
            if (v is IDictionary d) { foreach (DictionaryEntry e in d) if (Contains(e.Key, secret) || Contains(e.Value?.ToString(), secret) || Fields(e.Value, secret)) return true; return false; }
            if (v is IEnumerable en) { foreach (var x in en) if (Contains(x?.ToString(), secret) || Fields(x, secret)) return true; return false; }
            return false;
        }

        private static bool Fields(object? o, string secret)
        {
            if (o == null || o is string || o.GetType().IsPrimitive) return false;
            foreach (var f in o.GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
                if (f.GetValue(o) is string s && s.Contains(secret)) return true;
            return false;
        }

        [Test]
        public void RaisedIterations_RehashOnNextRightLoginAndSaveWithTheAccount()
        {
            using var r = new Rig(new PasswordWorker(iterations: 2000));
            r.Accounts.Save(new Account { Name = "velha", PasswordHash = PasswordHasher.Hash(Pass, 1000) });

            StringAssert.StartsWith("OK chars", r.Ask(r.W1, 1, $"AUTH velha {Pass}"));

            Assert.AreEqual(2000, PasswordWorker.IterationsOf(r.Accounts.Load("velha")!.PasswordHash));
        }

        // ------------------------------------------------------------ Realm 005: dois canais

        [Test]
        public void SameAccountOnTwoChannels_SecondIsRefused()
        {
            using var r = new Rig();
            StringAssert.StartsWith("OK", r.Ask(r.W1, 1, $"REGISTER alex {Pass}"));

            Assert.AreEqual("ERR " + Realm.AlreadyConnected, r.Ask(r.W2, 1, $"AUTH alex {Pass}"));
            r.W1.Disconnect(1); r.Round();
            StringAssert.StartsWith("OK chars", r.Ask(r.W2, 1, $"AUTH alex {Pass}"), "a mesma sessão (número) em outro canal é outra sessão");
        }

        [Test]
        public void RegisterSameNameOnTwoChannelsAtOnce_OnlyOneWins()
        {
            var fake = new FakeWorker();
            using var r = new Rig(fake);
            r.W1.Handle(1, $"REGISTER alex {Pass}");
            r.W2.Handle(1, $"REGISTER alex {Pass}");
            r.Round();

            Assert.AreEqual("ERR " + Realm.AccountExists, r.Reply(r.W2, 1), "o nome fica reservado enquanto o hash roda");
            fake.Finish(true, PasswordHasher.Hash(Pass, 1000)); r.Round();
            StringAssert.StartsWith("OK conta alex criada", r.Reply(r.W1, 1));
        }

        // ------------------------------------------------------------ Login seguro 006: RESUME no Realm

        private static string LoginAndDrop(Rig r, GameServer w, int session)
        {
            StringAssert.StartsWith("OK", r.Ask(w, session, $"REGISTER alex {Pass}"));
            var token = r.Token(w, session);
            w.Disconnect(session); r.Round();
            return token;
        }

        [Test]
        public void ResumeCodeFromChannel1_WorksOnChannel2_OnlyOnce()
        {
            using var r = new Rig();
            var token = LoginAndDrop(r, r.W1, 1);

            StringAssert.StartsWith("OK chars", r.Ask(r.W2, 5, $"RESUME alex {token}"));
            r.W2.Disconnect(5); r.Round();
            Assert.AreEqual("ERR " + Realm.BadResume, r.Ask(r.W1, 6, $"RESUME alex {token}"), "uso único");
        }

        [Test]
        public void ResumeCode_ExpiresTenMinutesAfterTheDrop()
        {
            using var r = new Rig();
            var token = LoginAndDrop(r, r.W1, 1);

            r.Clock.Advance(Realm.ResumeWindow + TimeSpan.FromSeconds(1));

            Assert.AreEqual("ERR " + Realm.BadResume, r.Ask(r.W1, 2, $"RESUME alex {token}"));
        }

        [Test]
        public void ResumeWhileOldConnectionIsStillOwner_KicksTheOldOneOnTheOtherChannel()
        {
            using var r = new Rig();
            StringAssert.StartsWith("OK", r.Ask(r.W1, 1, $"REGISTER alex {Pass}"));
            var token = r.Token(r.W1, 1);   // a conexão 1 ainda não caiu do lado do servidor

            StringAssert.StartsWith("OK chars", r.Ask(r.W2, 7, $"RESUME alex {token}"));

            Assert.IsNull(r.W1.GetSession(1), "a conexão antiga foi derrubada");
            Assert.IsTrue(r.W1.TryTakeKick(out var kicked, out _)); Assert.AreEqual(1, kicked);
            Assert.IsTrue(r.Realm.TryGetOwner("alex", out var o)); Assert.AreEqual(2, o.WorldId); Assert.AreEqual(7, o.SessionId);
        }

        [Test]
        public void ResumeOnOtherChannel_WaitsForTheOldChannelToSaveBeforeAnswering()
        {
            // o canal novo só carrega a conta depois que o antigo derrubou e salvou o herói (senão carrega um save velho)
            using var r = new Rig();
            StringAssert.StartsWith("OK", r.Ask(r.W1, 1, $"REGISTER alex {Pass}"));
            var token = r.Token(r.W1, 1);

            Assert.AreSame(GameServer.Deferred, r.W2.Handle(7, $"RESUME alex {token}"));
            for (int i = 0; i < 5; i++) { r.Realm.Pump(); r.W2.Tick(0f); }   // o canal 1 ainda não rodou o tick
            Assert.IsNull(r.Reply(r.W2, 7), "não responde antes de o canal antigo soltar a conta");
            Assert.IsNotNull(r.W1.GetSession(1));

            r.Until(() => r.W1.GetSession(1) == null);
            r.Until(() => r.Reply(r.W2, 7) is string got && got.StartsWith("OK chars"));
            Assert.IsTrue(r.Realm.TryGetOwner("alex", out var o)); Assert.AreEqual(2, o.WorldId); Assert.AreEqual(7, o.SessionId);
        }

        [Test]
        public void ResumeWaitingForAChannelThatStops_IsAnsweredWhenTheChannelStops()
        {
            using var r = new Rig();
            StringAssert.StartsWith("OK", r.Ask(r.W1, 1, $"REGISTER alex {Pass}"));
            var token = r.Token(r.W1, 1);

            Assert.AreSame(GameServer.Deferred, r.W2.Handle(7, $"RESUME alex {token}"));
            r.Realm.Pump();
            r.Realm.Post(new WorldStopped(1));   // o canal 1 caiu antes de tratar o aviso
            string? got = null;
            for (int i = 0; i < 5 && got == null; i++) { r.Realm.Pump(); r.W2.Tick(0f); got = r.Reply(r.W2, 7); }
            StringAssert.StartsWith("OK chars", got);
        }

        [Test]
        public void BanRevokesTheResumeCode()
        {
            using var r = new Rig();
            var token = LoginAndDrop(r, r.W1, 1);

            StringAssert.StartsWith("OK", r.W1.AdminBan("alex", 1, "teste", "console"));
            r.Round();

            Assert.AreEqual("ERR " + Realm.BadResume, r.Ask(r.W2, 2, $"RESUME alex {token}"));
        }

        // ------------------------------------------------------------ Realm 004: anúncio

        [Test]
        public void Announce_ReachesEverySessionOnBothChannels()
        {
            using var r = new Rig();
            StringAssert.StartsWith("OK", r.Ask(r.W1, 1, $"REGISTER ana {Pass}"));
            StringAssert.StartsWith("OK", r.Ask(r.W1, 1, "CREATE Ana GUA"));
            StringAssert.StartsWith("OK", r.Ask(r.W1, 1, "PLAY Ana"));
            StringAssert.StartsWith("OK", r.Ask(r.W2, 2, $"REGISTER beto {Pass}"));
            StringAssert.StartsWith("OK", r.Ask(r.W2, 2, "CREATE Beto GUA"));
            StringAssert.StartsWith("OK", r.Ask(r.W2, 2, "PLAY Beto"));
            r.W1.DrainOutbox(1); r.W2.DrainOutbox(2);

            r.W1.Announce("servidor reinicia às 22h");
            r.Round();

            Assert.IsTrue((r.W1.DrainOutbox(1) ?? new List<string>()).Any(l => l == "@EV CHAT;notice;Aviso;servidor reinicia às 22h"), "o canal de origem também recebe");
            Assert.IsTrue((r.W2.DrainOutbox(2) ?? new List<string>()).Any(l => l == "@EV CHAT;notice;Aviso;servidor reinicia às 22h"), "o outro canal recebe");
        }

        [Test]
        public void Announce_CleansTextAndFitsIn512Bytes()
        {
            using var r = new Rig();
            StringAssert.StartsWith("OK", r.Ask(r.W1, 1, $"REGISTER ana {Pass}"));
            StringAssert.StartsWith("OK", r.Ask(r.W1, 1, "CREATE Ana GUA"));
            StringAssert.StartsWith("OK", r.Ask(r.W1, 1, "PLAY Ana"));
            r.W1.DrainOutbox(1);

            r.W1.Announce("ação;quebra\nlinha " + new string('é', 400));
            r.Round();

            var line = r.W1.DrainOutbox(1)!.Single(l => l.StartsWith("@EV CHAT;notice;"));
            Assert.LessOrEqual(System.Text.Encoding.UTF8.GetByteCount(line), GameServer.MaxAnnounceBytes);
            Assert.IsFalse(line.Contains("\n"));
            Assert.AreEqual(3, line.Count(ch => ch == ';'), "o ';' do texto não quebra os campos");
        }

        // ------------------------------------------------------------ Realm 006: canal parado

        [Test]
        public void WorldStopped_FreesItsAccountsForTheOtherChannel()
        {
            using var r = new Rig();
            StringAssert.StartsWith("OK", r.Ask(r.W2, 1, $"REGISTER alex {Pass}"));

            r.Realm.Post(new WorldStopped(2));
            r.Round();

            Assert.AreEqual(0, r.Realm.OnlineCount);
            StringAssert.StartsWith("OK chars", r.Ask(r.W1, 9, $"AUTH alex {Pass}"));
        }

        // ------------------------------------------------------------ Login seguro 007: GM e troca de senha

        /// <summary>Conta + herói no mundo (o comando GM pede herói).</summary>
        private static void EnterWithHero(Rig r, GameServer w, int session, string account, string hero)
        {
            StringAssert.StartsWith("OK", r.Ask(w, session, $"REGISTER {account} {Pass}"));
            StringAssert.StartsWith("OK", r.Ask(w, session, $"CREATE {hero} GUA"));
            StringAssert.StartsWith("OK", r.Ask(w, session, $"PLAY {hero}"));
        }

        [Test]
        public void GmBanOnChannel1_KicksTheAccountOnChannel2_SavesItAndRevokesResume()
        {
            using var r = new Rig(realmGm: new[] { "chefe" });
            EnterWithHero(r, r.W1, 1, "chefe", "Chefe");
            StringAssert.StartsWith("OK", r.Ask(r.W2, 2, $"REGISTER alex {Pass}"));
            var token = r.Token(r.W2, 2);

            var reply = r.Ask(r.W1, 1, "GM BAN alex perm trapaca");
            r.Round();

            Assert.AreEqual("OK alex: aplicado no canal 2", reply);
            Assert.IsTrue(r.Accounts.Load("alex")!.IsBanned(T0.UtcDateTime), "o canal dono gravou o banimento");
            Assert.IsNull(r.W2.GetSession(2), "a conta caiu no canal 2");
            Assert.AreEqual(0, r.Realm.OnlineCount - 1, "só o GM continua online");
            StringAssert.StartsWith("ERR", r.Ask(r.W1, 3, $"RESUME alex {token}"), "o código de volta foi apagado");
            StringAssert.Contains("banida", r.Ask(r.W1, 4, $"AUTH alex {Pass}"));
        }

        [Test]
        public void GmBanOfOfflineAccount_IsAppliedByTheChannelThatAsked()
        {
            using var r = new Rig(realmGm: new[] { "chefe" });
            EnterWithHero(r, r.W1, 1, "chefe", "Chefe");
            StringAssert.StartsWith("OK", r.Ask(r.W2, 2, $"REGISTER alex {Pass}"));
            r.W2.Disconnect(2); r.Round();

            StringAssert.StartsWith("OK conta alex banida", r.Ask(r.W1, 1, "GM BAN alex 3 teste"));
            Assert.IsTrue(r.Accounts.Load("alex")!.IsBanned(T0.UtcDateTime));
        }

        [Test]
        public void GmBanOfOfflineAccount_LoginOnOtherChannelWaitsUntilTheBanIsSaved()
        {
            // sem a trava, o canal 2 carregava a conta antes de o canal 1 gravar o BAN e, ao salvar o herói, desfazia o banimento
            using var r = new Rig(realmGm: new[] { "chefe" });
            EnterWithHero(r, r.W1, 1, "chefe", "Chefe");
            StringAssert.StartsWith("OK", r.Ask(r.W2, 2, $"REGISTER alex {Pass}"));
            r.W2.Disconnect(2); r.Round();

            Assert.AreSame(GameServer.Deferred, r.W1.Handle(1, "GM BAN alex 3 teste"));
            r.Realm.Pump();   // o Realm respondeu "aplique aí", mas o canal 1 ainda não rodou o tick
            Assert.IsFalse(r.Accounts.Load("alex")!.IsBanned(T0.UtcDateTime));
            Assert.AreSame(GameServer.Deferred, r.W2.Handle(3, $"AUTH alex {Pass}"));
            string? early = null;
            var sw = Stopwatch.StartNew();
            while (early == null && sw.ElapsedMilliseconds < 5000) { r.Realm.Pump(); r.W2.Tick(0f); early = r.Reply(r.W2, 3); Thread.Sleep(2); }
            Assert.AreEqual("ERR " + Realm.AlreadyConnected, early);

            r.Until(() => r.Reply(r.W1, 1) != null);   // o canal 1 grava o BAN e solta a conta
            Assert.IsTrue(r.Accounts.Load("alex")!.IsBanned(T0.UtcDateTime));
            r.Realm.Pump();   // o Realm lê o aviso que solta a conta
            Assert.IsFalse(r.Realm.TryGetOwner("alex", out _));
            StringAssert.StartsWith("ERR esta conta está banida", r.Ask(r.W2, 4, $"AUTH alex {Pass}"));
        }

        [Test]
        public void GmCommandFromAccountNotInTheRealmList_IsRefused()
        {
            // o canal acha que "falso" é GM; a lista que vale é a do Realm
            using var r = new Rig(realmGm: new[] { "chefe" }, worldGm: new[] { "falso" });
            EnterWithHero(r, r.W1, 1, "falso", "Falso");
            StringAssert.StartsWith("OK", r.Ask(r.W2, 2, $"REGISTER alex {Pass}"));

            Assert.AreEqual("ERR " + Realm.NotGm, r.Ask(r.W1, 1, "GM BAN alex perm"));
            Assert.IsFalse(r.Accounts.Load("alex")!.IsBanned(T0.UtcDateTime));
        }

        [Test]
        public void GmCannotBanAnotherGmFromTheGame_ButTheConsoleCan()
        {
            using var r = new Rig(realmGm: new[] { "chefe", "outro" });
            EnterWithHero(r, r.W1, 1, "chefe", "Chefe");
            StringAssert.StartsWith("OK", r.Ask(r.W2, 2, $"REGISTER outro {Pass}"));

            Assert.AreEqual("ERR " + Realm.GmOnGm, r.Ask(r.W1, 1, "GM BAN outro perm"));
            StringAssert.StartsWith("OK pedido enviado", r.W1.AdminBan("outro", 0, "console", "console"));
            r.Round(); r.Round();
            Assert.IsTrue(r.Accounts.Load("outro")!.IsBanned(T0.UtcDateTime));
        }

        [Test]
        public void GmMuteOnChannel1_ReachesTheHeroOnChannel2()
        {
            using var r = new Rig(realmGm: new[] { "chefe" });
            EnterWithHero(r, r.W1, 1, "chefe", "Chefe");
            EnterWithHero(r, r.W2, 2, "alex", "Alex");

            Assert.AreEqual("OK alex: aplicado no canal 2", r.Ask(r.W1, 1, "GM MUTE Alex 10"));

            StringAssert.StartsWith("ERR seu chat está bloqueado", r.Ask(r.W2, 2, "SAY oi"));
        }

        [Test]
        public void Pass_ChangesThePasswordInTheWorker()
        {
            using var r = new Rig();
            StringAssert.StartsWith("OK", r.Ask(r.W1, 1, $"REGISTER alex {Pass}"));

            Assert.AreEqual("ERR " + Realm.WrongCurrentPassword, r.Ask(r.W1, 1, "PASS errada99 novasenha1"));
            Assert.AreEqual("OK senha trocada", r.Ask(r.W1, 1, $"PASS {Pass} novasenha1"));
            r.W1.Disconnect(1); r.Round();

            Assert.AreEqual("ERR " + Realm.BadPassword, r.Ask(r.W2, 2, $"AUTH alex {Pass}"));
            StringAssert.StartsWith("OK chars", r.Ask(r.W2, 3, "AUTH alex novasenha1"));
        }

        [Test]
        public void ConsoleResetPass_KicksTheOnlineAccountAndTheTemporaryPasswordWorks()
        {
            using var r = new Rig();
            StringAssert.StartsWith("OK", r.Ask(r.W2, 2, $"REGISTER alex {Pass}"));

            var answer = r.W1.AdminResetPassword("alex", "console", out var temp);
            r.Until(() => r.W2.GetSession(2) == null);
            r.Round();

            StringAssert.StartsWith("OK pedido enviado", answer);
            Assert.IsFalse(answer.Contains(temp), "a senha temporária não vai para o registro");
            StringAssert.StartsWith("OK chars", r.Ask(r.W1, 5, $"AUTH alex {temp}"));
        }
    }
}
