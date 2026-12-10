using System.Collections.Generic;
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.Net;
using Kezor.Core.Server;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>Vários mapas: portais, /warp, AOI por mapa, A* na masmorra, chefe da cripta.</summary>
    public class MapTests
    {
        private static GameServer NewServer(int seed = 42) =>
            new GameServer(new SystemRandom(seed), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999 });

        private static void Run(GameServer gs, float seconds, float dt = 0.05f)
        {
            for (float t = 0; t < seconds; t += dt) gs.Tick(dt);
        }

        [Test]
        public void MapsAreConsistent()
        {
            var maps = MapDefinition.CreateAll();
            Assert.AreEqual(13, maps.Count);   // Vale, Pântano, Cripta, Escarpa, Catacumbas (6), Pico (7), Dunas (8), Lúgubre (9), Cidadela (10), Santuário da Vigília (11), Arena do Crepúsculo (12) e a Fortaleza comum (5) e de batalha (105)
            Assert.AreEqual(80, maps[MapDefinition.EscarpId].MinLevel);
            Assert.AreEqual(20, maps[MapDefinition.SwampId].MinLevel);
            Assert.AreEqual(45, maps[MapDefinition.CryptId].MinLevel);
            foreach (var m in maps.Values)
            {
                Assert.IsFalse(m.IsBlocked(m.RespawnX, m.RespawnZ), $"{m.Name}: ponto de chegada bloqueado");
                foreach (var g in m.Spawns) Assert.IsFalse(m.IsBlocked(g.X, g.Z), $"{m.Name}: spawn de {g.Monster.Name} bloqueado");
                foreach (var p in m.Portals)
                {
                    var dest = maps[p.TargetMap];
                    Assert.IsFalse(m.IsBlocked(p.X, p.Z), $"{m.Name}: portal bloqueado");
                    Assert.IsFalse(dest.IsBlocked(p.TargetX, p.TargetZ), $"{dest.Name}: destino do portal bloqueado");
                    Assert.IsTrue(dest.Portals.All(q => MathK.Dist(q.X, q.Z, p.TargetX, p.TargetZ) > q.Radius + 1), "chegaria em cima de outro portal");
                    if (!m.EventOnly)   // mapa de evento (Vigília): entra-se só por /warp no horário; o portal dele é só a saída
                        Assert.IsTrue(dest.Portals.Any(q => q.TargetMap == m.Id), $"{dest.Name} sem portal de volta para {m.Name}");
                }
                if (m.ArtId == MapDefinition.FortressId) Assert.IsEmpty(m.WarpCode, "Fortaleza: só pelo portal do Vale");
                else Assert.IsNotEmpty(m.WarpCode);
            }
            // Monstros novos de cada mapa estão na faixa de nível do mapa
            Assert.IsTrue(maps[MapDefinition.SwampId].Spawns.All(g => g.Monster.Level >= 20 && g.Monster.Level <= 45));
            Assert.IsTrue(maps[MapDefinition.CryptId].Spawns.All(g => g.Monster.Level >= 45 && g.Monster.Level <= 80));
            Assert.IsTrue(maps[MapDefinition.CryptId].Spawns.Any(g => g.Monster.Boss && g.Monster.SpecialDrops.Length > 0));
            Assert.IsTrue(maps[MapDefinition.EscarpId].Spawns.All(g => g.Monster.Level >= 80 && g.Monster.Level <= 120));
        }

        [Test]
        public void ValeHasNoCityOnlyTheFountainClearing()
        {
            // a capital v5 saiu inteira (2026-12-10): sem muralha, sem prédios, sem ruas; fica a clareira da Fonte
            var m = MapDefinition.Get(MapDefinition.ValeId);
            Assert.IsFalse(m.HasWall, "sem muralha");
            Assert.IsEmpty(m.Houses, "sem prédios");
            Assert.IsEmpty(m.Towers, "sem torres");
            Assert.IsEmpty(m.Props, "sem peças da cidade");
            Assert.IsEmpty(m.Squares); Assert.IsEmpty(m.Paved);
            Assert.IsTrue(m.IsBlocked(m.SafeX, m.SafeZ), "a Fonte continua no centro");
            foreach (var n in m.Npcs)
                Assert.IsFalse(m.IsBlocked(n.X, n.Z), $"NPC {n.Name} preso num obstáculo");
            foreach (var role in new[] { "shop", "forge", "craft", "vault", "guild", "siege" })
                Assert.IsTrue(m.Npcs.Exists(n => n.Role == role), $"falta o NPC de {role}");
        }

        [Test]
        public void PortalChecksLevelAndMovesToTheOtherMap()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Viajante GUA");
            var c = gs.GetCharacter(1)!;
            var portal = gs.Map.Portals.First(p => p.TargetMap == MapDefinition.SwampId);
            Run(gs, 2.1f);                                         // espera do portal após entrar no mundo
            c.X = portal.X; c.Z = portal.Z;
            Run(gs, 0.1f);
            Assert.AreEqual(MapDefinition.ValeId, c.MapId, "nível 1 não entra no pântano");
            gs.Handle(1, "GM LEVEL 25");
            Run(gs, 2.1f);
            Assert.AreEqual(MapDefinition.SwampId, c.MapId);
            Assert.AreEqual(portal.TargetX, c.X, 0.01f);
            Assert.AreEqual(portal.TargetZ, c.Z, 0.01f);
            var outbox = gs.DrainOutbox(1)!;
            Assert.IsTrue(outbox.Any(l => l == $"@WELCOME {c.Id} {MapDefinition.SwampId}"));
        }

        [Test]
        public void WarpCostsGoldAndNeedsLevel()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Mago ARC");
            var c = gs.GetCharacter(1)!;
            StringAssert.Contains("CRIPTA", gs.Handle(1, "WARP"));
            StringAssert.StartsWith("ERR", gs.Handle(1, "WARP CRIPTA"));              // nível 1
            gs.Handle(1, "GM LEVEL 50");
            c.Gold = 1000;
            StringAssert.StartsWith("ERR", gs.Handle(1, "WARP CRIPTA"));              // sem ouro
            c.Gold = 200_000;
            StringAssert.StartsWith("OK", gs.Handle(1, "WARP CRIPTA"));
            Assert.AreEqual(MapDefinition.CryptId, c.MapId);
            Assert.AreEqual(80_000, c.Gold);
            Assert.IsFalse(gs.MapOf(c.MapId).IsBlocked(c.X, c.Z));
            StringAssert.StartsWith("OK", gs.Handle(1, "WARP VALE"));                 // voltar é grátis
            Assert.AreEqual(MapDefinition.ValeId, c.MapId);
            Assert.AreEqual(80_000, c.Gold);
            StringAssert.StartsWith("ERR", gs.Handle(1, "WARP NARNIA"));
        }

        [Test]
        public void SnapshotsOnlyShowTheSameMap()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Aqui GUA");
            gs.Handle(2, "CREATE Ali GUA");
            gs.Handle(2, "GM LEVEL 30");
            var a = gs.GetCharacter(1)!; var b = gs.GetCharacter(2)!;
            b.Gold = 1_000_000;
            StringAssert.StartsWith("OK", gs.Handle(2, "WARP PANTANO"));
            a.X = b.X; a.Z = b.Z;                                     // mesmas coordenadas, mapas diferentes
            gs.DrainOutbox(1); gs.DrainOutbox(2);
            Run(gs, 0.2f);
            var va = new ClientState(); foreach (var l in gs.DrainOutbox(1)!) va.Process(l);
            var vb = new ClientState(); foreach (var l in gs.DrainOutbox(2)!) vb.Process(l);
            Assert.IsFalse(va.Entities.ContainsKey(b.Id));
            Assert.IsFalse(vb.Entities.ContainsKey(a.Id));
            Assert.IsTrue(vb.Entities.Values.Where(e => e.Kind == EntityKind.Monster).All(e => MonsterCatalog.Get(e.TypeId)!.Level >= 20));
            Assert.AreEqual(MapDefinition.SwampId, gs.MapOf(b.MapId).Id);
            StringAssert.StartsWith("ERR", gs.Handle(1, $"ATTACK {gs.Monsters.Values.First(m => m.MapId == MapDefinition.SwampId).Id}"));
        }

        [Test]
        public void PathfindingCrossesTheCryptAndTheTown()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Explorador PAT");
            gs.Handle(1, "GM LEVEL 300");
            var c = gs.GetCharacter(1)!;
            c.Gold = 1_000_000;
            gs.Handle(1, "WARP CRIPTA");
            foreach (var m in gs.Monsters.Values) if (m.MapId == MapDefinition.CryptId) m.Hp = 0;   // sem distração
            var map = gs.MapOf(MapDefinition.CryptId);
            // Do átrio até o fundo do ninho das aranhas: precisa dobrar dois corredores
            gs.Handle(1, "MOVE 70 108");
            for (int i = 0; i < 1200 && MathK.Dist(c.X, c.Z, 70, 108) > 0.2f; i++)
            {
                gs.Tick(0.05f);
                Assert.IsFalse(map.IsBlocked(c.X, c.Z), $"atravessou parede em {c.X};{c.Z}");
            }
            Assert.AreEqual(0f, MathK.Dist(c.X, c.Z, 70, 108), 0.25f);

            // Na vila: de dentro de uma casa para trás da fonte, contornando tudo
            gs.Handle(1, "WARP VALE");
            var vale = gs.Map;
            float vc = MapDefinition.ValeCenter;
            c.X = vc; c.Z = vc - 7.5f;
            gs.Handle(1, $"MOVE {Protocol.F(vc)} {Protocol.F(vc + 7.5f)}");      // atrás da fonte (bloqueada no centro)
            for (int i = 0; i < 400 && MathK.Dist(c.X, c.Z, vc, vc + 7.5f) > 0.2f; i++) gs.Tick(0.05f);
            Assert.AreEqual(0f, MathK.Dist(c.X, c.Z, vc, vc + 7.5f), 0.25f);
        }

        [Test]
        public void DyingInTheCryptWakesUpInTheVillage()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Azarado GUA");
            gs.Handle(1, "GM LEVEL 46");
            var c = gs.GetCharacter(1)!;
            c.Gold = 1_000_000;
            gs.Handle(1, "WARP CRIPTA");
            var sentinel = gs.Monsters.Values.First(m => m.Def == MonsterCatalog.GlassSentinel);
            c.X = sentinel.X + 1; c.Z = sentinel.Z; c.Hp = 1;
            sentinel.State = MonsterState.Chase; sentinel.TargetId = c.Id;
            for (int i = 0; i < 100 && c.MapId == MapDefinition.CryptId; i++) gs.Tick(0.1f);
            Assert.AreEqual(MapDefinition.ValeId, c.MapId);
            Assert.IsTrue(gs.Map.InSafeZone(c.X, c.Z));
        }

        [Test]
        public void SovereignAlwaysDropsAnEpicOrWings()
        {
            var rng = new SystemRandom(5);
            for (int i = 0; i < 20; i++)
            {
                var drops = DropSystem.Roll(MonsterCatalog.BlackGlassSovereign, rng);
                Assert.IsTrue(drops.Any(d => d.Def.Epic || d.Def.IsWings), "sem arma épica ou asas");
            }
        }
    
        [Test]
        public void ValeClearingIsNavigableAndCoherent()
        {
            var m = MapDefinition.Get(MapDefinition.ValeId);
            Assert.GreaterOrEqual(m.Size, 700f, "mundo aberto: Vale de 720 m");
            Assert.IsTrue(m.InSafeZone(m.RespawnX, m.RespawnZ));
            Assert.IsFalse(m.InSafeZone(m.SafeX + m.SafeRadius + 4, m.SafeZ), "fora da clareira não é área segura");
            Assert.IsFalse(m.IsBlocked(m.RespawnX, m.RespawnZ), "renascer na clareira, fora da fonte");
            Assert.AreEqual(m.Npcs.Count, m.Npcs.Select(n => n.Id).Distinct().Count(), "ids de NPC repetidos");
            var pf = new Pathfinder(m);
            // cada NPC é alcançável a pé da Fonte (ponto de conversa do lado da Fonte, como o cliente faz)
            foreach (var n in m.Npcs)
            {
                Assert.IsTrue(m.InSafeZone(n.X, n.Z), $"{n.Name} fora da área segura");
                float dx = m.SafeX - n.X, dz = m.SafeZ - n.Z, d = (float)System.Math.Sqrt(dx * dx + dz * dz);
                float ax = n.X + dx / d * 3.2f, az = n.Z + dz / d * 3.2f;
                Assert.IsFalse(m.IsBlocked(ax, az), $"{n.Name}: lugar de falar bloqueado");
                Assert.IsNotNull(pf.Find(m.RespawnX, m.RespawnZ, ax, az), $"{n.Name}: sem caminho da Fonte");
            }
            var ilsa = m.Npcs.Single(n => n.Role == "vault");
            Assert.LessOrEqual(MathK.Dist(ilsa.X, ilsa.Z, MapDefinition.VaultChestX, MapDefinition.VaultChestZ), GameServer.VaultRange, "baú perto da guardiã");
            Assert.IsTrue(m.IsBlocked(MapDefinition.VaultChestX, MapDefinition.VaultChestZ));
            foreach (var p in m.Portals)
            {
                Assert.Greater(MathK.Dist(p.X, p.Z, m.SafeX, m.SafeZ), m.SafeRadius + p.Radius + 4f, $"{p.Label}: dentro da clareira");
                Assert.IsFalse(m.IsBlocked(p.X, p.Z), $"{p.Label}: portal bloqueado");
                var dest = MapDefinition.Get(p.TargetMap);
                Assert.IsFalse(dest.IsBlocked(p.TargetX, p.TargetZ), $"{p.Label}: chegada bloqueada");
            }
            foreach (var other in MapDefinition.AllMaps)
                foreach (var p in other.Portals.Where(x => x.TargetMap == MapDefinition.ValeId))
                    Assert.IsFalse(m.IsBlocked(p.TargetX, p.TargetZ), "chegada no Vale bloqueada");
            foreach (var g in m.Spawns)
            {
                Assert.Greater(MathK.Dist(g.X, g.Z, m.SafeX, m.SafeZ) - g.Radius, m.SafeRadius + 30f, $"{g.Monster.Name} encostado na clareira");
                Assert.IsTrue(g.X - g.Radius > 10 && g.Z - g.Radius > 10 && g.X + g.Radius < m.Size - 10 && g.Z + g.Radius < m.Size - 10, $"{g.Monster.Name} na borda");
            }
        }

        [Test]
        public void HeroStaysWhereHeLoggedOut()
        {
            var vale = MapDefinition.Get(MapDefinition.ValeId);
            System.Collections.Generic.IDictionary<string, object?> Save(Character ch) =>
                (System.Collections.Generic.IDictionary<string, object?>)MiniJson.Read(MiniJson.Write(SaveData.CharacterToJson(ch, includeVault: false)))!;
            // save de uma planta antiga do Vale (sem versão, ou v5 da capital de 200 m): a planta mudou toda, volta à Fonte
            var c = new Character(1, "Andarilho", CharacterClass.Warden) { MapId = MapDefinition.ValeId, X = 91, Z = 67 };
            var j = Save(c); j.Remove("mapv");
            var back = SaveData.CharacterFromJson(j, 2);
            Assert.AreEqual(vale.RespawnX, back.X, 0.01f); Assert.AreEqual(vale.RespawnZ, back.Z, 0.01f);
            j = Save(c); j["mapv"] = 5;
            back = SaveData.CharacterFromJson(j, 2);
            Assert.AreEqual(vale.RespawnX, back.X, 0.01f); Assert.AreEqual(vale.RespawnZ, back.Z, 0.01f);
            // save da planta atual em lugar livre: fica exatamente onde saiu
            back = SaveData.CharacterFromJson(Save(c), 2);
            Assert.AreEqual(91, back.X, 0.01f); Assert.AreEqual(67, back.Z, 0.01f);
            c.X = vale.SafeX + 1; c.Z = vale.SafeZ - 25;
            back = SaveData.CharacterFromJson(Save(c), 3);
            Assert.AreEqual(vale.SafeX + 1, back.X, 0.01f); Assert.AreEqual(vale.SafeZ - 25, back.Z, 0.01f);
            // posição dentro de um obstáculo (o baú da Ilsa): o ponto livre mais perto, não a Fonte
            c.X = MapDefinition.VaultChestX; c.Z = MapDefinition.VaultChestZ;
            back = SaveData.CharacterFromJson(Save(c), 4);
            Assert.IsFalse(vale.IsBlocked(back.X, back.Z));
            Assert.Less(MathK.Dist(back.X, back.Z, c.X, c.Z), 3f, "fica ao lado do baú");
            // dentro do rio: vai para a margem mais perto
            float rz = vale.SafeZ + 60f, rx = vale.RiverCenterX(rz);
            c.X = rx; c.Z = rz;
            back = SaveData.CharacterFromJson(Save(c), 6);
            Assert.IsFalse(vale.IsBlocked(back.X, back.Z));
            Assert.Less(MathK.Dist(back.X, back.Z, rx, rz), vale.RiverHalfWidth + 1f, "sai na margem");
            // fora do mapa: puxado para a borda, livre
            c.X = -5; c.Z = 900;
            back = SaveData.CharacterFromJson(Save(c), 5);
            Assert.IsTrue(back.X >= 1 && back.Z <= vale.Size - 1);
            Assert.IsFalse(vale.IsBlocked(back.X, back.Z));
        }

        [Test]
        public void RiverBlocksTheWaterButTheBridgesCross()
        {
            var m = MapDefinition.Get(MapDefinition.ValeId);
            Assert.AreEqual(3, m.Bridges.Count, "três pontes");
            // a água bloqueia de norte a sul (fora das pontes)
            for (float z = 12f; z < m.Size - 12f; z += 7f)
            {
                if (m.OnBridge(m.RiverCenterX(z), z)) continue;
                Assert.IsTrue(m.IsBlocked(m.RiverCenterX(z), z), $"rio aberto em z {z}");
            }
            var pf = new Pathfinder(m);
            foreach (var (bx, bz) in m.BridgeCenters)
            {
                Assert.IsFalse(m.IsBlocked(bx, bz), "meio da ponte livre");
                float wx = bx - MapDefinition.BridgeHalfLength - 3f, ex = bx + MapDefinition.BridgeHalfLength + 3f;
                Assert.IsFalse(m.IsBlocked(wx, bz)); Assert.IsFalse(m.IsBlocked(ex, bz));
                Assert.IsTrue(m.LineClear(wx, bz, ex, bz), "atravessa a ponte em linha reta");
                Assert.IsNotNull(pf.Find(m.RespawnX, m.RespawnZ, ex, bz), "da Fonte até o outro lado do rio");
            }
            // a ponte da estrada do leste fica na estrada
            Assert.IsTrue(m.BridgeCenters.Exists(b => System.Math.Abs(b.Z - m.RoadCenterZ(b.X)) < 0.5f), "ponte na estrada do leste");
            // os portais do leste ficam do outro lado do rio
            foreach (var p in m.Portals.Where(p => p.TargetMap == MapDefinition.SwampId || p.TargetMap == MapDefinition.CryptId))
                Assert.Greater(p.X, m.RiverCenterX(p.Z) + m.RiverHalfWidth + 10f, p.Label);
        }

        [Test]
        public void LogoutAndLoginKeepExactPositionAndFacingInEveryMap()
        {
            var gs = new GameServer(new SystemRandom(8), options: new ServerOptions { RequireAccounts = true, EventFirstDelay = 99999, PasswordIterations = 2000, AutosaveSeconds = 0, AllowGm = true });
            gs.Handle(1, "REGISTER viajante segredo1");
            gs.Handle(1, "CREATE Errante PAT");
            StringAssert.StartsWith("OK", gs.Handle(1, "PLAY Errante"));
            var c = gs.GetCharacter(1)!;
            gs.Handle(1, "GM LEVEL 300"); c.Gold = 10_000_000;
            foreach (var (code, mapId, x, z) in new (string, int, float, float)[]
            {
                ("VALE", MapDefinition.ValeId, 91.3f, 67.7f),        // no bosque, fora da vila
                ("PANTANO", MapDefinition.SwampId, 24.5f, 60.25f),
                ("CRIPTA", MapDefinition.CryptId, 62f, 58f),
            })
            {
                if (c.MapId != mapId) StringAssert.StartsWith("OK", gs.Handle(1, $"WARP {code}"));
                Assert.AreEqual(mapId, c.MapId);
                c.X = x - 2; c.Z = z;
                gs.Handle(1, $"MOVE {Protocol.F(x)} {Protocol.F(z)}");       // anda 2 m para leste: olha para +X (90°)
                for (int i = 0; i < 40 && MathK.Dist(c.X, c.Z, x, z) > 0.05f; i++) gs.Tick(0.05f);
                float fx = c.X, fz = c.Z, yaw = c.Facing;
                Assert.AreEqual(90f, yaw, 1f);
                gs.Disconnect(1);                                                 // sair (queda, fechar o jogo, trocar de herói: o mesmo caminho)
                gs.Handle(1, "AUTH viajante segredo1");
                StringAssert.StartsWith("OK", gs.Handle(1, "PLAY Errante"));
                c = gs.GetCharacter(1)!;
                Assert.AreEqual(mapId, c.MapId, $"{code}: mesmo mapa");
                Assert.AreEqual(fx, c.X, 0.01f, $"{code}: mesmo X"); Assert.AreEqual(fz, c.Z, 0.01f, $"{code}: mesmo Z");
                Assert.AreEqual(yaw, c.Facing, 0.5f, $"{code}: mesma direção");
            }
        }
    }
}
