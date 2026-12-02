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

**Completed**: 2026-12-02 (código). O cliente compila no `Build/ClientCheck` só com os erros conhecidos do pacote antigo (`painter2D`, `textEdition`).

> **Correção (2026-12-02)**: o `ClientCheck` antigo parava nos 6 erros de declaração e não conferia o corpo dos métodos. Com os
> tipos falsos em `Build/ClientCheck/Stubs/`, ele achou o `using Kezor.Core.Visual` que faltava em `AmbientFx.cs` (Catacumbas) e em
> `WorldBuilder.Frost.cs` (Pico); os dois foram corrigidos. No Unity, sem a correção, o cliente não compilaria.

- `WorldBuilder.Frost.cs`: `IsPeak`, `IsPeakRock`, subida até o cume em `FrostHeight`, gelo do cume em `FrostColor`, `BuildPeakThrone`.
- `WorldBuilder`, `WorldBuilder.Terrain`, `WorldBuilder.Maps` (cor do portal), `MinimapTexture`, `AmbientFx` (nevasca),
  `LowPoly.ApplyEnvironment` e `Models.MonsterSkins` ganharam o caso do Pico.

**Evidência**: `production/qa/evidence/roteiro-120-400-plantas.png` (planta dos mapas 6 a 10 desenhada com os dados do servidor:
chão, obstáculos, acampamentos, chefe, portais e chegada). A captura da cena dentro do Unity continua com Alex.
