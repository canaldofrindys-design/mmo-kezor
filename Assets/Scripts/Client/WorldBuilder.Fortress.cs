using Kezor.Core.World;
using UnityEngine;

namespace Kezor.Client
{
    /// <summary>
    /// Fortaleza de Cinzarrubra (mapas 5 e 105) em cinza (greybox, castle-siege.md §3.3) a partir da planta do Core
    /// (<see cref="FortressLayout"/> e as caixas das muralhas do <see cref="MapDefinition"/>): chão de pedra, três muralhas, Torre do Selo
    /// com os pedestais, marcas dos pontos de renascer. Portões, estátuas e torres chegam como entidades (<c>+;S</c>). A arte final segue a
    /// art bible quando as seções 5–9 forem fechadas.
    /// Story: production/epics/cerco-ao-castelo/story-005-mapa-e-estruturas.md
    /// </summary>
    public static partial class WorldBuilder
    {
        private static void BuildFortress(Transform parent)
        {
            float c = FortressLayout.Center;
            var ground = new MeshBuilder();
            ground.Box(new Vector3(_map.Size / 2f, -0.1f, _map.Size / 2f), new Vector3(_map.Size, 0.2f, _map.Size), KezorLook.Hex("#3d3b3f"));
            // pátio de cada anel um pouco mais claro, para ler as camadas de cima
            for (int i = 0; i < FortressLayout.WallHalf.Length; i++)
            {
                float h = FortressLayout.WallHalf[i] * 2f - 3f;
                ground.Box(new Vector3(c, 0.005f + i * 0.005f, c), new Vector3(h, 0.01f, h), KezorLook.Hex(i == 0 ? "#45434a" : i == 1 ? "#4c4a51" : "#545259"));
            }
            var gm = ground.ToMesh("fortress ground");
            var ggo = KezorLook.MakeObject("Fortaleza — chão", gm, parent);
            MakeGround(ggo, gm);

            var walls = new MeshBuilder();
            var wallCol = KezorLook.Hex("#6b6a70");
            foreach (var b in _map.Boxes)
                walls.Box(new Vector3(b.X, 3f, b.Z), new Vector3(b.HX * 2f, 6f, b.HZ * 2f), wallCol);
            // Torre do Selo: base baixa (anda-se por cima) e os três pedestais
            walls.Cylinder(new Vector3(c, 0f, c), FortressLayout.ShieldRadius, FortressLayout.ShieldRadius, 0.15f, 16, KezorLook.Hex("#5a5860"));
            var (sx, sz) = FortressLayout.SealPedestal;
            walls.Cylinder(new Vector3(sx, 0.15f, sz), FortressLayout.PedestalRadius, FortressLayout.PedestalRadius * 0.85f, 0.6f, 8, KezorLook.Hex("#8a8790"));
            foreach (var (px, pz) in FortressLayout.SidePedestals)
                walls.Cylinder(new Vector3(px, 0.15f, pz), FortressLayout.PedestalRadius * 0.8f, FortressLayout.PedestalRadius * 0.7f, 0.4f, 8, KezorLook.Hex("#7a7780"));
            // pontos de renascer: defensor em azul, atacantes em vermelho (as cores finais dos lados vêm do @SIEGE SIDES, story 010)
            var (dx, dz) = FortressLayout.DefenderRespawn;
            walls.Box(new Vector3(dx, 0.03f, dz), new Vector3(3f, 0.04f, 3f), KezorLook.Glow(KezorLook.Hex("#4a7dd8"), 0.5f));
            foreach (var (ax, az) in FortressLayout.AttackerRespawns)
                walls.Box(new Vector3(ax, 0.03f, az), new Vector3(3f, 0.04f, 3f), KezorLook.Glow(KezorLook.Hex("#c8463c"), 0.5f));
            KezorLook.MakeObject("Fortaleza — muralhas", walls.ToMesh("fortress walls"), parent);
        }
    }
}
