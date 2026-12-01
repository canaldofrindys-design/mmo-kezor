# ADR-0011: Persistência: SQLite e MySQL com transação, gravada fora da thread do jogo

## Status
Accepted

Aceito por Alex Lima em 2026-11-30 (`/architecture-decision accept`).

## Date
2026-11-29

## Last Verified
2026-11-30

## Decision Makers
Alex Lima (DEC-2 em `docs/architecture/architecture.md`, 2026-11-29); Claude (redação)

## Summary
O ADR-0005 diz "JSON hoje, SQL Server planejado", mas o código já grava em SQLite (padrão) ou MySQL pelo `SqlRepository`, chamado
direto na thread do jogo e sem transação entre personagem e conta. Decidido: manter SQLite e MySQL, tirar o plano de SQL Server,
gravar e carregar por um `PersistenceWriter` com thread própria, que recebe snapshots já serializados e versionados e grava cada lote
numa transação. Um snapshot mais velho nunca sobrescreve um mais novo.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.6 (6000.6.7f1) no cliente; servidor dedicado em .NET 8 (`Build/Headless/Kezor.Server.csproj`) |
| **Domain** | Core (persistência; nenhuma API da Unity) |
| **Layer** | Foundation |
| **Knowledge Risk** | LOW — `Microsoft.Data.Sqlite` 8.0.11 e `MySqlConnector` 2.4.0 só no host .NET; o Core continua netstandard2.1 sem Unity |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md` (6.5: `System.Text.Json` e afins passam a vir da Unity — não usados aqui; o projeto usa `MiniJson`), `breaking-changes.md` §6.3 → 6.6, `deprecated-apis.md` §6.3 → 6.6 |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | (1) O `ServerBootstrap` do editor usa só os repositórios JSON e em memória (o `SqlRepository` não entra no Unity). (2) `VACUUM INTO` pela fila do gravador gera cópia consistente com o servidor ligado. (3) `File.Replace` do repositório JSON no Mono do editor 6.6 no Windows, com antivírus ativo. (4) Os records deste ADR compilam com o polyfill `IsExternalInit` do ADR-0010 (LangVersion 9). |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0010 (Realm e canais: quem gera os snapshots e o `SaveBatch`; polyfill `IsExternalInit`), ADR-0001 (Core sem Unity) |
| **Enables** | ADR-0012 (contas: carregar e gravar conta fora da thread do jogo), ADR de guildas compartilhadas (cofre gravado com a guilda), ADR do cerco (dona, imposto, melhorias) |
| **Blocks** | Stories de baú, troca, loja pessoal, criar e apagar personagem, imposto e cofre da guilda; abrir o 2º canal |
| **Ordering Note** | Supersedes ADR-0005 por inteiro. Quando este for aceito, o ADR-0005 recebe `Superseded by ADR-0011`. Revisa em parte o ADR-0010: os snapshots ganham `Version` e entra o pedido `TaxCreditRequest` (ver Key Interfaces). |

## Context

### Problem Statement
O que o código faz hoje (commit `3281ff2`):
- `Build/Headless/Program.cs` aceita `--db sqlite:<arquivo>` (padrão `<data>/kezor.db`), `--db mysql:<conexão>` ou `--db json`. Na
  primeira vez com banco (nenhuma conta), importa os JSON antigos (`ImportJson`), uma linha por vez e sem transação. O primeiro backup
  com `VACUUM INTO` sai uns 60 s depois de ligar, depois a cada 6 h, e guarda 14 cópias.
- `SqlRepository` tem as tabelas `accounts`, `characters`, `guilds`, `ranking`, cada uma com a chave, colunas de busca (a conta tem
  `password_hash` e `banned_until`) e o objeto inteiro em JSON na coluna `data`. Cada `Save` abre a conexão (SQLite com
  `Cache=Shared` e pool) e faz um `UPSERT` sozinho. O SQLite já abre com `journal_mode=WAL; synchronous=NORMAL; busy_timeout=5000`.
- O `SqlRepository.Load` atribui o Id de runtime do personagem (`_nextId++`), coisa do jogo dentro do repositório.
- A thread do jogo lê e grava o banco direto em `Create`, `Register`, `Auth`, `CharList` (um `Load` por personagem), `Play`, `Login`,
  `DeleteChar` e `SaveCharacter` (`GameServer.cs`, linhas 318–472).
- `SaveCharacter` grava o personagem e depois a conta (que tem o baú), em duas chamadas. Se a primeira passa e a segunda falha (ou o
  processo morre no meio), o item que saiu da mochila para o baú some, ou aparece nos dois.
- O autosave a cada 60 s (`AutosaveSeconds`) grava todos os online em sequência dentro do tick: com 100 jogadores e MySQL remoto, o
  tick passa muito dos 33 ms.
- O ADR-0005 ainda fala em migrar para SQL Server, o que não existe no código.

### Constraints
- A thread do jogo não pode esperar I/O (ADR-0010, Princípio 3 da arquitetura).
- O formato gravado continua o JSON do `MiniJson` (`SaveData`, `GuildSave`), para não migrar dados.
- O `Kezor.Core` não referencia `Microsoft.Data.Sqlite` nem `MySqlConnector`: o `SqlRepository` fica em `Build/Headless/Data`.
- O servidor dentro do editor continua com JSON ou memória, e o Play Mode roda sem domain reload.
- Um desenvolvedor: nada de serviço novo (sem fila externa, sem ORM).

### Requirements
- Baú e mochila gravados juntos ou nenhum dos dois (TR-inventory-006).
- Troca, compra na loja pessoal, imposto e cofre da guilda gravam os dois lados juntos (TR-economy-001, TR-economy-002, TR-guilds-003).
- Salvar ao sair, a cada `AutosaveSeconds`, no desligamento e antes do backup (TR-platform-002).
- Persistir tudo o que os GDDs pedem: classe e atributos, skills e atalhos, nível, renascimento e Ascensão, todos os campos do item,
  posição com `LayoutVersion`, PK, guildas com cofre e travas semanais, ranking, dona, imposto, melhorias e inscrições do cerco
  (TR-classes-003, TR-combat-004, TR-progression-003, TR-items-005, TR-maps-006, TR-party-003, TR-guilds-004, TR-economy-004, TR-siege-005).
- Não gravar monstros, chão nem eventos (TR-monsters-006).

## Decision

1. **Bancos aceitos: SQLite e MySQL** (e MariaDB pelo mesmo driver). SQLite é o padrão local e para servidor pequeno; MySQL é o do VPS.
   O JSON em arquivo continua para o editor; os testes usam o repositório em memória. O plano de SQL Server sai.
2. **Esquema: o de hoje**, uma linha por conta, personagem e guilda (o cofre vai no JSON da guilda), e uma linha de ranking, com o objeto
   em JSON na coluna `data` e colunas de busca. Uma tabela nova `realm_state` (chave/JSON) guarda o estado do cerco (guilda dona,
   imposto, níveis de melhoria das estruturas, inscrições) e as travas semanais. Mudança de esquema só por `CREATE TABLE IF NOT EXISTS`/
   `ALTER TABLE` idempotente no `CreateSchema`, com a versão numa linha `schema_version`; banco sem essa linha é versão 1.
3. **Unidade de trabalho = transação.** `IUnitOfWork` junta as gravações de um lote; SQLite e MySQL usam a transação do banco; o
   repositório JSON grava cada arquivo em `.tmp` e só troca todos no `Commit`; o de memória aplica tudo no `Commit`.
4. **`PersistenceWriter` com thread própria** é o único que chama repositório, para gravar **e** para ler. Os `World` e o `Realm` mandam
   `SaveBatch` (snapshots já serializados na thread dona) e `LoadRequest` pela mesma fila; a resposta volta por mensagem.
5. **Versão por chave.** Cada snapshot leva um `Version` que só sobe, dado pelo dono na hora de serializar (um contador no herói, na
   conta, na guilda). O `HeroTicket` leva o herói com a versão, e o `World` que recebe continua a contagem. O gravador guarda a última
   versão gravada de cada chave e **pula** o item com versão igual ou menor. Assim o `{conta, herói@v}` que o `Realm` manda depois de um
   `VaultCommitRequest` não desfaz o `herói@v+1` que o `World` já gravou numa troca.
6. **Coalescência:** se chega um lote com **exatamente as mesmas chaves** de um pendente (ex.: autosave do mesmo herói), o pendente sai
   da fila e o novo entra no fim. Lote com chaves diferentes nunca se junta a outro.
7. **Falha e repetição ficam no gravador.** Erro passageiro (conexão caiu, `SQLITE_BUSY`, MySQL 1205/1213) → o gravador repete o lote
   da frente da fila com espera crescente (1, 2, 4 … até 30 s) e o jogo segue. Erro permanente (ex.: nome já existe num `INSERT`) →
   `SaveResult(Ok: false)` para o dono, sem repetir. O dono nunca reenvia por conta própria.
8. **Ler o que ainda está na fila.** Um `LoadRequest` de uma chave com lote pendente é respondido com o snapshot pendente, não com a
   linha do banco. Assim, banco fora do ar → sair → entrar de novo devolve o herói certo.
9. **Desligamento:** parar de aceitar comandos → cada `World` e o `Realm` geram `SaveBatch` de todos → item de backup → `DrainAndStop`
   com prazo → o que sobrou na fila, e o que chegar depois de parar, vai para `data/pending/*.json` → fechar. No início, antes de abrir
   as portas, o servidor importa `data/pending/*.json` em ordem de versão por chave e apaga cada arquivo importado.
10. **Formato do JSON com versão (revisão de 2026-11-30, TR-progression-005).** O JSON de personagem, conta, guilda e ranking já leva
    `"v"` (`FileRepository.cs:104, :201`, `Guilds.cs:47`, `Ranking.cs:112`). Mudança que altera o que um campo salvo quer dizer **must**
    subir o `"v"` daquele tipo, e o carregador **must** ter um passo de migração por versão, aplicado na leitura, na thread dona; o JSON
    só é regravado no próximo save. Regra de jogo nova que não muda o significado do campo (curva de experiência nova; Ascensão guardada
    mas sem ganho até R = 50) é regra do Core na hora de usar o dado, não migração. O servidor **must** recusar iniciar com um `"v"`
    maior do que conhece (como o `schema_version`).
11. **Log da economia (revisão de 2026-11-30, TR-economy-005).** Troca e venda em loja pessoal vão no mesmo `SaveBatch` dos dois heróis
    com um `EconomyLogItem` (hora UTC, tipo `trade`/`shop`, os dois nomes, itens em JSON, ouro e runas de cada lado), gravado numa
    tabela só de inserção `economy_log`, na mesma transação. Se o lote falhar, o log falha junto. O relatório de ouro em circulação é
    uma linha por dia no log do servidor, às 00:00 de Brasília (agenda do ADR-0013): soma do ouro de heróis, baús e cofres, lida pelo
    `PersistenceWriter` como consulta de leitura, sem travar o jogo.

### Architecture Diagram

```
World (thread) ──SaveBatch{hero A@v}─────────────┐
World (thread) ──SaveBatch{hero B, hero C}────────┤   (troca: os dois lados num lote)
Realm (thread) ──SaveBatch{conta+baú, hero}───────┤   (baú: VaultCommitRequest)
Realm (thread) ──SaveBatch{guilda, hero}──────────┼──▶ fila ──▶ PersistenceWriter (thread, 1 conexão)
Realm (thread) ──SaveBatch{guilda, realm:cerco}───┤   (melhoria paga pelo cofre)      │ versão ≤ gravada? pula o item
World/Realm ───LoadRequest{chave}─────────────────┘                                   │ BEGIN; UPSERT/INSERT …; COMMIT
                                                                                       │ erro passageiro: repete com espera
World/Realm ◀──SaveResult / LoadResult (fila) ◀────────────────────────────────────────│ erro permanente: SaveResult(Ok:false)
                                                                                       ▼
                                                                 SQLite (arquivo) / MySQL (VPS) / JSON (editor)
```

### Key Interfaces

```csharp
#nullable enable
namespace Kezor.Core.Server.Persistence
{
    public interface IUnitOfWork : IDisposable          // sem Commit, Dispose desfaz (e apaga os .tmp no JSON)
    {
        void Upsert(AccountItem a);
        void Upsert(CharacterItem c);
        void Insert(CharacterItem c);                    // criar personagem: falha se o nome existe (sem UPSERT)
        void Insert(AccountItem a);                      // criar conta: idem
        void Upsert(GuildItem g);
        void Upsert(RankingItem r);
        void Upsert(RealmStateItem s);
        void Delete(DeleteItem d);
        void Commit();
    }
    public interface IUnitOfWorkFactory { IUnitOfWork Begin(); }

    public interface IRepositorySet : IUnitOfWorkFactory  // um por banco: SqlRepository (host), JsonFileRepository, InMemory
    {                                                      // só JSON e colunas: o objeto e o Id de runtime são do World
        string? LoadCharacter(string name);
        IReadOnlyList<CharacterIndex> LoadCharacterList(string account);   // colunas de busca, sem abrir o JSON
        string? LoadAccount(string name);
        IReadOnlyList<string> LoadAllGuilds();
        string? LoadRanking();
        string? LoadRealmState(string key);
        void Backup(string targetFile);                    // SQLite: VACUUM INTO; JSON: cópia da pasta; MySQL: não faz nada
    }

    // Itens de um lote. Key: "char:nome", "acct:nome", "guild:nome", "ranking", "realm:chave" (nome em minúsculas).
    public abstract record SnapshotItem(string Key, long Version);
    public sealed record CharacterItem(CharacterSnapshot Snap, CharacterIndex Index) : SnapshotItem("char:" + Snap.Name.ToLowerInvariant(), Snap.Version);
    public sealed record AccountItem(AccountSnapshot Snap, AccountIndex Index) : SnapshotItem("acct:" + Snap.Name.ToLowerInvariant(), Snap.Version);
    public sealed record GuildItem(GuildSnapshot Snap) : SnapshotItem("guild:" + Snap.Name.ToLowerInvariant(), Snap.Version);
    public sealed record RankingItem(string Json, long Version) : SnapshotItem("ranking", Version);
    public sealed record RealmStateItem(string StateKey, string Json, long Version) : SnapshotItem("realm:" + StateKey, Version);
    public sealed record DeleteItem(string DeleteKey, long Version) : SnapshotItem(DeleteKey, Version);
    public sealed record BackupItem(string TargetFile) : SnapshotItem("backup", 0);

    public sealed record CharacterIndex(string Name, string Account, int Class, int Level, int Resets, string Appearance);  // Appearance: Appearance.Encode(c), para a tela de seleção
    public sealed record AccountIndex(string PasswordHash, DateTimeOffset Created, DateTimeOffset? BannedUntil);

    public sealed record SaveBatch(string Owner, SnapshotItem[] Items, int ReplyChannel, int ReplySession);  // Items: cópia do produtor
    public sealed record SaveResult(string Owner, int ReplySession, bool Ok, string? Error);
    public sealed record LoadRequest(string Key, int ReplyChannel, int ReplySession);    // "charlist:conta" para a lista
    public sealed record LoadResult(string Key, int ReplySession, bool Ok, string? Json, IReadOnlyList<CharacterIndex>? List);

    public interface IPersistenceWriter
    {
        void Enqueue(SaveBatch batch);                    // thread-safe; depois de parar, vai para data/pending/
        void RequestLoad(LoadRequest request);           // thread-safe; resposta por mensagem ao canal ReplyChannel (0 = Realm)
        bool DrainAndStop(TimeSpan timeout);             // idempotente; false = sobrou lote, gravado em data/pending/
        int Pending { get; }
    }
}
```

Mudanças nos records do ADR-0010 (revisão em parte, aplicada no mesmo commit):
- `CharacterSnapshot(string Name, string Json, long Version)`, `AccountSnapshot(string Name, string Json, long Version)`,
  `GuildSnapshot(string Name, string Json, long Version)`. A cópia que o `Realm` empurra aos `World` é o `GuildView` (ADR-0016), sem o cofre; o `GuildSnapshot` fica só para gravar.
- O baú viaja dentro do `AccountSnapshot`: o `Realm` aplica o `VaultSnapshot` do `VaultCommitRequest` na conta e serializa a conta.
- Novo pedido `TaxCreditRequest(int Channel, int SessionId, string Guild, long Gold, CharacterSnapshot Hero) : RealmRequest`: o `World`
  já tirou o ouro do herói; o `Realm` credita o cofre e manda `{guilda, herói}` num lote.

### Implementation Guidelines
- Só a thread do `PersistenceWriter` **must** chamar repositório, para gravar e para ler. Thread de `World` ou do `Realm` **must never**
  abrir conexão de banco nem chamar `File.*` de save.
- Toda operação que move item ou ouro entre dois donos **must** ir num único `SaveBatch`: mochila ↔ baú `{conta, herói}`; troca
  `{herói, herói}`; loja pessoal `{herói, herói}`; imposto do castelo e depósito no cofre `{guilda, herói}`; saque do cofre
  `{guilda, herói}`; melhoria do castelo `{guilda, realm:cerco}`; criar personagem `{conta, herói (Insert)}`; apagar personagem
  `{conta, Delete herói, guilda, ranking}`; fundar guilda `{guilda (Upsert), herói}`; aliança `{guilda, guilda…}`; fim de guerra
  `{A, B}`; dissolver a dona `{Delete guilda, aliadas, realm:cerco}` (ADR-0016). A guilda fundada de novo com o mesmo nome continua a
  versão de `guild:<nome>` depois do `Delete` (o `Realm` guarda a última; ADR-0016 Decisão 16). Quando o lote tem herói e algo do `Realm`, quem monta o lote é o `Realm`, com o `CharacterSnapshot`
  que veio no pedido.
- O snapshot **must** ser serializado na thread dona do objeto, no mesmo tick da mudança, com `Version` = contador do dono + 1. O
  gravador **must never** receber objeto vivo; `Items` **must** ser um array novo, que o produtor não toca depois.
- O gravador **must** pular item com `Version` ≤ última gravada daquela chave, e **must** guardar essa última versão em memória enquanto
  o processo vive. Ele **must** responder `LoadRequest` com o snapshot pendente quando houver.
- Criar conta e personagem **must** ir pelo `Realm`, que reserva o nome em memória; o lote usa `Insert` (falha se o nome já existe no
  banco), e a falha volta como `ERR nome em uso` e libera a reserva. `REGISTER`, `AUTH`, `CHARLIST`, `PLAY`, `LOGIN` e `DELCHAR` **must**
  usar `LoadRequest`/`SaveBatch`, nunca `_repo` direto.
- A lista de personagens **must** sair só das colunas (`LoadCharacterList`), sem abrir o JSON; guilda e cargo de cada um vêm da cópia
  de guildas do `Realm`. Personagem com `appearance` vazia (antes do primeiro save na versão 2) aparece com o equipamento padrão da classe.
- O Id de runtime do personagem **must** ser dado pelo `World` que admite o herói (`SaveData.CharacterFromJson(json, world.NextId())`);
  o repositório **must never** ter contador de Id.
- Falha: o gravador **must** repetir sozinho o erro passageiro; o dono **must never** reenviar nem marcar "sujo" para repetir. O jogo
  **must never** desfazer o estado na memória por causa de falha de gravação. Erro permanente vai para o log com chave e erro, e o lote
  vai para `data/pending/` para análise.
- O autosave **must** espalhar os heróis pelos ticks (no máximo `ceil(online / (AutosaveSeconds × 30))` heróis por tick).
- O backup **must** ser um `BackupItem` na fila, rodado fora de transação (`VACUUM INTO` não aceita transação aberta) e para um arquivo
  que ainda não existe (nome com data e hora). No MySQL, o backup é por `mysqldump` fora do jogo (documentar no `Build/Deploy`).
- SQLite **must** abrir com cache privado (tirar o `Cache=Shared`, que devolve `SQLITE_LOCKED` sem esperar o `busy_timeout`) e
  `Default Timeout=5`, e manter os PRAGMAs de hoje (`journal_mode=WAL; synchronous=NORMAL; busy_timeout=5000`). O gravador **must** manter
  **uma** conexão aberta para tudo.
- Todo comando dentro de transação **must** receber a transação (`cmd.Transaction = tx`): os dois drivers lançam erro se faltar. Os
  helpers `Exec`/`Query` do `SqlRepository` passam a receber a transação como parâmetro.
- No MySQL, deadlock (1213), espera de trava (1205) e conexão perdida **must** repetir o lote inteiro; os `UPSERT` podem ser repetidos.
- Mudança de esquema **must** ser idempotente e subir `schema_version`; o servidor **must** recusar iniciar com `schema_version` maior que
  o que ele conhece.
- A importação de JSON (`ImportJson`) **must** rodar numa só transação, antes de o gravador começar.
- O `SqlRepository` continua em `Build/Headless/Data`; o Core **must never** referenciar os pacotes de banco.
- Senha de MySQL **must** vir de variável de ambiente (`KEZOR_DB`) ou arquivo fora do repositório; `Describe()` continua sem a senha.

**Editor (Play Mode sem domain reload), mesmas regras do ADR-0010:**
- O `PersistenceWriter` **must** pertencer ao `RealmHost`, **must never** ser `static`, roda com `IsBackground = true` e **must never**
  usar `Thread.Abort`.
- Um só `Stop()` idempotente faz o save final e o `DrainAndStop`, chamado de `OnDisable`, `OnApplicationQuit` e
  `AssemblyReloadEvents.beforeAssemblyReload`. O `ServerBootstrap` deixa de chamar `SaveAll` em `OnApplicationQuit` **e** em `OnDestroy`.
- Resposta para um `World` que já parou **must** ser descartada.
- No repositório JSON, `File.Replace` **must** tentar 3 vezes com 100 ms de espera (antivírus prende o arquivo).

**Prazos do desligamento** (`Program.cs` espera 15 s no SIGTERM e 4,5 s quando a janela do Windows fecha): `DrainAndStop` recebe 10 s
no SIGTERM e no Ctrl+C, e 3 s no fechamento da janela; o que sobrar vai para `data/pending/`.

## Alternatives Considered

### Alternative 1: Migrar para SQL Server (o plano do ADR-0005)
- **Description**: novo provedor com `Microsoft.Data.SqlClient`, esquema próprio, ferramenta de migração dos dados do SQLite/MySQL.
- **Pros**: ferramentas de administração do SQL Server; transações e backup maduros.
- **Cons**: um banco a mais para operar no VPS Linux, licença ou edição Express com limite, migração de dados que já funcionam; não muda
  nada para o jogador.
- **Rejection Reason**: Alex Lima escolheu manter SQLite e MySQL (DEC-2). Tecnicamente, os dois já cobrem a transação de que precisamos, e
  a migração consumiria a Technical Setup sem resolver o problema real (duas gravações separadas na thread do jogo).

### Alternative 2: Manter as gravações síncronas na thread do jogo, só acrescentando a transação
- **Description**: `SaveCharacter` abre uma transação e grava personagem e conta juntos, ainda dentro do tick.
- **Pros**: mudança pequena; resolve a perda de item entre as duas gravações; sem versão nem fila.
- **Cons**: o tick continua esperando o banco; com MySQL remoto, cada save custa uma ida e volta de rede; o autosave de 100 heróis passa dos
  33 ms; com um processo e vários canais (ADR-0010), o `Realm` e os `World` disputariam a conexão.
- **Rejection Reason**: contradiz o ADR-0010 e o Princípio 3 (rede e banco entram e saem por filas).

### Alternative 3: Tabelas normalizadas (itens, skills, baú em tabelas próprias)
- **Description**: uma linha por item, com chave estrangeira para personagem ou baú.
- **Pros**: consultas por item (ex.: quantos +15 existem); integridade no banco.
- **Cons**: reescrever `SaveData` e a importação; centenas de linhas por save; nada nos GDDs pede consulta por item hoje.
- **Rejection Reason**: custo alto sem requisito. Fica como evolução se o painel de GM precisar.

## Consequences

### Positive
- Acaba a perda ou duplicação de item entre a gravação do personagem e a da conta, e entre dois donos.
- Um snapshot atrasado (baú, troca de canal) não desfaz uma gravação mais nova.
- O tick não espera mais o banco, nem para ler; o autosave não gera pico.
- O ADR passa a descrever o que o código faz, e o plano de SQL Server sai do caminho.
- Os mesmos dados (JSON) servem para SQLite, MySQL e arquivo; a importação de JSON continua valendo.

### Negative
- O estado em memória e o banco ficam defasados por alguns ticks: um desligamento brusco perde o que estava na fila. Aceito: hoje já se
  perde tudo desde o último autosave.
- `synchronous=NORMAL` com WAL pode perder os últimos commits numa queda de energia. Não duplica nada, porque cada lote é atômico.
- Login, lista de personagens e `PLAY` passam a ser assíncronos: respondem um ou dois ticks depois.
- Mais regras para quem escreve código de jogo: versão no snapshot, quem monta cada lote, nada de `_repo` direto.
- O repositório JSON faz "commit" de vários arquivos, que não é atômico de verdade (troca arquivo por arquivo). Aceito porque o JSON
  fica só para o editor; nenhum teste de atomicidade roda nele (os testes usam o repositório em memória).
- Mais um componente com thread para parar direito no editor (mesmas regras do ADR-0010).

## Risks
- **Fila do gravador crescer** (banco lento ou fora do ar). Mitigação: métrica `Pending` no log de status; acima de 1 000 lotes, aviso;
  a coalescência mantém no máximo um lote por conjunto de chaves.
- **Banco fora do ar no meio do jogo.** Mitigação: o gravador repete com espera crescente; o jogo continua; quem sai e entra de novo lê
  o snapshot pendente; no desligamento, o que não gravou vai para `data/pending/*.json` e entra no próximo início.
- **Erro permanente travar a fila.** Mitigação: erro permanente não repete; o lote sai da fila para `data/pending/` com o erro no log.
- **Versão perdida ao reiniciar.** A tabela de últimas versões vive só na memória; ao reiniciar, a fila também começa vazia, e o
  `pending/` entra antes de abrir as portas. Não há lote velho para competir.
- **Duas threads abrindo o SQLite** (ex.: backup manual com o servidor ligado). Mitigação: WAL, cache privado, uma só conexão do gravador.
- **Esquema novo com servidor velho.** Mitigação: `schema_version` e recusa de iniciar.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| inventory-and-vault.md | §3.5: mochila salva com o personagem, baú com a conta | `{conta, herói}` no mesmo `SaveBatch`, numa transação; versão impede o lote do baú de desfazer um save mais novo (TR-inventory-006) |
| social-economy.md | §3.1–3.2: troca e loja pessoal trocam item e ouro dos dois lados | Um lote com os dois heróis (TR-economy-001, TR-economy-002) |
| social-economy.md | §3.4: ranking persistido | `RankingItem` pelo `Realm` (TR-economy-004) |
| guilds-and-war.md | §3.5–3.7: guildas, travas semanais, cofre da guilda | Cofre no JSON da guilda (`GuildItem`); depósito, saque e imposto em `{guilda, herói}`; travas em `realm_state` (`realm:siege:<semana>.LockedGuilds`, ADR-0016) (TR-guilds-003, TR-guilds-004) |
| castle-siege.md | §3.7 e Dependencies: dona, imposto, melhorias das estruturas, inscrições | `realm_state` (`realm:cerco`); imposto por `TaxCreditRequest`; melhoria em `{guilda, realm:cerco}` (TR-siege-005) |
| classes-and-attributes.md, combat-and-skills.md, progression.md, items-and-forge.md | o que cada um marca como "Persistence" | Continua no JSON do personagem (`SaveData`) (TR-classes-003, TR-combat-004, TR-progression-003, TR-items-005) |
| maps-and-events.md | Edge Cases: posição salva com `LayoutVersion = 4` | Continua no JSON do personagem (TR-maps-006) |
| party-and-pk.md | §3.5: grau de PK e infâmia | Continua no JSON do personagem (TR-party-003) |
| monsters-and-drops.md | §3.2: nada de monstro ou chão é salvo | Nenhum `SnapshotItem` para monstro, chão ou evento (TR-monsters-006) |
| systems-index.md (21) | Persistência de personagens | Todo este ADR (TR-platform-002) |

## Performance Implications
- **CPU**: a serialização (`MiniJson.Write`) continua na thread do jogo, espalhada pelo autosave; o I/O sai dela.
- **Memória**: um lote por conjunto de chaves na fila (alguns KB por herói online) e um `long` por chave na tabela de versões.
- **Load Time**: login e `PLAY` 1–2 ticks mais lentos; o servidor sobe igual, mais a importação de `pending/` quando houver.
- **Network**: MySQL remoto deixa de afetar o tick; afeta só a latência da gravação.

## Migration Plan
1. Criar no Core os records e interfaces acima, o `PersistenceWriter` (fila, versões, coalescência, repetição, `pending/`) e o
   `InMemoryRepositorySet`; adaptar o `JsonFileRepository` (`.tmp` + `File.Replace` com 3 tentativas).
2. Adaptar o `SqlRepository` (host): cache privado, `Default Timeout=5`, uma conexão, `BeginTransaction` passado a `Exec`/`Query`,
   `Insert` sem UPSERT, `LoadCharacterList` pelas colunas, `schema_version` (sem linha = 1; a 2 cria `realm_state` e a coluna
   `characters.appearance`, preenchida no próximo save de cada herói), `Backup`, tirar o `_nextId`.
3. `ImportJson` numa transação, antes de o gravador começar; importar `data/pending/*.json` no início.
4. `GameServer`: `Create`, `Register`, `Auth`, `CharList`, `Play`, `Login`, `DeleteChar`, `SaveCharacter` e `SaveAll` passam a usar
   `LoadRequest`/`SaveBatch` (criar e apagar pelo `Realm`); autosave espalhado; Id de runtime dado pelo `World`.
5. Backup como `BackupItem`; desligamento na ordem da Decisão 9 no `Program.cs` (prazos acima) e `Stop()` único no `ServerBootstrap`.
6. Troca, loja pessoal, baú, imposto e cofre com lote único (junto com o ADR-0010, passo do baú e das guildas).
7. Atualizar os records do ADR-0010 (`Version`, `TaxCreditRequest`) e a seção API Boundaries da `architecture.md`.
8. Marcar ADR-0005 como `Superseded by ADR-0011`.

## Validation Criteria
- EditMode, repositório em memória que falha no 2º item do lote: nada do lote fica gravado.
- EditMode: troca entre dois heróis gera um só `SaveBatch` com os dois; baú gera `{conta, herói}`; imposto gera `{guilda, herói}`.
- EditMode: lote `{herói@5}` que chega depois de `{herói@6}` não muda o que está gravado.
- EditMode: banco em memória fora do ar → herói sai → `LoadRequest` do herói devolve o snapshot pendente, não o antigo.
- EditMode: dois `CREATE` com o mesmo nome em canais diferentes → um cria, o outro recebe `ERR nome em uso`.
- Host com SQLite: matar o processo durante 1 000 trocas e baús seguidos; ao ligar, a soma de cada item (por tipo e nível) e de todo o
  ouro em mochilas, baús e cofres é a mesma de antes das trocas (conservação; o código não tem número de série por item).
- Soak com 100 bots: o tick não muda quando o autosave roda (diferença menor que 1 ms na média).
- `BackupItem` com o servidor ligado gera um arquivo que abre e tem todas as contas.
- Editor: entrar e sair do Play Mode 20 vezes sem domain reload não deixa thread do gravador viva nem `.tmp` sobrando.

## Related
- Supersedes: ADR-0005
- Revisa em parte: ADR-0010 (records com `Version`, `TaxCreditRequest`)
- Depende de: ADR-0010, ADR-0001
- Habilita: ADR-0012, ADR de guildas compartilhadas, ADR do cerco
- `docs/architecture/architecture.md` — DEC-2, Data Flow §3, API Boundaries
- Revisões: `production/reviews/adr-0011-unity-specialist.md`, `production/reviews/adr-0011-td-review.md`
- Código: `Build/Headless/Data/SqlRepository.cs`, `Build/Headless/Program.cs`, `Assets/Scripts/Core/Server/FileRepository.cs`, `CharacterRepository.cs`, `GameServer.cs` (linhas 318–472), `Assets/Scripts/Client/ServerBootstrap.cs`
