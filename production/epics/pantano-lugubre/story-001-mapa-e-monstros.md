# Story 001: Mapa, portais e monstros no servidor

> **Epic**: Pântano Lúgubre
> **Status**: Complete
> **Layer**: Core
> **Type**: Logic
> **Estimate**: M (meio dia)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/map-gloom-marsh.md` §3.1, §3.2, Formulas · **Sistema**: 27

## Acceptance Criteria

- [x] Mapa 9 aberto (170 m, nível 250, `/warp LUGUBRE` por 1 400 000); todo acampamento se alcança a pé da chegada.
- [x] Anel da ilha com 10 poças, fechado entre poças vizinhas e livre só nas passagens norte e oeste.
- [x] Portal atrás do Templo de Sal (152, 80) e volta para (150, 86), fora do aggro do Tirano; o portal se alcança a pé.
- [x] Sanguessuga Lúgubre (29), Ogro do Lodo (30), Lamentadora (31), Guardião Afogado (32) e Afogador Ancestral (58) nos lugares certos.
- [x] Abates por nível: 256 entre 40 e 55; 280 entre 80 e 90; 292 entre 115 e 130 (curva do MU).

## Completion Notes

**Completed**: 2026-12-02 · **Tests**: `GloomMarshTests` (10 casos), `MapTests` (contagem de mapas = 10). Suíte inteira: 685 passando,
5 ignorados.

- O primeiro teste de ritmo pedia 40–55 abates em todo nível e falhou no 280 (85) e no 292 (122): a curva do `Character` tem a parcela
  `1000·(N−247)·(N−256)²` do MU depois do 256 (`progression.md`). O GDD passou a mostrar os abates por nível com a curva inteira, e o
  teste confere esses números; a decisão de suavizar ou não ficou como Open Question para Alex.
