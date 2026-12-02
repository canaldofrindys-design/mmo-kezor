using System;
using Kezor.Core.World;

namespace Kezor.Client
{
    /// <summary>
    /// Cerco no cliente (cerco story 010): janela do Capitão Varek (fase, dona, inscrição, Insígnias, lista de 25, melhorias e imposto) e
    /// a tela de trânsito da batalha. Tudo vira comando de texto; o servidor decide (castle-siege.md §3.1–3.5). Janela em UI/SiegeWindow.cs.
    /// </summary>
    public sealed partial class KezorGame
    {
        internal bool _showSiege;
        /// <summary>Textos das respostas de SIEGE INFO, SIEGE LIST e do último comando (o servidor escreve, a janela mostra).</summary>
        internal string _siegeInfo = "", _siegeList = "", _siegeMsg = "";
        /// <summary>Sobe a cada resposta: a janela só se refaz quando muda.</summary>
        internal int _siegeVersion;

        private bool _transitShown;
        private int _transitWelcome;

        internal void OpenSiege()
        {
            _showSiege = true;
            _siegeMsg = "";
            RefreshSiege();
        }

        internal void RefreshSiege()
        {
            Send("SIEGE INFO", r => { _siegeInfo = Body(r); _siegeVersion++; });
            Send("SIEGE LIST", r => { _siegeList = Body(r); _siegeVersion++; });
        }

        /// <summary>Manda um comando do cerco; a resposta aparece na janela e a janela pede INFO e LIST de novo.</summary>
        internal void SiegeCommand(string cmd)
        {
            Send(cmd, r => { _siegeMsg = r; _siegeVersion++; RefreshSiege(); });
        }

        private static string Body(string r) => r.StartsWith("OK ", StringComparison.Ordinal) ? r.Substring(3) : r.StartsWith("ERR ", StringComparison.Ordinal) ? r.Substring(4) : r;

        /// <summary>
        /// <c>@EV TRANSIT</c>: mostra a tela de carregamento na hora e não deixa mandar comando de mundo até o próximo <c>@WELCOME</c>
        /// (ADR-0015 Decisão 13). Se o mapa mudar, a troca de mapa de sempre fecha a tela; se não mudar (recusa), fecha aqui.
        /// </summary>
        private void TickTransit()
        {
            var ui = UI.UiRoot.Instance;
            if (State.TransitPending && !_transitShown)
            {
                _transitShown = true;
                _transitWelcome = State.WelcomeCount;
                bool back = State.TransitKind == "volta";
                ui?.ShowTransit(MapDefinition.Get(back ? MapDefinition.ValeId : MapDefinition.FortressBattleId), back);
            }
            if (_transitShown && !State.TransitPending && State.WelcomeCount != _transitWelcome)
            {
                _transitShown = false;
                if (State.MapId == _builtMapId) ui?.LoadingDone();   // sem troca de mapa (recusa): fecha aqui
            }
        }

        /// <summary>Em trânsito para a batalha (ou de volta): os cliques no mundo não viram comando.</summary>
        internal bool InTransit => State.TransitPending;
    }
}
