# Story 009: Imposto da loja e da forja no cofre da dona

> **Epic**: Cerco ao castelo
> **Status**: Complete
> **Layer**: Feature
> **Type**: Integration
> **Estimate**: M (3–4 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/castle-siege.md` §3.7 · **Requirement**: `TR-siege-005`
**ADR**: ADR-0016 Decisão 6 (`TaxCreditRequest` sempre aceito, `CastleTaxUpdate`)

## Acceptance Criteria

- [x] `SIEGE TAX <0–10>` pelo líder da dona, de 2 h depois do cerco até o próximo; a nova dona começa em 0%.
- [x] A loja da Tália e a forja do Bram cobram o imposto por cima do preço; o canal manda `TaxCreditRequest` e o `Realm` soma no cofre da dona (sempre aceito; sem dona ou na `Battle`, vira dreno no log).
- [x] Baú, Hadrik e o Capitão são isentos; na batalha o imposto é 0.

## Test Evidence

`Assets/Tests/EditMode/SiegeTaxTests.cs`.

## Completion Notes

**Completed**: 2026-12-02 · **Tests**: `SiegeTaxTests` (7).
**Como ficou**:
- `SIEGE TAX <0–10>` com o Capitão, pelo líder da dona; travado de sábado 21:00 a 23:10 (batalha e mais 2 h). A dona sem castelo volta a 0% (`CastleLost`); a troca de dona na batalha (story 008) também zera.
- `BUY` (loja da Tália) e `FORGE` (Forja Arcana do Bram) cobram `preço × taxa / 100` por cima, arredondado para baixo. Baú, Hadrik e Capitão não passam por esses comandos, então ficam isentos. Na fase `Battle` a taxa é 0.
- O canal soma o imposto do tick e manda um `TaxCreditRequest` no começo do tick seguinte; o Realm sempre aceita: soma no cofre da dona e grava, ou registra como dreno (`Realm.TaxDrained`) se não há dona ou é a batalha.
- **Desvio do ADR-0016**: não há um `CastleTaxUpdate` separado; a taxa vai na cópia `CastleUpdate` (story 001), que já leva dona e taxa a todos os canais nos mesmos momentos.
- O conserto (`REPAIR`) ficou fora do imposto: o GDD fala só da loja e da forja.
