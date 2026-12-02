# Story 004: Repositório JSON com troca segura de arquivo

> **Epic**: Persistência de personagens e contas
> **Status**: In Review
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M (3–5 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-11-30

## Context

**GDD**: — (técnico; requisitos nos GDDs de plataforma, itens e inventário)
**Requirement**: `TR-platform-002`, `TR-items-005`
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

- [x] O `JsonFileRepository` grava em `.tmp` e troca com `File.Replace` (3 tentativas); o `Dispose` sem `Commit` apaga os `.tmp`.
- [x] Matar o processo no meio de uma gravação deixa ou o arquivo antigo ou o novo, nunca um JSON cortado. Evidência: `production/qa/evidence/matar-no-meio-da-gravacao-2026-12-02.md` (400 mortes, 0 cortados; o controle sem a troca atômica corta 137 de 200).
- [x] Todos os campos do item (nível, Sorte, Skill, opção, Ascendente, durabilidade, quantidade) voltam iguais depois de salvar e carregar.

---

## Implementation Notes

Migration Plan passo 1 (parte 3). É o repositório do servidor do editor.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 005: SQL

---

## Files

- `Assets/Scripts/Core/Server/FileRepository.cs`
- `Assets/Tests/EditMode/JsonRepositoryTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Troca segura
  - Given: repositório JSON numa pasta temporária
  - When: gravar e simular falha antes do `Commit`
  - Then: arquivo antigo intacto e sem `.tmp`
  - Edge cases: arquivo bloqueado nas 3 tentativas devolve erro
- **AC-2**: Sem JSON cortado (manual)
  - Setup: servidor do editor gravando em laço
  - Verify: parar o processo à força 10 vezes
  - Pass condition: todos os arquivos abrem
- **AC-3**: Campos do item
  - Given: item com todos os campos preenchidos
  - When: salvar e carregar
  - Then: todos iguais
  - Edge cases: item empilhado; durabilidade 0

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: `Assets/Tests/EditMode/JsonRepositoryTests.cs`

**Status**: [x] Criado e passando no `dotnet test` (falta o Test Runner do Unity e o teste manual do AC-2)

---

## Dev Notes

Implementado por Claude em 2026-11-30. `dotnet test`: os 7 testes de `JsonRepositoryTests` passam; 339 no total.
- Arquivo novo `Assets/Scripts/Core/Server/Persistence/JsonFileRepository.Persistence.cs`: outra parte (`partial`) do `JsonFileRepository`, agora também `IRepositorySet`. **Nenhuma linha do `FileRepository.cs` mudou**; os `Save`/`Load` antigos continuam para o `GameServer` de hoje (story 007 troca).
- Cada gravação vai para `<arquivo>.<n>.tmp` na hora; o `Commit` troca com `File.Replace` guardando um `.bak`, 3 tentativas por arquivo (`TransientPersistenceException` na 3ª, o gravador repete). Se uma troca falha, as que já foram feitas voltam do `.bak`: o lote é tudo ou nada. `Dispose` sem `Commit` apaga os `.tmp`.
- `Insert` falha com nome em uso; `Delete` também é desfeito se o lote falha. Estado do Realm vai em `realm/<chave>.json`. `LoadCharacterList` lê os campos de busca de cada arquivo (no JSON não há colunas). `Backup` copia os `.json` da pasta.
- O arquivo preso é simulado pelo gancho `BeforeSwap` (no Linux um arquivo aberto não impede a troca, então o teste não depende do sistema).
- **Falta o AC-2 (manual, Alex):** com o servidor do editor gravando, parar o Unity à força 10 vezes e abrir os arquivos. Ainda não dá para fazer porque o servidor do editor só passa a usar este caminho na story 007.

---

## Dependencies

- Depends on: production/epics/persistencia/story-001-contratos-e-memoria.md
- Unlocks: None
