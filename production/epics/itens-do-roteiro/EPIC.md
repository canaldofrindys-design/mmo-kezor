# Epic: Itens do roteiro 120–400

> **Layer**: Core
> **GDD**: `design/gdd/items-high-tier.md`, `design/gdd/items-and-forge.md`, mapas do roteiro (`map-*.md`)
> **Architecture Module**: `ItemDatabase.HighTierWeapon`, `MonsterDefinition.SpecialDrops`, cliente `Gear.WeaponModels` / `WeaponTints`
> **Status**: In Review
> **Engine Risk**: LOW
> **Stories**: 1 criada em 2026-12-02
> **Manifest Version**: 2026-11-30

## Overview

Até aqui o item de maior nível de drop era 80. Três faixas de armas (Ossário 140, Sal Rubro 210, Cidadela Partida 310), uma por
classe, escaladas das armas da Geada Rubra, e três joias. Os chefes do roteiro sempre deixam uma arma da sua faixa.

## Stories

| # | Story | Type | Status |
|---|---|---|---|
| 001 | [Armas, joias e drops dos chefes](story-001-armas-e-joias.md) | Logic | Complete (código; captura no Unity com Alex) |

## Definition of Done

- [x] Critérios do GDD com teste em `HighTierItemTests` (13 casos), menos a captura.
- [ ] Captura das armas na mão e dos ícones em `production/qa/evidence/` (editor Unity, com Alex).
- [ ] Alex aprova as faixas, a fórmula e as joias.
