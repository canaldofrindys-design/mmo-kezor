# Story 006: Melhorias das estruturas com a Runa da Muralha

> **Epic**: Cerco ao castelo
> **Status**: Complete
> **Layer**: Feature
> **Type**: Logic
> **Estimate**: S (2–3 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/castle-siege.md` §3.3, `design/gdd/items-and-forge.md` (Runa da Muralha) · **Requirement**: `TR-siege-003`, `TR-siege-005`
**ADR**: ADR-0015 Decisão 4

## Acceptance Criteria

- [x] Item novo Runa da Muralha (joia, empilhável, trocável), drop 1‰ em monstros nível 80+.
- [x] `SIEGE UPGRADE <estrutura> <VIDA|DEFESA>` só pelo líder da dona, só na `Preparation`, com o Capitão: runas do inventário e ouro do cofre (tabela do §3.3); níveis 0–3 gravados em `realm:cerco`.

## Test Evidence

`Assets/Tests/EditMode/SiegeUpgradeTests.cs`.

## Completion Notes

**Completed**: 2026-12-02 · **Tests**: `SiegeUpgradeTests` (5) e `WriterRepositoryTests.CastleUpgrade_GuildHeroAndCastleGoInOneTransaction`.
**Como ficou**: `SIEGE UPGRADE <PORTAO|ESTATUA> <VIDA|DEFESA>` com o Capitão. As runas saem do inventário pelo caminho do cofre (`GoldKind.Upgrade`); o Realm confere dona, líder, Preparação, nível e ouro, tira o ouro do cofre, sobe o nível e grava guilda, herói e `realm:cerco` num lote só (`IGuildGoldStore.SaveGuildHeroAndRealmState`). Recusa devolve as runas. Runa da Muralha: item 1012, material empilhável (50), 1‰ em monstros 80+ e 10% em chefes 80+ (tabela do `monsters-and-drops.md`). Tabelas de vida e defesa por nível ficam em `SiegeUpgrades` para a story das estruturas. Sem Realm, a melhoria é recusada (o "Servidor deste PC" não grava o castelo).
