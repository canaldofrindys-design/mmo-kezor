// Story: production/epics/cerco-ao-castelo/story-004-worldoptions-ipvprules.md (ADR-0015 Decisões 1–2)
// O combate pergunta às regras de PvP do World. As regras padrão são as de hoje (a suíte de PvP existente passa sem mudança);
// trocar as regras muda o combate sem nenhum "if cerco".
#nullable enable
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Server;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class PvpRulesTests
    {
        /// <summary>Regras de teste: PvP em qualquer lugar (vila inclusa), área atinge heróis com metade do dano, sem PK, desperta num ponto fixo.</summary>
        private sealed class ArenaRules : IPvpRules
        {
            public const float WakeX = 60, WakeZ = 60;
            private readonly IPvpContext _ctx;
            public ArenaRules(IPvpContext ctx) { _ctx = ctx; }
            public string CanAttack(Character a, Character b) => a == b ? "não pode atacar a si mesmo" : "";
            public float AreaDamageScale(Character a, Character b) => 0.5f;
            public bool CountsAsPk(Character killer, Character victim) => false;
            public bool FlagsAttacker(Character attacker, Character target) => false;
            public (int MapId, float X, float Z) RespawnPoint(Character dead) => (_ctx.Town.Id, WakeX, WakeZ);
            public string CanAttackStructure(Character a, SiegeStructureState s) => "";
            public bool IsSiegeAttacker(Character c) => false;
            public bool CountsForWar(Character killer, Character victim) => true;
            public bool CanLoseItem(Character dead, Character? killer) => false;
        }

        private static GameServer Server(bool arena) => new GameServer(new SystemRandom(7), options: new ServerOptions
        {
            AllowGm = true, AutosaveSeconds = 0, EventFirstDelay = 99999,
            World = arena ? new WorldOptions { Rules = ctx => new ArenaRules(ctx) } : new WorldOptions(),
        });

        private static (Character A, Character B, Character C) Three(GameServer gs)
        {
            gs.Handle(1, "CREATE Duelista GUA"); gs.Handle(2, "CREATE Alvo GUA"); gs.Handle(3, "CREATE Vizinho GUA");
            gs.Handle(1, "GM LEVEL 100"); gs.Handle(1, "ADD STR 490"); gs.Handle(1, "GM SKILLS");
            gs.Handle(2, "GM LEVEL 10"); gs.Handle(3, "GM LEVEL 10");
            return (gs.GetCharacter(1)!, gs.GetCharacter(2)!, gs.GetCharacter(3)!);
        }

        [Test]
        public void DefaultWorld_UsesTheRulesOfToday()
        {
            var gs = Server(arena: false);
            Assert.IsInstanceOf<DefaultPvpRules>(gs.PvpRules);
            var (a, b, _) = Three(gs);

            StringAssert.Contains("vila", gs.Handle(1, $"ATTACK {b.Id}"));
        }

        [Test]
        public void ArenaRules_AttackInTown_NoPk_WakeAtTheRulesPoint()
        {
            // Arrange: os dois na praça (vila)
            var gs = Server(arena: true);
            var (a, b, _) = Three(gs);
            Assert.IsTrue(gs.Map.InSafeZone(a.X, a.Z));

            // Act: ataca na vila até derrubar
            StringAssert.StartsWith("OK", gs.Handle(1, $"ATTACK {b.Id}"));
            for (int i = 0; i < 400; i++) { gs.Tick(0.05f); if (b.X >= ArenaRules.WakeX - 2 && b.X <= ArenaRules.WakeX + 2) break; }

            // Assert: sem PK, e o caído despertou no ponto das regras
            Assert.AreEqual(0, a.Infamy);
            Assert.That(b.X, Is.InRange(ArenaRules.WakeX - 2, ArenaRules.WakeX + 2));
            Assert.That(b.Z, Is.InRange(ArenaRules.WakeZ - 2, ArenaRules.WakeZ + 2));
        }

        [Test]
        public void AreaSkill_HitsANearbyHeroOnlyWhenTheRulesSaySo()
        {
            foreach (var arena in new[] { false, true })
            {
                // Arrange: alvo e vizinho colados, fora da vila; o Ciclone de Aço (área 3 m) no alvo
                var gs = Server(arena);
                var (a, b, c) = Three(gs);
                a.X = 30; a.Z = 30; b.X = 31; b.Z = 30; c.X = 31.5f; c.Z = 30.5f;
                gs.DrainOutbox(3);

                // Act
                StringAssert.StartsWith("OK", gs.Handle(1, $"SKILL 2 {b.Id}"));
                var seen = new System.Collections.Generic.List<string>();
                for (int i = 0; i < 40; i++) { gs.Tick(0.05f); seen.AddRange(gs.DrainOutbox(3) ?? new System.Collections.Generic.List<string>()); }

                // Assert: o golpe no vizinho aparece como @EV HIT do Duelista nele
                bool hitNeighbour = seen.Any(l => l.StartsWith($"@EV HIT;{a.Id};{c.Id};"));
                Assert.AreEqual(arena, hitNeighbour, arena ? "na arena a área atinge o vizinho" : "hoje a área não atinge herói");
            }
        }

        [Test]
        public void DefaultRules_Directly()
        {
            // Arrange: contexto falso para testar só as regras
            var ctx = new FakeContext();
            var rules = new DefaultPvpRules(ctx);
            var a = new Character(1, "Ana", CharacterClass.Warden) { MapId = 1, X = 30, Z = 30 };
            var b = new Character(2, "Bia", CharacterClass.Warden) { MapId = 1, X = 31, Z = 30 };

            // Assert: grupo, guilda e aliada não se atacam; nível baixo é protegido; guerra e legítima defesa não dão PK
            ctx.Party = true; StringAssert.Contains("grupo", rules.CanAttack(a, b)); ctx.Party = false;
            ctx.Guild = true; StringAssert.Contains("sua guilda", rules.CanAttack(a, b)); ctx.Guild = false;
            ctx.Ally = true; StringAssert.Contains("aliada", rules.CanAttack(a, b)); ctx.Ally = false;
            StringAssert.Contains("nível 6", rules.CanAttack(a, b));
            StringAssert.Contains("si mesmo", rules.CanAttack(a, a));
            Assert.IsTrue(rules.CountsAsPk(a, b));
            ctx.War = true; Assert.IsFalse(rules.CountsAsPk(a, b)); ctx.War = false;
            ctx.Defense = true; Assert.IsFalse(rules.CountsAsPk(a, b)); ctx.Defense = false;
            Assert.AreEqual(0f, rules.AreaDamageScale(a, b));
            Assert.AreEqual((ctx.Town.Id, ctx.Town.RespawnX, ctx.Town.RespawnZ), rules.RespawnPoint(b));
        }

        private sealed class FakeContext : IPvpContext
        {
            private readonly MapDefinition _town = MapDefinition.CreateAll()[MapDefinition.ValeId];
            public bool Party, Guild, Ally, War, Defense;
            public MapDefinition MapOf(int mapId) => _town;
            public bool SameParty(Character a, Character b) => Party;
            public bool SameGuild(Character a, Character b) => Guild;
            public bool SameAlliance(Character a, Character b) => Ally;
            public bool AtWar(Character a, Character b) => War;
            public bool SelfDefense(Character victim, Character killer) => Defense;
            public MapDefinition Town => _town;
        }
    }
}
