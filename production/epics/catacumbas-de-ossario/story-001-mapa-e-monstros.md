# Story 001: Mapa, portais e monstros no servidor

> **Epic**: Catacumbas de Ossário
> **Status**: Complete
> **Layer**: Core
> **Type**: Logic
> **Estimate**: M (meio dia)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/map-catacombs.md` §3.1, §3.2, Formulas · **Sistema**: 27

## Acceptance Criteria

- [x] Mapa 6 com os 11 retângulos da §3.1; todo salão se alcança a partir do átrio (A*), fora deles é parede.
- [x] Portal no nordeste da Escarpa (140, 138) com nível 120; portal de volta no átrio; `/warp CATACUMBAS` por 400 000 e nível 120.
- [x] Vigia Ossudo (17), Mortalha Errante (18), Carniceiro de Ossos (19), Sacerdote Ossário (20) e Arquiconde (55) nos salões certos.
- [x] Herói de nível 134 precisa de 40 a 55 abates da Mortalha por nível (sem grupo, taxa 1).
- [x] O Arquiconde é chefe de mapa (runas garantidas e drop especial pelas regras do Soberano) e volta em 300 s.

## Completion Notes

**Completed**: 2026-12-02 · **Tests**: `CatacombsTests` (5 testes), `MapTests` (contagem de mapas = 7). Suíte inteira: 657 passando, 5 ignorados.

- O portal da Escarpa ficou no canto nordeste (140, 138), longe das Serpes: no primeiro lugar pensado (141, 75) o herói de teste morria
  antes de chegar ao portal.
- Cores do mapa em `design/art/paleta.json` (`portais.catacumbas`, `catacumbas_ossario`, `ambiente_mapas.catacumbas`), com o
  `KezorPalette.cs` gerado de novo.
