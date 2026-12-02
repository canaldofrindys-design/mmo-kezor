# Story 001: Mapa, portais e monstros no servidor

> **Epic**: Cidadela Partida
> **Status**: Complete
> **Layer**: Core
> **Type**: Logic
> **Estimate**: M (meio dia)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/map-broken-citadel.md` §3.1, §3.2, Formulas · **Sistema**: 27

## Acceptance Criteria

- [x] Mapa 10 com os 13 retângulos da §3.1; todo salão se alcança a pé do pátio; fora deles é parede.
- [x] Portal no nordeste do Pântano Lúgubre (152, 155) e volta para (146, 152), longe da ilha; `/warp CIDADELA` por 2 000 000 e nível 300.
- [x] Sentinela Partida (33), Cão de Brasa Negra (34), Colosso Rachado (35), Juiz Sem Rosto (36), Arauto da Ruptura (37) e Rei Partido (59).
- [x] Abates por nível: 310 entre 180 e 200; 350 entre 360 e 390; 388 entre 545 e 580 (curva do MU).
- [x] A corrente do roteiro fecha (`Roadmap_EveryMapLeadsToTheNext_FromTheValeToTheCitadel`).

## Completion Notes

**Completed**: 2026-12-02 · **Tests**: `BrokenCitadelTests` (9 casos), `MapTests` (contagem de mapas = 11).
