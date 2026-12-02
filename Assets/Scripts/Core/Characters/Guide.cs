// Guia da primeira hora (design/gdd/first-hour-guide.md): uma fila de passos curtos que o servidor confere sozinho, do primeiro
// passo fora da vila até o nível 20. Cada passo cumprido dá um prêmio pequeno e mostra o próximo. Herói antigo (save sem "guide")
// começa com o guia já concluído.
using System;

namespace Kezor.Core.Characters
{
    /// <summary>O que o jogador fez e o guia confere.</summary>
    public enum GuideSignal { LeftTown, Kill, PointsSpent, Equipped, PotionUsed, SkillUsed, Bought, Level }

    /// <summary>Um passo do guia: o texto mostrado, o sinal que conta, quantas vezes (ou o nível, para <see cref="GuideSignal.Level"/>) e o prêmio.</summary>
    public sealed class GuideStep
    {
        public string Text = "";
        public GuideSignal Signal;
        public int Count = 1;
        public long Gold;
        /// <summary>Item do prêmio (0 = nenhum) e quantidade.</summary>
        public int ItemId, ItemQty;
    }

    /// <summary>Os passos do guia, na ordem. Números e textos vêm do GDD (Tuning Knobs).</summary>
    public static class GuideCatalog
    {
        private const int HealthPotionId = 2000, ManaPotionId = 2002;   // Poção Rubra e Poção Cerúlea (ItemDatabase)

        public static readonly GuideStep[] Steps =
        {
            new GuideStep { Signal = GuideSignal.LeftTown, Text = "Clique no chão para andar. Saia da vila pelo portão sul, em frente à Fonte.", Gold = 500 },
            new GuideStep { Signal = GuideSignal.Kill, Count = 3, Text = "Clique num monstro para atacar. Derrote 3 Lodos, fora do portão sul (eles não atacam primeiro).", Gold = 1_000, ItemId = HealthPotionId, ItemQty = 10 },
            new GuideStep { Signal = GuideSignal.PointsSpent, Text = "Você tem pontos para distribuir: aperte C e clique no + de um atributo.", Gold = 1_000 },
            new GuideStep { Signal = GuideSignal.SkillUsed, Text = "Use a sua skill: aperte 1 com um monstro na mira (ou clique com o botão direito).", Gold = 1_500, ItemId = ManaPotionId, ItemQty = 10 },
            new GuideStep { Signal = GuideSignal.PotionUsed, Text = "Quando a vida baixar, aperte Q para beber uma poção.", Gold = 1_500 },
            new GuideStep { Signal = GuideSignal.Equipped, Text = "Equipe um item: pegue o que os monstros deixam (clique nele) ou compre Luvas de Couro com a Mercadora Tália. Aperte I e clique duas vezes no item.", Gold = 2_000 },
            new GuideStep { Signal = GuideSignal.Level, Count = 6, Text = "Continue caçando até o nível 6. Os Lobos Cinzentos, ao norte, dão mais experiência que os lodos.", Gold = 3_000, ItemId = HealthPotionId, ItemQty = 20 },
            new GuideStep { Signal = GuideSignal.Bought, Text = "Volte à vila e compre com a Mercadora Tália, no largo do mercado: ela vende poções e os pergaminhos de skill da sua classe.", Gold = 3_000 },
            new GuideStep { Signal = GuideSignal.Level, Count = 12, Text = "Chegue ao nível 12. As Aranhas Tecelãs ficam a noroeste e a sudeste, mais longe da vila; vá com cuidado.", Gold = 6_000 },
            new GuideStep { Signal = GuideSignal.Level, Count = 20, Text = "Chegue ao nível 20. Toda hora cheia começa a Invasão das Cinzas na vila: vale entrar.", Gold = 15_000, ItemId = HealthPotionId, ItemQty = 30 },
        };

        /// <summary>Texto de quando o guia acaba (fica no registro).</summary>
        public const string Finished = "Guia concluído! O portal verde depois do portão leste leva ao Pântano de Turfa Negra (nível 20+). Digite /eventos para ver a agenda.";
    }

    /// <summary>Em que passo do guia o herói está e quanto já contou nele. Puro: o servidor chama <see cref="Signal"/> e dá o prêmio.</summary>
    public sealed class GuideProgress
    {
        /// <summary>Passo atual (0 = o primeiro). <see cref="GuideCatalog.Steps"/>.Length = concluído.</summary>
        public int Step;
        /// <summary>Quanto o passo atual já contou (abates etc.).</summary>
        public int Count;

        public bool Done => Step >= GuideCatalog.Steps.Length;
        public GuideStep? Current => Done ? null : GuideCatalog.Steps[Step];

        /// <summary>Guia já concluído (herói antigo, que não precisa dele).</summary>
        public static GuideProgress Completed() => new GuideProgress { Step = GuideCatalog.Steps.Length };

        /// <summary>
        /// Registra um sinal. Devolve o passo cumprido (para o servidor dar o prêmio) ou null. Para <see cref="GuideSignal.Level"/>,
        /// <paramref name="value"/> é o nível atual; para os outros, quantas vezes aconteceu (normalmente 1).
        /// Ex.: <c>var done = g.Signal(GuideSignal.Kill, 1); if (done != null) DarPremio(done);</c>
        /// </summary>
        public GuideStep? Signal(GuideSignal signal, int value = 1)
        {
            var cur = Current;
            if (cur == null || cur.Signal != signal) return null;
            if (signal == GuideSignal.Level) Count = Math.Max(Count, value);
            else Count += value;
            if (Count < cur.Count) return null;
            Step++; Count = 0;
            return cur;
        }

        /// <summary>Passo atual em número para o cliente (1 a N), ou 0 se acabou.</summary>
        public int Number => Done ? 0 : Step + 1;
    }
}
