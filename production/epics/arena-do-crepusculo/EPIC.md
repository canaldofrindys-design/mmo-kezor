# Epic: Arena do Crepúsculo (evento PvP por rodadas, nível 100+)

> **Layer**: Core
> **GDD**: `design/gdd/event-arena.md`, `design/gdd/maps-and-events.md` §3.9 (eventos do sistema 27)
> **Architecture Module**: agenda de eventos (ADR-0013), `GameServer.Arena`, desvio do PvP no mapa 12 (`CanAttackPlayer`, `OnPlayerKilled`; ADR-0015 Decisão 2), `MapDefinition.EventOnly`, cliente `WorldBuilder.Arena` (+ `ArenaTwilight`) e HUD
> **Status**: In Review
> **Engine Risk**: LOW
> **Stories**: 2 criadas em 2026-12-02
> **Manifest Version**: 2026-11-30

## Overview

PvP organizado de todos contra todos em 3 rodadas, nas horas ímpares às :15. O crepúsculo fecha o fosso; abates e ficar de pé dão
pontos; o pódio leva runas e ouro com 4 lutadores ou mais. Sem PK, sem perda. Fecha os eventos planejados do roteiro.

## Stories

| # | Story | Type | Status |
|---|---|---|---|
| 001 | [Arena, rodadas, crepúsculo, pontos, agenda e prêmio no servidor](story-001-servidor.md) | Logic | Complete |
| 002 | [Fosso, anel do crepúsculo e placar no cliente](story-002-cliente.md) | Visual/Feel | Complete (código; captura no Unity com Alex) |
| 003 | [Espectadores na arquibancada](story-003-espectadores.md) | Logic | Complete |
| 004 | [Ranking semanal da Arena](story-004-ranking-semanal.md) | Logic | Complete (código; captura no Unity com Alex) |

## Definition of Done

- [x] Critérios do GDD com teste em `ArenaTests` (12 testes), menos a captura do cliente.
- [ ] Captura do fosso, do anel e da faixa da rodada em `production/qa/evidence/` (editor Unity, com Alex).
- [ ] Playtest de PvP entre classes com Alex (Open Question 2 do GDD).
