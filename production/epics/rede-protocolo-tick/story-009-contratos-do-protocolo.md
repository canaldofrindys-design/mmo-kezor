# Story 009: Contratos do protocolo: enums numerados e Core sem UnityEngine

> **Epic**: Protocolo, tick e relógio
> **Status**: In Review
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S (1–2 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-11-30

## Context

**GDD**: — (técnico, sem GDD; sistema 22)
**Requirement**: `TR-combat-003`, `TR-platform-005`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Protocolo de texto por linha e snapshots a 10 Hz com AOI
**ADR Decision Summary**: Linhas de texto UTF-8; enums que vão no protocolo só ganham valores novos no fim; o Core é igual no servidor, nos testes e no cliente.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.6 (6000.6.7f1); servidor .NET 8 | **Risk**: LOW
**Engine Notes**: Core em netstandard2.1 / C# 9, sem `UnityEngine`. Testes EditMode rodam também no `dotnet test` do `Build/Tests`.

**Control Manifest Rules (this layer)**:
- Required: o laço dorme até o prazo, nunca um valor fixo depois do trabalho; `dt` com teto de 0,1 s; nunca ticks colados (ADR-0014)
- Required: snapshot por contador de tick (`tick % 3 == 0`); ids só do `EntityIds` do `World` (ADR-0014)
- Forbidden: `UnityEngine` e API .NET 5+ no Core (ADR-0001); `DateTime.Now`/`UtcNow` no Core fora do `SystemClock` (ADR-0013)
- Guardrail: snapshot e tick reaproveitam listas e `StringBuilder` (nada de `.ToList()` por tick) (ADR-0014)

---

## Acceptance Criteria

- [x] Teste fixa os números de `HitType` (Miss 0, Normal 1, Critical 2, Surge 3, Combo 4, Dot 5) e de cada enum que vai no protocolo; valor novo só no fim.
- [x] Teste de varredura: nenhum `using UnityEngine` nem `UnityEngine.` em `Assets/Scripts/Core`; o `Build/Core` compila em netstandard2.1.

---

## Implementation Notes

Story só de teste (as regras já valem no código). Achar os enums que vão no protocolo com `grep -n "(int)" Assets/Scripts/Core/Server/GameServer*.cs`.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- —

---

## Files

- `Assets/Tests/EditMode/ProtocolContractTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Enums
  - Given: `HitType`, `BuffKind` e os outros do protocolo
  - When: ler os valores
  - Then: iguais à tabela do teste
  - Edge cases: renomear sem mudar número passa
- **AC-2**: Core puro
  - Given: fontes do Core
  - When: procurar `UnityEngine`
  - Then: nenhuma
  - Edge cases: comentário não conta

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/ProtocolContractTests.cs` — must exist and pass

**Status**: [x] Logic: `Assets/Tests/EditMode/ProtocolContractTests.cs` (3 testes) — passando no `dotnet test`

---

## Dev Notes

*2026-11-30, Claude (bloco autônomo).*

- Enums fixados: `HitType`, `BuffKind`, `CharacterClass`, `GuildRank`, `EquipSlot`, `ItemKind`, `ItemRarity`, `StatType` (os que aparecem como `(int)` no snapshot, no `@EV` ou no save). O teste confere nome → número em ordem; valor novo só no fim.
- Varredura de `UnityEngine` nas fontes do Core (ignora comentários), com a mesma busca de pasta do `BoundItemTests`. Nenhum achado.

---

## Dependencies

- Depends on: None
- Unlocks: None
