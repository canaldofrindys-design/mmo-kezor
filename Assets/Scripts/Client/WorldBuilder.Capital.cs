using Kezor.Core.World;
using UnityEngine;

namespace Kezor.Client
{
    /// <summary>
    /// Vale v5 (mundo aberto): o Rio Cinzento com as três pontes e as luzes do castelo e do templo da capital. O leito e as pontes
    /// seguem os mesmos dados do servidor (<see cref="MapDefinition.RiverCenterX"/>, <see cref="MapDefinition.BridgeCenters"/>).
    /// </summary>
    public static partial class WorldBuilder
    {
        /// <summary>Meia largura das estradas de terra fora da cidade.</summary>
        public const float RoadHalf = 2.9f;
        /// <summary>Altura do tabuleiro das pontes e da superfície da água do rio.</summary>
        public const float DeckY = 0.4f, WaterY = -1.15f;

        /// <summary>Cava o leito do rio no terreno e aplaina o tabuleiro e os encontros das pontes.</summary>
        private static float RiverShape(float x, float z, float h)
        {
            float half = _map.RiverHalfWidth, d = Mathf.Abs(x - _map.RiverCenterX(z));
            float t = 1f - Smooth(half - 3f, half + 4f, d);              // 1 no meio do rio, 0 depois da margem
            if (t > 0f) h = Mathf.Lerp(h, -2.6f, t);
            foreach (var (bx, bz) in _map.BridgeCenters)
            {
                float ax = Mathf.Abs(x - bx), az = Mathf.Abs(z - bz);
                if (ax <= MapDefinition.BridgeHalfLength && az <= MapDefinition.BridgeHalfWidth + 0.5f) return DeckY;
                // encontros: a margem em volta das cabeceiras sobe/desce até a altura do tabuleiro
                float w = (1f - Smooth(MapDefinition.BridgeHalfLength, MapDefinition.BridgeHalfLength + 10f, ax))
                        * (1f - Smooth(MapDefinition.BridgeHalfWidth + 1f, MapDefinition.BridgeHalfWidth + 9f, az));
                if (w > 0f && t < 0.5f) h = Mathf.Lerp(h, DeckY, w * (1f - t * 2f));
            }
            return h;
        }

        /// <summary>Água do rio (faixa de malha), seixos e juncos nas margens e as pontes (Ponte5 do Blender ou procedural).</summary>
        private static void BuildRiver(Transform parent)
        {
            if (_map.RiverX0 <= 0f) return;
            float half = _map.RiverHalfWidth, step = 4f;
            var water = new MeshBuilder();
            var deep = KezorLook.Hex("#18222a"); var shallow = KezorLook.Hex("#26343a");
            var sheen = KezorLook.Glow(KezorLook.Hex("#5a7a88"), 0.12f);
            for (float z = -10f; z < _map.Size + 10f; z += step)
            {
                float z1 = z + step, a = _map.RiverCenterX(z), b = _map.RiverCenterX(z1);
                float w0 = half + 2.2f, wi = half * 0.55f;
                // margens rasas (mais claras) e o canal fundo no meio
                water.Quad(new Vector3(a - w0, WaterY, z), new Vector3(b - w0, WaterY, z1), new Vector3(b - wi, WaterY, z1), new Vector3(a - wi, WaterY, z), shallow);
                water.Quad(new Vector3(a - wi, WaterY, z), new Vector3(b - wi, WaterY, z1), new Vector3(b + wi, WaterY, z1), new Vector3(a + wi, WaterY, z), deep);
                water.Quad(new Vector3(a + wi, WaterY, z), new Vector3(b + wi, WaterY, z1), new Vector3(b + w0, WaterY, z1), new Vector3(a + w0, WaterY, z), shallow);
                // reflexo da correnteza: tiras finas e tortas que brilham de leve
                float k = Mathf.PerlinNoise(z * 0.05f, 3.1f) * 2f - 1f;
                if (((int)(z / step) & 3) != 0)
                {
                    float o = k * half * 0.5f;
                    water.Quad(new Vector3(a + o - 0.25f, WaterY + 0.02f, z + 0.6f), new Vector3(b + o - 0.25f, WaterY + 0.02f, z1 - 0.6f),
                               new Vector3(b + o + 0.25f, WaterY + 0.02f, z1 - 0.6f), new Vector3(a + o + 0.25f, WaterY + 0.02f, z + 0.6f), sheen);
                }
            }
            KezorLook.MakeObject("Rio Cinzento (água)", water.ToMesh("river"), parent);

            // margens: juncos e pedras de rio, fora das pontes
            var reed = Env("Junco"); var stone = Env("Pedra2B") ?? Env("Pedra");
            var bank = new StaticBatch();
            var rnd = new System.Random(7171);
            for (float z = 8f; z < _map.Size - 8f; z += 1.6f)
                foreach (var s in new[] { -1f, 1f })
                {
                    double roll = rnd.NextDouble();
                    float off = half + 0.4f + (float)rnd.NextDouble() * 2.8f, x = _map.RiverCenterX(z) + s * off;
                    if (_map.OnBridge(x, z) || NearBridge(x, z, 5f)) continue;
                    var p = new Vector3(x, Height(x, z) - 0.05f, z);
                    var q = Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0);
                    if (roll < 0.34 && reed != null) bank.Add(reed, p, q, Vector3.one * (0.8f + (float)rnd.NextDouble() * 0.6f), Color.white);
                    else if (roll < 0.40 && stone != null) bank.Add(stone, p, q, Vector3.one * (0.35f + (float)rnd.NextDouble() * 0.5f), new Color(0.78f, 0.8f, 0.82f));
                }
            bank.Build("Rio Cinzento (margens)", parent, occluder: false);

            var bridgePf = Env("Ponte5");
            var stoneC = KezorLook.Hex("#6a645c"); var stoneD = KezorLook.Hex("#4e4943");
            foreach (var (bx, bz) in _map.BridgeCenters)
            {
                var pos = new Vector3(bx, 0f, bz);
                if (bridgePf != null)
                {
                    var sb = new StaticBatch();
                    sb.Add(bridgePf, pos, Quaternion.identity, Vector3.one, Color.white);
                    sb.Build($"Ponte ({bx:0},{bz:0})", parent, occluder: true);
                }
                else
                {   // sem o modelo: tabuleiro de pedra, parapeitos e dois pilares
                    var mb = new MeshBuilder();
                    float L = MapDefinition.BridgeHalfLength * 2f, Wd = MapDefinition.BridgeHalfWidth * 2f;
                    mb.Box(pos + new Vector3(0, DeckY - 0.3f, 0), new Vector3(L, 0.6f, Wd + 0.6f), stoneC, stoneD);
                    foreach (var s in new[] { -1f, 1f })
                    {
                        mb.Box(pos + new Vector3(0, DeckY + 0.45f, s * (MapDefinition.BridgeHalfWidth + 0.3f)), new Vector3(L - 0.8f, 0.9f, 0.5f), stoneD);
                        mb.Box(pos + new Vector3(s * 4.5f, -1.4f, 0), new Vector3(1.6f, 3.4f, Wd + 0.4f), stoneD);
                    }
                    KezorLook.MakeObject($"Ponte ({bx:0},{bz:0})", mb.ToMesh("bridge"), parent);
                }
                foreach (var sx in new[] { -1f, 1f })
                    foreach (var sz in new[] { -1f, 1f })
                        LocalLights.Add(pos + new Vector3(sx * (MapDefinition.BridgeHalfLength - 0.8f), DeckY + 2.1f, sz * (MapDefinition.BridgeHalfWidth + 0.3f)), new Color(1f, 0.6f, 0.28f), 6.5f);
            }
        }

        private static bool NearBridge(float x, float z, float r)
        {
            foreach (var (bx, bz) in _map.BridgeCenters)
                if (Mathf.Abs(x - bx) < MapDefinition.BridgeHalfLength + r && Mathf.Abs(z - bz) < MapDefinition.BridgeHalfWidth + r) return true;
            return false;
        }

        /// <summary>Luzes dos prédios grandes da capital (braseiros da porta, janelas e rosácea), no espaço local do modelo.</summary>
        private static void CapitalLights(Transform parent, string kind, Vector3 hp, Quaternion hr, float scale)
        {
            var warm = new Color(1f, 0.56f, 0.24f);
            if (kind == "Castelo5")
            {
                foreach (var sx in new[] { -5.2f, 5.2f })
                {
                    var p = hp + hr * (new Vector3(sx, 1.9f, 9.6f) * scale);
                    LocalLights.Add(p, warm, 9f);
                    AmbientFx.Embers(parent, p, 0.25f, 6f);
                }
                LocalLights.Add(hp + hr * (new Vector3(0f, 9f, 7.4f) * scale), warm, 10f);       // janelões do salão
                foreach (var sx in new[] { -12.5f, 12.5f }) LocalLights.Add(hp + hr * (new Vector3(sx, 17f, -5f) * scale), warm, 8f);   // torres
            }
            else if (kind == "Templo5")
            {
                foreach (var sx in new[] { -5.6f, 5.6f })
                {
                    var p = hp + hr * (new Vector3(sx, 1.8f, 11.7f) * scale);
                    LocalLights.Add(p, warm, 8f);
                    AmbientFx.Embers(parent, p, 0.25f, 6f);
                }
                LocalLights.Add(hp + hr * (new Vector3(0f, 9.4f, 9.4f) * scale), new Color(1f, 0.62f, 0.3f), 11f);   // rosácea
            }
        }
    }
}
