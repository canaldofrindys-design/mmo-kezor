using System;
using UnityEngine;
using Kezor.Core.Visual;
using Kezor.Core.World;

namespace Kezor.Client
{
    /// <summary>
    /// Clima da tela por estado (guia de arte, seção 2): a cada quadro lê o estado do cliente (morte do herói, Invasão das
    /// Cinzas no mapa, masmorra) e leva o pós-processamento da URP até o clima de <see cref="ScreenMood"/>, com o pulso da
    /// Forja por cima. Também liga a chuva de cinza da Invasão ("a brasa solta é ameaça"). Só visual: nada aqui decide regra.
    /// Thread única (main thread da Unity), como todo MonoBehaviour.
    /// </summary>
    /// <example><code>
    /// gameObject.AddComponent&lt;KezorMood&gt;();
    /// game.Send("FORGE 3,4", KezorMood.Watch(r => Debug.Log(r)));   // pulsa a tela com o resultado
    /// </code></example>
    public sealed class KezorMood : MonoBehaviour
    {
        private static ScreenMood.Pulse _pulse;
        private static float _pulseAt = -10f;
        private MoodLook _now = MoodLook.Neutral;
        private bool _hadPost;

        /// <summary>Dispara o pulso de sucesso ou de perda (resposta da FORGE ou da RUNE).</summary>
        public static void Flash(ScreenMood.Pulse p)
        {
            if (p == ScreenMood.Pulse.None) return;
            _pulse = p; _pulseAt = Time.unscaledTime;
        }

        /// <summary>Envolve a resposta de um comando da Forja ou da runa: pulsa a tela e repassa a resposta.</summary>
        public static Action<string> Watch(Action<string>? then) => r => { Flash(ScreenMood.FromReply(r)); then?.Invoke(r); };

        private void LateUpdate()
        {
            var g = KezorGame.Instance;
            var target = MoodLook.Neutral;
            bool invasion = false;
            if (g != null && g.InWorld)
            {
                var s = g.State;
                bool dead = s.Me.MaxHp > 0 && s.Me.Hp <= 0;
                invasion = ScreenMood.InvasionHere(s.EventRunning, s.EventName, s.MapId);
                target = ScreenMood.Target(dead, invasion, MapDefinition.Get(s.MapId).ArtId);
            }
            AmbientFx.Ashfall(invasion);

            // entra rápido num clima mais forte (morte, Invasão) e sai mais devagar
            bool entering = Mathf.Abs(target.Saturation) + target.Vignette > Mathf.Abs(_now.Saturation) + _now.Vignette;
            _now = ScreenMood.Approach(_now, target, Time.unscaledDeltaTime, entering);
            var shown = ScreenMood.WithPulse(_now, _pulse, Time.unscaledTime - _pulseAt);
            if (!KezorUrp.Active) return;
            KezorUrp.SetMood(shown);
            _hadPost = true;
        }

        private void OnDisable()
        {
            if (_hadPost) KezorUrp.SetMood(MoodLook.Neutral);
            AmbientFx.Ashfall(false);
        }
    }
}
