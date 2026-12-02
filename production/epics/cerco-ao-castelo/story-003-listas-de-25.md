# Story 003: Listas de 25 e seladores

> **Epic**: Cerco ao castelo
> **Status**: Ready
> **Layer**: Feature
> **Type**: Logic
> **Estimate**: M (3–4 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/castle-siege.md` §3.2 · **Requirement**: `TR-siege-007`
**ADR**: ADR-0015 Decisões 4–5, ADR-0016 Decisão 10 (`JoinedUtc` contra `LocksStartUtc`)

## Acceptance Criteria

- [ ] `SIEGE LIST ADD|REMOVE <herói>` e `SIEGE SEALER <herói>` pelo líder da principal (atacante ou dona), de quinta 12:00 até sábado 20:59; travada às 21:00.
- [ ] Até 25 por aliança; um herói só numa lista; quem entrou na guilda depois de quinta 12:00 não entra; seladores: o líder e um oficial da principal.
- [ ] Sem lista marcada, às 21:00 entram os 25 membros online de maior nível da aliança.

## Test Evidence

`Assets/Tests/EditMode/SiegeListTests.cs`.
