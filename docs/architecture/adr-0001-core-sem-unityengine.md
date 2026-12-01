# ADR-0001: Kezor.Core em C# puro, sem UnityEngine

> **Reverse-documented from implementation** — gerado por `/reverse-document architecture` a partir de `Assets/Scripts/Core, Build/Core/Kezor.Core.csproj`
> em 2026-11-29, no commit `3281ff2`. Isto registra o que o código **faz**; o que está marcado `INTENT UNKNOWN`
> foi inferido e não confirmado pelo autor. Onde este ADR e o código discordarem, não assuma que o ADR é o requisito.

---
**Status**: Reverse-Documented
**Source**: `Assets/Scripts/Core, Build/Core/Kezor.Core.csproj`
**Date**: 2026-11-29
**Decision Makers**: inferido do código (INTENT UNKNOWN para o porquê)
**Implementation Status**: Deployed
---

## Context

**Problem Statement**: a mesma regra de jogo precisa rodar no cliente Unity, no servidor dedicado (Linux, .NET 8) e nos testes do CI, sem divergir.

## Decision

**Approach Taken** (as implemented):

Toda regra de jogo (personagens, combate, itens, forja, monstros, mapas, servidor, protocolo e o lado cliente da rede) fica no assembly `Kezor.Core`, com `noEngineReferences: true`. O mesmo código é compilado fora do Unity por `Build/Core/Kezor.Core.csproj` (netstandard2.1, C# 9, nullable).

**Key Implementation Details**:
- `Kezor.Core.asmdef`: `noEngineReferences: true`, `autoReferenced: true`.
- `Build/Core/Kezor.Core.csproj` inclui `../../Assets/Scripts/Core/**/*.cs`: arquivo novo em Core entra sozinho no servidor e nos testes.
- Sem pacotes externos: JSON próprio (`MiniJson`), aleatoriedade por `IRandom`.
- `Kezor.Client` depende de Core; Core nunca depende de Client.

**Clarified Rationale**:
- Uma só fonte de verdade para as regras, testável com `dotnet test` sem abrir o Unity `[inferred — confirm]`.

**Code Locations**:
- `Assets/Scripts/Core/`
- `Build/Core/Kezor.Core.csproj`
- `Build/Tests/Kezor.Tests.csproj`
- `Build/Headless/` (servidor dedicado)

## Alternatives Considered

*(inferidas do código e do `docs/ARQUITETURA.md`)*

### Alternative 1: Regras em MonoBehaviours

**Description**: Lógica dentro dos componentes Unity.

**Why Not Chosen**: Não roda no servidor dedicado nem em testes rápidos.

### Alternative 2: Duas bases (cliente e servidor)

**Description**: Código de regra duplicado.

**Why Not Chosen**: Divergência entre cliente e servidor.

## Consequences

### Positive Consequences

✅ Testes NUnit rodam no CI em segundos (`.github/workflows/testes.yml`).
✅ O servidor dedicado reaproveita 100% das regras.

### Negative Consequences (Trade-offs Accepted)

⚠️ Nada de `Vector3`, `Mathf` ou `Debug.Log` no Core: tipos e matemática próprios.
⚠️ Sem pacotes NuGet no Core (até o JSON é próprio).

### Neutral Consequences

ℹ️ `Kezor.Tests` só referencia Core: a parte visual não tem teste automatizado.

## Implementation Notes

- netstandard2.1 roda no Mono do Unity e no .NET 8.

## Validation

- `dotnet test Build/Tests/Kezor.Tests.csproj` passa; `dotnet build Build/ClientCheck/ClientCheck.csproj` confirma que o cliente compila contra o Core.

## Open Questions and Follow-Up

- Regra para revisão de código: qualquer `using UnityEngine` em `Assets/Scripts/Core` é erro.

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
| **Domain** | Core / Scripting |
| **Layer** | Foundation |
| **Knowledge Risk** | LOW — o Core não usa API da Unity: `Kezor.Core.asmdef` com `noEngineReferences: true` e `Build/Core/Kezor.Core.csproj` em netstandard2.1 com C# 9.0. No 6.5 a Unity passou a fornecer `System.Text.Json`, `System.Collections.Immutable` e afins; o Core usa `MiniJson` e não depende deles |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md`, `breaking-changes.md` §6.3 → 6.6, `deprecated-apis.md` §6.3 → 6.6, `.claude/docs/technical-preferences.md` |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | (1) O Core continua compilando nos dois alvos: `dotnet build Build/Core` e o Unity 6.6 (asmdef). (2) Nenhuma API do .NET 5+ nem recurso de C# 10+ no Core (o Unity compila C# 9). (3) Os avisos UAC de reflexão do 6.6 (`deprecated-apis.md`) não aparecem no Core. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | None |
| **Enables** | ADR-0002, ADR-0003, ADR-0010, ADR-0011, ADR-0017 (o `ClientState` mora no Core) |
| **Blocks** | Nenhum |
| **Ordering Note** | Base de todos os outros; aceitar primeiro. |

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| systems-index.md / game-concept.md | Regra em C# puro, igual no servidor, nos testes e no cliente | Decisão inteira (TR-platform-005) |
| monsters-and-drops.md | §8: testes EditMode determinísticos | Core testável sem Unity, `IRandom` injetável (TR-monsters-007) |
| classes, combat, progression, items, monsters, maps, inventory, party | Regras de jogo | Moram no Core (TR genéricos de Core da matriz) |

## Date

2026-11-30 (data do retrofit; a decisão foi documentada do código em 2026-11-29)
