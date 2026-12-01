# Story 003: Invasão só para nível 20 ou mais

> **Epic**: Mapas, portais e área segura
> **Status**: In Review
> **Layer**: Core
> **Type**: Logic
> **Estimate**: S (2–3 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-11-30

## Context

**GDD**: `design/gdd/maps-and-events.md`
**Requirement**: `TR-maps-007`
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

- [x] Herói nível 19 ataca uma Cria: dano 0 e mensagem de nível mínimo; a Cria não o escolhe como alvo. Nível 20 causa dano normal.
- [x] Invasão com uma Cria viva aos 300 s: os monstros somem e sai "terminou sem vencedor".

---

## Implementation Notes

Decidido no GDD (proposta 20+, Definition of Done pede a confirmação do autor). **Recomendação aplicada: 20.** Alex confirma.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 002

---

## Files

- `Assets/Scripts/Core/Server/GameServer.cs (Invasão)`
- `Assets/Tests/EditMode/EventScheduleTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Nível mínimo
  - Given: Invasão ativa e heróis 19 e 20
  - When: atacam uma Cria
  - Then: 19 dano 0 + mensagem; 20 dano normal; a Cria ignora o 19
  - Edge cases: —
- **AC-2**: Fim sem vencedor
  - Given: Invasão com uma Cria viva
  - When: 300 s
  - Then: monstros somem e a mensagem sai
  - Edge cases: —

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: teste em `Assets/Tests/EditMode/EventScheduleTests.cs`

**Status**: [x] Criado e passando no `dotnet test` (falta o Test Runner do Unity)

---

## Dev Notes

Implementado por Claude em 2026-11-30. `dotnet test`: os 5 testes de `EventScheduleTests` passam; 2 deles falham no código antigo (conferido).
- `MonsterDefinition.MinAttackerLevel` (novo) e `MonsterCatalog.InvasionMinLevel = 20` na Cria e no Arauto.
- `GameServer.cs`: herói abaixo do nível que ataca recebe um HIT de dano 0 e uma mensagem só ("Só heróis de nível 20 ou mais ferem Cria das Cinzas."), não gasta mana e o ataque automático para; a skill em área pula esses monstros; o monstro não escolhe nem persegue herói abaixo do nível. `GameServer.Skills.cs`: o eco de um herói abaixo do nível também não fere.
- O fim sem vencedor aos 300 s já funcionava; ficou com teste.
- **Recomendação aplicada (Alex confirma):** nível 20.

---

## Dependencies

- Depends on: production/epics/mapas-e-portais/story-002-eventos-com-horario-fixo.md
- Unlocks: None
