// Story: inventario-e-bau 002 (baú da conta com um dono por vez no Realm). ADR-0010.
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
using NUnit.Framework;

namespace Kezor.Tests
{
    public class VaultLeaseTests
    {
        private const string Pass = "segredo123";
        private static readonly DateTimeOffset T0 = new DateTimeOffset(2026, 12, 1, 15, 0, 0, TimeSpan.Zero);

        /// <summary>Dois canais no mesmo Realm (sem worker de senha), relógio falso; o teste bombeia tudo.</summary>
        private sealed class Rig
        {
            public readonly FakeClock Clock = new FakeClock(T0);
            public readonly GameServer W1, W2;
            public readonly Realm Realm;

            public Rig()
            {
                var accounts = new InMemoryAccountRepository();
                var chars = new InMemoryCharacterRepository();
                W1 = new GameServer(new SystemRandom(1), chars, Options(1), accounts);
                W2 = new GameServer(new SystemRandom(2), chars, Options(2), accounts);
                Realm = new RealmBuilder().AddWorld(W1).AddWorld(W2).WithClock(Clock).Build();
                W1.AttachRealm(Realm); W2.AttachRealm(Realm);
            }

            private ServerOptions Options(int channel) =>
                new ServerOptions { RequireAccounts = true, PasswordIterations = 1000, EventFirstDelay = 99999, AutosaveSeconds = 0, Channel = channel, Clock = Clock };

            /// <summary>Realm e canais rodam <paramref name="seconds"/> de jogo em ticks de 0,1 s (0 = só tratam as caixas).</summary>
            public void Round(float seconds = 0f)
            {
                Realm.Pump(); W1.Tick(0f); W2.Tick(0f);
                for (float t = 0; t < seconds; t += 0.1f) { Realm.Pump(); W1.Tick(0.1f); W2.Tick(0.1f); }
            }

            /// <summary>Respostas sem @ da sessão, na ordem (bombeando até chegarem <paramref name="count"/>).</summary>
            public List<string> Replies(GameServer w, int session, int count)
            {
                var got = new List<string>();
                var sw = Stopwatch.StartNew();
                while (got.Count < count && sw.ElapsedMilliseconds < 5000)
                {
                    Round();
                    var o = w.DrainOutbox(session);
                    if (o != null) got.AddRange(o.Where(l => !l.StartsWith("@")));
                    if (got.Count < count) Thread.Sleep(1);
                }
                Assert.AreEqual(count, got.Count, "respostas: " + string.Join(" | ", got));
                return got;
            }

            public string Ask(GameServer w, int session, string line)
            {
                var r = w.Handle(session, line);
                return ReferenceEquals(r, GameServer.Deferred) ? Replies(w, session, 1)[0] : r;
            }

            /// <summary>Conta + herói no mundo, parado ao lado da guardiã do baú.</summary>
            public Character AtVault(GameServer w, int session, string account, string hero)
            {
                StringAssert.StartsWith("OK", Ask(w, session, $"REGISTER {account} {Pass}"));
                StringAssert.StartsWith("OK", Ask(w, session, $"CREATE {hero} GUA"));
                StringAssert.StartsWith("OK", Ask(w, session, $"PLAY {hero}"));
                var c = w.GetCharacter(session)!;
                var npc = w.Map.Npcs.Single(n => n.Role == "vault");
                c.X = npc.X - 1.5f; c.Z = npc.Z;
                return c;
            }
        }

        [Test]
        public void FirstVaultCommand_GetsTheLeaseAndAnswersLikeBefore()
        {
            var r = new Rig();
            r.AtVault(r.W1, 1, "alex", "Alex");

            StringAssert.StartsWith("OK baú aberto", r.Ask(r.W1, 1, "VAULT"));

            Assert.IsTrue(r.W1.HasVaultLease(1));
            Assert.AreEqual(1, r.Realm.VaultLeaseCount);
        }

        [Test]
        public void LinesSentWhileTheLeaseIsRequested_AreAnsweredInOrder()
        {
            var r = new Rig();
            var c = r.AtVault(r.W1, 1, "alex", "Alex");
            int pot = Enumerable.Range(0, Character.InventorySize).First(i => c.Inventory.Get(i)?.Def == ItemDatabase.HealthPotion);

            Assert.AreSame(GameServer.Deferred, r.W1.Handle(1, $"VPUT {pot} 10"));
            Assert.AreSame(GameServer.Deferred, r.W1.Handle(1, "PING"));
            Assert.AreSame(GameServer.Deferred, r.W1.Handle(1, $"VPUT {pot}"));

            var got = r.Replies(r.W1, 1, 3);
            StringAssert.StartsWith("OK", got[0]);
            Assert.AreEqual("OK pong", got[1]);
            StringAssert.StartsWith("OK", got[2]);
            Assert.AreEqual(15, c.Vault.Items.Get(0)!.Quantity);
        }

        [Test]
        public void SecondSessionOfTheSameAccount_DoesNotGetTheLease()
        {
            // a sessão única impede duas sessões da mesma conta no jogo; aqui a segunda é simulada direto no Realm
            var r = new Rig();
            r.AtVault(r.W1, 1, "alex", "Alex");
            StringAssert.StartsWith("OK", r.Ask(r.W1, 1, "VAULT"));

            r.Realm.Post(new VaultLeaseRequest(2, 9, "alex"));
            r.Round();

            Assert.IsTrue(r.W1.HasVaultLease(1), "S1 continua com o lease");
            Assert.AreEqual(1, r.Realm.VaultLeaseCount);
        }

        [Test]
        public void ReleaseWithAnOldLeaseNumber_IsIgnored_AndCommitCheckFollowsTheCurrentLease()
        {
            var r = new Rig();
            r.AtVault(r.W1, 1, "alex", "Alex");
            StringAssert.StartsWith("OK", r.Ask(r.W1, 1, "VAULT"));
            StringAssert.StartsWith("OK", r.Ask(r.W1, 1, "VCLOSE")); r.Round();
            StringAssert.StartsWith("OK", r.Ask(r.W1, 1, "VAULT"));   // lease novo (número 2)

            r.Realm.Post(new VaultLeaseRelease(1, 1, "alex", 1));       // número velho
            r.Round();

            Assert.AreEqual(1, r.Realm.VaultLeaseCount);
            Assert.IsTrue(r.Realm.HoldsVaultLease("alex", 1, 1, 2));
            Assert.IsFalse(r.Realm.HoldsVaultLease("alex", 1, 1, 1), "VaultCommit com lease errado é recusado");
            Assert.IsFalse(r.Realm.HoldsVaultLease("alex", 2, 1, 2), "mesmo número, outra sessão");
        }

        [Test]
        public void OtherAccount_OpensItsOwnVaultAtTheSameTime()
        {
            var r = new Rig();
            r.AtVault(r.W1, 1, "alex", "Alex");
            r.AtVault(r.W2, 1, "bia", "Bia");

            StringAssert.StartsWith("OK baú aberto", r.Ask(r.W1, 1, "VAULT"));
            StringAssert.StartsWith("OK baú aberto", r.Ask(r.W2, 1, "VAULT"));

            Assert.AreEqual(2, r.Realm.VaultLeaseCount);
        }

        [Test]
        public void Lease_FallsAfter120SecondsIdle_And119SecondsRenews()
        {
            var r = new Rig();
            r.AtVault(r.W1, 1, "alex", "Alex");
            StringAssert.StartsWith("OK", r.Ask(r.W1, 1, "VAULT"));

            r.Clock.Advance(TimeSpan.FromSeconds(119));
            r.Round(1.1f);
            Assert.IsTrue(r.W1.HasVaultLease(1), "119 s ainda vale");
            StringAssert.StartsWith("OK", r.Ask(r.W1, 1, "VGOLDIN 1"));   // mexer renova

            r.Clock.Advance(TimeSpan.FromSeconds(119));
            r.Round(1.1f);
            Assert.IsTrue(r.W1.HasVaultLease(1), "renovado aos 119 s");

            r.Clock.Advance(TimeSpan.FromSeconds(2));
            r.Round(1.1f); r.Round();
            Assert.IsFalse(r.W1.HasVaultLease(1));
            Assert.AreEqual(0, r.Realm.VaultLeaseCount);
        }

        [Test]
        public void Lease_FallsWhenClosingWalkingAwayOrGoingBackToSelect()
        {
            var r = new Rig();
            var c = r.AtVault(r.W1, 1, "alex", "Alex");
            var npc = r.W1.Map.Npcs.Single(n => n.Role == "vault");

            StringAssert.StartsWith("OK", r.Ask(r.W1, 1, "VAULT"));
            StringAssert.StartsWith("OK", r.Ask(r.W1, 1, "VCLOSE")); r.Round();
            Assert.AreEqual(0, r.Realm.VaultLeaseCount, "fechar");

            StringAssert.StartsWith("OK", r.Ask(r.W1, 1, "VAULT"));
            c.X = npc.X - (GameServer.VaultRange + 0.1f);   // 6,6 m
            r.Round(1.1f); r.Round();
            Assert.IsFalse(r.W1.HasVaultLease(1), "sair dos 6,5 m");
            Assert.AreEqual(0, r.Realm.VaultLeaseCount);

            c.X = npc.X - 1.5f;
            StringAssert.StartsWith("OK", r.Ask(r.W1, 1, "VAULT"));
            StringAssert.StartsWith("OK", r.Ask(r.W1, 1, "SELECT")); r.Round();
            Assert.AreEqual(0, r.Realm.VaultLeaseCount, "voltar para a seleção");
        }

        [Test]
        public void Lease_FallsOnLogoutAndWhenTheChannelStops()
        {
            var r = new Rig();
            r.AtVault(r.W1, 1, "alex", "Alex");
            r.AtVault(r.W2, 1, "bia", "Bia");
            StringAssert.StartsWith("OK", r.Ask(r.W1, 1, "VAULT"));
            StringAssert.StartsWith("OK", r.Ask(r.W2, 1, "VAULT"));

            r.W1.Disconnect(1); r.Round();
            Assert.AreEqual(1, r.Realm.VaultLeaseCount, "logout de alex");

            r.Realm.Post(new WorldStopped(2)); r.Round();
            Assert.AreEqual(0, r.Realm.VaultLeaseCount, "canal 2 parou");
        }

        [Test]
        public void VaultCommandFarFromTheGuardian_AnswersTheDistanceErrorWithoutAskingTheRealm()
        {
            var r = new Rig();
            var c = r.AtVault(r.W1, 1, "alex", "Alex");
            c.X += 30;

            StringAssert.StartsWith("ERR", r.W1.Handle(1, "VAULT"));
            Assert.IsFalse(r.W1.IsWaitingRealm(1));
        }
    }
}
