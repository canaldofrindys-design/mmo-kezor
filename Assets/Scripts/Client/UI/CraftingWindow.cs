using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Kezor.Core.Items;

namespace Kezor.Client.UI
{
    /// <summary>
    /// Bancada de crafting (tecla N, design/gdd/crafting.md): lista as receitas que o servidor manda (CRAFT LIST), com os
    /// materiais que o herói já tem, a chance e o botão Fazer. O servidor confere tudo; a janela só pede e mostra.
    /// </summary>
    public sealed class CraftingWindow : GameWindow
    {
        private readonly VisualElement _list;
        private readonly Label _page, _result;
        private readonly Toggle _mine;
        private int _pageNo = 1, _pages = 1;
        private string _lastReply = "";

        public CraftingWindow(UiRoot ui) : base(ui, "craft", "Crafting", 460, new Vector2(420, 120))
        {
            Kz.Text("Materiais de monstros viram equipamento na bancada do Mestre de Ofícios (só na vila). A falha consome os materiais.", "kz-text-2", Body);
            var top = Row(Body);
            _mine = new Toggle("Só da minha classe") { value = true }; _mine.AddToClassList("kz-toggle");
            _mine.RegisterValueChangedCallback(_ => { _pageNo = 1; Ask(); });
            top.Add(_mine);
            Kz.Btn("◀", () => { if (_pageNo > 1) { _pageNo--; Ask(); } }, "kz-btn kz-btn--small", top);
            _page = Kz.Text("", "kz-text kz-num", top);
            Kz.Btn("▶", () => { if (_pageNo < _pages) { _pageNo++; Ask(); } }, "kz-btn kz-btn--small", top);
            Kz.El("kz-divider", Body);
            var scroll = new ScrollView(ScrollViewMode.Vertical); scroll.style.maxHeight = 420;
            Body.Add(scroll);
            _list = scroll.contentContainer;
            _result = Kz.Text("", "kz-text", Body);
        }

        public override bool Wanted => G._showCraft;
        public override void Close() => G._showCraft = false;
        public override void Opened() => Ask();

        private void Ask() => G.Send($"CRAFT LIST {_pageNo}" + (_mine.value ? " MINHA" : ""), Fill);

        /// <summary>"OK receitas p/n | id;nome;resultado;qtd;ofício;chance;ouro;itemxqtd,..."</summary>
        private void Fill(string rep)
        {
            _lastReply = rep;
            _list.Clear();
            if (!rep.StartsWith("OK")) { _result.Set(rep); return; }
            var parts = rep.Split('|');
            var head = parts[0].Trim().Split(' ');
            if (head.Length >= 3)
            {
                var pn = head[2].Split('/');
                if (pn.Length == 2 && int.TryParse(pn[0], out var a) && int.TryParse(pn[1], out var b)) { _pageNo = a; _pages = b; }
            }
            _page.Set($"{_pageNo}/{_pages}");
            for (int i = 1; i < parts.Length; i++)
            {
                var f = parts[i].Trim().Split(';');
                if (f.Length < 8) continue;
                string id = f[0], name = f[1];
                int.TryParse(f[4], out int tier);
                var mats = f[7].Split(',').Where(x => x.Length > 0).Select(x =>
                {
                    var q = x.Split('x');
                    var def = int.TryParse(q[0], out var mid) ? ItemDatabase.Get(mid) : null;
                    int need = q.Length > 1 && int.TryParse(q[1], out var n) ? n : 0;
                    int have = def == null ? 0 : S.Inventory.Where(it => it != null && it.Def == def).Sum(it => it!.Quantity);
                    string col = have >= need ? "#a9c98a" : "#d0806a";
                    return $"<color={col}>{def?.Name ?? "?"} {have}/{need}</color>";
                });
                var row = Row(_list, "win-craft__row");
                var col = Kz.El("win-craft__text", row);
                col.style.flexGrow = 1;
                Kz.Text($"<b>{name}</b>" + (f[3] != "1" ? $" ×{f[3]}" : "") + $"  <color=#9a9284>{f[5]}% · {long.Parse(f[6]):N0} ouro" + (tier > 0 ? $" · {tier}º ofício" : "") + "</color>", "kz-text", col);
                Kz.Text(string.Join("  ·  ", mats), "kz-text-2", col);
                Kz.Btn("Fazer", () => G.Send($"CRAFT MAKE {id}", r => { _result.Set(r.StartsWith("OK") ? $"<color=#a9c98a>{r.Substring(3)}</color>" : $"<color=#d0806a>{(r.Length > 4 ? r.Substring(r.IndexOf(' ') + 1) : r)}</color>"); Ask(); }),
                    "kz-btn kz-btn--small kz-btn--primary", row);
            }
        }
    }
}
