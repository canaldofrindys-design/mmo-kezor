# Story 002: Testes de combate no servidor: custo, requisito, estandarte, área e eco

> **Epic**: Combate e skills
> **Status**: In Review
> **Layer**: Core
> **Type**: Logic
> **Estimate**: S (2–3 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-11-30

## Context

**GDD**: `design/gdd/combat-and-skills.md`
**Requirement**: `TR-combat-002`, `TR-combat-005`, `TR-combat-008`, `TR-combat-009`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0002: Servidor autoritativo: o cliente só envia intenções
**ADR Decision Summary**: Regra e números no `Kezor.Core` (sem UnityEngine), decididos pelo servidor dentro do tick; o cliente só mostra.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.6 (6000.6.7f1); servidor .NET 8 | **Risk**: LOW
**Engine Notes**: Lógica no Core (C# 9), sem UnityEngine; testes EditMode, rodados também no `dotnet test` do `Build/Tests`.

**Control Manifest Rules (this layer)**:
- Required: regra no `Kezor.Core`, aleatoriedade por `IRandom` (ADR-0001)
- Required: o servidor decide; o cliente só envia intenção (ADR-0002)
- Forbidden: `UnityEngine` no Core (ADR-0001)
- Guardrail: nada de alocação nova por tick (ADR-0014)

---

## Acceptance Criteria

- [x] Sem mana ou AG, o servidor recusa a skill e não gasta nada.
- [x] Skill aprendida cujo requisito o herói não cumpre não sai.
- [x] Dois estandartes do mesmo tipo: vale só o maior.
- [x] Skill em área atinge só monstros no raio (não ecos, não heróis).
- [x] O eco some quando a dona sai, morre ou troca de mapa.

---

## Implementation Notes

Conferir primeiro os testes atuais (`SkillSystemTests.LearnedSkillIsUsableAndSpendsItsManaAndAg`, `ScrollTeachesTheSkillOnlyWithTheRequirementsAndIsConsumed`, `ClassTests.BannerAuraOnlyForPartyInsideRadius`, `EchoesFightForTheOwnerAndAreNotTargetable`) e escrever só o que falta.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 001

---

## Files

- `Assets/Tests/EditMode/CombatServerCriteriaTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Cinco cenários
  - Given: servidor de teste
  - When: cada cenário
  - Then: o resultado do GDD
  - Edge cases: mana exata; estandartes de tipos diferentes somam

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/CombatServerCriteriaTests.cs`

**Status**: [x] Criado e passando no `dotnet test` (falta o Test Runner do Unity)

---

## Dev Notes

Implementado por Claude em 2026-11-30. Só testes, nenhum código de jogo mudou. `dotnet test`: os 6 testes de `CombatServerCriteriaTests` passam de primeira (nenhum bug achado).
- Mana ou AG faltando: recusa e não gasta; mana exata sai e zera. Mana que acaba no caminho até o alvo: cancela sem gastar, com "Mana insuficiente.".
- Skill aprendida sem o requisito (energia 39 para a Centelha Rubra): recusa no comando e também se o requisito cai depois de aceito.
- Dois Estandartes da Fúria (energia 200 e 400): o aliado ganha só o maior (23%); o do Vento soma velocidade.
- Chuva de Brasas: atinge o alvo e o monstro a 2 m; não o monstro a 6 m, não o eco, não o herói ao lado.
- Eco some quando a dona morre e quando sai do jogo (troca de mapa já era coberta).

---

## Dependencies

- Depends on: None
- Unlocks: None
