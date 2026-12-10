using System.Text;
using Kezor.Core.Characters;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Troca de profissão (design/gdd/racas-e-profissoes.md §3.3): na vila, falando com o Mestre de Ofícios, o herói de nível
    /// 20/40/70 paga o ouro do ofício e escolhe o caminho. O servidor confere tudo (classe, caminho, nível, ouro, vila).
    /// </summary>
    public sealed partial class GameServer
    {
        /// <summary>PROF [INFO] | PROF LIST | PROF CHANGE &lt;id&gt;.</summary>
        private string ProfessionCmd(Character c, string[] p)
        {
            string op = p.Length > 1 ? p[1].ToUpperInvariant() : "INFO";
            switch (op)
            {
                case "INFO":
                {
                    var cur = c.Profession;
                    return $"OK {c.RaceDef.DisplayName} · {c.Def.DisplayName} · {(cur == null ? "sem profissão" : $"{cur.Name} ({cur.Tier}º ofício, {cur.Role})")}";
                }
                case "LIST":
                {
                    var sb = new StringBuilder("OK");
                    var choices = ProfessionCatalog.Choices(c);
                    if (choices.Count == 0) return "OK você já está no último ofício";
                    foreach (var x in choices)
                    {
                        var why = ProfessionCatalog.CanChange(c, x);
                        sb.Append($" | {x.Id};{Protocol.Clean(x.Name)};{x.Tier};{x.MinLevel};{x.GoldCost};{Protocol.Clean(x.Role)};{(why == "" ? "pode" : Protocol.Clean(why))}");
                    }
                    return sb.ToString();
                }
                case "CHANGE":
                {
                    if (p.Length < 3) return "ERR use PROF CHANGE <id>";
                    if (!MapOf(c.MapId).InSafeZone(c.X, c.Z)) return "ERR fale com o Mestre de Ofícios na vila";
                    var why = c.ChangeProfession(Int(p, 2));
                    if (why != "") return "ERR " + why;
                    var prof = c.Profession!;
                    SysRealm($"{c.Name} tornou-se {prof.Name}!");
                    return $"OK agora você é {prof.Name} ({prof.Tier}º ofício)";
                }
                default: return "ERR use PROF [INFO|LIST|CHANGE <id>]";
            }
        }
    }
}
