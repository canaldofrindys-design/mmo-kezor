# Epic: Mapas, portais e área segura

> **Layer**: Core
> **GDD**: design/gdd/maps-and-events.md
> **Architecture Module**: Mapas (`MapDefinition`, `Pathfinder`)
> **Status**: Ready
> **Engine Risk**: LOW
> **Stories**: Not yet created — run `/create-stories mapas-e-portais`
> **Manifest Version**: 2026-11-30

## Overview

Mapas com obstáculos, área segura, portais, `/warp`, troca de mapa única (`Transfer`), posição de login e velocidade na vila. Os eventos do mesmo GDD são Feature e ficam para outro épico. **Pode começar já.**

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|------------------|-------------|
| ADR-0001 | Kezor.Core em C# puro, sem UnityEngine | LOW |
| ADR-0002 | Servidor autoritativo: o cliente só envia intenções | LOW |
| ADR-0003 | Simulação do servidor numa thread só, com tick fixo | LOW |
| ADR-0015 | Instância do cerco (canal 0) | LOW |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-maps-001 | MapDefinition com obstáculos, bloqueio, área segura, portais, spawns e renascer, igual no servidor e no cliente | ADR-0001, ADR-0002, ADR-0003 ✅ |
| TR-maps-002 | Uma Transfer para portal, /warp e morte (desmonta, limpa caminho, espera de 2 s, solta aggro); /warp confere nível, custo, 5 s após ataque, PK, e recusa o mapa 5 | ADR-0001, ADR-0002, ADR-0003 ✅ |
| TR-maps-007 | Posição de login conforme o mapa salvo, a hora e o acesso (mapa 5 → Fonte de Brasas); a instância some se o servidor reiniciar | ADR-0015 ✅ |
| TR-maps-009 | Velocidade a pé limitada a 2,2 m/s (TownWalkSpeed) na área segura, decidida pelo servidor | ADR-0002 ✅ |

**Requirements covered by Accepted ADRs**: 4 / 4 · **Untraced**: None

## Stories

| # | Story | Type | Status | Requirement |
|---|---|---|---|---|
| 001 | [Testes de portal e da caminhada na vila](story-001-portal-e-passo-na-vila.md) | Logic | In Review | `TR-maps-002`, `TR-maps-009` |
| 002 | [Invasão e Fenda com horário fixo e relógio falso](story-002-eventos-com-horario-fixo.md) | Logic | In Review | `TR-maps-007` |
| 003 | [Invasão só para nível 20 ou mais](story-003-invasao-nivel-20.md) | Logic | In Review | `TR-maps-007` |

## Definition of Done

- Every story implemented, reviewed and closed with `/story-done`
- Every acceptance criterion of design/gdd/maps-and-events.md verified
- Logic and Integration stories have passing tests in the test root (`Assets/Tests/EditMode`, `Assets/Tests/PlayMode`)
- Visual/Feel and UI stories have retained screenshots in `production/qa/evidence/`; o sign-off de Visual/Feel é do próprio Alex Lima (dev solo; recomendação do PR-EPIC aplicada)

> Escrito em 2026-11-30 por Claude com autorização de Alex Lima para aplicar as recomendações (`/create-epics`, modo autônomo). PR-EPIC: CONCERNS, recomendações aplicadas (Realm separado de TLS, soak em épico próprio por último, cada TR com um dono, Core pode começar antes da Foundation).
