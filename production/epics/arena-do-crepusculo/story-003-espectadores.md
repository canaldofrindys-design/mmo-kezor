# Story 003: Espectadores na arquibancada

> **Epic**: Arena do Crepúsculo
> **Status**: Complete
> **Layer**: Feature
> **Type**: Logic
> **Estimate**: S (meio dia)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/event-arena.md` §3.7 (Open Question 3)

## Acceptance Criteria

- [x] Depois do início, `/warp ARENA` e o portal levam como espectador (fora do ranking, sem atacar nem ser atacado).
- [x] Lutador que sai depois do início não volta às rodadas; os pontos ficam; se voltar, assiste.
- [x] Quem não luta e sai da arquibancada durante a rodada volta para ela; o crepúsculo não o queima.
- [x] `@EV ARENA` ganha o campo 9 (espectador); o HUD mostra "assistindo da arquibancada". Cliente antigo ignora o campo.

## Completion Notes

**Completed**: 2026-12-02. `ArenaTests` (+2 testes, 1 ajustado: antes o `/warp` depois do início dava erro). O teste do lutador que
volta foi visto falhando sem o filtro `Left` em `ArenaFightersHere`.
