// Arma de meio caminho na Mercadora (design/balance/primeira-hora.md, Segunda fase): do 20 ao 45 a arma da própria classe quase
// nunca cai (o drop sorteia entre itens de todas as classes), e 5 das 7 classes chegavam ao 35 com a arma do nível 1, gastando
// todo o ouro em poção. A Tália vende a arma de nível de drop 15 de cada classe; a de 30 em diante continua só no drop.
using System.Linq;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class ShopWeaponTests
    {
        [Test]
        public void EveryClass_CanBuyItsDropLevel15Weapon([Values] CharacterClass cls)
        {
            var mask = ClassDefinition.MaskOf(cls);
            var sold = ItemDatabase.All.Where(d => d.IsWeapon && d.ShopPrice > 0 && (d.AllowedClasses & mask) != 0).ToList();
            Assert.IsTrue(sold.Any(d => d.DropLevel == 15), $"{cls}: a loja vende {string.Join(", ", sold.Select(d => d.Name))}");
        }

        [Test]
        public void NoWeaponAboveDropLevel15_IsSoldInTheShop()
        {
            var sold = ItemDatabase.All.Where(d => d.IsWeapon && d.ShopPrice > 0 && d.DropLevel > 15).Select(d => d.Name).ToList();
            CollectionAssert.IsEmpty(sold);
        }
    }
}
