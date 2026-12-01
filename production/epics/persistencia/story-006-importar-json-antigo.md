# Story 006: Importar o JSON antigo numa transação

> **Epic**: Persistência de personagens e contas
> **Status**: In Review
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: S (2–3 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-11-30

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

- [x] `ImportJson` roda numa transação, antes de o gravador começar.
- [x] Se a importação falha no meio, o banco fica como estava e o servidor não sobe (mensagem clara no log).

---

## Implementation Notes

Migration Plan passo 3.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 003: `pending/`

---

## Files

- `Build/Headless/Data/SqlRepository.cs`
- `Build/Tests/ (teste de importação)`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Importação atômica
  - Given: pasta com 3 heróis, um corrompido
  - When: importar
  - Then: nenhum entra e o log diz qual arquivo
  - Edge cases: pasta vazia
- **AC-2**: Ordem
  - Given: servidor subindo
  - When: há JSON para importar
  - Then: o gravador só começa depois
  - Edge cases: —

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: teste em `Build/Tests`

**Status**: Pronto: `Build/Tests/ServerData/ImportJsonTests.cs` (3 testes: arquivo corrompido não grava nada e diz qual é; pasta vazia ou inexistente importa 0 sem erro; pasta boa entra inteira) + `SqlRepositoryTests.ImportsJsonSaves` continua passando. Suite: 426 passando, 5 pulados.

---

## Dev Notes (2026-11-30)

- `SqlRepository.ImportJson` agora tem duas fases: lê e confere todos os arquivos (contas, heróis, guildas e ranking.json) e só então grava tudo numa transação só. Arquivo que não abre gera `ImportFailedException` com `FileName` (ex.: `characters/segundo.json`) e nada é gravado.
- **Mudança de comportamento**: antes um arquivo ruim era pulado com aviso e o resto entrava; agora a importação para inteira (é o que a story pede). Como a importação só roda com o banco sem nenhuma conta, depois de consertar ou tirar o arquivo basta iniciar de novo.
- `Program.cs`: falha na importação escreve `ERRO: a cópia dos saves em arquivo para o banco parou e nada foi gravado (...)` e o servidor sai com código 1.
- Ordem (AC 2): a importação roda no `Program.cs` antes de criar o `GameServer`; o `PersistenceWriter` ainda não está ligado ao jogo (story 007), e quando estiver vai ser criado depois deste ponto.
- Os `Save` públicos passaram a chamar `Write(conexão, transação, ...)`, o mesmo SQL de antes.

---

## Dependencies

- Depends on: production/epics/persistencia/story-005-sql-com-transacao.md
- Unlocks: None
