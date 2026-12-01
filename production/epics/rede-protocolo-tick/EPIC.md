# Epic: Protocolo, tick e relógio

> **Layer**: Foundation
> **GDD**: — (técnico, sem GDD por decisão de Alex Lima em 2026-11-29; sistema 22)
> **Architecture Module**: `Protocol`, `TickLoop`, `ClientState`, `IClock`, `EventSchedule`
> **Status**: Ready
> **Engine Risk**: LOW
> **Stories**: 9 criadas em 2026-11-30 (todas In Review; 007 espera o teste de jogo do Alex na Unity)
> **Manifest Version**: 2026-11-30

## Overview

Laço de tick com prazo fixo e snapshot separado em ficha e movimento (ADR-0014), relógio de parede e agenda fixa no fuso de Brasília atrás de `IClock` (ADR-0013), protocolo de texto por linha (ADR-0004) e o Core sem UnityEngine (ADR-0001). O soak de 100 bots ficou num épico próprio, depois deste.

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|------------------|-------------|
| ADR-0001 | Kezor.Core em C# puro, sem UnityEngine | LOW |
| ADR-0002 | Servidor autoritativo: o cliente só envia intenções | LOW |
| ADR-0004 | Protocolo de texto por linha e snapshots a 10 Hz com AOI | LOW |
| ADR-0013 | Relógio do servidor e agenda de horários fixos | LOW |
| ADR-0014 | Orçamento do tick e da banda por canal | LOW |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-platform-005 | Kezor.Core em C# puro (netstandard2.1, sem UnityEngine), igual no servidor, nos testes e no cliente | ADR-0001 ✅ |
| TR-maps-003 | AOI de 60 m: o cliente só recebe o que está perto | ADR-0004, ADR-0014 ✅ |
| TR-maps-004 | Agenda por horário fixo (fuso de Brasília), aviso 30 s antes, sem Invasão no sábado 21:00, horário perdido não roda, testável com relógio falso | ADR-0013 ✅ |
| TR-combat-003 | HitType numerado no protocolo; valores novos sempre no fim | ADR-0004 ✅ |

**Requirements covered by Accepted ADRs**: 4 / 4 · **Untraced**: None

## Stories

| # | Story | Type | Status | TR |
|---|-------|------|--------|----|
| 001 | [TickLoop com prazo fixo e medição por parte](story-001-tickloop.md) | Logic | In Review | `TR-platform-003` |
| 002 | [Laço do servidor dedicado e do host da Unity com TickLoop](story-002-laco-do-servidor.md) | Integration | In Review | `TR-platform-003` |
| 003 | [Snapshot por contador de tick e teto de dt de 0,1 s](story-003-snapshot-por-contador.md) | Logic | In Review | `TR-platform-003`, `TR-maps-003` |
| 004 | [Ids de entidade únicos por World, nunca reusados](story-004-ids-unicos-por-world.md) | Logic | In Review | `TR-platform-003` |
| 005 | [InfoSig e MoveSig por entidade, com teste de cada campo](story-005-assinaturas-ficha-movimento.md) | Logic | In Review | `TR-platform-003` |
| 006 | [Snapshot com ficha e movimento no servidor (+, ~, -, !)](story-006-snapshot-delta-servidor.md) | Logic | In Review | `TR-platform-003`, `TR-maps-003` |
| 007 | [Cliente aplica o snapshot novo e pede REFRESH](story-007-snapshot-delta-cliente.md) | Integration | In Review | `TR-platform-003` |
| 008 | [Relógio: varredura de DateTime.Now no Core, banimento e fuso](story-008-relogio-varredura-e-ban.md) | Logic | In Review | `TR-maps-004` |
| 009 | [Contratos do protocolo: enums numerados e Core sem UnityEngine](story-009-contratos-do-protocolo.md) | Logic | In Review | `TR-combat-003`, `TR-platform-005` |

## Definition of Done

- Every story implemented, reviewed and closed with `/story-done`
- Every Validation Criteria item of the governing ADRs verified
- Logic and Integration stories have passing tests in the test root (`Assets/Tests/EditMode`, `Assets/Tests/PlayMode`)
- Visual/Feel and UI stories have retained screenshots in `production/qa/evidence/`; o sign-off de Visual/Feel é do próprio Alex Lima (dev solo; recomendação do PR-EPIC aplicada)

> Escrito em 2026-11-30 por Claude com autorização de Alex Lima para aplicar as recomendações (`/create-epics`, modo autônomo). PR-EPIC: CONCERNS, recomendações aplicadas (Realm separado de TLS, soak em épico próprio por último, cada TR com um dono, Core pode começar antes da Foundation).
