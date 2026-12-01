// Story: inventario-e-bau 003 (dois clientes tentando abrir o mesmo baú em canais diferentes). ADR-0010.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Net;
using Kezor.Core.Server;
using Kezor.Core.Server.Realm;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>
    /// O host de verdade com dois canais (threads e TCP em portas livres) e saves em JSON numa pasta temporária. Os clientes
    /// só mandam comandos do protocolo; para pôr o herói ao lado da guardiã, o teste roda uma ação na thread do canal.
    /// </summary>
    public class VaultTwoChannelTests
    {
        private const string Pass = "segredo123";

        /// <summary>Os dois canais usam o mesmo banco, cada um da sua thread (no servidor dedicado é o SynchronizedRepository).</summary>
        private sealed class Locked : ICharacterRepository, IAccountRepository
        {
            private readonly JsonFileRepository _inner;
            private readonly object _gate = new object();
            public Locked(string dir) { _inner = new JsonFileRepository(dir); }
            public Character? Load(string name) { lock (_gate) return _inner.Load(name); }
            public void Save(Character c) { lock (_gate) _inner.Save(c); }
            public void Delete(string name) { lock (_gate) _inner.Delete(name); }
            Account? IAccountRepository.Load(string name) { lock (_gate) return ((IAccountRepository)_inner).Load(name); }
            public void Save(Account a) { lock (_gate) _inner.Save(a); }
        }

        private string _dir = "";
        private RealmHost? _host;
        private readonly ConcurrentQueue<Action>[] _onChannel = { new ConcurrentQueue<Action>(), new ConcurrentQueue<Action>() };
        private GameServer[] _games = Array.Empty<GameServer>();
        private TcpServerHost[] _nets = Array.Empty<TcpServerHost>();

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "kezor-vault2-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
            var repo = new Locked(_dir);
            _games = new GameServer[2]; _nets = new TcpServerHost[2];
            var channels = new List<RealmChannel>();
            for (int i = 0; i < 2; i++)
            {
                var opt = new ServerOptions { RequireAccounts = true, PasswordIterations = 1000, EventFirstDelay = 99999, AutosaveSeconds = 0, Channel = i + 1 };
                _games[i] = new GameServer(new SystemRandom(10 + i), repo, opt, repo);
                _nets[i] = new TcpServerHost(_games[i], 0, bind: IPAddress.Loopback);
                var queue = _onChannel[i];
                channels.Add(new RealmChannel(_games[i], _nets[i]) { PreciseTiming = false, OnTick = _ => { while (queue.TryDequeue(out var a)) a(); } });
            }
            _host = new RealmHost(channels, null);
            _host.Start();
        }

        [TearDown]
        public void TearDown()
        {
            _host?.Stop();
            try { Directory.Delete(_dir, true); } catch { }
        }

        private static TcpClientConnection Connect(int port)
        {
            var c = new TcpClientConnection("127.0.0.1", port);
            var end = DateTime.UtcNow.AddSeconds(5);
            while (!c.Connected && c.Error == "" && DateTime.UtcNow < end) Thread.Sleep(5);
            Assert.IsTrue(c.Connected, "não conectou: " + c.Error);
            return c;
        }

        private static string Ask(TcpClientConnection c, string line)
        {
            c.Send(line);
            var end = DateTime.UtcNow.AddSeconds(5);
            while (DateTime.UtcNow < end)
            {
                while (c.TryReceive(out var l)) if (l.Length > 0 && l[0] != '@') return l;
                Thread.Sleep(5);
            }
            Assert.Fail($"sem resposta para {line}"); return "";
        }

        /// <summary>Roda na thread do canal e espera terminar.</summary>
        private void OnChannel(int channel, Action a)
        {
            using var done = new ManualResetEventSlim();
            _onChannel[channel - 1].Enqueue(() => { try { a(); } finally { done.Set(); } });
            Assert.IsTrue(done.Wait(5000), "o canal não rodou a ação");
        }

        /// <summary>Herói ao lado da guardiã do baú (na thread do canal, dona do World).</summary>
        private void StandAtVault(int channel, string hero)
        {
            OnChannel(channel, () =>
            {
                var g = _games[channel - 1];
                var id = g.SessionIds.First(id => g.GetCharacter(id)?.Name == hero);
                var c = g.GetCharacter(id)!;
                var npc = g.Map.Npcs.Single(n => n.Role == "vault");
                c.X = npc.X - 1.5f; c.Z = npc.Z;
            });
        }

        private TcpClientConnection EnterWorld(int channel, string account, string hero, bool register)
        {
            var c = Connect(_nets[channel - 1].Port);
            StringAssert.StartsWith("OK", Ask(c, register ? $"REGISTER {account} {Pass}" : $"AUTH {account} {Pass}"));
            if (register) StringAssert.StartsWith("OK", Ask(c, $"CREATE {hero} GUA"));
            StringAssert.StartsWith("OK", Ask(c, $"PLAY {hero}"));
            StandAtVault(channel, hero);
            return c;
        }

        [Test]
        public void TwoAccountsOnTwoChannels_EachOpensItsOwnVault()
        {
            using var a = EnterWorld(1, "alex", "Alex", register: true);
            using var b = EnterWorld(2, "bia", "Bia", register: true);

            StringAssert.StartsWith("OK baú aberto", Ask(a, "VAULT"));
            StringAssert.StartsWith("OK baú aberto", Ask(b, "VAULT"));
            StringAssert.StartsWith("OK", Ask(a, "VGOLDIN 100"));
            StringAssert.StartsWith("OK", Ask(b, "VGOLDIN 200"));
        }

        [Test]
        public void SameAccountWithTheVaultOpenOnChannel1_CannotLogIntoChannel2_AndAfterLeavingSeesTheSameItems()
        {
            // Arrange: alex no canal 1 com o baú aberto e 100 de ouro guardados
            var a = EnterWorld(1, "alex", "Alex", register: true);
            StringAssert.StartsWith("OK baú aberto", Ask(a, "VAULT"));
            StringAssert.StartsWith("OK", Ask(a, "VGOLDIN 100"));

            // Act + Assert: a mesma conta no canal 2 é recusada
            using (var second = Connect(_nets[1].Port))
                Assert.AreEqual("ERR esta conta já está conectada", Ask(second, $"AUTH alex {Pass}"));

            // sai do canal 1 (salva e solta a conta e o baú) e entra no 2: o baú tem o mesmo ouro
            a.Dispose();
            var end = DateTime.UtcNow.AddSeconds(5);
            while (_host!.Realm.OnlineCount > 0 && DateTime.UtcNow < end) Thread.Sleep(10);
            using var again = EnterWorld(2, "alex", "Alex", register: false);
            StringAssert.StartsWith("OK baú aberto", Ask(again, "VAULT"));
            StringAssert.StartsWith("OK", Ask(again, "VGOLDOUT 100"));
            StringAssert.StartsWith("ERR", Ask(again, "VGOLDOUT 1"), "só tinha os 100 do canal 1");
        }
    }
}
