using Kezor.Core.Visual;
using Kezor.Core.World;
using UnityEngine;

namespace Kezor.Client
{
    /// <summary>
    /// Fortaleza de Cinzarrubra (mapas 5 e 105; castle-siege.md §3.3 e art bible §6) a partir da planta do Core
    /// (<see cref="FortressLayout"/> e as caixas das muralhas do <see cref="MapDefinition"/>): chão de cinza e terra queimada com o caminho
    /// dos portões, três muralhas de pedra cinza-avermelhada com ameias e torreões nos cantos, braseiros e estandartes junto dos vãos,
    /// Torre do Selo com os pedestais e marcas dos pontos de renascer. Portões, estátuas e torres de guarda chegam como entidades
    /// (<c>+;S</c>). Cores do grupo <c>fortaleza_cinzarrubra</c> da paleta; nada aqui muda a colisão (só a altura acima das muralhas).
    /// Story: production/epics/cerco-ao-castelo/story-005-mapa-e-estruturas.md
    /// </summary>
    public static partial class WorldBuilder
    {
        private const float FortressWallHeight = 6f;

        private static void BuildFortress(Transform parent)
        {
            float c = FortressLayout.Center;
            var rnd = new System.Random(505);
            var groundA = KezorLook.Hex(KezorPalette.FortalezaCinzarrubra.Chao[0]);
            var groundB = KezorLook.Hex(KezorPalette.FortalezaCinzarrubra.Chao[1]);
            var ash = KezorLook.Hex(KezorPalette.FortalezaCinzarrubra.Cinza);
            var path = KezorLook.Hex(KezorPalette.FortalezaCinzarrubra.Caminho);
            var wallA = KezorLook.Hex(KezorPalette.FortalezaCinzarrubra.Muralha[0]);
            var wallB = KezorLook.Hex(KezorPalette.FortalezaCinzarrubra.Muralha[1]);
            var wallC = KezorLook.Hex(KezorPalette.FortalezaCinzarrubra.Muralha[2]);
            var iron = KezorLook.Hex(KezorPalette.FortalezaCinzarrubra.Ferro);
            var ember = KezorLook.Hex(KezorPalette.FortalezaCinzarrubra.Brasa);
            var banner = KezorLook.Hex(KezorPalette.FortalezaCinzarrubra.Estandarte);

            // chão: base escura, pátios um degrau mais claros por anel (lê as camadas de cima), manchas de cinza e o caminho dos portões
            var ground = new MeshBuilder();
            ground.Box(new Vector3(_map.Size / 2f, -0.1f, _map.Size / 2f), new Vector3(_map.Size, 0.2f, _map.Size), groundA);
            for (int i = 0; i < FortressLayout.WallHalf.Length; i++)
            {
                float h = FortressLayout.WallHalf[i] * 2f - 3f;
                ground.Box(new Vector3(c, 0.005f + i * 0.005f, c), new Vector3(h, 0.01f, h), Color.Lerp(groundA, groundB, (i + 1) / 3f));
            }
            for (int k = 0; k < 70; k++)
            {   // manchas de cinza (onde o cerco já queimou), fora do caminho dos portões
                float x = (float)rnd.NextDouble() * _map.Size, z = (float)rnd.NextDouble() * _map.Size;
                if (Mathf.Abs(x - c) < FortressLayout.GateHalfWidth + 2f && z < c) continue;
                float s = 2f + (float)rnd.NextDouble() * 5f;
                ground.SetTRS(new Vector3(x, 0.022f, z), Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0), Vector3.one);
                ground.Box(Vector3.zero, new Vector3(s, 0.01f, s * 0.6f), Color.Lerp(groundB, ash, 0.35f + 0.3f * (float)rnd.NextDouble()));
                ground.ResetMatrix();
            }
            ground.Box(new Vector3(c, 0.03f, (FortressLayout.ExitPortalZ + c) / 2f), new Vector3(FortressLayout.GateHalfWidth * 2f - 1f, 0.01f, c - FortressLayout.ExitPortalZ), path);
            var gm = ground.ToMesh("fortress ground");
            var ggo = KezorLook.MakeObject("Fortaleza — chão", gm, parent);
            MakeGround(ggo, gm);

            var walls = new MeshBuilder();
            // muralhas: com o segmento de muralha do Blender (o mesmo da vila, Muralha4: 8 × 2,6 × 7,2 m, lado de fora = frente),
            // cada caixa do servidor vira segmentos esticados até a ponta, mais grossos (3 m) e mais baixos (6 m), puxados para
            // o cinza-avermelhado de Cinzarrubra, com a face de fora virada para longe do centro. Sem o FBX: caixa e ameias.
            var segPf = Env("Muralha4"); var segIvy = Env("Muralha4Hera") ?? segPf;
            var wallTint = new Color(1.06f, 0.9f, 0.86f);
            int n = 0;
            foreach (var b in _map.Boxes)
            {
                if (segPf != null)
                {
                    bool along = b.HX > b.HZ;
                    float L = along ? b.HX * 2f : b.HZ * 2f, thick = along ? b.HZ * 2f : b.HX * 2f;
                    var outward = along ? new Vector3(0f, 0f, Mathf.Sign(b.Z - c)) : new Vector3(Mathf.Sign(b.X - c), 0f, 0f);
                    var rot = Quaternion.LookRotation(outward);
                    var axis = along ? Vector3.right : Vector3.forward;
                    int segs = Mathf.Max(1, Mathf.RoundToInt(L / 8f));
                    float segLen = L / segs;
                    var batch = new StaticBatch();
                    for (int i = 0; i < segs; i++)
                    {
                        var p = new Vector3(b.X, 0f, b.Z) + axis * (-L / 2f + (i + 0.5f) * segLen);
                        var pf = (i + n) % 4 == 2 ? segIvy! : segPf;
                        batch.Add(pf, Matrix4x4.TRS(p, rot, new Vector3(segLen / 8f * 1.02f, FortressWallHeight / 7.2f, thick / 2.6f)), wallTint);
                    }
                    batch.Build($"Fortaleza — muralha {n++} (Blender)", parent, occluder: true);
                    continue;
                }
                var body = (n++ & 1) == 0 ? wallA : wallB;
                walls.Box(new Vector3(b.X, FortressWallHeight / 2f, b.Z), new Vector3(b.HX * 2f, FortressWallHeight, b.HZ * 2f), body, wallB);
                bool alongX = b.HX > b.HZ;
                float len = alongX ? b.HX * 2f : b.HZ * 2f;
                int merlons = Mathf.Max(1, Mathf.FloorToInt(len / 2.4f));
                for (int m = 0; m < merlons; m++)
                {
                    float t = -len / 2f + (m + 0.5f) * len / merlons;
                    var p = alongX ? new Vector3(b.X + t, FortressWallHeight + 0.45f, b.Z) : new Vector3(b.X, FortressWallHeight + 0.45f, b.Z + t);
                    var size = alongX ? new Vector3(1.2f, 0.9f, b.HZ * 2f) : new Vector3(b.HX * 2f, 0.9f, 1.2f);
                    walls.Box(p, size, (m & 1) == 0 ? wallB : wallC, wallC);
                }
            }
            // torreões nos quatro cantos de cada muralha (no próprio canto da caixa, sem avançar no pátio)
            // (modelo do Blender, kezor_torreao.py: raio 1,7 m e corpo de 8 m, as mesmas medidas do cilindro com cone)
            float r = FortressLayout.WallHalfThickness + 0.2f;
            var turret = Env("TorreaoFortaleza");
            var turrets = new StaticBatch();
            int ti = 0;
            foreach (var h in FortressLayout.WallHalf)
                foreach (var (sx, sz) in new[] { (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) })
                {
                    var p = new Vector3(c + sx * h, 0f, c + sz * h);
                    if (turret != null)
                    {   // seteiras viradas para fora, cada torreão um pouco girado para não repetir os blocos
                        turrets.Add(turret, p, Quaternion.LookRotation(new Vector3(sx, 0f, sz)) * Quaternion.Euler(0, (ti++ % 3) * 13f, 0), Vector3.one, Color.white);
                        continue;
                    }
                    walls.Cylinder(p, r, r * 0.92f, FortressWallHeight + 2f, 8, wallA, wallC);
                    walls.Cone(p + Vector3.up * (FortressWallHeight + 2f), r * 1.15f, 2.2f, 8, iron);
                }
            turrets.Build("Fortaleza — torreões (Blender)", parent, occluder: true);
            // vão de cada portão: braseiro de ferro no alto da muralha, de cada lado, e estandarte pendurado para fora
            for (int i = 0; i < FortressLayout.Gates.Length; i++)
            {
                var (gx, gz) = FortressLayout.Gates[i];
                foreach (float side in new[] { -1f, 1f })
                {
                    var top = new Vector3(gx + side * (FortressLayout.GateHalfWidth + 1.4f), FortressWallHeight, gz);
                    if (!PlaceModel("Environment/BraseiroMuralha", "Braseiro da muralha", parent, top, Quaternion.Euler(0, side * 30f, 0)))
                    {
                        walls.Cylinder(top, 0.55f, 0.75f, 0.5f, 7, iron);
                        walls.Cone(top + Vector3.up * 0.5f, 0.5f, 0.9f, 6, KezorLook.Glow(ember, 0.85f));
                    }
                    // estandarte do Blender: pivô no varão (topo), pano de 3,6 m para baixo, frente bordada virada para fora (-Z)
                    if (!PlaceModel("Environment/EstandarteMuralha", "Estandarte da muralha", parent,
                            new Vector3(top.x, FortressWallHeight - 0.4f, gz - FortressLayout.WallHalfThickness - 0.12f), Quaternion.Euler(0, 180f, 0)))
                        walls.Box(new Vector3(top.x, FortressWallHeight - 2.2f, gz - FortressLayout.WallHalfThickness - 0.06f), new Vector3(1.4f, 3.6f, 0.08f), banner);
                    LocalLights.Add(top + Vector3.up * 1.6f, ember, i == 0 ? 10f : 8f);
                }
            }
            // Torre do Selo: base baixa (anda-se por cima) e os três pedestais; brasa contida no anel do escudo
            walls.Cylinder(new Vector3(c, 0f, c), FortressLayout.ShieldRadius, FortressLayout.ShieldRadius, 0.15f, 16, wallB, wallC);
            walls.Ring(new Vector3(c, 0.16f, c), FortressLayout.ShieldRadius - 0.45f, FortressLayout.ShieldRadius - 0.2f, 32, KezorLook.Glow(ember, 0.35f));
            var (px0, pz0) = FortressLayout.SealPedestal;
            // pedestal do selo do Blender (raio 1,2 m = PedestalRadius): garras de ferro segurando o disco de basalto com a torre em brasa
            if (!PlaceModel("Environment/PedestalSelo", "Pedestal do Selo", parent, new Vector3(px0, 0.15f, pz0), Quaternion.LookRotation(Vector3.back)))
                walls.Cylinder(new Vector3(px0, 0.15f, pz0), FortressLayout.PedestalRadius, FortressLayout.PedestalRadius * 0.85f, 0.6f, 8, wallC, wallC);
            foreach (var (px, pz) in FortressLayout.SidePedestals)
                walls.Cylinder(new Vector3(px, 0.15f, pz), FortressLayout.PedestalRadius * 0.8f, FortressLayout.PedestalRadius * 0.7f, 0.4f, 8, wallB, wallC);
            LocalLights.Add(new Vector3(c, 2f, c), ember, 9f);
            // pontos de renascer: defensor em azul, atacantes em vermelho (as cores finais dos lados vêm do @SIEGE SIDES, story 010)
            var (dx, dz) = FortressLayout.DefenderRespawn;
            walls.Box(new Vector3(dx, 0.03f, dz), new Vector3(3f, 0.04f, 3f), KezorLook.Glow(KezorLook.Hex(UI.SiegeIcons.Palette[0]), 0.5f));
            foreach (var (ax, az) in FortressLayout.AttackerRespawns)
                walls.Box(new Vector3(ax, 0.03f, az), new Vector3(3f, 0.04f, 3f), KezorLook.Glow(KezorLook.Hex(UI.SiegeIcons.Palette[1]), 0.5f));
            // entulho em grupos encostado no lado de fora da muralha externa (art bible §6: nada solto no caminho). Com o FBX do
            // Blender (kezor_restos_cerco.py: alvenaria derrubada com ameia tombada, viga queimada e brasa) são 1 a 2 montes por
            // grupo, tingidos para o tom da muralha; sem ele, os icosaedros de antes.
            float outer = FortressLayout.WallHalf[0] + FortressLayout.WallHalfThickness + 1.5f;
            var rubblePf = Env("EntulhoCerco");
            var debris = new StaticBatch();
            for (int g = 0; g < 10; g++)
            {
                float a = (g * 36f + 18f) * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float scale = outer / Mathf.Max(Mathf.Abs(dir.x), Mathf.Abs(dir.y));
                var center = new Vector3(c + dir.x * scale, 0f, c + dir.y * scale);
                if (center.z < c && Mathf.Abs(center.x - c) < 14f) continue;   // longe do caminho dos portões
                if (rubblePf != null)
                {
                    int heaps = 1 + rnd.Next(2);
                    for (int k = 0; k < heaps; k++)
                    {
                        var off = new Vector3(((float)rnd.NextDouble() - 0.5f) * 2.4f, 0f, ((float)rnd.NextDouble() - 0.5f) * 2.4f);
                        float s = 0.85f + (float)rnd.NextDouble() * 0.45f;
                        var tint = Color.Lerp(Color.white, (k & 1) == 0 ? wallA * 1.5f : wallB * 1.35f, 0.45f);
                        debris.Add(rubblePf, center + off, Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0), new Vector3(s, s * 0.9f, s), tint);
                    }
                    continue;
                }
                int pieces = 3 + rnd.Next(4);
                for (int k = 0; k < pieces; k++)
                {
                    var off = new Vector3(((float)rnd.NextDouble() - 0.5f) * 3f, 0f, ((float)rnd.NextDouble() - 0.5f) * 3f);
                    float s = 0.35f + (float)rnd.NextDouble() * 0.5f;
                    walls.Ico(center + off + Vector3.up * s * 0.5f, new Vector3(s, s * 0.7f, s), (k & 1) == 0 ? wallA : wallB, 0.25f, g * 10 + k, ash);
                }
            }
            // catapultas dos atacantes derrubadas no campo de fora (do lado dos portões, entre a muralha e os pontos de renascer,
            // e uma em cada flanco), com o braço partido apontando para a muralha
            var catapult = Env("CatapultaQuebrada");
            if (catapult != null)
                foreach (var (cx, cz, yaw) in new[] { (c - 30f, 24f, 20f), (c + 33f, 22f, -35f), (c - 82f, c - 22f, 100f), (c + 80f, c + 30f, -110f) })
                {
                    debris.Add(catapult, new Vector3(cx, 0f, cz), Quaternion.Euler(0, yaw, 0), Vector3.one * 1.1f, Color.white);
                    LocalLights.Add(new Vector3(cx, 1.2f, cz), ember, 4f);   // brasa ainda acesa no chassi
                }
            // suportes de armas no pátio do defensor (atrás do renascer, de frente para ele) e restos de luta perto dos portões
            // (kezor_armas.py), longe do caminho reto dos portões
            var rack = Env("SuporteArmas"); var fallen = Env("ArmasCaidas");
            if (rack != null)
            {
                var (rx, rz) = FortressLayout.DefenderRespawn;
                foreach (float side in new[] { -1f, 1f })
                    debris.Add(rack, new Vector3(rx + side * 5f, 0f, rz + 3.5f), Quaternion.Euler(0, 180f + side * 12f, 0), Vector3.one, Color.white);
            }
            if (fallen != null)
                foreach (var (fx, fz, yaw) in new[] { (c - 15f, c - 71f, 30f), (c + 14f, c - 72f, 200f), (c - 17f, c - 39f, 110f), (c + 18f, c - 37f, 290f),
                                                       (c - 11f, c - 22f, 60f), (c + 12f, c - 21f, 160f) })
                    debris.Add(fallen, new Vector3(fx, 0f, fz), Quaternion.Euler(0, yaw, 0), Vector3.one * 1.1f, Color.white);
            // provisões do defensor: barris e caixotes (os da vila, puxados para o cinza da Fortaleza) junto aos suportes de armas e
            // por dentro dos portões do meio e de dentro, encostados na muralha, fora do caminho reto
            var barrels = Env("Barris4"); var crates = Env("Caixotes4");
            var supplyTint = new Color(0.82f, 0.78f, 0.76f);
            foreach (var (sx, sz, yaw, crate) in new[] { (c - 9f, c + 24.5f, 15f, false), (c + 9f, c + 24.5f, -20f, true), (c - 10f, c - 43.2f, 0f, true),
                                                          (c + 11f, c - 43.4f, 80f, false), (c - 9.5f, c - 25.2f, 90f, false), (c + 9.5f, c - 25.3f, 0f, true) })
            {
                var pf = crate ? crates : barrels;
                if (pf != null) debris.Add(pf, new Vector3(sx, 0f, sz), Quaternion.Euler(0, yaw, 0), Vector3.one, supplyTint);
            }
            debris.Build("Fortaleza — restos do cerco (Blender)", parent);
            KezorLook.MakeObject("Fortaleza — muralhas", walls.ToMesh("fortress walls"), parent, occluder: true);
        }

        /// <summary>
        /// Peça de cenário feita no Blender, posta numa posição e rotação do mapa. Devolve false se o FBX faltar (o chamador desenha
        /// a versão procedural).
        /// </summary>
        private static bool PlaceModel(string path, string label, Transform parent, Vector3 pos, Quaternion rot)
        {
            var go = ModelLibrary.Instantiate(path, label, parent);
            if (go == null) return false;
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            return true;
        }
    }
}
