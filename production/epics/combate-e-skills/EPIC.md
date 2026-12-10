# Epic: Combate e skills

> **Layer**: Core
> **GDD**: design/gdd/combat-and-skills.md
> **Architecture Module**: Combate (`CombatResolver`, `SkillCatalog`)
> **Status**: Ready
> **Engine Risk**: HIGH
> **Stories**: Not yet created — run `/create-stories combate-e-skills`
> **Manifest Version**: 2026-11-30

## Overview

> **2026-12-10**: classe única (Guardião Rúnico). As skills das outras classes, os Ecos e os estandartes saíram do jogo; TR-combat-008 cancelado.

Resolução de golpe no servidor, catálogo de 48 skills, permissão de ataque herói × herói, ritmo de golpes, Ecos da Invocadora e auras. Implementado e aprovado; o épico cobre com testes os critérios de aceitação. **Pode começar já.**

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|------------------|-------------|
| ADR-0001 | Kezor.Core em C# puro, sem UnityEngine | LOW |
| ADR-0002 | Servidor autoritativo: o cliente só envia intenções | LOW |
| ADR-0003 | Simulação do servidor numa thread só, com tick fixo | LOW |
| ADR-0014 | Orçamento do tick e da banda por canal | LOW |
| ADR-0015 | Instância do cerco (canal 0) | LOW |
| ADR-0007 | Render URP com shader único de cor por vértice e modelos via Resources | HIGH |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-combat-001 | Resolução de golpe no servidor (acerto TA/TD, dano físico/mágico/híbrido, crítico, excelente, defesa, absorção, SD) com RNG só do servidor (IRandom) | ADR-0001, ADR-0002, ADR-0003 ✅ |
| TR-combat-002 | Catálogo de skills (48 + ataque básico) com custo de mana/AG, recarga, alcance, área, buffs, DoT, lentidão, invocação | ADR-0001, ADR-0002, ADR-0003 ✅ |
| TR-combat-005 | Permissão de ataque herói × herói vem da regra única (party-and-pk §3.4); skill em área passa alvo por alvo, com o redutor do cerco | ADR-0001, ADR-0002, ADR-0003, ADR-0015 ✅ |
| TR-combat-006 | Estruturas do cerco como alvos sem esquiva (TD = defesa) | ADR-0015 ✅ |
| TR-combat-007 | Estado temporal por herói no servidor: intervalo de golpe max(0,2; 0,8·50/(50+vel)), recargas, janela de combo de 3 s, Fluxo de Brasa e fila de skills | ADR-0001, ADR-0002, ADR-0003, ADR-0014 ✅ |
| TR-combat-008 | Ecos da Invocadora como entidades aliadas do servidor (A*, até 2, 30 s), sem ser alvo, escalando com o Power de quem invocou; abate e DoT creditados a ela | ADR-0001, ADR-0002, ADR-0003 ✅ |
| TR-combat-009 | Auras e buffs de grupo por raio, um de cada tipo, o maior vence, sem somar | ADR-0001, ADR-0002, ADR-0003 ✅ |
| TR-combat-010 | VFX de skill no cliente (SkillVfx, shader Kezor/Fx) disparados pelo id da skill e pelo HitType recebidos | ADR-0007 ✅ |

**Requirements covered by Accepted ADRs**: 8 / 8 · **Untraced**: None

## Stories

| # | Story | Type | Status | Requirement |
|---|---|---|---|---|
| 001 | [Testes das fórmulas de combate do GDD](story-001-criterios-que-faltam-teste.md) | Logic | In Review | `TR-combat-001`, `TR-combat-007` |
| 002 | [Testes de combate no servidor: custo, requisito, estandarte, área e eco](story-002-criterios-de-servidor.md) | Logic | In Review | `TR-combat-002`, `TR-combat-005`, `TR-combat-008`, `TR-combat-009` |
| 003 | [Efeitos do Comando: requisitos das skills e estandartes](story-003-efeitos-do-comando.md) | Logic | In Review | `TR-combat-005`, `TR-combat-008` |

## Definition of Done

- Every story implemented, reviewed and closed with `/story-done`
- Every acceptance criterion of design/gdd/combat-and-skills.md verified
- Logic and Integration stories have passing tests in the test root (`Assets/Tests/EditMode`, `Assets/Tests/PlayMode`)
- Visual/Feel and UI stories have retained screenshots in `production/qa/evidence/`; o sign-off de Visual/Feel é do próprio Alex Lima (dev solo; recomendação do PR-EPIC aplicada)

> Escrito em 2026-11-30 por Claude com autorização de Alex Lima para aplicar as recomendações (`/create-epics`, modo autônomo). PR-EPIC: CONCERNS, recomendações aplicadas (Realm separado de TLS, soak em épico próprio por último, cada TR com um dono, Core pode começar antes da Foundation).
