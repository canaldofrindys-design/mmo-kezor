using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Kezor.Core.World;

namespace Kezor.Client.UI
{
    /// <summary>
    /// Placar da batalha do cerco no topo da tela (castle-siege.md §3.4; HUD 23): tempo que falta, escudo do defensor, barra do selo
    /// com o lado que está selando e abates por lado com o ícone de cada um. Só no mapa 105; lê <c>@SIEGE SIDES</c>/<c>@SIEGE STATE</c>.
    /// </summary>
    public sealed class SiegeHud
    {
        private readonly UiRoot _ui;
        private readonly VisualElement _root, _sides;
        private readonly Label _time, _shield, _seal;
        private readonly KzBar _sealBar;
        private readonly List<(VisualElement Icon, Label Text)> _rows = new List<(VisualElement, Label)>();
        private string _sig = "";

        public SiegeHud(UiRoot ui)
        {
            _ui = ui;
            _root = Kz.El("kz-panel-dark siege-hud", ui.HudLayer);
            _root.style.position = Position.Absolute;
            _root.style.top = 10; _root.style.left = Length.Percent(50);
            _root.style.translate = new Translate(Length.Percent(-50), 0);
            _root.style.paddingLeft = 14; _root.style.paddingRight = 14; _root.style.paddingTop = 6; _root.style.paddingBottom = 6;
            _root.style.alignItems = Align.Center;
            var top = Kz.El("win-row", _root);
            _time = Kz.Text("", "kz-title", top);
            _shield = Kz.Text("", "kz-text-2", top);
            _shield.style.marginLeft = 12;
            _seal = Kz.Text("", "kz-text kz-amber", _root);
            _sealBar = _root.Put(new KzBar("kz-bar--exp"));
            _sealBar.style.width = 220;
            _sides = Kz.El("win-row", _root);
            _root.Show(false);
        }

        public void Tick()
        {
            var s = _ui.Game.State;
            bool on = s.MapId == MapDefinition.FortressBattleId && s.SiegeSides.Count > 0;
            _root.Show(on);
            if (!on) return;
            string sig = $"{s.SiegeSecondsLeft}|{s.SiegeShield}|{s.SiegeDefender}|{s.SiegeSealSide}|{s.SiegeSealSeconds}|" +
                         string.Join(",", s.SiegeKills.Select(k => k.Key + ":" + k.Value)) + "|" + s.SiegeSides.Count;
            if (sig == _sig) return;
            _sig = sig;
            int left = Mathf.Max(0, s.SiegeSecondsLeft);
            _time.Set($"Cerco  {left / 60:00}:{left % 60:00}");
            _shield.Set(s.SiegeShield ? "<color=#8fb8ff>escudo do defensor ativo</color>" : "<color=#ff9a7a>escudo caído</color>");
            bool sealing = s.SiegeSealSide >= 0;
            _seal.Show(sealing); _sealBar.Show(sealing);
            if (sealing)
            {
                string who = s.SiegeSides.TryGetValue(s.SiegeSealSide, out var w) ? w.Guild : $"lado {s.SiegeSealSide}";
                _seal.Set($"{who} está selando: {s.SiegeSealSeconds}/30 s");
                _sealBar.Set(s.SiegeSealSeconds / 30f);
            }
            var sides = s.SiegeSides.Keys.OrderBy(k => k).ToList();
            while (_rows.Count < sides.Count)
            {
                var cell = Kz.El("win-row", _sides);
                cell.style.marginLeft = 8; cell.style.marginRight = 8;
                var icon = Kz.El("", cell);
                icon.style.width = 18; icon.style.height = 18; icon.style.marginRight = 4;
                _rows.Add((icon, Kz.Text("", "kz-text", cell)));
            }
            for (int i = 0; i < _rows.Count; i++)
            {
                bool used = i < sides.Count;
                _rows[i].Icon.parent.Show(used);
                if (!used) continue;
                int side = sides[i];
                var (_, guild) = s.SiegeSides[side];
                var tex = SiegeIcons.ForSide(s, side);
                if (tex != null) _rows[i].Icon.style.backgroundImage = new StyleBackground(tex);
                string name = guild == "" ? "sem dona" : guild;
                _rows[i].Text.Set($"{name}  <b>{(s.SiegeKills.TryGetValue(side, out var k) ? k : 0)}</b>");
                _rows[i].Text.style.color = Color.Lerp(SiegeIcons.ColorFor(s, side), Color.white, 0.35f);
            }
        }
    }
}
