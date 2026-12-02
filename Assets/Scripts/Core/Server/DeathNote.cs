using Kezor.Core.World;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Texto que o herói recebe ao cair (player-journey.md, momento "A primeira morte no Vale"): diz qual monstro foi e o nível
    /// dele, e avisa quando estava <see cref="WarnLevels"/> ou mais níveis acima. Só informação; a regra da morte não muda.
    /// </summary>
    public static class DeathNote
    {
        /// <summary>A partir de quantos níveis acima do herói o aviso fala da diferença.</summary>
        public const int WarnLevels = 5;

        /// <summary>Mensagem de sistema da morte. Sem monstro (evento, PvP, efeito), a mensagem de sempre.</summary>
        public static string Text(int heroLevel, MonsterDefinition? killer)
        {
            if (killer == null) return "Você caiu em combate e despertou na vila.";
            string text = $"Você caiu para {killer.Name} (nível {killer.Level}) e despertou na vila.";
            int above = killer.Level - heroLevel;
            if (above >= WarnLevels) text += $" Ele estava {above} níveis acima de você: cace monstros perto do seu nível por enquanto.";
            return text;
        }
    }
}
