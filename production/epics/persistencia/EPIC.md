# Epic: Persistência de personagens e contas

> **Layer**: Foundation
> **GDD**: — (técnico, sem GDD por decisão de Alex Lima em 2026-11-29; sistema 21)
> **Architecture Module**: Repositórios (`IAccountRepository`, `ICharacterRepository`, `IGuildRepository`, `IRankingRepository`), `PersistenceWriter`
> **Status**: Ready
> **Engine Risk**: LOW
> **Stories**: 9 criadas em 2026-11-30 (001–006 In Review)
> **Manifest Version**: 2026-11-30

## Overview

Salvar ao sair, no autosave e no desligamento, com backup. O código já grava em SQLite ou MySQL, mas na thread do jogo e sem transação; o ADR-0011 decide um `PersistenceWriter` com thread própria, lotes em transação e versões. **Depois de Realm e canais**, porque onde a conta e o baú moram muda com a extração.

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|------------------|-------------|
| ADR-0011 | Persistência: SQLite e MySQL com transação, gravada fora da thread do jogo | LOW |
| ADR-0010 | Realm e canais: um processo com todos os canais | LOW |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-platform-002 | Salvar ao sair, a cada AutosaveSeconds e no desligamento; backup do banco | ADR-0011 ✅ |
| TR-classes-003 | Classe, atributos (incluindo o Comando do Comandante) e pontos livres persistem no personagem | ADR-0011 ✅ |
| TR-combat-004 | Skills aprendidas e atalhos (1–0, QWER) persistem; buffs e vitais não | ADR-0011 ✅ |
| TR-items-005 | Todos os campos do item persistem na mochila, equipamento ou baú | ADR-0011 ✅ |
| TR-inventory-006 | Mochila salva com o personagem e baú com a conta, sem perder item entre as duas gravações | ADR-0010, ADR-0011 ✅ |
| TR-maps-006 | Posição salva com LayoutVersion; posição dentro de parede vai para o ponto livre mais próximo | ADR-0011 ✅ |

**Requirements covered by Accepted ADRs**: 6 / 6 · **Untraced**: None

## Stories

| # | Story | Type | Status | TR |
|---|-------|------|--------|----|
| 001 | [Contratos de persistência e repositório em memória](story-001-contratos-e-memoria.md) | Logic | In Review | `TR-platform-002`, `TR-inventory-006` |
| 002 | [PersistenceWriter: fila, versões e coalescência](story-002-gravador-versoes-coalescencia.md) | Logic | In Review | `TR-platform-002`, `TR-inventory-006` |
| 003 | [Falha, repetição e pasta de pendentes](story-003-falha-e-pendentes.md) | Logic | In Review | `TR-platform-002`, `TR-inventory-006` |
| 004 | [Repositório JSON com troca segura de arquivo](story-004-json-com-transacao.md) | Integration | In Review | `TR-platform-002`, `TR-items-005` |
| 005 | [SQLite e MySQL com transação e versão de esquema](story-005-sql-com-transacao.md) | Integration | In Review | `TR-platform-002`, `TR-maps-006` |
| 006 | [Importar o JSON antigo numa transação](story-006-importar-json-antigo.md) | Integration | In Review | `TR-platform-002` |
| 007 | [GameServer grava e lê pelo gravador](story-007-gameserver-usa-o-gravador.md) | Integration | In Progress (parte 1) | `TR-platform-002`, `TR-classes-003`, `TR-combat-004`, `TR-inventory-006` |
| 008 | [Desligamento ordenado e backup com o servidor ligado](story-008-desligamento-e-backup.md) | Integration | In Progress (AC-2 e AC-4 sem o gravador) | `TR-platform-002` |
| 009 | [Nada some nem duplica quando o servidor cai](story-009-conservacao-com-queda.md) | Integration | In Review (transação no banco, sem o gravador) | `TR-inventory-006`, `TR-items-005` |

## Definition of Done

- Every story implemented, reviewed and closed with `/story-done`
- Every Validation Criteria item of the governing ADRs verified
- Logic and Integration stories have passing tests in the test root (`Assets/Tests/EditMode`, `Assets/Tests/PlayMode`)
- Visual/Feel and UI stories have retained screenshots in `production/qa/evidence/`; o sign-off de Visual/Feel é do próprio Alex Lima (dev solo; recomendação do PR-EPIC aplicada)

> Escrito em 2026-11-30 por Claude com autorização de Alex Lima para aplicar as recomendações (`/create-epics`, modo autônomo). PR-EPIC: CONCERNS, recomendações aplicadas (Realm separado de TLS, soak em épico próprio por último, cada TR com um dono, Core pode começar antes da Foundation).
