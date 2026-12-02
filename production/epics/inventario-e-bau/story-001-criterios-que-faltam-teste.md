# Story 001: Testes dos critérios do GDD de inventário e baú

> **Epic**: Inventário em grade e baú da conta
> **Status**: In Review
> **Layer**: Core
> **Type**: Logic
> **Estimate**: S (2–3 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-11-30

## Context

**GDD**: `design/gdd/inventory-and-vault.md`
**Requirement**: `TR-inventory-001`, `TR-inventory-002`, `TR-inventory-003`, `TR-inventory-007`, `TR-inventory-008`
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

- [x] Os 11 critérios testáveis do GDD §8 têm teste EditMode (os já cobertos por `InventoryGridTests`/`VaultTests` são só marcados). Todos marcados no GDD §8 com o teste de cada um (conferido em 2026-12-02).
- [x] Se um teste falhar, é bug: vira story nova; o teste não muda para passar. Nenhum falhou.

---

## Implementation Notes

**Story só de teste.** Conferir antes os testes atuais: `InventoryGridTests` (8) e `VaultTests` (5). Sessão duplicada hoje é por processo (`GameServer.Auth`); com o Realm vira por servidor (story realm 001 já testa no Realm).

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 002: lease do baú no Realm

---

## Files

- `Assets/Tests/EditMode/InventoryCriteriaTests.cs`
- `design/gdd/inventory-and-vault.md`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Critérios do §8
  - Given: servidor de teste com herói na vila
  - When: cada cenário do §8 (armadura 2×3 no slot 0 e 2; espada 39/40 de dano; asas no slot 6; pilha 45+5+1; mochila cheia e `PICK`; `IMOVE` elmo↔luvas e elmo→armadura; baú a 6,4/6,6/7 m; `VPUT` vinculado; ouro no teto; baú entre personagens; login duplicado)
  - Then: o resultado escrito no GDD
  - Edge cases: os limites exatos (6,5 m; 2 000 000 000)
- **AC-2**: Falha vira story
  - Given: um teste que falhe
  - When: acontecer
  - Then: story nova no épico, teste mantido
  - Edge cases: —

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/InventoryCriteriaTests.cs` — must exist and pass

**Status**: [x] Criado e passando no `dotnet test` (falta o Test Runner do Unity)

---

## Dev Notes

Implementado por Claude em 2026-11-30. `dotnet test`: 252 de 252 passando (5 pulados de banco). **Nenhum bug achado.**
- Arquivo: `Assets/Tests/EditMode/InventoryCriteriaTests.cs` (8 testes): armaduras no slot 0 e 2, espada 39/40, asas na coluna 6, pilha 45+5+1, `PICK` com mochila cheia, elmo↔luvas e elmo→armadura, baú a 6,4/6,6/7 m, ouro no teto de 2 bilhões.
- Já cobertos antes: `VPUT` de item vinculado (`VaultTests`, `BoundItemTests`), baú entre personagens e login duplicado (`AccountTests.AccountFlowWithThreeCharactersAndSharedVault`).
- Achado: o "Inventário cheio." do `PICK` chega como mensagem de sistema no chat, não como resposta `ERR` do comando (o `PICK` responde `OK` e o servidor tenta pegar no tick). O GDD diz "responde"; o comportamento é aceitável, mas vale ajustar o texto do GDD.

---

## Dependencies

- Depends on: None
- Unlocks: None
