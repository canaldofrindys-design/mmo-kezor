# Story 004: Ranking semanal da Arena

> **Epic**: Arena do Crepúsculo
> **Status**: Complete (código; captura da aba no Unity com Alex)
> **Layer**: Feature
> **Type**: Logic
> **Estimate**: S (meio dia)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/event-arena.md` §3.8 (Open Question 1); ranking do Realm (ADR-0016, Decisão 14)

## Acceptance Criteria

- [x] `RankingEntry` guarda semana e pontos da Arena (`aw`, `ap` no JSON); `Ranking.AddArena` zera ao virar a semana.
- [x] Semana = segunda 00:00 de Brasília (`Ranking.ArenaWeekOf`).
- [x] Arena com prêmio (4+) soma os pontos de todos os lutadores; sem prêmio não soma.
- [x] `RANKING ARENA` com e sem Realm (`ArenaPointsSubmit`, `RankingQuery.ArenaWeek`).
- [x] Aba "Arena" na janela do ranking.
- [ ] Captura da aba no Unity.

## Completion Notes

**Completed**: 2026-12-02. `ArenaTests` (+2 testes, 2 ampliados) e `RankingRealmTests` (+1). O título do campeão fica para quando
houver um sistema de títulos.
