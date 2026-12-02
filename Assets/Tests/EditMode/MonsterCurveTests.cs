// Curva dos monstros comuns do fim do jogo (decisão de 2026-12-02, design/balance/ritmo-de-abates.md, Recomendação):
// do nível 98 em diante a defesa dos comuns foi cortada para ×0,7 e a vida para ×0,6 (Escarpa) até ×0,2 (Cidadela), para o herói
// com equipamento da faixa matar um monstro do próprio nível em cerca de 40 golpes, como na Cripta. Chefes e monstros de evento
// têm o próprio balanço e ficam de fora.
using System.Linq;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class MonsterCurveTests
    {
        // Referência da curva: a Aranha de Obsidiana (58, Cripta), onde o Guardião +7 faz 4 abates por minuto.
        static readonly MonsterDefinition Reference = MonsterCatalog.ObsidianSpider;
        const int FirstCutLevel = 98;
        // Teto de vida de um comum: 3 vezes a referência (o Colosso Rachado, 350, fica em 8 400).
        const int MaxHpTimesReference = 3;
        // Teto de defesa de um comum do 98+: 0,7 por nível (antes do corte era ~0,93 por nível).
        const int MaxDefensePerTenLevels = 7;

        // Dano dos comuns do 150+ (decisão de 2026-12-02, bloco 2): dano médio por segundo até 1,5 por nível, o ritmo das
        // Catacumbas. Acima disso a vida do herói (que cresce menos que o nível, e a armadura para no 65) não acompanha.
        const int DamageCapFromLevel = 150;
        const double MaxDpsPerLevel = 1.5;

        static MonsterDefinition[] FieldCommonsFrom(int level) =>
            MonsterCatalog.All.Where(m => !m.Boss && m.RespawnSeconds > 0 && m.Level >= level).ToArray();

        [Test]
        public void FieldCommonsFrom98_HaveCutDefense()
        {
            var late = FieldCommonsFrom(FirstCutLevel);
            Assert.IsNotEmpty(late);
            foreach (var m in late)
                Assert.LessOrEqual(m.Defense * 10, m.Level * MaxDefensePerTenLevels, $"{m.Name} ({m.Level}): defesa {m.Defense}");
        }

        [Test]
        public void NoFieldCommon_HasMoreThanThreeTimesTheCryptReferenceLife()
        {
            foreach (var m in FieldCommonsFrom(1))
                Assert.LessOrEqual(m.Hp, Reference.Hp * MaxHpTimesReference, $"{m.Name} ({m.Level}): vida {m.Hp}");
        }

        [Test]
        public void EachEndgameMap_StillHasMoreLifeThanTheCrypt()
        {
            // O corte não pode inverter a curva: nenhum comum do 98+ fica com menos vida que a referência da Cripta.
            foreach (var m in FieldCommonsFrom(FirstCutLevel))
                Assert.Greater(m.Hp, Reference.Hp, $"{m.Name} ({m.Level}): vida {m.Hp}");
        }

        [Test]
        public void FieldCommonsFrom150_DealAtMostOneAndAHalfDamagePerSecondPerLevel()
        {
            var late = FieldCommonsFrom(DamageCapFromLevel);
            Assert.IsNotEmpty(late);
            foreach (var m in late)
            {
                double dps = (m.MinDamage + m.MaxDamage) / 2.0 / m.AttackInterval;
                Assert.LessOrEqual(dps, m.Level * MaxDpsPerLevel, $"{m.Name} ({m.Level}): {dps:F0} de dano por segundo");
            }
        }
    }
}
