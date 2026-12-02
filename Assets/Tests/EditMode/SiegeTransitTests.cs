// Story: production/epics/cerco-ao-castelo/story-007-instancia-e-transito.md (ADR-0015 Decisões 3–11; maps-and-events.md §3.4)
// O portal do Vale leva à batalha (World 0) quem está na lista; a conexão continua no canal e as linhas passam pelo roteador.
// Quem cai na batalha é gravado na Fonte de Brasas e pode voltar até 21:10; às 21:10 todos voltam ao canal de origem.
#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Kezor.Core;
using Kezor.Core.Server;
using Kezor.Core.Server.Realm;
using Kezor.Core.Time;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class SiegeTransitTests
    {
        private const string Pass = "segredo123";
        private const string Week = "2026-W50";

        /// <summary>Hora de Brasília (UTC−3) em dezembro de 2026: 12 = sábado.</summary>
        private static DateTimeOffset Brt(int day, int hour, int minute, int second = 0) =>
            new DateTimeOffset(2026, 12, day, hour, minute, second, TimeSpan.FromHours(-3)).ToUniversalTime();

        private static readonly DateTime T0 = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);

        private static void NewGuild(InMemoryGuildRepository repo, string name, string leader, int members, bool registered = false)
        {
            var g = new Guild { Name = name, Created = T0 };
            g.AddMember(leader, GuildRank.Leader, T0);
            for (int i = 1; i < members; i++) g.AddMember($"{name}{i}", GuildRank.Member, T0);
            if (registered) g.SiegeWeek = Week;
            repo.SaveGuild(g);
        }

        /// <summary>
        /// Ursos (Cid) é a dona; Lobos (Ana) é a atacante inscrita; Raposas (Eli) está fora do cerco. Canais 1 e 2 e o World 0 da
        /// batalha no mesmo Realm. O relógio começa no sábado 20:58.
        /// </summary>
        private sealed class Setup
        {
            public readonly FakeClock Clock = new FakeClock(Brt(12, 20, 58));
            public readonly InMemoryGuildRepository Guilds = new InMemoryGuildRepository();
            public readonly InMemoryCharacterRepository Chars = new InMemoryCharacterRepository();
            public readonly InMemoryAccountRepository Accounts = new InMemoryAccountRepository();
            public readonly InMemoryRealmStateRepository State = new InMemoryRealmStateRepository();
            public GameServer W1 = null!, W2 = null!, W0 = null!;
            public Realm Realm = null!;
            private readonly Dictionary<(GameServer, int), List<string>> _seen = new Dictionary<(GameServer, int), List<string>>();

            /// <summary>Vagas do Canal 1 (os outros ficam com 500).</summary>
            private readonly int _maxW1;

            public Setup(int maxW1 = 500)
            {
                _maxW1 = maxW1;
                NewGuild(Guilds, "Ursos", "Cid", 5);
                NewGuild(Guilds, "Lobos", "Ana", 20, registered: true);
                NewGuild(Guilds, "Raposas", "Eli", 3);
                State.SaveRealmState(CastleState.Key, MiniJson.Write(new CastleState { Owner = "Ursos" }.ToJson(), pretty: false));
                Boot();
            }

            /// <summary>Liga (ou religa, como num reinício) os três Worlds e o Realm sobre os mesmos repositórios.</summary>
            public void Boot()
            {
                _seen.Clear();
                var repo = new StateChars(Chars, State);
                var o1 = Opt(1); o1.MaxPlayers = _maxW1;
                W1 = new GameServer(new SystemRandom(1), repo, o1, Accounts, Guilds);
                W2 = new GameServer(new SystemRandom(2), repo, Opt(2), Accounts, Guilds);
                var o0 = Opt(GameServer.SiegeWorldId);
                o0.World = new WorldOptions { MapIds = new[] { MapDefinition.FortressBattleId }, Events = false };
                W0 = new GameServer(new SystemRandom(3), repo, o0, Accounts, Guilds);
                Realm = new RealmBuilder().WithClock(Clock).AddWorld(W1).AddWorld(W2).AddWorld(W0).Build();
                W1.AttachRealm(Realm); W2.AttachRealm(Realm); W0.AttachRealm(Realm);
                Round();
            }

            private ServerOptions Opt(int channel) => new ServerOptions
                { RequireAccounts = true, AllowGm = true, PasswordIterations = 1000, EventFirstDelay = 99999, AutosaveSeconds = 0, Channel = channel, Clock = Clock };

            public void At(DateTimeOffset when) { Clock.Set(when); Round(); Round(); Round(); }

            public List<string> Lines(GameServer w, int session) => _seen.TryGetValue((w, session), out var l) ? l : _seen[(w, session)] = new List<string>();

            /// <summary>Um passo de 0,1 s: Realm, depois os três Worlds; a saída das conexões (só nos canais) fica guardada.</summary>
            public void Round()
            {
                Realm.Pump(); Realm.AdvanceGuildTime(0.1);
                W1.Tick(0.1f); W2.Tick(0.1f); W0.Tick(0.1f);
                foreach (var w in new[] { W1, W2 })
                    foreach (var id in w.SessionIds.ToList()) { var o = w.DrainOutbox(id); if (o != null) Lines(w, id).AddRange(o); }
            }

            public void Rounds(int n) { for (int i = 0; i < n; i++) Round(); }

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

            /// <summary>Conta nova com um herói, no jogo pelo canal <paramref name="w"/>.</summary>
            public void Enter(GameServer w, int session, string hero)
            {
                StringAssert.StartsWith("OK", Ask(w, session, $"REGISTER {hero.ToLowerInvariant()} {Pass}"));
                StringAssert.StartsWith("OK criado", Ask(w, session, $"CREATE {hero} GUA"));
                StringAssert.StartsWith("OK", Ask(w, session, $"PLAY {hero}"));
                Rounds(3);
            }

            /// <summary>Conta que já existe entra de novo (outra conexão).</summary>
            public string Relogin(GameServer w, int session, string hero)
            {
                StringAssert.StartsWith("OK", Ask(w, session, $"AUTH {hero.ToLowerInvariant()} {Pass}"));
                var r = Ask(w, session, $"PLAY {hero}");
                Rounds(5);
                return r;
            }

            /// <summary>Põe o herói no portal do Vale para a Fortaleza e anda até ele valer (2 s de espera depois de entrar).</summary>
            public void StepOnPortal(GameServer w, int session)
            {
                var c = w.GetCharacter(session)!;
                c.MapId = MapDefinition.ValeId; c.X = FortressLayout.ValePortalX; c.Z = FortressLayout.ValePortalZ;
                Rounds(30);
            }

            public Kezor.Core.Characters.Character? InBattle(string hero) =>
                W0.SessionIds.Select(id => W0.GetCharacter(id)).FirstOrDefault(c => c != null && c.Name == hero);
        }

        private sealed class StateChars : ICharacterRepository, IRealmStateRepository
        {
            private readonly InMemoryCharacterRepository _chars;
            private readonly InMemoryRealmStateRepository _state;
            public StateChars(InMemoryCharacterRepository chars, InMemoryRealmStateRepository state) { _chars = chars; _state = state; }
            public Kezor.Core.Characters.Character? Load(string name) => _chars.Load(name);
            public void Save(Kezor.Core.Characters.Character c) => _chars.Save(c);
            public void Delete(string name) => _chars.Delete(name);
            public string? LoadRealmState(string key) => _state.LoadRealmState(key);
            public void SaveRealmState(string key, string json) => _state.SaveRealmState(key, json);
        }

        /// <summary>Ana (Lobos, na lista) no Canal 1, Cid (Ursos) no Canal 2 e Eli (fora do cerco) no Canal 1; a batalha começa.</summary>
        private static Setup Battle(int maxW1 = 500)
        {
            var t = new Setup(maxW1);
            t.Enter(t.W1, 1, "Ana");
            t.Enter(t.W2, 1, "Cid");
            t.Enter(t.W1, 2, "Eli");
            t.At(Brt(12, 21, 0));
            Assert.AreEqual("Running", t.Realm.BattleState, "a batalha começou às 21:00");
            Assert.IsNotNull(t.W0.SiegeBattle?.Setup, "o World 0 recebeu os lados");
            return t;
        }

        [Test]
        public void PortalDuringBattle_HeroOnTheList_EntersTheBattleWorld_AndLinesAreRouted()
        {
            // Arrange
            var t = Battle();

            // Act: Ana pisa no portal do Vale
            t.StepOnPortal(t.W1, 1);

            // Assert: saiu do canal, está no World 0 no mapa 105 do lado dos Lobos, e a conexão no Canal 1 recebe o @WELCOME dele
            Assert.IsNull(t.W1.GetCharacter(1), "o canal de origem não tem mais o herói");
            Assert.IsTrue(t.W1.IsRouted(1));
            var ana = t.InBattle("Ana");
            Assert.IsNotNull(ana, "Ana está na batalha");
            Assert.AreEqual(MapDefinition.FortressBattleId, ana!.MapId);
            Assert.AreEqual(1, t.Realm.HeroesInBattle);
            Assert.IsTrue(t.Lines(t.W1, 1).Any(l => l.StartsWith($"@WELCOME {ana.Id} {MapDefinition.FortressBattleId}")), "o @WELCOME da batalha chegou à conexão");
            Assert.IsTrue(t.Lines(t.W1, 1).Any(l => l.StartsWith("@SIEGE SIDES")));

            // e um comando dela vai para a batalha e a resposta volta pelo canal
            Assert.AreSame(GameServer.Deferred, t.W1.Handle(1, "PING"));
            t.Rounds(2);
            Assert.Contains("OK pong", t.Lines(t.W1, 1));
        }

        [Test]
        public void HeroInTheBattle_CannotDropTradeOrSell_BecauseGuestsAreOnlySavedWhenTheyLeave()
        {
            // Arrange: Ana na batalha com uma espada (convidado do World 0: só grava ao sair, na Fonte de Brasas)
            var t = Battle();
            t.StepOnPortal(t.W1, 1);
            var ana = t.InBattle("Ana")!;
            int gid = t.W0.SessionIds.First(id => ReferenceEquals(t.W0.GetCharacter(id), ana));
            ana.Inventory.TryAdd(new Kezor.Core.Items.Item(Kezor.Core.Items.ItemDatabase.StormBlade), out var sword);

            // Act
            var drop = t.W0.Handle(gid, $"DROP {sword}");
            var trade = t.W0.Handle(gid, "TRADE Cid");
            var shop = t.W0.Handle(gid, $"SHOP ADD {sword} 100");

            // Assert: nada sai da mochila para outro herói (quem pegasse e saísse antes gravaria a espada, e uma queda do World 0
            // devolveria a Ana com ela também)
            StringAssert.StartsWith("ERR", drop);
            StringAssert.StartsWith("ERR", trade);
            StringAssert.StartsWith("ERR", shop);
            Assert.IsTrue(t.W0.GroundItems.Count == 0 || t.W0.GroundItems.Values.All(g => g.Item.Def != Kezor.Core.Items.ItemDatabase.StormBlade));
            Assert.AreEqual(Kezor.Core.Items.ItemDatabase.StormBlade, ana.Inventory.Get(sword)!.Def);
        }

        [Test]
        public void PortalDuringBattle_HeroOffTheList_IsSentBackToTheVale()
        {
            // Arrange
            var t = Battle();

            // Act: Eli (Raposas, fora do cerco) pisa no portal
            t.StepOnPortal(t.W1, 2);

            // Assert: voltou ao Canal 1, na chegada do portal no Vale, com o motivo
            var eli = t.W1.GetCharacter(2);
            Assert.IsNotNull(eli, "Eli continua no canal");
            Assert.AreEqual(MapDefinition.ValeId, eli!.MapId);
            Assert.IsFalse(t.W1.IsRouted(2));
            Assert.IsNull(t.InBattle("Eli"));
            Assert.IsTrue(t.Lines(t.W1, 2).Any(l => l.Contains("Você não está na lista do cerco.")));
        }

        [Test]
        public void DisconnectInBattle_SavesAtTheEmberFont_AndLoginBefore2110_ReturnsToTheBattle()
        {
            // Arrange: Ana está na batalha
            var t = Battle();
            t.StepOnPortal(t.W1, 1);
            Assert.IsNotNull(t.InBattle("Ana"));

            // Act: a conexão cai
            t.W1.Disconnect(1);
            t.Rounds(3);

            // Assert: saiu da batalha e foi gravada na Fonte de Brasas do Vale
            Assert.IsNull(t.InBattle("Ana"));
            var saved = t.Chars.Load("Ana")!;
            Assert.AreEqual(MapDefinition.ValeId, saved.MapId);
            var vale = MapDefinition.CreateAll()[MapDefinition.ValeId];
            Assert.AreEqual(vale.RespawnX, saved.X, 0.01f);
            Assert.AreEqual(vale.RespawnZ, saved.Z, 0.01f);
            Assert.IsFalse(t.Realm.InSiegeTransit("ana"));

            // Act: entra de novo pelo Canal 2 antes de 21:10
            t.Relogin(t.W2, 7, "Ana");

            // Assert: voltou para a batalha
            Assert.IsNull(t.W2.GetCharacter(7));
            Assert.IsNotNull(t.InBattle("Ana"), "quem caiu volta para a batalha");
            Assert.IsTrue(t.W2.IsRouted(7));
        }

        [Test]
        public void LoginDuringBattle_HeroThatNeverEntered_PlaysOnTheChannel()
        {
            // Arrange
            var t = Battle();
            t.W1.Disconnect(2);   // Eli sai e volta durante a batalha
            t.Rounds(3);

            // Act
            t.Relogin(t.W2, 9, "Eli");

            // Assert: entrou no canal normalmente
            Assert.IsNotNull(t.W2.GetCharacter(9));
            Assert.IsFalse(t.W2.IsRouted(9));
            Assert.IsNull(t.InBattle("Eli"));
        }

        [Test]
        public void LoginOfAnAccountInBattle_IsRefused()
        {
            // Arrange: Ana na batalha
            var t = Battle();
            t.StepOnPortal(t.W1, 1);

            // Act: outra conexão tenta entrar na conta
            var r = t.Ask(t.W2, 5, $"AUTH ana {Pass}");

            // Assert
            StringAssert.StartsWith("ERR", r);
            Assert.IsNotNull(t.InBattle("Ana"), "a batalha não perdeu o herói");
        }

        [Test]
        public void At2110_EveryoneReturnsToTheOriginChannel_WinnersInTheCommonFortress()
        {
            // Arrange: Ana (Lobos) e Cid (Ursos, dona) na batalha; ninguém sela
            var t = Battle();
            t.StepOnPortal(t.W1, 1);
            t.StepOnPortal(t.W2, 1);
            Assert.AreEqual(2, t.Realm.HeroesInBattle);

            // Act: 21:10
            t.At(Brt(12, 21, 10));
            t.Rounds(5);

            // Assert: a dona continua; Cid volta na Fortaleza comum pelo Canal 2, Ana na Fonte de Brasas pelo Canal 1
            Assert.AreEqual("Done", t.Realm.BattleState);
            Assert.AreEqual(0, t.Realm.HeroesInBattle);
            var ana = t.W1.GetCharacter(1);
            var cid = t.W2.GetCharacter(1);
            Assert.IsNotNull(ana, "Ana voltou ao Canal 1");
            Assert.IsNotNull(cid, "Cid voltou ao Canal 2");
            Assert.AreEqual(MapDefinition.ValeId, ana!.MapId);
            Assert.AreEqual(MapDefinition.FortressId, cid!.MapId);
            Assert.IsFalse(t.W1.IsRouted(1));
            Assert.IsFalse(t.W2.IsRouted(1));
            Assert.IsNull(t.InBattle("Ana"));
            Assert.IsFalse(t.Realm.InSiegeTransit("ana"));
        }

        [Test]
        public void At2100_TheCommonFortressIsEvacuatedToTheEmberFont()
        {
            // Arrange: Cid está na Fortaleza comum (mapa 5) às 20:59
            var t = new Setup();
            t.Enter(t.W2, 1, "Cid");
            var cid = t.W2.GetCharacter(1)!;
            cid.MapId = MapDefinition.FortressId; cid.X = FortressLayout.ArrivalX; cid.Z = FortressLayout.ArrivalZ;
            t.At(Brt(12, 20, 59));
            Assert.AreEqual(MapDefinition.FortressId, t.W2.GetCharacter(1)!.MapId);

            // Act
            t.At(Brt(12, 21, 0));

            // Assert
            Assert.AreEqual(MapDefinition.ValeId, t.W2.GetCharacter(1)!.MapId);
        }

        [Test]
        public void RestartDuringBattle_CancelsTheBattle_AndTheOwnerStays()
        {
            // Arrange: a batalha começou
            var t = Battle();

            // Act: o servidor cai e liga de novo às 21:05
            t.Clock.Set(Brt(12, 21, 5));
            t.Boot();

            // Assert
            Assert.AreEqual("Cancelled", t.Realm.BattleState);
            Assert.AreEqual("Ursos", t.Realm.Castle.Owner);
        }
    
        // ------------------------------------------------ vaga guardada no canal de origem (castle-siege.md, critério de aceite)

        /// <summary>Conta nova no canal: registra, cria e tenta jogar; devolve a resposta do PLAY.</summary>
        private static string NewHeroPlays(Setup t, GameServer w, int session, string hero)
        {
            StringAssert.StartsWith("OK", t.Ask(w, session, $"REGISTER {hero.ToLowerInvariant()} {Pass}"));
            StringAssert.StartsWith("OK criado", t.Ask(w, session, $"CREATE {hero} GUA"));
            var r = t.Ask(w, session, $"PLAY {hero}");
            t.Rounds(3);
            return r;
        }

        [Test]
        public void HeroInTheBattle_KeepsHisSlotOnTheOriginChannel_AndANewLoginGoesToTheChannelWithMostRoom()
        {
            // Arrange: Canal 1 com 2 vagas (Ana e Eli); Ana vai para a batalha
            var t = Battle(maxW1: 2);
            t.StepOnPortal(t.W1, 1);
            Assert.IsNotNull(t.InBattle("Ana"));
            t.Rounds(12);   // os canais contam a ocupação no quadro do Realm

            // Act: uma conta nova tenta jogar no Canal 1
            var r = NewHeroPlays(t, t.W1, 3, "Bia");

            // Assert: a vaga de Ana continua dela; Bia é mandada ao Canal 2
            Assert.AreEqual("ERR canal lotado: o Canal 2 tem mais vagas", r);
            Assert.IsNull(t.W1.GetCharacter(3));
            Assert.AreEqual(2, t.W1.OccupiedSlots);
            StringAssert.Contains(";1;2;2;", t.W1.Handle(8, "STATUS"), "a lista de servidores mostra o canal cheio");
        }

        [Test]
        public void DroppedFromTheBattle_SlotIsHeldUntil2115_AndHeComesBackToHisChannel()
        {
            // Arrange: Ana cai da batalha às 21:05
            var t = Battle(maxW1: 2);
            t.StepOnPortal(t.W1, 1);
            t.At(Brt(12, 21, 5));
            t.W1.Disconnect(1);
            t.Rounds(3);
            Assert.IsTrue(t.W1.HasHeldSlot("ana"), "vaga guardada no canal de origem");

            // Act: 21:12, a batalha acabou; uma conta nova tenta a vaga e Ana volta
            t.At(Brt(12, 21, 12));
            t.Rounds(12);
            var bia = NewHeroPlays(t, t.W1, 3, "Bia");
            var ana = t.Relogin(t.W1, 7, "Ana");

            // Assert
            StringAssert.StartsWith("ERR canal lotado", bia, "a vaga é de Ana até 21:15");
            StringAssert.StartsWith("OK", ana);
            Assert.IsNotNull(t.W1.GetCharacter(7), "Ana voltou ao Canal 1");
            Assert.IsFalse(t.W1.HasHeldSlot("ana"));
        }

        [Test]
        public void DroppedFromTheBattle_ComingBackAfter2115_WithTheChannelFull_GoesToTheChannelWithMostRoom()
        {
            // Arrange: Ana cai da batalha; às 21:16 a vaga já não está guardada e Bia a ocupa
            var t = Battle(maxW1: 2);
            t.StepOnPortal(t.W1, 1);
            t.W1.Disconnect(1);
            t.Rounds(3);
            t.At(Brt(12, 21, 16));
            t.Rounds(12);
            Assert.IsFalse(t.W1.HasHeldSlot("ana"), "a vaga guardada acaba às 21:15");
            StringAssert.StartsWith("OK", NewHeroPlays(t, t.W1, 3, "Bia"));
            t.Rounds(12);

            // Act: Ana tenta voltar ao Canal 1
            var r = t.Relogin(t.W1, 7, "Ana");

            // Assert
            Assert.AreEqual("ERR canal lotado: o Canal 2 tem mais vagas", r);
            Assert.IsNull(t.W1.GetCharacter(7));
        }
}
}
