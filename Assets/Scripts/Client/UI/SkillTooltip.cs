using System.Collections.Generic;
using Kezor.Core.Combat;
using Kezor.Core.Net;

namespace Kezor.Client.UI
{
    /// <summary>Dica de uma skill (barra de atalhos e janela de skills): custos, requisitos, de onde vem e o efeito.</summary>
    public static class SkillTooltip
    {
        /// <summary>A skill pode sair agora: o herói tem e cumpre os requisitos (atributos totais).</summary>
        public static bool Usable(SkillDefinition sk, PlayerInfo me) =>
            me.HasSkill(sk.Id) && me.Level >= sk.ReqLevel && me.Str >= sk.ReqStrength && me.Agi >= sk.ReqAgility && me.Ene >= sk.ReqEnergy && me.Cmd >= sk.ReqCommand;

        public static string Build(SkillDefinition sk, PlayerInfo me, string footer = "")
        {
            var lines = new List<string>
            {
                $"<b><color=#ffb347>{sk.Name}</color></b>   <color=#8fa8ff>{sk.ManaCost} MP</color>" + (sk.AgCost > 0 ? $"   <color=#e8c27a>{sk.AgCost} AG</color>" : ""),
            };
            string req = sk.RequirementText();
            if (req != "")
            {
                bool ok = me.Level >= sk.ReqLevel && me.Str >= sk.ReqStrength && me.Agi >= sk.ReqAgility && me.Ene >= sk.ReqEnergy && me.Cmd >= sk.ReqCommand;
                lines.Add(ok ? $"<color=#7d7366>Requer {req}</color>" : $"<color=#ff6a5a>Requer {req}</color>");
            }
            lines.Add(sk.Description);
            var tags = new List<string>();
            if (sk.FlatDamage > 0) tags.Add($"dano da skill +{sk.FlatDamage}~{sk.FlatDamage + sk.FlatDamage / 2}");
            if (sk.Hits > 1) tags.Add($"{sk.Hits} golpes");
            if (sk.AreaRadius > 0) tags.Add($"área {sk.AreaRadius:0.#} m");
            if (sk.Cooldown > 0) tags.Add($"recarga {sk.Cooldown:0.#} s");
            if (sk.Duration > 0) tags.Add($"dura {sk.Duration:0} s");
            if (sk.PartyBuff) tags.Add("vale para o grupo por perto");
            if (!sk.NeedsTarget) tags.Add("sem alvo");
            if (tags.Count > 0) lines.Add($"<color=#b9ad97>{string.Join(" · ", tags)}</color>");
            if (!me.HasSkill(sk.Id))
                lines.Add(sk.Source == SkillSource.Weapon
                    ? "<color=#ff9a3c>Vem de uma arma (ou escudo) com a opção Skill, enquanto equipada.</color>"
                    : $"<color=#ff9a3c>Ainda não aprendida: use o item {SkillCatalog.BookName(sk)}" +
                      (sk.BookDropLevel > 0 ? $" (cai de monstros nível {sk.BookDropLevel}+{(sk.BookDropLevel <= SkillCatalog.ShopDropLevel ? "; a Mercadora Tália vende" : "")})" : "") + ".</color>");
            else if (sk.Source == SkillSource.Weapon) lines.Add("<color=#6dff9e>◆ Skill da arma equipada</color>");
            if (footer != "") lines.Add($"<color=#7d7366>{footer}</color>");
            return string.Join("\n", lines);
        }

        /// <summary>Tecla do atalho (0–8 = "1"–"9", 9 = "0").</summary>
        public static string KeyOf(int slot) => slot >= 0 && slot < KeyBinds.SkillIds.Length ? KeyBinds.Label(KeyBinds.SkillIds[slot]) : "";   // tecla escolhida em Opções ▸ Teclas
    }
}
