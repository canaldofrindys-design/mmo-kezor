# Revisão do ADR-0017 (HUD e janelas): unity-specialist

- **ADR:** `docs/architecture/adr-0017-hud-e-janelas.md` (Proposed, 2026-11-29)
- **Revisor:** unity-specialist (UI Toolkit), Unity 6.6 (6000.6.7f1)
- **Data:** 2026-11-29
- **Código lido:** `MuProtoUnity/Assets/Scripts/Client/UI/*.cs`, `Client/KezorGame{,.UiBridge,.Hud,.Guild,.Ranking,.Login,.Host}.cs`,
  `Core/Net/ClientState.cs`, `docs/UI_GUIDE.md`; ADR-0014, 0015, 0016; `architecture.md`.

## Veredito: **CONCERNS**

A direção está certa para UI Toolkit: uma fonte só, a interface lida depois da rede, contadores de versão em vez de "assinatura",
ações pelo `KezorGame` e texto de jogador escapado. Mas o ADR erra números do código atual, propõe uma API de `GameWindow` que não
encaixa na classe que existe, define o `MeVersion` de um jeito que faz a janela se refazer a cada `@ME` em combate, e as metas de
GC e de CPU, do jeito que estão escritas, não medem o que prometem. Os 5 pontos abaixo são de texto e de desenho e se corrigem no
próprio ADR, sem mudar a decisão.

---

## Achados bloqueantes

### B1. Os números e a lista do "Problem Statement" não batem com o código
- **"25 lugares" com assinatura em texto:** são **7**, todos em `Windows.cs`: `PromptsView.Tick` (`Windows.cs:124`),
  `CharacterWindow.Refresh` (`:199`), `ForgeWindow` (`:407`), `PartyWindow` (`:448`), `GuildWindow` (`:478`), `MyShopWindow`
  (`:609`) e `ShopViewWindow` (`:647`). Os outros `string.Join` de `Client/UI` estão em tooltip (`Items.cs:139,160,162`,
  `AscensionWindow.cs:121,123`), em clique (`Windows.cs:396`) e no login (`LoginScreen.cs:301`), e não rodam por quadro.
- **"O contador já existe em metade das telas"** (motivo da rejeição da Alternativa 1) e **"umas janelas conferem um contador"**
  (Summary): só **uma** view lê contador, o `RankingWindow` (`Windows.cs:551-552`). `InventoryVersion`, `VaultVersion`,
  `TradeVersion`, `MapVersion` e `AscVersion` existem (`ClientState.cs:87,92,100,121,260`), mas nenhuma view os lê.
  `AscensionWindow.Refresh` refaz tudo por quadro com LINQ (`AscensionWindow.cs:100,130,140`).
- **O lixo por quadro vai além das "assinaturas", e o plano não cita o resto:**
  - `GridView.Refresh`: `new HashSet<int>` e `new List<int>` por quadro (`GridView.cs:129,152`), e `Split` e interpolação por
    item (`:139`).
  - `WorldLabels.Tick`: `new[] {…}` por placa (`WorldLabels.cs:111`), `new List<int>` por quadro (`:115`), interpolação por
    herói e monstro (`:71,85,94,95`).
  - `MapWindow.Refresh`: apaga e recria todos os marcadores por quadro (`Windows.cs:702-714`).
  - `HudView.BuffSkill`: `FirstOrDefault` com lambda que captura variável, por buff e por quadro (`HudView.cs:364-366`).
  - `ItemIcons.Item`/`Skill` concatenam a chave a cada chamada (`Items.cs:41-42`). São chamados por quadro em `HudView.cs:355,514,530`
    e `GridView.cs:137`.
  - Strings interpoladas por quadro antes do `Label.Set`: `HudView.cs:314,318-320,395,448,496-497,500-501,524` e
    `InventoryWindow.cs:292-293`, entre outras.
- **Quem escreve no `ClientState` hoje:** não é só `PendingInvite` e `GuildInviteName`. `PromptsView` zera também `TradeInviteFrom`
  e `WarInviteFrom` (`Windows.cs:119-122`). `VaultWindow.Close` escreve `S.VaultOpen` (`:265`), `ShopViewWindow.Close` escreve
  `S.ShopVisible` (`:640`). O próprio `KezorGame` escreve campos direto (`KezorGame.cs:158,193-194,205-207,224,779-780`) e chama
  `State.AddLog` fora do `Process` (`KezorGame.UiBridge.cs:47,57`, `KezorGame.cs:325`). Por isso a frase "o `ClientState` só muda
  por `Process`" (Decisão 5) é falsa hoje, e o `LogVersion` não subiria nesses casos.
- **`Send` nas views:** são cerca de 51 chamadas em `Client/UI`, 35 delas em `Windows.cs`. Exemplos: `Windows.cs:171,180,255,259`,
  `InventoryWindow.cs:227,243-244,256`, `Items.cs:218,329-330,371`, `SelectScreen.cs:508,524`, `EntryScreens.cs:114`. As views
  também escrevem estado interno do `KezorGame` (`G._showInv = true` em `Windows.cs:266,318,403`; `G._selSlot`, `G._runeMode` em
  `InventoryWindow.cs:243-247`). O `UI_GUIDE.md:95-99` e o comentário em `KezorGame.UiBridge.cs:12` já dizem que "nada nas views
  fala com o servidor", e isso não é verdade.

**Correção:**
1. Trocar "25" por "7" e listar os 7 lugares.
2. Pôr no Problem Statement e no passo 5 da Migração a lista de alocação por quadro acima (GridView, WorldLabels, MapWindow,
   Ascension, BuffSkill, ItemIcons, interpolação).
3. Tirar "metade das telas" da Alternativa 1.
4. Reescrever a regra da Decisão 5 assim: "o `ClientState` só muda por `Process` ou por métodos do próprio `ClientState` que sobem
   a versão (`AddLog`, `ClearInvite(kind)`, `CloseVault()`, `HideShop()`)". O `KezorGame` passa a usar esses métodos.
5. Estimar a migração pelos ~51 `Send` e pelas escritas em `G._*`, não por "25 assinaturas".

### B2. A API de `GameWindow` do ADR não encaixa na classe que existe
- A classe de hoje é `GameWindow : KzWindow` (`Windows.cs:16`), não `: VisualElement`. `KzWindow` traz a moldura, o arrasto e a
  posição salva (`Kz.cs:241-283`).
- `Wanted` é `public abstract` (`Windows.cs:28`) e o `WindowManager` o lê de fora (`Windows.cs:88`). Com `protected`, como está no
  ADR, o código não compila.
- O ADR tira `Close()` (`Windows.cs:29`), que é o `OnClose` do X (`Windows.cs:25`) e é chamado pelos botões (`InventoryWindow.cs:254`,
  `Windows.cs:735-736,849`).
- A Decisão 4 diz que o `WindowManager` "continua chamando `Refresh()`", mas a interface do ADR não tem `Refresh()`.
- "`Opened()` força Rebuild" com `public virtual void Opened() { }` não funciona. As classes filhas já sobrescrevem `Opened` com
  efeitos próprios (`Windows.cs:266,318,403,602`) e não chamam `base`, então o refresh forçado se perde.

**Correção:** usar um método-modelo no `GameWindow`. A base controla quando refazer e as filhas só preenchem o conteúdo:
```csharp
public abstract class GameWindow : KzWindow
{
    public abstract bool Wanted { get; }          // lê UiState ou ClientState
    public abstract void Close();                 // chama método do KezorGame/UiState
    protected abstract int StructureVersion { get; }
    protected abstract void Rebuild();
    protected virtual void TickValues() { }
    protected virtual void OnOpened() { }

    private int _seen = int.MinValue; private bool _dirty = true;
    public void NotifyOpened() { _dirty = true; OnOpened(); }   // WindowManager chama isto, não Opened()
    public void Refresh()                                       // não virtual
    {
        int v = StructureVersion;
        if (_dirty || v != _seen) { _dirty = false; _seen = v; Rebuild(); }
        TickValues();
    }
}
```

### B3. `MeVersion` "sobe toda vez que uma linha muda a área" faz a janela se refazer em combate
O `@ME` carrega vida, mana, experiência, ouro, buffs, recargas, vigor e escudo (`ClientState.cs:221-246`) e chega a cada mudança da
ficha. Se o `MeVersion` subir a cada `@ME`, toda janela que depende dele (`CharacterWindow`, que tem a lista de skills, e
`ShopViewWindow`, que inclui o ouro na assinatura em `Windows.cs:647`) se refaz várias vezes por segundo em combate. Com a meta de
"refazer ≤ 2 ms", isso derruba o orçamento. O mesmo vale para `@GUILD`, que também zera `GuildInviteName` (`ClientState.cs:357`):
uma linha mexe em duas áreas.

**Correção:**
1. Definir "muda" como "valor diferente do anterior", não como "chegou a linha". O `Process` compara antes de subir a versão.
2. Separar o `MeVersion` (estrutura: classe, skills, atalhos, atalhos Q W E R, pontos livres e atributos) do que é valor contínuo
   (vida, mana, experiência, ouro, vigor e escudo, lidos por quadro em `TickValues`). Buffs e recargas ficam num `EffectsVersion`
   à parte, ou como valor contínuo com pool (o `TickBuffs` já usa pool, `HudView.cs:335-358`).
3. O estado habilitado ou não do botão "Comprar" (`Windows.cs:658`) vai para `TickValues`, sem refazer a lista.

### B4. A meta de "0 B de GC" e a de 1,0 ms não medem o que prometem
- **`Label.Set` não evita alocação.** Ele só compara antes de trocar o texto (`Kz.cs:67`), e quem chama já montou a string nova.
  `_hpText.Set($"{me.Hp}")` aloca a cada quadro mesmo com a vida parada (`HudView.cs:496`). Para chegar a zero é preciso comparar a
  entrada antes de formatar, por exemplo `Kz.SetInt(Label l, ref int last, int v)`, `Kz.SetTime(…, ref int lastTenths, float s)` e
  o mesmo para o ouro com `N0`, e só montar a string quando o número muda.
- **"Regime parado" não está definido.** Relógio de buff (`HudView.cs:356` com `Kz.Time`, `Kz.cs:71`), recarga (`HudView.cs:539`),
  relógio da guerra (`Windows.cs:141`) e o ping (`Windows.cs:800-801`) mudam o texto sozinhos, e cada troca de texto aloca uma
  string. Zero absoluto só existe sem buff, sem recarga e sem guerra.
- **O critério olha só o `UiRoot.Update`.** O desenho por código roda fora dele, no repaint do painel. `OrbLiquid.Draw` cria
  quatro lambdas que capturam variáveis a cada repaint, cerca de 30 Hz por orbe (`Kz.cs:107-110`, agendado em `Kz.cs:88`), e
  `HudCrystals.cs:31,42` cria `List<Vector2>` no desenho. O Profiler mostraria 0 B no `UiRoot.Update` com o quadro ainda alocando.
- **O orçamento de 1,0 ms também deixa de fora o custo do próprio UI Toolkit.** Layout (Yoga), estilos, geração de texto e o
  parse de rich text a cada troca rodam depois, no update dos painéis. É ali que pesam 100 placas mudando `style.left/top` por
  quadro (`WorldLabels.cs:104`) e `fontSize` por quadro (`WorldLabels.cs:155`).
- **"PC de referência" não está definido** no ADR nem no `architecture.md` (busca sem resultado).

**Correção:**
1. Validation Criteria: "Em regime parado (sem buff com relógio, sem recarga, sem guerra, herói parado, 4 janelas abertas), o
   marcador `GC.Alloc` do **PlayerLoop inteiro** dá 0 B em pelo menos 295 de 300 quadros. Com buffs e recargas, ≤ 1 KB/s."
2. CPU: medir separado `UiRoot.Update` ≤ 1,0 ms e o update dos painéis do UI Toolkit (marcadores de layout, UIR e texto) ≤ X ms,
   média e p95 de 300 quadros.
3. Fixar o PC de referência (CPU, GPU, resolução, qualidade) e a cena de teste: praça com 100 heróis e 4 janelas nomeadas.
4. Acrescentar ao passo 4 os helpers `SetInt` e `SetTime` e tirar as lambdas que capturam variáveis do `OrbLiquid.Draw` (usar um
   método com parâmetros).

### B5. A Decisão 11 erra ou esquece linhas do protocolo dos ADRs 0014–0016
- **`@EV TRANSIT`:** o ADR-0017 esconde a tela de trânsito "no `@WELCOME`/`@S !` seguinte". O ADR-0015 diz **só até o `@S !`**
  (`adr-0015:123`), e o `@WELCOME` chega antes do `@ME` e do `@S !` (`adr-0015:100`). Esconder no `@WELCOME` mostra o mundo vazio
  antes da hora. Falta também a outra metade do ADR-0015: "bloqueia comandos até `@S !`". Como a Decisão 5 põe todas as ações no
  `KezorGame`, o bloqueio entra ali, numa trava `InTransit` que vira estado com versão.
- **`@ME` sem X e Z** (`adr-0014:120`): o minimapa, as coordenadas e o mapa leem `S.Me.X/Z` (`HudView.cs:445-448,453,485`,
  `Windows.cs:714`). Esse valor fica parado, porque `ParseMe` só o preenche pelo `@ME` (`ClientState.cs:225`). O ADR precisa dizer
  que o `Process` copia o `~` do `MyId` para `Me.X/Z`, como valor contínuo.
- **`MyId` muda no `@WELCOME` do cerco** (`adr-0015:52,282`): as placas e o grupo usam `S.MyId` (`WorldLabels.cs:91`,
  `HudView.cs:384`). Com `@S !` subindo o `EntitiesVersion`, tudo bem, mas isso precisa estar escrito.
- **Entidade `S` (estrutura do cerco, `adr-0015:124-125`):** o `switch` do `WorldLabels` manda tipo desconhecido para o ramo de
  herói (`WorldLabels.cs:89-99`). O ADR-0015 manda ignorar tipo desconhecido.
- **Convite de aliança** (`ALLY INVITE/ACCEPT/DECLINE`, `adr-0016:102,169`) falta no `PromptVersion` (Decisão 2) e no
  `PromptsView`.

**Correção:** reescrever a Decisão 11 com estes cinco itens e acrescentar, nos testes EditMode, `@EV TRANSIT` → `@WELCOME` → `@ME` →
`@S !` (tela some só no `!`) e `~` do próprio id atualizando `Me.X/Z`.

---

## Achados não bloqueantes

1. **Somar as versões é seguro, com três condições.**
   - Se cada contador só sobe, qualquer subida aumenta a soma, então nunca falta um Rebuild. Um `int` não estoura numa sessão.
   - (a) Nenhum contador volta a zero. Hoje isso vale: o `ClientState` é `readonly` e nunca é recriado (`KezorGame.cs:37`). Para
     manter, contadores com `private set` e um `Bump()`, e "limpar o estado sobe a versão, nunca zera".
   - (b) Janela que depende de estado só do cliente precisa de um contador próprio. São elas: `ForgeWindow` (`G._forgeSel`,
     `Windows.cs:407`), `RankingWindow` (`_rankTab` e `_rankMine`, que vêm pela resposta e não pelo `Process`,
     `KezorGame.Ranking.cs:12`), `NpcShopWindow` (`_selSlot`, `Windows.cs:372`) e `PartyWindow` (`HoverId`, `Windows.cs:458`). Um
     `UiState.Version` resolve.
   - (c) O `GameWindow` guarda a soma, não a recalcula com estado velho.
2. **`DefaultExecutionOrder` está correto** e vale também para componente criado por `AddComponent`, que é o caso do `KezorGame`
   (`KezorGame.cs:33`) e do `UiRoot` (`UiRoot.cs:59`). De quebra, com 100 o `UiRoot` fica depois do `EntityView.Update` (ordem 0,
   `EntityView.cs:69`), que interpola as posições, e as placas pegam a posição do quadro. Ponto em aberto: não achei o código do
   `IsoCamera` no upload. Se ele anda no `LateUpdate`, as placas ficam um quadro atrás da câmera. Nesse caso a parte de posição do
   `WorldLabels` passa para o `UiRoot.LateUpdate`. Lembrar também que os callbacks do UI Toolkit (`ClickEvent`) rodam fora do
   `UiRoot.Update`: escrevem no `UiState` e o efeito aparece no próximo `Update`.
3. **Placas por `translate`.** Trocar `style.left/top` por `style.translate` e pôr `usageHints = UsageHints.DynamicTransform` na raiz
   da placa e do número flutuante (`WorldLabels.cs:104,132,139,158`). Trocar `fontSize` por `style.scale` no "pop" (`:155`). Isso
   tira 100 recálculos de layout por quadro. Hoje a placa fora da tela volta ao pool (`WorldLabels.cs:56` + `:115-117`). A
   Decisão 7 muda isso para "esconder", o que está bom.
4. **`Kz.Plain`: o ADR acerta e ainda subestima.** `Kz.Text` liga o rich text (`Kz.cs:40`). O chat troca `<>` por `‹›`
   (`HudView.cs:568`), e o `Kz.Plain` deve usar os mesmos caracteres. Lugares sem escape: nome, guilda e loja na placa
   (`WorldLabels.cs:94,95,107`); alvo (`HudView.cs:413,422,426`); grupo (`HudView.cs:395`, `Windows.cs:455`); toasts
   (`HudView.cs:584,586`); prompts (`Windows.cs:119-122`); guilda (`:482,498`); ranking (`:565,569-570`); loja (`:644-645`);
   troca (`:324-325,334`). Duas sugestões:
   - Label que só mostra texto de jogador fica com `enableRichText = false` (por exemplo `_targetName`, `HudView.cs:426`), o que
     dispensa o escape.
   - Um helper `Kz.Colored(hex, plain)` que já escapa por dentro, para ninguém esquecer.
5. **Estado estático.**
   - A regra deve valer para `Kezor.Client` inteiro, não só para `.UI`: `KezorGame.PointerOverUi` (`KezorGame.cs:26`).
   - Faltam na lista o `Kz.ArtCache` (`Kz.cs:11`) e o `MinimapTexture.Cache` (`MinimapTexture.cs:13`). As texturas deste último são
     `HideAndDontSave` (`:18`) e precisam de `Destroy`, não só `Clear`.
   - O nome certo é `SelectStage._instance` (`SelectScreen.cs:26`), não `SelectScreen._instance`.
   - O `PromptsView._ask` (`Windows.cs:103`) é o caso perigoso: guarda uma `Action` que captura o `KezorGame` e o `UiRoot` antigos.
   - O `UiRoot.Instance` já é zerado no `OnDestroy` (`UiRoot.cs:184`).
   - `SubsystemRegistration` é o ponto certo, porque roda antes do `AfterSceneLoad` do `AutoStart` (`KezorGame.cs:28`).
6. **`PanelSettings` criado em código** (`UiRoot.cs:68-74`) funciona no 6.6, mas tem dois cuidados. (a) Nunca é destruído: vaza um
   a cada Play sem domain reload. Resolver com `Destroy(_settings)` no `OnDestroy`. (b) Numa build, conferir que o tema
   (`Resources/UI/KezorTheme`) e os shaders de runtime do UI Toolkit entram. Um `PanelSettings` sem asset na build pode ficar sem
   shader. A alternativa mais segura é ter um asset `PanelSettings` em `Resources` e carregá-lo. O teste em build de desenvolvimento
   que o ADR já pede cobre isso; vale citar.
7. **Bug real confirmado: o chat congela depois de 200 linhas.** O `Log` fica em 200 (`ClientState.cs:126-127`) e o `TickChat`
   compara `Log.Count` (`HudView.cs:561`). Corrigir com o `LogVersion` antes do resto, no passo 0 da migração.
8. **`ToolkitHud`** é escrito (`UiRoot.cs:150`), declarado (`KezorGame.UiBridge.cs:29-30`) e nunca lido. Pode sair (confirmado).
9. **`UiState` precisa cobrir janela aberta pelo servidor.** `VaultWindow`, `TradeWindow` e `ShopViewWindow` abrem por estado do
   servidor (`Windows.cs:264,316,639`), não por toggle. Os efeitos de abrir outra janela junto (`G._showInv = true` em
   `Windows.cs:266,318,403` e `KezorGame.UiBridge.cs:98`) viram regra do `UiState`.
10. **O teste de versão por linha é fraco.** "Pelo menos uma versão subiu" passa mesmo se a versão errada subir. Usar uma tabela
    linha → versões esperadas (por exemplo `@GUILD` → `GuildVersion` + `PromptVersion`) e conferir também que uma linha repetida
    não sobe nada (B3).
11. **O `grep` de validação pega falso positivo:** a função local `Send` em `Items.cs:349`. Usar `\b(G|Game|_ui\.Game|g)\.Send\(`.
12. **UI Toolkit 6.6:** não há uso de `UxmlFactory`, `UxmlTraits`, `SetRuntimeInputBackend` nem `UxmlElement` no código (grep em
    `Assets`). A remoção no 6.6 está em `architecture.md:32`; não consegui confirmar isso por fora. Se algum elemento próprio usar
    `[UxmlElement]`, a classe precisa ser `partial`, porque é gerada por source generator. Vale uma linha no Implementation
    Guidelines.
13. **Pool em `Rebuild`:** `Clear()` seguido de elementos novos (guilda, grupo, ranking) só gera lixo quando refaz, o que é aceitável.
    Pool só para lista longa, como o ADR diz. O `GridView` hoje tira da hierarquia sem pool (`GridView.cs:154`), e o `MapWindow`
    deve usar pool como o minimapa do HUD já faz (`HudView.cs:450-486`).

---

## O que conferi
- Ordem do quadro: `UiRoot.Update` chama `Entry/Login/Select/Loading.Tick` e, no mundo, `Hud`, `Drag`, `Labels`, `Prompts` e `Windows`
  (`UiRoot.cs:142-163`). `WindowManager.Tick` chama `Refresh` de toda janela aberta (`Windows.cs:84-92`). **Correto.**
- Não há `DefaultExecutionOrder` em `Assets` (grep). `KezorGame.Update` faz `DrainIncoming` → `ProcessEvents` → `SyncViews`
  (`KezorGame.cs:263,275-276`). **Correto.**
- Contadores que existem: 6 (`ClientState.cs:87,92,100,109,121,260`). Os 11 novos fecham os 17 da interface. **Correto.** O
  `ClientState` é `sealed`, não `partial` (`ClientState.cs:72`); o `partial` do ADR é proposta e pode ficar.
- `PromptsView` escreve no `ClientState` (`Windows.cs:119-122`): **correto, mas incompleto** (B1).
- `Send` dentro de views: **correto, mas subestimado** (B1).
- Estáticos citados: `UiRoot.Instance` (`UiRoot.cs:16`), `_ask` (`Windows.cs:103`), cache de `Items.cs` (`Items.cs:14`). **Corretos.**
  O de seleção tem o nome errado (não bloqueante 5).
- Rich text e escape: `Kz.cs:40`, `HudView.cs:568`. **Correto** (não bloqueante 4).
- `Log` fica em 200: `ClientState.cs:127`. **Correto.**
- O estado das janelas mora no `KezorGame`: `KezorGame.Hud.cs:13`, `KezorGame.UiBridge.cs:77-102`, `KezorGame.Guild.cs:6`,
  `KezorGame.Ranking.cs:6-7`. **Correto.**
- Linhas dos ADRs 0014, 0015 e 0016 contra a Decisão 11: B5.
- Não verificado: o código do `IsoCamera` (não está no upload); o `adr-0009-ui-toolkit.md` (só no aparelho); medições no Profiler.
