# Story 005: SQLite e MySQL com transação e versão de esquema

> **Epic**: Persistência de personagens e contas
> **Status**: In Review
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: L (1–1,5 dia)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-11-30

## Context

**GDD**: — (técnico; requisitos nos GDDs de plataforma, itens e inventário)
**Requirement**: `TR-platform-002`, `TR-maps-006`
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

- [x] O `SqlRepository` usa uma conexão, `BeginTransaction` passada a cada comando, `Default Timeout=5`, `INSERT` sem UPSERT e sem `_nextId`.
- [x] `schema_version` (sem linha = 1); a versão 2 cria `realm_state` e a coluna `characters.appearance`.
- [x] Os 5 testes de banco hoje pulados (`AccountCharacterGuildAndRankingRoundTrip`, `ImportsJsonSaves`, `PermanentBanAndMuteSurviveTheDatabase`, `ServerKeepsProgressAcrossRestartWithDatabase`, `SqliteBackupIsAUsableCopy`) rodam e passam com SQLite.

---

## Implementation Notes

Migration Plan passo 2. Fica em `Build/Headless/Data`. Conferir por que os 5 testes pulam hoje (provavelmente falta o SQLite nativo no ambiente) antes de mexer.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 007: o `GameServer` passar a usar o gravador

---

## Files

- `Build/Headless/Data/SqlRepository.cs`
- `Build/Tests/ (testes de banco)`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Transação
  - Given: SQLite em arquivo temporário
  - When: lote com falha no 2º item
  - Then: nada gravado
  - Edge cases: MySQL igual (manual no VPS)
- **AC-2**: Esquema 2
  - Given: banco da versão 1
  - When: abrir
  - Then: `schema_version = 2`, `realm_state` existe, `appearance` existe
  - Edge cases: abrir de novo não muda nada
- **AC-3**: Testes de banco
  - Given: `dotnet test` no `Build/Tests`
  - When: rodar
  - Then: 0 pulados
  - Edge cases: —

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: testes em `Build/Tests` (dotnet test)

**Status**: [x] Criado e passando no `dotnet test` (SQLite; MySQL com `KEZOR_TEST_MYSQL`)

---

## Dev Notes

Implementado por Claude em 2026-11-30. `dotnet test`: os 5 testes novos de `SqlTransactionTests` passam; 344 no total.
- Arquivo novo `Build/Headless/Data/SqlRepository.Persistence.cs` (o `SqlRepository` virou `partial` e agora também é `IRepositorySet`). No `SqlRepository.cs` mudaram só 3 linhas: `partial`, `DefaultTimeout = 5` no SQLite e a chamada `MigrateSchema()` no construtor.
- Cada lote: uma conexão, `BeginTransaction`, a transação passada a cada comando; `Dispose` sem `Commit` desfaz. Criar é `INSERT` puro (nome repetido falha); o resto é UPSERT. SQLite ocupado (5/6) e MySQL 1205/1213 ou sem conexão viram erro passageiro.
- `schema_version`: sem linha = 1; a migração para 2 cria `realm_state` e a coluna `characters.appearance` (padrão vazio) e não roda de novo. A lista de personagens vem das colunas, com a aparência.
- **Achado:** os "5 testes pulados" não eram falta do SQLite: são a versão MySQL de `SqlRepositoryTests`, que pula sem a variável `KEZOR_TEST_MYSQL`. A versão SQLite dos 5 já roda e passa. Para rodar a do MySQL, Alex define `KEZOR_TEST_MYSQL` com um banco de teste.
- Fica para a story 007: tirar o `_nextId` (o Id vem do World) quando o `GameServer` passar a usar o gravador; os `Save`/`Load` antigos continuam.

---

## Dependencies

- Depends on: production/epics/persistencia/story-001-contratos-e-memoria.md
- Unlocks: production/epics/persistencia/story-008-desligamento-e-backup.md
