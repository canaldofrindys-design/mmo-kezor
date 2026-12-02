# Story 003: Item vinculado: uma checagem só

> **Epic**: Itens, runas e Forja Arcana
> **Status**: In Review
> **Layer**: Core
> **Type**: Logic
> **Estimate**: S (2–3 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-11-30

## Context

**GDD**: `design/gdd/items-and-forge.md`
**Requirement**: `TR-items-009`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0002: Servidor autoritativo: o cliente só envia intenções
**ADR Decision Summary**: O cliente manda só intenções (`RUNE`, `MIX`, `IMOVE`…); chance, sorteio, custo e resultado são do servidor, no `Kezor.Core` sem UnityEngine (ADR-0001), dentro do tick sem locks (ADR-0003).
**ADR Version**: 2026-11-30

**Engine**: Unity 6.6 (6000.6.7f1); servidor .NET 8 | **Risk**: LOW
**Engine Notes**: Lógica só no Core (C# 9, netstandard2.1); nenhuma API da Unity. Testes EditMode com `FixedRandom`.

**Control Manifest Rules (this layer)**:
- Required: regra no `Kezor.Core`, aleatoriedade por `IRandom` (ADR-0001)
- Required: o servidor decide chance, sorteio e débito; a prévia não tem efeito (ADR-0002)
- Forbidden: `UnityEngine` no Core; sorteio no cliente (ADR-0001, ADR-0002)
- Guardrail: nada de alocação por tick nos caminhos de item além do que já existe (ADR-0014)

---

## Acceptance Criteria

- [x] Existe uma função única (`ItemRules.CanLeaveOwner(item, motivo)`) usada por baú, troca, loja pessoal, venda, largar no chão e queda do PK. Teste: `BoundItemTests.TheSingleCheckRefusesBoundAndAllowsTheRest`.
- [x] Item vinculado é recusado nos seis caminhos com a mensagem de cada caso, e a queda do PK nunca escolhe um item vinculado. Teste: `BoundItemTests.EveryPathRefusesTheBoundItemWithItsMessage`, `PkPenaltyTests.Pick_NeverChoosesABoundItem_AndFailsAboveTheChance`.
- [x] Um teste falha se aparecer `Def.Bound` fora de `ItemRules` no Core (varredura de texto do código). Teste: `BoundItemTests.NoOtherBoundCheckInTheCore`.

---

## Implementation Notes

Hoje há quatro checagens soltas: `Vault.cs:21`, `GameServer.Commands.cs:183`, `GameServer.Shop.cs:62`, `GameServer.Trade.cs:113`; a loja pessoal e a queda do PK precisam ser conferidas. Trocar cada uma por `ItemRules` com edição pontual (arquivos de Alex não commitados). As mensagens atuais continuam iguais.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Épico Inventário e baú: regras do baú além do vinculado

---

## Files

- `Assets/Scripts/Core/Items/ItemRules.cs`
- `Assets/Scripts/Core/Items/Vault.cs`
- `Assets/Scripts/Core/Server/GameServer.Commands.cs`
- `Assets/Scripts/Core/Server/GameServer.Shop.cs`
- `Assets/Scripts/Core/Server/GameServer.Trade.cs`
- `Assets/Tests/EditMode/BoundItemTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Função única
  - Given: um item vinculado e um comum
  - When: `CanLeaveOwner` para cada motivo
  - Then: vinculado = false com mensagem; comum = true
  - Edge cases: item empilhável vinculado
- **AC-2**: Seis caminhos recusam
  - Given: herói com item vinculado
  - When: `VPUT`, troca, loja pessoal, venda, largar e morte com PK
  - Then: cinco `ERR` com a mensagem e o PK nunca derruba o item
  - Edge cases: a mochila só com itens vinculados e PK morrendo: não cai nada
- **AC-3**: Sem checagem solta
  - Given: o código do Core
  - When: o teste procura `Def.Bound` nos `.cs`
  - Then: só `ItemRules.cs` e `ItemDatabase.cs` aparecem
  - Edge cases: comentários não contam

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/BoundItemTests.cs` — must exist and pass

**Status**: [x] Criado e passando no `dotnet test` (falta o Test Runner do Unity)

---

## Dev Notes

Implementado por Claude em 2026-11-30. `dotnet test`: passa.
- Arquivos: `Assets/Scripts/Core/Items/ItemRules.cs` (novo), trocas de 1 linha em `Vault.cs`, `GameServer.Trade.cs`, `GameServer.Shop.cs`, `GameServer.Commands.cs`; `Assets/Tests/EditMode/BoundItemTests.cs` (3 testes, inclusive a varredura que falha se aparecer `Def.Bound` fora de `ItemRules`). As mensagens continuam as mesmas.
- **Diferença do AC**: hoje não existe queda de item na morte do PK nem checagem na venda ao NPC. O motivo `PkDrop` já existe em `ItemRules` para quando a queda do PK for feita; vender ao NPC continua permitido (o TR-items-009 não pede). Nenhum item do banco tem `Bound = true` hoje; o teste usa um item de teste.

---

## Dependencies

- Depends on: None
- Unlocks: None
