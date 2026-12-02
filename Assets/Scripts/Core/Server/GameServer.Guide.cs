// Guia da primeira hora no servidor (design/gdd/first-hour-guide.md): confere os sinais, dá o prêmio do passo cumprido e manda o
// passo atual ao cliente como "@EV GUIA;<passo>;<total>;<texto>" (passo 0 = concluído, texto vazio).
using Kezor.Core.Characters;
using Kezor.Core.Items;
using static Kezor.Core.Server.Protocol;

namespace Kezor.Core.Server
{
    public sealed partial class GameServer
    {
        /// <summary>Linha do guia para o cliente.</summary>
        internal static string GuideLine(GuideProgress g)
            => $"@EV GUIA;{g.Number};{GuideCatalog.Steps.Length};{(g.Current == null ? "" : Clean(g.Current.Text))}";

        /// <summary>Nível do último passo de nível do guia: acima dele o guia não serve mais.</summary>
        private static readonly int LastGuideLevel = LastLevelStep();

        private static int LastLevelStep()
        {
            int lv = 0;
            foreach (var s in GuideCatalog.Steps) if (s.Signal == GuideSignal.Level && s.Count > lv) lv = s.Count;
            return lv;
        }

        private void PushGuide(Character c) => Push(c, GuideLine(c.Guide));

        /// <summary>Registra um sinal do guia; se o passo fechou, dá o prêmio e mostra o próximo.</summary>
        private void GuideHit(Character c, GuideSignal signal, int value = 1)
        {
            if (c.Guide.Done) return;
            var done = c.Guide.Signal(signal, value);
            if (done == null) return;
            c.Gold += done.Gold;
            string prize = done.Gold > 0 ? $"+{done.Gold:N0} ouro".Replace(',', '.') : "";
            if (done.ItemId != 0 && ItemDatabase.Get(done.ItemId) is ItemDefinition def)
            {
                var it = new Item(def) { Quantity = done.ItemQty > 0 ? done.ItemQty : 1 };
                if (c.Inventory.TryAdd(it, out _)) prize += (prize == "" ? "" : ", ") + $"{it.Quantity} {def.Name}";
            }
            Sys(c, $"Guia: passo {c.Guide.Step} de {GuideCatalog.Steps.Length} cumprido! {prize}".TrimEnd());
            if (c.Guide.Done) Sys(c, GuideCatalog.Finished);
            PushGuide(c);
        }

        /// <summary>Sinais que dependem do estado do herói (sair da vila, nível): conferidos a cada tick, só enquanto o passo pede.</summary>
        private void GuideTick(Character c)
        {
            var cur = c.Guide.Current;
            if (cur == null) return;
            if (c.Guide.Step == 0 && c.Level > LastGuideLevel)
            {
                // herói que nem começou o guia e já passou do fim dele (nível dado pelo GM): o guia some sem prêmio. Quem já começou segue.
                c.Guide = GuideProgress.Completed();
                PushGuide(c);
                return;
            }
            if (cur.Signal == GuideSignal.LeftTown && !c.InSafeZone && !c.IsDead) GuideHit(c, GuideSignal.LeftTown);
            else if (cur.Signal == GuideSignal.Level && c.Level >= cur.Count) GuideHit(c, GuideSignal.Level, c.Level);
        }

        /// <summary>Sinais de comando que deu certo (resposta "OK").</summary>
        private void GuideAfterCommand(Character c, string cmd, string result)
        {
            if (c.Guide.Done || !result.StartsWith("OK")) return;
            switch (cmd)
            {
                case "ADD": GuideHit(c, GuideSignal.PointsSpent); break;
                case "EQUIP": GuideHit(c, GuideSignal.Equipped); break;
                case "USE": case "USEQ": GuideHit(c, GuideSignal.PotionUsed); break;
                case "SKILL": GuideHit(c, GuideSignal.SkillUsed); break;
                case "BUY": GuideHit(c, GuideSignal.Bought); break;
            }
        }
    }
}
