# Epic: Cidadela Partida (mapa 10, nível 300–400)

> **Layer**: Core
> **GDD**: `design/gdd/map-broken-citadel.md`, `design/gdd/maps-and-events.md` §3.9 (roteiro do sistema 27)
> **Architecture Module**: `MapDefinition` (chão em retângulos, portais, `/warp`), `MonsterDefinition` + `SpawnGroup`, cliente `WorldBuilder.Maps` (masmorra)
> **Status**: In Review
> **Engine Risk**: LOW (mesmas peças das Catacumbas)
> **Stories**: 2 criadas em 2026-12-02
> **Manifest Version**: 2026-11-30

## Overview

Último mapa do roteiro 120–400. Masmorra de sete salões em ruínas, com cinco monstros novos (310, 330, 350, 370, 388) e o chefe Rei
Partido (398). Fecha a corrente de portais Escarpa → Catacumbas → Pico → Dunas → Lúgubre → Cidadela. Nada de regra nova no servidor.

## Stories

| # | Story | Type | Status |
|---|---|---|---|
| 001 | [Mapa, portais e monstros no servidor](story-001-mapa-e-monstros.md) | Logic | Complete |
| 002 | [Cena e monstros no cliente](story-002-cliente.md) | Visual/Feel | Complete (código; captura no Unity com Alex) |

## Definition of Done

- [x] Todos os critérios do GDD com teste em `BrokenCitadelTests`, menos a captura do cliente.
- [ ] Captura da cena em `production/qa/evidence/` (editor Unity, com Alex).
- [ ] Alex revisa os números da proposta e o ritmo do 300–400 (Open Question 1 do GDD).
