// Pergaminhos da primeira hora (design/balance/primeira-hora.md, 2026-12-02): o primeiro pergaminho de ataque ou de invocação dos
// magos tem de caber na primeira hora de quem põe metade dos pontos em energia. Com ele, a Arcanista chega ao nível 20 em 30 min
// a 10× (sem ele, 18 em 60) e a Invocadora em 23 min (sem o Eco, 59).
using Kezor.Core.Characters;
using Kezor.Core.Combat;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class FirstBooksTests
    {
        /// <summary>Herói no nível pedido com metade dos pontos ganhos em energia (o resto não conta para o requisito).</summary>
        static Character HalfEnergyHero(CharacterClass cls, int level)
        {
            var c = new Character(1, "Teste", cls);
            int points = (level - 1) * ClassDefinition.Get(cls).PointsPerLevel;
            c.RestoreProgress(level, 0, 0, 0);
            c.Stats.Energy += points / 2;
            return c;
        }

        [Test]
        public void Arcanist_LearnsCentelhaRubra_ByLevel5()
        {
            var c = HalfEnergyHero(CharacterClass.Arcanist, 5);
            Assert.AreEqual("", c.CanLearn(SkillCatalog.Find(36)!), $"energia {c.Stats.Energy}");
        }

        [Test]
        public void Invoker_LearnsEcoSombrio_ByLevel10()
        {
            var c = HalfEnergyHero(CharacterClass.Invoker, 10);
            Assert.AreEqual("", c.CanLearn(SkillCatalog.Find(23)!), $"energia {c.Stats.Energy}");
        }
    }
}
