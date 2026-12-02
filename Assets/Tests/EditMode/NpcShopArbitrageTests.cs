// Loja de NPC sem arbitragem (GDD social-economy, lojas de NPC): nada que se compra na loja pode ser vendido de volta por igual ou
// mais, em nenhuma quantidade, senão comprar e vender em laço cria ouro do nada.
using System.Linq;
using Kezor.Core.Items;
using Kezor.Core.Server;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class NpcShopArbitrageTests
    {
        [Test]
        public void EveryShopItem_SellsBackForLessThanItCosts_InAnyQuantity()
        {
            // Arrange: tudo o que a loja vende
            var sold = ItemDatabase.All.Where(d => d.ShopPrice > 0).ToList();
            Assert.IsNotEmpty(sold, "a loja vende alguma coisa");

            // Act + Assert: de 1 até a pilha cheia (o BUY só deixa pilha em poção)
            foreach (var def in sold)
                for (int q = 1; q <= (def.IsPotion ? System.Math.Max(1, def.MaxStack) : 1); q++)
                {
                    long cost = (long)def.ShopPrice * q;
                    long back = GameServer.SellPrice(new Item(def) { Quantity = q });
                    Assert.Less(back, cost, $"{def.Name} x{q}: custa {cost} e volta {back}");
                }
        }
    }
}
