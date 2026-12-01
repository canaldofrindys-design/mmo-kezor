# TD-ADR: ADR-0016 Guildas, alianças, cofre e ranking compartilhados

**Revisor:** technical-director · **Data:** 2026-11-29 · **Veredito: CONCERNS**

A direção está certa. O `Realm` como único dono, o `GuildView` tipado sem o cofre e a regra "o `World` tira o ouro, o `Realm` grava
`{guilda, herói}`" encaixam no ADR-0010 e no ADR-0011. O tamanho serve para um desenvolvedor. Os bloqueios estão em quatro pontos:

- o ouro quando um `World` cai sozinho;
- uma contradição com o ADR-0015 sobre o imposto;
- a versão da guilda recriada com o mesmo nome;
- vários casos de borda do GDD sem regra: entrega de linhas a outros canais, dona que se dissolve, cofre na dissolução, aliança contra guerra, travas.

Lido: ADR-0016; ADR-0010, 0011, 0013 e 0015; `architecture.md`; `guilds-and-war.md`, `castle-siege.md` e `social-economy.md`; `Guilds.cs`,
`GameServer.Guild.cs`, `GameServer.War.cs` e `Ranking.cs`, mais as chamadas em `GameServer.cs`.

---

## Blocking findings

### B1. Decisão 5: o ouro duplica ou some quando um `World` cai sozinho
O ADR diz: "como `Realm` e `World` estão no mesmo processo, a resposta só falta se o processo cai". Isso não vale:

- o ADR-0010 para **só aquele `World`** quando há exceção no `Tick` e grava todos os heróis dele;
- o ADR-0015 descarta o `World` 0 às 21:15;
- o ADR-0011 descarta a resposta mandada a um `World` que já parou.

Casos concretos:
- **Saque:** o `World` soma o ouro e cai antes de mandar o `GuildWithdrawCommit`. O laço de falha grava o herói com o ouro. A reserva vence
  em 10 s e volta ao cofre. O ouro existe duas vezes.
- **Depósito:** o herói `RealmPending` está sem o ouro e o `World` cai. O laço de falha grava o herói assim (o ADR-0010 manda gravar
  "todos"), mas o `Realm` recusa (guilda sumiu). O ouro some.
- **Desconexão com `RealmPending`:** o ADR não diz o que acontece depois da espera de 5 s.

**Correção** (texto para a Decisão 5):
> Cada operação de ouro tem um `Ticket` dado pelo `World`. O `World` grava no JSON do herói o último ticket aplicado
> (`guildGoldTicket`). O `World` que para manda `WorldStopped(N)` (o mesmo do ADR-0015). Para cada ticket aberto daquele `World`, o
> `Realm` lê o herói por `LoadRequest`, que devolve o pendente (ADR-0011 Decisão 8):
> - ticket presente no herói: a operação vale. O depósito é aceito se a guilda existe; se não existe, o ouro é perdido e vai ao log.
>   O saque é confirmado.
> - ticket ausente: a operação é desfeita. O depósito não grava nada; a reserva do saque volta ao cofre.
>
> A reserva do saque **never** vence por tempo enquanto o `World` está vivo. Herói com ticket aberto **must not** passar pelo portal do
> cerco, trocar de `World` nem fazer o save final; a desconexão espera a resposta sem prazo, porque um `World` vivo sempre recebe a resposta.

Com isso, o teste de conservação precisa incluir: "`World` 1 cai entre `Granted` e `Commit`" e "`World` 1 cai com depósito pendente".

### B2. O imposto contradiz o ADR-0015 e não tem fonte da taxa
- A Decisão 5 diz: "`TaxCreditRequest` … o `Realm` **must** sempre aceitar". O ADR-0015 diz o contrário na Decisão 8: "o `Realm` recusa
  `TaxCreditRequest` enquanto a fase for `Battle`". Uma recusa sem devolução faz o herói pagar o imposto sem o cofre receber. Uma recusa
  com devolução não tem mensagem definida.
- "O `World` só cobra imposto quando o `GuildView` diz que existe dona": o `GuildView` só tem `CastleOwner`, sem a **taxa** (0–10 %,
  `castle-siege.md` §3.7). Nenhum ADR diz como a taxa chega aos `World`.

**Correção:** uma regra só, nos dois ADRs.
> O `World` cobra com a taxa do último `CastleTaxUpdate(OwnerGuild?, Rate)`, que o `Realm` manda a todos ao ligar, ao mudar a taxa, na
> fase `Battle` (taxa 0), no fim do cerco e quando a dona se dissolve. O `Realm` sempre aceita o `TaxCreditRequest` que chega. Se a guilda
> não é mais a dona ou sumiu, ou se a fase é `Battle`, o ouro é perdido e vai ao log. Ele nunca é devolvido.

Editar o ADR-0015 na Decisão 8 (veja Cross-ADR edits).

### B3. Versão da guilda depois de `Delete`, e `Insert` de guilda que não existe
- O gravador do ADR-0011 guarda a última versão por chave enquanto o processo vive e pula `Version ≤ última`. Exemplo: a guilda "Lobo"
  vai até a v40, é dissolvida (`DeleteItem("guild:lobo", 41)`) e é fundada de novo com o mesmo nome. Se a guilda nova começa em v1,
  **todos os saves dela são pulados** até o próximo reinício, e ela some ao reiniciar.
- A Decisão 5 diz "fundar: `Insert` da guilda", mas o `IUnitOfWork` do ADR-0011 só tem `Upsert(GuildItem)`.

**Correção:**
> O `Realm` guarda um contador de versão por chave `guild:<nome>` que sobrevive à dissolução. A guilda refundada continua de
> `últimaVersão + 1`. O nome é reservado em memória pelo `Realm`, que é o único dono, então fundar usa `Upsert`. Ou então acrescentar
> `Insert(GuildItem)` ao ADR-0011; escolher um dos dois.

Teste: "dissolver e fundar de novo o mesmo nome; reiniciar; a guilda nova existe".

### B4. Não há como entregar linhas a heróis de outros canais
A `GuildReply` vai só à sessão que pediu, e o `ChatDelivery` está definido só para `/g` e `/a`. Hoje o código manda linhas a **outros**
membros:
- `SendGuild`: `@GUILD` a cada membro online, com o cargo dele, depois de cada mudança;
- `@GUILD NONE` e "Você foi expulso" ao expulso;
- `@EV GINVITE` ao convidado;
- `@EV WARINVITE` aos membros da guilda alvo;
- `@EV WAR` com o placar a cada abate;
- `@EV WAREND`;
- os avisos de `GuildSys` ("X entrou na guilda").

Com membros em outro canal, nenhuma dessas linhas tem caminho. A assinatura também diverge: o texto diz
`ChatDelivery(Channel, SessionIds[], Line)` e o código diz `ChatDelivery(int[] SessionIds, string Line)`.

**Correção:**
> Trocar `ChatDelivery` por `SessionLines(int[] SessionIds, string[] Lines) : RealmReply(0)`, mandado só ao `World` dessas sessões e
> **depois** do `GuildView` da mesma mudança (Decisão 4 ampliada a todos os `World` afetados). O `Realm` monta as linhas de `@GUILD` de
> cada membro (cargo e "Canal N"). O formato novo do `@GUILD` vai para o protocolo (ADR-0004) e para o parser do cliente.

O `/g` passa a usar o mesmo record. O limite de 120 caracteres é aplicado no `World` que **manda** o pedido, antes de ir ao `Realm`, e não
no que recebe.

### B5. Dona do castelo que se dissolve, e ouro do cofre na dissolução
- `castle-siege.md` §3.2 e Edge Cases: "uma guilda que se dissolve perde o castelo"; fora da semana do cerco, "o castelo fica sem dono
  até o próximo cerco". O ADR não diz:
  - quem grava `realm:cerco` com a dona nula;
  - em qual lote;
  - que o imposto para;
  - que o título sai.
- A dissolução por `DISBAND`, pelo `LEAVE` do último membro ou pela dissolução da principal da aliança apaga o JSON, **com o saldo do
  cofre**. Nem o GDD nem o ADR dizem o que acontece com esse ouro. O critério "Σ ouro dos heróis + Σ cofres igual" quebra no primeiro
  `DISBAND`.

**Correção** (Decisão 10, ou uma Decisão nova sobre dissolver):
> Dissolver a dona grava o lote `{Delete guilda, realm:cerco (dona = null), guildas da aliança}`, manda `GuildRemoved`, `CastleTaxUpdate(null, 0)`
> e `RealmNotice`. Os níveis de melhoria ficam com o castelo.
>
> O saldo do cofre na dissolução: perguntar a Alex Lima. Proposta: o `DISBAND` é recusado com saldo > 0 ("saque o cofre antes"). Na
> dissolução automática (último membro sai), o saldo vai para quem saiu, no lote `{Delete guilda, herói}`, pela mesma regra de ticket do B1.

O teste de conservação precisa cobrir a dissolução.

### B6. Travas: falta o lote, o registro do conjunto e três buracos
1. **Quando o conjunto é gravado.** O conjunto travado depende das atacantes anunciadas na quinta 12:00 (ADR-0013 `Announced`). O ADR
   diz "calculado quando as travas começam", mas não diz que vai **no mesmo lote** que `Announced = true`, nem o que acontece no anúncio
   atrasado: o ADR-0013 Decisão 5 anuncia na hora se o servidor estava desligado às 12:00.
   **Correção:** "o conjunto é calculado e gravado no mesmo passo e no mesmo lote do anúncio, inclusive no anúncio atrasado; o
   `realm:siege:<WeekKey>` ganha `LockedGuilds[]` e `LocksStartUtc`". Editar o ADR-0013.
2. **Lista marcada.** `castle-siege.md` §3.1: "Convidar membros novos continua livre, mas eles não entram na lista de 25". Isso vale para
   a lista **marcada** pelo líder, não só para a padrão. A Decisão 9 só cita a padrão.
   **Correção:** "marcar na lista um herói com `JoinedUtc ≥ LocksStartUtc` é recusado".
3. **Apagar personagem com as travas ligadas.** Na Decisão 14, apagar um membro "tira o membro da guilda no mesmo lote". Com as travas
   ligadas, isso é um `LEAVE` disfarçado e também tira o herói da lista de 25 e dos seladores.
   **Correção:** "apagar um personagem de uma guilda travada é recusado com as travas ligadas" (ou perguntar a Alex Lima).
4. **Os dois lados da aliança.** "Toda operação de aliança" precisa conferir as **duas** guildas: uma guilda livre não pode convidar nem
   aceitar uma guilda travada.

O texto da recusa também difere do GDD: o ADR usa "Guilda travada até sábado 21:10 (cerco)" e o GDD usa "bloqueado na semana do cerco".
Alinhar um com o outro.

### B7. Aliança: faltam os casos de borda do §3.6
- **Aliar com quem está em guerra.** O GDD diz que uma guilda em guerra contra uma aliada sai da aliança antes. O ADR recusa `WAR` entre
  aliadas, mas não recusa o caminho inverso: `ALLY ACCEPT` entre guildas em guerra, ou com declaração de guerra pendente.
  **Correção:** "`ALLY INVITE` e `ALLY ACCEPT` são recusados se as duas guildas estão em guerra ou com declaração pendente;
  `WARACCEPT` confere de novo a aliança".
- **A principal e a aliança.** Não há regra para:
  - o `ALLY LEAVE` da principal (desfaz a aliança? é recusado?);
  - a principal dissolvida pelo `LEAVE` do último membro (deve seguir a mesma regra do `DISBAND`);
  - a troca do líder da principal pelo herdeiro (continua a mesma aliança).

  **Correção:** "a principal não usa `ALLY LEAVE`. Para desfazer, ela expulsa as outras ou se dissolve. Toda dissolução da principal
  desfaz a aliança no mesmo lote".
- **Limite e exclusividade no `ACCEPT`.** O `ALLY ACCEPT` confere de novo: até 3 guildas e convidada sem outra aliança.
- **`GuildView` de todas as aliadas.** Qualquer mudança de aliança manda o `GuildView` de **todas** as guildas da aliança, porque o
  `SameSide` lê `AllianceGuilds` de cada uma.

### B8. Os tempos da guerra e do saque usam o relógio de parede, contra o ADR-0013
A Decisão 12 diz: "o tempo usa o `IClock` do `Realm`". O `WarUpdate` leva `EndsUtc`, e o saque vence em 10 s com `FakeClock`. O ADR-0013,
na Decisão 1 e nas Implementation Guidelines, diz que duração depois de começar é **tempo de jogo**, e que o `Realm` usa o `Stopwatch`
do laço dele. Com o relógio de parede, um acerto de NTP encurta ou alonga a guerra.

**Correção:**
> `WarState` e o prazo de 120 s usam o tempo de jogo do `Realm`. O `WarUpdate` leva `RemainingSeconds`, que é o que o `@EV WAR` já
> manda. Os testes injetam o tempo do `Realm` (um `Advance` no laço de teste).

Se o B1 for aceito, o prazo de 10 s do saque deixa de existir.

### B9. Os critérios de validação não cobrem metade das decisões
Os 11 critérios que existem são concretos. Mas as Decisões 7, 8, 10, 13 e 14 e a parte de aliança da 11 não têm nenhum teste.
Acrescentar:
- aliança:
  - 4ª guilda recusada;
  - membro de guilda aliada no Canal 2 não consegue atacar a aliada no Canal 1;
  - `/a` chega aos dois canais;
  - principal dissolvida desfaz a aliança num lote;
  - `ALLY ACCEPT` entre guildas em guerra recusado;
  - `WAR` entre aliadas recusado;
- travas:
  - `KICK`, `DISBAND` e `ALLY LEAVE` de guilda travada recusados na quinta 12:01;
  - todos aceitos no sábado 21:10:00;
  - conjunto travado lido de `realm:siege` depois de reiniciar na sexta;
  - anúncio atrasado grava `Announced` e o conjunto no mesmo lote;
  - herói que entrou na sexta não entra na lista marcada;
- limite de membros:
  - líder de nível 150 → limite 15;
  - o 16º `ACCEPT` é recusado;
  - líder que renasce mantém os membros e recusa convites;
- convite:
  - some no logout;
  - continua depois de trocar de canal (ir ao cerco e voltar);
- herdeiro: sem oficial, o membro mais antigo vira líder;
- ranking:
  - `RANKING` no Canal 1 mostra o herói que subiu de nível no Canal 2;
  - `RANKING GUILDAS` soma membros de dois canais;
  - apagar um personagem gera um só lote `{conta, Delete herói, guilda, ranking}`;
  - o ranking sobrevive ao reinício;
- ordem: os dois `World` recebem o `GuildView` antes do `SessionLines` do `ACCEPT`;
- castelo e imposto:
  - dona dissolvida → `realm:cerco` com dona nula no mesmo lote e taxa 0 nos `World`;
  - `TaxCreditRequest` que chega na fase `Battle` não devolve e vai ao log;
- falhas: os casos de `World` caído do B1;
- versão: refundar com o mesmo nome (B3).

---

## Non-blocking findings

1. **`RankingEntry` é classe mutável dentro de record.** `RankingSubmit(..., RankingEntry Entry)` (ADR-0010) passa entre threads um objeto
   que o `Ranking.Update` muda. Isso quebra o "must never passar listas mutáveis" do ADR-0010, e o ADR-0016 ainda acrescenta `Command`.
   Trocar por `record RankingData(Name, Class, Level, Rebirths, AscensionLevel, Experience, Command)`.
2. **O ranking não dispara com `Command` nem com a Ascensão.** A Decisão 13 manda o `RankingSubmit` quando "nível, renascimento, classe,
   experiência" mudam. O `Command`, que o limite da Decisão 8 usa, muda com a distribuição de pontos e não dispara. A fórmula decidida em
   `social-economy.md` §3.4 soma `100 × nível de Ascensão`, que não está no `RankingEntry`. Acrescentar os dois campos à checagem de mudança.
3. **O nível chega por dois caminhos.** O ADR-0015 diz que o nível chega por `PresenceUpdate`, e o ADR-0016 lê o nível do líder no
   `RankingEntry`. Escolher um. Proposta: `RankingSubmit` para nível e Comando, e `PresenceUpdate` só para a presença, ou o
   `PresenceUpdate` sai.
4. **`RankingQuery(Class?)` não pede a lista de guildas.** O código aceita `RANKING GUILDAS` (`GameServer.cs` linha 583). Usar
   `RankingQuery(RankingKind Kind, CharacterClass? Class)`.
5. **A Decisão 14 cita o ADR errado.** O ADR-0012 não trata o `DELETE`; quem o põe no `Realm` é o ADR-0011 ("criar e apagar pelo `Realm`").
   Corrigir a referência. Apagar um herói também tira o convite dele e a vaga dele na lista de 25 (veja B6.3).
6. **Diretório trocado inteiro.** "Trocado inteiro a cada `GuildView`" custa O(todas as guildas × membros) por mudança: 30 000 entradas.
   Trocar só as entradas daquela guilda. O `World` também precisa achar os heróis que mudaram de guilda para mandar `+` deles no próximo
   snapshot (ADR-0014, critério "mudar a guilda → `+`").
7. **`World` novo.** O `World` 0 criado às 20:59, ou um `World` que se registra depois, recebe todas as `GuildView`, as `WarUpdate`
   ativas e o `CastleTaxUpdate` antes do primeiro `Admit`. Dizer isso no texto, porque hoje só diz "ao ligar".
8. **`JoinedUtc` e `Created` vêm do `IClock`.** É o que o ADR-0013 manda no passo 3 da migração. O `GuildSave` v2 lista os campos novos:
   `joined` por membro, `vault`, `alliance`, `allianceGuilds`.
9. **Comandos de texto.** A Decisão 3 cita `VAULT (saldo)`, mas falta a sintaxe de depósito e saque (`GUILD VAULT IN <n>` / `OUT <n>`?),
   do `/a` e do `GUILD ALLY …`, mais o texto de ajuda do `GameServer.cs` linha 244. Fechar a sintaxe aqui ou no GDD.
10. **Imposto gera muita gravação.** Cada compra com imposto grava o JSON inteiro da guilda (membros incluídos). Lotes
    `{guilda, heróiA}` e `{guilda, heróiB}` não se juntam (ADR-0011 Decisão 6). Registrar o volume em Performance. Se pesar, guardar o
    cofre numa chave própria `vault:<guilda>`.
11. **O que fica fora deste ADR.** Dizer de forma explícita, com o dono de cada item:
    - inscrição (líder 200+, 20 membros, uma aliada, só a principal);
    - Insígnias e classificação;
    - marcação da lista e dos seladores;
    - melhorias pagas pelo cofre (`{guilda, realm:cerco}`, ADR-0011).

    Hoje nenhum ADR é dono dos comandos do Capitão da Fortaleza.
12. **Selador rebaixado.** `DEMOTE` continua livre com as travas ligadas. Um oficial marcado como selador e depois rebaixado deixa de ser
    selador válido. Regra proposta: o `DEMOTE` tira o herói dos seladores.
13. **O conjunto travado inclui as aliadas da dona.** O GDD §3.1 diz "as guildas da dona e das alianças atacantes". A leitura do ADR
    (a dona mais as aliadas dela) bate com o §3.4 ("lado defensor = dona + aliadas"). Pedir a Alex Lima que confirme a frase do GDD.
    Dizer também o caso sem atacantes: só a aliança da dona fica travada.
14. **Versão da `GuildView`.** O `GuildView.Version` não serve para nada no `World`, porque a fila é FIFO. Ou o texto diz que o `World`
    descarta versão menor, ou o campo sai.
15. **Enables / Blocks.** O ADR "Blocks abrir o 2º canal", mas o passo 1 da migração (`GuildDirectory` local) já serve a um canal.
    Está certo; só falta dizer quais passos bloqueiam o 2º canal: do 3 ao 6.
16. **GDD.** Pedir a atualização do Edge Case "Herdeiro do líder: ordem do dicionário" de `guilds-and-war.md` quando o ADR for aceito.
    A regra passa a ser por `JoinedUtc`.

---

## Required cross-ADR edits

### ADR-0010 (`adr-0010-realm-e-canais.md`)
- Key Interfaces: trocar
  `// Cópia de leitura que o Realm empurra para os World quando muda (guilda, aliança, dona do cerco). Defasagem: até 1 tick.`
  `public sealed record GuildSnapshot(string Name, string Json, long Version) : RealmReply(0);`
  por uma referência ao `GuildView`/`GuildRemoved` do ADR-0016. O `GuildSnapshot` deixa de herdar de `RealmReply` e fica só no `GuildItem`.
- `// guildas: GuildCommandRequest / AddWarPointsRequest — formato fechado no ADR de guildas compartilhadas` → "formato no ADR-0016".
- `public sealed record RankingSubmit(int Channel, int SessionId, RankingEntry Entry)` → record imutável (non-blocking 1).
- Comentário do `TaxCreditRequest`: "o Realm credita o cofre e grava {guilda, herói} num lote" → acrescentar "sempre aceito; dona
  sumida ou fase `Battle` = dreno com log" (B2).
- Implementation Guidelines: "**Guildas no tick:** o `World` **must** ler guilda e aliança só da cópia (`GuildSnapshot`) que o `Realm`
  empurra" → "do `IGuildDirectory`, montado com `GuildView` (ADR-0016)".
- Implementation Guidelines, falha de `World`: "gerar o `SaveBatch` de todos os heróis dele" → acrescentar "e mandar
  `WorldStopped(N)`; operações de ouro abertas se resolvem pelo ticket (ADR-0016)" (B1).
- Related: acrescentar "Records ajustados pelo ADR-0016".

### ADR-0011 (`adr-0011-persistencia-sqlite-mysql.md`)
- "O `GuildSnapshot` continua sendo também a cópia que o `Realm` empurra aos `World`." → apagar; "a cópia empurrada é o `GuildView`
  (ADR-0016)".
- Guideline de lotes: "apagar personagem `{conta, Delete herói, guilda}`" → `{conta, Delete herói, guilda, ranking}`. Acrescentar:
  - fundar `{guilda, herói}`;
  - aliança `{guilda, guilda…}`;
  - fim de guerra `{A, B}`;
  - dissolver a dona `{Delete guilda, realm:cerco, aliadas}`.
- `IUnitOfWork`: acrescentar `Insert(GuildItem)` **ou** registrar a regra de versão contínua depois de `Delete` (B3).
- Decisão 2: "as travas semanais" em `realm_state` → dizer a chave: `realm:siege:<WeekKey>.LockedGuilds`.

### ADR-0013 (`adr-0013-relogio-e-agenda.md`)
- `// realm_state "realm:siege:<WeekKey>" (ADR-0011): Announced + Battle` → acrescentar `LockedGuilds[]` e `LocksStartUtc`, gravados no
  mesmo lote do `Announced = true`, inclusive no anúncio atrasado da Decisão 5 (B6.1).

### ADR-0015 (`adr-0015-instancia-do-cerco.md`)
- Decisão 8: "Imposto fica 0 em todos os `World` e o `Realm` recusa `TaxCreditRequest` enquanto a fase for `Battle`." → "o `Realm`
  manda `CastleTaxUpdate(rate 0)`; um `TaxCreditRequest` que chega na fase `Battle` é aceito como dreno, com log, sem devolver" (B2).
- Decisão 9: "manda o `GuildSnapshot` novo aos `World` (título e estandarte da dona)" → "manda o `GuildView` da dona antiga e da nova
  (`CastleOwner`) e o `CastleTaxUpdate`".
- Decisão 3: "os 25 de maior nível da aliança online agora, que já eram membros antes de quinta 12:00" → "com `JoinedUtc <
  LocksStartUtc` (ADR-0016)". Acrescentar: "a lista marcada recusa o mesmo herói" (B6.2).
- Decisão 4: "O nível do herói chega por `PresenceUpdate`" → alinhar com a fonte escolhida (non-blocking 3).
- `WorldOptions(..., bool LocalRankingAndGuilds, ...)`: depois do ADR-0016 nenhum `World` tem guilda nem ranking local. Marcar o campo
  como só da migração, ou tirar.

### architecture.md
- Data Flow §2: "o `Realm` empurra cópias (`GuildSnapshot`) de volta" → "`GuildView`, `WarUpdate`, `SessionLines`".
- Data Flow §3: "Guildas e ranking: salvos quando mudam e no desligamento." → "guilda quando muda; ranking quando `Dirty`, no máximo a
  cada 60 s, e no desligamento (ADR-0016)".
- API Boundaries:
  - `public sealed record AddWarPointsRequest(int Channel, int SessionId, string Guild, int Points)` → a forma do ADR-0016;
  - `public sealed record GuildCommandRequest(int Channel, int SessionId, string Command, string[] Args)` → `GuildCommandRequest(...,
    GuildOp Op, string? Arg)`;
  - `RankingSubmit(... RankingEntry Entry)` → o record imutável.
- Tabela de módulos, linha do `Realm`: "`Login`, `Logout`, `SessionOf(account)`, `Guilds`, `Ranking`, `Siege`" → pedidos e respostas por
  fila, sem acesso direto.
- Traceability:
  - "| TR-guilds-002, TR-guilds-003, TR-guilds-004 | — | ❌ GAP → ADR 7 |" → "ADR-0016 (Proposed)";
  - "| TR-inventory-002, TR-inventory-003, TR-economy-004 | — | ❌ GAP → ADR 1 |" → TR-economy-004 coberto por ADR-0010 + ADR-0016;
  - TR-guilds-001 (hoje só no genérico ADR-0001/0002/0003) → acrescentar ADR-0016.
- Required ADRs, item 7: marcar como escrito (ADR-0016) e acrescentar que ele também cobre o ranking (TR-economy-004) e o fim do
  `GuildSnapshot` como cópia empurrada.

---

## O que está bom
- Um dono só, com o `World` sem `Guild` mutável e o `GuildOf` em dicionário. A checagem no `Realm` de quem pede pelo registro de
  sessões, nunca pelo pedido, fecha a falsificação de nome.
- O `GuildView` sem o cofre e o `GuildSnapshot` só para gravar separam bem o que o combate lê do que vai ao banco.
- A ordem "`GuildView` antes da resposta" no mesmo `World` resolve o "entrei, mas o combate não sabe".
- `JoinedUtc` resolve, com um campo só, o herdeiro estável e a lista padrão do cerco.
- O `World` 0 nunca manda `AddWarPointsRequest`: casa com o ADR-0015 e com o §3.6 do cerco.
- As alternativas foram bem rejeitadas, com motivos ligados ao DEC-1, ao DEC-3 e ao ADR-0011.
