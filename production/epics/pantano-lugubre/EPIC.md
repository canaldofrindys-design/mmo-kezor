# Epic: Pântano Lúgubre (mapa 9, nível 250–300)

> **Layer**: Core
> **GDD**: `design/gdd/map-gloom-marsh.md`, `design/gdd/maps-and-events.md` §3.9 (roteiro do sistema 27)
> **Architecture Module**: `MapDefinition` (poças, portais, `/warp`), `MonsterDefinition` + `SpawnGroup`, cliente `WorldBuilder.Maps` (montagem do Pântano)
> **Status**: In Review
> **Engine Risk**: LOW (peças do Pântano de Turfa Negra)
> **Stories**: 2 criadas em 2026-12-02
> **Manifest Version**: 2026-11-30

## Overview

Quarto mapa do roteiro 120–400. Brejo escuro e aberto, com quatro monstros novos (256, 268, 280, 292) e o chefe Afogador Ancestral
(298) numa ilha cercada por um anel de poças com só duas passagens. É o primeiro mapa depois do 256, onde a curva do MU deixa cada nível
mais lento (o GDD mostra os abates por nível). Chega-se pelo portal atrás do Templo de Sal das Dunas ou por `/warp LUGUBRE`.

## Stories

| # | Story | Type | Status |
|---|---|---|---|
| 001 | [Mapa, portais e monstros no servidor](story-001-mapa-e-monstros.md) | Logic | Complete |
| 002 | [Cena e monstros no cliente](story-002-cliente.md) | Visual/Feel | Complete (código; captura no Unity com Alex) |

## Definition of Done

- [x] Todos os critérios do GDD com teste em `GloomMarshTests`, menos a captura do cliente.
- [ ] Captura da cena em `production/qa/evidence/` (editor Unity, com Alex).
- [ ] Alex revisa os números da proposta e o ritmo depois do 256 (Open Question 1 do GDD).
