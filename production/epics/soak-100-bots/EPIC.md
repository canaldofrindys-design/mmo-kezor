# Epic: Soak de 100 bots e orçamento por canal

> **Layer**: Foundation
> **GDD**: — (técnico; sistema 22)
> **Architecture Module**: `Kezor.Server` (bots de teste), log de status do tick
> **Status**: Ready
> **Engine Risk**: LOW
> **Stories**: 3 criadas em 2026-11-30 (001 e 002 In Review; 003 espera Realm 005, o snapshot novo já está feito)
> **Manifest Version**: 2026-11-30

## Overview

Prova do orçamento do ADR-0014 e da fila do `Realm` (ADR-0010): 2 canais × 100 bots, p99 do tick ≤ 25 ms, ≤ 32 KB/s por cliente, nenhuma conexão derrubada. **Último épico Foundation**: medir antes da extração do `Realm` e do novo snapshot mediria o desenho antigo.

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|------------------|-------------|
| ADR-0014 | Orçamento do tick e da banda por canal | LOW |
| ADR-0010 | Realm e canais: um processo com todos os canais | LOW |
| ADR-0011 | Persistência: SQLite e MySQL com transação, gravada fora da thread do jogo | LOW |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-platform-003 | Texto por linha, respostas na ordem, snapshot a 10 Hz, tick de ~30 Hz, meta de 100 jogadores por canal | ADR-0004, ADR-0014 ✅ |

**Requirements covered by Accepted ADRs**: 1 / 1 · **Untraced**: None

## Stories

| # | Story | Type | Status | TR |
|---|-------|------|--------|----|
| 001 | [Programa de bots de carga (Kezor.Bots)](story-001-bot-de-carga.md) | Integration | In Review | `TR-platform-003` |
| 002 | [Relatório de tick e banda no servidor durante o soak](story-002-relatorio-do-servidor.md) | Logic | In Review | `TR-platform-003` |
| 003 | [Soak de 2 canais × 100 bots no VPS de referência](story-003-soak-no-vps.md) | Integration | Ready | `TR-platform-003` |

## Definition of Done

- Every story implemented, reviewed and closed with `/story-done`
- Every Validation Criteria item of the governing ADRs verified
- Logic and Integration stories have passing tests in the test root (`Assets/Tests/EditMode`, `Assets/Tests/PlayMode`)
- Visual/Feel and UI stories have retained screenshots in `production/qa/evidence/`; o sign-off de Visual/Feel é do próprio Alex Lima (dev solo; recomendação do PR-EPIC aplicada)

> Escrito em 2026-11-30 por Claude com autorização de Alex Lima para aplicar as recomendações (`/create-epics`, modo autônomo). PR-EPIC: CONCERNS, recomendações aplicadas (Realm separado de TLS, soak em épico próprio por último, cada TR com um dono, Core pode começar antes da Foundation).
