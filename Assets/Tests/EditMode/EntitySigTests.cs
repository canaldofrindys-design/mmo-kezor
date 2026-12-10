// Story: production/epics/rede-protocolo-tick/story-005-assinaturas-ficha-movimento.md (ADR-0014 Decisão 5)
using System.Linq;
using Kezor.Core;
using Kezor.Core.Server;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class EntitySigTests
    {
        private static void EachFieldChanges(string method, int fields, ulong baseline, params ulong[] changed)
        {
            // campo novo na ficha sem caso aqui faz o número de parâmetros não bater: o teste quebra até alguém testar o campo
            Assert.AreEqual(fields, typeof(EntitySig).GetMethod(method)!.GetParameters().Length, $"{method}: todo campo tem caso no teste");
            Assert.AreEqual(fields, changed.Length, $"{method}: um caso por campo");
            for (int i = 0; i < changed.Length; i++) Assert.AreNotEqual(baseline, changed[i], $"{method}: mudar o campo {i} muda a assinatura");
            Assert.AreEqual(changed.Length, changed.Distinct().Count(), $"{method}: campos diferentes, assinaturas diferentes");
        }

        [Test]
        public void EveryPlayerFieldChangesInfoSig()
        {
            ulong P(int id = 7, string name = "Heroi", int level = 10, int cls = 1, int party = 0, int infamy = 0, int weapon = 5,
                    string app = "a1", string guild = "", string shop = "", int rebirths = 0, int race = 0, int prof = 0)
                => EntitySig.Player(id, name, level, cls, party, infamy, weapon, app, guild, shop, rebirths, race, prof);
            EachFieldChanges(nameof(EntitySig.Player), 13, P(),
                P(id: 8), P(name: "Heroa"), P(level: 11), P(cls: 2), P(party: 3), P(infamy: 1), P(weapon: 6),
                P(app: "a2"), P(guild: "Lobos"), P(shop: "Barato"), P(rebirths: 1), P(race: 2), P(prof: 211));
            Assert.AreEqual(P(), P(), "estável");
        }

        [Test]
        public void EveryMonsterBannerAndDropFieldChangesInfoSig()
        {
            ulong M(int id = 1, int def = 2, int owner = 0, int lives = 0) => EntitySig.Monster(id, def, owner, lives);
            EachFieldChanges(nameof(EntitySig.Monster), 4, M(), M(id: 9), M(def: 3), M(owner: 4), M(lives: 1));

            ulong B(int id = 1, int kind = 1, string owner = "Ana", float radius = 8f, int value = 10) => EntitySig.Banner(id, kind, owner, radius, value);
            EachFieldChanges(nameof(EntitySig.Banner), 5, B(), B(id: 2), B(kind: 2), B(owner: "Bia"), B(radius: 9f), B(value: 11));

            ulong D(int id = 1, int def = 2, int level = 0, int rarity = 0, string name = "Espada") => EntitySig.Drop(id, def, level, rarity, name);
            EachFieldChanges(nameof(EntitySig.Drop), 5, D(), D(id: 2), D(def: 3), D(level: 1), D(rarity: 1), D(name: "Espada +1"));
        }

        [Test]
        public void EveryMoveFieldChangesMoveSig()
        {
            ulong V(float x = 10f, float z = 20f, int hp = 50, int maxHp = 100, int dir = 90) => EntitySig.Move(x, z, hp, maxHp, dir);
            EachFieldChanges(nameof(EntitySig.Move), 5, V(), V(x: 10.1f), V(z: 20.1f), V(hp: 49), V(maxHp: 101), V(dir: 91));
            Assert.AreEqual(V(), V(x: 10.04f), "menos de meio décimo não muda");
            Assert.AreNotEqual(EntitySig.Add(EntitySig.Add(EntitySig.Seed, "ab"), "c"), EntitySig.Add(EntitySig.Add(EntitySig.Seed, "a"), "bc"));
        }

        private static GameServer NewServer() =>
            new GameServer(new SystemRandom(1), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999, AutosaveSeconds = 0 });

        private static void Snapshot(GameServer gs) { for (int i = 0; i < 3; i++) gs.Tick(1f / 30); foreach (var id in gs.SessionIds.ToList()) gs.DrainOutbox(id); }

        [Test]
        public void PlusLineIsRebuiltOnlyWhenInfoChanges()
        {
            var gs = NewServer();
            StringAssert.StartsWith("OK", gs.Handle(1, "CREATE Parado GUA"));
            var c = gs.GetCharacter(1)!;
            Snapshot(gs);
            var e = gs.SnapEntry(c.Id)!;
            Assert.IsNotNull(e);
            StringAssert.StartsWith("+;P;" + c.Id + ";Parado;", e.Plus);
            int plus = e.PlusBuilds, line = e.MoveBuilds;
            for (int i = 0; i < 5; i++) Snapshot(gs);
            Assert.AreEqual(plus, e.PlusBuilds, "parado: ficha guardada");
            Assert.AreEqual(line, e.MoveBuilds, "parado: movimento guardado");

            c.X += 2f; Snapshot(gs);
            Assert.AreEqual(plus, e.PlusBuilds, "andar não refaz a ficha");
            Assert.AreEqual(line + 1, e.MoveBuilds, "andar refaz o ~");

            c.Karma = Kezor.Core.Characters.Character.HighKarma; Snapshot(gs);
            Assert.AreEqual(plus + 1, e.PlusBuilds, "mudar a infâmia (campo de ficha) refaz a ficha");
            StringAssert.Contains(";3;", e.Plus);
        }

        [Test]
        public void RespawnedMonsterGetsANewInfoSigWithTheSameId()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Olhador GUA");
            var m = gs.Monsters.Values.First(x => !x.Temporary);
            Snapshot(gs);
            ulong before = gs.SnapEntry(m.Id)!.InfoSig;
            m.Hp = 0; m.RespawnTimer = 0.05f;
            Snapshot(gs);
            Assert.IsNull(gs.SnapEntry(m.Id), "morto sai do snapshot e perde a entrada");
            for (int i = 0; i < 3 && m.IsDead; i++) Snapshot(gs);
            Assert.IsFalse(m.IsDead);
            Snapshot(gs);
            Assert.AreNotEqual(before, gs.SnapEntry(m.Id)!.InfoSig, "renascer com o mesmo id é ficha nova");
        }
    }
}
