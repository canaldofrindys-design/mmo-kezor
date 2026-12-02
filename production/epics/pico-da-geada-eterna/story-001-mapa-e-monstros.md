# Story 001: Mapa, portais e monstros no servidor

> **Epic**: Pico da Geada Eterna
> **Status**: Complete
> **Layer**: Core
> **Type**: Logic
> **Estimate**: M (meio dia)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/map-frost-peak.md` §3.1, §3.2, Formulas · **Sistema**: 27

## Acceptance Criteria

- [x] Mapa 7 aberto (150 m, nível 160, `/warp PICO` por 600 000); todo acampamento se alcança a pé da chegada.
- [x] Anel do cume com 8 rochas e uma passagem livre entre cada par.
- [x] Portal no Salão do Trono das Catacumbas (125, 79) e volta para (119, 79), os dois fora do aggro do Arquiconde.
- [x] Harpia da Nevasca (21), Brutamontes do Pico (22), Eremita da Geada (23), Cavaleiro Hibernal (24) e Rainha (56) nos lugares certos.
- [x] Herói do nível do monstro (164, 184, 194) precisa de 40 a 55 abates por nível.

## Completion Notes

**Completed**: 2026-12-02 · **Tests**: `FrostPeakTests` (8 casos), `CatacombsTests` (portal de volta agora escolhido pelo destino),
`MapTests` (contagem de mapas = 8). Suíte inteira: 666 passando, 5 ignorados.

- `ThronePortal_StaysOutOfTheArchcountAggro` falhou na primeira versão (chegada a 13 m do Arquiconde, aggro 12 + raio 2 = 14);
  a chegada foi para (119, 79).
