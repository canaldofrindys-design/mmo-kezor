using System;
using System.Collections.Generic;
using System.Text;

namespace Kezor.Core
{
    /// <summary>
    /// Mapa de teclas do cliente: cada ação tem uma tecla, guardada pelo nome do KeyCode do Unity ("Q", "Alpha1", "F1").
    /// Fica no Core, sem UnityEngine, para as regras de troca (sem duas ações na mesma tecla, teclas reservadas) terem teste.
    /// Nada aqui vai para o servidor: é preferência de quem joga.
    /// </summary>
    public sealed class KeyMap
    {
        /// <summary>Uma ação reconfigurável: id estável (vai para o arquivo de preferências), nome na tela e tecla padrão.</summary>
        public sealed class Action
        {
            /// <summary>Id gravado nas preferências; não muda entre versões.</summary>
            public string Id { get; }
            /// <summary>Nome mostrado na janela de Opções.</summary>
            public string Label { get; }
            /// <summary>Tecla de fábrica.</summary>
            public string Default { get; }
            internal Action(string id, string label, string def) { Id = id; Label = label; Default = def; }
        }

        /// <summary>Teclas que não podem ir para nenhuma ação: Esc fecha janelas e cancela, Enter abre o chat, Ctrl muda o atalho.</summary>
        private static readonly HashSet<string> ReservedKeys = new HashSet<string>(StringComparer.Ordinal)
        {
            "None", "Escape", "Return", "KeypadEnter", "LeftControl", "RightControl",
            "Mouse0", "Mouse1", "Mouse2", "Mouse3", "Mouse4", "Mouse5", "Mouse6",
        };

        /// <summary>True para tecla que nenhuma ação pode usar. Ex.: <c>KeyMap.IsReserved("Escape")</c> → true.</summary>
        public static bool IsReserved(string key) => ReservedKeys.Contains(key);

        /// <summary>Todas as ações, na ordem da janela de Opções.</summary>
        public static readonly IReadOnlyList<Action> Actions = BuildActions();

        private static List<Action> BuildActions()
        {
            var a = new List<Action>();
            for (int i = 0; i < 10; i++) a.Add(new Action("skill" + i, $"Atalho de skill {(i + 1) % 10}", i == 9 ? "Alpha0" : "Alpha" + (i + 1)));
            string[] quick = { "Q", "W", "E", "R" };
            for (int i = 0; i < 4; i++) a.Add(new Action("quick" + i, $"Atalho de poção {i + 1}", quick[i]));
            a.Add(new Action("pick", "Pegar item", "Space"));
            a.Add(new Action("target", "Travar alvo / próximo", "Tab"));
            a.Add(new Action("attack", "Atacar o alvo travado", "F"));
            a.Add(new Action("assist", "Assistir o líder", "Y"));
            a.Add(new Action("trade", "Pedir troca (mouse no jogador)", "T"));
            a.Add(new Action("mount", "Montar / desmontar", "X"));
            a.Add(new Action("char", "Personagem", "C"));
            a.Add(new Action("inventory", "Inventário", "I"));
            a.Add(new Action("party", "Grupo", "P"));
            a.Add(new Action("guild", "Guilda", "G"));
            a.Add(new Action("craft", "Crafting", "N"));
            a.Add(new Action("ascension", "Árvore da Ascensão", "A"));
            a.Add(new Action("ranking", "Ranking", "K"));
            a.Add(new Action("shop", "Loja de venda", "B"));
            a.Add(new Action("buyshop", "Loja de compra", "U"));
            a.Add(new Action("map", "Mapa", "M"));
            a.Add(new Action("options", "Opções", "O"));
            a.Add(new Action("help", "Ajuda", "H"));
            a.Add(new Action("camera", "Câmera no padrão", "Home"));
            a.Add(new Action("camLeft", "Câmera: girar à esquerda", "LeftArrow"));
            a.Add(new Action("camRight", "Câmera: girar à direita", "RightArrow"));
            a.Add(new Action("camUp", "Câmera: subir o ângulo", "UpArrow"));
            a.Add(new Action("camDown", "Câmera: baixar o ângulo", "DownArrow"));
            return a;
        }

        private readonly Dictionary<string, string> _keys = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Mapa com todas as teclas de fábrica.</summary>
        public KeyMap() => Reset();

        /// <summary>Volta tudo às teclas de fábrica.</summary>
        public void Reset()
        {
            _keys.Clear();
            foreach (var a in Actions) _keys[a.Id] = a.Default;
        }

        /// <summary>Tecla da ação (nome do KeyCode), ou "" se o id não existe.</summary>
        public string Get(string id) => _keys.TryGetValue(id, out var k) ? k : "";

        /// <summary>Ação que usa a tecla, ou null.</summary>
        public string? ActionOf(string key)
        {
            foreach (var kv in _keys) if (kv.Value == key) return kv.Key;
            return null;
        }

        /// <summary>
        /// Põe a tecla na ação. Se outra ação já usava essa tecla, as duas trocam (a outra fica com a tecla antiga desta),
        /// assim nunca há duas ações na mesma tecla nem ação sem tecla. Devolve false (e não muda nada) para id desconhecido
        /// ou tecla reservada/vazia; <paramref name="swapped"/> diz qual ação trocou de tecla, se alguma.
        /// </summary>
        public bool Assign(string id, string key, out string? swapped)
        {
            swapped = null;
            if (!_keys.TryGetValue(id, out var old) || string.IsNullOrWhiteSpace(key) || IsReserved(key)) return false;
            if (old == key) return true;
            var other = ActionOf(key);
            if (other != null) { _keys[other] = old; swapped = other; }
            _keys[id] = key;
            return true;
        }

        /// <summary>Só as teclas fora do padrão, em "id=tecla;id=tecla" (vazio quando está tudo de fábrica).</summary>
        public string Serialize()
        {
            var sb = new StringBuilder();
            foreach (var a in Actions)
            {
                var k = _keys[a.Id];
                if (k == a.Default) continue;
                if (sb.Length > 0) sb.Append(';');
                sb.Append(a.Id).Append('=').Append(k);
            }
            return sb.ToString();
        }

        /// <summary>
        /// Lê o que <see cref="Serialize"/> gravou, partindo das teclas de fábrica. Pares quebrados, ids desconhecidos e teclas
        /// reservadas são ignorados; uma tecla repetida troca com quem a tinha, como em <see cref="Assign"/>.
        /// <paramref name="isValidKey"/> (opcional) recusa nomes que o cliente não conhece.
        /// </summary>
        public static KeyMap Parse(string? text, Func<string, bool>? isValidKey = null)
        {
            var m = new KeyMap();
            if (string.IsNullOrEmpty(text)) return m;
            foreach (var part in text!.Split(';'))
            {
                int eq = part.IndexOf('=');
                if (eq <= 0 || eq == part.Length - 1) continue;
                string id = part.Substring(0, eq).Trim(), key = part.Substring(eq + 1).Trim();
                if (isValidKey != null && !isValidKey(key)) continue;
                m.Assign(id, key, out _);
            }
            return m;
        }

        /// <summary>Nome curto da tecla para a tela ("Alpha1" → "1", "Space" → "Espaço").</summary>
        public static string Display(string key)
        {
            if (key.Length == 6 && key.StartsWith("Alpha", StringComparison.Ordinal)) return key.Substring(5);
            if (key.StartsWith("Keypad", StringComparison.Ordinal) && key.Length == 7) return "Num " + key.Substring(6);
            switch (key)
            {
                case "Space": return "Espaço";
                case "Tab": return "Tab";
                case "Home": return "Home";
                case "End": return "End";
                case "Insert": return "Insert";
                case "Delete": return "Delete";
                case "PageUp": return "PgUp";
                case "PageDown": return "PgDn";
                case "LeftShift": return "Shift esq.";
                case "RightShift": return "Shift dir.";
                case "LeftAlt": return "Alt esq.";
                case "RightAlt": return "Alt dir.";
                case "BackQuote": return "`";
                case "Minus": return "-";
                case "Equals": return "=";
                case "Comma": return ",";
                case "Period": return ".";
                case "Slash": return "/";
                case "Semicolon": return ";";
                case "Quote": return "'";
                case "LeftBracket": return "[";
                case "RightBracket": return "]";
                case "Backslash": return "\\";
                case "UpArrow": return "↑";
                case "DownArrow": return "↓";
                case "LeftArrow": return "←";
                case "RightArrow": return "→";
                default: return key;
            }
        }
    }
}
