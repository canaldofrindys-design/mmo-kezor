# Story 002: Cena e monstros no cliente

> **Epic**: Catacumbas de Ossário
> **Status**: Complete (código; captura no Unity pendente com Alex)
> **Layer**: Presentation
> **Type**: Visual/Feel
> **Estimate**: S (algumas horas)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/map-catacombs.md` §3.3 · **Art bible**: paleta em `design/art/paleta.json`

## Acceptance Criteria

- [x] A cena das Catacumbas usa a mesma montagem da Cripta com outra paleta (osso, cera, brasa de vela), sem violeta nem dourado vivo.
- [x] Os 5 monstros usam os modelos existentes com tinta própria (Vigia, Mortalha, Carniceiro, Sacerdote, Arquiconde).
- [x] Minimapa, poeira no ar, névoa baixa e cor do portal das Catacumbas.
- [ ] Captura em `production/qa/evidence/` (precisa do editor Unity).

## Completion Notes

**Completed**: 2026-12-02 (código). O cliente compila no `Build/ClientCheck` só com os erros conhecidos do pacote antigo (`painter2D`, `textEdition`).

> **Correção (2026-12-02)**: o `ClientCheck` antigo parava nos 6 erros de declaração e não conferia o corpo dos métodos. Com os
> tipos falsos em `Build/ClientCheck/Stubs/`, ele achou o `using Kezor.Core.Visual` que faltava em `AmbientFx.cs` (Catacumbas) e em
> `WorldBuilder.Frost.cs` (Pico); os dois foram corrigidos. No Unity, sem a correção, o cliente não compilaria.

- `WorldBuilder.Maps.cs`: `DungeonLook` com os presets Cripta e Catacumbas; `BuildCrypt` recebe o preset (velas como luzes locais,
  pilares de ossos, pilhas de crânios, trono no fundo do Salão do Trono).
- `WorldBuilder.cs`: qualquer mapa com `Floors` é chão plano de masmorra (antes era só a Cripta pelo id).
- `AmbientFx`, `LowPoly.ApplyEnvironment`, `MinimapTexture` e `Models.MonsterSkins` ganharam o caso das Catacumbas.

**Evidência**: `production/qa/evidence/roteiro-120-400-plantas.png` (planta dos mapas 6 a 10 desenhada com os dados do servidor:
chão, obstáculos, acampamentos, chefe, portais e chegada). A captura da cena dentro do Unity continua com Alex.
