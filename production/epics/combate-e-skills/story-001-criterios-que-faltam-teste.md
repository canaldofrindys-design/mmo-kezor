# Story 001: Testes das fórmulas de combate do GDD

> **Epic**: Combate e skills
> **Status**: In Review
> **Layer**: Core
> **Type**: Logic
> **Estimate**: S (2–3 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-11-30

## Context

**GDD**: `design/gdd/combat-and-skills.md`
**Requirement**: `TR-combat-001`, `TR-combat-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0002: Servidor autoritativo: o cliente só envia intenções
**ADR Decision Summary**: Regra e números no `Kezor.Core` (sem UnityEngine), decididos pelo servidor dentro do tick; o cliente só mostra.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.6 (6000.6.7f1); servidor .NET 8 | **Risk**: LOW
**Engine Notes**: Lógica no Core (C# 9), sem UnityEngine; testes EditMode, rodados também no `dotnet test` do `Build/Tests`.

**Control Manifest Rules (this layer)**:
- Required: regra no `Kezor.Core`, aleatoriedade por `IRandom` (ADR-0001)
- Required: o servidor decide; o cliente só envia intenção (ADR-0002)
- Forbidden: `UnityEngine` no Core (ADR-0001)
- Guardrail: nada de alocação nova por tick (ADR-0014)

---

## Acceptance Criteria

- [x] Os 8 critérios de fórmula do GDD §8 (acerto, dano de skill, Golpe Ascendente e Crítico, redutor de 0,3, piso de nível/10, absorção de 80%, combo do Guardião, Fluxo de Brasa) têm teste EditMode. Todos marcados no GDD §8 com o teste de cada um (conferido em 2026-12-02).
- [x] Se um teste falhar, é bug: vira story nova. Nenhum falhou.

---

## Implementation Notes

Story só de teste. Os 5 critérios de servidor (sem mana/AG, requisito da skill, estandartes, área, eco) ficam na story 002.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 002

---

## Files

- `Assets/Tests/EditMode/CombatCriteriaTests.cs`
- `design/gdd/combat-and-skills.md`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Fórmulas
  - Given: combatentes de teste com status fixos e `FixedRandom`
  - When: `CombatResolver.Resolve` / `ComboTracker` / `EmberFlow`
  - Then: os números do GDD
  - Edge cases: TA = TD; nível 5 (piso 1); PvP sem redutor

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/CombatCriteriaTests.cs`

**Status**: [x] Criado e passando no `dotnet test` (falta o Test Runner do Unity)

---

## Dev Notes

Implementado por Claude em 2026-11-30. `dotnet test`: 8 de 8 passando, **nenhum bug achado**. Arquivo: `Assets/Tests/EditMode/CombatCriteriaTests.cs` (com um combatente de teste de status fixos).

---

## Dependencies

- Depends on: None
- Unlocks: None
