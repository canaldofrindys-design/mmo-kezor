# Epic: Inventário em grade e baú da conta

> **Layer**: Core
> **GDD**: design/gdd/inventory-and-vault.md
> **Architecture Module**: Inventário e baú (`Inventory`, `Vault`)
> **Status**: Ready
> **Engine Risk**: HIGH
> **Stories**: 4 criadas em 2026-11-30 (3 Ready, 1 Blocked)
> **Manifest Version**: 2026-11-30

## Overview

Grade 8 × 8 por herói, baú 8 × 15 com ouro por conta (dono do baú), `CanReceive`, versão da grade e operações por comando com OK/ERR. Implementado e aprovado. **Pode começar já**; a parte do baú com lease no `Realm` espera o épico Realm e canais.

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|------------------|-------------|
| ADR-0001 | Kezor.Core em C# puro, sem UnityEngine | LOW |
| ADR-0002 | Servidor autoritativo: o cliente só envia intenções | LOW |
| ADR-0003 | Simulação do servidor numa thread só, com tick fixo | LOW |
| ADR-0004 | Protocolo de texto por linha e snapshots a 10 Hz com AOI | LOW |
| ADR-0010 | Realm e canais: um processo com todos os canais | LOW |
| ADR-0017 | HUD, janelas e telas de entrada: fluxo de dados do `ClientState` para a interface | HIGH |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-inventory-001 | Grade 8 × 8 por herói, item pela casa do canto, retangular sem rotação, pilhas, mover e trocar entre itens do mesmo tamanho | ADR-0001, ADR-0002, ADR-0003 ✅ |
| TR-inventory-002 | Baú 8 × 15 e até 2 000 000 000 de ouro por conta, compartilhado pelos personagens | ADR-0010 ✅ |
| TR-inventory-004 | CanReceive simula a entrada, já tirando o que sai, antes de troca e compra | ADR-0001, ADR-0002, ADR-0003 ✅ |
| TR-inventory-005 | Versão da grade; o servidor reenvia a grade quando a versão muda | ADR-0004, ADR-0017 ✅ |
| TR-inventory-007 | Toda operação de mochila e baú é um comando (IMOVE, VPUT, VTAKE, VGOLDIN…) com OK/ERR; o cliente só mostra | ADR-0002, ADR-0004 ✅ |
| TR-inventory-008 | Sessão do baú presa à distância da NPC (6,5 m), conferida a cada tick; o servidor fecha e avisa (@VAULT CLOSE) | ADR-0010 ✅ |

**Requirements covered by Accepted ADRs**: 6 / 6 · **Untraced**: None

## Stories

| # | Story | Type | Status | TR |
|---|-------|------|--------|----|
| 001 | [Testes dos critérios do GDD de inventário e baú](story-001-criterios-que-faltam-teste.md) | Logic | In Review | `TR-inventory-001`, `TR-inventory-002`, `TR-inventory-003`, `TR-inventory-007`, `TR-inventory-008` |
| 002 | [Baú da conta com um dono por vez no Realm](story-002-bau-com-lease-no-realm.md) | Logic | In Review | `TR-inventory-002`, `TR-inventory-008` |
| 003 | [Dois clientes tentando abrir o mesmo baú em canais diferentes](story-003-bau-em-dois-canais.md) | Integration | In Review | `TR-inventory-002` |
| 004 | [Pegar uma pilha que não cabe inteira](story-004-pilha-que-nao-cabe.md) | Logic | In Review | `TR-inventory-001` |

## Definition of Done

- Every story implemented, reviewed and closed with `/story-done`
- Every acceptance criterion of design/gdd/inventory-and-vault.md verified
- Logic and Integration stories have passing tests in the test root (`Assets/Tests/EditMode`, `Assets/Tests/PlayMode`)
- Visual/Feel and UI stories have retained screenshots in `production/qa/evidence/`; o sign-off de Visual/Feel é do próprio Alex Lima (dev solo; recomendação do PR-EPIC aplicada)

> Escrito em 2026-11-30 por Claude com autorização de Alex Lima para aplicar as recomendações (`/create-epics`, modo autônomo). PR-EPIC: CONCERNS, recomendações aplicadas (Realm separado de TLS, soak em épico próprio por último, cada TR com um dono, Core pode começar antes da Foundation).
