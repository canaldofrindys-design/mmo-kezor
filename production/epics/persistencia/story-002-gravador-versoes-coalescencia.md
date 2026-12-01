# Story 002: PersistenceWriter: fila, versões e coalescência

> **Epic**: Persistência de personagens e contas
> **Status**: In Review
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: L (1–1,5 dia)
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

- [x] Um lote `{herói@5}` que chega depois de `{herói@6}` não muda o que está gravado.
- [x] Um lote com exatamente as mesmas chaves de um pendente substitui o pendente (coalescência).
- [x] `LoadRequest` de uma chave com lote pendente devolve o snapshot pendente, não o gravado.
- [x] Testes rodam síncronos (`Pump()`), sem subir thread; o modo com thread existe e tem `Stop()` idempotente com `Join`.

---

## Implementation Notes

Migration Plan passo 1 (parte 2), Decisões 4, 5, 6 e 8 do ADR-0011. A versão é por chave e dada pelo dono na hora de serializar.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 003: falha, repetição e `pending/`

---

## Files

- `Assets/Scripts/Core/Server/Persistence/PersistenceWriter.cs`
- `Assets/Tests/EditMode/PersistenceWriterTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Versão velha não sobrescreve
  - Given: gravado `herói@6`
  - When: chega `herói@5` e `Pump()`
  - Then: continua `@6`
  - Edge cases: mesma versão é ignorada
- **AC-2**: Coalescência
  - Given: lote pendente `{herói@3}`
  - When: chega `{herói@4}` antes do `Pump()`
  - Then: o repositório recebe uma gravação só, com `@4`
  - Edge cases: lote `{herói, conta}` não coalesce com `{herói}`
- **AC-3**: Lê o pendente
  - Given: repositório fora do ar com `herói@7` pendente e `@6` gravado
  - When: `LoadRequest(char:herói)`
  - Then: devolve `@7`
  - Edge cases: chave sem pendente lê do repositório
- **AC-4**: Thread e Stop
  - Given: gravador com thread
  - When: `Stop()` duas vezes
  - Then: sem exceção e sem thread viva
  - Edge cases: `Stop()` com fila cheia grava tudo antes

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/PersistenceWriterTests.cs`

**Status**: [x] Criado e passando no `dotnet test` (falta o Test Runner do Unity)

---

## Dev Notes

Implementado por Claude em 2026-11-30. `dotnet test`: os 10 testes de `PersistenceWriterTests` passam.
- Arquivo: `Assets/Scripts/Core/Server/Persistence/PersistenceWriter.cs`. Modo síncrono (`Pump()`) para os testes e modo com thread (`Start()`, `DrainAndStop()` idempotente, `Join` de 5 s).
- Cobertos: versão velha ou igual não sobrescreve; coalescência só com as mesmas chaves (o lote da frente, que pode estar sendo repetido, não é trocado); leitura devolve o pendente; com o banco fora e sem pendente, a leitura devolve erro, não um herói vazio.
- Já adiantado da story 003: erro passageiro deixa o lote na frente e repete no próximo passo; erro permanente volta `SaveResult(Ok: false)`. A espera crescente e a pasta `pending/` foram feitas na story 003.

---

## Dependencies

- Depends on: production/epics/persistencia/story-001-contratos-e-memoria.md
- Unlocks: production/epics/persistencia/story-003-falha-e-pendentes.md, production/epics/itens-runas-forja/story-004-forja-atomica.md
