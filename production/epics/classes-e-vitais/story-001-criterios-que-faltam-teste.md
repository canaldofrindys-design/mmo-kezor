# Story 001: Testes dos critérios do GDD de classes e vitais

> **Epic**: Classes, atributos e vitais
> **Status**: In Review
> **Layer**: Core
> **Type**: Logic
> **Estimate**: S (2–3 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-11-30

## Context

**GDD**: `design/gdd/classes-and-attributes.md`
**Requirement**: `TR-classes-001`, `TR-classes-002`, `TR-classes-004`, `TR-classes-006`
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

- [x] Os 10 critérios testáveis do GDD §8 têm teste EditMode. Todos marcados no GDD §8 com o teste de cada um (conferido em 2026-12-02).
- [x] Se um teste falhar, é bug: vira story nova. Nenhum falhou.

---

## Implementation Notes

Story só de teste.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 002: atributo Comando

---

## Files

- `Assets/Tests/EditMode/ClassCriteriaTests.cs`
- `design/gdd/classes-and-attributes.md`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Critérios do §8
  - Given: personagens de teste por classe
  - When: cada cenário (vitais iniciais do Guardião e da Arcanista, pontos por nível, `AddPoints` inválido, sem comando de tirar pontos, SD 90/10, recarga do SD, mana 3,7%/3 s, 5,5 u/s, morto sem SD)
  - Then: o valor do GDD
  - Edge cases: limites (32 767; 5,9 s × 6 s; mínimo 1 de mana)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/ClassCriteriaTests.cs`

**Status**: [x] Criado e passando no `dotnet test` (falta o Test Runner do Unity)

---

## Dev Notes

Implementado por Claude em 2026-11-30. `dotnet test`: 21 casos passando (2 por classe com `TestCaseSource`), **nenhum bug achado**. Arquivo: `Assets/Tests/EditMode/ClassCriteriaTests.cs`.

---

## Dependencies

- Depends on: None
- Unlocks: None
