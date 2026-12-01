# Story 007: GameServer grava e lê pelo gravador

> **Epic**: Persistência de personagens e contas
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: L (1,5–2 dias)
> **Manifest Version**: 2026-11-30
> **Last Updated**: —

## Context

**GDD**: — (técnico; requisitos nos GDDs de plataforma, itens e inventário)
**Requirement**: `TR-platform-002`, `TR-classes-003`, `TR-combat-004`, `TR-inventory-006`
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

- [ ] `Create`, `Register`, `Auth`, `CharList`, `Play`, `DeleteChar`, `SaveCharacter` e `SaveAll` usam `LoadRequest`/`SaveBatch`; criar e apagar passam pelo `Realm`.
- [ ] Dois `CREATE` com o mesmo nome em canais diferentes: um cria, o outro recebe `ERR nome em uso`.
- [ ] O autosave é espalhado entre os heróis (não grava todos no mesmo tick).
- [ ] Todos os testes atuais continuam passando.

---

## Implementation Notes

Migration Plan passo 4. Depende do Realm (story realm 002). **Commitar antes**: mexe em muitos pontos do `GameServer`.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 008: desligamento

---

## Files

- `Assets/Scripts/Core/Server/GameServer*.cs`
- `Assets/Tests/EditMode/PersistenceServerTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Fluxos pelo gravador
  - Given: servidor com `InMemoryRepositorySet`
  - When: registrar, criar, jogar, sair
  - Then: o repositório só é tocado pelo gravador (contador de chamadas por thread)
  - Edge cases: `LoadRequest` pendente segura as linhas seguintes da sessão
- **AC-2**: Nome em dois canais
  - Given: dois World
  - When: `CREATE Ana` nos dois
  - Then: um OK, um `ERR nome em uso`
  - Edge cases: maiúsculas diferentes
- **AC-3**: Autosave espalhado
  - Given: 100 heróis
  - When: um ciclo de autosave
  - Then: no máximo ceil(100/N) por tick
  - Edge cases: —

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: `Assets/Tests/EditMode/PersistenceServerTests.cs`

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: production/epics/realm-e-canais/story-002-gameserver-iworld-realmhost.md, production/epics/persistencia/story-003-falha-e-pendentes.md
- Unlocks: production/epics/persistencia/story-008-desligamento-e-backup.md
