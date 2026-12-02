using System;
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.Server;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>Prêmio da Fenda (maps-and-events.md, critérios de aceite): ordem por dano, quem saiu fica sem nada,
    /// mochila cheia deixa o prêmio no chão e a fenda que fecha sozinha não paga ninguém.</summary>
    public class RiftPrizeTests
    {
        private static GameServer NewServer() =>
            new GameServer(new SystemRandom(11), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999, AutosaveSeconds = 0 });

        private static bool IsRift(Monster m) => m.MapId == MapDefinition.EscarpId &&
            (m.Def == MonsterCatalog.RiftShard || m.Def == MonsterCatalog.CrimsonFrostColossus);

        /// <summary>Herói forte na Escarpa, sem os monstros comuns do mapa por perto.</summary>
        private static Character StrongHeroAtEscarp(GameServer gs, int session, string name)
        {
            gs.Handle(session, $"CREATE {name} GUA");
            var c = gs.GetCharacter(session)!;
            c.Gold = 10_000_000;
            gs.Handle(session, "GM LEVEL 300");
            StringAssert.StartsWith("OK", gs.Handle(session, "ADD VIT 600"));
            StringAssert.StartsWith("OK", gs.Handle(session, "WARP ESCARPA"));
            foreach (var m in gs.Monsters.Values) if (m.MapId == MapDefinition.EscarpId && !IsRift(m)) m.Hp = 0;
            return c;
        }

        /// <summary>O herói da sessão derruba o monstro (vida baixa, heróis curados a cada golpe).</summary>
        private static void KillWith(GameServer gs, int session, Monster m)
        {
            var c = gs.GetCharacter(session)!;
            for (int i = 0; i < 400 && !m.IsDead && gs.Monsters.ContainsKey(m.Id); i++)
            {
                c.Hp = c.MaxHp; c.Mp = c.MaxMp;
                c.X = m.X + 1; c.Z = m.Z;
                if (m.Hp > 50) m.Hp = 50;
                gs.Handle(session, $"ATTACK {m.Id}");
                gs.Tick(0.1f);
            }
            Assert.IsTrue(m.IsDead || !gs.Monsters.ContainsKey(m.Id), $"{m.Name} não caiu");
        }

        /// <summary>Abre a fenda e derruba as duas ondas de Estilhaços; devolve o Colosso vivo.</summary>
        private static Monster OpenRiftUpToTheColossus(GameServer gs, int session)
        {
            StringAssert.StartsWith("OK", gs.Handle(session, "GM RIFT"));
            for (int wave = 1; wave <= 2; wave++)
            {
                foreach (var m in gs.Monsters.Values.Where(m => IsRift(m) && !m.IsDead).ToList()) KillWith(gs, session, m);
                gs.Tick(0.1f);
            }
            return gs.Monsters.Values.Single(m => IsRift(m) && !m.IsDead);
        }

        private static int Runes(Character c) => c.Inventory.Items().Where(x => x.item.Def.Kind == ItemKind.Rune).Sum(x => x.item.Quantity);

        [Test]
        public void SixOnTheBoard_SecondOffline_PrizesFollowTheOrderAndTheSecondGetsNothing()
        {
            // Arrange: seis heróis; o 1º luta, os outros só aparecem no placar (dano posto no Colosso)
            var gs = NewServer();
            var first = StrongHeroAtEscarp(gs, 1, "Primeiro");
            var others = new Character[7];
            for (int s = 2; s <= 6; s++) { gs.Handle(s, $"CREATE Heroi{s} GUA"); others[s] = gs.GetCharacter(s)!; }
            var colossus = OpenRiftUpToTheColossus(gs, 1);
            int[] damage = { 0, 0, 90_000_000, 80_000_000, 70_000_000, 60_000_000, 50_000_000 };
            for (int s = 2; s <= 6; s++) colossus.DamageBy[others[s].Id] = damage[s];
            colossus.DamageBy[first.Id] = 100_000_000;
            var gold = others.Select(c => c?.Gold ?? 0).ToArray();
            var second = others[2];
            long secondGold = second.Gold; int secondRunes = Runes(second);

            // Act: o 2º sai do jogo; o 1º derruba o Colosso
            gs.Disconnect(2);
            int firstRunes = Runes(first);
            KillWith(gs, 1, colossus);
            gs.Tick(0.1f);

            // Assert: 3º e 4º sobem para os prêmios de 2º/3º lugar; 5º e 6º levam o de 4º/5º
            Assert.IsFalse(gs.RiftActive);
            Assert.AreEqual(3, Runes(first) - firstRunes, "1º: 3 runas");
            Assert.AreEqual(secondGold, second.Gold, "o 2º saiu: sem ouro");
            Assert.AreEqual(secondRunes, Runes(second), "o 2º saiu: sem runas");
            foreach (var (s, g, r) in new[] { (3, 1_500_000L, 2), (4, 1_500_000L, 2), (5, 700_000L, 1), (6, 700_000L, 1) })
            {
                Assert.AreEqual(g, others[s].Gold - gold[s], $"{s}º no placar: ouro");
                Assert.AreEqual(r, Runes(others[s]), $"{s}º no placar: runas");
            }
        }

        [Test]
        public void ColossusFallsToTheCurseOfAHeroWhoLeft_TheRiftStillEndsInVictoryAndPaysTheBoard()
        {
            // Arrange: o 1º derrubou as ondas (está no placar); no Colosso só o 2º feriu, com a chaga, e saiu do jogo
            var gs = NewServer();
            var first = StrongHeroAtEscarp(gs, 1, "Primeiro");
            gs.Handle(2, "CREATE Maldito GUA");
            var cursed = gs.GetCharacter(2)!;
            var colossus = OpenRiftUpToTheColossus(gs, 1);
            colossus.DamageBy.Clear();
            colossus.Hp = 5;
            colossus.DotPerSecond = 100; colossus.DotOwner = cursed.Id; colossus.DotNext = 0; colossus.DotUntil = double.MaxValue;
            gs.Disconnect(2);
            int firstRunes = Runes(first);
            first.X += 40;   // longe do Colosso: quem derruba é a chaga

            // Act
            for (int i = 0; i < 15 && gs.RiftActive; i++) gs.Tick(0.1f);

            // Assert: a fenda fecha em vitória e o placar recebe
            Assert.IsFalse(gs.RiftActive, "o Colosso caiu: a fenda fecha agora, não no fim do tempo");
            Assert.AreEqual(3, Runes(first) - firstRunes, "o 1º do placar leva as 3 runas");
        }

        [Test]
        public void FullBag_PrizeStaysOnTheGround_ReservedFor120s_AndGoneAt300s()
        {
            // Arrange: o vencedor de mochila cheia e outro herói ao lado dele
            var gs = NewServer();
            var a = StrongHeroAtEscarp(gs, 1, "Cheio");
            var b = StrongHeroAtEscarp(gs, 2, "Vizinho");
            while (a.Inventory.TryAdd(new Item(ItemDatabase.StormBlade), out _)) { }
            while (a.Inventory.TryAdd(new Item(ItemDatabase.BasaltRing), out _)) { }   // tapa os buracos de 1×1
            var colossus = OpenRiftUpToTheColossus(gs, 1);
            colossus.DamageBy[a.Id] = 100_000_000;

            // Act
            KillWith(gs, 1, colossus);
            gs.Tick(0.1f);

            // Assert: as 3 runas do prêmio estão no chão, aos pés dele, reservadas 120 s e somem aos 300 s
            var prize = gs.GroundItems.Values.Where(g => g.OwnerId == a.Id && g.Item.Def.Kind == ItemKind.Rune
                                                         && Math.Abs(g.ExpiresAt - g.ReservedUntil - 180) < 0.01).ToList();
            Assert.AreEqual(3, prize.Count, "3 runas do 1º lugar no chão");
            Assert.IsTrue(prize.All(g => g.MapId == a.MapId && Math.Abs(g.X - a.X) < 0.01 && Math.Abs(g.Z - a.Z) < 0.01), "aos pés do herói");
            int id = prize[0].Id;
            b.X = a.X; b.Z = a.Z;
            gs.Handle(2, $"PICK {id}");
            gs.Tick(0.1f);
            Assert.IsTrue(gs.GroundItems.ContainsKey(id), "reservado para o vencedor");
            Assert.IsTrue(gs.GetSession(2)!.Outbox.Any(l => l.Contains("reservado para outro jogador")));
            for (int i = 0; i < 2990; i++) { a.Hp = a.MaxHp; b.Hp = b.MaxHp; gs.Tick(0.1f); }   // ~299 s depois do prêmio
            Assert.IsTrue(gs.GroundItems.Values.Any(g => g.OwnerId == a.Id && g.Item.Def.Kind == ItemKind.Rune && Math.Abs(g.ExpiresAt - g.ReservedUntil - 180) < 0.01)
                          || !gs.GroundItems.ContainsKey(id), "ainda há prêmio no chão antes dos 300 s (ou o vizinho já levou depois da reserva)");
            for (int i = 0; i < 20; i++) gs.Tick(0.1f);
            Assert.IsFalse(gs.GroundItems.Values.Any(g => g.OwnerId == a.Id && Math.Abs(g.ExpiresAt - g.ReservedUntil - 180) < 0.01), "sumiu aos 300 s");
        }

        [Test]
        public void ColossusAliveAfter600s_MonstersVanish_AndNobodyGetsAPrize()
        {
            // Arrange: o herói fere a fenda (tem contribuição), mas não mata o Colosso
            var gs = NewServer();
            var a = StrongHeroAtEscarp(gs, 1, "Lento");
            StringAssert.StartsWith("OK", gs.Handle(1, "GM RIFT"));
            KillWith(gs, 1, gs.Monsters.Values.First(m => IsRift(m) && !m.IsDead));
            Assert.Greater(gs.RiftContribution(a.Id), 0);
            long gold = a.Gold; int runes = Runes(a);
            a.X = 5; a.Z = 5;   // longe da fenda

            // Act: o tempo acaba
            for (int i = 0; i < 7000 && gs.RiftActive; i++) { a.Hp = a.MaxHp; gs.Tick(0.1f); }

            // Assert
            Assert.IsFalse(gs.RiftActive);
            Assert.IsFalse(gs.Monsters.Values.Any(IsRift), "os monstros da fenda somem");
            Assert.AreEqual(gold, a.Gold, "sem ouro de prêmio");
            Assert.AreEqual(runes, Runes(a), "sem runas de prêmio");
            Assert.IsTrue(gs.GetSession(1)!.Outbox.Any(l => l.Contains("ninguém derrotou o Colosso")));
        }
    
        [Test]
        public void HeroAtTheEscarp_SeesHisPlaceAndDamageEverySecond_AndTheBoardClosesWithTheRift()
        {
            // Arrange: dois heróis na Escarpa; só o primeiro fere a fenda
            var gs = NewServer();
            var a = StrongHeroAtEscarp(gs, 1, "Placar");
            StrongHeroAtEscarp(gs, 2, "Olhando");
            StringAssert.StartsWith("OK", gs.Handle(1, "GM RIFT"));
            KillWith(gs, 1, gs.Monsters.Values.First(m => IsRift(m) && !m.IsDead));
            gs.DrainOutbox(1); gs.DrainOutbox(2);

            // Act: passa um pouco mais de um segundo
            for (int i = 0; i < 12; i++) { a.Hp = a.MaxHp; gs.Tick(0.1f); }
            var viewA = new Kezor.Core.Net.ClientState(); foreach (var l in gs.DrainOutbox(1)!) viewA.Process(l);
            var viewB = new Kezor.Core.Net.ClientState(); foreach (var l in gs.DrainOutbox(2)!) viewB.Process(l);

            // Assert: o que feriu está em 1º com o dano do servidor; o outro vê que ainda não entrou no placar
            Assert.AreEqual(1, viewA.RiftWave);
            Assert.AreEqual(1, viewA.RiftPlace);
            Assert.AreEqual(gs.RiftContribution(a.Id), viewA.RiftDamage);
            Assert.AreEqual(1, viewA.RiftBoard);
            Assert.That(viewA.RiftSecondsLeft, Is.InRange(1, 600));
            Assert.AreEqual(0, viewB.RiftPlace);
            Assert.AreEqual(1, viewB.RiftWave);

            // e o tempo acaba: o placar fecha
            for (int i = 0; i < 7000 && gs.RiftActive; i++) { a.Hp = a.MaxHp; gs.Tick(0.1f); }
            foreach (var l in gs.DrainOutbox(1)!) viewA.Process(l);
            Assert.AreEqual(0, viewA.RiftWave);
        }
}
}
