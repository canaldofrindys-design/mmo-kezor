# Story 006: Melhorias das estruturas com a Runa da Muralha

> **Epic**: Cerco ao castelo
> **Status**: Ready
> **Layer**: Feature
> **Type**: Logic
> **Estimate**: S (2–3 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/castle-siege.md` §3.3, `design/gdd/items-and-forge.md` (Runa da Muralha) · **Requirement**: `TR-siege-003`, `TR-siege-005`
**ADR**: ADR-0015 Decisão 4

## Acceptance Criteria

- [ ] Item novo Runa da Muralha (joia, empilhável, trocável), drop 1‰ em monstros nível 80+.
- [ ] `SIEGE UPGRADE <estrutura> <VIDA|DEFESA>` só pelo líder da dona, só na `Preparation`, com o Capitão: runas do inventário e ouro do cofre (tabela do §3.3); níveis 0–3 gravados em `realm:cerco`.

## Test Evidence

`Assets/Tests/EditMode/SiegeUpgradeTests.cs`.
