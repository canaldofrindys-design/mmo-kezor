# ADR-0008: Entrada pelo Input Manager antigo, só mouse e teclado

> **Reverse-documented from implementation** — gerado por `/reverse-document architecture` a partir de `ProjectSettings/ProjectSettings.asset (activeInputHandler: 0), Assets/Scripts/Client/InputK.cs`
> em 2026-11-29, no commit `3281ff2`. Isto registra o que o código **faz**; o que está marcado `INTENT UNKNOWN`
> foi inferido e não confirmado pelo autor. Onde este ADR e o código discordarem, não assuma que o ADR é o requisito.

---
**Status**: Reverse-Documented
**Source**: `ProjectSettings/ProjectSettings.asset (activeInputHandler: 0), Assets/Scripts/Client/InputK.cs`
**Date**: 2026-11-29
**Decision Makers**: Alex Lima (2026-11-29)
**Implementation Status**: Deployed
---

## Context

**Problem Statement**: o jogo é de clique para mover no PC; precisa de entrada simples e estável.

## Decision

**Approach Taken** (as implemented):

`activeInputHandler: 0` (Input Manager antigo). O cliente lê `UnityEngine.Input` através de `InputK.cs`. O Input System só compila com o define `KEZOR_INPUTSYSTEM` (o pacote não está instalado).

**Key Implementation Details**:
- Clique no chão resolvido por ray marching na função de altura do terreno, sem colliders.
- Atalhos: 1–0 skills, Q W E R poções, X montaria, A Ascensão, K ranking, C personagem.

**Clarified Rationale**:
- **De início só mouse e teclado, só computador** (autor, 2026-11-29).

**Code Locations**:
- `Assets/Scripts/Client/InputK.cs`
- `Assets/Scripts/Client/Kezor.Client.asmdef` (`versionDefines` para `com.unity.inputsystem`)

## Alternatives Considered

*(inferidas do código e do `docs/ARQUITETURA.md`)*

### Alternative 1: Input System

**Description**: Pacote novo, gamepad e rebinding.

**Why Not Chosen**: Sem necessidade enquanto o alvo for só PC com mouse e teclado.

## Consequences

### Positive Consequences

✅ Simples, sem pacote extra.
✅ Os guias da Unity 6.4–6.6 não anunciam remoção do Input Manager.

### Negative Consequences (Trade-offs Accepted)

⚠️ Sem gamepad nem rebinding de teclas.
⚠️ Se um dia houver console ou gamepad, será preciso migrar.

### Neutral Consequences

ℹ️ `InputK` centraliza a leitura: a migração futura fica num lugar só.

## Implementation Notes

- —

## Validation

- `/smoke-check` na build Windows.

## Open Questions and Follow-Up

- Revisitar se o alvo mudar além do PC.

## Version History

| Date | Author | Changes |
|------|--------|---------|
| 2026-11-29 | Claude (reverse-doc) | ADR inicial a partir do código |
| 2026-11-29 | Alex Lima | Respostas: meta de 100 jogadores por canal, migração para SQL Server, só mouse e teclado no PC |

---

> **Retrofit de 2026-11-30** (`/architecture-decision retrofit`): as seções abaixo foram acrescentadas sem mudar nada acima.
> O `**Status**: Reverse-Documented` do topo fica como registro de origem; o status que vale é o `## Status` abaixo.

## Status

Accepted

Aceito por Alex Lima em 2026-11-30 (`/architecture-decision accept`).

Era Reverse-Documented: o código já faz isto. Fica Proposed até `/architecture-decision accept`.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.6 (6000.6.7f1) no cliente; servidor dedicado em .NET 8 |
| **Domain** | Input |
| **Layer** | Presentation |
| **Knowledge Risk** | MEDIUM — o Input Manager antigo está deprecated desde o Unity 6.0 (`modules/input.md:12`, `breaking-changes.md:38`); os guias do 6.4 ao 6.6 não anunciam remoção (`breaking-changes.md:161`). O 6.6 removeu o `DefaultEventSystem.LegacyInputProcessor` (`breaking-changes.md:183`) |
| **References Consulted** | `docs/engine-reference/unity/modules/input.md`, `docs/engine-reference/unity/VERSION.md`, `breaking-changes.md` §6.3 → 6.6, `deprecated-apis.md` §6.3 → 6.6 |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | (1) Num build de desenvolvimento 6.6 com `activeInputHandler: 0`, o UI Toolkit recebe clique, rolagem e teclado (campos de texto do login e do chat). (2) A cada versão nova da Unity, ler o guia de upgrade à procura de remoção do Input Manager; se vier, migrar o `InputK` para o Input System (o define `KEZOR_INPUTSYSTEM` já existe). |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | None |
| **Enables** | ADR-0017 (a interface usa os eventos do UI Toolkit; o `InputK` lê o teclado do jogo) |
| **Blocks** | Nenhum |
| **Ordering Note** | — |

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| game-concept.md | Câmera isométrica e clique para mover, só mouse e teclado | `InputK` e o raio no terreno (TR-platform-007) |
| combat-and-skills.md | §3.2: atalhos 1–0 e QWER | Atalhos lidos pelo `InputK` (TR-combat-004, parte de entrada) |

## Date

2026-11-30 (data do retrofit; a decisão foi documentada do código em 2026-11-29)
