# TD-ADR: ADR-0017 HUD e janelas: fluxo de dados do `ClientState` para a interface

**Revisor:** technical-director · **Data:** 2026-11-29 · **Veredito: CONCERNS**

A direção está certa. Uma fonte, uma thread, ordem fixa (`DefaultExecutionOrder`), versão por área, dois jeitos de desenhar e ações só
pelo `KezorGame`: isso encaixa no ADR-0001 e no ADR-0009 e resolve o problema real (assinaturas em texto por quadro). A rejeição do data
binding e dos eventos C# está bem argumentada.

Os bloqueios estão em seis pontos:

- o ADR cobre o HUD do mundo, mas não o login, a seleção e a criação, que o TR-platform-004 pede ("HUD, janelas **e login**");
- as respostas por callback (`Send(cmd, onReply)`) são um segundo caminho de dados, e ele quebra com as respostas assíncronas do `Realm` (ADR-0016);
- o mapa das linhas novas dos ADRs 0014–0016 está incompleto, e num ponto contradiz o ADR-0015;
- a regra do "valor contínuo" não chega a 0 B de GC por quadro;
- o `ClientState` muda fora do `Process` em mais lugares do que o ADR admite;
- validação, plano de migração e Engine Compatibility não fecham com o código nem com o `architecture.md`.

Lido: ADR-0017; ADR-0001, 0008, 0009, 0014, 0015 e 0016; `architecture.md` (Engine Knowledge Gap, TR-platform-004, Data Flow, Module
Ownership, Traceability, Required ADR 8, QQ-06, QQ-08); `castle-siege.md` e `guilds-and-war.md` (seções de interfaces);
`Client/UI/*.cs`, `KezorGame*.cs`, `Core/Net/ClientState.cs`, `Core/Server/TcpServerHost.cs` (resposta por comando), `docs/UI_GUIDE.md`.

---

## Blocking findings

### B1. Login, seleção e criação de herói ficam fora da decisão
A Decisão 1 diz "o `ClientState` é a única fonte de dados da interface". Isso não vale para as telas de entrada:

- **Fonte:** `SelectScreen`, `EntryScreen` e `LoginScreen` leem campos do `KezorGame`, não do `ClientState`: `_charRows`, `_loginError`,
  `_loginStage`, `_awaitingList`, `_account`, `_serverLabel` (`KezorGame.Login.cs`). O status dos servidores vem de `Task.Run(ServerStatusProbe.Probe)`
  guardado na própria `LoginScreen` (`_probes`).
- **Ações:** as views chamam `Send` com texto montado nelas: `G.Send($"PLAY {name}", ...)` (`SelectScreen.cs:508`),
  `G.Send($"DELCHAR {name} ...")` (`SelectScreen.cs:524`), `G.Send($"CREATE {G._name.Trim()} {code}", ...)` (`EntryScreens.cs:114`).
- **Escrita:** as views escrevem estado do `KezorGame`: `G._loginStage = ...` (`EntryScreens.cs:79`, `SelectScreen.cs:498`),
  `G._loginError = ""` (vários), `G._classIndex`, `G._name`.
- **GC:** `LoginScreen.Tick` monta `$"{st.Players}/{st.MaxPlayers}"`, `$"{st.LatencyMs} ms"` e o `_accSub` inteiro a cada quadro.
- **Texto:** o erro do servidor entra cru num `<color>` (`LoginScreen.cs:370`, `378`); a guilda do herói entra crua em `_cGuild`
  (`SelectScreen.cs:611`).

Nenhuma das Decisões 1–12, nenhum passo da migração e nenhum critério de validação fala dessas telas. Só a Decisão 10 cita
`SelectScreen._instance`.

**Correção:** nova Decisão 13, "Telas de entrada":
> Antes do mundo, a fonte é um `EntryState` em `Kezor.Client`: etapa, erro, lista de heróis e status dos servidores, com `EntryVersion`.
> Só o `KezorGame` escreve nele, na thread principal: callbacks de resposta e resultados das sondagens (o `Task` termina em outra thread;
> o resultado é copiado no `Update`). As views chamam `G.Play(name)`, `G.DeleteCharacter(name, confirm)`, `G.CreateCharacter(name, cls)`,
> `G.BackToCharacters()` e `G.BackToServerList()`. Valem as Decisões 3 (0 B por quadro), 5 (sem `Send` na view) e 8 (`Kz.Plain` em nome
> de herói, de guilda e em texto de `ERR`).

Reescrever a Decisão 1: "`ClientState` no mundo, `EntryState` antes do mundo, `UiState` para o que é só da interface; nada mais".
Acrescentar à migração e à validação (o `grep` sem `Send(` já pega essas três telas).

### B2. Respostas por callback: um segundo caminho de dados, que o ADR-0016 quebra
`KezorGame.Send(cmd, onReply)` põe o callback numa fila FIFO (`_replyHandlers`). O `DrainIncoming` chama o primeiro da fila a cada linha
sem `@`. Hoje o servidor responde a todo comando com uma linha, na hora e na ordem (`TcpServerHost.cs:200`,
`Write(session, _game.Handle(...))`).

Esse caminho escreve estado que a interface desenha: `_loginError`, `_charRows` (`ParseCharList`), `_forgePreview`
(`KezorGame.Hud.cs`, `ForgeWindow`), `_rankMine` (`KezorGame.Ranking.cs`), `_sellConfirmSlot`, `PingMs`. Há dois problemas:

1. **O ADR não trata esse caminho.** Os callbacks rodam **no meio** do `DrainIncoming`, antes das outras linhas do mesmo quadro. É o mesmo
   defeito que a Alternativa 2 usa para rejeitar os eventos C#.
2. **A fila FIFO quebra com o ADR-0016.** Lá, o `World` confere o que é dele e manda `GuildCommandRequest`/`RankingQuery` ao `Realm`. A
   resposta "de quem pediu" volta por `SessionLines` até 1 tick do `Realm` depois (ADR-0016 Decisões 4 e 5). Um exemplo:
   - o cliente manda `GUILD INVITE x` (callback nulo) e logo depois `SELL 3` (callback de confirmação);
   - o `World` responde o `SELL` na hora, e essa resposta consome o callback nulo;
   - a resposta da guilda chega depois e cai no callback do `SELL`.

   O mesmo vale para `RANKING`, `GUILD VAULT`, `ALLY *` e `/a`. Nenhum ADR trata disso (ADR-0004, 0010, 0016 e as revisões do 0016).

**Correção:** Decisão 5, nova alínea:
> Callback de resposta só escreve `EntryState` ou `UiState` e sobe a versão deles; **never** escreve `ClientState`. Comando que o `World`
> encaminha ao `Realm` (`GUILD *`, `ALLY *`, `GSAY`, chat de aliança, `RANKING`) **never** ocupa lugar na fila de respostas: a resposta
> do `Realm` chega como linha `@` (por exemplo `@REPLY <texto>`, que vai ao log, e `@RANK MINE <linha>`), e o `KezorGame` manda esses
> comandos sem callback. O erro do próprio `World` (área segura, ouro, nível) também sai como `@REPLY`, para que um mesmo comando nunca
> responda às vezes na fila e às vezes fora dela.

Edição cruzada: no ADR-0016 Decisão 5, "a resposta de quem pediu" vira linha `@REPLY`. No ADR-0004, uma nota: a correlação por FIFO vale
só para comandos que o `World` responde no mesmo tick.

Teste EditMode, com dois `World` e o `Realm` com atraso de 1 tick: `GUILD INVITE` seguido de `SELL`; cada callback recebe a sua resposta.

> Também aceitável: um id por comando (`#12 SELL 3` → `#12 OK ...`). É mais robusto, mas muda o protocolo inteiro. Escolher e registrar.

### B3. Linhas dos ADRs 0014–0016: o mapa para versões está incompleto e contradiz o ADR-0015 num ponto
A Decisão 11 cobre quatro itens. Faltam vários, e um está errado.

**a. Tela de trânsito some cedo demais.** O ADR diz que a tela "some no `@WELCOME`/`@S !` seguinte". Isso contradiz:
- o ADR-0015 Decisão 13: "mostra a tela de carregamento e bloqueia comandos **até `@S !`**";
- o ADR-0014 Decisão 7: o `@WELCOME` chega antes do `@S !` e não limpa nada.

Some no `@WELCOME`, a tela sai e os comandos voltam com as entidades do `World` antigo ainda na tela.

Há também dois donos da tela de carregamento. O `KezorGame.Update` chama `ui.ShowLoading`/`LoadingDone` quando o `MapId` muda
(`KezorGame.cs:266-272`), e a Decisão 11 cria outro gatilho.

**Correção:**
> `@EV TRANSIT` liga `ClientState.InTransit` (sobe `MapVersion`); só o `!` do `@S` desliga. Enquanto `InTransit`, os métodos de ação do
> `KezorGame` não mandam nada (só `PING`). A `LoadingScreen` tem um dono só: o `KezorGame` mostra com `InTransit` ou com o `MapId` novo, e
> esconde quando os dois terminaram.

**b. Ficha que muda sem entrar nem sair.** No ADR-0014, um `+` com id já conhecido é ficha nova: guilda, título da loja, grupo, lado no
cerco, título "Senhor da Fortaleza". A Decisão 2 só sobe `EntitiesVersion` em "entrou, saiu ou `!`". A placa não saberia que o nome da
guilda mudou, a menos que refaça o texto a cada quadro, e isso é o B4.

**Correção:** `EntityState.InfoVersion`, que sobe em cada `+`. A placa refaz nome e subtítulo só quando ele muda.

**c. Saldo do cofre.** O ADR-0016 Decisão 2 diz que o `GuildView` **não** leva o saldo; ele vem como resposta de `GUILD VAULT`. Hoje
essa resposta é uma linha `OK` que não passa por `ParseGuild`, então o `GuildVersion` nunca sobe por ela.

**Correção:** definir a linha. Por exemplo, `@GUILD VAULT <saldo>`, que o `ClientState` guarda em `GuildVaultGold` e que sobe
`GuildVersion`.

**d. Aliança.** Faltam duas coisas:
- o convite de aliança (ADR-0016 Decisões 8 e 11) não tem linha (por exemplo `@EV ALLYINVITE;<guilda>;<líder>`) e não está no
  `PromptVersion`, que hoje lista grupo, troca, guilda e guerra;
- o chat `/a`: o `SendChat` de hoje manda `/a texto` cru como `a texto` (`KezorGame.UiBridge.cs`, `if (t.StartsWith("/")) Send(t.Substring(1))`).

**Correção:** registrar o comando de saída (por exemplo `ASAY`), o canal no `@EV CHAT;alliance;...` e a aba no chat.

**e. Cerco.** Nada mapeia três coisas:
- `@SIEGE SIDES` (cores dos lados);
- a entidade `+;S;id;tipo;lado;nível`;
- a barra do selo e o placar, que o `castle-siege.md` (Interfaces, HUD 23) pede.

Hoje o `ParseSnapshot` cria a `EntityState` **antes** do `switch` (`ClientState.cs:180`). Um tipo desconhecido vira um herói vazio, e
o ADR-0015 manda ignorar.

**Correção:** `@SIEGE SIDES` → `SiegeVersion`; `EntityKind.Structure` com placa e barra de vida; o selo e o placar ficam como "linha a
definir no sistema 29" em Open Questions, não como "coberto".

**f. `CastleTaxUpdate` e `WarUpdate`.** São records do `Realm` para o `World` e não chegam ao cliente. O ADR deve dizer o que o cliente
vê no lugar deles:
- da guerra: `@EV WAR` e `@EV WAREND` → `WarVersion`, e o relógio como valor contínuo;
- do castelo: o título e o estandarte da dona, pela ficha (`InfoVersion`);
- do imposto: na tela ou não. Se aparecer (por exemplo na loja do NPC), qual linha traz o valor.

**g. Formato do `@GUILD` com canal.** O ADR-0016 só diz que "o cliente ganha o número do canal no `@GUILD`". Ele não fixa o formato.
Hoje o `ParseGuild` lê `nome;cargo;online` (`ClientState.cs:373`).

**Correção:** fixar o campo (por exemplo `nome;cargo;canal`, com 0 = offline) aqui ou no ADR-0016, e citar a fonte.

**h. `@ME` sem X e Z (ADR-0014 Decisão 10).** Três leituras ficam paradas:
- o HUD lê `me.X`/`me.Z` em `HudView.TickMinimap`: `_mapImg.style.left = ... - me.X * k`, `_coords.Set($"X {me.X:0} ...")`;
- `InSafeZone` lê `State.Me.X`;
- o `WorldLabels` também usa essa posição.

**Correção:** "a posição do próprio herói é valor contínuo lido de `Entities[MyId]`".

**Correção geral:** trocar a Decisão 11 por uma tabela "linha → versão ou valor contínuo → view", com todas as linhas dos ADRs 0014–0016
(lista abaixo, em "Mapa de referência"). O teste EditMode da Validação usa essa tabela.

### B4. 0 B de GC por quadro não sai da regra do "valor contínuo"
A Decisão 3 manda ler por quadro e escrever "com as funções que já comparam (`Label.Set`)". Só que o `Label.Set` compara **depois** de a
string ser montada (`Kz.cs:67`). O código que essa regra mantém aloca a cada quadro:

- **`WorldLabels.Tick`:** com 100 placas, monta por placa `$"{e.Name}  <size=10><color=#b9ad97>Nv {e.Level}</color></size>"` e
  `$"<color=...>‹{e.Guild}›</color>"` (linhas 94–95). Também cria `new List<int>()` (linha 115) e `new[] { "kz-bar--hp", ... }` (linha 111).
- **`HudView.Tick`:** `_gold.Set($"{me.Gold:N0}")`, `_hpText.Set($"{me.Hp}")`, `_mpText`, `_expText`, `_coords`, `_class`, `_zone`.
- **`PromptsView`:** monta a string inteira do placar e do relógio da guerra por quadro.

Os critérios "`UiRoot.Update` **must** alocar 0 bytes" e "100 placas ≤ 1,0 ms" falham com a regra como está escrita.

**Correção** (texto para a Decisão 3):
> Texto derivado de número é formatado **só quando o número muda**: a view guarda o último valor (arredondado como é mostrado) e só
> então monta a string (helper `Kz.SetNumber(Label, ref int last, int value, string format)`). O texto da placa (nome, nível, guilda,
> loja) é estrutura da entidade: refaz só quando `EntityState.InfoVersion` muda (B3b). Listas temporárias são campos reaproveitados
> (`Clear()`), nunca `new` por quadro. A posição da placa usa `style.translate`, que não refaz o layout, em vez de `style.left/top`.

Acrescentar à Performance o custo do painel do UI Toolkit (layout e repaint, fora do `UiRoot.Update`), medido nos marcadores do Profiler.

### B5. O `ClientState` muda fora do `Process` em mais lugares do que o ADR diz
A Decisão 5 diz que o `ClientState` só muda por `Process` e cita só o `PromptsView`. No código há mais:

- **`KezorGame.Disconnect`:** `State.Entities.Clear()`, `State.MyId = 0`, `State.MapId = ...`, `State.VaultOpen = false`
  (`KezorGame.cs:197-208`). Nenhuma versão sobe, e numa reconexão as janelas e as placas ficam velhas.
- **`State.AddLog(...)` chamado pelo `KezorGame`:** `ActivateSkill`, `UseQuick`, a reconexão. Com a Decisão 2, o `LogVersion` só subiria
  em `Process`.
- **Views:**
  - `VaultWindow.Close()` faz `S.VaultOpen = false` (`Windows.cs:265`);
  - `ShopViewWindow.Close()` faz `S.ShopVisible = false` (`Windows.cs:640`);
  - o `PromptsView` zera `PendingInvite`, `TradeInviteFrom`, `GuildInviteName` e `WarInviteFrom` (`Windows.cs:119-122`).

**Correção:**
> Fora do `Process`, o `ClientState` muda só por métodos dele que sobem a versão certa: `Reset()` (desconectar; sobe todas),
> `AddLog()` (sobe `LogVersion`), `ClearPrompt(kind)`, `CloseLocal(panel)`. O `KezorGame` chama esses métodos; a view chama o `KezorGame`.

Listar todos os pontos acima no passo de migração. Teste: desconectar e reconectar não deixa janela nem placa com o estado antigo.

### B6. Validação, plano de migração e Engine Compatibility não fecham
**Validação**
- **"PC de referência" não existe.** O `architecture.md` e o ADR-0014 definem só o *VPS* de referência (servidor, 2 vCPU). **Correção:**
  definir aqui CPU, GPU, resolução (1920×1080), qualidade e build de desenvolvimento, ou apontar para um documento que defina.
- **GC medido "no Profiler" é manual.** **Correção:** um teste PlayMode com o `Is.Not.AllocatingGCMemory()` do Unity Test Framework em
  volta de `UiRoot.TickForTest()`. O teste usa um `ClientState` de fixture (100 entidades, inventário, guilda e ranking abertos) e roda
  depois de 60 quadros de aquecimento. O tempo vem de um `ProfilerMarker("Kezor.UI")`, com a mediana de 300 quadros na build de
  desenvolvimento; o resultado vai para `production/qa/`.
- **"Cada linha `@` conhecida" não tem lista.** **Correção:** usar a tabela do B3. Dizer o que fica fora: `@TOKEN` e `@BYE`, que o
  `KezorGame` trata, e as linhas sem `@`.

**Migração:** nem completa nem na melhor ordem.
- Os passos não têm as telas de entrada (B1). O passo 5 fala de "assinaturas", mas não dos `Send(` das views. Hoje há 58 em `Client/UI`:
  `Windows.cs` 35, `Items.cs` 13, `InventoryWindow.cs` 4, `AscensionWindow.cs` 2, `SelectScreen.cs` 2, `EntryScreens.cs` 1, `HudView.cs` 1.
- O `UiState` (passo 6) vem depois do `GameWindow` (passo 5). Assim cada janela é refeita duas vezes, porque o `Wanted` lê
  `G._showX` e depois teria de ler o `UiState`.
- O reset dos `static` não depende de nada e é barato: pode ir no passo 1.
- O teste "`@S !` sobe `EntitiesVersion`" depende do `ParseSnapshot` novo do ADR-0014 (migração do ADR-0014, passo 5), e isso não está
  dito.
- Nenhum passo diz como saber que terminou.

**Ordem proposta**, com "pronto quando" em cada passo:
1. `DefaultExecutionOrder`, sair o `ToolkitHud`, reset dos `static`. Pronto quando: o teste de Play duas vezes passa.
2. Versões, `Reset()`/`AddLog()`, `InfoVersion` e o teste por linha (tabela do B3), junto com o passo 5 do ADR-0014 ou depois dele.
   Pronto quando: o teste EditMode passa.
3. `Kz.Plain` em todos os textos de jogador, inclusive nas telas de entrada. Pronto quando: o teste do `Kz.Plain` passa e a revisão de
   código não acha texto de jogador sem ele.
4. `UiState` e `EntryState`, com os métodos de ação no `KezorGame` (todos os 58 `Send`). Pronto quando: o `grep` não acha `Send(` em
   `Client/UI`.
5. `PromptsView`, `HudView` e `WorldLabels` com versão e cache de número. Pronto quando: o teste de GC passa só com o HUD.
6. `GameWindow` janela a janela. Pronto quando: o teste de GC passa com 4 janelas abertas.
7. Medição de desempenho no PC de referência e o `UI_GUIDE.md`.

**Engine Compatibility**
- **Knowledge Risk.** O ADR diz MEDIUM; o `architecture.md` diz "HUD e janelas (23) → UI → HIGH" (Engine Knowledge Gap, linha 50).
  **Correção:** usar HIGH, ou justificar e mudar o `architecture.md` no mesmo passo.
- **Post-Cutoff APIs Used: None** não confere. A Constraint manda usar `[UxmlElement]`, que é da série 2023.2/Unity 6. O código usa
  `TextField.textEdition.placeholder` (`Windows.cs:39`), que também é posterior ao Unity 2022.3. **Correção:** listar as duas e conferir
  em `docs/engine-reference/unity/`.
- **Required ADR 8** diz: "Acrescenta ao ADR-0009 a seção de compatibilidade com o 6.6". O ADR-0017 diz que o ADR-0009 "fica como está".
  **Correção:** o ADR-0017 diz que a sua Engine Compatibility vale para toda a UI, e o ADR-0009 ganha uma nota que aponta para ela (ver
  edições cruzadas). Se a decisão for outra, mudar o texto do Required ADR 8.

---

## Non-blocking findings

1. **"25 lugares".** A contagem não bate com o código. Encontrei 7 assinaturas em texto, todas em `Windows.cs`: `PromptsView`, habilidades
   do `CharacterWindow`, `ForgeWindow`, `PartyWindow`, `GuildWindow`, `MyShopWindow` e `ShopViewWindow`. Há 14 linhas com
   `string.Join`/`.Select(` em `Client/UI`, e 6 delas estão fora do caminho por quadro (dicas de item e de Ascensão, `HostHint`). Trocar
   o número pela lista.
2. **`GameWindow` em Key Interfaces.** Lá ela herda de `VisualElement`; hoje herda de `KzWindow`. A interface proposta também perde o
   `abstract Close()` e deixa o `Wanted` protegido, mas o `WindowManager` lê o `Wanted` de fora. Alinhar com o código.
3. **Decisão 10: lista de `static` incompleta.** Faltam `Kz.ArtCache`, `MinimapTexture.Cache`, `ItemIcons._all`, `KezorGame.PointerOverUi`
   e `KezorGame.Instance`. Escrever "todo campo `static` mutável do cliente". O teste de Play duas vezes já cobre.
4. **Depends On sem o ADR-0015.** A Decisão 11 usa `@EV TRANSIT`, `@SIEGE SIDES` e a entidade `S`, mas o ADR-0015 não está em Depends On.
5. **`PromptsView._ask` é estado só da interface.** É a pergunta local, como largar um item valioso. Vai para o `UiState`, com versão
   própria, e não para o `PromptVersion` do Core. Dizer que o `StructureVersion` pode somar versões do `ClientState`, do `UiState` e do
   `EntryState`: a forja depende de `G._forgeSel`, e o ranking de `_rankTab`/`_rankMine`.
6. **Quem guarda o `UiState`.** A lógica do `KezorGame` lê o estado das janelas 13 vezes: `ClickSlot` lê `_showForge`, `VaultVisible` e
   `MyShopEditing`; `UpdatePointer` lê `_showHelp`; o `Toggle(MyShop)` abre o inventário. Escrever que o `KezorGame` tem a instância e que
   a UI a lê e muda, para a dependência não inverter.
7. **Placar da guerra.** Vem de `@EV WAR` e é estrutura (`WarVersion`); só o relógio é valor contínuo. Corrigir a lista da Decisão 3.
8. **Nome `EventVersion`.** Pode ser confundido com o `@EV EVENT` (`EventRunning`) e com a fila `Events`. Sugestão: `NoticeVersion` para
   toasts e faixas.
9. **Lugares a mais para o `Kz.Plain`** (Decisão 8):
   - os toasts com nome de jogador (`HudView.cs:584`, `586`);
   - o `_modalText` da seleção;
   - o `_forgePreview`, que mistura texto do servidor com `<color>`.
10. **Decisão 9.** O `GameWindow.Field` marca o foco por `KezorGame.Instance!.ChatFocused`. Ficar só com
    `focusController.focusedElement != null` tira o `static` e os dois caminhos.
11. **QQ-08.** Continua aberta, e está certo: o layout do HUD fica para o `/ux-design`.

---

## Mapa de referência (para a tabela da Decisão 11 e o teste por linha)

| Origem | Linha | Área / versão | View |
|---|---|---|---|
| ADR-0014 | `@S <t>\|!` | `EntitiesVersion` (todas saem) | `WorldLabels` solta todas; `SyncViews` destrói as `EntityView` |
| ADR-0014 | `+;<ficha>`, id novo | `EntitiesVersion` | placa nova |
| ADR-0014 | `+;<ficha>`, id conhecido | `EntityState.InfoVersion` (B3b) | texto da placa e do alvo |
| ADR-0014 | `~;id;x;z;hp;maxhp;dir` | valor contínuo | posição, barra de vida, minimapa, posição própria (B3h) |
| ADR-0014 | `-;id;motivo` | `EntitiesVersion` | placa solta; o motivo vai para a `EntityView` (morte) |
| ADR-0014 | `@ME` sem X/Z | `MeVersion` | ficha, ouro, atalhos |
| ADR-0014/15 | `@WELCOME <id> <mapa>` | `MapVersion`; `MeVersion` (o `MyId` muda) | não limpa entidades |
| ADR-0015 | `@EV TRANSIT;cerco` | `InTransit` + `MapVersion` (B3a) | `LoadingScreen` até o `!` |
| ADR-0015 | `@TRADE CLOSE`, `@VAULT CLOSE`, `@EV PARTY;0;` | `TradeVersion`, `VaultVersion`, `PartyVersion` | fecham as janelas |
| ADR-0015 | `+;S;id;tipo;lado;nível` | `EntitiesVersion`/`InfoVersion` | placa de estrutura (`EntityKind.Structure`) |
| ADR-0015 | lado no fim da ficha `P` | `InfoVersion` | cor do nome |
| ADR-0015 | `@SIEGE SIDES` | `SiegeVersion` | ícones e cores dos lados |
| castle-siege.md | selo, placar, tempo | a definir (sistema 29) | HUD do cerco |
| ADR-0016 | `@GUILD ...` (cargo, canal, aliança) | `GuildVersion` (formato: B3g) | janela da guilda, "Canal N"/offline |
| ADR-0016 | `@GUILD NONE` | `GuildVersion` | janela volta a "sem guilda" |
| ADR-0016 | saldo do cofre | `GuildVersion` (linha a definir, B3c) | janela da guilda |
| ADR-0016 | `@EV GINVITE`, `@EV WARINVITE`, convite de aliança (a definir) | `PromptVersion` | faixas de convite |
| ADR-0016 | `@EV WAR`, `@EV WAREND` | `WarVersion`; relógio contínuo | placar da guerra |
| ADR-0016 | `/g`, `/a`, `RealmNotice`, "Você foi expulso", `ERR bloqueado na semana do cerco` | `LogVersion` | chat (aba de aliança) |
| ADR-0016 | `WarUpdate`, `CastleTaxUpdate`, `GuildView` | não chegam ao cliente | o título da dona chega pela ficha (`InfoVersion`) |

---

## Required cross-document edits

### `docs/architecture/architecture.md`
1. **Document Status, linha 9.** Hoje:
   > `- ADRs Referenced: ADR-0001 a ADR-0009 (todos Reverse-Documented)`

   Passa a: `- ADRs Referenced: ADR-0001 a ADR-0009 (Reverse-Documented); ADR-0010 a ADR-0017 (Proposed)`.
2. **Data Flow §1, linha 278.** Hoje:
   > `EntityView/HUD leem ClientState no Update`

   Passa a (dentro do bloco):
   ```
   KezorGame.Update [-100]: DrainIncoming → ClientState.Process (sobe *Version) → ProcessEvents → SyncViews (EntityView)
   UiRoot.Update [100]: HUD, placas e janelas refazem só quando *Version muda; valor contínuo por quadro, 0 B de GC (ADR-0017)
   ```
3. **Data Flow §2, linha 288.** Hoje:
   > `O ClientState.Events é a fila que a Presentation consome.`

   Passa a: "O `ClientState.Events` é a fila que o mundo consome (`KezorGame.ProcessEvents`: som, efeito, número de dano). A interface não
   lê a fila; ela lê os contadores `*Version` (ADR-0017)."
4. **Module Ownership.**
   - Linha 215, `ClientState`. Hoje:
     > `| entidades, eu, inventário, eventos, log |`

     Passa a: `| entidades, eu, inventário, eventos, log, versões por área (*Version) |`.
   - Linha 248, UI. Hoje:
     > `| elementos de tela | ClientState |`

     Passa a: `| elementos de tela, UiState | ClientState (versões), EntryState; ações só por KezorGame (ADR-0017) |`.
5. **Traceability Coverage, linha 447.** Hoje:
   > `| TR-platform-004 | ADR-0009 | ✅ |`

   Passa a: `| TR-platform-004 | ADR-0009 (UI Toolkit) + ADR-0017 (fluxo de dados, Proposed) | ✅ |`. A contagem "46 cobertos (13 com
   ressalva) e 12 em lacuna" não muda, porque o requisito já estava coberto pelo ADR-0009.
6. **Required ADRs, Presentation, linhas 485–486.** Hoje:
   > `8. /architecture-decision "HUD e janelas: fluxo de dados do ClientState para a UI" → cobre TR-platform-004; ponto do sistema 23.`
   > `Acrescenta ao ADR-0009 a seção de compatibilidade com o 6.6 (o código já não usa UxmlFactory/UxmlTraits).`

   Passa a acabar em: "**Escrito: ADR-0017 (Proposed).** A Engine Compatibility do ADR-0017 vale para toda a UI; o ADR-0009 aponta para
   ela." Mesmo modelo do item 7.
7. **Engine Knowledge Gap, linha 50.** Fica `HUD e janelas (23) → UI → HIGH`, e o ADR-0017 passa a HIGH (B6). Se o risco for mesmo
   MEDIUM, mudar as duas tabelas (HIGH RISK, linha 32, e linha 50) no mesmo passo.
8. **QQ-06, linha 516.** Acrescentar: "Para `Client/UI`: ADR-0017 Decisão 10."
9. **QQ-08** continua como está.

### Outros documentos
- **ADR-0009:**
  - nota no topo: "Fluxo de dados e compatibilidade com o Unity 6.6: ver ADR-0017";
  - fechar a Open Question do `ToolkitHud`: sai, pela Decisão 12 do ADR-0017.
- **ADR-0016:**
  - Decisão 5: a resposta de quem pediu sai como linha `@` (B2);
  - fixar o formato do `@GUILD` com canal (B3g);
  - a linha do saldo do cofre (B3c);
  - a linha do convite de aliança e o comando do chat de aliança (B3d).
- **ADR-0004:** nota sobre a correlação de respostas (B2).
- **ADR-0015:** nada a mudar se o ADR-0017 seguir a Decisão 13 dele ("até `@S !`"). O selo e o placar do cerco ficam como linhas a
  definir no sistema 29.
- **`docs/UI_GUIDE.md` §Arquitetura (linhas 95–99).** Trocar os três itens por: `ClientState` no mundo, `EntryState` antes do mundo,
  `UiState` só da interface, versões por área, valor contínuo sem alocar, ações só pelo `KezorGame`, `Kz.Plain` (Decisões 1–5, 8 e 13).
