# Story 002: Custo da Forja escala com o nível de drop

> **Epic**: Itens, runas e Forja Arcana
> **Status**: In Review
> **Layer**: Core
> **Type**: Logic
> **Estimate**: S (2–3 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-11-30

## Context

**GDD**: `design/gdd/items-and-forge.md`
**Requirement**: `TR-items-003`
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

- [x] Refino superior custa `2 kk × (alvo − 9) × (1 + nível de drop ÷ 50)`: item de nível de drop 100 custa 3 × o de nível de drop 0. Teste: `ForgeCostTests.FactorIsOnePlusDropLevelOverFifty`, `SuperiorRefineCostUsesTheItemFactorAndPreviewMatchesMix`.
- [x] Arma do Vórtice usa o fator do item principal (o de maior nível de drop). Teste: `ForgeCostTests.VortexWeaponUsesTheHighestDropLevel`.
- [x] Conserto (`REPAIR`) usa o mesmo fator; a prévia da Forja mostra o custo novo. Teste: `ForgeCostTests.RepairCostUsesTheFactor`, `SuperiorRefineCostUsesTheItemFactorAndPreviewMatchesMix`.

---

## Implementation Notes

Decisão já tomada no GDD §4 (Fator de custo, "decidido, a implementar"). Pontos no código: `SuperiorRefineRecipe.GoldFor` / `GoldCost` em `ArcaneForge.cs`, `GoldCost` da receita do Vórtice e o laço de conserto em `GameServer.Commands.cs` (~linha 391). Arredondar para baixo em `long`. O fator fica numa função única (`ForgeCost.Factor(ItemDefinition)`) para os três usos. Rodar `/balance-check` depois (Open Questions do GDD). `GameServer.Commands.cs` só com edição pontual.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 001: testes de taxa

---

## Files

- `Assets/Scripts/Core/Items/ArcaneForge.cs`
- `Assets/Scripts/Core/Server/GameServer.Commands.cs`
- `Assets/Tests/EditMode/ForgeCostTests.cs`
- `design/gdd/items-and-forge.md`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Fator no refino superior
  - Given: item nível de drop 0 e item nível de drop 100, os dois +9
  - When: `GoldCost` para +10
  - Then: 2 000 000 e 6 000 000
  - Edge cases: nível de drop 25 dá 3 000 000
- **AC-2**: Vórtice usa o maior
  - Given: receita com itens de nível de drop 10 e 60
  - When: `GoldCost`
  - Then: usa o fator de 60 (2,2)
  - Edge cases: um item só
- **AC-3**: Conserto e prévia
  - Given: herói com arma gasta de nível de drop 100
  - When: `REPAIR` e `Preview`
  - Then: conserto custa 3 × o de antes; prévia mostra o mesmo valor do `Mix`
  - Edge cases: item com durabilidade cheia custa 0

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/ForgeCostTests.cs` — must exist and pass

**Status**: [x] Criado e passando no `dotnet test` (falta o Test Runner do Unity)

---

## Dev Notes

Implementado por Claude em 2026-11-30. `dotnet test`: 244 de 244 passando (5 pulados de banco).
- Arquivos: `ArcaneForge.cs` (classe `ForgeCost` + `GoldCost` do refino superior e do Vórtice), `GameServer.Commands.cs` (1 linha no `Repair`), `Assets/Tests/EditMode/ForgeCostTests.cs` (4 testes). Ajustei 2 testes antigos que fixavam o custo sem o fator: `ItemTests.ForgeUpgradeSuccess` e `ServerTests.RuneAndForgeThroughProtocol` (1 linha cada; agora usam `ForgeCost.Scale`).
- **Decisão aplicada (Alex confirma)**: item que não dropa (`DropLevel = 999`: asas, épicas, prêmios) conta como nível de drop 100, o teto (fator 3). Sem isso, o fator daria ~21×. Nível de drop acima de 100 também fica no teto.
- Efeito no jogo: a Lâmina de Ferro (nível de drop 1) passa a custar 2.040.000 no +10 em vez de 2.000.000; a Lâmina da Tempestade, 2.600.000 (nível 15).
- Falta: `/balance-check` do custo esperado de refino (Open Questions do GDD) e o Test Runner do Unity.

---

## Dependencies

- Depends on: None
- Unlocks: None
