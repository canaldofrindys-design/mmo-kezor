# TD-ADR Review: ADR-0011 Persistência SQLite/MySQL

**Date**: 2026-11-29 · **Reviewer**: technical-director (gate TD-ADR) · **Código**: snapshot `MuProtoUnity` (commit `3281ff2`)

## Verdict: CONCERNS

A direção está certa: SQLite/MySQL, gravador em thread própria, lote = transação e snapshot serializado na thread dona. As alternativas foram rejeitadas de forma justa e o escopo serve para um MVP indie. Mas a ordem entre lotes de donos diferentes e o caso "banco fora + relogin" ainda deixam duplicar ou perder item. Corrigir 1 e 2 antes de `Accepted`.

## Findings

**1. Blocking — Decision 5 / Implementation Guidelines.** Um snapshot velho pode sobrescrever um novo. O `Realm` grava `{conta, herói@t}` (VaultCommit) depois que o `World` já gravou `herói@t+1` (autosave ou troca): o item volta → dup. A coalescência "no lugar do pendente" causa o mesmo antes de um lote de troca, e o `HeroTicket` (cerco) também.
*Fix:* "Todo `SnapshotItem` **must** levar `long Version` crescente por chave, dado pelo dono (viaja no `HeroTicket`). O gravador **must** pular, dentro da transação, item com versão ≤ a última gravada da chave. A coalescência **must** pôr o lote novo no fim da fila, nunca na posição do antigo."

**2. Blocking — Guidelines (falha de Commit) / Risks (banco fora).** "O dono marca sujo" falha se o herói já deslogou. E um `LoadRequest` com lote da mesma chave pendente lê a linha velha (rollback ou dup no relogin).
*Fix:* "O gravador **must** guardar o lote que falhou e tentar de novo ele mesmo (espera crescente). Um `LoadRequest` de chave com lote pendente **must** ser respondido com o snapshot pendente. Na partida, `data/pending/*.json` **must** ser importado em ordem de versão antes de abrir as portas."

**3. Should-fix — Guidelines (lote único).** A lista está incompleta: imposto do castelo (`BUY`/`FORGE` → cofre da guilda, `castle-siege.md` §3.7) e criar e apagar personagem (conta + personagem + guilda, `DeleteChar`). E o diagrama mostra `{guilda+cofre}` sem o herói.
*Fix:* incluir esses casos e dizer que o `Realm` monta o lote com o `CharacterSnapshot` que vem no pedido, como `VaultCommitRequest`. Corrigir o diagrama para `{guilda, herói}`.

**4. Should-fix — Decision 2 / GDD Requirements.** O cofre é da guilda e é salvo com ela (`guilds-and-war.md` §3.7), não em `realm_state` como "cofre da Fortaleza". Faltam os níveis de melhoria das estruturas (`castle-siege.md`, Dependências).
*Fix:* "`realm_state`: dona, imposto, níveis das estruturas, inscrições. Cofre: no `GuildSnapshot` (TR-guilds-003, TR-siege-005)."

**5. Should-fix — Key Interfaces vs architecture.md.** O `architecture.md` (API Boundaries) ainda tem `IUnitOfWork.Save(Account a)` com objeto vivo, `SaveBatch(string Key, …)` e `DrainAndStop()` sem timeout. O `VaultSnapshot` (ADR-0010) não tem `Save`. O `GuildSnapshot` é um `RealmReply(0)` usado como item de gravação. Os subtipos de `SnapshotItem` e o `LoadRequest` não estão definidos. `int SessionId`/`Channel` estão consistentes.
*Fix:* definir `CharacterItem`, `AccountItem`, `GuildItem`, `RealmStateItem`, `DeleteItem`, `LoadRequest(Key, ReplyChannel, ReplySession)`. Dizer que o baú vai dentro do `AccountSnapshot` (o `Realm` junta) e alinhar o `architecture.md` na mesma revisão.

**6. Should-fix — Key Interfaces / Migration Plan 2.** A tabela `accounts` tem as colunas `password_hash` e `banned_until`, mas `Save(AccountSnapshot)` não tem índice. O `SqlRepository.Load` dá o `Character.Id` (`_nextId++`). O `UPSERT` na criação sobrescreve um personagem de mesmo nome se a checagem `_repo.Load(name)` ficar assíncrona.
*Fix:* acrescentar `AccountIndex(hash, bannedUntil)`. "O `World` dá o Id ao carregar." "Criar personagem **must** usar `INSERT` sem upsert e o nome **must** ser reservado no `Realm`. Conflito = `SaveResult(Ok:false)`."

**7. Should-fix — Validation Criteria.** "Nenhum item em dois lugares" não dá para medir sem serial de item.
*Fix:* "a soma de itens (por tipo/nível) e de ouro de todos os donos é a mesma antes e depois". Acrescentar testes EditMode: (a) lote do `Realm` com versão velha não sobrescreve; (b) banco fora → logout → login devolve o snapshot pendente.

**8. Nit — Migration Plan 2.** `journal_mode=WAL` e `busy_timeout=5000` já existem (`SqlRepository.cs:81`, com `synchronous=NORMAL`).
*Fix:* "manter os PRAGMAs atuais". Dizer em Negative que `NORMAL` pode perder os últimos commits numa queda de energia (sem dup, porque o lote continua atômico).

**9. Nit — Negative / escopo.** O "commit" de vários arquivos do JSON não é atômico.
*Fix:* "nenhum teste de atomicidade roda sobre o JSON; os testes usam o repositório em memória". O resto (`schema_version`, aviso de fila, `pending/`) é proporcional: não cortar.
