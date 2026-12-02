# Story 005: Mapa 5/105 e estruturas

> **Epic**: Cerco ao castelo
> **Status**: Ready
> **Layer**: Feature
> **Type**: Integration
> **Estimate**: L (1–2 dias, sem a arte final)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/castle-siege.md` §3.3 · **Requirement**: `TR-siege-003`
**ADR**: ADR-0015 Migration Plan passo 3

## Acceptance Criteria

- [ ] Mapa 5 (Fortaleza comum, só dona e aliadas fora da batalha) e mapa 105 (batalha, `ArtMapId = 5`) com portal no Vale.
- [ ] Estruturas como combatentes sem esquiva: 3 portões em sequência, 4 estátuas (escudo da Torre do Selo), 4 torres de guarda, Torre do Selo com 3 pedestais, pontos de renascer por lado.
- [ ] Estátua recupera % da vida por segundo sem herói atacante vivo a 15 m; destruída não volta até a inversão.
- [ ] Layout em cinza (greybox) aprovado; a arte final segue a art bible (pendente: seções 5–9).

## Test Evidence

`Assets/Tests/EditMode/SiegeStructureTests.cs`; captura do greybox em `production/qa/evidence/`.
