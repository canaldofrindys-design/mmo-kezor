// Stories: production/epics/rede-protocolo-tick/story-006-snapshot-delta-servidor.md e story-007-snapshot-delta-cliente.md (ADR-0014 Decisões 6 e 7)
using System.Collections.Generic;
using System.Linq;
using Kezor.Core;
using Kezor.Core.Net;
using Kezor.Core.Server;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class SnapshotDeltaTests
    {
        private static GameServer NewServer() =>
            new GameServer(new SystemRandom(1), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999, AutosaveSeconds = 0 });

        /// <summary>Roda até o próximo snapshot e devolve as linhas de cada sessão.</summary>
        private static Dictionary<int, List<string>> Snap(GameServer gs)
        {
            for (int i = 0; i < 3; i++) gs.Tick(1f / 30);
            return gs.SessionIds.ToList().ToDictionary(id => id, id => gs.DrainOutbox(id)?.ToList() ?? new List<string>());
        }

        private static string[] Items(List<string> lines) =>
            lines.Where(l => l.StartsWith("@S ")).SelectMany(l => l.Split(Protocol.ListSep).Skip(1)).ToArray();

        private static bool About(string item, int id) => item.Split(Protocol.Sep) is var f &&
            (f[0] == "+" ? f.Length > 2 && f[2] == id.ToString() : f.Length > 1 && f[1] == id.ToString());

        [Test]
        public void HeroEntersOnceIsSilentWhenIdleAndOnlyMovesWithTilde()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Visto GUA"); gs.Handle(2, "CREATE Vendo GUA");
            var a = gs.GetCharacter(1)!;
            var first = Items(Snap(gs)[2]);
            Assert.AreEqual(1, first.Count(i => i.StartsWith("+;P;" + a.Id + ";Visto;")), "entrou na vista: ficha uma vez");
            Assert.AreEqual(1, first.Count(i => i.StartsWith("~;" + a.Id + ";")), "e a posição");
            for (int n = 0; n < 3; n++) Assert.IsFalse(Items(Snap(gs)[2]).Any(i => About(i, a.Id)), "parado: nada");
            a.X += 1f;
            var moved = Items(Snap(gs)[2]).Where(i => About(i, a.Id)).ToArray();
            Assert.AreEqual(1, moved.Length); StringAssert.StartsWith("~;" + a.Id + ";", moved[0]);
            gs.Handle(1, "GM LEVEL 30");
            Assert.IsTrue(Items(Snap(gs)[2]).Any(i => i.StartsWith("+;P;" + a.Id + ";Visto;30;")), "mudou a ficha: + de novo");
        }

        [Test]
        public void LeavingTheViewSendsMinusWithAReason()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Sumido GUA"); gs.Handle(2, "CREATE Olheiro GUA");
            var a = gs.GetCharacter(1)!; var b = gs.GetCharacter(2)!;
            var m = gs.Monsters.Values.First(x => !x.Temporary && x.MapId == b.MapId);
            b.X = m.X; b.Z = m.Z; a.X = m.X; a.Z = m.Z;   // os três juntos
            Snap(gs);
            m.Hp = 0; m.RespawnTimer = 999;
            Assert.Contains("-;" + m.Id + ";1", Items(Snap(gs)[2]), "monstro morreu: motivo 1");
            gs.Disconnect(1);
            Assert.Contains("-;" + a.Id + ";0", Items(Snap(gs)[2]), "saiu do mundo: motivo 0");
            m.Respawn();
            Assert.IsTrue(Items(Snap(gs)[2]).Any(i => i.StartsWith("+;M;" + m.Id + ";")), "renasceu com o mesmo id: + novo");
        }

        [Test]
        public void MapChangeSendsMeBeforeARestartAndTheClientKeepsTheNewMap()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Viajante GUA");
            var c = gs.GetCharacter(1)!;
            var cs = new ClientState();
            foreach (var l in Snap(gs)[1]) cs.Process(l);
            gs.Handle(1, "GM LEVEL 50"); c.Gold = 200_000;
            StringAssert.StartsWith("OK", gs.Handle(1, "WARP CRIPTA"));
            var lines = gs.DrainOutbox(1)!.ToList(); lines.AddRange(Snap(gs)[1]);
            int me = lines.FindLastIndex(l => l.StartsWith("@ME ")), s = lines.FindIndex(l => l.StartsWith("@S "));
            Assert.IsTrue(me >= 0 && me < s, "@ME sai antes do @S");
            Assert.AreEqual("!", lines[s].Split(Protocol.ListSep)[1], "o @S recomeça");
            foreach (var l in lines) cs.Process(l);
            Assert.AreEqual(MapDefinition.CryptId, cs.MapId);
            Assert.IsTrue(cs.Entities.ContainsKey(c.Id), "o próprio herói está no mapa novo (nada apagado pelo @ME)");
            Assert.AreEqual(c.X, cs.Me.X, 0.01f, "a posição do herói vem do ~");
            Assert.IsTrue(cs.Entities.Values.Where(e => e.Kind == EntityKind.Monster).All(e => gs.Monsters[e.Id].MapId == MapDefinition.CryptId));
        }

        [Test]
        public void RefreshRestartsAtMostEveryTenSeconds()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Perdido GUA");
            Snap(gs); Snap(gs);
            Assert.AreEqual("OK", gs.Handle(1, "REFRESH"));
            Assert.AreEqual("!", Items(Snap(gs)[1]).FirstOrDefault());
            StringAssert.StartsWith("ERR", gs.Handle(1, "REFRESH"), "de novo logo depois: recusado");
            for (int i = 0; i < 101; i++) gs.Tick(0.1f);
            Assert.AreEqual("OK", gs.Handle(1, "REFRESH"));
        }

        [Test]
        public void UnknownIdIsIgnoredAndAsksForRefreshOnce()
        {
            var cs = new ClientState();
            cs.Process("@S 1|~;999;1;1;10;10;0");
            Assert.IsFalse(cs.Entities.ContainsKey(999), "~ não cria entidade");
            Assert.IsTrue(cs.RefreshWanted);
            cs.RefreshWanted = false;
            cs.Process("@S 2|-;998;0");
            Assert.IsFalse(cs.RefreshWanted, "no máximo 1 pedido a cada 10 s");
            cs.Process("@S 3|+;D;5;1;0;0;Maçã|~;5;2;3;0;0;0");
            Assert.AreEqual(2f, cs.Entities[5].X);
            int reason = -1; cs.EntityRemoved += (e, r) => reason = r;
            cs.Process("@S 4|-;5;1");
            Assert.IsFalse(cs.Entities.ContainsKey(5)); Assert.AreEqual(1, reason);
            cs.Process("@S 5|+;D;6;1;0;0;Maçã|~;6;2;3;0;0;0");
            cs.Process("@WELCOME 1 3");
            cs.Process("@ME 1;X;1;1;0;100;10;10;5;5;0;0;1;1;1;1;0;1;2;0;0;1;1;1;0;0;;;3;");
            Assert.IsTrue(cs.Entities.ContainsKey(6), "@WELCOME e @ME não apagam entidades");
            cs.Process("@S 6|!");
            Assert.AreEqual(0, cs.Entities.Count, "só o ! apaga");
        }

        [Test]
        public void HundredIdleHeroesSendNothingAndTenWalkersSendTenTildes()
        {
            var gs = NewServer();
            for (int i = 1; i <= 100; i++) StringAssert.StartsWith("OK", gs.Handle(i, $"CREATE Praca{i:000} GUA"));
            var heroes = Enumerable.Range(1, 100).Select(i => gs.GetCharacter(i)!).ToList();
            var ids = new HashSet<string>(heroes.Select(h => h.Id.ToString()));
            Snap(gs);
            bool HeroItem(string i) { var f = i.Split(Protocol.Sep); return ids.Contains(f[0] == "+" ? f[2] : f.Length > 1 ? f[1] : ""); }
            var idle = Snap(gs);
            Assert.IsTrue(idle.Values.All(l => !Items(l).Any(HeroItem)), "parados: nenhum herói no @S");
            foreach (var h in heroes.Take(10)) h.X += 0.5f;
            var walk = Snap(gs);
            foreach (var l in walk.Values)
            {
                var hs = Items(l).Where(HeroItem).ToArray();
                Assert.AreEqual(10, hs.Length, "10 andando: 10 ~");
                Assert.IsTrue(hs.All(i => i.StartsWith("~;")));
            }
        }

        [Test]
        public void ClientViewMatchesKnownAfter200Snapshots()
        {
            var gs = NewServer();
            var rng = new System.Random(7);
            var clients = new Dictionary<int, ClientState>();
            int next = 1;
            void Join() { int id = next++; gs.Handle(id, $"CREATE Robo{id:000} GUA"); clients[id] = new ClientState(); }
            for (int i = 0; i < 12; i++) Join();
            for (int n = 0; n < 200; n++)
            {
                foreach (var id in clients.Keys.ToList())
                {
                    var c = gs.GetCharacter(id);
                    if (c == null) continue;
                    int roll = rng.Next(100);
                    if (roll < 40) gs.Handle(id, $"MOVE {c.X + rng.Next(-8, 9)} {c.Z + rng.Next(-8, 9)}");
                    else if (roll == 40) { clients.Remove(id); gs.Disconnect(id); }
                }
                if (n % 20 == 0) Join();
                foreach (var kv in Snap(gs))
                    if (clients.TryGetValue(kv.Key, out var cs)) foreach (var l in kv.Value) cs.Process(l);
            }
            for (int n = 0; n < 60; n++)   // todo mundo para de andar: as posições têm de bater
                foreach (var kv in Snap(gs))
                    if (clients.TryGetValue(kv.Key, out var cs)) foreach (var l in kv.Value) cs.Process(l);
            foreach (var kv in clients)
            {
                var s = gs.GetSession(kv.Key)!;
                CollectionAssert.AreEquivalent(s.Known.Keys, kv.Value.Entities.Keys, $"sessão {kv.Key}: cliente = Known");
                Assert.IsFalse(kv.Value.RefreshWanted, "nunca perdeu o fio");
                foreach (var e in kv.Value.Entities.Values.Where(e => e.Kind == EntityKind.Player))
                    Assert.AreEqual(gs.OnlineCharacter(e.Name)!.X, e.X, 0.06f, "posição em dia");
            }
        }
    }
}
