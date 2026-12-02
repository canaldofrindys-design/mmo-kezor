# Story 002: Cena e monstros no cliente

> **Epic**: Pico da Geada Eterna
> **Status**: Complete (código; captura no Unity pendente com Alex)
> **Layer**: Presentation
> **Type**: Visual/Feel
> **Estimate**: S (algumas horas)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/map-frost-peak.md` §3.3 · **Art bible**: paleta em `design/art/paleta.json` (`pico_geada_eterna`, `portais.pico`, `ambiente_mapas.pico`)

## Acceptance Criteria

- [x] Cena da Escarpa reaproveitada: chão que sobe até o platô do cume, rochas do anel como penhascos com capa de gelo, trono de gelo.
- [x] Sem a marca rubra da Fenda; nevasca mais forte; luz e névoa próprias.
- [x] Os 5 monstros com tinta própria sobre modelos existentes.
- [ ] Captura em `production/qa/evidence/` (precisa do editor Unity).

## Completion Notes

**Completed**: 2026-12-02 (código). O cliente compila no `Build/ClientCheck` só com os 6 erros antigos (KezorUrp/Painter2D).

- `WorldBuilder.Frost.cs`: `IsPeak`, `IsPeakRock`, subida até o cume em `FrostHeight`, gelo do cume em `FrostColor`, `BuildPeakThrone`.
- `WorldBuilder`, `WorldBuilder.Terrain`, `WorldBuilder.Maps` (cor do portal), `MinimapTexture`, `AmbientFx` (nevasca),
  `LowPoly.ApplyEnvironment` e `Models.MonsterSkins` ganharam o caso do Pico.
