using Kezor.Core.World;
using UnityEngine;

namespace Kezor.Client
{
    /// <summary>
    /// Brasalume v6 (<see cref="CityLayout"/>): a capital em três terraços. Este arquivo desenha o que a planta do servidor não
    /// tem modelo próprio: a muralha de fora (Muralha4), os portões (Portao4), os muros de arrimo, as escadarias, o Farol da Brasa
    /// (Farol6 do Blender, ou blocos se faltar) e os sinais dos serviços. Os prédios e as peças soltas saem de BuildTown.
    /// </summary>
    public static partial class WorldBuilder
    {
        /// <summary>Quanto um ponto da cidade (relativo à Fonte) é rua calçada, 0..1: praça, ruas dos portões, escadarias e o alto.</summary>
        private static float CityStreet(float dx, float dz)
        {
            float r = Soft(Mathf.Sqrt(dx * dx + dz * dz), CityLayout.PlazaRadius, 0.6f);
            if (dz < CityLayout.Edge12)
            {   // terraço de baixo: rua do portão sul até a escadaria e a rua dos portões leste e oeste
                r = Mathf.Max(r, Soft(Mathf.Abs(dx), CityLayout.GateHalf + 0.4f));
                r = Mathf.Max(r, Soft(Mathf.Abs(dz - CityLayout.SideGateZ), CityLayout.GateHalf + 0.4f));
            }
            else if (dz < CityLayout.Edge23)
                r = Mathf.Max(r, Soft(Mathf.Abs(dx), dz < 0f ? CityLayout.Stair1Half - 0.6f : CityLayout.Stair2Half));   // da praça às escadarias
            else r = Mathf.Max(r, 0.85f);   // o terraço do Farol é todo de lajes
            return r;
        }

        /// <summary>O morro do Farol: o relevo sobe atrás e dos lados da cidade e fica plano no sul, onde se chega.</summary>
        private static float CityHill(float dx, float dz)
        {
            float a = dx / 85f, b = (dz - 45f) / 60f;
            return 14f * Mathf.Exp(-(a * a + b * b)) * Smooth(-25f, 5f, dz);
        }

        private static void BuildCity(Transform parent)
        {
            float cx = _map.SafeX, cz = _map.SafeZ, ws = MapDefinition.WallScale;
            var stone = KezorLook.Hex("#544e47"); var stoneTop = KezorLook.Hex("#6a635a"); var stoneDark = KezorLook.Hex("#423d38");
            var warm = new Color(1f, 0.58f, 0.26f);
            var wallPf = Env("Muralha4"); var ivyPf = Env("Muralha4Hera") ?? wallPf; var gatePf = Env("Portao4");
            var outer = new StaticBatch();
            var mb = new MeshBuilder();

            // ---- muralha de fora (Muralha4 esticado em trechos de ~8 m) e muros de arrimo dos terraços (blocos de pedra)
            int seg = 0;
            foreach (var w in CityLayout.Walls)
            {
                float x0 = cx + w.X0, z0 = cz + w.Z0, x1 = cx + w.X1, z1 = cz + w.Z1;
                bool horizontal = Mathf.Abs(z1 - z0) < 0.01f;
                float len = horizontal ? Mathf.Abs(x1 - x0) : Mathf.Abs(z1 - z0);
                if (len < 0.5f) continue;
                if (w.Outer && wallPf != null)
                {
                    float nx = horizontal ? 0f : Mathf.Sign(w.X0), nz = horizontal ? Mathf.Sign(w.Z0) : 0f;   // para fora da cidade
                    var rot = Quaternion.Euler(0, MapDefinition.YawTo(nx, nz), 0);
                    int n = Mathf.Max(1, Mathf.RoundToInt(len / (8f * ws)));
                    float part = len / n;
                    for (int i = 0; i < n; i++, seg++)
                    {
                        float t = (i + 0.5f) / n;
                        var p = new Vector3(Mathf.Lerp(x0, x1, t), w.Bottom - 0.4f, Mathf.Lerp(z0, z1, t));
                        outer.Add(seg % 3 == 1 ? ivyPf! : wallPf, Matrix4x4.TRS(p, rot, new Vector3(part / 8f * 1.02f, ws, ws)), Color.white);
                    }
                    continue;
                }
                float th = w.HalfThickness * 2f, hgt = w.Top - w.Bottom + 1.5f;
                var c = new Vector3((x0 + x1) / 2f, w.Bottom - 1.5f + hgt / 2f, (z0 + z1) / 2f);
                var size = horizontal ? new Vector3(len + th, hgt, th) : new Vector3(th, hgt, len + th);
                mb.Box(c, size, stone, stoneTop);
                // capa saliente e ameias baixas no alto do muro
                var capSize = horizontal ? new Vector3(len + th + 0.3f, 0.35f, th + 0.3f) : new Vector3(th + 0.3f, 0.35f, len + th + 0.3f);
                mb.Box(new Vector3(c.x, w.Top - 0.05f, c.z), capSize, stoneTop);
                int merlons = Mathf.FloorToInt(len / 2.4f);
                for (int i = 0; i < merlons; i++)
                {
                    float t = (i + 0.5f) / merlons;
                    var mp = new Vector3(Mathf.Lerp(x0, x1, t), w.Top + 0.45f, Mathf.Lerp(z0, z1, t));
                    mb.Box(mp, horizontal ? new Vector3(1.1f, 0.7f, th) : new Vector3(th, 0.7f, 1.1f), stoneTop);
                }
            }

            // ---- portões: Portao4 no vão da muralha, braseiros de fora e a luz da passagem
            foreach (var (gx, gz, ox, oz) in CityLayout.Gates)
            {
                var gp = new Vector3(cx + gx, -0.4f, cz + gz);
                var rot = Quaternion.Euler(0, MapDefinition.YawTo(ox, oz), 0);
                if (gatePf != null) outer.Add(gatePf, Matrix4x4.TRS(gp, rot, Vector3.one * ws), Color.white);
                LocalLights.Add(gp + new Vector3(ox, 0, oz) * 4.8f * ws + Vector3.up * 2.2f * ws, warm, 11f);
                LocalLights.Add(gp + Vector3.up * (CityLayout.H1 + 3f), warm, 8f);
            }
            outer.Build("Brasalume (muralha e portões)", parent, occluder: true);

            // ---- escadarias: degraus de pedra por cima da rampa do terreno, entre os muros laterais
            void Stairs(float half, float zFrom, float zTo, float hFrom, float hTo, int steps)
            {
                float d = (zTo - zFrom) / steps, wdt = (half - CityLayout.RetainHalfThickness) * 2f;
                for (int i = 0; i < steps; i++)
                {
                    float top = hFrom + (hTo - hFrom) * (i + 1) / steps;
                    float bottom = hFrom - 0.6f;
                    mb.Box(new Vector3(cx, (top + bottom) / 2f, cz + zFrom + d * (i + 0.5f)), new Vector3(wdt, top - bottom, d + 0.02f), stoneDark, stoneTop);
                }
            }
            Stairs(CityLayout.Stair1Half, CityLayout.Stair1Z, CityLayout.Edge12, CityLayout.H1, CityLayout.H2, 16);
            Stairs(CityLayout.Stair2Half, CityLayout.Stair2Z, CityLayout.Edge23, CityLayout.H2, CityLayout.H3, 20);
            // arcos no alto das escadarias: emolduram o Farol para quem sobe
            void Arch(float z, float half, float baseY, float h)
            {
                foreach (var s in new[] { -1f, 1f }) mb.Box(new Vector3(cx + s * (half + 0.6f), baseY + h / 2f, cz + z), new Vector3(1.4f, h, 1.4f), stone, stoneTop);
                mb.Box(new Vector3(cx, baseY + h + 0.7f, cz + z), new Vector3(half * 2f + 2.6f, 1.4f, 1.6f), stone, stoneTop);
            }
            Arch(CityLayout.Edge12 + 0.8f, CityLayout.Stair1Half, CityLayout.H2, 6.5f);
            Arch(CityLayout.Edge23 + 0.8f, CityLayout.Stair2Half, CityLayout.H3, 5.5f);

            // ---- sinal da casa de câmbio: uma balança de pé na frente da casa (a loja tem as barracas, a forja a chaminé acesa)
            foreach (var h in _map.Houses)
            {
                if (h.Kind != "Casa4B" || h.Z - cz < CityLayout.Edge12 || h.Z - cz >= CityLayout.Edge23) continue;
                var hr = Quaternion.Euler(0, h.Yaw, 0);
                float hz = MapDefinition.HouseFootprint(h.Kind)[0].HZ * h.Scale;
                var p = new Vector3(h.X, Height(h.X, h.Z), h.Z) + hr * new Vector3(2.2f, 0f, hz + 1.6f);
                var wood = KezorLook.Hex("#4a3627"); var brass = KezorLook.Hex("#8a7448");
                mb.Box(p + Vector3.up * 1.9f, new Vector3(0.25f, 3.8f, 0.25f), wood);
                var across = hr * Vector3.right;
                mb.Box(p + Vector3.up * 3.75f, new Vector3(Mathf.Abs(across.x) * 2.4f + 0.2f, 0.16f, Mathf.Abs(across.z) * 2.4f + 0.2f), brass);
                foreach (var s in new[] { -1f, 1f }) mb.Box(p + across * (s * 1.15f) + Vector3.up * 3.05f, new Vector3(0.75f, 0.1f, 0.75f), brass);
                LocalLights.Add(p + Vector3.up * 3.2f, warm, 5f);
            }
            KezorLook.MakeObject("Brasalume (muros, escadarias e sinais)", mb.ToMesh("brasalume"), parent, occluder: true);

            BuildBeacon(parent, new Vector3(cx, CityLayout.H3, cz + CityLayout.BeaconZ));
        }

        /// <summary>Farol da Brasa: o marco da cidade, visto de todo o Vale. Modelo Farol6 (Blender) ou uma torre de blocos.</summary>
        private static void BuildBeacon(Transform parent, Vector3 basePos)
        {
            var warm = new Color(1f, 0.55f, 0.22f);
            float top;
            var pf = Env("Farol6");
            if (pf != null)
            {
                var sb = new StaticBatch();
                sb.Add(pf, basePos, Quaternion.Euler(0f, 180f, 0f), Vector3.one, Color.white);   // porta virada para a praça (sul)
                sb.Build("Farol da Brasa", parent, occluder: true);
                top = 41f;   // altura da brasa no modelo (kezor_farol6.py)
            }
            else
            {
                var mb = new MeshBuilder();
                var stone = KezorLook.Hex("#544e47"); var stoneTop = KezorLook.Hex("#6a635a"); var slate = KezorLook.Hex("#2c2f36");
                mb.Box(basePos + Vector3.up * 4.5f, new Vector3(CityLayout.BeaconHalf * 2f, 9f, CityLayout.BeaconHalf * 2f), stone, stoneTop);
                float y = 9f;
                for (int i = 0; i < 6; i++)
                {
                    float w = Mathf.Lerp(7.4f, 5.2f, i / 5f);
                    mb.Box(basePos + Vector3.up * (y + 2.6f), new Vector3(w, 5.2f, w), stone, stoneTop);
                    y += 5.2f;
                }
                foreach (var sx in new[] { -1f, 1f })
                    foreach (var sz in new[] { -1f, 1f })
                        mb.Box(basePos + new Vector3(sx * 2.4f, y + 2f, sz * 2.4f), new Vector3(0.6f, 4f, 0.6f), stone);
                mb.Box(basePos + Vector3.up * (y + 1.6f), new Vector3(2.6f, 2.2f, 2.6f), KezorLook.Glow(KezorLook.Hex("#ff5a1a")));
                mb.Box(basePos + Vector3.up * (y + 4.4f), new Vector3(6.4f, 0.8f, 6.4f), slate);
                mb.Box(basePos + Vector3.up * (y + 6.2f), new Vector3(3.6f, 2.8f, 3.6f), slate);
                KezorLook.MakeObject("Farol da Brasa", mb.ToMesh("farol"), parent, occluder: true);
                top = y + 1.6f;
            }
            var flame = basePos + Vector3.up * top;
            LocalLights.Add(flame, warm, 46f);
            LocalLights.Add(basePos + Vector3.up * 10f, warm, 12f);
            AmbientFx.Embers(parent, flame, 1.2f, 10f);
        }
    }
}
