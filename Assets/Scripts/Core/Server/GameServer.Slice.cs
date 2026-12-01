// VERTICAL SLICE - NOT FOR PRODUCTION
// Validation Question: um jogador novo sai da vila, caça um Eclipse e tenta +6 -> +7 na Forja em até 10 min?
// Date: 2026-11-30 (prototypes/kezor-vertical-slice/PLAN.md)
using Kezor.Core.Characters;
using Kezor.Core.Items;

namespace Kezor.Core.Server
{
    public sealed partial class GameServer
    {
        /// <summary>Objetivo da fatia, mostrado ao entrar no mundo (aviso do chat).</summary>
        internal const string SliceObjectiveNotice =
            "@EV CHAT;notice;Objetivo;Cace fora da vila até cair uma Runa do Eclipse. Depois, na mochila (I), clique na runa e solte em cima da sua arma +6 (que precisa estar na mochila) para tentar o +7.";

        /// <summary>Modo fatia: sobe o herói recém-criado ao nível de início e distribui os pontos pelo papel da classe.</summary>
        private static void ApplySliceStart(Character c)
        {
            while (c.Level < ServerOptions.SliceStartLevel) c.GainExperience(Character.ExpToNext(c.Level));
            int pts = c.FreePoints;
            if (c.Def.CastsMagic)
            {
                c.AddPoints(StatType.Energy, pts * 2 / 3, out _);
                c.AddPoints(StatType.Vitality, c.FreePoints, out _);
            }
            else
            {
                c.AddPoints(StatType.Strength, pts / 2, out _);
                c.AddPoints(StatType.Agility, pts / 4, out _);
                c.AddPoints(StatType.Vitality, c.FreePoints, out _);
            }
            // herói de nível 15 de verdade já teria o conjunto de couro completo (o início normal só dá armadura e botas)
            foreach (var def in new[] { ItemDatabase.LeatherHelm, ItemDatabase.LeatherPants, ItemDatabase.LeatherGloves })
                if (c.Inventory.TryAdd(new Item(def), out var slot)) c.Equip(slot, out _);
            c.Hp = c.MaxHp; c.Mp = c.MaxMp;
        }
    }
}
