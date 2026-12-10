using Kezor.Core.Characters;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Assistir (Direção 2.0, combate-de-grupo.md): o herói trava no mesmo alvo que um membro do grupo está atacando e
    /// começa a atacar. Base do jogo em grupo com "líder de ataque".
    /// </summary>
    public sealed partial class GameServer
    {
        /// <summary>ASSIST &lt;nome&gt;: ataca o alvo atual de um membro do grupo no mesmo mapa. Responde "OK alvo &lt;id&gt;".</summary>
        private string AssistCmd(Session s, Character c, string[] p)
        {
            if (p.Length < 2) return "ERR use ASSIST <nome do membro do grupo>";
            var mate = CharByName(p[1]);
            if (mate == null || mate == c) return "ERR jogador não encontrado";
            if (!_partyOf.TryGetValue(c.Id, out var a) || !_partyOf.TryGetValue(mate.Id, out var b) || a != b) return "ERR só dá para assistir alguém do seu grupo";
            if (mate.MapId != c.MapId) return "ERR o membro está em outro mapa";
            var ms = SessionOf(mate.Id);
            int target = ms?.AutoTargetId ?? 0;
            if (target == 0 || !TryGetTarget(target, out var t) || t!.MapId != c.MapId) return $"ERR {mate.Name} não está atacando nada";
            var r = Attack(s, c, new[] { "ATTACK", target.ToString(Protocol.Inv) });
            return r.StartsWith("OK") ? $"OK alvo {target}" : r;
        }
    }
}
