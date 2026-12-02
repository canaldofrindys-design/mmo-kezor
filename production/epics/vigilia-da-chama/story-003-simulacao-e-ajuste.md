# Story 003: Simulação de grupo da Vigília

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

- [x] `Build/Sim`: simulação no próprio processo da Vigília, da Arena e dos chefes do roteiro, com tempo de tick.
- [x] Grupo médio (12 heróis nível 160–170, equipados, com skills) vence; grupo pequeno no começo da faixa (6 heróis) perde.
- [x] Tick p99 abaixo de 5 ms com 24 heróis na Vigília e 60 lutadores na Arena (orçamento 33 ms, ADR-0014).

## Completion Notes

**Completed**: 2026-12-02. Evidência: `production/qa/evidence/eventos-simulacao.md`. Números do GDD confirmados, sem mudança.

- Um ajuste feito com a simulação só de golpe básico (Devorador 180 000, evento 720 s) foi desfeito quando a simulação com skills
  mostrou que ele deixava 6 heróis nível 160 vencerem.
