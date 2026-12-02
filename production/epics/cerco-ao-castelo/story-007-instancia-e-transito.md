# Story 007: Instância da batalha (`World` 0) e trânsito entre canais

> **Epic**: Cerco ao castelo
> **Status**: Ready
> **Layer**: Feature
> **Type**: Integration
> **Estimate**: XL (2–3 dias)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/maps-and-events.md` §3.4, `design/gdd/castle-siege.md` §3.2, §3.6 · **Requirement**: `TR-siege-002`, `TR-siege-008`
**ADR**: ADR-0015 Decisões 3, 5–8, 10–11, 13 (Migration Plan passos 4–6)

## Acceptance Criteria

- [ ] O `RealmHost` cria o `World` 0 às 20:59 e o descarta às 21:15; às 21:00 a Fortaleza comum de cada canal esvazia para a Fonte de Brasas.
- [ ] Portal do Vale na `Battle`: herói da lista vai ao `World` 0 por `HeroTicket` (gravado no ponto do portal, `@EV TRANSIT`, `Admit` com id novo); fora da lista volta com aviso; limite de 100.
- [ ] Queda e volta (`Rejoin` até 21:10), saída às 21:10 para a vaga guardada no canal de origem até 21:15, canal cheio → canal com mais vagas.
- [ ] Reinício no meio cancela a batalha (dona antiga fica, log).
- [ ] Todos os Validation Criteria de trânsito do ADR-0015.

## Test Evidence

`Assets/Tests/EditMode/SiegeTransitTests.cs` (relógio falso, host com dois canais e o `World` 0).
