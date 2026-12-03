namespace Kezor.Core.Visual
{
    /// <summary>
    /// Espera da dica (<c>design/ux/interaction-patterns.md</c>, Animation Standards): a primeira dica só abre depois de
    /// <see cref="Seconds"/> com o ponteiro parado no mesmo elemento, para a dica não piscar quando o mouse só passa por
    /// cima a caminho do mundo. Logo depois que uma dica fechou (<see cref="WarmSeconds"/>), a próxima abre na hora: varrer a
    /// mochila item por item continua instantâneo.
    /// <para>Sem UnityEngine: o chamador passa o tempo (s). Exemplo:</para>
    /// <example><code>
    /// if (_delay.Ready(slot, Time.unscaledTime)) Show(); else Later(_delay.Remaining(Time.unscaledTime));
    /// // ao sair do slot:
    /// _delay.Leave(Time.unscaledTime);
    /// </code></example>
    /// </summary>
    public sealed class HoverDelay
    {
        /// <summary>Espera antes da primeira dica (s).</summary>
        public const double Seconds = 0.25;
        /// <summary>Por quanto tempo depois de fechar uma dica a próxima abre sem esperar (s).</summary>
        public const double WarmSeconds = 0.5;

        private object? _key;
        private double _since, _leftAt = double.MinValue;
        private bool _shown;

        /// <summary>
        /// O ponteiro está sobre <paramref name="key"/> no instante <paramref name="now"/>. Devolve <c>true</c> quando a dica
        /// já pode aparecer. Trocar de elemento recomeça a espera, a não ser que uma dica tenha fechado há pouco.
        /// </summary>
        public bool Ready(object key, double now)
        {
            if (!ReferenceEquals(key, _key))
            {
                bool warm = _shown || now - _leftAt < WarmSeconds;
                _key = key;
                _since = warm ? now - Seconds : now;
            }
            if (now - _since >= Seconds) _shown = true;
            return _shown;
        }

        /// <summary>Quanto falta para a dica do elemento atual poder abrir (s); 0 se já pode.</summary>
        public double Remaining(double now) => _key == null ? Seconds : System.Math.Max(0, Seconds - (now - _since));

        /// <summary>O ponteiro saiu do elemento (ou a dica foi escondida). Se havia dica aberta, a próxima abre na hora.</summary>
        public void Leave(double now)
        {
            if (_shown) _leftAt = now;
            _shown = false;
            _key = null;
        }
    }
}
