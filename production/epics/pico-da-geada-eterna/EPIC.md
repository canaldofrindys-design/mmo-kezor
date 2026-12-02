# Epic: Pico da Geada Eterna (mapa 7, nível 160–200)

> **Layer**: Core
> **GDD**: `design/gdd/map-frost-peak.md`, `design/gdd/maps-and-events.md` §3.9 (roteiro do sistema 27)
> **Architecture Module**: `MapDefinition` (obstáculos, portais, `/warp`), `MonsterDefinition` + `SpawnGroup`, cliente `WorldBuilder.Frost`
> **Status**: In Review
> **Engine Risk**: LOW (mesmas peças da Escarpa)
> **Stories**: 2 criadas em 2026-12-02
> **Manifest Version**: 2026-11-30

## Overview

Segundo mapa do roteiro 120–400. Encosta aberta e gelada que sobe até um cume cercado por oito rochas, com quatro monstros novos
(164, 174, 184, 194) e a chefe Rainha da Geada Eterna (198). Chega-se pelo portal do Salão do Trono das Catacumbas ou por `/warp PICO`.
Nada de regra nova no servidor: mapa aberto como a Escarpa, experiência por `BaseExpFor`, drops pelas regras comuns.

## Stories

| # | Story | Type | Status |
|---|---|---|---|
| 001 | [Mapa, portais e monstros no servidor](story-001-mapa-e-monstros.md) | Logic | Complete |
| 002 | [Cena e monstros no cliente](story-002-cliente.md) | Visual/Feel | Complete (código; captura no Unity com Alex) |

## Definition of Done

- [x] Todos os critérios do GDD com teste em `FrostPeakTests`, menos a captura do cliente.
- [ ] Captura da cena em `production/qa/evidence/` (editor Unity, com Alex).
- [ ] Alex revisa os números da proposta (§3.2 e Tuning Knobs).
