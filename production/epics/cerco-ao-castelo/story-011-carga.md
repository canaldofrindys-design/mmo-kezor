# Story 011: Carga: cerco com 100 heróis no orçamento

> **Epic**: Cerco ao castelo
> **Status**: Ready
> **Layer**: Feature
> **Type**: Integration
> **Estimate**: M (meio dia)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/castle-siege.md` Acceptance Criteria · **Requirement**: `TR-siege-010`
**ADR**: ADR-0014 (cenário b do soak), ADR-0007 Decisão 8

## Acceptance Criteria

- [ ] Bots no cenário `cerco` (4 lados × 25) com o `World` 0: tick de 33 ms no p99 e banda dentro da meta.
- [ ] No PC de referência, 16,6 ms por quadro com 100 heróis no mapa (Alex).

## Test Evidence

`production/qa/evidence/soak-baseline.md` (seção do cerco).
