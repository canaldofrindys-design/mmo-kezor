# Story 008: Desligamento ordenado e backup com o servidor ligado

> **Epic**: Persistência de personagens e contas
> **Status**: In Review (AC-3 espera o Play 20 vezes do Alex no editor)
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M (4–6 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: — (técnico; requisitos nos GDDs de plataforma, itens e inventário)
**Requirement**: `TR-platform-002`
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

- [x] Desligamento na ordem da Decisão 9: para de aceitar comandos → todos geram `SaveBatch` → backup → `DrainAndStop` (10 s; o `Program.cs` espera 15 s no SIGTERM e 4,5 s ao fechar a janela).
- [x] `BackupItem` com o servidor ligado gera um arquivo que abre e tem todas as contas.
- [ ] Editor: entrar e sair do Play 20 vezes sem thread do gravador viva nem `.tmp` sobrando.
- [x] ADR-0005 fica marcado `Superseded by ADR-0011` (conferir; já está no índice).

---

## Implementation Notes

Migration Plan passos 5 e 8.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Épico Soak: medir o tick com autosave

---

## Files

- `Build/Headless/Program.cs`
- `Assets/Scripts/Client/ServerBootstrap.cs`
- `production/qa/evidence/persistencia-play-20-vezes.md`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Ordem do desligamento
  - Given: host com heróis online
  - When: SIGTERM
  - Then: log na ordem da Decisão 9 e todos gravados
  - Edge cases: banco lento: o que não gravou vai para `pending/`
- **AC-2**: Backup ligado
  - Given: servidor com 3 contas
  - When: `BackupItem`
  - Then: o arquivo abre e tem as 3
  - Edge cases: —
- **AC-3**: Play 20 vezes (manual)
  - Setup: editor sem domain reload
  - Verify: Play/Stop 20 vezes
  - Pass condition: zero thread do gravador e zero `.tmp`

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: teste em `Build/Tests` + nota manual em `production/qa/evidence/`

**Status**: [x] `Assets/Tests/EditMode/WriterRepositoryTests.cs` (`ShutdownWithADatabaseThatDoesNotAnswer_ParksWhatWasLeftInPending`), `HostShutdownSaveTests`, `PersistenceWriterTests.BackupWaitsForTheBatchesBeforeIt` + rodada com bots em `production/qa/evidence/conservacao-kill9-baseline.md` (rodada 3). [ ] AC-3 manual (Play 20 vezes) em `production/qa/evidence/persistencia-play-20-vezes.md`, a fazer pelo Alex

---

## Dependencies

- Depends on: production/epics/persistencia/story-007-gameserver-usa-o-gravador.md, production/epics/persistencia/story-005-sql-com-transacao.md
- Unlocks: production/epics/persistencia/story-009-conservacao-com-queda.md

## Dev Notes (2026-12-01, Claude, bloco autônomo)

- AC-4: `docs/architecture/adr-0005-persistencia-sql-server.md` já diz `Superseded by ADR-0011` (linha do status). Conferido.
- AC-2 sem o gravador (o `backup` do console faz `SaveAll` e `VACUUM INTO`, na thread do canal): servidor com 30 bots mexendo no baú e
  autosave a cada 2 s, `backup` no console no meio. A cópia `backups/kezor-<data>.db` abre com `Kezor.Server --audit --db sqlite:<cópia>`
  e tem as 30 contas e os 30 heróis, com o mesmo resumo de conservação (`58bf55a50228f4e2`) do banco depois do desligamento. Com o
  gravador, o mesmo teste passa a mandar um `BackupItem`; o teste automático `BackupWaitsForTheBatchesBeforeIt` já cobre a ordem.
- AC-1 e AC-3 dependem do gravador (Persistência 007 parte 2). O desligamento atual (para de aceitar, `SaveAll`, sai) já salva todos;
  ver as quedas e desligamentos em `production/qa/evidence/conservacao-kill9-baseline.md`.
- Tempo do desligamento hoje (sem o gravador): com 100 heróis online e SQLite, `Desligando` e `Todos os personagens salvos`
  saem no mesmo segundo do log (soak de 2026-12-01 18:33 e as quedas limpas da conservação), bem dentro dos 4,5 s de fechar a
  janela no Windows. Medir de novo depois do gravador (o `DrainAndStop` de 10 s entra no meio).
- O caso de borda do AC-1 (banco lento: o que não gravou vai para `pending/`) **não** está coberto hoje: sem o gravador a falha só
  vai para o log. Explicado em `plano-story-007-parte-2.md`, Riscos; depende do passo 2 da 007.
- Teste `HostShutdownSaveTests` (repositório JSON em pasta temporária, dois canais): parar o host grava o estado mais novo de cada
  herói online. Visto falhar tirando o `SaveAll` do fim do laço do canal no `RealmHost`. Cobre o "todos gravados" do AC-1 no
  desenho de hoje; a ordem da Decisão 9 (com backup e `DrainAndStop`) continua esperando o gravador.

## Dev Notes (2026-12-02, Claude, com o gravador)

- **AC-1**: `Program.cs` desliga na ordem da Decisão 9: `realmHost.Stop()` (para os comandos e cada canal gera o lote de todos) →
  `BackupItem` → `DrainAndStop` (10 s; 3 s quando a janela do Windows fecha, que dá uns 5 s). O `DrainAndStop` esvazia na thread do
  gravador e o que sobrar no prazo vai para `data/pending/` (log: `AVISO: o banco não gravou tudo...`), importado no início seguinte antes
  de abrir as portas. Log de um desligamento com 70 bots: `Desligando` → `Backup do banco pedido ao gravador` →
  `Gravando no banco o que falta (71 lote(s))` → `Todos os personagens salvos`, no mesmo segundo.
- **AC-2 com o gravador**: o backup do desligamento acima abre com `--audit --db sqlite:<cópia>` e dá o mesmo resumo e a mesma divisão
  herói/baú do banco (70 contas, 70 heróis, `46613c1ab44ef73c`). O backup de 6 h e o comando `backup` também vão pela fila.
- **AC-3** (manual, Alex): o `ServerBootstrap` sobe e para o gravador junto com o host; o log de parada diz `gravador parado`.
  Entrar e sair do Play 20 vezes e conferir que não sobra `.tmp` na pasta de saves nem a linha `gravador VIVO`.
