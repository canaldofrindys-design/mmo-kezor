// Story: production/epics/cerco-ao-castelo/story-005-mapa-e-estruturas.md (castle-siege.md §3.3; ADR-0015 Decisão 1, TR-siege-003)
// Mapa 5 (Fortaleza comum) e 105 (batalha, arte do 5), estruturas sem esquiva com a vida das melhorias, portões que fecham o vão
// até cair, estátua que se cura sem atacante a 15 m e não volta depois de destruída, e o portal do Vale só para a dona.
#nullable enable
using System.Collections.Generic;
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Combat;
using Kezor.Core.Server;
using Kezor.Core.Server.Realm;
using Kezor.Core.Time;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class SiegeStructureTests
    {
        private static GameServer Battle() => new GameServer(new SystemRandom(5), options: new ServerOptions
        {
            AllowGm = true, AutosaveSeconds = 0, EventFirstDelay = 99999,
            // regras padrão: aqui só importam as estruturas; os lados da batalha estão em SiegeBattleTests
            World = new WorldOptions { MapIds = new[] { MapDefinition.FortressBattleId }, Events = false, Rules = ctx => new DefaultPvpRules(ctx) },
        });

        private static SiegeField Field(StructureLevels levels)
        {
            int id = 1000;
            var f = new SiegeField();
            f.Build(levels, (def, x, z) => new Monster(id++, def, x, z) { MapId = MapDefinition.FortressBattleId });
            return f;
        }

        [Test]
        public void FortressMaps_CommonAndBattle_ShareTheLayout()
        {
            // Arrange
            var maps = MapDefinition.CreateAll();
            var common = maps[MapDefinition.FortressId];
            var battle = maps[MapDefinition.FortressBattleId];
            var vale = maps[MapDefinition.ValeId];

            // Assert: o 105 usa a arte do 5 e não tem portal; o 5 volta ao Vale; o Vale tem o portal da Fortaleza num lugar livre
            Assert.AreEqual(MapDefinition.FortressId, battle.ArtId);
            Assert.AreEqual(MapDefinition.FortressId, common.ArtId);
            Assert.IsEmpty(battle.Portals);
            Assert.AreEqual(MapDefinition.ValeId, common.Portals.Single().TargetMap);
            var toFortress = vale.Portals.Single(p => p.TargetMap == MapDefinition.FortressId);
            Assert.IsFalse(vale.IsBlocked(toFortress.X, toFortress.Z), "portal do Vale dentro de obstáculo");
            Assert.IsFalse(vale.IsBlocked(common.Portals[0].TargetX, common.Portals[0].TargetZ), "volta do portal dentro de obstáculo");
            Assert.AreEqual("", common.WarpCode);
            Assert.AreEqual("", battle.WarpCode);
            // pontos da planta andáveis, nas duas
            var points = new List<(float X, float Z)> { FortressLayout.DefenderRespawn, FortressLayout.SealPedestal, (FortressLayout.ArrivalX, FortressLayout.ArrivalZ) };
            points.AddRange(FortressLayout.AttackerRespawns); points.AddRange(FortressLayout.SidePedestals);
            points.AddRange(FortressLayout.Statues); points.AddRange(FortressLayout.Towers);
            foreach (var (x, z) in points)
            {
                Assert.IsFalse(common.IsBlocked(x, z), $"({x}, {z}) bloqueado no mapa 5");
                Assert.IsFalse(battle.IsBlocked(x, z), $"({x}, {z}) bloqueado no mapa 105");
            }
            // as muralhas fecham tudo menos o vão sul de cada uma
            Assert.IsTrue(common.IsBlocked(FortressLayout.Center, FortressLayout.Center + FortressLayout.WallHalf[0]));
            Assert.IsFalse(common.IsBlocked(FortressLayout.Gates[0].X, FortressLayout.Gates[0].Z), "Fortaleza comum: portões abertos");
        }

        [Test]
        public void Channel_MountsTheCommonFortress_OnlyWorldZeroMountsTheBattle()
        {
            // Arrange
            var channel = new GameServer(new SystemRandom(1), options: new ServerOptions { AutosaveSeconds = 0, EventFirstDelay = 99999 });
            var battle = Battle();

            // Assert
            Assert.IsTrue(channel.Maps.ContainsKey(MapDefinition.FortressId));
            Assert.IsFalse(channel.Maps.ContainsKey(MapDefinition.FortressBattleId));
            Assert.IsNull(channel.SiegeField);
            Assert.IsNotNull(battle.SiegeField);
            var structures = battle.Monsters.Values.Where(m => m.Def.Structure).ToList();
            Assert.AreEqual(3 + 4 + 4, structures.Count);
            Assert.IsTrue(structures.All(m => m.MapId == MapDefinition.FortressBattleId));
            Assert.AreEqual(3, battle.SiegeField!.All.Count(s => s.Kind == StructureKind.Gate));
            Assert.AreEqual(4, battle.SiegeField.All.Count(s => s.Kind == StructureKind.Statue));
            Assert.AreEqual(4, battle.SiegeField.All.Count(s => s.Kind == StructureKind.Tower));
        }

        [Test]
        public void Structures_HaveNoEvasion_AndTheUpgradeLevels()
        {
            // Arrange
            var gate = SiegeField.Definition(StructureKind.Gate, 3, 2);
            var statue = SiegeField.Definition(StructureKind.Statue, 1, 3);
            var tower = SiegeField.Definition(StructureKind.Tower, 3, 3);

            // Assert: vida e defesa da tabela do GDD; torre = estátua base até o playtest; acerto garantido
            Assert.AreEqual(3_000_000, gate.Hp); Assert.AreEqual(300, gate.Defense);
            Assert.AreEqual(750_000, statue.Hp); Assert.AreEqual(550, statue.Defense);
            Assert.AreEqual(400_000, tower.Hp); Assert.AreEqual(80, tower.Defense);
            Assert.AreEqual(1000, CombatResolver.HitChancePerMil(1, gate.DefenseRate));
            Assert.AreEqual(3, Field(new StructureLevels(0, 0, 3, 0)).All.First(s => s.Kind == StructureKind.Statue).RegenPercent);
            Assert.AreEqual(0, Field(new StructureLevels(0, 0, 0, 3)).All.First(s => s.Kind == StructureKind.Statue).RegenPercent);
        }

        [Test]
        public void Statue_RegensWithoutAttackerIn15m_AndStaysDownWhenDestroyed()
        {
            // Arrange: vida nível 2 = 2% por segundo
            var f = Field(new StructureLevels(0, 0, 2, 0));
            var statues = f.All.Where(s => s.Kind == StructureKind.Statue).ToList();
            var a = statues[0].Body;
            a.Hp = a.MaxHp / 2;
            int step = a.MaxHp * 2 / 100;

            // Act + Assert: atacante a 14 m trava; a 16 m não trava
            f.Tick(1f, new[] { (a.X + 14f, a.Z) });
            Assert.AreEqual(a.MaxHp / 2, a.Hp);
            f.Tick(1f, new[] { (a.X + 16f, a.Z) });
            Assert.AreEqual(a.MaxHp / 2 + step, a.Hp);
            f.Tick(100f, new (float, float)[0]);
            Assert.AreEqual(a.MaxHp, a.Hp, "não passa da vida máxima");

            // destruída não se cura; com as 4 no chão o escudo cai
            foreach (var s in statues) s.Body.Hp = 0;
            f.Tick(5f, new (float, float)[0]);
            Assert.IsTrue(statues.All(s => s.Body.Hp == 0));
            Assert.IsFalse(f.ShieldUp);
            f.RestoreStatues();
            Assert.IsTrue(f.ShieldUp);
            Assert.IsTrue(statues.All(s => s.Body.Hp == s.Body.MaxHp));
        }

        [Test]
        public void Gate_BlocksThePassage_UntilDestroyed_ThenNoExpNoDropNoRespawn()
        {
            // Arrange: herói forte do lado de fora do portão externo, portão com 1 de vida
            var gs = Battle();
            gs.Handle(1, "CREATE Ariete GUA"); gs.Handle(1, "GM LEVEL 100"); gs.Handle(1, "ADD STR 490");
            var c = gs.GetCharacter(1)!;
            var map = gs.Maps[MapDefinition.FortressBattleId];
            var gate = gs.SiegeField!.All.First(s => s.Kind == StructureKind.Gate && s.Index == 0);
            c.MapId = map.Id; c.X = FortressLayout.Gates[0].X; c.Z = FortressLayout.Gates[0].Z - 3f;
            Assert.IsTrue(map.IsBlocked(gate.Body.X, gate.Body.Z), "portão de pé fecha o vão");
            Assert.IsFalse(map.LineClear(c.X, c.Z, c.X, c.Z + 6f));
            long exp = c.Experience;
            gate.Body.Hp = 1;
            int ground = gs.GroundItems.Count;
            gs.Tick(0.1f);
            Assert.AreEqual($"+;S;{gate.Body.Id};0;0;0", gs.SnapEntry(gate.Body.Id)!.Plus, "ficha de estrutura: tipo portão, lado defensor, nível 0");

            // Act
            StringAssert.StartsWith("OK", gs.Handle(1, $"ATTACK {gate.Body.Id}"));
            for (int i = 0; i < 20 && !gate.Destroyed; i++) gs.Tick(0.1f);
            for (int i = 0; i < 50; i++) gs.Tick(1f);   // muito além de qualquer renascer

            // Assert
            Assert.IsTrue(gate.Destroyed);
            Assert.IsFalse(gs.SiegeField.GateStanding(0));
            Assert.IsTrue(gs.SiegeField.GateStanding(1));
            Assert.IsFalse(map.IsBlocked(gate.Body.X, gate.Body.Z), "portão caído abre o vão");
            Assert.IsTrue(map.LineClear(c.X, FortressLayout.Gates[0].Z - 3f, c.X, FortressLayout.Gates[0].Z + 3f));
            Assert.AreEqual(exp, c.Experience, "estrutura não dá experiência");
            Assert.AreEqual(ground, gs.GroundItems.Count, "estrutura não derruba item");
            Assert.AreEqual(0, gate.Body.Hp, "destruída não volta");
            Assert.IsNull(gs.SnapEntry(gate.Body.Id), "caído sai do snapshot (o cliente tira o portão)");
        }

        [Test]
        public void ValePortal_ToFortress_OnlyForTheOwner_AndNoWarp()
        {
            // Arrange: castelo sem dono (servidor novo), herói sem guilda em cima do portal
            var gs = new GameServer(new SystemRandom(2), options: new ServerOptions { AllowGm = true, AutosaveSeconds = 0, EventFirstDelay = 99999 });
            gs.Handle(1, "CREATE Curioso GUA");
            var c = gs.GetCharacter(1)!;
            var portal = gs.Map.Portals.Single(p => p.TargetMap == MapDefinition.FortressId);
            c.X = portal.X; c.Z = portal.Z;

            // Act: espera a recarga do portal depois de entrar no mundo
            for (int i = 0; i < 30; i++) gs.Tick(0.1f);

            // Assert
            Assert.AreEqual(MapDefinition.ValeId, c.MapId);
            Assert.IsTrue(gs.DrainOutbox(1)!.Any(l => l.Contains("Fortaleza não tem dono")));
            StringAssert.StartsWith("ERR", gs.Handle(1, "WARP 5"));
            StringAssert.StartsWith("ERR", gs.Handle(1, "WARP 105"));
            StringAssert.DoesNotContain("Fortaleza", gs.Handle(1, "WARP"));
        }

        [Test]
        public void FortressAccess_OwnerAndAlliesOutsideTheBattle()
        {
            // dona principal da aliança "Lobos"
            Assert.IsNull(FortressAccess.Check("Lobos", "Lobos", "Lobos", "Lobos", SiegePhase.Closed));
            Assert.IsNull(FortressAccess.Check("Corvos", "Lobos", "Lobos", "Lobos", SiegePhase.Preparation), "aliada");
            // dona que é aliada de outra principal: as guildas da mesma aliança passam
            Assert.IsNull(FortressAccess.Check("Ursos", "Lobos", "Corvos", "Lobos", SiegePhase.Registration));
            Assert.AreEqual(FortressAccess.NotOwnerText, FortressAccess.Check("Ursos", null, "Lobos", "Lobos", SiegePhase.Closed));
            Assert.AreEqual(FortressAccess.NotOwnerText, FortressAccess.Check(null, null, "Lobos", null, SiegePhase.Closed));
            Assert.AreEqual(FortressAccess.NoOwnerText, FortressAccess.Check("Lobos", null, null, null, SiegePhase.Closed));
            Assert.AreEqual(FortressAccess.BattleText, FortressAccess.Check("Lobos", "Lobos", "Lobos", "Lobos", SiegePhase.Battle), "na batalha a comum fecha");
        }
    }
}
