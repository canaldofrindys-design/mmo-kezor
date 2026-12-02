# Story 003: Efeitos do Comando: requisitos das skills e estandartes

> **Epic**: Combate e skills
> **Status**: In Review
> **Layer**: Core
> **Type**: Logic
> **Estimate**: S (2 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/classes-and-attributes.md` §3.4 (Comando)
**Requirement**: `TR-combat-005` (requisitos de skill), `TR-combat-008` (estandartes)

**ADR Governing Implementation**: ADR-0002: Servidor autoritativo
**ADR Decision Summary**: Regra e números no `Kezor.Core`, decididos pelo servidor; o cliente só mostra.

**Engine**: Unity 6.6 (6000.6.7f1); servidor .NET 8 | **Risk**: LOW

A story `classes-e-vitais/002` criou o atributo (pontos, save, janela) e deixou os efeitos para o épico de combate. Feita no bloco
autônomo de 2026-12-02 com os números conferidos no OpenMU (`SkillsInitializer` da Season 6 e
`CriticalDamageIncreaseEffectInitializer`).

---

## Acceptance Criteria

- [x] Estandarte da Fúria pede comando 300 e Ordem: Cerco de Ferro pede comando 70 (liderança das skills equivalentes do MU); as
      outras skills do Comandante não pedem. O servidor recusa com "requer comando N" e o texto de requisito mostra "comando N".
- [x] Os estandartes crescem com `(COM/25 + ENE/30)`: Fúria ÷ 4 até +50%, Muralha ÷ 2 até +100, Vento ÷ 10 até +35%.
- [x] O tooltip da skill no cliente fica vermelho sem o comando pedido (`SkillTooltip`).
- [x] Testes: `CombatServerCriteriaTests.CommanderSkills_AskForTheCommandOfTheMuSkill_AndBannersGrowWithCommandUpToTheCap`;
      `ClassTests` e `TwoBannersOfTheSameKind...` com os valores novos.

## Out of Scope

- Dano das ordens com o Comando (no MU, Terremoto e Lança Elétrica somam liderança no dano; o Kezor não tem essas skills).
- Corvo e Cavalo do Dark Lord.
