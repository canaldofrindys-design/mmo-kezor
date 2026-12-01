# ADR-0010: Realm e canais: um processo com todos os canais

## Status
Accepted

Aceito por Alex Lima em 2026-11-30 (`/architecture-decision accept`).

## Date
2026-11-29

## Last Verified
2026-11-30

## Decision Makers
Alex Lima (DEC-1 e DEC-3 em `docs/architecture/architecture.md`, 2026-11-29); Claude (redação)

## Summary
Hoje cada canal é um processo `Kezor.Server` com o próprio `GameServer`, e a regra de "uma sessão por conta", o baú da conta,
as guildas e o ranking só valem dentro de cada processo. Decidido: um processo hospeda todos os canais. Cada canal (e a instância
do cerco) é um `World` com a sua thread, e o que é do servidor inteiro fica num `Realm` que roda na própria thread e só conversa
por filas de mensagens.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.6 (6000.6.7f1) no cliente; servidor dedicado em .NET (`Build/Headless`), sem Unity |
| **Domain** | Networking |
| **Layer** | Foundation |
| **Knowledge Risk** | LOW — nada desta decisão usa API da Unity; o código fica no `Kezor.Core` (netstandard2.1) e no host .NET |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md`, `docs/engine-reference/unity/modules/networking.md`, `breaking-changes.md` §6.3 → 6.6, `deprecated-apis.md` §6.3 → 6.6 |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | (1) O servidor dentro do editor (`ServerBootstrap`) com Play Mode sem recarregar domínio (`m_EnterPlayModeOptions: 0`) não pode deixar threads de `World`/`Realm` vivas entre sessões de Play: parar e dar `Join` em `OnDisable`/`OnApplicationQuit`. (2) `System.Threading` e `ConcurrentQueue` no Mono do editor 6.6 e no .NET do servidor dedicado se comportam igual (sem `Thread.Abort`). |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 (Core sem UnityEngine), ADR-0002 (servidor autoritativo), ADR-0003 (simulação sem locks), ADR-0004 (protocolo). Todos Reverse-Documented, precisam ser aceitos antes da implementação. |
| **Enables** | ADR-0011 (persistência: o `PersistenceWriter` recebe snapshots dos `World` e do `Realm`), ADR-0012 (login resolvido pelo `Realm`), ADR do cerco (instância como `World`), ADR de guildas compartilhadas |
| **Blocks** | Abrir um 2º canal em produção; sistema 29 (cerco); sistema 30 (aliança e cofre); qualquer story de baú, guilda ou ranking que dependa de mais de um canal |
| **Ordering Note** | Revisa partes do ADR-0003 (uma thread por processo → uma thread por `World`) e do ADR-0006 (canal = processo → canal = `World` com porta própria). Os dois devem ganhar `Superseded in part by ADR-0010` quando este for aceito. |

## Context

### Problem Statement
Os GDDs pedem coisas que são do servidor inteiro, não de um canal:
- baú de 8 × 15 e 2 bilhões de ouro **por conta** (`inventory-and-vault.md` §3.4) e uma sessão por conta (Edge Cases);
- guildas, alianças e cofre visíveis para membros em canais diferentes (`guilds-and-war.md` §3.6–3.7);
- ranking único (`social-economy.md` §3.4);
- uma batalha do cerco que junta 25 heróis por aliança vindos de qualquer canal, com a vaga guardada no canal de origem até 21:15
  (`castle-siege.md` §3.2–3.6, `maps-and-events.md` §3.4).

No código (commit `3281ff2`), `Build/Headless/Program.cs` cria um `GameServer` e um `TcpServerHost` por processo, e cada canal é
uma porta de um processo diferente (`StreamingAssets/servers.json`, ADR-0006). `GameServer.Auth` recusa a conta só se ela já estiver
em `_sessions` do mesmo processo. Com dois canais, a mesma conta entra nos dois, abre o baú nos dois, e a última gravação vence:
dá para duplicar item e ouro. Guildas e ranking também vivem na memória de cada processo. Hoje só o Canal 1 existe, então o bug
ainda não aparece; ele aparece no dia em que o 2º canal abrir, e o cerco não tem onde existir.

### Constraints
- A regra continua sem locks dentro da simulação (ADR-0003, Princípio 3 da arquitetura).
- O `Kezor.Core` continua sem `UnityEngine` (ADR-0001): `Realm` e `World` ficam no Core e rodam no servidor dedicado, no servidor
  dentro do editor e nos testes EditMode.
- O protocolo de texto e as portas por canal continuam (ADR-0004, `servers.json`), para o cliente não mudar.
- Um desenvolvedor: a mudança precisa ser incremental sobre o `partial class GameServer`, sem reescrever a regra.
- Meta de 100 jogadores por canal (`project.yaml` `platform.players_per_channel`), tick de ~30 Hz e snapshot a 10 Hz por canal.

### Requirements
- Uma sessão por conta em todos os canais (TR-inventory-003).
- Um baú por conta com um dono por vez (TR-inventory-002).
- Ranking único (TR-economy-004); guildas únicas (TR-guilds-002, detalhe no ADR de guildas).
- Instância do cerco como um mundo à parte que recebe heróis de qualquer canal (TR-siege-002, detalhe no ADR do cerco).
- Cada canal mantém o próprio orçamento de tick; um canal cheio não atrasa outro.
- O servidor dentro do editor monta a mesma estrutura com repositório em memória ou JSON.

## Decision

Um processo `Kezor.Server` hospeda **todos os canais** de um servidor (o "realm" do `servers.json`). Ele tem:

- **um `World` por canal**, e um `World` extra (canal 0) para a instância do cerco, criado no sábado às 20:59 e destruído depois das
  21:10. Cada `World` tem a **sua thread** e é dono exclusivo dos seus mapas, monstros, itens no chão, grupos, trocas, lojas, eventos,
  dos `Character` dos heróis que estão nele e das `Session` deles;
- **um `Realm`**, que roda na **própria thread** como um ator. Ele é dono de: contas online e a sessão de cada conta, baús das contas,
  guildas, alianças e cofres, ranking e o estado do cerco (inscrições, dona, lista de 25, vagas guardadas);
- **um listener TCP por porta** (`TcpServerHost`), cada um ligado ao `World` do seu canal. As threads de rede só enfileiram linhas,
  como hoje;
- **o `PersistenceWriter`** (ADR-0011), com a própria thread e a conexão do banco.

**Nada mutável é compartilhado entre threads.** Entre `World`, `Realm` e `PersistenceWriter` só passam mensagens (records
imutáveis com dados copiados) por `ConcurrentQueue`. Cada thread lê a sua caixa de entrada no começo do próprio tick.

### Architecture Diagram

```
                   ┌──────────── processo Kezor.Server ────────────────────────────────────────┐
porta 55901 ─TCP─▶ │ TcpServerHost ──linhas──▶ World canal 1 (thread)  ─┐                       │
porta 55902 ─TCP─▶ │ TcpServerHost ──linhas──▶ World canal 2 (thread)  ─┤  RealmRequest         │
                   │                          World cerco (thread, sáb.)─┼──────────▶ Realm      │
                   │                                  ▲                 │  (thread, ator)       │
                   │                                  └── RealmReply ◀──┘   contas, sessões,    │
                   │                                      HeroTicket        baú, guildas,       │
                   │                                                        ranking, cerco      │
                   │   World* e Realm ──SaveBatch / LoadRequest──▶ PersistenceWriter (thread) ─▶ SQLite / MySQL
                   └───────────────────────────────────────────────────────────────────────────┘
```

### Key Interfaces

```csharp
namespace Kezor.Core.Server.Realm
{
    public interface IWorld
    {
        int Channel { get; }                       // 1..N; 0 = instância do cerco
        void Tick(float dt);                       // só a thread deste World chama
        void Post(RealmReply reply);               // thread-safe: enfileira
        void Admit(HeroTicket ticket);             // thread-safe: enfileira; o herói entra no próximo Tick
        void Attach(int sessionId, IClientSink sink); // listener entrega o lado de saída da conexão
        void Detach(int sessionId);                // herói saiu deste World (cerco) ou caiu
    }

    public interface IRealm { void Post(RealmRequest request); }   // thread-safe: enfileira

    // Lado de saída de uma conexão TCP no servidor (o TcpServerHost implementa). O lado do cliente continua IClientConnection.
    public interface IClientSink { void Send(string line); void Close(string reason); }

    // Tabela de rota do listener: para qual World vão as linhas de cada sessão. Só o Realm muda a rota, por mensagem.
    public interface ISessionRouter { void Route(int sessionId, int channel); }

    // Pedidos: sempre dizem de qual World e de qual sessão vêm. O Realm confere a dona antes de agir.
    public abstract record RealmRequest(int Channel, int SessionId);
    public sealed record LoginRequest(int Channel, int SessionId, string Account, string Password, string Address) : RealmRequest(Channel, SessionId);
    public sealed record LogoutRequest(int Channel, int SessionId) : RealmRequest(Channel, SessionId);
    public sealed record VaultOpenRequest(int Channel, int SessionId) : RealmRequest(Channel, SessionId);
    public sealed record VaultCommitRequest(int Channel, int SessionId, long Lease, VaultSnapshot Vault, CharacterSnapshot Hero) : RealmRequest(Channel, SessionId);
    public sealed record RankingSubmit(int Channel, int SessionId, RankingRow Row) : RealmRequest(Channel, SessionId);   // RankingRow imutável: ADR-0016
    public sealed record SiegeEnterRequest(int Channel, int SessionId, CharacterSnapshot Hero, SiegeEnterKind Kind) : RealmRequest(Channel, SessionId);  // Kind: ADR-0015
    // Imposto do castelo: o World já tirou o ouro do herói; o Realm credita o cofre e grava {guilda, herói} num lote (ADR-0011).
    // Sempre aceito; dona sumida ou fase Battle = dreno com log, sem devolver (ADR-0016 Decisão 6).
    public sealed record TaxCreditRequest(int Channel, int SessionId, string Guild, long Gold, CharacterSnapshot Hero) : RealmRequest(Channel, SessionId);
    // Anúncio para todos os canais (revisão de 2026-11-30, TR-maps-008): vitória do cerco, abate PvP, aviso de GM, fundação de guilda.
    // O Realm repassa um AnnounceBroadcast a cada World, que manda `@EV CHAT;notice;Aviso;<texto>` aos próprios clientes.
    // Avisos de evento (Invasão, Fenda) continuam locais: cada World roda a própria agenda (ADR-0013).
    public sealed record AnnounceRequest(int Channel, int SessionId, string Text) : RealmRequest(Channel, SessionId);   // SessionId 0 = o próprio World
    // guildas, cofre, guerra, chat e ranking: GuildCommandRequest, GuildGoldRequest, AddWarPointsRequest, RankingQuery… — formato no ADR-0016

    // Respostas: o Realm manda para IWorld.Post do canal que pediu.
    public abstract record RealmReply(int SessionId);
    public sealed record LoginReply(int SessionId, bool Ok, string Message, AccountSnapshot? Account, string? ResumeToken) : RealmReply(SessionId);  // ResumeToken: ADR-0012
    public sealed record VaultOpenReply(int SessionId, bool Ok, long Lease, VaultSnapshot? Vault) : RealmReply(SessionId);

    public sealed record AnnounceBroadcast(string Text);   // Realm → todos os World, incluindo o 0; texto já pronto, até 200 caracteres
    // Cópia de leitura que o Realm empurra para os World quando muda: GuildView, GuildRemoved, WarUpdate, CastleTaxUpdate (ADR-0016).
    // Defasagem: até 1 tick. O GuildSnapshot (JSON gravado, com cofre) fica só para o GuildItem do ADR-0011 e não vai aos World.
    public sealed record GuildSnapshot(string Name, string Json, long Version);

    // Passagem de herói entre World. Em todo instante, um só World é dono do Character e da Session.
    // Spawn e Notice (ADR-0015): onde o herói aparece e o aviso; o Realm nunca edita o JSON. Buffs e recargas viajam como segundos restantes.
    public sealed record HeroTicket(int SessionId, CharacterSnapshot Hero, int OriginChannel, DateTimeOffset SlotHeldUntilUtc, SiegeSpawn Spawn, string? Notice);

    // Snapshots: o objeto já serializado pelo MiniJson na thread dona. Ninguém desserializa em outra thread para mexer.
    // Version: contador do dono, sobe a cada serialização; o gravador pula versão velha (ADR-0011). O HeroTicket leva a versão.
    public sealed record CharacterSnapshot(string Name, string Json, long Version);
    public sealed record VaultSnapshot(string Account, string Json);   // o Realm aplica na conta e grava o AccountSnapshot
    public sealed record AccountSnapshot(string Name, string Json, long Version);

    // Montagem igual no servidor dedicado, no ServerBootstrap do editor e nos testes.
    public sealed class RealmBuilder
    {
        public RealmBuilder WithRepositories(IRepositorySet repos);   // SQLite/MySQL, JSON ou memória
        public RealmBuilder WithChannel(int channel, int port);
        public RealmBuilder WithClock(IClock clock);
        public RealmHost Build();                                     // Start(), Stop() com Join de todas as threads
    }
}
```

`*Snapshot` levam o JSON já pronto (o mesmo formato que o `MiniJson` grava hoje), então não precisam de construtor sem parâmetros
nem de desserialização por reflexão.

Os nomes seguem o código: `SessionId` é `int` (como `GameServer.Session.Id`) e o campo do canal se chama `Channel`.
`docs/architecture/architecture.md` (API Boundaries e Data Flow §2) foi alinhado a este ADR na mesma revisão. Nenhum `World` guarda referência a um objeto do `Realm`, e
o `Realm` não guarda referência a `Character` ou `Session` de um `World`.

### Implementation Guidelines
- O `World` **must** ser o único a ler ou escrever o estado dele; qualquer outra thread **must never** tocar em `Character`, `Session`,
  `Monster` ou `Inventory` de um `World`.
- Entre threads **must** passar só records imutáveis por fila. **Must never** passar `Character`, `Vault`, `Guild` ou listas mutáveis.
- O `Realm` **must** conferir que `SessionId` é a sessão dona da conta antes de atender `VaultOpen`, `VaultCommit` ou qualquer pedido
  de guilda. Pedido de sessão que não é a dona é recusado com `ERR`.
- O baú **must** ter um dono por vez: `VaultOpen` dá um `Lease`; um segundo `VaultOpen` da mesma conta é recusado enquanto o lease vale;
  `VaultCommit` com lease vencido ou de outra sessão é recusado. Fechar o baú, sair do raio de 6,5 m, deslogar ou trocar de `World`
  encerra o lease. O baú e a mochila do herói **must** ir juntos no mesmo `SaveBatch` (ADR-0011).
- `Auth` **must** sair do `GameServer` e virar `LoginRequest`; o `World` responde ao cliente quando o `LoginReply` chegar. Enquanto
  isso, a sessão fica em "aguardando login" e não aceita outro comando além de `PING`.
- O tick de cada `World` **must** usar `Stopwatch` e descontar o tempo gasto (substitui o `Thread.Sleep(33)` fixo de
  `Build/Headless/Program.cs`); o orçamento fica no ADR de tick e banda.
- Records em C# 9 no perfil netstandard2.1 da Unity **must** ter o polyfill `internal static class IsExternalInit` em
  `namespace System.Runtime.CompilerServices`, num arquivo `Core/Common/IsExternalInit.cs`; os arquivos novos **must** ter
  `#nullable enable` se o asmdef não ligar o nullable.
- **Rota da sessão:** o listener **must** encaminhar cada linha para o `World` da rota da sessão (`ISessionRouter`). A rota começa no
  canal da porta. Só o `Realm` muda a rota: ao aceitar um `HeroTicket` (o `World` de destino fez `Admit`), ele manda `Route(session, destino)`;
  linhas que chegam no meio vão para a caixa do `World` de destino, que as lê depois do `Admit`.
- **Lease do baú:** vale enquanto o baú está aberto e **must** vencer em 120 s sem `VPUT`/`VTAKE`/`VMOVE`/`VGOLD*`, ao fechar, ao sair do
  raio, ao deslogar ou ao trocar de `World`. Lease vencido = baú fechado no cliente (`@VAULT CLOSE`).
- **Guildas no tick:** o `World` **must** ler guilda e aliança só do `IGuildDirectory`, montado com os `GuildView` que o `Realm` empurra quando muda (ADR-0016); nunca
  pedir ao `Realm` dentro de um cálculo de combate. Defasagem aceita: até 1 tick.
- **Falha numa thread:** uma exceção não tratada no `Tick` de um `World` **must** ser pega no laço do `World`, ir para o log, gerar o
  `SaveBatch` de todos os heróis dele (os que têm operação de ouro aberta vão por `GoldRescue`, ADR-0016), mandar `WorldStopped(N)`, desconectar as sessões dele com "canal reiniciando" e parar só aquele `World`. Os outros canais
  e o `Realm` continuam. Exceção no `Realm` derruba o processo depois do `DrainAndStop` (sem `Realm` não há login nem baú).
- O código novo **must** ficar em `Assets/Scripts/Core/Server/Realm/` (classe `Realm`, records, `RealmBuilder`). O `GameServer`
  continua como o `World` (implementa `IWorld`) e perde, aos poucos, o que é do `Realm` (contas, baú, guildas, ranking).
- Um teste EditMode **must** falhar se um campo de `GameServer` tiver tipo do namespace `Realm` que não seja record, `IRealm` ou fila.
- O `ServerBootstrap` (editor) **must** usar o `RealmBuilder` com repositório JSON e **must** parar o `RealmHost` em `OnDisable`,
  `OnApplicationQuit` e `AssemblyReloadEvents.beforeAssemblyReload` (só no editor), porque o Play Mode do projeto não recarrega o
  domínio e recompilar com threads vivas trava o reload. `RealmHost.Stop()` **must** ser idempotente e dar `Join` com timeout de 5 s.
- Estado `static` do Core (contadores de id, caches) **must** ser zerado no `RealmBuilder.Build()`, porque sobrevive entre sessões de
  Play. Testes EditMode **must** parar o `RealmHost` no `TearDown`.
- Hora: a agenda **must** usar o fuso de Brasília resolvido nas duas plataformas (id IANA `America/Sao_Paulo` ou Windows
  `E. South America Standard Time`, com queda para offset fixo −03:00, já que o Brasil não tem horário de verão desde 2019). Detalhe no
  ADR do relógio.
- O tick do `Realm` **must never** fazer I/O de banco nem hash de senha: o PBKDF2 roda numa thread de trabalho e o resultado volta como
  mensagem para o `Realm` (ADR-0012).

## Alternatives Considered

### Alternative 1: Um processo por canal, com trava de sessão no banco e mensagens entre processos
- **Description**: fica como hoje. Uma linha `online_sessions` no banco trava a conta; baú e guildas passam a ser lidos e gravados
  direto no banco a cada operação; um canal de mensagens (Redis, ou TCP entre processos) avisa os outros canais; o cerco vira um
  processo a mais, e o herói é transferido por rede de um processo para outro.
- **Pros**: um canal que cai não derruba os outros; dá para pôr canais em máquinas diferentes.
- **Cons**: precisa de um serviço novo (fila ou cache) e de transferência de personagem entre processos, com o caso "o processo de
  origem caiu no meio" para resolver; a trava no banco precisa expirar se o processo morrer; o SQLite não serve bem a vários processos
  gravando juntos.
- **Rejection Reason**: além da escolha de Alex Lima (DEC-1), o motivo técnico: a sessão única e o baú exigiriam uma trava distribuída
  com expiração (o caso "o processo morreu com a trava") e uma transferência de personagem por rede com dois donos possíveis no meio.
  O SQLite também não aceita bem vários processos gravando ao mesmo tempo. Para 100 jogadores por canal e poucos canais, uma máquina dá
  conta, e esse custo não compra nada para o jogador agora.

### Alternative 2: Um processo e uma thread para todos os canais
- **Description**: `Realm` e todos os `World` rodam na mesma thread, um depois do outro, a cada tick. Os `World` podem chamar o `Realm`
  direto, sem fila.
- **Pros**: o mais simples; nada de mensagens; o código atual quase não muda.
- **Cons**: os 33 ms do tick são divididos por todos os jogadores de todos os canais; um canal cheio atrasa todos; qualquer I/O lento
  trava o servidor inteiro.
- **Rejection Reason**: além da escolha de Alex Lima (DEC-3), o motivo técnico: o orçamento de 33 ms deixa de ser por canal, e o soak
  test de um canal não diz mais nada sobre o servidor. O tempo do tick cresce com o número de canais, e o 2º canal pode quebrar o 1º.

### Alternative 3: Estado compartilhado com locks (uma thread por canal, `Realm` como objeto com `lock`)
- **Description**: cada `World` na sua thread chama métodos do `Realm` protegidos por `lock` (baú, guildas, ranking).
- **Pros**: sem mensagens nem estados de espera; a chamada responde na hora.
- **Cons**: locks dentro da regra, que o ADR-0003 tirou de propósito; risco de deadlock entre baú e guilda; um `World` que segura o lock
  atrasa os outros; um objeto do `Realm` vaza para dentro do `World` e é lido sem lock depois.
- **Rejection Reason**: contradiz o ADR-0003 e o Princípio 3 da arquitetura, e os bugs que cria (corrida, deadlock) são os mais caros de
  achar num jogo com troca de itens.

## Consequences

### Positive
- A duplicação pelo baú com dois canais deixa de ser possível: a sessão única e o lease do baú são checados num só lugar.
- O cerco ganha um lugar natural: é mais um `World`, e a passagem do herói é uma mensagem na memória, não uma transferência por rede.
- Guildas e ranking ficam únicos sem depender do banco como "último que grava vence".
- Cada canal tem o próprio tick; um canal cheio não atrasa o outro.
- A regra continua sem locks: dentro de um `World` nada muda.

### Negative
- Um processo que cai derruba todos os canais (aceito: o servidor já salva ao sair, a cada `AutosaveSeconds` e a cada 6 h).
- Operações que antes eram uma chamada direta (abrir o baú, login, comando de guilda) passam a ter ida e volta por fila: um ou dois
  ticks de latência (33–66 ms), e o código precisa de estados de espera ("aguardando baú", "aguardando login").
- O `partial class GameServer` precisa perder partes (contas, baú, guildas, ranking) para o `Realm`: trabalho de refatoração em várias
  stories.
- Todos os canais escalam na mesma máquina. Passar para várias máquinas exigiria reabrir a Alternativa 1.

## Risks
- **Um `World` guardar referência a objeto do `Realm` ou de outro `World`** (corrida silenciosa). Mitigação: records imutáveis,
  teste EditMode da regra de campos, revisão de código pela regra do control manifest.
- **Fila do `Realm` crescer sem limite** se um canal mandar pedidos demais. Mitigação: limite por sessão (como o `MaxQueuedLines = 4000`
  do host) e métrica de tamanho da fila no log de status a cada 300 s.
- **Threads vivas no editor** entre sessões de Play (Play Mode sem domain reload). Mitigação: `RealmHost.Stop()` com `Join` em
  `OnDisable`/`OnApplicationQuit`; teste manual de entrar e sair do Play três vezes seguidas sem porta presa.
- **Login lento durante o hash** (PBKDF2): o jogador espera um pouco mais. Mitigação: thread de trabalho para o hash (ADR-0012).
- **Jitter do `Thread.Sleep` no Windows** (~15 ms de granularidade) deixa o tick irregular quando o servidor roda no PC. Mitigação: o
  laço desconta o tempo com `Stopwatch` e o orçamento (ADR de tick e banda) conta esse jitter; no VPS Linux a granularidade é menor.
- **Uma exceção num `World` derrubar o processo.** Mitigação: o laço de cada `World` pega a exceção, salva, desconecta e para só aquele canal.
- **Lease do baú preso** se o cliente some sem fechar. Mitigação: vencimento de 120 s e fim do lease no logout.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| inventory-and-vault.md | §3.4: baú da conta, o mesmo para todos os personagens; Edge Cases: dois personagens da mesma conta online ao mesmo tempo é impossível ("esta conta já está conectada") | O `Realm` é dono do baú e da sessão por conta em todos os canais; lease de um dono por vez (TR-inventory-002, TR-inventory-003) |
| social-economy.md | §3.4: ranking único | O `Realm` é dono do ranking; os `World` mandam `RankingSubmit` (TR-economy-004) |
| guilds-and-war.md | §3.6–3.7: aliança e cofre da guilda; membros em canais diferentes | O `Realm` é dono das guildas; formato dos pedidos no ADR de guildas (TR-guilds-002) |
| castle-siege.md | §3.2–3.6: 25 por aliança de qualquer canal, instância única com limite de 100 | Instância como `World` canal 0, com `HeroTicket` (TR-siege-002; detalhes no ADR do cerco) |
| maps-and-events.md | §3.4: vaga guardada no canal de origem até 21:15; volta ao canal de origem | `HeroTicket.OriginChannel` e `SlotHeldUntilUtc`; vaga reservada pelo `Realm` |
| systems-index.md (20) | Contas, servidores e canais | Topologia do processo, um listener por porta, `servers.json` sem mudança |
| inventory-and-vault.md | §3.5: mochila salva com o personagem e baú com a conta | `VaultCommitRequest` leva baú e mochila; o `Realm` manda os dois no mesmo `SaveBatch` (TR-inventory-006; transação no ADR-0011) |
| systems-index.md (22) | Tick ~30 Hz e snapshot 10 Hz por canal, meta de 100 jogadores | Uma thread por `World`: cada canal tem o próprio orçamento (TR-platform-003; números no ADR de tick e banda) |

## Performance Implications
- **CPU**: cada `World` usa um núcleo no pico; o `Realm` usa pouco (pedidos esparsos). Com 2 canais, 3 threads de jogo + rede + gravador.
- **Memória**: o mesmo de N processos, menos o runtime repetido; os snapshots são cópias pequenas (um personagem em JSON tem poucos KB).
- **Load Time**: o servidor sobe uma vez para todos os canais; guildas e ranking são carregados uma vez.
- **Network**: sem mudança para o cliente (mesmas portas, mesmo protocolo). Latência extra de 1–2 ticks só nas operações que passam pelo `Realm`.

## Migration Plan
1. Criar `Core/Server/Realm/` com os records, `IRealm`, `IWorld`, `RealmBuilder` e um `Realm` que só faz login e sessão única. Testes EditMode.
2. `GameServer` implementa `IWorld`; `Auth` vira `LoginRequest`. O host dedicado sobe `RealmHost` com um canal (comportamento igual ao de hoje).
3. Mover o baú para o `Realm` com lease (`VAULT`, `VPUT`, `VTAKE`… continuam iguais para o cliente).
4. Mover ranking; depois guildas (ADR de guildas).
5. `--channels 55901,55902` no `Program.cs` e em `servers.json` para o 2º canal; teste com duas contas e dois clientes tentando abrir o baú.
6. Instância do cerco (ADR do cerco).
7. Marcar ADR-0003 e ADR-0006 como `Superseded in part by ADR-0010`.

## Validation Criteria
- Teste EditMode: a mesma conta tenta logar no canal 1 e no canal 2; o segundo recebe "esta conta já está conectada".
- Teste EditMode: dois `VaultOpen` da mesma conta (sessões diferentes, simuladas) — só um recebe lease; `VaultCommit` com lease errado é recusado.
- Teste EditMode: a regra de campos (nenhum `World` com referência mutável do `Realm`).
- Soak com bots: 2 canais × 100 bots por 30 min, tick médio de cada canal abaixo do orçamento do ADR de tick, fila do `Realm` estável.
- Editor: entrar e sair do Play três vezes sem erro de porta em uso nem thread viva.

## Related
- Revisa em parte: ADR-0003 (thread única), ADR-0006 (canal = processo)
- Records ajustados pelo ADR-0011 (2026-11-29): `Version` nos snapshots, `TaxCreditRequest`
- Records ajustados pelo ADR-0015 (2026-11-29): `HeroTicket.Spawn`/`Notice`, `SiegeEnterRequest.Kind`; o `World` 0 que falha não desconecta (devolve pelo `Realm`)
- Records ajustados pelo ADR-0012 (2026-11-29): `LoginReply.ResumeToken`; pedidos de cadastro, volta, senha e GM definidos lá
- Records ajustados pelo ADR-0016 (2026-11-29): `GuildView` no lugar do `GuildSnapshot` empurrado; `RankingSubmit` com `RankingRow`; imposto sempre aceito
- Depende de: ADR-0001, ADR-0002, ADR-0003, ADR-0004
- Habilita: ADR-0011 (persistência), ADR-0012 (contas e login), ADR do cerco, ADR de guildas compartilhadas
- `docs/architecture/architecture.md` — DEC-1, DEC-3, API Boundaries
- GDDs: `inventory-and-vault.md`, `guilds-and-war.md`, `social-economy.md`, `castle-siege.md`, `maps-and-events.md`
