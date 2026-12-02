# Story 002: Cena e monstros no cliente

> **Epic**: Pântano Lúgubre
> **Status**: Complete (código; captura no Unity pendente com Alex)
> **Layer**: Presentation
> **Type**: Visual/Feel
> **Estimate**: S (algumas horas)
> **Manifest Version**: 2026-11-30

## Context

**GDD**: `design/gdd/map-gloom-marsh.md` §3.3 · **Art bible**: paleta em `design/art/paleta.json` (`pantano_lugubre`, `portais.lugubre`, `ambiente_mapas.lugubre`)

## Acceptance Criteria

- [x] Montagem do Pântano de Turfa Negra com a paleta do Lúgubre: água preta-azulada, lodo, juncos cinzentos, mais árvores mortas.
- [x] Luzes-fátuas flutuando (no cenário e em volta da câmera), névoa baixa e fria, luz própria, minimapa e cor do portal.
- [x] Ilha do Afogador: pedra afundada, anel de pilares quebrados e altar com brilho verde-frio.
- [x] Os 5 monstros com tinta própria sobre modelos existentes.
- [ ] Captura em `production/qa/evidence/` (precisa do editor Unity).

## Completion Notes

**Completed**: 2026-12-02 (código). `Build/ClientCheck` só com os erros conhecidos do pacote antigo (`painter2D`, `textEdition`).
O Lúgubre não usa o `GroundScatter` (grama e flores do Vale ficariam fora do tom).

**Evidência**: `production/qa/evidence/roteiro-120-400-plantas.png` (planta dos mapas 6 a 10 desenhada com os dados do servidor:
chão, obstáculos, acampamentos, chefe, portais e chegada). A captura da cena dentro do Unity continua com Alex.
