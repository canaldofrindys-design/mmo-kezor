# ADR-0016: Guildas, alianças, cofre e ranking compartilhados entre canais

## Status
Accepted

Aceito por Alex Lima em 2026-11-30 (`/architecture-decision accept`).

## Date
2026-11-29

## Last Verified
2026-11-29

## Decision Makers
Alex Lima (regras de guilda, aliança, cofre e travas em `guilds-and-war.md` §3.1–3.7 e `castle-siege.md` §3.1–3.2, revisões cruzadas de
2026-11-29; DEC-1 e DEC-3 da `architecture.md`); Claude (redação)

## Summary
Hoje cada `GameServer` tem o seu `_guilds`, a sua lista `_wars` e o seu `Ranking`, e grava direto no repositório. Com dois canais, a mesma
guilda viraria duas, e o ranking mostraria só quem está no canal. Decidido: o `Realm` é o único dono de guildas, alianças, cofres, guerras
por abates, convites e ranking. Os `World` mandam pedidos tipados pela fila e recebem respostas, linhas prontas para os heróis e uma cópia
de leitura (`GuildView`) de cada guilda que muda. Toda operação que mexe no ouro do herói e no cofre tem um número (`OpId`), deixa o herói
"pendente" (sem gravar, sem viajar) até o `Realm` responder e grava `{guilda, herói}` num lote só (ADR-0011). Se o `World` cai com uma
operação aberta, o `Realm` decide qual versão do herói grava. Nenhum caminho duplica ou perde ouro.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.6 (6000.6.7f1) no cliente e no "Servidor deste PC"; servidor dedicado em .NET 8 |
| **Domain** | Core / Networking |
| **Layer** | Feature |
| **Knowledge Risk** | LOW — só Core (.NET padrão, sem `UnityEngine`); o cliente só ganha o número do canal no `@GUILD` e as linhas novas de aliança e cofre |
| **References Consulted** | ADR-0010, ADR-0011, ADR-0012, ADR-0013, ADR-0015; `architecture.md` (TR-guilds-001..004, TR-economy-004, Required ADR 7); código: `Guilds.cs` (`Guild`, `GuildRank`, `GuildSave`, `IGuildRepository`), `GameServer.Guild.cs` (`GuildCmd`, `GuildOf`, `GuildSay`, `SaveGuild`, `SendGuild`), `GameServer.War.cs` (`_wars`, `WarCmd`, `CountWarKill`, fim da guerra), `Ranking.cs` (`Ranking`, `RankingEntry`, `GuildRankingEntry`, `IRankingRepository`), `GameServer.cs` (`CanAttackPlayer`, snapshot, `DeleteChar`, save periódico); revisões em `production/reviews/adr-0016-*.md` |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | (1) Conferir no OpenMU o nível para fundar, o custo e o limite de membros (`guilds-and-war.md` §3.5) antes de ligar os valores; este ADR só fixa onde a regra roda. (2) Conferir no `asmdef`/`Kezor.Core.csproj` que o Core compila `record` com o polyfill `IsExternalInit` (ADR-0010); ainda não há nenhum `record` no Core. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0010 (`Realm` como ator, `RealmRequest`/`RealmReply`, dona da sessão, falha de `World`), ADR-0011 (`SaveBatch`, `GuildItem`, `RankingItem`, versões, `realm_state`, `LoadRequest`), ADR-0012 (`WorldStopped`, `DELETE`), ADR-0013 (`SiegeCalendar.LocksActive`, `Announced`, tempo de jogo), ADR-0015 (`PresenceUpdate`, listas de 25, `World` 0 sem guerra por abates, imposto na batalha) |
| **Enables** | Stories do sistema 18 (guildas) e 19 (ranking) com mais de um canal; sistema 30 (aliança e cofre); listas de 25 do cerco (ADR-0015) |
| **Blocks** | Abrir o 2º canal; qualquer story de aliança, cofre ou travas da semana do cerco |
| **Ordering Note** | Revisa o ADR-0010, o ADR-0011, o ADR-0013 e o ADR-0015 em pontos pequenos, editados na mesma revisão: o que o `Realm` empurra aos `World` deixa de ser o `GuildSnapshot` (JSON gravado) e passa a ser o `GuildView` (tipado, sem cofre); `RankingSubmit` leva um record imutável; o imposto que chega é sempre aceito; `realm:siege:<semana>` ganha o conjunto travado. Fecha o formato de `GuildCommandRequest` e `AddWarPointsRequest` que o ADR-0010 deixou em aberto. |

## Context

### Problem Statement
- `GameServer.Guild.cs` guarda `_guilds` em memória por processo, carregado de `_guildRepo` no construtor. Os comandos de `GuildCmd`
  mudam o objeto e a maioria chama `SaveGuild` na hora. `SendGuild` manda `@GUILD` a cada membro online. Com dois `World`, cada um teria
  a sua cópia mutável, e a última gravação venceria (quebra TR-guilds-002).
- `GuildOf(nome)` procura com `FirstOrDefault` em todas as guildas, a cada ataque (`CanAttackPlayer`), a cada abate e a cada linha de
  snapshot que mostra o nome da guilda. O código compara guildas por referência (`==` entre objetos `Guild`).
- `GameServer.War.cs` guarda `_wars` em memória e conta pontos em `CountWarKill`. Um membro no Canal 2 não pontuaria na guerra declarada
  no Canal 1.
- `Ranking` vive dentro do `GameServer`; a pontuação de guilda (`Ranking.Guilds`) soma os membros que o processo conhece. `RankingEntry`
  é uma classe com campos públicos mutáveis.
- Não existem no código: aliança, cofre, travas da semana do cerco, limite de membros pelo nível do líder (`guilds-and-war.md` §3.5–3.7).
- O cofre mexe em ouro de herói (que é do `World`) e de guilda (que vai ser do `Realm`). Um `World` pode parar sozinho (ADR-0010) e o
  `World` 0 é descartado às 21:15 (ADR-0015). Sem regra, dá para perder ou duplicar ouro quando um lado grava e o outro não.

### Constraints
- DEC-3 e ADR-0010: o `World` nunca chama o `Realm` direto; só records imutáveis pela fila; o `World` lê guilda só da cópia no tick.
- ADR-0011: um gravador, lotes atômicos, versão por chave enquanto o processo vive, item com versão velha é pulado.
- ADR-0013: duração depois de começar usa tempo de jogo, não relógio de parede.
- ADR-0001: as regras ficam no Core, sem `UnityEngine`.
- Comportamento atual que fica: guerra por abates só em memória (some se o servidor reinicia, `guilds-and-war.md` Edge Cases); convite
  de guilda não vence com o tempo; `/g` até 120 caracteres, conferido no `World` de quem fala, com o mute de hoje.

### Requirements
- Guilda, aliança e cofre iguais em todos os canais; membro em outro canal aparece online em `INFO` e recebe `/g`, avisos e placar
  (TR-guilds-002, TR-guilds-003).
- Guerra por abates vale em todos os canais e mapas, menos na área segura e na batalha do cerco (`guilds-and-war.md` §3.3, §3.6).
- Travas de quinta 12:00 a sábado 21:10 para as guildas da dona e das alianças atacantes (TR-guilds-004).
- Ranking único, persistido e recalculado (TR-economy-004).
- Ouro do herói e do cofre nunca duplica nem some, inclusive quando um `World` cai (TR-guilds-003, com o ADR-0011).

### Fora deste ADR
Inscrição, entrega de Insígnias, classificação e marcação das listas de 25 (ADR-0015 e stories do sistema 29); melhorias do castelo pagas
pelo cofre (lote `{guilda, realm:cerco}` já previsto no ADR-0011, regra no sistema 29); brasão da guilda (HUD).

## Decision

1. **Dono.** O `Realm` é o único dono de: guildas (membros, cargos, entrada de cada membro, vitórias/derrotas/empates, cofre), alianças,
   convites de guilda e de aliança, guerras por abates (declaração, placar, fim) e ranking (heróis e guildas). Nenhum `World` guarda
   `Guild` mutável. A classe `Guild` continua no Core e roda só na thread do `Realm`.

2. **Cópia de leitura (`GuildView`).** Quando uma guilda muda, o `Realm` monta um `GuildView` (membros e cargos, aliança, vitórias) e manda
   o **mesmo objeto** a todos os `World`, inclusive o 0. Por isso as listas dele são `IReadOnlyList` montadas com `Array.AsReadOnly` sobre
   um array novo que ninguém mais guarda. O `World` mantém um `GuildDirectory` com dois índices (`guilda → GuildView` e
   `herói → guilda`), atualizado na thread do `World` a cada `GuildView` ou `GuildRemoved`. `GuildOf` vira busca no dicionário; guildas são
   comparadas por `Name` (sem diferença de maiúsculas), nunca por referência nem pela igualdade do record. O `GuildView` **não** leva o
   saldo do cofre. Ao ligar, o `World` recebe todas as `GuildView` antes de abrir a porta.

3. **Quem é o herói.** O `Realm` liga sessão e herói pelo `PresenceUpdate` (ADR-0015), que o `World` manda ao entrar no jogo (`PLAY`), ao
   subir de nível e ao chegar por `HeroTicket`. Todo pedido abaixo leva só `Channel` e `SessionId`; o `Realm` tira o nome do herói do
   registro de sessões e recusa com `ERR` a sessão que não é a dona (ADR-0010). O nível do herói para o cerco e para `INFO` vem do
   `PresenceUpdate`; o ranking tem a sua fonte (Decisão 14).

4. **Pedidos.** Os comandos de texto continuam os mesmos para o cliente. O `World` faz as checagens que dependem do mapa e do herói
   (posição perto do Hadrik, nível, ouro, área segura, limite de 120 caracteres e mute no chat) e manda:
   - `GuildCommandRequest(Op, Arg)` para tudo que não mexe em ouro: `INVITE`, `ACCEPT`, `DECLINE`, `LEAVE`, `KICK`, `PROMOTE`, `DEMOTE`,
     `DISBAND`, `INFO`, `WAR`, `WARACCEPT`, `WARDECLINE`, `WARINFO`, `ALLY INVITE/ACCEPT/DECLINE/LEAVE/KICK`, `VAULT` (saldo).
   - `GuildGoldRequest` para fundar, depositar e sacar (Decisão 6).
   - `GuildChatRequest(Scope, Text)` para `/g` e `/a`.
   - `AddWarPointsRequest(Victim)` a cada abate de inimigo de guerra (Decisão 13).

5. **Linhas para os heróis e ordem.** Toda saída de texto do `Realm` é `SessionLines(SessionIds, Lines)`, mandada ao `World` que tem
   aquelas sessões: a resposta de quem pediu, `@GUILD` de cada membro online depois de uma mudança (com o cargo de cada um, como o
   `SendGuild` de hoje), `@GUILD NONE` e "Você foi expulso" ao expulso, `@EV GINVITE` ao convidado, `@EV WARINVITE` aos membros da guilda
   alvo, o placar `@EV WAR` a cada ponto, `@EV WAREND`, `/g` e `/a`. Avisos para o servidor inteiro ("A guilda X foi fundada", início e
   fim de guerra) saem como `RealmNotice(Line)` para todos os `World`.
   - **Ordem:** para cada `World`, o `Realm` **must** enfileirar `GuildView`/`GuildRemoved`/`WarUpdate`/`CastleTaxUpdate` antes das
     `SessionLines` e das respostas do mesmo passo. Quando o herói lê "Você entrou na guilda X", o `World` já sabe que ele é da X. Entre
     `World` diferentes, a defasagem é de até 1 tick do `Realm` (ADR-0010).
   - Heróis em trânsito (ADR-0015) não recebem linhas; o `@GUILD` vai de novo no `Admit`.

6. **Ouro entre herói e cofre.** Cada operação tem um `OpId` (contador do `World`, único com o canal) e segue uma regra só.
   - **Pendente.** Ao mandar o pedido, o `World` marca o herói `GoldPending(OpId)`. Enquanto pendente, o herói **não** entra no save
     periódico, não passa por portal de mapa ou do cerco, não troca de canal, não faz `SELECT` nem o save final, e não faz troca, loja,
     baú nem outra operação de ouro. Um `World` vivo sempre recebe a resposta, então a desconexão espera a resposta sem prazo e só depois
     grava. A resposta vem em até 1 tick do `Realm`.
   - **Fundar e depositar (ouro sai do herói).** O `World` confere o ouro, tira do herói e manda `GuildGoldRequest(OpId, Kind, Gold, Name?,
     Hero)` com o `CharacterSnapshot` já sem o ouro.
     - aceito: o `Realm` muda a guilda, grava `{guilda, herói}` (fundar: `Upsert` da guilda nova, Decisão 16) e responde `GoldDone(OpId)`.
     - recusado (nome já existe, guilda sumiu, trava, cargo): não grava nada e responde `GoldRefused(OpId, Reason)`. O `World` devolve o
       ouro e solta o herói. O próximo save do herói já leva o ouro de volta.
   - **Sacar (ouro entra no herói; só o líder, até 50 000 000 por saque e até o saldo).** O `World` manda `GuildGoldRequest(Kind = Withdraw)`
     sem herói. O `Realm` reserva o valor (tira do saldo em memória, sem gravar) e responde `GoldGranted(OpId, Gold)`. No mesmo tick, o
     `World` soma o ouro e manda `GuildGoldCommit(OpId, Hero)`; se não puder somar (teto de ouro do herói), manda `GuildGoldCancel(OpId)`.
     O `Realm` grava `{guilda, herói}` e responde `GoldDone`, ou devolve a reserva ao cofre. Commit e cancel são casados pelo `OpId` e
     pelo canal, sem exigir que a sessão ainda seja a dona (o herói pode ter caído no meio, mas continua pendente no `World`). A reserva
     **never** vence por tempo; ela só se resolve por commit, cancel ou resgate.
   - **`World` que cai.** O laço de falha do ADR-0010 **must not** gravar herói pendente direto. Para cada um, manda
     `GoldRescue(OpId, IfApplied, IfNotApplied)`: dois `CharacterSnapshot` do herói como está agora, um com o efeito da operação e outro sem
     (depósito: sem o ouro / com o ouro devolvido; saque: com o ouro / sem). Depois manda `WorldStopped(N)` (ADR-0012). Como a fila é
     FIFO, o `Realm` já decidiu a operação quando o resgate chega:
     - depósito ou fundar aceito → grava `IfApplied`; recusado → grava `IfNotApplied`;
     - saque com commit → grava `IfApplied`; saque reservado sem commit → devolve a reserva ao cofre e grava `IfNotApplied`.
     Os dois snapshots têm versão maior que a do pedido, então o gravador aceita.
   - **Desligamento.** O `RealmHost` para nesta ordem: os listeners param de aceitar linhas; cada `World` para de criar operações; o
     `Realm` esvazia a fila e responde tudo; cada `World` lê as respostas e solta os pendentes; os `World` fazem o save final; o `Realm`
     grava guildas e ranking; o gravador esvazia (`DrainAndStop`, ADR-0011).
   - **Imposto do castelo** (`TaxCreditRequest`, ADR-0010) não usa pendente: o `Realm` **must** aceitar todo pedido que chega. Se a guilda
     não é mais a dona, sumiu, ou a fase é `Battle` (pedido cobrado antes de a taxa 0 chegar), o ouro é perdido como dreno e vai ao log;
     ele nunca é devolvido. O `World` cobra com a taxa do último `CastleTaxUpdate(OwnerGuild?, Rate)`, que o `Realm` manda a todos ao
     ligar, ao mudar a taxa, na fase `Battle` (taxa 0), no fim do cerco e quando a dona se dissolve.

7. **Dissolver.** `DISBAND`, o `LEAVE` do último membro e a principal da aliança que se dissolve seguem a mesma regra:
   - Com saldo no cofre maior que 0, o `Realm` recusa: "Saque o cofre antes de dissolver a guilda." (decidido por Alex Lima em
     2026-11-29). Vale para `DISBAND`, para o `LEAVE` do último membro e para a principal que se dissolve. O cofre nunca some com a guilda.
   - A dissolução grava `{Delete guilda, guildas da aliança afetadas}`; se a guilda era a dona do castelo, o mesmo lote grava
     `realm:cerco` com dona nula (os níveis de melhoria ficam com o castelo), e o `Realm` manda `GuildRemoved`, `CastleTaxUpdate(null, 0)`
     e `RealmNotice`. Guerra por abates em curso acaba sem resultado.

8. **Convites.** Ficam no `Realm`, um por herói (o novo substitui o anterior, sem prazo, como hoje). Somem quando o convidado sai do jogo
   (`LogoutRequest`), não quando troca de canal. Convite de aliança: um por guilda convidada, mesma regra, some quando o líder convidado
   sai. `ACCEPT` confere de novo o limite de membros e se o herói continua sem guilda.

9. **Limite de membros.** O `Realm` calcula o limite pela última linha de ranking do líder (nível e, no Comandante, Comando), em `INVITE`
   e em `ACCEPT`. Até a regra do MU ser conferida (Verification Required), o limite segue `Guild.MaxMembers = 30`.

10. **Entrada de cada membro e herdeiro.** O JSON da guilda passa a guardar, por membro, cargo e `JoinedUtc` (`GuildSave` versão 2), além
    de aliança e cofre. O arquivo antigo carrega com `JoinedUtc = Created` para todos, na ordem em que estão no arquivo. Dois usos:
    - a lista de 25 do cerco (padrão e marcada) recusa quem tem `JoinedUtc ≥ LocksStartUtc` (`castle-siege.md` §3.1–3.2, ADR-0015);
    - quando o líder sai, o herdeiro é o oficial mais antigo; sem oficial, o membro mais antigo; empate pela ordem do arquivo. Hoje é "o
      primeiro do dicionário" (`guilds-and-war.md` Edge Cases): na guilda antiga o resultado é o mesmo, e daqui para frente é estável.

11. **Aliança.** Guardada no JSON das guildas: a principal tem a lista (até 3, ela inclusa); cada outra tem `alliance = principal`.
    - `ALLY INVITE` e `ALLY KICK` só pelo líder da principal; `ALLY ACCEPT`, `ALLY DECLINE` e `ALLY LEAVE` pelo líder da convidada ou
      da aliada.
    - `ALLY ACCEPT` confere de novo: aliança com menos de 3, convidada sem aliança, e as duas sem guerra por abates entre si nem declaração
      pendente. O `Realm` também recusa `WAR` entre aliadas (`guilds-and-war.md` §3.6).
    - `ALLY LEAVE` da principal desfaz a aliança inteira; a principal dissolvida (Decisão 7) também.
    - Toda mudança grava num lote só as guildas afetadas e manda o `GuildView` de **todas** as guildas da aliança (a lista mudou para
      todas).

12. **Travas da semana do cerco.**
    - **Conjunto.** No mesmo passo e no mesmo lote em que grava `Announced = true` (ADR-0013, inclusive o anúncio atrasado ao ligar), o
      `Realm` calcula o conjunto travado: a dona, as aliadas dela e as guildas das alianças atacantes, como estão naquele instante. Ele vai
      em `realm:siege:<WeekKey>` como `LockedGuilds[]` e `LocksStartUtc`.
    - **Recusa.** Com `SiegeCalendar.LocksActive(agora)` e a guilda no conjunto, o `Realm` recusa `LEAVE`, `KICK`, `DISBAND`, toda
      operação de aliança em que **qualquer uma** das duas guildas está no conjunto, e `DELETE` de personagem que é membro (seria um `LEAVE`
      disfarçado). Texto, igual ao GDD: `ERR bloqueado na semana do cerco`.
    - `INVITE` e `ACCEPT` continuam livres (o GDD não trava); a Decisão 10 tira os novos da lista de 25.

13. **Guerra por abates.**
    - Declarar, aceitar e recusar passam pelo `Realm`, que guarda `WarState` (as duas guildas, placar, fim) e o prazo de 120 s da
      declaração. Os prazos usam o tempo de jogo do `Realm` (segundos somados pelo laço dele, ADR-0013 Decisão 6). Continua só em memória.
    - Mudança de guerra sai como `WarUpdate(A, B, ScoreA, ScoreB, RemainingSeconds, Active)` para todos os `World`. O `World` usa o
      `WarUpdate` para saber quem é inimigo de guerra (abate sem PK, `CountWarKill`).
    - A cada abate entre inimigos de guerra, fora da área segura, o `World` do matador manda `AddWarPointsRequest(Victim)`. O `Realm` tira
      a guilda do matador da sessão e a da vítima do seu próprio registro, confere que a guerra ainda vale entre as duas e soma. O `World` 0
      (cerco) **never** manda `AddWarPointsRequest` (ADR-0015 `IPvpRules`).
    - No fim, o `Realm` grava vitória, derrota ou empate nas duas guildas num lote `{A, B}` e manda o `GuildView` das duas, o
      `WarUpdate(Active = false)`, o `@EV WAREND` e o `RealmNotice`. Guilda dissolvida no meio encerra a guerra sem resultado.

14. **Ranking.**
    - O `Realm` tem o único `Ranking`. O `World` manda `RankingSubmit(RankingRow)` ao subir de nível, ao renascer, ao mudar Comando ou
      Ascensão, no save e antes de uma consulta; não a cada ponto de experiência (a experiência só desempata e segue no save).
      `RankingRow` é um record imutável; o `Realm` monta o `RankingEntry` dele a partir do record e nunca guarda o objeto recebido.
    - `RANKING`, `RANKING <classe>` e `RANKING GUILDAS` viram `RankingQuery(Kind, Class?)`; o `Realm` responde com `SessionLines` (top 10 e
      a posição do herói). Como a fila é FIFO, o `RankingSubmit` mandado antes chega antes.
    - A pontuação de guilda (`Σ membros + 1 000 × vitórias`) é calculada no `Realm`, que tem os dois lados.
    - Gravação: `RankingItem` quando `Dirty`, no máximo a cada 60 s, e no desligamento.

15. **Apagar personagem.** O `Realm` trata `DELETE` (ADR-0011, lote `{conta, Delete herói, …}`). Ele recusa apagar o líder de uma guilda
    (como hoje) e o membro de uma guilda travada (Decisão 12); nos outros casos, tira o membro da guilda e do ranking no mesmo lote
    `{conta, Delete herói, guilda, ranking}`.

16. **Gravação e versão.** Toda mudança de guilda gera `GuildItem` com versão nova. O `Realm` guarda, por chave `guild:<nome>`, a última
    versão usada, **inclusive depois da dissolução** (a do `DeleteItem`). A guilda fundada de novo com o mesmo nome continua de
    `última + 1`; sem isso, o gravador pularia todos os saves dela. Como o `Realm` é o único dono e reserva o nome em memória, fundar usa
    `Upsert`, sem `Insert` novo no ADR-0011. O `GuildSnapshot` do `GuildItem` leva o JSON completo, com cofre. O `Realm` nunca chama o
    repositório direto.

17. **Respostas na ordem por sessão** (ADR-0004; pedido do ADR-0017). Enquanto uma sessão tem um pedido esperando o `Realm` (guilda,
    cofre, chat de guilda, ranking, login, baú), o `World` **must** guardar as linhas seguintes daquela sessão, inclusive `PING`, numa fila
    da sessão, e só tratá-las depois de mandar ao cliente a resposta do `Realm`. Assim o cliente continua casando cada resposta sem `@`
    com o comando mais antigo. A fila da sessão tem o mesmo limite de linhas por segundo de hoje.

18. **Linhas novas para o cliente** (formato usado pelo ADR-0017, Decisão 12):
    - `@GUILD nome|cargo|membro;cargo;online;canal|…`: o campo `canal` entra no fim de cada membro (0 = offline); cliente antigo lê os
      três primeiros. `@GUILD NONE` fica.
    - `@ALLY principal|g1,g2,g3` e `@ALLY NONE`: a aliança da guilda do herói, mandada junto com o `@GUILD` quando muda.
    - `@GUILD VAULT <saldo>`: resposta de `GUILD VAULT` e aviso depois de depósito ou saque, para os membros online.
    - `@EV ALLYINVITE;<guilda>;<líder>`: convite de aliança ao líder convidado.
    - Chat de aliança: o cliente manda `ASAY <texto>`; o servidor entrega `@EV CHAT;alliance;<herói>;<texto>`.

### Architecture Diagram

```
World (canal N) ──GuildCommand · GuildGold/Commit/Cancel · GoldRescue · GuildChat · AddWarPoints · RankingSubmit · RankingQuery · PresenceUpdate──▶ fila do Realm
                                                                                                                                                   │
Realm: guildas · alianças · cofres (reservas por OpId) · convites · WarState · Ranking · travas (SiegeCalendar + realm:siege:<semana>)             │
   │  1º GuildView / GuildRemoved / WarUpdate / CastleTaxUpdate  (todos os World)                                                                   │
   │  2º SessionLines / GoldDone / GoldRefused / GoldGranted  (World das sessões) · RealmNotice (todos)                                             │
   └──SaveBatch {guilda, herói} · {guilda, guilda…} · {A, B} · {Delete guilda, aliadas, realm:cerco} · {conta, Delete herói, guilda, ranking} · {ranking}──▶ PersistenceWriter
World: GuildDirectory (só leitura) → CanAttackPlayer, CountWarKill, nome da guilda no snapshot · herói GoldPending não grava nem viaja
```

### Key Interfaces

```csharp
#nullable enable
using System;
using System.Collections.Generic;
using Kezor.Core.Characters;

namespace Kezor.Core.Server.Realm
{
    public enum GuildOp { Invite, Accept, Decline, Leave, Kick, Promote, Demote, Disband, Info, War, WarAccept, WarDecline, WarInfo,
                          AllyInvite, AllyAccept, AllyDecline, AllyLeave, AllyKick, VaultInfo }
    public enum GoldKind { Create, Deposit, Withdraw }
    public enum ChatScope { Guild, Alliance }
    public enum RankingKind { Heroes, Class, Guilds }

    // Pedidos (o nome do herói sai do registro de sessões do Realm, nunca do pedido).
    public sealed record GuildCommandRequest(int Channel, int SessionId, GuildOp Op, string? Arg) : RealmRequest(Channel, SessionId);
    public sealed record GuildGoldRequest(int Channel, int SessionId, long OpId, GoldKind Kind, long Gold, string? Name, CharacterSnapshot? Hero) : RealmRequest(Channel, SessionId);
    public sealed record GuildGoldCommit(int Channel, int SessionId, long OpId, CharacterSnapshot Hero) : RealmRequest(Channel, SessionId);   // casado por (Channel, OpId)
    public sealed record GuildGoldCancel(int Channel, int SessionId, long OpId) : RealmRequest(Channel, SessionId);
    public sealed record GoldRescue(int Channel, long OpId, CharacterSnapshot IfApplied, CharacterSnapshot IfNotApplied) : RealmRequest(Channel, 0);
    public sealed record GuildChatRequest(int Channel, int SessionId, ChatScope Scope, string Text) : RealmRequest(Channel, SessionId);
    public sealed record AddWarPointsRequest(int Channel, int SessionId, string Victim) : RealmRequest(Channel, SessionId);
    public sealed record RankingRow(string Name, CharacterClass Class, int Level, int Rebirths, int Ascension, long Experience, int Command);
    public sealed record RankingSubmit(int Channel, int SessionId, RankingRow Row) : RealmRequest(Channel, SessionId);
    public sealed record RankingQuery(int Channel, int SessionId, RankingKind Kind, CharacterClass? Class) : RealmRequest(Channel, SessionId);

    // Respostas e linhas (para o World que tem as sessões).
    public sealed record SessionLines(IReadOnlyList<int> SessionIds, IReadOnlyList<string> Lines) : RealmReply(0);
    public sealed record GoldDone(int SessionId, long OpId) : RealmReply(SessionId);                         // solta o herói
    public sealed record GoldRefused(int SessionId, long OpId, string Reason) : RealmReply(SessionId);       // devolve o ouro e solta
    public sealed record GoldGranted(int SessionId, long OpId, long Gold) : RealmReply(SessionId);           // saque reservado

    // Para todos os World.
    public sealed record GuildMember(string Name, GuildRank Rank);
    public sealed record GuildView(string Name, string Leader, IReadOnlyList<GuildMember> Members, string? Alliance,
                                   IReadOnlyList<string> AllianceGuilds, int Wins, int Losses, int Draws, long Version) : RealmReply(0);
    public sealed record GuildRemoved(string Name) : RealmReply(0);
    public sealed record WarUpdate(string GuildA, string GuildB, int ScoreA, int ScoreB, double RemainingSeconds, bool Active) : RealmReply(0);
    public sealed record CastleTaxUpdate(string? OwnerGuild, int RatePercent) : RealmReply(0);              // título da dona e taxa 0–10
    public sealed record RealmNotice(string Line) : RealmReply(0);

    // No World: só leitura, atualizado na thread do World. Compara guildas por Name (OrdinalIgnoreCase).
    public interface IGuildDirectory
    {
        GuildView? GuildOf(string hero);
        GuildView? Get(string guild);
        bool SameSide(string heroA, string heroB);   // mesma guilda ou aliadas (fogo amigo)
        bool AtWar(string heroA, string heroB);      // WarUpdate ativo entre as guildas dos dois
        CastleTaxUpdate Castle { get; }
    }
}
```

`GuildSnapshot(string Name, string Json, long Version)` (ADR-0010) fica só para o `GuildItem` do ADR-0011; ele não herda mais de
`RealmReply` e não vai aos `World`. Igualdade de record em `GuildView` compara as listas por referência: **must not** ser usada.

### Implementation Guidelines
- O `World` **must never** guardar ou mudar `Guild`; ele só lê o `IGuildDirectory`.
- O `World` **must** checar no tick só o que depende do mapa e do herói (Hadrik a 6,5 m, nível, ouro, área segura, chat). Toda regra de
  cargo, limite, aliança, trava e guerra **must** rodar no `Realm`.
- Operação de ouro com o `Realm` **must** seguir a Decisão 6. Herói `GoldPending` **must not** entrar em save periódico, portal, troca de
  canal, `SELECT`, troca, loja, baú nem em outro pedido de ouro.
- O laço de falha do `World` **must** mandar `GoldRescue` para cada herói pendente, gravar os outros como manda o ADR-0010 e só então
  mandar `WorldStopped`.
- O `Realm` **must** mandar as cópias (`GuildView` etc.) antes das `SessionLines` do mesmo passo (Decisão 5).
- `AddWarPointsRequest` **must** ser conferido no `Realm` contra o `WarState`; o `World` não soma ponto.
- O conjunto travado **must** ser gravado no mesmo lote do `Announced = true`.
- O `Realm` **must** manter a última versão de `guild:<nome>` depois da dissolução (Decisão 16).
- `GuildSave` **must** ler a versão 1 (sem `JoinedUtc`, sem aliança, sem cofre) e gravar a versão 2.
- Records novos no Core **must** usar o polyfill `IsExternalInit` do ADR-0010.
- Teste de concorrência: dois `World` em threads de verdade, sem `lock` no `Realm` (o ator dispensa).

## Alternatives Considered

### Alternative 1: Cada `World` com a sua cópia mutável, mandando mudanças aos outros
- **Description**: como hoje, cada `GameServer` muda a guilda e espalha a mudança.
- **Pros**: comandos respondem sem ida e volta.
- **Cons**: dois líderes em canais diferentes mudando a mesma guilda no mesmo tick geram conflito sem dono; o cofre duplica.
- **Rejection Reason**: quebra TR-guilds-002 e TR-guilds-003 e contraria o ADR-0010 (um dono por objeto).

### Alternative 2: Banco como dono, com trava de linha por comando
- **Description**: cada comando abre transação na linha da guilda.
- **Pros**: funciona até com vários processos.
- **Cons**: I/O dentro do comando, SQLite não tem trava de linha, o `World` teria de esperar o banco; contraria o ADR-0011 (um gravador).
- **Rejection Reason**: DEC-1 já fixou um processo; o ator do `Realm` resolve sem I/O no caminho.

### Alternative 3: Empurrar o `GuildSnapshot` (JSON) aos `World`, como o ADR-0010 previa
- **Description**: o `World` desserializa o JSON da guilda a cada mudança.
- **Pros**: um tipo a menos.
- **Cons**: leva o saldo do cofre a todos; cada `World` desserializa na thread do tick; mistura o formato gravado com o que o combate lê.
- **Rejection Reason**: `GuildView` tipado é menor, imutável e sem dado que o `World` não precisa.

### Alternative 4: Ticket de ouro gravado no JSON do herói
- **Description**: o herói grava o último `OpId` aplicado; ao cair um `World`, o `Realm` lê o herói (`LoadRequest`) e decide pelo ticket.
- **Pros**: o `World` que cai pode gravar o herói como os outros.
- **Cons**: muda o formato do herói; o depósito recusado com o `World` já caído perde o ouro, porque o herói foi gravado sem ele.
- **Rejection Reason**: o `GoldRescue` com as duas versões deixa o `Realm`, que já decidiu, gravar a certa, sem campo novo no herói.

## Consequences

### Positive
- Uma guilda, um ranking, um placar de guerra, em qualquer canal.
- `GuildOf` vira busca em dicionário; a checagem de fogo amigo fica O(1).
- Ouro do cofre e do herói sempre no mesmo lote; recusa devolve sem gravar; queda de `World` resolvida pelo `Realm`.
- O herdeiro do líder e a lista de 25 do cerco passam a ter regra estável (`JoinedUtc`).

### Negative
- Todo comando de guilda tem ida e volta pela fila (1 a 2 ticks, até ~66 ms). O jogador não percebe num comando de texto.
- `GameServer.Guild.cs`, `GameServer.War.cs` e a parte de ranking saem do `GameServer` para o `Realm`: refatoração grande.
- Herói `GoldPending` fica até 1 tick sem poder viajar, trocar ou comprar.
- O desligamento ganha uma ordem fixa entre listeners, `World`, `Realm` e gravador.

## Risks
- **`GuildView` atrasado num `World` durante um abate:** o `World` pode tratar como inimigo de guerra quem acabou de sair. O `Realm`
  confere e não soma o ponto. O abate sem PK naquele tick fica como está (defasagem aceita pelo ADR-0010).
- **Exceção dentro do laço de falha ao montar o `GoldRescue`:** o herói não é gravado e a operação fica aberta. Mitigação: o `Realm`, ao
  receber `WorldStopped(N)` com operações daquele canal ainda abertas, desfaz as reservas de saque e não credita depósitos sem resposta;
  o herói fica com o último save (antes da operação). Log de erro.
- **Ranking grande:** `RankingItem` grava a lista inteira. Com 10 000 heróis, ~500 KB a cada 60 s no máximo; dentro do orçamento do
  gravador. Se crescer, vira linha por herói (fora deste ADR).

## Open Questions
- Depositar e sacar exigem estar perto do Hadrik? O GDD não diz. Proposta: sim, como fundar (o Hadrik é o NPC da guilda e é isento de
  imposto).

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| guilds-and-war.md | §3.1–3.2: fundar, cargos, convites, herdeiro, líder não apaga o personagem | Decisões 4, 6, 8, 10, 15 (TR-guilds-001) |
| guilds-and-war.md | Membros em canais diferentes, `INFO`, `/g`, avisos | Decisões 1, 2, 5 (TR-guilds-002) |
| guilds-and-war.md | §3.3: guerra por abates em todos os mapas | Decisão 13 |
| guilds-and-war.md | §3.6–3.7: aliança de até 3, chat de aliança, cofre, saque do líder até 50 000 000 | Decisões 5, 6, 7, 11 (TR-guilds-003) |
| guilds-and-war.md | §3.6: travas da semana do cerco; guerra contra aliada exige sair | Decisões 11 e 12 (TR-guilds-004) |
| castle-siege.md | §3.1–3.2: travas, novos fora da lista de 25, dona dissolvida perde o castelo | Decisões 7, 10, 12 |
| castle-siege.md | §3.7: imposto no cofre, sem imposto na batalha | Decisão 6 (`CastleTaxUpdate`, `TaxCreditRequest` sempre aceito) |
| social-economy.md | §3.4: ranking único, persistido, apagado sai | Decisões 14 e 15 (TR-economy-004) |

## Performance Implications
- **CPU**: o `Realm` trata dezenas de pedidos de guilda por segundo no pico; cada um é O(membros). `GuildView` sai só quando muda.
  `RankingSubmit` sai por nível, não por monstro.
- **Memória**: `GuildDirectory` em cada `World`: ~100 bytes por membro; 1 000 guildas × 30 membros ≈ 3 MB por `World`. Como o mesmo
  `GuildView` vai a todos, a memória é compartilhada.
- **Rede**: nada novo por tick; `@GUILD` só ao pedir e ao mudar.
- **Load Time**: o `Realm` carrega todas as guildas e o ranking uma vez ao ligar (`LoadAllGuilds`, `LoadRanking`).

## Migration Plan
1. `GuildDirectory` no `GameServer` atual, alimentado pelas guildas locais; `GuildOf` deixa de usar `FirstOrDefault`; comparação por `Name`.
2. `GuildSave` versão 2 (`JoinedUtc`, aliança, cofre), lendo a versão 1.
3. Comandos de guilda viram `GuildCommandRequest`; `GuildView`, `SessionLines`; o `Realm` passa a ter as guildas.
4. Ranking no `Realm` (`RankingRow`, `RankingSubmit`, `RankingQuery`), depois das guildas, porque o ranking de guildas lê as guildas.
5. Guerra no `Realm` (`WarUpdate`, `AddWarPointsRequest`).
6. Fundar, depositar e sacar com a Decisão 6, incluindo `GoldRescue` no laço de falha e a ordem de desligamento.
7. Aliança e chat de aliança.
8. Travas da semana e `CastleTaxUpdate` (dependem do ADR-0013 e do ADR-0015).
Depois do passo 4, nenhum `World` tem guilda ou ranking local; o `WorldOptions.LocalRankingAndGuilds` do ADR-0015 existe só até lá.

## Validation Criteria
- EditMode: dois `World` (Canal 1 e 2); líder no 1 convida herói no 2; o herói recebe `@EV GINVITE`, aceita; `INFO` no 1 mostra "Canal 2"
  e o `@GUILD` chega aos membros dos dois canais.
- EditMode: os dois `World` recebem o mesmo `GuildView` (mesma `Version`) depois de um `PROMOTE`, antes da linha de resposta.
- EditMode: convite some quando o convidado sai do jogo e continua quando ele troca de canal.
- EditMode: com o líder no nível que dá limite 30, o 31º `ACCEPT` é recusado mesmo com o convite feito antes.
- EditMode: depositar 1 000 com a guilda dissolvida no mesmo tick devolve o ouro e não grava nada.
- EditMode: depositar 1 000 gera um só `SaveBatch` com `{guilda, herói}`; o herói pendente não entra no save periódico nem passa pelo portal.
- EditMode: fundar o mesmo nome em dois canais no mesmo tick cria só uma guilda e devolve o ouro do outro.
- EditMode: dissolver "Lobo" e fundar "Lobo" de novo; reiniciar; a guilda nova existe com os membros novos.
- EditMode: `DISBAND` com saldo > 0 é recusado; com saldo 0, a dona dissolvida grava `realm:cerco` com dona nula e manda `CastleTaxUpdate(null, 0)`.
- EditMode: `World` 1 cai com depósito pendente (aceito e recusado) e entre `GoldGranted` e commit: o herói gravado e o cofre batem nos três casos.
- EditMode: abate no Canal 2 soma na guerra declarada no Canal 1; abate no `World` 0 não soma; a guerra termina pelo tempo de jogo do `Realm`.
- EditMode: `ALLY ACCEPT` entre guildas em guerra é recusado; 4ª guilda na aliança é recusada; `ALLY LEAVE` da principal desfaz a aliança
  e manda `GuildView` das três.
- EditMode: com `FakeClock` na quinta 12:01, `LEAVE`, `ALLY LEAVE` e `DELETE` de membro de uma guilda atacante são recusados com
  "bloqueado na semana do cerco"; de uma guilda fora do conjunto, aceitos; o conjunto sobrevive a reinício.
- EditMode: herói que entrou na quinta 13:00 não entra na lista padrão nem na marcada.
- EditMode: carregar um `guilds/<nome>.json` da versão 1 dá `JoinedUtc = Created` e grava a versão 2; o líder sai e o oficial mais antigo
  vira líder.
- EditMode: `RANKING GUILDAS` soma membros dos dois canais; apagar personagem tira do ranking e da guilda no mesmo lote; o líder não apaga.
- EditMode: `TaxCreditRequest` chegando na fase `Battle` é aceito como dreno (cofre não muda, herói gravado, log).
- Conservação: 10 000 depósitos, saques e quedas de `World` aleatórios em dois canais mantêm `Σ ouro dos heróis + Σ cofres + dreno` igual.

## Related
- ADR-0010 (o `GuildView` substitui o `GuildSnapshot` como cópia empurrada; `RankingSubmit` com `RankingRow`; formatos de pedido fechados aqui)
- ADR-0011 (`GuildItem`, `RankingItem`, lotes, versão contínua de `guild:<nome>`)
- ADR-0012 (`WorldStopped`), ADR-0013 (`LocksActive`, `LockedGuilds` em `realm:siege`), ADR-0015 (`PresenceUpdate`, listas de 25, imposto na batalha)
- GDDs: `guilds-and-war.md`, `castle-siege.md`, `social-economy.md`
