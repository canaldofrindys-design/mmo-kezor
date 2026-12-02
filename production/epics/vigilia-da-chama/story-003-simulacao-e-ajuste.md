# Story 003: Simulação de grupo e ajuste do Devorador

> **Epic**: Vigília da Chama
> **Status**: Complete
> **Layer**: Feature
> **Type**: Config/Data
> **Estimate**: S (meio dia)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/event-vigil.md` §3.3, §3.4, Tuning Knobs e "Simulação"

## Acceptance Criteria

- [x] `Build/Sim`: simulação no próprio processo da Vigília e da Arena, com tempo de tick.
- [x] Grupo médio (12 heróis nível 170, equipados) vence; grupo pequeno no começo da faixa (6 heróis nível 170) perde.
- [x] Tick p99 abaixo de 5 ms com 24 heróis na Vigília e 60 lutadores na Arena (orçamento 33 ms, ADR-0014).

## Completion Notes

**Completed**: 2026-12-02. Evidência: `production/qa/evidence/eventos-simulacao.md`.

- Ajuste: Devorador 240 000 → 180 000 de vida; `VigilDuration` 600 → 720 s (dentro da faixa segura 420–900).
- Sem ajuste, 12 heróis nível 170 perdiam por tempo com o Devorador a 37%.
- Suíte inteira verde depois do ajuste (os testes da Vigília não dependem desses dois números).
