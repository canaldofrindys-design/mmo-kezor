# Epic: Itens, runas e Forja Arcana

> **Layer**: Core
> **GDD**: design/gdd/items-and-forge.md
> **Architecture Module**: Itens (`Item`, `ItemDatabase`, `ArcaneForge`, `RuneService`, `ArmorSets`)
> **Status**: Ready
> **Engine Risk**: HIGH
> **Stories**: 7 criadas em 2026-11-30 (6 Ready, 1 Blocked pela Persistência)
> **Manifest Version**: 2026-11-30

## Overview

Banco de itens, instâncias com nível 0–15, runas Aurora/Eclipse/Vital com sorteio no servidor e a Forja Arcana (+10~+15, Vórtice, asas): o pilar "Risco na Forja". A Vertical Slice achou o fluxo de aplicar runa pela interface quebrado (corrigido em 2026-11-30); falta o teste que trave isso. Testes de TR-items-004 escritos contra as interfaces de repositório, para sobreviver à migração. **Pode começar já.**

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|------------------|-------------|
| ADR-0001 | Kezor.Core em C# puro, sem UnityEngine | LOW |
| ADR-0002 | Servidor autoritativo: o cliente só envia intenções | LOW |
| ADR-0003 | Simulação do servidor numa thread só, com tick fixo | LOW |
| ADR-0007 | Render URP com shader único de cor por vértice e modelos via Resources | HIGH |
| ADR-0011 | Persistência: SQLite e MySQL com transação, gravada fora da thread do jogo | LOW |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-items-001 | Banco de itens estático (ItemDatabase) com tipo, slot, base, requisitos, durabilidade, nível de drop, classes, tamanho, tier, bônus de asas e vinculado (Bound) | ADR-0001, ADR-0002, ADR-0003 ✅ |
| TR-items-002 | Instância de item com nível 0–15, Sorte, Skill, opção 0–7, até 2 Ascendentes sem repetir, durabilidade e quantidade | ADR-0001, ADR-0002, ADR-0003 ✅ |
| TR-items-003 | Receitas da Forja (refino +10~+15, Vórtice, asas, asas de classe, Pedra da Vida) só na vila, chance e custo no servidor, sorteio no servidor; prévia sem efeito | ADR-0001, ADR-0002, ADR-0003 ✅ |
| TR-items-004 | Resultado da Forja e débito de ouro e itens acontecem juntos (sem estado parcial) | ADR-0002, ADR-0011 ✅ |
| TR-items-006 | ~~Brilho de refino e aura de Ascendente desenhados pelo cliente~~ (cancelado em 2026-12-10) | — |
| TR-items-007 | Runas (Aurora, Eclipse, Vital) aplicadas com sorteio do servidor; fora da faixa ou no máximo, recusa sem consumir | ADR-0001, ADR-0002, ADR-0003 ✅ |
| TR-items-008 | Status efetivo do item calculado dos campos e não salvo; durabilidade < 20% corta pela metade e 0 anula, e a mudança chega ao cliente | ADR-0001, ADR-0002, ADR-0003 ✅ |
| TR-items-009 | Item vinculado recusado em baú, troca, loja pessoal e queda do PK, por uma checagem única | ADR-0001, ADR-0002, ADR-0003 ✅ |

**Requirements covered by Accepted ADRs**: 8 / 8 · **Untraced**: None

## Stories

| # | Story | Type | Status | TR |
|---|-------|------|--------|----|
| 001 | [Testes dos critérios do GDD que ainda faltam](story-001-criterios-que-faltam-teste.md) | Logic | In Review | `TR-items-002`, `TR-items-003`, `TR-items-007`, `TR-items-008` |
| 002 | [Custo da Forja escala com o nível de drop](story-002-custo-por-nivel-de-drop.md) | Logic | In Review | `TR-items-003` |
| 003 | [Item vinculado: uma checagem só](story-003-vinculado-checagem-unica.md) | Logic | In Review | `TR-items-009` |
| 004 | [Forja sem estado parcial](story-004-forja-atomica.md) | Integration | In Review | `TR-items-004` |
| 005 | [Mudança de durabilidade chega ao cliente](story-005-durabilidade-chega-ao-cliente.md) | Logic | In Review | `TR-items-008` |
| 006 | [Brilho do refino visível no herói e para outros](story-006-brilho-no-heroi.md) | Visual/Feel | Cancelada (2026-12-10, equipamento não aparece no corpo) | `TR-items-006` |
| 007 | [Teste que trava o arrastar da runa](story-007-teste-arrastar-runa.md) | Logic | In Review | `TR-items-007` |

## Definition of Done

- Every story implemented, reviewed and closed with `/story-done`
- Every acceptance criterion of design/gdd/items-and-forge.md verified
- Logic and Integration stories have passing tests in the test root (`Assets/Tests/EditMode`, `Assets/Tests/PlayMode`)
- Visual/Feel and UI stories have retained screenshots in `production/qa/evidence/`; o sign-off de Visual/Feel é do próprio Alex Lima (dev solo; recomendação do PR-EPIC aplicada)

> Escrito em 2026-11-30 por Claude com autorização de Alex Lima para aplicar as recomendações (`/create-epics`, modo autônomo). PR-EPIC: CONCERNS, recomendações aplicadas (Realm separado de TLS, soak em épico próprio por último, cada TR com um dono, Core pode começar antes da Foundation).
