# Story 002: Cena e monstros no cliente

> **Epic**: Dunas de Sal Rubro
> **Status**: Complete (código; captura no Unity pendente com Alex)
> **Layer**: Presentation
> **Type**: Visual/Feel
> **Estimate**: S (algumas horas)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/map-salt-dunes.md` §3.3 · **Art bible**: paleta em `design/art/paleta.json` (`dunas_sal_rubro`, `portais.dunas`, `ambiente_mapas.dunas`)

## Acceptance Criteria

- [x] Cena nova (`WorldBuilder.Dunes.cs`): dunas em ondas, areia e crosta de sal, poços de sal, colunas de cristal de sal.
- [x] Templo de Sal: muralhas de arenito em blocos de alturas diferentes, pilares nas passagens, piso de lajes e trono de sal.
- [x] Areia no vento, luz de sol baixo e quente, minimapa e cor do portal.
- [x] Os 5 monstros com tinta própria sobre modelos existentes.
- [ ] Captura em `production/qa/evidence/` (precisa do editor Unity).

## Completion Notes

**Completed**: 2026-12-02 (código). `Build/ClientCheck` (agora conferindo o corpo de todos os métodos) só com os erros conhecidos do
pacote antigo (`painter2D`, `textEdition`).

**Evidência**: `production/qa/evidence/roteiro-120-400-plantas.png` (planta dos mapas 6 a 10 desenhada com os dados do servidor:
chão, obstáculos, acampamentos, chefe, portais e chegada). A captura da cena dentro do Unity continua com Alex.
