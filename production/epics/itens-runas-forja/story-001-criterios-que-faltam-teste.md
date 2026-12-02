# Story 001: Testes dos critérios do GDD que ainda faltam

> **Epic**: Itens, runas e Forja Arcana
> **Status**: In Review
> **Layer**: Core
> **Type**: Logic
> **Estimate**: S (2–3 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-11-30

## Context

**GDD**: `design/gdd/items-and-forge.md`
**Requirement**: `TR-items-002`, `TR-items-003`, `TR-items-007`, `TR-items-008`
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

- [x] Bônus de nível: +9 dá +27 e +15 dá +66 (conferir `LevelBonusCurve`; acrescentar o caso que faltar). Teste: `ItemTests.LevelBonusCurve`.
- [x] Refino superior: no sucesso a durabilidade fica cheia; Arma do Vórtice nunca passa de 80% e na falha os materiais se perdem. Teste: `ItemCriteriaTests.SuperiorRefineSuccessRestoresFullDurability`, `VortexWeaponRateIsCappedAtEighty`, `VortexWeaponFailureLosesAllMaterials`.
- [x] Asas de tier 2 ou mais que falham voltam intactas; Asas de Cinza que falham somem com os materiais. Teste: `ItemCriteriaTests.TierTwoWingsFailureKeepsTheWingsAndChargesGold`, `AshWingsFailureLosesTheEquipmentAndMaterials`.
- [x] Durabilidade 0: o item não conta nos status; a 2ª opção excelente nunca repete a 1ª (10 000 sorteios). Teste: `ItemCriteriaTests.BrokenEquipmentDoesNotCount`, `SecondExcellentOptionNeverRepeatsTheFirst`.

---

## Implementation Notes

**Story só de teste**: o código já existe (GDD §8, "What Exists"). Antes de escrever, conferir quais critérios os testes atuais já cobrem: `ItemTests.LevelBonusCurve`, `SoulSuccessAndFailure`, `SoulRejectsNineAndAbove`, `LifeAddsOptionAndCaps`, `LowDurabilityHalvesStats`, `ForgeUpgradeFailureDestroysItem`, `ForgeRatesAndLuckCap`, `MuMechanicsTests.SoulRuneWorksFromZeroAndFailsLikeMu`, `ExcellentOptionsComeFromTheRightPool`. Escrever só os que faltam e marcar no GDD §8 o que ficou coberto. Se um teste novo falhar, é bug: abrir story de correção, não mudar o teste.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 002: custo que escala com o nível de drop

---

## Files

- `Assets/Tests/EditMode/ItemCriteriaTests.cs`
- `design/gdd/items-and-forge.md`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Bônus de nível
  - Given: `IronBlade` +9 e +15
  - When: `Item.LevelBonus`
  - Then: 27 e 66
  - Edge cases: +0 dá 0; +10 dá 31
- **AC-2**: Refino superior e Vórtice
  - Given: item +9 com durabilidade 1, receita completa, `FixedRandom(0)`
  - When: `ArcaneForge.Mix`
  - Then: +10 com durabilidade máxima; Vórtice com Sorte e materiais no máximo dá taxa 80; na falha (`FixedRandom(99)`) a grade fica sem os materiais
  - Edge cases: taxa calculada acima de 80 é cortada em 80
- **AC-3**: Asas na falha
  - Given: receita de asas tier 2 e receita de Asas de Cinza
  - When: `Mix` com `FixedRandom(99)`
  - Then: tier 2: as asas de entrada continuam na grade; Cinza: nada sobra
  - Edge cases: o ouro é debitado nos dois casos
- **AC-4**: Durabilidade 0 e opção excelente
  - Given: arma com `Durability = 0`; 10 000 chamadas a `Drops.RollExcellent` com 2 opções
  - When: calcular status / sortear
  - Then: a arma não soma dano; nenhuma dupla repetida
  - Edge cases: durabilidade 1 de 50 (abaixo de 20%) corta pela metade

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/ItemCriteriaTests.cs` — must exist and pass

**Status**: [x] Criado e passando no `dotnet test` (falta o Test Runner do Unity)

---

## Dev Notes

Implementado por Claude em 2026-11-30. `dotnet test`: 11 de 11 passando, **nenhum bug achado**.
- Arquivo: `Assets/Tests/EditMode/ItemCriteriaTests.cs`.
- Já cobertos antes (não repetidos): bônus de nível (`LevelBonusCurve`), Aurora, Eclipse, Vital, destruição do refino superior, ouro insuficiente.
- Novos: Vital zera a opção na falha, refino superior só com +9 e materiais exatos (60%), durabilidade cheia no sucesso do +10, teto de 75% e de 80%, falha do Vórtice e das Asas de Cinza, asas tier 2 voltam intactas, item com durabilidade 0 não conta, corte abaixo de 20% (limite exato), 2ª opção excelente nunca repete.
- Achado: abaixo de 20% o código usa `Durability × 5 < Max`; com durabilidade 0 o item não corta pela metade, ele é **ignorado** pelo personagem (`Character.Usable`). Bate com o GDD.

---

## Dependencies

- Depends on: None
- Unlocks: None
