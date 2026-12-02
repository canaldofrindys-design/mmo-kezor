using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Server;
using Kezor.Core.Time;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>Arena do Crepúsculo (design/gdd/event-arena.md): entrada no horário, rodadas, pontos, crepúsculo e prêmio.</summary>
    public class ArenaTests
    {
        private static GameServer NewServer(FakeClock? clock = null) =>
            new GameServer(new SystemRandom(7), options: clock == null ? new ServerOptions { AllowGm = true, EventFirstDelay = 99999 }
                                                                       : new ServerOptions { AllowGm = true, Clock = clock });

        /// <summary>Cria <paramref name="n"/> heróis nível 150 (sessões 1..n), abre a entrada pelo GM e leva todos à Arena.</summary>
        private static Character[] Fighters(GameServer gs, int n)
        {
            var cs = new Character[n];
            for (int i = 0; i < n; i++)
            {
                gs.Handle(i + 1, $"CREATE Lutador{(char)('A' + i)} GUA");
                gs.Handle(i + 1, "GM LEVEL 150");
                cs[i] = gs.GetCharacter(i + 1)!;
            }
            StringAssert.StartsWith("OK", gs.Handle(1, "GM ARENA"));
            for (int i = 0; i < n; i++) StringAssert.StartsWith("OK", gs.Handle(i + 1, "WARP ARENA"));
            return cs;
        }

        /// <summary>Deixa o golpe de <paramref name="a"/> matar <paramref name="b"/> (vida baixa, encostado) e roda até cair.</summary>
        private static void Kill(GameServer gs, int sa, Character a, Character b)
        {
            for (int i = 0; i < 200 && gs.ArenaScore(b.Id)!.Alive; i++)
            {
                a.Hp = a.MaxHp; b.Hp = System.Math.Min(b.Hp, 5);
                a.X = b.X + 1; a.Z = b.Z;
                gs.Handle(sa, $"ATTACK {b.Id}");
                gs.Tick(0.1f);
            }
            Assert.IsFalse(gs.ArenaScore(b.Id)!.Alive, $"{b.Name} não caiu");
        }

        [Test]
        public void ArenaIsAnEventOnlyPitWithSafeStandsOutsideTheTwilight()
        {
            var m = MapDefinition.TwilightArena();
            Assert.IsTrue(m.EventOnly);
            Assert.AreEqual(100, m.MinLevel);
            Assert.AreEqual(0, m.WarpCost);
            Assert.IsTrue(m.InSafeZone(MapDefinition.StandsX, MapDefinition.StandsZ), "arquibancada segura");
            Assert.IsFalse(m.InSafeZone(MapDefinition.ArenaX, MapDefinition.ArenaZ), "o fosso não é seguro");
            Assert.Greater(MathK.Dist(MapDefinition.StandsX, MapDefinition.StandsZ, MapDefinition.ArenaX, MapDefinition.ArenaZ),
                           MapDefinition.ArenaStartRadius + MapDefinition.StandsRadius, "a arquibancada fica fora do crepúsculo: não dá para se esconder nela");
            for (int i = 0; i < 16; i++)
            {
                double a = i * System.Math.PI / 8;
                float x = MapDefinition.ArenaX + (float)System.Math.Cos(a) * GameServer.ArenaSpawnRadius, z = MapDefinition.ArenaZ + (float)System.Math.Sin(a) * GameServer.ArenaSpawnRadius;
                Assert.IsFalse(m.IsBlocked(x, z), $"anel de partida livre em {x},{z}");
            }
            Assert.IsFalse(m.IsBlocked(m.RespawnX, m.RespawnZ));
        }

        [Test]
        public void TwilightClosesFromTwentyToFourMetersInNinetySeconds()
        {
            Assert.AreEqual(20f, GameServer.ArenaRadiusAt(0), 0.001f);
            Assert.AreEqual(12f, GameServer.ArenaRadiusAt(45), 0.001f);
            Assert.AreEqual(4f, GameServer.ArenaRadiusAt(90), 0.001f);
            Assert.AreEqual(4f, GameServer.ArenaRadiusAt(115), 0.001f);
        }

        [Test]
        public void EntryOnlyWhileOpenAndClosesWhenTheFirstRoundStarts()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Atrasado GUA");
            gs.Handle(1, "GM LEVEL 150");
            StringAssert.StartsWith("ERR", gs.Handle(1, "WARP ARENA"), "fora do horário a Arena está fechada");
            gs.Disconnect(1);
            Fighters(gs, 2);
            StringAssert.StartsWith("OK", gs.Handle(1, "GM ARENA"));
            Assert.IsTrue(gs.ArenaActive);
            Assert.AreEqual(1, gs.ArenaRound);
            gs.Handle(3, "CREATE Tardio GUA"); gs.Handle(3, "GM LEVEL 150");
            StringAssert.Contains("você assiste", gs.Handle(3, "WARP ARENA"), "depois do início quem chega só assiste");
            Assert.IsNull(gs.ArenaScore(gs.GetCharacter(3)!.Id), "o espectador não vira lutador");
        }

        [Test]
        public void Spectator_CannotFightOrBeHit_AndIsSentBackToTheStands()
        {
            var gs = NewServer();
            var cs = Fighters(gs, 2);
            gs.Handle(1, "GM ARENA");   // começa a rodada 1
            gs.Handle(3, "CREATE Plateia GUA"); gs.Handle(3, "GM LEVEL 150");
            gs.Handle(3, "WARP ARENA");
            var watcher = gs.GetCharacter(3)!;
            var stands = MapDefinition.TwilightArena();

            Assert.IsTrue(gs.ArenaSpectator(watcher));
            watcher.X = cs[0].X + 1; watcher.Z = cs[0].Z;   // entra no fosso
            StringAssert.StartsWith("ERR", gs.Handle(3, $"ATTACK {cs[0].Id}"));
            StringAssert.StartsWith("ERR", gs.Handle(1, $"ATTACK {watcher.Id}"));
            for (int i = 0; i < 12; i++) gs.Tick(0.1f);

            Assert.IsTrue(stands.InSafeZone(watcher.X, watcher.Z), "o espectador volta para a arquibancada");
            Assert.AreEqual(watcher.MaxHp, watcher.Hp, "o crepúsculo não queima quem assiste");
        }

        [Test]
        public void FighterWhoLeaves_KeepsThePoints_ButComesBackOnlyAsSpectator()
        {
            var gs = NewServer();
            var cs = Fighters(gs, 3);
            gs.Handle(1, "GM ARENA");
            Kill(gs, 1, cs[0], cs[1]);   // A +2
            for (int i = 0; i < 60; i++) gs.Tick(0.1f);   // 5 s sem lutar para o /warp
            StringAssert.StartsWith("OK", gs.Handle(1, "WARP VALE"));
            for (int i = 0; i < 3; i++) gs.Tick(0.1f);
            Assert.IsTrue(gs.ArenaScore(cs[0].Id)!.Left);

            StringAssert.Contains("você assiste", gs.Handle(1, "WARP ARENA"));
            for (int i = 0; i < 300 && gs.ArenaRound < 2; i++) gs.Tick(0.1f);

            Assert.AreEqual(2, gs.ArenaRound);
            Assert.IsFalse(gs.ArenaScore(cs[0].Id)!.Alive, "não volta para a rodada 2");
            Assert.AreEqual(GameServer.ArenaKillPoints, gs.ArenaScore(cs[0].Id)!.Points, "os pontos ficam");
            Assert.IsTrue(gs.ArenaSpectator(cs[0]));
        }

        [Test]
        public void PartyMembersFightEachOtherAndKillsScoreWithoutPk()
        {
            var gs = NewServer();
            var cs = Fighters(gs, 3);
            gs.Handle(1, $"PARTY INVITE {cs[1].Name}"); gs.Handle(2, "PARTY ACCEPT");
            StringAssert.StartsWith("ERR", gs.Handle(1, $"ATTACK {cs[1].Id}"), "antes da rodada ninguém luta");
            gs.Handle(1, "GM ARENA");
            Assert.IsTrue(gs.ArenaInRound);
            Assert.IsTrue(cs.All(c => MathK.Dist(c.X, c.Z, MapDefinition.ArenaX, MapDefinition.ArenaZ) < GameServer.ArenaSpawnRadius + 0.5f), "todos no anel do fosso");
            Kill(gs, 1, cs[0], cs[1]);   // mesmo grupo: na Arena vale
            Assert.AreEqual(GameServer.ArenaKillPoints, gs.ArenaScore(cs[0].Id)!.Points);
            Assert.AreEqual(1, gs.ArenaScore(cs[1].Id)!.Deaths);
            Assert.AreEqual(0, cs[0].PkLevel, "abate na Arena não é PK");
            Assert.AreEqual(MapDefinition.ArenaId, cs[1].MapId, "quem cai desperta na arquibancada, não no Vale");
            Assert.IsTrue(MapDefinition.TwilightArena().InSafeZone(cs[1].X, cs[1].Z));
            Assert.AreEqual(cs[1].MaxHp, cs[1].Hp);
            cs[1].X = cs[2].X + 1; cs[1].Z = cs[2].Z;
            StringAssert.StartsWith("ERR", gs.Handle(2, $"ATTACK {cs[2].Id}"), "eliminado não luta até a próxima rodada");
        }

        [Test]
        public void LastStandingScoresAndTheNextRoundStartsAfterThePause()
        {
            var gs = NewServer();
            var cs = Fighters(gs, 2);
            gs.Handle(1, "GM ARENA");
            Kill(gs, 1, cs[0], cs[1]);
            gs.Tick(0.1f);
            Assert.AreEqual(GameServer.ArenaKillPoints + GameServer.ArenaLastStandingPoints, gs.ArenaScore(cs[0].Id)!.Points);
            Assert.IsFalse(gs.ArenaInRound, "pausa entre rodadas");
            Assert.IsTrue(cs.All(c => MapDefinition.TwilightArena().InSafeZone(c.X, c.Z)), "todos voltam à arquibancada");
            for (int i = 0; i < 105; i++) gs.Tick(0.1f);
            Assert.IsTrue(gs.ArenaInRound);
            Assert.AreEqual(2, gs.ArenaRound);
            Assert.AreEqual(2, gs.ArenaAlive, "na rodada nova todos voltam de pé");
        }

        [Test]
        public void TwilightBurnsWhoeverStaysOutsideEvenInTheStands()
        {
            var gs = NewServer();
            var cs = Fighters(gs, 3);
            gs.Handle(1, "GM ARENA");
            int hp0 = cs[2].MaxHp;
            for (int i = 0; i < 12; i++)
            {
                cs[0].X = MapDefinition.ArenaX; cs[0].Z = MapDefinition.ArenaZ + 2; cs[1].X = MapDefinition.ArenaX; cs[1].Z = MapDefinition.ArenaZ - 2;
                cs[0].Hp = cs[0].MaxHp; cs[1].Hp = cs[1].MaxHp;
                cs[2].X = MapDefinition.StandsX; cs[2].Z = MapDefinition.StandsZ;   // escondido na arquibancada
                gs.Tick(0.1f);
            }
            Assert.Less(cs[2].Hp, hp0, "fora do círculo perde vida");
            Assert.AreEqual(hp0 - hp0 * GameServer.ArenaTwilightPercent / 100, cs[2].Hp, "8% por segundo");
            for (int i = 0; i < 200 && gs.ArenaScore(cs[2].Id)!.Alive; i++)
            {
                cs[0].X = MapDefinition.ArenaX; cs[0].Z = MapDefinition.ArenaZ + 2; cs[1].X = MapDefinition.ArenaX; cs[1].Z = MapDefinition.ArenaZ - 2;
                cs[0].Hp = cs[0].MaxHp; cs[1].Hp = cs[1].MaxHp;
                cs[2].X = MapDefinition.StandsX; cs[2].Z = MapDefinition.StandsZ;
                gs.Tick(0.1f);
            }
            Assert.IsFalse(gs.ArenaScore(cs[2].Id)!.Alive, "o crepúsculo elimina");
            Assert.AreEqual(0, gs.ArenaScore(cs[0].Id)!.Points + gs.ArenaScore(cs[1].Id)!.Points, "queda pelo crepúsculo não dá ponto a ninguém");
        }

        [Test]
        public void ThreeRoundsWithFourFightersPayThePodium()
        {
            var gs = NewServer();
            var cs = Fighters(gs, 4);
            long gold0 = cs[0].Gold;
            gs.Handle(1, "GM ARENA");
            for (int round = 1; round <= GameServer.ArenaRounds; round++)
            {
                Assert.AreEqual(round, gs.ArenaRound);
                Kill(gs, 1, cs[0], cs[1]); Kill(gs, 1, cs[0], cs[2]); Kill(gs, 1, cs[0], cs[3]);
                gs.Tick(0.1f);
                for (int i = 0; i < 110 && round < GameServer.ArenaRounds && !gs.ArenaInRound; i++) gs.Tick(0.1f);
            }
            Assert.IsFalse(gs.ArenaActive, "acabou depois da 3ª rodada");
            Assert.AreEqual(3 * (3 * GameServer.ArenaKillPoints + GameServer.ArenaLastStandingPoints), gs.ArenaScore(cs[0].Id)!.Points);
            Assert.AreEqual(GameServer.ArenaPrize(1).gold, cs[0].Gold - gold0);
            Assert.GreaterOrEqual(cs[0].Runes(), 3);
            for (int i = 0; i < 210; i++) gs.Tick(0.1f);
            Assert.IsTrue(cs.All(c => c.MapId == MapDefinition.ValeId), "20 s depois do fim todos voltam ao Vale");

            // ranking semanal: os pontos da Arena com prêmio vão para o ranking
            int week = gs.ArenaWeekNow;
            Assert.AreEqual(3 * (3 * GameServer.ArenaKillPoints + GameServer.ArenaLastStandingPoints), gs.Ranking.Get(cs[0].Name)!.ArenaPointsIn(week));
            gs.DrainOutbox(1);
            Assert.AreEqual("OK você está em 1º na Arena desta semana (27 pontos)", gs.Handle(1, "RANKING ARENA"));
            StringAssert.StartsWith($"@RANK ARENA|1;{cs[0].Name};", gs.DrainOutbox(1)!.Last(l => l.StartsWith("@RANK")));
        }

        [Test]
        public void FewerThanFourFightersPlayForGloryOnly()
        {
            var gs = NewServer();
            var cs = Fighters(gs, 2);
            long gold0 = cs[0].Gold;
            gs.Handle(1, "GM ARENA");
            for (int round = 1; round <= GameServer.ArenaRounds; round++)
            {
                Kill(gs, 1, cs[0], cs[1]);
                gs.Tick(0.1f);
                for (int i = 0; i < 110 && round < GameServer.ArenaRounds && !gs.ArenaInRound; i++) gs.Tick(0.1f);
            }
            Assert.IsFalse(gs.ArenaActive);
            Assert.AreEqual(gold0, cs[0].Gold, "dois heróis (ou um herói e um alt) não tiram ouro da Arena");
            Assert.AreEqual(0, gs.Ranking.Get(cs[0].Name)?.ArenaPointsIn(gs.ArenaWeekNow) ?? 0, "nem pontos no ranking semanal");
        }

        [Test]
        public void ArenaWeek_StartsOnMondayMidnightInBrasilia()
        {
            int sunday = Ranking.ArenaWeekOf(new System.DateTime(2026, 12, 6, 23, 59, 0));
            int monday = Ranking.ArenaWeekOf(new System.DateTime(2026, 12, 7, 0, 0, 0));
            int saturday = Ranking.ArenaWeekOf(new System.DateTime(2026, 12, 12, 21, 15, 0));

            Assert.AreEqual(sunday + 1, monday);
            Assert.AreEqual(monday, saturday);
            Assert.AreEqual(0, Ranking.ArenaWeekOf(new System.DateTime(2024, 1, 1)));
        }

        [Test]
        public void ArenaPoints_AddUpInTheWeek_ResetOnTheNext_AndSurviveTheSave()
        {
            var r = new Ranking();
            r.Update("Ana", CharacterClass.Warden, 200, 0, 0);
            r.AddArena("Ana", CharacterClass.Warden, 150, 9);
            r.AddArena("Ana", CharacterClass.Warden, 150, 4);
            r.AddArena("Bia", CharacterClass.Ranger, 150, 20);
            Assert.AreEqual(13, r.Get("Ana")!.ArenaPointsIn(150));
            CollectionAssert.AreEqual(new[] { "Bia", "Ana" }, r.ArenaTop(150).Select(e => e.Name).ToArray());

            var back = Ranking.FromJson(Ranking.ToJson(r.Get("Ana")!));
            Assert.AreEqual(13, back.ArenaPointsIn(150));
            Assert.AreEqual(200, back.Level);

            r.AddArena("Ana", CharacterClass.Warden, 151, 2);
            Assert.AreEqual(2, r.Get("Ana")!.ArenaPointsIn(151), "semana nova começa do zero");
            Assert.AreEqual(0, r.Get("Ana")!.ArenaPointsIn(150));
            Assert.AreEqual(0, r.ArenaTop(151).Count(e => e.Name == "Bia"), "Bia não lutou nesta semana");
        }

        [Test]
        public void ArenaChampion_IsLastWeeksFirst_KeepsTheTitleAllWeek_AndSurvivesTheSave()
        {
            // Arrange: semana 150, Bia em 1º; na 151 Bia luta de novo (zera os pontos dela) antes de alguém perguntar
            var r = new Ranking();
            r.AddArena("Ana", CharacterClass.Warden, 150, 9);
            r.AddArena("Bia", CharacterClass.Ranger, 150, 20);
            r.AddArena("Bia", CharacterClass.Ranger, 151, 1);
            r.AddArena("Ana", CharacterClass.Warden, 151, 50);

            // Act + Assert: o campeão da 151 é quem venceu a 150, mesmo com a Ana à frente nesta semana
            Assert.AreEqual("Bia", r.ArenaChampion(151));
            var back = new Ranking();
            back.Load(r.Entries.Select(e => Ranking.FromJson(Ranking.ToJson(e))).ToList());
            Assert.AreEqual("Bia", back.ArenaChampion(151), "o título volta depois de reiniciar");
            Assert.AreEqual("Ana", back.ArenaChampion(152), "na semana seguinte, o 1º da 151");
            Assert.IsNull(back.ArenaChampion(160), "semana anterior sem Arena: sem campeão");
        }

        [Test]
        public void ArenaChampion_WithoutRealm_IsAnnouncedAndSentToWhoLogsIn()
        {
            // Arrange: Bia venceu a semana passada no ranking deste canal
            var gs = NewServer();
            gs.Handle(1, "CREATE Ana GUA");
            gs.Ranking.AddArena("Bia", CharacterClass.Ranger, gs.ArenaWeekNow - 1, 12);
            gs.DrainOutbox(1);

            // Act
            for (int i = 0; i < 12; i++) gs.Tick(0.1f);
            gs.Handle(2, "CREATE Bia ARC");

            // Assert
            Assert.AreEqual("Bia", gs.ArenaChampion);
            Assert.Contains("@EV CHAMP;Bia", gs.DrainOutbox(1)!, "quem está no jogo recebe o título");
            Assert.Contains("@EV CHAMP;Bia", gs.DrainOutbox(2)!, "quem entra recebe junto com o @WELCOME");
            var view = new Kezor.Core.Net.ClientState();
            view.Process("@EV CHAMP;Bia");
            Assert.AreEqual("Bia", view.ArenaChampion);
        }

        [Test]
        public void ASingleFighterCancelsTheArena()
        {
            var gs = NewServer();
            var cs = Fighters(gs, 1);
            StringAssert.StartsWith("ERR", gs.Handle(1, "GM ARENA"));
            Assert.IsFalse(gs.ArenaActive);
            for (int i = 0; i < 110; i++) gs.Tick(0.1f);
            Assert.AreEqual(MapDefinition.ValeId, cs[0].MapId, "cancelada, volta ao Vale");
        }

        [Test]
        public void ScheduleOpensEntryOneMinuteBeforeOddHoursQuarterPast()
        {
            var clock = new FakeClock(new System.DateTimeOffset(2026, 12, 1, 5, 13, 50, System.TimeSpan.Zero));   // 02:13:50 em Brasília (hora par)
            var gs = NewServer(clock);
            gs.Handle(1, "CREATE Agendado GUA"); gs.Handle(1, "GM LEVEL 150");
            for (int i = 0; i < 900; i++) { clock.Advance(System.TimeSpan.FromSeconds(0.1)); gs.Tick(0.1f); }
            Assert.IsFalse(gs.ArenaOpenForEntry || gs.ArenaActive, "hora par: sem Arena");
            clock.Set(new System.DateTimeOffset(2026, 12, 1, 6, 13, 50, System.TimeSpan.Zero));   // 03:13:50 em Brasília
            for (int i = 0; i < 150; i++) { clock.Advance(System.TimeSpan.FromSeconds(0.1)); gs.Tick(0.1f); }
            Assert.IsTrue(gs.ArenaOpenForEntry, "03:14 em Brasília: entrada aberta");
            StringAssert.StartsWith("OK", gs.Handle(1, "WARP ARENA"));
            gs.Handle(2, "CREATE Rival GUA"); gs.Handle(2, "GM LEVEL 150");
            StringAssert.StartsWith("OK", gs.Handle(2, "WARP ARENA"));
            for (int i = 0; i < 600; i++) { clock.Advance(System.TimeSpan.FromSeconds(0.1)); gs.Tick(0.1f); }
            Assert.IsTrue(gs.ArenaInRound, "03:15: a 1ª rodada começa");
        }

        [Test]
        public void ClientReadsTheArenaState()
        {
            var view = new Kezor.Core.Net.ClientState();
            view.Process("@EV ARENA;2;3;5;8;12.5;64;7;1");
            Assert.AreEqual(2, view.ArenaRound); Assert.AreEqual(3, view.ArenaRounds);
            Assert.AreEqual(5, view.ArenaAlive); Assert.AreEqual(8, view.ArenaFighters);
            Assert.AreEqual(12.5f, view.ArenaRadius, 0.001f); Assert.AreEqual(64, view.ArenaSecondsLeft);
            Assert.AreEqual(7, view.ArenaPoints); Assert.IsTrue(view.ArenaActive);
            Assert.IsFalse(view.ArenaSpectator, "servidor antigo, sem o campo 9: lutador");
            view.Process("@EV ARENA;2;3;5;8;12.5;64;0;1;1");
            Assert.IsTrue(view.ArenaSpectator);
        }

        [Test]
        public void LoginInsideTheArenaOutsideTheEventLandsInTheVale()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Fantasma GUA");
            gs.GetCharacter(1)!.MapId = MapDefinition.ArenaId;
            gs.Disconnect(1);
            StringAssert.StartsWith("OK", gs.Handle(2, "LOGIN Fantasma"));
            Assert.AreEqual(MapDefinition.ValeId, gs.GetCharacter(2)!.MapId);
        }
    }
}
