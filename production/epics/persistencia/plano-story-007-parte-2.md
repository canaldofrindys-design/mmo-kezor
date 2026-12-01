# Plano: Persistência 007 parte 2 (GameServer lê e grava pelo `PersistenceWriter`)

> **Story**: `story-007-gameserver-usa-o-gravador.md` (AC-1) · **Escrito por**: Claude, 2026-12-01 (bloco autônomo)
> **Estado**: passo 1 feito (2026-12-01, `Core/Server/Persistence/SnapshotFactory.cs` + `SnapshotFactoryTests`, ainda sem uso no
> `GameServer`). A parte 1 (AC-2 nome único entre canais, AC-3 autosave espalhado) está feita. O herói e a conta já são gravados numa
> transação sem o gravador (Persistência 009), e o autosave na thread do jogo já cumpre o guardrail de 1 ms com 100 bots
> (`production/qa/evidence/soak-baseline.md`): o passo 2 deixou de ser urgente pelo tick e pode esperar a revisão do Alex.

## Por que não foi feito às cegas

Hoje o `GameServer` chama o repositório direto, na thread do jogo, em cerca de 35 pontos (contagem por `grep` de
`_repo.`, `_accounts.`, `_guildRepo.` e `_rankRepo.` em `GameServer*.cs`). Trocar todos por pedidos assíncronos muda a
ordem de quando o herói, a conta e o baú passam a existir na memória. Um erro aí perde item, dinheiro ou o herói inteiro,
e os testes atuais (repositório em memória que devolve **o mesmo objeto**) não pegam herói carregado de save velho.
Precisa de uma rodada com o Alex olhando o jogo de verdade.

## Onde o repositório é tocado hoje

| Grupo | Pontos | Leitura ou gravação | Como fica |
|---|---|---|---|
| Login (`Register`, `Auth`, `Resume`, `LoginAnswer`) | 6 | lê conta, grava conta nova ou hash novo | `LoadRequest("acct:x")` na sessão que já espera o Realm; o hash novo vai num `SaveBatch` |
| Lista e jogo (`CharList`, `Play`, `Create`, `DeleteChar`) | 6 | lê heróis da conta, grava herói novo, apaga | `LoadRequest` com `List` (índice `CharacterIndex`) para a lista; `Play` pede o JSON do herói; `Create`/`DeleteChar` viram `SaveBatch` com `CharacterItem`/`DeleteItem` |
| Gravação (`SaveCharacter`, `SaveAll`, autosave) | 5 | grava herói + conta | `SaveBatch(Owner = conta, [CharacterItem, AccountItem])` com versão crescente por chave; o autosave já sai em fatias (parte 1) |
| Admin e GM (`Admin*`, `ApplyPasswordHash`, `FindAccount`) | 9 | lê conta/herói offline, grava | conta offline: `LoadRequest` + `SaveBatch`, sob a trava do Realm (`GmLockSession`, já existe) |
| Guilda e ranking | 5 | lê tudo no boot, grava | boot: continua síncrono antes das threads; gravação: `GuildItem`/`RankingItem`. O ranking compartilhado entre canais é o ADR-0016, fora desta story |

## Ordem proposta (cada passo com os testes verdes antes do próximo)

1. ✅ **Snapshot e versão** (feito: `SnapshotFactory`; versão começa nos ticks do relógio UTC, então um servidor reiniciado começa acima do que gravou, e nunca volta mesmo com o relógio voltando): `Character`/`Account` → `CharacterSnapshot`/`AccountSnapshot` (JSON via `SaveData`, que já existe) com um contador
   de versão por chave no World. Teste: snapshot tirado e depois o herói muda, o JSON gravado é o de antes.
2. **Gravação primeiro** (é onde está o ganho de tick): `SaveCharacter`/`SaveAll` mandam `SaveBatch`; leitura continua síncrona pelo
   repositório **através do gravador** (`IRepositorySet` com lock), para não ler um save mais velho do que o que está na fila. Guardrail do
   ADR-0011: autosave não muda o tick em mais de 1 ms na média com 100 bots (medir com `Kezor.Bots` antes e depois).
3. **Leitura no login**: `LoadRequest` da conta e da lista na mesma espera do Realm (a sessão já guarda as linhas em ordem). O resultado
   chega por uma fila do World (`IPersistenceReplySink` → `ConcurrentQueue`), lida no começo do tick como as respostas do Realm.
4. **`Play`**: pede o herói; se o próprio World tem um `SaveBatch` dele na fila, usa o snapshot da fila (mais novo que o banco).
5. **Admin/GM offline** e **guilda**.
6. **Host**: o `RealmHost` sobe e para o gravador (`Start`, `DrainAndStop` depois de os canais salvarem; `ServerBootstrap` também no
   `beforeAssemblyReload`). Isso já encosta na story 008 (desligamento).
7. **AC-1**: teste com contador de chamadas por thread — o repositório só é tocado pela thread do gravador.

## Riscos e o que conferir com o Alex

- **Baú da conta** (Baú 002/003): o ADR diz que o `VaultCommit` leva snapshots e entra no `SaveBatch`. Fazer o baú junto do passo 2, não
  depois, para não ter duas formas de gravar a conta.
- **JSON e SQLite**: os dois `IRepositorySet` existem (Persistência 004/005); rodar o soak nos dois.
- **Saves antigos**: a importação (Persistência 006) continua no boot, antes do gravador.
- **Falha de gravação hoje perde o estado** (achado em 2026-12-01): sem o gravador, `GameServer.SaveTogether` só escreve
  no log se o banco falhar (`falha ao salvar ...`); no desligamento isso perde o que mudou desde o último save. **Não** dá para
  remendar mandando o lote para `pending/` sem o gravador: o caminho direto não grava a versão no banco, então na importação do
  boot um lote velho do `pending/` passaria por cima de um save mais novo (item volta ou some). A saída certa é o passo 2:
  com tudo passando pelo `SaveBatch`, a versão está no banco e o `AnOlderParkedSnapshotIsDiscarded` já cobre o caso.
- **Teste de jogo**: criar herói, jogar, guardar item no baú, trocar de canal, sair, entrar de novo; derrubar o servidor com o processo
  morto (kill -9) no meio de um autosave e conferir que nada some (story 009).

## Estimativa

L como na story (1,5 a 2 dias de trabalho), mais uma sessão de teste com o Alex.
