# Story 004: Pegar uma pilha que não cabe inteira

> **Epic**: Inventário em grade e baú da conta
> **Status**: In Review (conferido no OpenMU em 2026-11-30 e implementado: `Inventory.FillStacks`; ver `inventory-and-vault.md`)
> **Layer**: Core
> **Type**: Logic
> **Estimate**: S (2 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-11-30

## Context

**GDD**: `design/gdd/inventory-and-vault.md`
**Requirement**: `TR-inventory-001`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0002: Servidor autoritativo: o cliente só envia intenções
**ADR Decision Summary**: Toda operação de mochila e baú é um comando (`IMOVE`, `VPUT`, `VTAKE`, `VGOLDIN`…) com `OK`/`ERR`; o servidor decide e o cliente só mostra.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.6 (6000.6.7f1); servidor .NET 8 | **Risk**: LOW
**Engine Notes**: Lógica no Core, sem UnityEngine; testes EditMode.

**Control Manifest Rules (this layer)**:
- Required: o servidor confere espaço, distância e limites; o cliente só envia o comando (ADR-0002)
- Required: baú com um dono por vez (`Lease`) no `Realm` (ADR-0010)
- Forbidden: o cliente mudar a grade antes do `OK` (ADR-0002)
- Guardrail: a conferência de distância do baú roda no tick sem alocar (ADR-0014)

---

## Acceptance Criteria

- [x] Pegar uma pilha do chão que não cabe inteira em nenhuma pilha existente segue o comportamento do MU decidido no GDD (Edge Cases): **recomendação aplicada — completa as pilhas existentes e, se sobrar e não houver casa livre, o resto fica no chão**.
- [x] O jogador recebe a mensagem com quanto pegou.

---

## Implementation Notes

Item "A conferir" do GDD §8. Confirmar no OpenMU se o MU pega parcial; se o MU recusa tudo, Alex decide e a story muda antes de implementar.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 001

---

## Files

- `Assets/Scripts/Core/Items/Inventory.cs`
- `Assets/Tests/EditMode/InventoryCriteriaTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Pilha parcial
  - Given: mochila cheia com uma pilha de 48 poções
  - When: `PICK` de 5 poções iguais
  - Then: a pilha vira 50 e 3 ficam no chão
  - Edge cases: nenhuma pilha com espaço: nada muda e mensagem de cheio

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: teste em `Assets/Tests/EditMode/InventoryCriteriaTests.cs`

**Status**: [x] Criado e passando no `dotnet test` (falta o Test Runner do Unity)

---

## Dev Notes

Implementado por Claude em 2026-11-30. `dotnet test`: 2 testes novos em `InventoryCriteriaTests` passam; 350 no total.
- **Conferido no OpenMU** (`DroppedItem.TryPickUpByAsync` e `TryFillPartialStackAsync`, branch master): quando a pilha do chão não cabe inteira numa pilha da mochila, o OpenMU completa a pilha que tem espaço e tenta pôr o resto numa casa livre; sem casa livre, o resto fica no chão. É a recomendação aplicada, então a story saiu de Blocked.
- `Inventory.FillStacks(item)` (novo) e o `DoPick` do `GameServer.cs`: com a mochila cheia, completa as pilhas e manda "Obteve: 2x Poção Rubra. Inventário cheio: 3 ficaram no chão."; sem pilha com espaço, nada muda e sai "Inventário cheio.". O `TryAdd` não mudou (loja, troca e baú continuam iguais).
- Diferença pequena do OpenMU: ele completa só a primeira pilha incompleta; aqui completa todas.

---

## Dependencies

- Depends on: None
- Unlocks: None
