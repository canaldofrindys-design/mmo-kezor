// Guia de arte (design/art/art-bible.md, seções 3 e 5): proporção dos heróis dentro do esqueleto atual.
namespace Kezor.Core.Visual
{
    /// <summary>Parte do herói que uma malha acompanha; decide qual ajuste de proporção ela recebe.</summary>
    public enum HeroPart
    {
        /// <summary>Não muda (tronco, armas, escudos, asas, montaria).</summary>
        None,
        /// <summary>Cabeça e elmo: encolhem em volta do pescoço.</summary>
        Head,
        /// <summary>Braço e luva: afinam do ombro até o pulso.</summary>
        Arm,
        /// <summary>Perna, calça e bota: afinam do quadril até o tornozelo.</summary>
        Leg,
        /// <summary>Peitoral da armadura: as ombreiras vão para fora e para cima.</summary>
        Shoulder,
    }

    /// <summary>
    /// Ajuste de proporção do herói aplicado na malha, sem mexer nos ossos nem nas animações: cabeça menor (o herói lê
    /// mais perto de 7 cabeças), braços e pernas afinando até a ponta (sai o "cano" reto) e ombreiras mais largas
    /// (silhueta larga no topo). Coordenadas no esqueleto do Blender (kezor_anim.BONES): x para a esquerda, y para a
    /// frente ou para trás, z para cima, em metros. Os mesmos números valem para todo corpo e toda peça de set, para
    /// qualquer peça continuar servindo em qualquer classe. Mesma conta de Art/scripts/kezor_proporcao.py.
    /// </summary>
    /// <example><code>var (x, y, z) = HeroProportion.Default.Apply(HeroPart.Arm, 0.36f, 0.02f, 0.75f);</code></example>
    public sealed class HeroProportion
    {
        /// <summary>Altura do pescoço (pivô da cabeça).</summary>
        public const float NeckZ = 1.47f;
        /// <summary>Eixo do braço: x do osso, alto (ombro) e baixo (ponta da mão).</summary>
        public const float ArmX = 0.31f, ArmTop = 1.40f, ArmBottom = 0.70f;
        /// <summary>Eixo da perna: x do osso, alto (quadril) e baixo (sola).</summary>
        public const float LegX = 0.12f, LegTop = 0.92f, LegBottom = 0.03f;
        /// <summary>Onde começa a ombreira: distância do centro e altura (com 0,1 m de transição suave).</summary>
        public const float ShoulderFromX = 0.2f, ShoulderFromZ = 1.22f, ShoulderRamp = 0.1f;

        /// <summary>Escala da cabeça e do elmo (1 = como no Blender).</summary>
        public float Head { get; set; } = 0.87f;
        /// <summary>Largura do braço no pulso em relação ao ombro.</summary>
        public float ArmEnd { get; set; } = 0.85f;
        /// <summary>Largura da perna no tornozelo em relação ao quadril.</summary>
        public float LegEnd { get; set; } = 0.86f;
        /// <summary>Quanto a ombreira vai para fora, em metros.</summary>
        public float ShoulderOut { get; set; } = 0.03f;
        /// <summary>Quanto a ombreira sobe, em metros.</summary>
        public float ShoulderUp { get; set; } = 0.015f;

        /// <summary>Valores do guia de arte.</summary>
        public static readonly HeroProportion Default = new HeroProportion();

        /// <summary>Sem ajuste nenhum (para comparar com o modelo original).</summary>
        public static readonly HeroProportion Off = new HeroProportion { Head = 1f, ArmEnd = 1f, LegEnd = 1f, ShoulderOut = 0f, ShoulderUp = 0f };

        /// <summary>Posição nova de um vértice da parte <paramref name="part"/>.</summary>
        public (float x, float y, float z) Apply(HeroPart part, float x, float y, float z)
        {
            switch (part)
            {
                case HeroPart.Head:
                    return (x * Head, y * Head, NeckZ + (z - NeckZ) * Head);
                case HeroPart.Arm:
                    return Taper(x, y, z, ArmX, ArmTop, ArmBottom, ArmEnd);
                case HeroPart.Leg:
                    return Taper(x, y, z, LegX, LegTop, LegBottom, LegEnd);
                case HeroPart.Shoulder:
                {
                    float ax = x < 0 ? -x : x;
                    if (ax < ShoulderFromX || z < ShoulderFromZ) return (x, y, z);
                    float p = Clamp01((ax - ShoulderFromX) / ShoulderRamp) * Clamp01((z - ShoulderFromZ) / ShoulderRamp);
                    return (x + (x > 0 ? ShoulderOut : -ShoulderOut) * p, y, z + ShoulderUp * p);
                }
                default:
                    return (x, y, z);
            }
        }

        /// <summary>Afina em volta do eixo do membro: 1 no alto, <paramref name="end"/> embaixo; a altura não muda.</summary>
        private static (float, float, float) Taper(float x, float y, float z, float axisX, float top, float bottom, float end)
        {
            float ax = x >= 0 ? axisX : -axisX;
            float t = Clamp01((top - z) / (top - bottom));
            float k = 1f + (end - 1f) * t;
            return (ax + (x - ax) * k, y * k, z);
        }

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }
}
