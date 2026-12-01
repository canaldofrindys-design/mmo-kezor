# Story 009: Nada some nem duplica quando o servidor cai

> **Epic**: Persistência de personagens e contas
> **Status**: In Progress
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M (4–6 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-01

## Context

**GDD**: — (técnico; requisitos nos GDDs de plataforma, itens e inventário)
**Requirement**: `TR-inventory-006`, `TR-items-005`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0011: Persistência: SQLite e MySQL com transação, gravada fora da thread do jogo
**ADR Decision Summary**: SQLite (padrão) e MySQL; um `PersistenceWriter` com thread própria é o único que lê e grava, recebe snapshots versionados em `SaveBatch` e grava cada lote numa transação; snapshot mais velho nunca sobrescreve um mais novo.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.6 (6000.6.7f1); servidor .NET 8 | **Risk**: LOW
**Engine Notes**: Nada de API da Unity. Pacotes de banco (`Microsoft.Data.Sqlite`, `MySqlConnector`) só em `Build/Headless/Data`, nunca no Core. Editor sem domain reload: a thread do gravador para com `Join` em `OnDisable`/`OnApplicationQuit`/`beforeAssemblyReload`.

**Control Manifest Rules (this layer)**:
- Required: só o `PersistenceWriter` chama repositório; World e Realm mandam `SaveBatch`/`LoadRequest` (ADR-0011)
- Required: cada lote numa transação (`IUnitOfWork`; `Dispose` sem `Commit` desfaz) (ADR-0011)
- Forbidden: pacote de banco no Core; gravar na thread do jogo (ADR-0011, ADR-0003)
- Guardrail: o autosave não muda o tick (diferença < 1 ms na média com 100 bots) (ADR-0011, ADR-0014)

---

## Acceptance Criteria

- [ ] Troca entre dois heróis gera um só `SaveBatch` com os dois; baú gera `{conta, herói}`; imposto gera `{guilda, herói}`.
- [ ] Host com SQLite: matar o processo durante 1 000 trocas e baús seguidos; ao ligar, a soma de cada item (por tipo e nível) e de todo o ouro em mochilas, baús e cofres é a mesma de antes.

---

## Implementation Notes

Migration Plan passo 6 e Validation Criteria do ADR-0011. É o critério que libera o teste fechado com estranhos (Milestone M1).

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Épico Inventário e baú: o lease do baú

---

## Files

- `Assets/Tests/EditMode/PersistenceBatchTests.cs`
- `Build/Tests/ConservationSoak (ferramenta de teste)`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Lote único por operação
  - Given: troca, baú e imposto
  - When: cada operação
  - Then: um `SaveBatch` com as chaves certas
  - Edge cases: troca cancelada não gera lote
- **AC-2**: Conservação com queda
  - Given: script com 1 000 trocas e baús e um kill no meio
  - When: religar
  - Then: somas iguais
  - Edge cases: kill 5 vezes em pontos diferentes

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: `Assets/Tests/EditMode/PersistenceBatchTests.cs` + relatório do teste de queda em `production/qa/`

**Status**: [ ] Not yet created

---

## Dev Notes (2026-12-01, Claude)

- Feito antes do gravador: a ferramenta do AC-2 (`Kezor.Server --audit`, `--autosave`, `Kezor.Bots --scenario bau`) e uma primeira
  medida com 6 quedas por `kill -9` no meio de operações de baú: nada sumiu nem duplicou. Evidência em
  `production/qa/evidence/conservacao-kill9-baseline.md`. Isso não prova a ausência da janela entre gravar o herói e a conta; o AC-1
  fecha a janela e depende da Persistência 007 parte 2.
- Falta: AC-1 inteiro; trocas entre jogadores no teste de queda; as 1 000 trocas e baús seguidos com o gravador ligado.

---

## Dependencies

- Depends on: production/epics/persistencia/story-008-desligamento-e-backup.md
- Unlocks: None
