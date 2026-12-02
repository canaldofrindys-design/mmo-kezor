# Story 011: Carga: cerco com 100 heróis no orçamento

> **Epic**: Cerco ao castelo
> **Status**: Complete (servidor; o quadro no PC de referência fica com Alex)
> **Layer**: Feature
> **Type**: Integration
> **Estimate**: M (meio dia)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/castle-siege.md` Acceptance Criteria · **Requirement**: `TR-siege-010`
**ADR**: ADR-0014 (cenário b do soak), ADR-0007 Decisão 8

## Acceptance Criteria

- [x] Bots no cenário `cerco` (4 lados × 25) com o `World` 0: tick de 33 ms no p99 e banda dentro da meta.
- [ ] No PC de referência, 16,6 ms por quadro com 100 heróis no mapa (Alex).

## Test Evidence

`production/qa/evidence/soak-baseline.md` (seção do cerco).

## Completion Notes

**Completed**: 2026-12-02 (servidor) · **Tests**: `SiegeLoadTests` (4×25 no World 0, 60 s a 30 Hz: tick p99 5,2 ms, banda média
23,4 KB/s por cliente), `PathingPerfTests` (+2). Números e achado em `production/qa/evidence/soak-baseline.md` (seção do cerco).

**Desvio**: a carga roda no próprio processo (o World 0 com 100 sessões e o mesmo `Handle`/`Tick` da rede), não com o `Kezor.Bots` por
TCP. Levar 100 bots à batalha pela rede exige guildas, inscrição e o relógio de sábado 21:00; o teste mede o que a meta pede (tick e
banda da batalha) sem isso. A rodada por TCP fica para a story 003 do soak, no VPS.
O critério do quadro de 16,6 ms no PC de referência continua com Alex (precisa do Unity).
