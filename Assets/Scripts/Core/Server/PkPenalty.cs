#nullable enable
using System;
using System.Collections.Generic;
using Kezor.Core.Characters;
using Kezor.Core.Items;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Perda de item do caótico ao morrer (pvp-e-karma.md §3.5): um herói com karma tem chance
    /// de deixar cair <b>um</b> item, sorteado entre o equipamento e a mochila; itens vinculados não caem
    /// (<see cref="ItemRules.CanLeaveOwner(Item, LeaveReason)"/> com <see cref="LeaveReason.PkDrop"/>).
    /// </summary>
    /// <example><code>
    /// var pick = PkPenalty.Pick(heroi, rng);   // null = nada cai
    /// if (pick != null) { /* tira pick.Value.Item do herói e põe no chão sem dono */ }
    /// </code></example>
    public static class PkPenalty
    {
        /// <summary>Chance base de o caótico perder um item ao morrer, mais <see cref="ChancePerPk"/> por abate, até <see cref="MaxChance"/>.</summary>
        public const int BaseChance = 10, ChancePerPk = 3, MaxChance = 60;

        /// <summary>Chance, em %, de o herói perder um item ao morrer: só o caótico (karma &gt; 0), pelos abates de inocentes.</summary>
        public static int ChanceFor(Character c) => !c.IsChaotic ? 0 : Math.Min(MaxChance, BaseChance + ChancePerPk * Math.Max(0, c.PkCount));

        /// <summary>O item sorteado: no equipamento (<c>Slot</c> ≠ None) ou na mochila (<c>InvSlot</c> ≥ 0).</summary>
        public readonly struct Dropped
        {
            public readonly EquipSlot Slot;
            public readonly int InvSlot;
            public readonly Item Item;
            public Dropped(EquipSlot slot, int invSlot, Item item) { Slot = slot; InvSlot = invSlot; Item = item; }
        }

        /// <summary>Rola a chance do grau e sorteia o item que cai; null quando a chance falha ou não há item que possa cair.</summary>
        public static Dropped? Pick(Character c, IRandom rng)
        {
            int chance = ChanceFor(c);
            if (chance <= 0 || !rng.Roll(chance)) return null;
            var pool = new List<Dropped>();
            foreach (var kv in c.Equipment)
                if (ItemRules.CanLeaveOwner(kv.Value, LeaveReason.PkDrop)) pool.Add(new Dropped(kv.Key, -1, kv.Value));
            foreach (var (slot, it) in c.Inventory.Items())
                if (ItemRules.CanLeaveOwner(it, LeaveReason.PkDrop)) pool.Add(new Dropped(EquipSlot.None, slot, it));
            return pool.Count == 0 ? (Dropped?)null : pool[rng.Next(0, pool.Count)];
        }
    }
}
