# Story 001: Contratos de persistência e repositório em memória

> **Epic**: Persistência de personagens e contas
> **Status**: In Review
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M (4–6 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-11-30

## Context

**GDD**: — (técnico; requisitos nos GDDs de plataforma, itens e inventário)
**Requirement**: `TR-platform-002`, `TR-inventory-006`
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

- [x] Existem no Core os records `SnapshotItem` (e filhos), `SaveBatch`, `SaveResult`, `LoadRequest`, `LoadResult` e as interfaces `IUnitOfWork`, `IUnitOfWorkFactory`, `IRepositorySet`, `IPersistenceWriter`, como na seção Key Interfaces do ADR-0011. Teste: `Core/Server/Persistence/PersistenceContracts.cs` (todos os tipos).
- [x] `InMemoryRepositorySet` grava um lote numa unidade de trabalho; se falhar no 2º item, nada do lote fica gravado. Teste: `PersistenceWriterTests.ABatchIsAllOrNothing`.
- [x] Compila no `Build/Core` (netstandard2.1, C# 9) sem pacote de banco. Teste: `dotnet build Build/Core` (2026-12-02).

---

## Implementation Notes

Migration Plan passo 1 (parte 1). Usar o polyfill `IsExternalInit` que já existe em `Core/Common/` (criado na story realm 001). O repositório em memória tem um gancho de teste para falhar no N-ésimo item.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 002: o `PersistenceWriter`

---

## Files

- `Assets/Scripts/Core/Server/Persistence/PersistenceContracts.cs`
- `Assets/Scripts/Core/Server/Persistence/InMemoryRepositorySet.cs`
- `Assets/Tests/EditMode/PersistenceContractTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Contratos compilam
  - Given: `Build/Core`
  - When: `dotnet build`
  - Then: sem erro e sem referência a pacote de banco
  - Edge cases: —
- **AC-2**: Lote atômico
  - Given: repositório em memória que falha no 2º item
  - When: gravar `{herói, conta}`
  - Then: nem o herói nem a conta mudam
  - Edge cases: falha no 1º item; lote vazio
- **AC-3**: Sem pacote de banco
  - Given: o Core
  - When: procurar `Microsoft.Data.Sqlite`/`MySqlConnector`
  - Then: nada
  - Edge cases: —

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/PersistenceContractTests.cs`

**Status**: [x] Criado e passando no `dotnet test` (falta o Test Runner do Unity)

---

## Dev Notes

Implementado por Claude em 2026-11-30, junto com a story 002. `dotnet test`: 262 de 262 passando (5 pulados de banco).
- Arquivos: `Assets/Scripts/Core/Server/Persistence/PersistenceContracts.cs` (records e interfaces exatamente como na seção Key Interfaces do ADR-0011, mais `IPersistenceReplySink` e `TransientPersistenceException`), `InMemoryRepositorySet.cs` (com ganchos de teste `FailOnItem`, `FailTransient`, `Offline`).
- Testes em `Assets/Tests/EditMode/PersistenceWriterTests.cs` (`KeysFollowTheAdr`, `ABatchIsAllOrNothing`, `DeleteRemovesTheCharacterAndItsIndex`).
- Ainda não ligado ao `GameServer` (é a story 007).

---

## Dependencies

- Depends on: None
- Unlocks: production/epics/persistencia/story-002-gravador-versoes-coalescencia.md
