using System;
using System.Linq;
using System.Text;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using static Kezor.Core.Server.Protocol;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Crafting (design/gdd/crafting.md): na vila, na bancada do Mestre de Ofícios, o herói transforma materiais em itens.
    /// O servidor confere ofício, ouro, materiais e espaço e rola a chance; a falha consome tudo.
    /// </summary>
    public sealed partial class GameServer
    {
        /// <summary>Receitas por página no CRAFT LIST.</summary>
        public const int CraftPageSize = 20;

        /// <summary>CRAFT LIST [página] [MINHA] | CRAFT INFO &lt;id&gt; | CRAFT MAKE &lt;id&gt; [vezes].</summary>
        private string CraftCmd(Character c, string[] p)
        {
            string op = p.Length > 1 ? p[1].ToUpperInvariant() : "LIST";
            switch (op)
            {
                case "LIST":
                {
                    int page = p.Length > 2 && int.TryParse(p[2], System.Globalization.NumberStyles.Integer, Protocol.Inv, out var pg) ? Math.Max(1, pg) : 1;
                    bool mine = p.Any(x => x.Equals("MINHA", StringComparison.OrdinalIgnoreCase));   // só o que a classe usa
                    var mask = ClassDefinition.MaskOf(c.Class);
                    var list = CraftingCatalog.All.Where(r => !mine || !r.IsGear || (r.Result.AllowedClasses & mask) != 0).ToList();
                    int pages = Math.Max(1, (list.Count + CraftPageSize - 1) / CraftPageSize);
                    page = Math.Min(page, pages);
                    var sb = new StringBuilder($"OK receitas {page}/{pages}");
                    foreach (var r in list.Skip((page - 1) * CraftPageSize).Take(CraftPageSize))
                        sb.Append($" | {r.Id};{Clean(r.Name)};{r.Result.Id};{r.ResultQuantity};{r.MinTier};{Crafting.ChanceFor(c, r)};{r.GoldCost};" +
                                  string.Join(",", r.Inputs.Select(i => $"{i.item.Id}x{i.qty}")));
                    return sb.ToString();
                }
                case "INFO":
                {
                    var r = CraftingCatalog.Get(Int(p, 2));
                    if (r == null) return "ERR receita desconhecida";
                    var why = Crafting.Check(c, r, 1);
                    return $"OK {Clean(r.Name)}: " + string.Join(", ", r.Inputs.Select(i => $"{i.item.Name} {Crafting.Count(c, i.item)}/{i.qty}")) +
                           $" + {r.GoldCost} de ouro · chance {Crafting.ChanceFor(c, r)}%" + (r.MinTier > 0 ? $" · {r.MinTier}º ofício" : "") +
                           (why == "" ? " · pronto para fazer" : " · " + why);
                }
                case "MAKE":
                {
                    if (!MapOf(c.MapId).InSafeZone(c.X, c.Z)) return "ERR use a bancada do Mestre de Ofícios na vila";
                    var r = CraftingCatalog.Get(Int(p, 2));
                    if (r == null) return "ERR receita desconhecida";
                    int times = p.Length > 3 ? Int(p, 3) : 1;
                    var why = Crafting.Check(c, r, times);
                    if (why != "") return "ERR " + why;
                    var made = Crafting.Craft(c, r, times, _rng, out int ok);
                    c.Inventory.Touch();
                    if (ok == 0) return $"FAIL o crafting de {r.Name} falhou e os materiais se perderam";
                    var it = made[0];
                    if (r.IsGear && it.Luck) SysRealm($"{c.Name} criou uma obra-prima: {it.DisplayName}!");
                    return ok == times ? $"OK criado {r.Name}" + (times > 1 ? $" ×{times}" : "") + (it.Luck ? " (obra-prima)" : "")
                                       : $"OK {ok} de {times} deram certo: {r.Name}";
                }
                default: return "ERR use CRAFT LIST [página] [MINHA] | CRAFT INFO <id> | CRAFT MAKE <id> [vezes]";
            }
        }
    }
}
