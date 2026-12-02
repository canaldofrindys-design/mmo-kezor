# Story 007: Teste que trava o arrastar da runa

> **Epic**: Itens, runas e Forja Arcana
> **Status**: In Review
> **Layer**: Core
> **Type**: Logic
> **Estimate**: S (2–3 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-11-30

## Context

**GDD**: `design/gdd/items-and-forge.md`
**Requirement**: `TR-items-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0009: UI Toolkit
**ADR Decision Summary**: A interface usa UI Toolkit; a regra de qual comando um arrastar gera fica numa função pura, testável sem cena.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.6 (6000.6.7f1); servidor .NET 8 | **Risk**: LOW
**Engine Notes**: A função de decisão fica no `Kezor.Core` (ou num asmdef próprio), sem `VisualElement` nem UnityEngine, para rodar em EditMode.

**Control Manifest Rules (this layer)**:
- Required: o cliente só envia intenção (`RUNE`, `IMOVE`) (ADR-0002)
- Forbidden: regra de jogo na UI além da escolha do comando (ADR-0002)
- Guardrail: —

---

## Acceptance Criteria

- [x] A decisão do arrastar sai de `Items.Resolve` para uma função pura (`DropIntent.For(from, to, bag)`) sem mudar o comportamento. Teste: `DropIntentTests` (a função pura `DropIntent.For`).
- [x] Testes: runa simples (Aurora/Eclipse/Vital) solta num item que aceita refino na mochila gera `RUNE <de> <alvo>`; Vórtice solto num item gera `IMOVE`; item comum gera `IMOVE`. Teste: `DropIntentTests.SimpleRuneOnUpgradableItemAppliesTheRune`, `VortexCrystalAndOtherItemsJustMove`.
- [x] Runa solta num item equipado gera o aviso "tire o item primeiro" e nenhum comando. Teste: `DropIntentTests.SimpleRuneOnEquippedItemSendsNothingAndExplains`.

---

## Implementation Notes

Story de regressão da Vertical Slice (2026-11-30): o arrastar mandava `IMOVE` e a runa nunca era aplicada. A correção já está em `Assets/Scripts/Client/UI/Items.cs`; esta story só extrai a decisão e escreve o teste. Colocar `DropIntent` no `Kezor.Core` (só recebe tipos de item e índices) ou num asmdef pequeno próprio; **não** fazer o `Kezor.Tests.asmdef` referenciar `Kezor.Client` (risco de referência circular e de puxar tipos da Unity, apontado no PR-SPRINT).

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 001: regras do `RuneService`

---

## Files

- `Assets/Scripts/Client/UI/Items.cs`
- `Assets/Scripts/Core/Items/DropIntent.cs`
- `Assets/Tests/EditMode/DropIntentTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Extração sem mudar comportamento
  - Given: o cliente com a função nova
  - When: Alex repete o roteiro da fatia (Eclipse na arma +6)
  - Then: +7 como antes
  - Edge cases: arrastar de volta para a mesma casa não manda nada
- **AC-2**: Comando certo por caso
  - Given: mochila com Eclipse na casa 3 e arma +6 na casa 10
  - When: `DropIntent.For(bag 3 → bag 10)`
  - Then: `RUNE 3 10`
  - Edge cases: Vórtice → `IMOVE`; Eclipse em poção → `IMOVE`; Aurora em arma +6 (fora da faixa) ainda manda `RUNE` e o servidor recusa sem consumir
- **AC-3**: Runa no equipado
  - Given: Eclipse na mochila e arma equipada
  - When: `DropIntent.For(bag → equip)`
  - Then: nenhum comando e o aviso "tire o item primeiro"
  - Edge cases: —

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/DropIntentTests.cs` — must exist and pass

**Status**: [x] Criado e passando no `dotnet test` (falta o Test Runner do Unity)

---

## Dev Notes

Implementado por Claude em 2026-11-30. `dotnet test`: 5 de 5 passando. O cliente compila no `Build/ClientCheck` sem erro novo em `Items.cs` (os 12 erros que sobram são de URP/UI novos, em outros arquivos, sem as DLLs do Unity 6 aqui).
- Arquivos: `Assets/Scripts/Core/Items/DropIntent.cs` (no Core, como pediu o PR-SPRINT), `Assets/Scripts/Client/UI/Items.cs` (duas trocas pontuais em `Resolve`), `Assets/Tests/EditMode/DropIntentTests.cs`.
- Falta: Alex repetir o roteiro da fatia (Eclipse na arma +6) para o AC-1 e rodar no Unity.

---

## Dependencies

- Depends on: None
- Unlocks: None
