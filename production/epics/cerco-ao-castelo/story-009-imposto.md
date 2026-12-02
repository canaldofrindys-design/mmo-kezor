# Story 009: Imposto da loja e da forja no cofre da dona

> **Epic**: Cerco ao castelo
> **Status**: Ready
> **Layer**: Feature
> **Type**: Integration
> **Estimate**: M (3–4 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/castle-siege.md` §3.7 · **Requirement**: `TR-siege-005`
**ADR**: ADR-0016 Decisão 6 (`TaxCreditRequest` sempre aceito, `CastleTaxUpdate`)

## Acceptance Criteria

- [ ] `SIEGE TAX <0–10>` pelo líder da dona, de 2 h depois do cerco até o próximo; a nova dona começa em 0%.
- [ ] A loja da Tália e a forja do Bram cobram o imposto por cima do preço; o canal manda `TaxCreditRequest` e o `Realm` soma no cofre da dona (sempre aceito; sem dona ou na `Battle`, vira dreno no log).
- [ ] Baú, Hadrik e o Capitão são isentos; na batalha o imposto é 0.

## Test Evidence

`Assets/Tests/EditMode/SiegeTaxTests.cs`.
