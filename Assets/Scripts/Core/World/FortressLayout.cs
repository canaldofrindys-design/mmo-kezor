#nullable enable
namespace Kezor.Core.World
{
    /// <summary>Tipo de estrutura do cerco (o número vai no protocolo, <c>+;S;id;tipo;lado;nível</c>: os novos vão no fim).</summary>
    public enum StructureKind { Gate, Statue, Tower, LifeStone }

    /// <summary>
    /// Planta da Fortaleza de Cinzarrubra (castle-siege.md §3.3; ADR-0015 Decisão 1), em cinza até a arte final. Servidor e cliente leem
    /// os mesmos números: muralhas, portões, estátuas, torres, Torre do Selo com os 3 pedestais e os pontos de renascer de cada lado.
    /// Story: production/epics/cerco-ao-castelo/story-005-mapa-e-estruturas.md
    /// </summary>
    /// <example><code>
    /// var (x, z) = FortressLayout.Gates[0];            // portão externo
    /// bool noEscudo = FortressLayout.InShield(x, z);   // false: o escudo é só a Torre do Selo
    /// </code></example>
    public static class FortressLayout
    {
        public const float Size = 200f, Center = 100f;
        /// <summary>Meia largura das muralhas (externa, do meio, interna), do centro até a linha da muralha.</summary>
        public static readonly float[] WallHalf = { 64f, 46f, 28f };
        public const float WallHalfThickness = 1.5f, GateHalfWidth = 4f;

        /// <summary>Portões no vão sul de cada muralha, na ordem em que os atacantes passam (externo, do meio, interno).</summary>
        public static readonly (float X, float Z)[] Gates = { (Center, Center - 64f), (Center, Center - 46f), (Center, Center - 28f) };
        /// <summary>Estátuas guardiãs no pátio interno, fora do escudo.</summary>
        public static readonly (float X, float Z)[] Statues = { (Center - 13f, Center - 13f), (Center + 13f, Center - 13f), (Center - 13f, Center + 13f), (Center + 13f, Center + 13f) };
        /// <summary>Torres de guarda do lado de fora dos dois primeiros portões, uma de cada lado do vão.</summary>
        public static readonly (float X, float Z)[] Towers = { (Center - 9f, Center - 68f), (Center + 9f, Center - 68f), (Center - 9f, Center - 50f), (Center + 9f, Center - 50f) };

        /// <summary>Torre do Selo: o escudo cobre este raio enquanto houver estátua em pé (só defensores passam, story 008).</summary>
        public const float ShieldRadius = 8f;
        /// <summary>Pedestal do selo (no topo, ao centro) e os dois pedestais laterais.</summary>
        public static readonly (float X, float Z) SealPedestal = (Center, Center + 2f);
        public static readonly (float X, float Z)[] SidePedestals = { (Center - 4f, Center - 2f), (Center + 4f, Center - 2f) };
        public const float PedestalRadius = 1.2f;

        /// <summary>Renascer do lado defensor (dentro da muralha interna) e um por aliança atacante (fora, em pontos separados).</summary>
        public static readonly (float X, float Z) DefenderRespawn = (Center, Center + 20f);
        public static readonly (float X, float Z)[] AttackerRespawns = { (Center - 50f, 14f), (Center, 14f), (Center + 50f, 14f) };

        /// <summary>Raio em que um atacante vivo trava a recuperação da estátua (castle-siege.md §3.3).</summary>
        public const float StatueRegenBlockRadius = 15f;

        /// <summary>Chegada do portal do Vale e o portal de volta, no sul do mapa 5.</summary>
        public const float ArrivalX = Center, ArrivalZ = 14f, ExitPortalZ = 6f;
        /// <summary>Portal da Fortaleza no Vale (oeste, fora da muralha da vila).</summary>
        public const float ValePortalX = MapDefinition.ValeCenter - 150f, ValePortalZ = MapDefinition.ValeCenter + 14f;

        public static bool InShield(float x, float z) => MathK.Dist(x, z, Center, Center) <= ShieldRadius;

        /// <summary>Retângulo que o portão vivo fecha (o vão da muralha).</summary>
        public static ObstacleBox GateBox(int i) => new ObstacleBox(Gates[i].X, Gates[i].Z, GateHalfWidth, WallHalfThickness, 0);
    }
}
