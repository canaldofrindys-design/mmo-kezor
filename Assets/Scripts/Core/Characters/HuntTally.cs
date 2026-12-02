using System;
using System.Globalization;

namespace Kezor.Core.Characters
{
    /// <summary>
    /// Ritmo da caçada desde que o herói entrou no jogo (ou desde o último <c>RITMO ZERAR</c>): abates, mortes e experiência. Fica só na
    /// memória; serve para o jogador ver o próprio ritmo e para o playtest medir o que <c>design/balance/ritmo-de-abates.md</c> pede
    /// (abates por minuto e mortes por hora num monstro do próprio nível).
    /// </summary>
    /// <example><code>
    /// c.Hunt.Reset(time);          // entrou no jogo
    /// c.Hunt.Kills++;              // abate (para quem leva a experiência)
    /// string t = c.Hunt.Describe(time);
    /// </code></example>
    public sealed class HuntTally
    {
        /// <summary>Segundos do servidor em que a contagem começou.</summary>
        public double Since;
        public int Kills, Deaths;
        /// <summary>Experiência recebida (no 400, a que vira Ascensão também conta).</summary>
        public long Exp;

        public void Reset(double now) { Since = now; Kills = 0; Deaths = 0; Exp = 0; }

        /// <summary>"ritmo há 12 min: 37 abates (3,1 por minuto), 2 mortes (10,0 por hora), 1.234.567 de experiência (6.172.835 por hora)".</summary>
        public string Describe(double now)
        {
            double minutes = Math.Max(0, now - Since) / 60.0;
            double perMin = minutes > 0 ? Kills / minutes : 0, perHour = minutes > 0 ? 60.0 / minutes : 0;
            return $"ritmo há {(int)minutes} min: {Kills} abates ({One(perMin)} por minuto), {Deaths} mortes ({One(Deaths * perHour)} por hora), " +
                   $"{Thousands(Exp)} de experiência ({Thousands((long)(Exp * perHour))} por hora)";
        }

        private static string One(double v) => v.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',');
        private static string Thousands(long v) => v.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '.');
    }
}
