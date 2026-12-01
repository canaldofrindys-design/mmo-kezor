# ADR-0016 — unity-specialist (2026-11-29)

**Veredito: CONCERNS.** O desenho (Realm dono, `GuildView` de leitura no World) está certo e a migração é viável. Mas a regra do ouro
(Decisão 5) ainda duplica ou perde ouro em quatro caminhos, a versão da guilda quebra ao refundar um nome, e os records mandam arrays
mutáveis e uma classe mutável entre threads. Corrigidos os itens abaixo, aprovo.

Linhas citadas: `Guilds.cs`, `GameServer.Guild.cs`, `GameServer.War.cs`, `Ranking.cs`, `GameServer.cs` em
`Assets/Scripts/Core/Server/`.

## Blocking

1. **Saque duplica ouro (Decisão 5, "Do Realm para o herói").** O herói **não** fica `RealmPending` no saque. Depois do `Granted`, o
   World soma o ouro e o save periódico (`GameServer.cs:663-666` → `SaveAll` :461) pode gravar `herói@v+1` com o ouro antes de o
   `Realm` gravar `{guilda, herói@v}`. Se o processo cai nesse intervalo, o disco fica com o ouro no herói e o cofre cheio. Além disso, a
   "reserva sem resposta em 10 s volta ao cofre" duplica sempre que um World trava mais de 10 s (GC, tick do cerco) entre ler o `Granted`
   e mandar o `Commit`: o Realm devolve ao cofre e o World soma ao herói. Por fim, `GuildWithdrawCommit/Cancel` passam pela checagem "a
   sessão é a dona do herói" (Decisão 3; ADR-0010 Guidelines). Se o herói já saiu, o `Cancel` é recusado e a reserva fica presa.
   **Correção:** o herói fica `RealmPending` do `GuildWithdrawRequest` até um `GuildGoldAccepted` mandado depois do `Commit` gravado no
   lote. A reserva não vence por tempo enquanto a sessão está no World. Ela só volta ao cofre com `Cancel`, `LogoutRequest` ou
   `WorldStopped` daquele canal, e a fila FIFO garante que o `Commit` chega antes deles. `Commit` e `Cancel` são casados pelo `Ticket`,
   sem checar a dona da sessão. Se o 10 s ficar, o `Commit` atrasado recebe `GuildWithdrawRevoked(Ticket)` e o World tira o ouro, o que
   é seguro porque o herói não foi gravado. Teste: FakeClock + World parado por 11 s.

2. **`RealmPending` perde ouro em trânsito, queda do World, desconexão e desligamento (Decisão 5).**
   - *Trânsito:* o ADR-0015 Decisão 5.1 manda o World N **gravar o herói** e mandar `SiegeEnterRequest`. Isso fura a regra "não grava
     esse herói", e a recusa (`GuildGoldRefund`) chega a um World que já não tem o `Character`. O mesmo vale para `SELECT`/troca de canal.
     A lista do texto ("troca, loja, baú, outro pedido de ouro") não inclui portal nem `HeroTicket`.
   - *Queda do World:* o ADR-0010 manda gravar todos os heróis do World que falhou. O herói `RealmPending` sai sem o ouro, e o ADR-0011
     manda descartar a resposta para um World que já parou. Se o Realm recusou, o ouro some. A frase "a resposta só falta se o processo
     cai" está errada: o World pode cair sozinho, com o Realm vivo.
   - *Desconexão:* o texto não diz o que acontece depois dos 5 s. Se o save final sai sem o ouro e a recusa chega depois, o ouro some.
   - *Desligamento:* o ADR-0011 Decisão 9 manda "cada World e o Realm gerarem SaveBatch de todos" sem ordem. Um herói pendente gravado
     nessa hora cai no caso da queda.

   **Correção:**
   - Herói `RealmPending` **must not** entrar em portal, `SiegeEnterRequest`, troca de canal nem `SELECT`. O World responde
     `ERR aguarde`.
   - Os pedidos de ouro ganham `long OpId`, que a resposta repete.
   - Na queda de um World, os heróis pendentes **não** são gravados pelo World. Ele manda
     `PendingGoldRescue(SessionId, OpId, CharacterSnapshot IfAccepted, CharacterSnapshot IfRefused)` ao Realm, com as duas versões em
     `v+1`. Pela FIFO, o Realm já decidiu aquele `OpId` e grava a versão certa.
   - Na desconexão, a sessão fica "fechando" até a resposta, sem prazo. Se mesmo assim houver prazo, ao vencer segue o caminho da queda.
   - No desligamento, a ordem fica assim: os World param de aceitar comandos → o Realm esvazia a fila → os World leem as respostas →
     os saves finais → `DrainAndStop`.
   - Teste: queda injetada do World com depósito pendente, nos casos aceito e recusado, e conservação da soma de ouro.

3. **Versão da guilda volta a 1 ao refundar um nome (Decisão 15 + ADR-0011 Decisão 5).** O gravador guarda a última versão de
   `guild:<nome>` enquanto o processo vive e pula versão igual ou menor. `DISBAND` grava `DeleteItem` (versão N). Uma guilda nova com o
   mesmo nome começa em `Version + 1 = 1` e é **pulada**. Depois de reiniciar, a guilda some, e o ouro de fundar já saiu do herói. O
   `GuildView.Version` tem o mesmo problema, se o World descarta view "velha". Outros problemas no mesmo caminho:
   - "fundar: `Insert` da guilda" usa um método que não existe: o `IUnitOfWork` só tem `Upsert(GuildItem)`.
   - Não há tratamento para `SaveResult(Ok:false)` do lote de fundar. O World já limpou o pendente e grava o herói sem o ouro, e a
     guilda existe só na memória.

   **Correção:**
   - O Realm usa um contador de versão de guilda único e crescente (ou guarda a versão de lápide por nome), e a guilda nova começa
     acima da apagada.
   - Fundar usa `Upsert`, porque a unicidade já é checada em memória no Realm.
   - Se o lote de fundar falhar, o Realm desfaz a guilda e manda `GuildGoldRefund`. O herói só sai de `RealmPending` com o
     `SaveResult(Ok)`.
   - Teste: fundar, dissolver e fundar de novo o mesmo nome; reiniciar; a guilda existe.

4. **Estado mutável entre threads (Key Interfaces; ADR-0010 "só records imutáveis").**
   - `GuildView.Members` (`GuildMember[]`), `AllianceGuilds` (`string[]`), `ChatDelivery.SessionIds` (`int[]`) e
     `GuildReply.Lines`/`RankingReply.Lines` (`string[]`) são arrays mutáveis. O mesmo `GuildView` vai para todos os World, cada um na
     sua thread. Records não deixam o array imutável. A igualdade de valor do record também compara array por referência, então
     `view1 == view2` com o mesmo conteúdo dá `false`, e `==` entre `GuildView` faz trabalho O(campos) a cada chamada.
   - O `RankingSubmit(…, RankingEntry Entry)` do ADR-0010, que este ADR estende com `Command`, leva `RankingEntry`, uma **classe com
     campos públicos mutáveis** (`Ranking.cs:10-18`). O `Ranking.Load` guarda a instância recebida (`Ranking.cs:43`) e o
     `Ranking.Update` muda os campos dela (:39).

   **Correção:**
   - Usar `IReadOnlyList<T>` montado com `Array.AsReadOnly(arr)` sobre um array novo. `ImmutableArray` exige o pacote
     `System.Collections.Immutable`, que não vem no perfil netstandard2.1 da Unity.
   - Criar `sealed record RankingRow(string Name, CharacterClass Class, int Level, int Rebirths, long Experience, int Command)` para a
     fila. O Realm copia para o próprio `RankingEntry`, e o `Ranking` ganha `Update(RankingRow)`.
   - Comparar guilda por `Name` (`StringComparison.OrdinalIgnoreCase`), nunca por `==`. Hoje o código compara referência de `Guild` em
     `GameServer.cs:526` e `GameServer.War.cs:38`, e virar record muda o sentido do `==` sem erro de compilação.
   - Pôr o `RankingSubmit` revisado no bloco de interfaces.

5. **Imposto: este ADR e o ADR-0015 se contradizem.** A Decisão 5 diz que o `Realm` **must** sempre aceitar o `TaxCreditRequest`. O
   ADR-0015 Decisão 8 diz que o `Realm` **recusa** o `TaxCreditRequest` na fase `Battle`. O imposto não tem refund. Na corrida das 21:00
   (o World ainda não leu o `SiegePhaseChanged`), uma recusa deixa o ouro tirado do comprador sem destino e sem lote.
   **Correção:** fixar aqui que o Realm aceita todo `TaxCreditRequest`, inclusive na corrida da fase (o zero de imposto é aplicado pelo
   World), e marcar o ADR-0015 Decisão 8 como revisado por este ADR. Ou então criar `TaxRefund(OpId, Gold)` com o mesmo tratamento do
   item 2.

## Não bloqueantes

- **Registro sessão → herói.** "O nome do herói sai do registro de sessões" depende de uma mensagem que ligue o herói à sessão, e
  nenhuma é definida. O ADR-0012 não tem `PlayRequest`, e o `PresenceUpdate` do ADR-0015 traz `Hero` do próprio World. Dizer que o
  `PresenceUpdate` mandado no `PLAY`/`Admit` faz a ligação e que o Realm confere que o herói é da conta. O `AddWarPointsRequest` traz
  `Killer`/`Victim` no pedido, o que contradiz a regra. Aceitável, porque o World é confiável, mas é preciso escrever isso, e o Realm
  confere a guilda de cada um pela própria tabela.
- **Chat.** O texto fala em `ChatDelivery(Channel, SessionIds[], Line)`, mas o record não tem `Channel` e herda `RealmReply(0)`
  ("todos os World"). Dizer que o Realm faz `Post` só no `IWorld` do canal. O limite de 120 e o mute hoje ficam no **remetente**
  (`GameServer.Guild.cs:171`, `GameServer.cs:247`) e devem continuar no World que manda, antes do `GuildChatRequest`, não no que recebe.
- **`GuildDirectory`.** Aplicar `GuildView`/`GuildRemoved` só na thread do World, ao ler a caixa no começo do tick. Assim não precisa de
  `volatile` nem de `lock`. Atualizar só a entrada da guilda e os membros que mudaram, em vez de remontar 30 mil entradas a cada view.
  Ao tirar `herói → guilda`, só apagar se o índice ainda aponta para a guilda da view. O World 0, criado às 20:59, precisa receber todas
  as views antes do primeiro `HeroTicket`, e a FIFO resolve se o Realm postar as views primeiro.
- **Ordem (Decisão 4).** Vale porque cada `IWorld.Post` é um único `ConcurrentQueue` por World, e views e respostas dirigidas passam
  pela mesma fila. Escrever isso como requisito. O "FIFO" do `RankingSubmit` → `RankingQuery` vale por produtor, e é o que basta.
- **Ranking.** "Quando `Ranking.Update` acharia mudança" inclui `Experience` (`Ranking.cs:38`), ou seja, um `RankingSubmit` por monstro
  morto. Limitar ao subir de nível (`GameServer.cs:884`), ao entrar (:490), ao save (:451) e antes da consulta. Hoje a consulta atualiza
  todos os online (`GameServer.cs:576`). No Realm, os heróis dos outros canais chegam com o último submit (`social-economy.md` §3.4
  "para quem está online, a cada consulta"). Avisar no GDD.
- **Herdeiro.** Com `JoinedUtc = Created` para toda guilda da v1, todos empatam. Definir o desempate: ordem do array `members` no JSON
  v1, depois o nome. Também não é verdade que "a regra fica igual na prática": `Dictionary` reaproveita a vaga depois de `Remove`, então
  a ordem de enumeração não é a de entrada (`GameServer.Guild.cs:96`).
- **Travas.** A mensagem difere do GDD (`castle-siege.md:56`: "bloqueado na semana do cerco"). A lista **marcada** de 25 também deve
  recusar quem entrou depois de quinta 12:00 (`castle-siege.md:56`), não só a padrão. Se o servidor estiver desligado às 12:00, o Realm
  calcula o conjunto ao ligar (`PhaseAt(max(último, agora))`, ADR-0013). Falta decidir se apagar personagem que não é líder conta como
  `LEAVE` durante a trava.
- **Depósito recusado com a mochila perto do teto de ouro.** O refund **must** entrar mesmo acima do teto, sem cortar.
- **Imposto no save periódico.** O World pode gravar `herói@v+1` antes do `{guilda, herói@v}`. Uma queda nesse intervalo perde o crédito
  do cofre. Não duplica, é só dreno. Aceitar por escrito ou marcar o herói pendente.
- **Compilação.** Faltam `using System;` (`DateTimeOffset`) e `using Kezor.Core.Characters;` (`CharacterClass`). `GuildRank` resolve
  pelo namespace pai. Ainda não existe nenhum `record` nem `IsExternalInit` no Core (grep). O polyfill exigido pelo ADR-0010 vem antes
  da primeira story. No namespace `Kezor.Core.Server`, o nome `Realm` aponta para o namespace e não para a classe `Realm.Realm`.
  Herdado do ADR-0010, mas vai incomodar nas stories daqui.
- **Descrição do código atual (Problem Statement).**
  - Não é "cada comando chama `SaveGuild` na hora": `INVITE` (`GameServer.Guild.cs:62-74`), `DECLINE` (:87), `INFO` (:148-151) e
    `WAR*` (`GameServer.War.cs:43-85`) não gravam, e o resultado da guerra é gravado em `TickWars` (:116-117).
  - Falta o `DeleteChar`, que também muda guilda (`GameServer.cs:417-419`).
  - `GuildOf` roda também por entidade em cada snapshot (`GameServer.cs:1121`), em `CharList` (:402), em `EnterWorld` (:494) e nas
    linhas do ranking (:596), o que reforça a Decisão 2.
  - Hoje o convite exige o alvo no mesmo processo (`CharByName`, `GameServer.Guild.cs:67`) e é apagado ao desconectar
    (`GameServer.cs:186`).
  - `WARDECLINE` não confere cargo (`GameServer.War.cs:73-75`). Decidir se o Realm mantém isso.
  - `CanAttackPlayer` (`GameServer.cs:518-529`) não olha guerra. A guerra só tira o PK em `OnPlayerKilled` (:930). O ADR descreve
    certo.
  - A área segura já é barrada em `CanAttackPlayer` (:523), então "abate fora da área segura" vem de graça.
- **Referências cruzadas.** O ADR-0015 Decisão 9 ainda fala em mandar `GuildSnapshot` aos World. O ADR-0011 diz que o `GuildSnapshot`
  "continua sendo também a cópia empurrada". `WorldOptions.LocalRankingAndGuilds` (ADR-0015) fica sem sentido. Incluir o ADR-0015 na
  Ordering Note.
- **Migração.**
  - O passo 3 (ranking no Realm) vem antes do 4 (guildas), mas `RANKING GUILDAS` lê `_guilds` (`GameServer.cs:583`). Manter o ranking
    de guildas no World até o passo 4, ou inverter a ordem.
  - No passo 1, o `GuildDirectory` local precisa ser refeito em todo ponto que muda `Guild` no lugar: cada `SaveGuild` de `GuildCmd`,
    `Disband` (`GameServer.Guild.cs:156-163`), `DeleteChar` e `TickWars` (vitórias).

## O que verifiquei

- Li o ADR-0016 inteiro, o ADR-0010 (Decision, Key Interfaces, Guidelines), o ADR-0011 (Decisões 1-9, interfaces, desligamento), e
  fiz grep no ADR-0013 (`IClock`, `LocksActive`, `WeekKey`), no ADR-0015 (Decisões 4-11, `PresenceUpdate`, `IPvpRules`,
  `WorldOptions`) e no ADR-0012 (records).
- Código: li inteiros `Guilds.cs`, `GameServer.Guild.cs`, `GameServer.War.cs` e `Ranking.cs`, e os trechos de `GameServer.cs` citados
  (`CharList`, `DeleteChar`, `SaveCharacter`, `SaveAll`, `EnterWorld`, `CanAttackPlayer`, `RankingCmd`, `OnPlayerKilled`, autosave,
  snapshot). Fiz grep de `record`/`IsExternalInit` (nenhum) e do `.csproj` headless (net8.0, `LangVersion 9.0`, `Nullable enable`).
- Confere com o código: fórmula de pontuação de guilda (`Ranking.cs:67-73`), limite de 30 (`Guilds.cs:13`), 120 s da declaração
  (`GameServer.War.cs:16`), guerra só em memória, guerra encerrada sem resultado se a guilda some (`GameServer.War.cs:104,108`), líder
  não pode apagar o personagem (`GameServer.cs:418`).
- GDDs: `guilds-and-war.md` §3.1-3.7 e Edge Cases, `castle-siege.md` §3.1-3.2 e §3.7, `social-economy.md` §3.4.
- Não verifiquei: `Character` e o teto de ouro da mochila (`Core/Characters` não veio no upload), os asmdef e o `Kezor.Core.csproj`
  (não estão no upload). As regras do OpenMU ficam com o Verification Required do próprio ADR.
