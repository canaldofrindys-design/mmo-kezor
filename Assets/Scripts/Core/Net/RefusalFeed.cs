using System;

namespace Kezor.Core.Net
{
    /// <summary>
    /// Recusa visível (padrão "Erro do servidor", <c>design/ux/interaction-patterns.md</c>): quando o servidor responde
    /// <c>ERR</c> a algo que o jogador fez (sem mana, mochila cheia, longe do NPC), a razão aparece numa linha curta acima
    /// da barra de skills, além da linha de erro no chat. Nunca uma recusa muda.
    /// <para>Só guarda o que mostrar e por quanto tempo; a HUD desenha. Sem UnityEngine (roda nos testes).</para>
    /// </summary>
    public sealed class RefusalFeed
    {
        /// <summary>Quanto tempo a linha fica na tela depois da última recusa (s).</summary>
        public const double ShowSeconds = 3.0;
        /// <summary>A mesma recusa repetida dentro deste intervalo (s) não toca o som de novo; só soma no contador.</summary>
        public const double SoundGap = 1.5;

        /// <summary>A razão da recusa, com a primeira letra maiúscula.</summary>
        public string Text { get; private set; } = "";
        /// <summary>Quantas vezes seguidas a mesma razão chegou enquanto estava na tela (1 na primeira).</summary>
        public int Repeats { get; private set; }
        /// <summary>Sobe a cada recusa mostrada; a HUD compara para reiniciar o fade.</summary>
        public int Version { get; private set; }
        private double _until = double.MinValue, _lastSound = double.MinValue;

        /// <summary>
        /// Comandos que o cliente manda sozinho, para ler dados (abrir a janela da guilda sem guilda, o ping, a lista de
        /// heróis) ou que já mostram a resposta na própria janela (prévia da Forja). A recusa deles fica só no chat.
        /// </summary>
        public static bool IsQuiet(string command)
        {
            if (string.IsNullOrWhiteSpace(command)) return true;
            var w = command.Trim().Split(' ');
            string verb = w[0].ToUpperInvariant();
            string sub = w.Length > 1 ? w[1].ToUpperInvariant() : "";
            switch (verb)
            {
                case "PING": case "REFRESH": case "CHARS": case "HELLO": case "AUTH": case "RESUME": case "LOGIN":
                case "REGISTER": case "CREATE": case "DELCHAR": case "SELECT": case "PLAY": case "FORGEPREVIEW":
                    return true;   // conexão, conta e tela de seleção têm o seu próprio aviso de erro
            }
            return sub == "INFO" || sub == "LIST" || sub == "MINE";
        }

        /// <summary>
        /// Uma resposta do servidor chegou para <paramref name="command"/>. Se for uma recusa (<c>ERR ...</c>) de algo que o
        /// jogador fez, ela vai para a tela. Devolve <c>true</c> quando a HUD deve tocar o som de erro.
        /// </summary>
        public bool Push(string command, string reply, double now)
        {
            if (reply == null || !reply.StartsWith("ERR ", StringComparison.Ordinal) || IsQuiet(command)) return false;
            string text = Capitalize(reply.Substring(4).Trim());
            if (text.Length == 0) return false;
            bool same = Visible(now) && text == Text;
            Repeats = same ? Repeats + 1 : 1;
            Text = text;
            _until = now + ShowSeconds;
            Version++;
            if (same && now - _lastSound < SoundGap) return false;
            _lastSound = now;
            return true;
        }

        /// <summary>A linha ainda está na tela.</summary>
        public bool Visible(double now) => Text.Length > 0 && now < _until;

        /// <summary>O texto da linha, com "(×N)" quando a mesma recusa se repetiu.</summary>
        public string Display => Repeats > 1 ? $"{Text}  (×{Repeats})" : Text;

        /// <summary>Apaga a linha (troca de mapa, volta para a tela de entrada).</summary>
        public void Clear() { Text = ""; Repeats = 0; _until = double.MinValue; }

        private static string Capitalize(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
    }
}
