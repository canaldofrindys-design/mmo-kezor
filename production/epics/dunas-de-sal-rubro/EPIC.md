# Epic: Dunas de Sal Rubro (mapa 8, nível 200–250)

> **Layer**: Core
> **GDD**: `design/gdd/map-salt-dunes.md`, `design/gdd/maps-and-events.md` §3.9 (roteiro do sistema 27)
> **Architecture Module**: `MapDefinition` (obstáculos, caixas, portais, `/warp`), `MonsterDefinition` + `SpawnGroup`, cliente `WorldBuilder.Dunes`
> **Status**: In Review
> **Engine Risk**: LOW (peças da Escarpa e das muralhas da Fortaleza)
> **Stories**: 2 criadas em 2026-12-02
> **Manifest Version**: 2026-11-30

## Overview

Terceiro mapa do roteiro 120–400. Deserto aberto de areia avermelhada e sal, com quatro monstros novos (206, 218, 230, 242) e o
chefe Tirano de Sal Rubro (248) dentro do Templo de Sal (quatro muralhas com uma passagem em cada lado). Chega-se pelo portal atrás
do cume do Pico ou por `/warp DUNAS`. Nada de regra nova no servidor.

## Stories

| # | Story | Type | Status |
|---|---|---|---|
| 001 | [Mapa, portais e monstros no servidor](story-001-mapa-e-monstros.md) | Logic | Complete |
| 002 | [Cena e monstros no cliente](story-002-cliente.md) | Visual/Feel | Complete (código; captura no Unity com Alex) |

## Definition of Done

- [x] Todos os critérios do GDD com teste em `SaltDunesTests`, menos a captura do cliente.
- [ ] Captura da cena em `production/qa/evidence/` (editor Unity, com Alex).
- [ ] Alex revisa os números da proposta (§3.2 e Tuning Knobs).
