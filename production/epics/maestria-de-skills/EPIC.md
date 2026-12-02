# Epic: Maestria de skills (skills de mestre, sistema 28)

> **Layer**: Core
> **GDD**: `design/gdd/master-skills.md`, `design/gdd/progression.md` (Ascensão), `design/gdd/combat-and-skills.md`
> **Architecture Module**: `AscensionState` (partial `Mastery.cs`), `SkillMastery`, `CombatResolver.Resolve`, `Character.ManaCostOf`, `GameServer.Skills`, `SaveData`, cliente `AscensionWindow`
> **Status**: In Review
> **Engine Risk**: LOW
> **Stories**: 2 criadas em 2026-12-02
> **Manifest Version**: 2026-11-30

## Overview

As skills de mestre do MU, ao lado da Ascensão (decisão de Alex em 2026-11-29): cada nível de Ascensão dá 1 ponto de Maestria,
gasto em ranks (até 20) das skills que o herói conhece. Cada rank deixa a skill mais forte e mais barata.

## Stories

| # | Story | Type | Status |
|---|---|---|---|
| 001 | [Pontos, ranks, efeitos, protocolo e save](story-001-servidor.md) | Logic | Complete |
| 002 | [Aba Maestria na janela da Ascensão](story-002-janela.md) | UI | Complete (código; captura no Unity com Alex) |

## Definition of Done

- [x] Critérios do GDD com teste em `MasteryTests` (8 testes), menos a captura da janela.
- [ ] Captura da aba Maestria em `production/qa/evidence/` (editor Unity, com Alex).
- [ ] Alex aprova a fonte dos pontos e os números (Open Questions 1 e 2 do GDD).
