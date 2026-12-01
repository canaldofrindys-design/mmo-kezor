# ADR-0009: Interface em UI Toolkit, com arte gerada por código

> **Reverse-documented from implementation** — gerado por `/reverse-document architecture` a partir de `Assets/Scripts/Client/UI, Assets/Scripts/Editor/IconBaker.cs`
> em 2026-11-29, no commit `3281ff2`. Isto registra o que o código **faz**; o que está marcado `INTENT UNKNOWN`
> foi inferido e não confirmado pelo autor. Onde este ADR e o código discordarem, não assuma que o ADR é o requisito.

---
**Status**: Reverse-Documented
**Source**: `Assets/Scripts/Client/UI, Assets/Scripts/Editor/IconBaker.cs`
**Date**: 2026-11-29
**Decision Makers**: inferido do código (INTENT UNKNOWN para o porquê)
**Implementation Status**: Deployed
---

> **Fluxo de dados e compatibilidade com o Unity 6.6: ver ADR-0017** (Proposed, 2026-11-30). A Engine Compatibility do ADR-0017 vale para toda a UI.

## Context

**Problem Statement**: HUD, janelas (inventário, forja, lojas, Ascensão) e login precisam de layout flexível e visual próprio.

## Decision

**Approach Taken** (as implemented):

UI Toolkit (`UIDocument`/`VisualElement`) em `Assets/Scripts/Client/UI`. Arte e ícones gerados por código e por render no Blender (`IconBaker`, menu Kezor ▸ Gerar arte da UI / Gerar ícones). Não há mais `OnGUI` no cliente; só um comentário em `KezorGame.UiBridge.cs` (`ToolkitHud`) ainda fala do "IMGUI antigo".

**Key Implementation Details**:
- Fontes OFL (Cinzel, Inter).
- Inventário em grade 8×8, baú 8×15.

**Clarified Rationale**:
- INTENT UNKNOWN (provável: layout com USS e menos draw calls que IMGUI).

**Code Locations**:
- `Assets/Scripts/Client/UI/` (16 arquivos)
- `Assets/Scripts/Client/KezorGame.UiBridge.cs`
- `Assets/Scripts/Editor/IconBaker.cs`

## Alternatives Considered

*(inferidas do código e do `docs/ARQUITETURA.md`)*

### Alternative 1: IMGUI

**Description**: A HUD original.

**Why Not Chosen**: Substituída (o `ARQUITETURA.md` ainda fala em IMGUI).

### Alternative 2: uGUI (Canvas)

**Description**: UI clássica da Unity.

**Why Not Chosen**: INTENT UNKNOWN.

## Consequences

### Positive Consequences

✅ Estilos centralizados, janelas reutilizáveis.

### Negative Consequences (Trade-offs Accepted)

⚠️ A Unity 6.6 removeu `UxmlFactory/UxmlTraits` e `SetRuntimeInputBackend` (o código atual não usa; ver engine-reference).

### Neutral Consequences

ℹ️ `docs/ARQUITETURA.md` ainda descreve a HUD como IMGUI.

## Implementation Notes

- —

## Validation

- `/ux-review` das janelas principais.

## Open Questions and Follow-Up

- ~~Confirmar se a flag `ToolkitHud` e o comentário sobre IMGUI em `KezorGame.UiBridge.cs` ainda servem ou podem sair.~~ Saem (ADR-0017 Decisão 14).
- Atualizar o `ARQUITETURA.md`.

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
| **Domain** | UI |
| **Layer** | Presentation |
| **Knowledge Risk** | HIGH — a mesma do ADR-0017, que vale para toda a UI: o UI Toolkit do 6.6 removeu `UxmlFactory`/`UxmlTraits` e `SetRuntimeInputBackend` (o código não usa) |
| **References Consulted** | ADR-0017 (Engine Compatibility), `docs/engine-reference/unity/modules/ui.md`, `docs/engine-reference/unity/VERSION.md`, `breaking-changes.md` §6.3 → 6.6, `deprecated-apis.md` §6.3 → 6.6 |
| **Post-Cutoff APIs Used** | Os do ADR-0017 (`TextField.textEdition.placeholder`, `[UxmlElement]`/`[UxmlAttribute]` só se um elemento próprio for criado, `UsageHints.DynamicTransform`) |
| **Verification Required** | As do ADR-0017. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 (`ClientState` no Core) |
| **Enables** | ADR-0017 |
| **Blocks** | Nenhum |
| **Ordering Note** | O fluxo de dados da UI está no ADR-0017. |

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| systems-index.md (23) | HUD, janelas e login em UI Toolkit | Escolha do UI Toolkit e arte por código (TR-platform-004, junto com o ADR-0017) |

## Date

2026-11-30 (data do retrofit; a decisão foi documentada do código em 2026-11-29)
