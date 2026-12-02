# Story 001: Estado do castelo e fases da semana no Realm

> **Epic**: Cerco ao castelo
> **Status**: Complete
> **Layer**: Feature
> **Type**: Logic
> **Estimate**: M (3–5 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/castle-siege.md` §3.1, §3.7 · **Requirement**: `TR-siege-001`, `TR-siege-005`, `TR-siege-008`
**ADR**: ADR-0013 Decisão 4 (`SiegeCalendar`, `SiegePhaseChanged`), ADR-0015 Decisões 4, 9 e 11, ADR-0016 Decisão 7

## Acceptance Criteria

- [x] O `Realm` guarda o estado do castelo (`realm:cerco`): dona, níveis das estruturas e imposto; carrega ao ligar e grava quando muda.
- [x] O `Realm` acompanha a fase do `SiegeCalendar` com `PhaseAt(max(último, agora))` e manda `SiegePhaseChanged(fase, travas, próxima)` a todos os `World` quando muda, ao ligar e quando um `World` se registra.
- [x] Guilda dona que se dissolve perde o castelo (dona nula, níveis ficam com o castelo, no mesmo lote).
- [x] `SIEGE INFO` responde a fase, a dona e o horário da próxima fase (horário de Brasília).

## Test Evidence

`Assets/Tests/EditMode/SiegeStateTests.cs` (relógio falso).

## Completion Notes

**Completed**: 2026-12-02 · **Tests**: `SiegeStateTests` (6) e `WriterRepositoryTests.CastleState_IsSavedAndReadThroughTheWriter`; mutações (sem o gancho da dissolução, sem o `max(último, agora)`, sem a conferência da dona ao ligar) quebram um teste cada.
**Desvio**: a dona dissolvida e o castelo saem em dois lotes seguidos na fila do gravador, não num lote só. Se o processo cair entre os dois, o Realm confere ao ligar: dona que não existe perde o castelo (`FixCastleOwner`). O resultado é o mesmo do lote único.
