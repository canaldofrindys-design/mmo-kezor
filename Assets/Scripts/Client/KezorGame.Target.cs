using System.Linq;
using UnityEngine;
using Kezor.Core.Combat;
using Kezor.Core.Net;
using Kezor.Core;
using Kezor.Core.World;

namespace Kezor.Client
{
    /// <summary>
    /// Alvo travado (Direção 2.0, design/gdd/combate-de-grupo.md): Tab trava no monstro mais perto (e roda entre os próximos),
    /// F ataca o alvo travado, os números 1–0 usam a skill do atalho direto nele e Y assiste o líder do grupo (o servidor
    /// devolve o alvo dele). O clique continua funcionando como antes.
    /// </summary>
    public sealed partial class KezorGame
    {
        /// <summary>Distância máxima para o Tab achar alvos.</summary>
        public const float TabRange = 25f;

        private bool LockedTargetAlive(out EntityState? e) =>
            State.Entities.TryGetValue(_selectedTarget, out e) && e!.Kind != EntityKind.Drop && e.Hp > 0;

        /// <summary>Tab, F e Y; solta o alvo que morreu ou sumiu.</summary>
        private void TickTargeting()
        {
            if (_selectedTarget != 0 && !LockedTargetAlive(out _)) _selectedTarget = 0;
            if (InputK.KeyDown(KeyCode.Tab)) CycleTarget();
            if (InputK.KeyDown(KeyCode.F) && _selectedTarget != 0) Send($"ATTACK {_selectedTarget}");
            if (InputK.KeyDown(KeyCode.Y)) AssistLeader();
        }

        /// <summary>Trava no próximo monstro vivo por ordem de distância (o primeiro Tab pega o mais perto).</summary>
        private void CycleTarget()
        {
            var me = State.Me;
            var list = State.Entities.Values
                .Where(e => e.Kind == EntityKind.Monster && e.Hp > 0 && MathK.Dist(me.X, me.Z, e.X, e.Z) <= TabRange)
                .OrderBy(e => MathK.Dist(me.X, me.Z, e.X, e.Z)).Select(e => e.Id).ToList();
            if (list.Count is 0) { _selectedTarget = 0; return; }
            int at = list.IndexOf(_selectedTarget);
            _selectedTarget = list[(at + 1) % list.Count];
        }

        /// <summary>Usa a skill do atalho no alvo travado (ou sem alvo, se for buff/estandarte/invocação/cura).</summary>
        private void CastOnLockedTarget(int slot)
        {
            if (_selectedTarget == 0 || !LockedTargetAlive(out _)) return;
            var sk = BarSkill(slot);
            if (sk == null || !State.Me.HasSkill(sk.Id)) return;
            Send(sk.NeedsTarget ? $"SKILL {sk.Id} {_selectedTarget}" : $"SKILL {sk.Id} 0");
        }

        /// <summary>Y: assiste o líder do grupo (ou o primeiro membro, se o líder sou eu).</summary>
        private void AssistLeader()
        {
            if (State.PartyMembers.Count == 0) { State.AddLog("err", "Sem grupo para assistir."); return; }
            var mate = State.PartyMembers.FirstOrDefault(m => m.id == State.PartyLeaderId && m.id != State.Me.Id);
            if (mate.name == null) mate = State.PartyMembers.FirstOrDefault(m => m.id != State.Me.Id);
            if (mate.name == null) return;
            Send($"ASSIST {mate.name}", rep =>
            {
                if (rep.StartsWith("OK alvo ") && int.TryParse(rep.Substring(8), out var id)) _selectedTarget = id;
            });
        }
    }
}
