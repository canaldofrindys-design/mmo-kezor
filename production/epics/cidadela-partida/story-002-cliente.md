# Story 002: Cena e monstros no cliente

> **Epic**: Cidadela Partida
> **Status**: Complete (código; captura no Unity pendente com Alex)
> **Layer**: Presentation
> **Type**: Visual/Feel
> **Estimate**: S (algumas horas)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/map-broken-citadel.md` §3.3 · **Art bible**: paleta em `design/art/paleta.json` (`cidadela_partida`, `portais.cidadela`, `ambiente_mapas.cidadela`)

## Acceptance Criteria

- [x] Montagem de masmorra das Catacumbas com o preset `DungeonLook.Citadel`: pedra cinza, basalto e brasa.
- [x] Colunas partidas com racha de brasa, entulho junto das paredes, tochas de brasa, trono de basalto.
- [x] Fagulhas no ar, luz e névoa próprias, cor do portal.
- [x] Os 6 monstros com tinta própria sobre modelos existentes.
- [ ] Captura em `production/qa/evidence/` (precisa do editor Unity).

## Completion Notes

**Completed**: 2026-12-02 (código). `Build/ClientCheck` só com os erros conhecidos do pacote antigo (`painter2D`, `textEdition`).

- `DungeonLook` ganhou `Ruins` e `WallTint`: as paredes do modelo do Blender (o da Cripta) agora levam a tinta do mapa. As Catacumbas
  passaram a usar um tom de osso nas paredes (antes ficavam com a cor da Cripta).

**Evidência**: `production/qa/evidence/roteiro-120-400-plantas.png` (planta dos mapas 6 a 10 desenhada com os dados do servidor:
chão, obstáculos, acampamentos, chefe, portais e chegada). A captura da cena dentro do Unity continua com Alex.
