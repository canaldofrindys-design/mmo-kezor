# Story 001: Armas, joias e drops dos chefes

> **Epic**: Itens do roteiro 120–400
> **Status**: Complete
> **Layer**: Core
> **Type**: Logic
> **Estimate**: S (meio dia)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/items-high-tier.md` §3.1–3.4

## Acceptance Criteria

- [x] 21 armas (ids 77–97) e 3 escudos do Guardião (122–124) geradas por `ItemDatabase.HighTierWeapon` a partir das armas tier 3, nos níveis de drop 140/210/310.
- [x] Joias 608 (Anel do Ossário), 609 (Amuleto da Miragem de Sal) e 610 (Selo do Rei Partido, só do chefe).
- [x] `SpecialDrops` dos 5 chefes do roteiro trocados para a faixa de cada um.
- [x] Cliente: modelo e tinta por id em `Gear` (osso, sal rosado, brasa negra).
- [ ] Captura no Unity (arma na mão e ícones).

## Completion Notes

**Completed**: 2026-12-02. `HighTierItemTests` (15 casos); `JewelryTests` atualizado (7 anéis, 4 amuletos); suíte inteira verde;
`ClientCheck` sem erros.

- As tintas ficam declaradas antes de `WeaponTints` porque o inicializador estático as lê na ordem do arquivo.
