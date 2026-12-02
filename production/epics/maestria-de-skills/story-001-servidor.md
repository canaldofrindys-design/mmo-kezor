# Story 001: Pontos, ranks, efeitos, protocolo e save

> **Epic**: Maestria de skills
> **Status**: Complete
> **Layer**: Core
> **Type**: Logic
> **Estimate**: M (um dia)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/master-skills.md` §3.1–3.5

## Acceptance Criteria

- [x] `MasteryPoints = nível de Ascensão − gasto na Maestria`, separado dos pontos da Árvore.
- [x] Ranks 1–20 com custo `⌊(r−1)/5⌋+1`; só skills da classe que o herói tem agora; trancada antes do 400.
- [x] Dano +2%/rank no `CombatResolver` (só skills, não o ataque básico); mana −1%/rank em todo gasto de mana de skill.
- [x] Buff, estandarte, eco e lentidão +3%/rank (efeito e duração); chaga +2%/rank.
- [x] `MST INFO|LEARN|RESET`; `@ASC` com pontos e ranks de Maestria; `asc.mastery` no save, com saneamento na carga.

## Completion Notes

**Completed**: 2026-12-02. `MasteryTests` (8 testes); suíte inteira verde.

- `AscensionState` virou `partial`: a Maestria fica em `Core/Characters/Mastery.cs`, junto com as regras (`SkillMastery`).
- Os cinco lugares que liam `skill.ManaCost` para gastar ou conferir mana agora usam `Character.ManaCostOf`.
