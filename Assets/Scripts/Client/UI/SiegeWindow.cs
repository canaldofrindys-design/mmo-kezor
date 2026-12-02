using UnityEngine;
using UnityEngine.UIElements;

namespace Kezor.Client.UI
{
    /// <summary>
    /// Janela do Capitão Varek (cerco story 010; castle-siege.md §3.1–3.5): fase, dona e imposto, atacantes, inscrição, Insígnias,
    /// lista de 25 e seladores, melhorias e imposto. Só mostra o que o servidor respondeu e manda comandos de texto; quem pode o quê
    /// (líder, dona, fase, perto do Capitão) o servidor confere e explica na linha de resposta.
    /// </summary>
    public sealed class SiegeWindow : GameWindow
    {
        private readonly Label _info, _list, _msg;
        private int _seen = -1;

        public SiegeWindow(UiRoot ui) : base(ui, "siege", "Capitão Varek — Cerco da Fortaleza", 460, new Vector2(400, 110))
        {
            _info = Kz.Text("", "kz-text", Body);
            _list = Kz.Text("", "kz-text-2", Body);
            _msg = Kz.Text("", "kz-text kz-amber", Body);

            Section("Inscrição (líder, domingo e segunda)");
            var r1 = Row(Body);
            Kz.Btn("Inscrever a aliança", () => G.SiegeCommand("SIEGE REGISTER"), "kz-btn kz-btn--primary", r1);
            var fi = Field(r1, 3, 70, "qtd");
            Kz.Btn("Entregar Insígnias", () => G.SiegeCommand($"SIEGE INSIGNIA {fi.value.Trim()}"), "kz-btn", r1);

            Section("Lista de 25 e seladores (líder ou oficial, até sábado 21:00)");
            var r2 = Row(Body);
            var fh = Field(r2, 12, 150, "herói");
            Kz.Btn("Pôr", () => G.SiegeCommand($"SIEGE LIST ADD {fh.value.Trim()}"), "kz-btn kz-btn--small", r2);
            Kz.Btn("Tirar", () => G.SiegeCommand($"SIEGE LIST REMOVE {fh.value.Trim()}"), "kz-btn kz-btn--small", r2);
            Kz.Btn("Selador", () => G.SiegeCommand($"SIEGE SEALER {fh.value.Trim()}"), "kz-btn kz-btn--small", r2);

            Section("Melhorias da dona (Preparação; Runas da Muralha e ouro)");
            var r3 = Row(Body);
            Kz.Btn("Portão: vida", () => G.SiegeCommand("SIEGE UPGRADE PORTAO VIDA"), "kz-btn kz-btn--small", r3);
            Kz.Btn("Portão: defesa", () => G.SiegeCommand("SIEGE UPGRADE PORTAO DEFESA"), "kz-btn kz-btn--small", r3);
            var r4 = Row(Body);
            Kz.Btn("Estátua: vida", () => G.SiegeCommand("SIEGE UPGRADE ESTATUA VIDA"), "kz-btn kz-btn--small", r4);
            Kz.Btn("Estátua: defesa", () => G.SiegeCommand("SIEGE UPGRADE ESTATUA DEFESA"), "kz-btn kz-btn--small", r4);

            Section("Imposto da dona (0 a 10%)");
            var r5 = Row(Body);
            var ft = Field(r5, 2, 60, "%");
            Kz.Btn("Definir", () => G.SiegeCommand($"SIEGE TAX {ft.value.Trim()}"), "kz-btn", r5);
            Kz.Btn("Atualizar", () => G.RefreshSiege(), "kz-btn kz-btn--small", r5);
        }

        private void Section(string title) => Kz.Text($"<b>{title}</b>", "kz-text-2 win-section", Body);

        public override bool Wanted => G._showSiege;
        public override void Close() => G._showSiege = false;

        public override void Refresh()
        {
            if (G._siegeVersion == _seen) return;
            _seen = G._siegeVersion;
            _info.Set(G._siegeInfo == "" ? "Consultando o Capitão..." : G._siegeInfo.Replace(" · ", "\n"));
            _list.Set(G._siegeList);
            _msg.Set(G._siegeMsg);
            _msg.Show(G._siegeMsg != "");
        }
    }
}
