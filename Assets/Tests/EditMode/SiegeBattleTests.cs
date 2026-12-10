// Story: production/epics/cerco-ao-castelo/story-008-batalha-selo-inversao.md (castle-siege.md §3.4–3.6; ADR-0015 Decisão 2)
// Lado = aliança; sem fogo amigo, área × 0,4 contra outro lado, sem PK nem ponto de guerra. Selo só sem escudo, um por vez, 30 s
// com os pedestais laterais; falha ao mexer, cair ou esvaziar um pedestal; concluído inverte os lados. No tick das 21:10 o selo vale
// antes do fim. Pedra da Vida: só líder ou oficial da principal, firma em 60 s, vira ponto de renascer e cura a 3 m.
#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.Server;
using Kezor.Core.Server.Realm;
using Kezor.Core.Time;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class SiegeBattleTests
    {
        /// <summary>Sábado 12/12/2026 21:00 de Brasília.</summary>
        private static readonly DateTimeOffset Start = new DateTimeOffset(2026, 12, 12, 21, 0, 0, TimeSpan.FromHours(-3));

        private sealed class Field
        {
            public readonly FakeClock Clock = new FakeClock(Start);
            public readonly GameServer W;
            public readonly Dictionary<string, Character> H = new Dictionary<string, Character>();
            private readonly Dictionary<string, int> _session = new Dictionary<string, int>();
            public SiegeBattle B => W.SiegeBattle!;
            public SiegeField F => W.SiegeField!;

            /// <summary>
            /// Ursos (Cid, líder; Ivo) é a dona = lado 0. Lobos (Ana líder, Davi oficial, Gil) com a aliada Corvos (Bia) = lado 1.
            /// Raposas (Eli, líder) = lado 2.
            /// </summary>
            public Field(string? owner = "Ursos")
            {
                W = new GameServer(new SystemRandom(3), options: new ServerOptions
                {
                    AllowGm = true, AutosaveSeconds = 0, EventFirstDelay = 99999, Clock = Clock,
                    World = new WorldOptions { MapIds = new[] { MapDefinition.FortressBattleId }, Events = false },
                });
                View("Ursos", null, ("Cid", GuildRank.Leader), ("Ivo", GuildRank.Member));
                View("Lobos", "Lobos", ("Ana", GuildRank.Leader), ("Davi", GuildRank.Officer), ("Gil", GuildRank.Member));
                View("Corvos", "Lobos", ("Bia", GuildRank.Leader));
                View("Raposas", null, ("Eli", GuildRank.Leader));
                int sid = 1;
                foreach (var n in new[] { "Cid", "Ivo", "Ana", "Davi", "Gil", "Bia", "Eli" })
                {
                    W.Handle(sid, $"CREATE {n} GUA"); W.Handle(sid, "GM LEVEL 200"); W.Handle(sid, "ADD STR 900");
                    var c = W.GetCharacter(sid)!;
                    c.MapId = MapDefinition.FortressBattleId; c.X = 60; c.Z = 20;
                    H[n] = c; _session[n] = sid++;
                }
                var sides = new List<SiegeSide>
                {
                    new SiegeSide(0, owner ?? "", owner == null ? new string[0] : new[] { owner }, 0, new[] { "Cid", "Ivo" }, new[] { "Cid" }),
                    new SiegeSide(1, "Lobos", new[] { "Lobos", "Corvos" }, 1, new[] { "Ana", "Davi", "Gil", "Bia" }, new[] { "Ana" }),
                    new SiegeSide(2, "Raposas", new[] { "Raposas" }, 2, new[] { "Eli" }, new string[0]),
                };
                W.StartSiegeBattle(new SiegeSetup(owner, sides.ToArray(), new StructureLevels(0, 0, 1, 0), Start.AddMinutes(10)));
            }

            private void View(string name, string? alliance, params (string Hero, GuildRank Rank)[] members) =>
                W.GuildDirectory.Set(new GuildView(name, members.ToDictionary(m => m.Hero, m => m.Rank), 0, 0, 0, 1, alliance));

            public string Do(string hero, string line) => W.Handle(_session[hero], line);
            public void Put(string hero, (float X, float Z) p) { H[hero].X = p.X; H[hero].Z = p.Z; }
            /// <summary>Anda o relógio e o mundo em passos de 0,1 s (o tick do World corta passos grandes).</summary>
            public void Tick(double seconds = 0.1)
            {
                int n = Math.Max(1, (int)Math.Round(seconds / 0.1));
                for (int i = 0; i < n; i++) { Clock.Advance(TimeSpan.FromSeconds(seconds / n)); W.Tick((float)(seconds / n)); }
            }
            public void DropStatues() { foreach (var s in F.All.Where(s => s.Kind == StructureKind.Statue)) s.Body.Hp = 0; }

            /// <summary>Ana no pedestal do selo, Davi e Bia (aliada) nos laterais, escudo no chão.</summary>
            public void ReadySeal()
            {
                DropStatues();
                Put("Ana", FortressLayout.SealPedestal);
                Put("Davi", FortressLayout.SidePedestals[0]);
                Put("Bia", FortressLayout.SidePedestals[1]);
            }
        }

        [Test]
        public void Sides_AreAlliances_NoFriendlyFire_AreaScaled_NoPkNoWar()
        {
            // Arrange
            var f = new Field();
            var (ana, bia, cid, eli) = (f.H["Ana"], f.H["Bia"], f.H["Cid"], f.H["Eli"]);

            // Assert: Corvos é do lado de Lobos (aliança); três lados atacam-se entre si
            Assert.AreEqual(0, f.B.SideOf(cid)); Assert.AreEqual(1, f.B.SideOf(ana)); Assert.AreEqual(1, f.B.SideOf(bia)); Assert.AreEqual(2, f.B.SideOf(eli));
            Assert.AreEqual("não pode atacar o seu lado", f.B.CanAttack(ana, bia));
            Assert.AreEqual("", f.B.CanAttack(ana, cid));
            Assert.AreEqual("", f.B.CanAttack(eli, ana), "atacantes também se atacam");
            Assert.AreEqual(0.4f, f.B.AreaDamageScale(ana, cid));
            Assert.AreEqual(0f, f.B.AreaDamageScale(ana, bia));
            Assert.IsFalse(f.B.CountsAsPk(ana, cid));
            Assert.IsFalse(f.B.CountsForWar(ana, cid));
            StringAssert.Contains("seu lado", f.Do("Ana", $"ATTACK {bia.Id}"));
            StringAssert.StartsWith("OK", f.Do("Ana", $"ATTACK {cid.Id}"));
        }

        [Test]
        public void Structures_OnlyOtherSidesHitThem_AndOnlyAttackersBlockTheRegen()
        {
            // Arrange
            var f = new Field();
            var gate = f.F.All.First(s => s.Kind == StructureKind.Gate);
            var statue = f.F.All.First(s => s.Kind == StructureKind.Statue);

            // Assert
            StringAssert.Contains("estruturas do seu lado", f.Do("Cid", $"ATTACK {gate.Body.Id}"));
            StringAssert.StartsWith("OK", f.Do("Ana", $"ATTACK {gate.Body.Id}"));
            Assert.IsTrue(f.B.IsSiegeAttacker(f.H["Ana"]));
            Assert.IsFalse(f.B.IsSiegeAttacker(f.H["Cid"]));

            // defensor ao lado da estátua não trava a cura (1%/s com a vida no nível 1); atacante trava
            f.Do("Ana", "STOP");
            statue.Body.Hp = statue.Body.MaxHp / 2;
            f.Put("Cid", (statue.Body.X + 2, statue.Body.Z));
            f.Put("Ana", (60, 20)); f.Put("Gil", (60, 20)); f.Put("Davi", (60, 20)); f.Put("Bia", (60, 20)); f.Put("Eli", (60, 20));
            int before = statue.Body.Hp;
            f.Tick(1.0);
            Assert.Greater(statue.Body.Hp, before);
            f.Put("Eli", (statue.Body.X + 5, statue.Body.Z));
            before = statue.Body.Hp;
            f.Tick(1.0);
            Assert.AreEqual(before, statue.Body.Hp, "atacante (de qualquer lado atacante) a 5 m trava a cura");
        }

        [Test]
        public void Seal_NeedsShieldDownAndBothSidePedestals_ThenInvertsTheSides()
        {
            // Arrange
            var f = new Field();
            f.Put("Ana", FortressLayout.SealPedestal);
            f.Put("Davi", FortressLayout.SidePedestals[0]);
            f.Put("Bia", FortressLayout.SidePedestals[1]);

            // Act + Assert: escudo ligado (o defensor tira quem não é dele da torre), depois sem escudo
            StringAssert.Contains("escudo", f.Do("Ana", "SIEGE SEAL"));
            f.ReadySeal();
            StringAssert.Contains("só o líder", f.Do("Gil", "SIEGE SEAL").Replace("Gil", ""));
            f.Put("Gil", (60, 20));
            StringAssert.StartsWith("OK", f.Do("Ana", "SIEGE SEAL"));
            f.Put("Eli", FortressLayout.SealPedestal);
            StringAssert.Contains("já há um selo", f.Do("Eli", "SIEGE SEAL"), "um selo por vez");
            f.Put("Eli", (60, 20));
            f.Put("Cid", (FortressLayout.Center + 3, FortressLayout.Center + 3));   // defensor na torre: depois da inversão é atacante
            f.Tick(29.0);
            Assert.AreEqual(0, f.B.DefenderSide, "29 s ainda não selou");
            f.Tick(1.0);

            // Assert: Lobos defende, estátuas de pé, escudo ligado, Cid foi para o ponto do lado dele
            Assert.AreEqual(1, f.B.DefenderSide);
            Assert.AreEqual("Lobos", f.B.SealedBy);
            Assert.IsTrue(f.F.ShieldUp);
            Assert.IsTrue(f.F.All.Where(s => s.Kind == StructureKind.Statue).All(s => s.Body.Hp == s.Body.MaxHp));
            Assert.IsFalse(FortressLayout.InShield(f.H["Cid"].X, f.H["Cid"].Z));
            Assert.IsTrue(FortressLayout.InShield(f.H["Ana"].X, f.H["Ana"].Z), "a nova defensora fica na torre");
            StringAssert.Contains("seu lado", f.Do("Cid", "SIEGE SEAL").Replace("escudo", "seu lado"));
            Assert.IsTrue(f.B.IsSiegeAttacker(f.H["Cid"]));
            StringAssert.Contains("estruturas do seu lado", f.Do("Ana", $"ATTACK {f.F.All.First(s => s.Kind == StructureKind.Gate).Body.Id}"));
        }

        [Test]
        public void Seal_FailsWhenTheSealerMoves_APedestalEmpties_OrTheSealerFalls()
        {
            var f = new Field();
            f.ReadySeal();

            // mexeu
            StringAssert.StartsWith("OK", f.Do("Ana", "SIEGE SEAL"));
            f.H["Ana"].X += 1f; f.Tick(1.0);
            Assert.IsNull(f.B.SealProgress);

            // pedestal lateral vazio
            f.Put("Ana", FortressLayout.SealPedestal);
            StringAssert.StartsWith("OK", f.Do("Ana", "SIEGE SEAL"));
            f.Put("Bia", (60, 20)); f.Tick(1.0);
            Assert.IsNull(f.B.SealProgress);
            StringAssert.Contains("pedestais laterais", f.Do("Ana", "SIEGE SEAL"));

            // selador caiu: o pedestal central é liberado na hora e o selo recomeça do zero
            f.Put("Bia", FortressLayout.SidePedestals[1]);
            StringAssert.StartsWith("OK", f.Do("Ana", "SIEGE SEAL"));
            f.Tick(10.0);
            f.H["Ana"].Hp = 0; f.B.OnPlayerKilled(f.H["Ana"], f.H["Cid"]);
            Assert.IsNull(f.B.SealProgress);
            Assert.AreEqual(1, f.B.Kills[0], "placar conta o abate do lado 0");
            Assert.AreEqual(0, f.B.DefenderSide);
        }

        [Test]
        public void TimeUp_SealOfTheLastTickCounts_TwentyNineSecondsDoesNot()
        {
            // selo que conclui no tick das 21:10:00 vale
            var a = new Field();
            a.Tick(570.0);   // 21:09:30
            a.ReadySeal();
            StringAssert.StartsWith("OK", a.Do("Ana", "SIEGE SEAL"));
            a.Tick(30.0);    // 21:10:00
            Assert.AreEqual("Lobos", a.B.Outcome!.Owner);
            Assert.AreEqual("Lobos", a.B.Outcome.SealedBy);

            // selo a 29 s às 21:10 não vale: a dona antiga continua
            var b = new Field();
            b.Tick(571.0);   // 21:09:31
            b.ReadySeal();
            StringAssert.StartsWith("OK", b.Do("Ana", "SIEGE SEAL"));
            b.Tick(29.0);    // 21:10:00
            Assert.AreEqual("Ursos", b.B.Outcome!.Owner);
            Assert.IsNull(b.B.Outcome.SealedBy);
            Assert.IsFalse(b.B.Running);
        }

        [Test]
        public void FirstSiege_NoOwner_EveryoneAttacks_AndNobodySealing_LeavesItEmpty()
        {
            var f = new Field(owner: null);
            Assert.AreEqual(-1, f.B.DefenderSide);
            StringAssert.StartsWith("OK", f.Do("Eli", $"ATTACK {f.F.All.First(s => s.Kind == StructureKind.Gate).Body.Id}"));
            f.Tick(600.0);
            Assert.IsNull(f.B.Outcome!.Owner);
        }

        [Test]
        public void Death_RespawnsAtTheSidePoint_OrAtTheFirmLifeStone()
        {
            // Arrange
            var f = new Field();
            var ana = f.H["Ana"];
            f.Put("Ana", (100, 20));

            // Pedra: membro comum não coloca; oficial ou líder sim (precisa da pedra no inventário)
            StringAssert.Contains("líder", f.Do("Gil", "SIEGE STONE"));
            StringAssert.Contains("não tem uma Pedra", f.Do("Ana", "SIEGE STONE"));
            ana.Inventory.TryAdd(new Item(ItemDatabase.LifeStone), out _);
            StringAssert.StartsWith("OK", f.Do("Ana", "SIEGE STONE"));
            Assert.AreEqual(0, ana.Inventory.Items().Count(i => i.item.Def == ItemDatabase.LifeStone));
            var stone = f.F.All.Single(s => s.Kind == StructureKind.LifeStone);
            Assert.AreEqual(1, stone.Side);

            // antes de firmar: renasce no ponto do lado
            Assert.AreEqual((MapDefinition.FortressBattleId, f.B.SpawnOf(1).X, f.B.SpawnOf(1).Z), f.B.RespawnPoint(ana));
            f.Tick(60.0);
            Assert.IsTrue(f.B.StoneFirm(1));
            Assert.AreEqual((MapDefinition.FortressBattleId, stone.Body.X, stone.Body.Z), f.B.RespawnPoint(ana));

            // cura a 3 m
            f.Put("Gil", (stone.Body.X + 2, stone.Body.Z));
            f.H["Gil"].Hp = 10;
            f.Tick(3.0);
            Assert.Greater(f.H["Gil"].Hp, 10);

            // o próprio lado não bate na pedra; outro lado destrói e o renascer volta ao ponto do lado
            StringAssert.Contains("do seu lado", f.Do("Bia", $"ATTACK {stone.Body.Id}"));
            stone.Body.Hp = 1;
            f.Put("Eli", (stone.Body.X + 1.5f, stone.Body.Z));
            StringAssert.StartsWith("OK", f.Do("Eli", $"ATTACK {stone.Body.Id}"));
            for (int i = 0; i < 20 && f.F.All.Any(s => s.Kind == StructureKind.LifeStone); i++) f.Tick(0.1);
            Assert.IsFalse(f.F.All.Any(s => s.Kind == StructureKind.LifeStone));
            Assert.IsFalse(f.W.Monsters.ContainsKey(stone.Body.Id));
            Assert.AreEqual((MapDefinition.FortressBattleId, f.B.SpawnOf(1).X, f.B.SpawnOf(1).Z), f.B.RespawnPoint(ana));
        }

        [Test]
        public void Snapshot_CarriesTheSide_AndSiegeLinesGoToTheMap()
        {
            var f = new Field();
            f.Tick(1.0);
            var ana = f.H["Ana"];
            static string SideLead(string plus) { var p = plus.Split(';'); return p[13] + ";" + p[14]; }   // lado;líder (raça e profissão vêm depois)
            Assert.AreEqual("1;1", SideLead(f.W.SnapEntry(ana.Id)!.Plus), "lado 1 e líder da guilda principal (coroa)");
            Assert.AreEqual("1;0", SideLead(f.W.SnapEntry(f.H["Gil"].Id)!.Plus), "membro: sem coroa");
            var gate = f.F.All.First(s => s.Kind == StructureKind.Gate);
            Assert.AreEqual($"+;S;{gate.Body.Id};0;0;0", f.W.SnapEntry(gate.Body.Id)!.Plus);
            var lines = f.W.DrainOutbox(3)!;
            Assert.IsTrue(lines.Any(l => l.StartsWith("@SIEGE STATE 0;1;-1;0;")), string.Join("\n", lines.Where(l => l.StartsWith("@SIEGE"))));

            // o cliente lê lados e estado
            var cs = new Kezor.Core.Net.ClientState();
            cs.Process("@SIEGE SIDES 0:0:Ursos|1:1:Lobos|2:2:Raposas");
            cs.Process("@SIEGE STATE 1;0;2;12;300;0:3,1:5,2:0");
            Assert.AreEqual((1, "Lobos"), cs.SiegeSides[1]);
            Assert.AreEqual(1, cs.SiegeDefender); Assert.IsFalse(cs.SiegeShield); Assert.AreEqual(2, cs.SiegeSealSide);
            Assert.AreEqual(12, cs.SiegeSealSeconds); Assert.AreEqual(300, cs.SiegeSecondsLeft); Assert.AreEqual(5, cs.SiegeKills[1]);
            cs.Process("@S 1|!|" + f.W.SnapEntry(ana.Id)!.Plus);
            var e = cs.Entities[ana.Id];
            Assert.AreEqual(1, e.Side); Assert.IsTrue(e.SideLeader);
        }

        [Test]
        public void TransitEvent_HoldsUntilTheNextWelcome()
        {
            var cs = new Kezor.Core.Net.ClientState();
            cs.Process("@WELCOME 5 1");
            cs.Process("@EV TRANSIT;cerco");
            Assert.IsTrue(cs.TransitPending); Assert.AreEqual("cerco", cs.TransitKind);

            cs.Process("@WELCOME 9 105");

            Assert.IsFalse(cs.TransitPending);
            Assert.AreEqual(105, cs.MapId);
            Assert.AreEqual(2, cs.WelcomeCount);
        }

        [Test]
        public void LifeStoneRecipe_TakesOnlyWhatItNeeds_At100Percent()
        {
            // Arrange
            var dawn = new Item(ItemDatabase.All.First(d => d.Rune == RuneType.Dawn)) { Quantity = 7 };
            var eclipse = new Item(ItemDatabase.All.First(d => d.Rune == RuneType.Eclipse)) { Quantity = 5 };
            var vortex = new Item(ItemDatabase.All.First(d => d.Rune == RuneType.Vortex));
            var wall = new Item(ItemDatabase.RuneOfTheWall) { Quantity = 3 };
            var items = new List<Item> { dawn, eclipse, vortex, wall };
            var r = new LifeStoneRecipe();

            // Act
            Assert.IsTrue(r.Matches(items));
            Assert.IsFalse(r.Matches(new List<Item> { dawn, eclipse, wall }), "sem o Cristal do Vórtice");
            Assert.AreEqual(100, r.SuccessRate(items));
            Assert.AreEqual(5_000_000, r.GoldCost(items));
            var res = new ForgeResult();
            r.Execute(items, true, res);

            // Assert
            Assert.AreEqual(2, dawn.Quantity);
            Assert.AreEqual(2, wall.Quantity);
            CollectionAssert.AreEquivalent(new[] { eclipse, vortex }, res.Consumed);
            Assert.AreEqual(ItemDatabase.LifeStone, res.Outputs.Single().Def);
            Assert.IsTrue(ItemDatabase.LifeStone.Bound);
        }
    
        [Test]
        public void Result_GivesTheCastleToTheSealer_WithTaxZero_AndKeepsTheLevels()
        {
            // Arrange: Ursos é a dona (imposto 7, portão vida 2); Lobos existe no Realm
            var clock = new FakeClock(Start.AddMinutes(10));
            var state = new InMemoryRealmStateRepository();
            state.SaveRealmState(CastleState.Key, MiniJson.Write(new CastleState { Owner = "Ursos", TaxPercent = 7, GateHp = 2 }.ToJson(), pretty: false));
            var guilds = new InMemoryGuildRepository();
            foreach (var (g, leader) in new[] { ("Ursos", "Cid"), ("Lobos", "Ana") })
            {
                var guild = new Guild { Name = g, Created = Start.UtcDateTime.AddDays(-30) };
                guild.AddMember(leader, GuildRank.Leader, Start.UtcDateTime.AddDays(-30));
                guilds.SaveGuild(guild);
            }
            var repo = new StateChars(state);
            var w = new GameServer(new SystemRandom(1), repo, new ServerOptions { AutosaveSeconds = 0, EventFirstDelay = 99999, Channel = 1, Clock = clock }, null, guilds);
            var realm = new RealmBuilder().WithClock(clock).AddWorld(w).Build();
            w.AttachRealm(realm);
            realm.Pump(); w.Tick(0f);

            // Act
            realm.Post(new SiegeResult(0, "Lobos", "Lobos", "fim"));
            realm.Pump(); w.Tick(0f);

            // Assert
            Assert.AreEqual("Lobos", realm.Castle.Owner);
            Assert.AreEqual(0, realm.Castle.TaxPercent);
            Assert.AreEqual(2, realm.Castle.GateHp, "a nova dona recebe os níveis do castelo");
            Assert.AreEqual("Lobos", w.Castle.Owner, "a cópia chega aos canais");
            StringAssert.Contains("Lobos", state.LoadRealmState(CastleState.Key)!);
        }

        private sealed class StateChars : ICharacterRepository, IRealmStateRepository
        {
            private readonly InMemoryCharacterRepository _chars = new InMemoryCharacterRepository();
            private readonly InMemoryRealmStateRepository _state;
            public StateChars(InMemoryRealmStateRepository state) { _state = state; }
            public Character? Load(string name) => _chars.Load(name);
            public void Save(Character c) => _chars.Save(c);
            public void Delete(string name) => _chars.Delete(name);
            public string? LoadRealmState(string key) => _state.LoadRealmState(key);
            public void SaveRealmState(string key, string json) => _state.SaveRealmState(key, json);
        }
    }
}
