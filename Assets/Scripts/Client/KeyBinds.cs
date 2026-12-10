using System;
using System.Collections.Generic;
using Kezor.Core;
using UnityEngine;

namespace Kezor.Client
{
    /// <summary>
    /// Teclas do jogo, reconfiguráveis em Opções ▸ Teclas e salvas no PlayerPrefs (<see cref="Pref"/>). As regras de troca
    /// ficam no <see cref="KeyMap"/> do Core; aqui só converte para KeyCode e lê o teclado.
    /// Ex.: <c>if (KeyBinds.Down("mount")) Send("MOUNT");</c>
    /// </summary>
    public static class KeyBinds
    {
        public const string Pref = "kz.keys";
        private static KeyMap? _map;
        private static readonly Dictionary<string, KeyCode> _codes = new Dictionary<string, KeyCode>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> _labels = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Ids dos atalhos de skill e de poção por posição (evita montar string a cada quadro).</summary>
        public static readonly string[] SkillIds = { "skill0", "skill1", "skill2", "skill3", "skill4", "skill5", "skill6", "skill7", "skill8", "skill9" };
        public static readonly string[] QuickIds = { "quick0", "quick1", "quick2", "quick3" };

        /// <summary>Ação esperando a próxima tecla na janela de Opções, ou null.</summary>
        public static string? Capturing;
        /// <summary>Quadro em que a captura terminou: a tecla apertada não dispara a ação nesse mesmo quadro.</summary>
        public static int CaptureFrame = -1;

        /// <summary>Atalhos de jogo desligados agora (capturando uma tecla, ou acabou de capturar neste quadro).</summary>
        public static bool Suspended => Capturing != null || CaptureFrame == Time.frameCount;

        public static KeyMap Map
        {
            get
            {
                if (_map == null) { _map = KeyMap.Parse(PlayerPrefs.GetString(Pref, ""), IsKnown); Rebuild(); }
                return _map;
            }
        }

        private static bool IsKnown(string key) => Enum.TryParse<KeyCode>(key, out var k) && k != KeyCode.None;

        private static void Rebuild()
        {
            _codes.Clear();
            _labels.Clear();
            foreach (var a in KeyMap.Actions)
            {
                _codes[a.Id] = Enum.TryParse<KeyCode>(_map!.Get(a.Id), out var k) ? k : KeyCode.None;
                _labels[a.Id] = KeyMap.Display(_map.Get(a.Id));
            }
        }

        /// <summary>Tecla da ação apertada neste quadro.</summary>
        public static bool Down(string id)
        {
            _ = Map;
            return _codes.TryGetValue(id, out var k) && k != KeyCode.None && InputK.KeyDown(k);
        }

        /// <summary>Tecla da ação segurada agora (giro da câmera pelas setas).</summary>
        public static bool Held(string id)
        {
            _ = Map;
            return _codes.TryGetValue(id, out var k) && k != KeyCode.None && InputK.KeyHeld(k);
        }

        /// <summary>Nome curto da tecla da ação, para textos de ajuda ("X", "Espaço").</summary>
        public static string Label(string id) { _ = Map; return _labels.TryGetValue(id, out var l) ? l : ""; }

        /// <summary>Troca a tecla e salva. Devolve false se a tecla é reservada; <paramref name="swapped"/> é a ação que trocou.</summary>
        public static bool Assign(string id, KeyCode key, out string? swapped)
        {
            bool ok = Map.Assign(id, key.ToString(), out swapped);
            if (ok) Save();
            return ok;
        }

        /// <summary>Volta às teclas de fábrica e salva.</summary>
        public static void Reset() { Map.Reset(); Save(); }

        private static void Save()
        {
            Rebuild();
            PlayerPrefs.SetString(Pref, _map!.Serialize());
            PlayerPrefs.Save();
        }
    }
}
