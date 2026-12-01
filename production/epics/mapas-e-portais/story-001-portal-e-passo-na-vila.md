# Story 001: Testes de portal e da caminhada na vila

> **Epic**: Mapas, portais e área segura
> **Status**: In Review
> **Layer**: Core
> **Type**: Logic
> **Estimate**: S (1–2 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-11-30

## Context

**GDD**: `design/gdd/maps-and-events.md`
**Requirement**: `TR-maps-002`, `TR-maps-009`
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

- [x] Herói nível 19 no portal do Pântano (20): recusado com a mensagem; nível 20: atravessa e não volta antes de 2 s.
- [x] Herói de pé na área segura do Vale anda a no máximo 2,2 m/s; fora dela, na velocidade normal; montado, sem o limite.

---

## Implementation Notes

Critérios testáveis do GDD §8 que já valem no código atual (os outros dependem da agenda com horário fixo, story 002).

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 002

---

## Files

- `Assets/Tests/EditMode/MapCriteriaTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Portal
  - Given: herói nível 19 e 20 no ponto (262, 158)
  - When: tick
  - Then: 19 fica com mensagem; 20 vai ao Pântano e não volta antes de 2 s
  - Edge cases: —
- **AC-2**: Passo na vila
  - Given: herói andando dentro e fora da área segura
  - When: 1 s de tick
  - Then: ≤ 2,2 m dentro; 5,5 m fora
  - Edge cases: montado

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/MapCriteriaTests.cs`

**Status**: [x] Criado e passando no `dotnet test` (falta o Test Runner do Unity)

---

## Dev Notes

Implementado por Claude em 2026-11-30. Só testes, nenhum código de jogo mudou. `dotnet test`: os 4 testes de `MapCriteriaTests` passam de primeira (nenhum bug achado).
- Portal: nível 19 fica no Vale e recebe "Pântano de Turfa Negra exige nível 20."; nível 20 atravessa; pisando no portal de volta, nada acontece em 1,8 s e volta aos 2,2 s.
- Passo: 1 s dentro da área segura anda ≤ 2,2 m; fora dela, 5,5 m (velocidade da classe); montado no Lobo de Brasas, sem o limite da vila.

---

## Dependencies

- Depends on: None
- Unlocks: None
