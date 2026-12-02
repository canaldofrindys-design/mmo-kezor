# Epic: Catacumbas de Ossário (mapa 6, nível 120–160)

> **Layer**: Core
> **GDD**: `design/gdd/map-catacombs.md`, `design/gdd/maps-and-events.md` §3.9 (roteiro do sistema 27)
> **Architecture Module**: `MapDefinition` (chão em retângulos, portais, `/warp`), `MonsterDefinition` + `SpawnGroup`, cliente `WorldBuilder`
> **Status**: In Review
> **Engine Risk**: LOW (mesmas peças da Cripta e da Escarpa)
> **Stories**: 2 criadas em 2026-12-02
> **Manifest Version**: 2026-11-30

## Overview

Primeiro mapa do roteiro 120–400. Masmorra fechada de cinco salões embaixo da Escarpa, com quatro monstros novos (124, 134, 144,
152) e o chefe Arquiconde de Ossário (158). Reaproveita tudo o que a Cripta e a Escarpa já usam: chão por retângulos, portal com
nível mínimo, `/warp`, experiência pela fórmula `BaseExpFor` e drops pelas regras comuns. Nada de regra nova no servidor.

## Stories

| # | Story | Type | Status |
|---|---|---|---|
| 001 | [Mapa, portais e monstros no servidor](story-001-mapa-e-monstros.md) | Logic | Complete |
| 002 | [Cena e monstros no cliente](story-002-cliente.md) | Visual/Feel | Complete (código; captura no Unity com Alex) |

## Definition of Done

- [x] Todos os critérios do GDD com teste em `CatacombsTests`, menos a captura do cliente.
- [ ] Captura da cena em `production/qa/evidence/` (editor Unity, com Alex).
- [ ] Alex revisa os números da proposta (§3.2 e Tuning Knobs).
