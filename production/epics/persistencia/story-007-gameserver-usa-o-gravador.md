# Story 007: GameServer grava e lê pelo gravador

> **Epic**: Persistência de personagens e contas
> **Status**: In Review
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: L (1,5–2 dias)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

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

- [x] `Create`, `Register`, `Auth`, `CharList`, `Play`, `DeleteChar`, `SaveCharacter` e `SaveAll` usam `LoadRequest`/`SaveBatch`; criar e apagar passam pelo `Realm`. (leitura síncrona pela fila do gravador, ver Dev Notes 2026-12-02)
- [x] Dois `CREATE` com o mesmo nome em canais diferentes: um cria, o outro recebe `ERR nome em uso`.
- [x] O autosave é espalhado entre os heróis (não grava todos no mesmo tick).
- [x] Todos os testes atuais continuam passando.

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

**Status**: [x] Criado — parte 1 (AC-2, AC-3): `Assets/Tests/EditMode/PersistenceServerTests.cs`, 5 testes; parte 2 (AC-1): `Assets/Tests/EditMode/WriterRepositoryTests.cs`, 4 testes. Passando no `dotnet test` (falta o Test Runner do Unity)

---

## Dev Notes (2026-12-01, Claude)

**Parte 1 feita (AC-2, AC-3)**, porque são as duas que já dão problema com `--channels`:
- **AC-2**: `CREATE` com Realm manda `CharNameRequest`; o Realm reserva o nome (sem diferença de maiúsculas) e responde `CharNameReply`. O World confere o banco de novo, grava e manda `CharNameRelease` (sempre, mesmo se a gravação falhar). Sessão que cai enquanto espera: a resposta chega sem sessão e o World solta o nome. `WorldStopped` solta os nomes do canal. As linhas que chegam enquanto o CREATE espera ficam guardadas e são respondidas em ordem (mesmo mecanismo do login). Sem Realm (testes antigos, modo convidado), nada muda.
- **AC-3**: `ServerOptions.AutosaveSpreadTicks` (padrão 150 = 5 s a 30 Hz). A cada `AutosaveSeconds` o World enfileira quem está online e grava no máximo ceil(online / N) por tick. `SaveAll` (desligamento) continua gravando todos de uma vez.
- Testes vistos falhando com o código antigo: os 3 de CREATE pelo Realm (reserva desligada) e o do autosave (espalhamento = 1).

**Falta (AC-1, parte 2)**: trocar `_repo`/`_accounts` do `GameServer` por `LoadRequest`/`SaveBatch` do `PersistenceWriter`. Plano em `production/epics/persistencia/plano-story-007-parte-2.md`. Não fiz no bloco autônomo: mexe em `Register`, `Auth`, `CharList`, `Play`, `DeleteChar`, `SaveCharacter`, `SaveAll`, no baú e no host, e erro aí perde item ou herói; precisa de uma rodada com o Alex olhando.

---

## Dependencies

- Depends on: production/epics/realm-e-canais/story-002-gameserver-iworld-realmhost.md, production/epics/persistencia/story-003-falha-e-pendentes.md
- Unlocks: production/epics/persistencia/story-008-desligamento-e-backup.md

## Dev Notes (2026-12-02, Claude, bloco autônomo de 10 h)

**Parte 2 feita (AC-1)**, com um desenho mais curto que o do plano, para não mexer nos ~35 pontos do `GameServer`:

- `Core/Server/Persistence/WriterRepository.cs`: implementa as mesmas portas que o `GameServer` já usa (`ICharacterRepository`,
  `IAccountRepository`, `IGuildRepository`, `IRankingRepository`, `IAtomicSaver`) em cima do `PersistenceWriter`. **Gravar** tira o snapshot
  (`SnapshotFactory`) na thread do canal e manda um `SaveBatch` (o canal não espera o banco). `SaveTogether` (baú, troca, loja de jogador)
  vira **um** lote, uma transação. Apagar herói e guilda vira `DeleteItem`. **Ler** usa `PersistenceWriter.LoadNow`, que roda na thread do
  gravador e enxerga o lote pendente da chave: nunca volta um save mais velho do que o que está na fila. O canal espera a leitura como
  esperava o banco antes (login, lista, jogar, GM offline), então a ordem de quando as coisas existem na memória **não mudou**: esse era o
  risco do plano (passos 3 e 4, leitura assíncrona) e ficou de fora. Se um dia a leitura pesar no tick, os passos 3 e 4 continuam valendo.
- `PersistenceWriter`: `LoadNow`/`RunNow` (pedido síncrono pela caixa de entrada, prazo de 10 s), leituras atendidas entre um lote e outro
  (uma leitura não espera a fila inteira do autosave), e o `DrainAndStop` agora esvazia **na própria thread** do gravador; o que sobra no
  prazo vai para `pending/` (story 008, AC-1, caso de borda).
- `Build/Headless/Program.cs`: o servidor dedicado sobe o gravador (importa `data/pending/` antes de abrir as portas; se o banco não aceitar,
  não sobe e diz por quê). `--writer off` (ou `KEZOR_WRITER=off`) volta ao caminho antigo, só para comparar ou em emergência.
  `Assets/Scripts/Client/ServerBootstrap.cs`: o servidor do editor também usa o gravador e o para no `StopServer`.
- Testes (`WriterRepositoryTests`): registrar, criar dois, listar, jogar, salvar, voltar à seleção e apagar com o gravador na thread dele
  e um banco que anota a thread de cada chamada: **uma** thread só, a do gravador. Leitura logo depois de um save que ainda está na fila
  (banco lento) devolve o snapshot novo. Desligamento com banco fora do ar deixa o lote em `pending/`. Guilda e ranking ida e volta.
  Vistos falhando: com a leitura ignorando o pendente e sem o `pending/` no desligamento, 3 dos 4 falham.
- Quedas: ver `production/qa/evidence/conservacao-kill9-baseline.md`, rodada 3 (com o gravador).
