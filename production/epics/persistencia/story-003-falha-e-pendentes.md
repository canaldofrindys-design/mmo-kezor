# Story 003: Falha, repetição e pasta de pendentes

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

- [x] Erro passageiro (conexão caiu, banco ocupado) repete o lote com espera crescente sem travar outros lotes de outras chaves.
- [x] Se o banco não volta no prazo, o lote vai para `data/pending/*.json` e é importado no início do próximo boot.
- [x] O jogador vê um aviso só quando a gravação dele falha de vez.

---

## Implementation Notes

Decisão 7 do ADR-0011 e Migration Plan passo 3 (a parte de `pending/`).

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 006: importação do JSON antigo

---

## Files

- `Assets/Scripts/Core/Server/Persistence/PersistenceWriter.cs`
- `Assets/Tests/EditMode/PersistenceFailureTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Repete
  - Given: repositório que falha 2 vezes e depois aceita
  - When: lote e `Pump()` até gravar
  - Then: gravado uma vez
  - Edge cases: falha permanente não trava outra chave
- **AC-2**: Pendentes
  - Given: repositório fora do ar além do prazo
  - When: o prazo vence
  - Then: existe `pending/<chave>.json`; no próximo boot ele é gravado e apagado
  - Edge cases: pendente mais velho que o gravado é descartado
- **AC-3**: Aviso
  - Given: falha de vez do herói X
  - When: o `SaveResult` volta
  - Then: o World manda aviso só para X
  - Edge cases: —

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/PersistenceFailureTests.cs`

**Status**: [x] Criado e passando no `dotnet test` (falta o Test Runner do Unity)

---

## Dev Notes

Implementado por Claude em 2026-11-30. `dotnet test`: os 10 testes de `PersistenceFailureTests` passam, e os 10 de `PersistenceWriterTests` continuam passando (ganharam um relógio falso).
- `PersistenceWriter` agora recebe `PersistenceOptions` (relógio, 1 s de espera inicial, teto de 30 s, prazo `GiveUpAfter` e a pasta). A espera dobra a cada falha: 1, 2, 4, 8, 16, 30, 30 s.
- Lote esperando **não segura outras chaves**; lote que tem uma chave em espera fica atrás dele (a ordem por chave nunca muda). Item de backup espera tudo o que veio antes.
- Prazo vencido: o lote vai para `pending/`, o dono recebe `SaveResult(Ok: false)` com a mensagem `GaveUpMessage` (só ele), e a leitura daquela chave devolve o que ficou guardado. Quando uma versão mais nova grava, o item velho sai do arquivo pendente (para o próximo boot não voltar atrás).
- Erro permanente: `SaveResult(Ok: false)` e o lote vai para `pending/failed/` (análise; nunca importado).
- `ImportPending()`: grava os pendentes em ordem de versão e apaga cada arquivo; com o banco ainda fora, devolve false e os arquivos ficam.
- `PendingStore.cs`: `IPendingStore`, `InMemoryPendingStore` e `PendingFileStore` (um JSON por lote, grava num `.tmp` e renomeia).
- **Recomendação aplicada (Alex confirma):** prazo de 5 min antes de ir para `pending/`. O ADR-0011 falava em repetir até o desligamento; a story pede prazo, então o prazo ficou configurável.
- Falta (outras stories): o `GameServer` chamar `ImportPending()` no boot e mostrar o aviso ao jogador (story 007); `DrainAndStop` mandar as sobras para `pending/` (story 008).

---

## Dependencies

- Depends on: production/epics/persistencia/story-002-gravador-versoes-coalescencia.md
- Unlocks: production/epics/persistencia/story-007-gameserver-usa-o-gravador.md
