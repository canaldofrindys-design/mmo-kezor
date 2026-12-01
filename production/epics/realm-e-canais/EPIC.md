# Epic: Realm e canais

> **Layer**: Foundation
> **GDD**: — (técnico, sem GDD por decisão de Alex Lima em 2026-11-29; sistema 20)
> **Architecture Module**: `Realm` (alvo `Core/Server/Realm/`), `RealmHost`, `IWorld`
> **Status**: Ready
> **Engine Risk**: LOW
> **Stories**: 6 criadas em 2026-11-30 (todas Ready)
> **Manifest Version**: 2026-11-30

## Overview

Um processo com todos os canais (ADR-0010): cada canal é um `World` com thread própria e o que é do servidor inteiro (contas online, sessão única, anúncios) fica num `Realm` que só conversa por filas. Hoje tudo vive dentro do `GameServer`; o épico extrai o `Realm` sem mudar o comportamento do jogo. O baú da conta tem dono no épico Inventário; aqui só a sessão. **Primeiro épico Foundation**: Persistência, TLS e o soak dependem dele.

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|------------------|-------------|
| ADR-0010 | Realm e canais: um processo com todos os canais | LOW |
| ADR-0003 | Simulação do servidor numa thread só, com tick fixo | LOW |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-inventory-003 | Uma sessão por conta em todo o servidor (todos os canais) | ADR-0010, ADR-0012 ✅ |
| TR-maps-008 | Anúncio do servidor para todos os mapas e canais (evento, vitória, abate PvP) | ADR-0010 ✅ |

**Requirements covered by Accepted ADRs**: 2 / 2 · **Untraced**: None

## Stories

| # | Story | Type | Status | TR |
|---|-------|------|--------|----|
| 001 | [Realm mínimo: login e sessão única](story-001-realm-login-sessao-unica.md) | Logic | In Review | `TR-inventory-003` |
| 002 | [GameServer vira World e o host sobe o Realm](story-002-gameserver-iworld-realmhost.md) | Integration | In Review | `TR-inventory-003` |
| 003 | [Teste da regra de campos entre World e Realm](story-003-regra-de-campos.md) | Logic | In Review | `TR-inventory-003` |
| 004 | [Anúncio do servidor para todos os canais](story-004-anuncio-do-servidor.md) | Integration | In Review | `TR-maps-008` |
| 005 | [Segundo canal no mesmo processo](story-005-segundo-canal.md) | Integration | In Review | `TR-inventory-003` |
| 006 | [Canal que cai não derruba os outros](story-006-world-que-cai.md) | Logic | In Review | `TR-inventory-003` |

## Definition of Done

- Every story implemented, reviewed and closed with `/story-done`
- Every Validation Criteria item of the governing ADRs verified
- Logic and Integration stories have passing tests in the test root (`Assets/Tests/EditMode`, `Assets/Tests/PlayMode`)
- Visual/Feel and UI stories have retained screenshots in `production/qa/evidence/`; o sign-off de Visual/Feel é do próprio Alex Lima (dev solo; recomendação do PR-EPIC aplicada)

> Escrito em 2026-11-30 por Claude com autorização de Alex Lima para aplicar as recomendações (`/create-epics`, modo autônomo). PR-EPIC: CONCERNS, recomendações aplicadas (Realm separado de TLS, soak em épico próprio por último, cada TR com um dono, Core pode começar antes da Foundation).
