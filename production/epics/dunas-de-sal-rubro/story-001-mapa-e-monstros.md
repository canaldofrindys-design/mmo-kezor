# Story 001: Mapa, portais e monstros no servidor

> **Epic**: Dunas de Sal Rubro
> **Status**: Complete
> **Layer**: Core
> **Type**: Logic
> **Estimate**: M (meio dia)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/map-salt-dunes.md` §3.1, §3.2, Formulas · **Sistema**: 27

## Acceptance Criteria

- [x] Mapa 8 aberto (160 m, nível 200, `/warp DUNAS` por 900 000); todo acampamento se alcança a pé da chegada.
- [x] Templo de Sal com 8 trechos de muralha, passagem no meio de cada lado e cantos fechados.
- [x] Portal atrás do cume do Pico (143, 75) e volta para (138, 75), fora do aggro da Rainha; o portal se alcança a pé.
- [x] Escorpião de Sal (25), Gigante de Sal (26), Nômade Ressequido (27), Vidente das Areias (28) e Tirano (57) nos lugares certos.
- [x] Herói do nível do monstro (206, 230, 242) precisa de 40 a 55 abates por nível.

## Completion Notes

**Completed**: 2026-12-02 · **Tests**: `SaltDunesTests` (10 casos), `MapTests` (contagem de mapas = 9). Suíte inteira: 676 passando,
5 ignorados.

- Teste novo `RoadmapMonsters_InformativeExperience_MatchesTheFormula`: o campo `Experience` de todo monstro do 120+ bate com
  `BaseExpFor` (só informativo, mas a tabela não pode mentir). Ele pegou 4 valores das Dunas escritos à mão errados, já corrigidos.
