# ADR-0017: HUD, janelas e telas de entrada: fluxo de dados do `ClientState` para a interface

## Status
Accepted

Aceito por Alex Lima em 2026-11-30 (`/architecture-decision accept`).

## Date
2026-11-29

## Last Verified
2026-11-30

## Decision Makers
Alex Lima (contador de versão por área, escolhido em 2026-11-29; UI Toolkit e "só mouse e teclado no PC", resposta ao ADR-0009; sistema
23 "coberto por ADR na Technical Setup", decidido em 2026-11-29); Claude (redação)

## Summary
O ADR-0009 registrou que a interface é UI Toolkit, mas não diz como os dados chegam às telas. Hoje o `UiRoot.Update` chama `Tick()` do
HUD, dos rótulos, das telas de entrada e de toda janela aberta a cada quadro. Uma janela confere um contador do `ClientState`, sete montam
uma "assinatura" em texto por quadro, e o HUD e as placas formatam texto novo por quadro. Decidido:
- **duas fontes, só leitura:** o `ClientState` no mundo e um `EntryState` antes dele (login, seleção, criação);
- **uma thread e uma ordem:** rede, depois estado, depois mundo, depois interface, no mesmo quadro;
- **um contador de versão por área**, que sobe só quando o valor muda;
- **as janelas se refazem só quando o contador muda**, e o que muda sempre (vida, recarga, posição) é lido por quadro sem alocar;
- **toda ação sai por um método do `KezorGame`**, e as respostas chegam na ordem dos pedidos, inclusive as que passam pelo `Realm`;
- **texto de jogador é sempre escapado.**

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.6 (6000.6.7f1) |
| **Domain** | UI / Presentation |
| **Layer** | Presentation |
| **Knowledge Risk** | HIGH — como o `architecture.md` (Engine Knowledge Gap: "HUD e janelas (23) → UI → HIGH"). UI Toolkit 6.6 removeu `UxmlFactory`/`UxmlTraits` e `SetRuntimeInputBackend`; o código não usa. Esta seção vale para toda a UI (o ADR-0009 aponta para ela). |
| **References Consulted** | ADR-0001, ADR-0004, ADR-0008, ADR-0009, ADR-0014, ADR-0015, ADR-0016; `architecture.md` (TR-platform-004, Data Flow, Required ADR 8, QQ-06, QQ-08); `docs/UI_GUIDE.md`; código em `Client/UI/*` (`UiRoot`, `HudView`, `Windows`, `WorldLabels`, `GridView`, `Items`, `AscensionWindow`, `Kz`, `LoginScreen`, `SelectScreen`, `EntryScreens`), `KezorGame*.cs` (`DrainIncoming`, `Send`, `_replyHandlers`, `Disconnect`, `ProcessEvents`), `ClientState.cs`, `Connections.cs`; revisões em `production/reviews/adr-0017-*.md` |
| **Post-Cutoff APIs Used** | `TextField.textEdition.placeholder` (já usado, `Windows.cs:39`); `[UxmlElement]`/`[UxmlAttribute]` (só se um elemento próprio for criado); `UsageHints.DynamicTransform` e `style.translate` (placas). Conferir cada uma em `docs/engine-reference/unity/` antes de usar. |
| **Verification Required** | (1) Medir no PC de referência (abaixo) com o teste de desempenho da Validation Criteria. (2) Conferir que `IsoCamera` anda antes do `UiRoot` (ou no `LateUpdate` com as placas também no `LateUpdate`), para as placas não ficarem um quadro atrás da câmera. |

**PC de referência do cliente (confirmado por Alex Lima em 2026-11-29):** CPU de 6 núcleos da geração Ryzen 5 3600 / Core i5-9400, GPU da
classe GTX 1060 6 GB, 16 GB de RAM, 1920×1080, qualidade **Médio** (ADR-0007 revisão, Decisão 8), build de desenvolvimento, VSync desligado no teste, cena: a vila à noite
com 100 heróis de teste à vista. **Instrumento dos 100 heróis:** um comando de teste do servidor local, `GM BOTS <n>`, só no editor e
em build de desenvolvimento, que cria `n` heróis equipados (refino +15, asas) sem conexão, em volta da fonte da vila, e os tira com
`GM BOTS 0`. O mesmo instrumento serve à medição do ADR-0007.

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 (`ClientState` no Core, sem Unity), ADR-0004 (protocolo de texto, respostas na ordem), ADR-0009 (UI Toolkit, arte por código), ADR-0014 (`@S !`, `+`/`~`/`-`, `@ME` sem X/Z; passo 5 da migração dele para o `ParseSnapshot` novo), ADR-0015 (`@EV TRANSIT`, entidade `S`, `@SIEGE SIDES`), ADR-0016 (linhas de guilda, aliança, cofre e a ordem das respostas que passam pelo `Realm`) |
| **Enables** | Stories do sistema 23 (HUD); telas do cerco (29), da aliança e do cofre (30) no mesmo padrão; `/ux-design` do HUD (QQ-08) |
| **Blocks** | Nenhuma janela nova deve começar antes deste ADR, para não criar mais assinaturas por quadro |
| **Ordering Note** | Completa o ADR-0009 (escolha do UI Toolkit, que fica). Fixa no ADR-0016 o formato de três linhas novas (`@GUILD` com canal, `@ALLY`, `@GUILD VAULT`) e a regra de ordem das respostas (Decisão 9). |

## Context

### Problem Statement
- `UiRoot.Update` chama `Entry/Login/Select.Tick()` e, no mundo, `Hud`, `Drag`, `Labels`, `Prompts` e `Windows.Tick()` a cada quadro.
  `WindowManager.Tick` chama `Refresh()` de toda janela aberta a cada quadro (`Windows.cs:84-92`).
- Jeitos de saber se algo mudou, misturados:
  1. contador no `ClientState`: existem 6 (`InventoryVersion`, `VaultVersion`, `TradeVersion`, `RankVersion`, `MapVersion`,
     `AscVersion`), mas só o `RankingWindow` lê um (`Windows.cs:551`);
  2. assinatura em texto por quadro (`string.Join` + LINQ): 7 lugares em `Windows.cs` (linhas 124, 199, 407, 448, 478, 609, 647);
  3. ler e escrever direto: `Label.Set` só compara depois de a string nova ter sido montada (`Kz.cs:67`), então `_hpText.Set($"{me.Hp}")`
     aloca a cada quadro.
- Lixo por quadro além das assinaturas: `GridView.cs:129,152`, `WorldLabels.cs:111,115` (texto das 100 placas e uma lista nova por
  quadro), `MapWindow` recria os marcadores por quadro (`Windows.cs:702-714`), LINQ em `HudView.cs:364-366` e `AscensionWindow.cs:100,130`,
  chave concatenada em `Items.cs:41-42`; nas telas de entrada, `LoginScreen.Tick` monta texto por quadro.
- O `ClientState` muda fora do `Process`: `PromptsView` e janelas zeram convites (`Windows.cs:119-122`, `:265`, `:640`), `VaultWindow.Close`
  e `ShopViewWindow.Close` escrevem `S.VaultOpen` e `S.ShopVisible`, o `KezorGame` chama `State.AddLog` e o `Disconnect` limpa as
  entidades e zera o `MyId` (`KezorGame.cs:158,193-207,779-780`). Nenhum desses sobe versão.
- As views chamam `Send` direto: cerca de 58 chamadas em `Client/UI` (`Windows.cs` 35, `Items.cs` 13, `InventoryWindow.cs` 4,
  `AscensionWindow.cs` 2, `SelectScreen.cs` 2, `EntryScreens.cs` 1, `HudView.cs` 1).
- As telas de entrada (login, seleção, criação) não leem o `ClientState`: leem campos do `KezorGame` (`_charRows`, `_loginError`,
  `_loginStage`), escrevem `G._loginStage` e mandam `PLAY`, `DELCHAR` (`SelectScreen.cs:508,524`) e `CREATE` (`EntryScreens.cs:114`).
- `Send(cmd, onReply)` guarda o callback numa fila FIFO casada com a próxima linha sem `@` (`KezorGame.cs:42,210-213,293`). No ADR-0016,
  o comando de guilda é respondido pelo `Realm` um tick depois; um `SELL` mandado logo atrás responderia antes, e os callbacks se trocam.
- A ordem entre `KezorGame.Update` e `UiRoot.Update` não é fixada (não há `DefaultExecutionOrder`).
- `ToolkitHud` é posto em `true` a cada quadro e não há mais `OnGUI`: é resto do IMGUI.
- `Label` nasce com `enableRichText = true` (`Kz.cs:40`); só o chat escapa `<` e `>` (`HudView.cs:568`).
- Bug encontrado na revisão: o chat congela depois de 200 linhas, porque `TickChat` compara `Log.Count` (`HudView.cs:561`) e o `Log`
  para de crescer em 200 (`ClientState.cs:127`).
- Os ADRs 0014–0016 trazem linhas novas para a tela (tabela da Decisão 12).

### Constraints
- ADR-0001: `ClientState` fica no Core, sem `UnityEngine`; a interface fica em `Kezor.Client.UI`.
- ADR-0009: UI Toolkit, layout por código, USS; sem UXML obrigatório.
- ADR-0008: Input Manager antigo por `InputK`; só mouse e teclado.
- `TcpClientConnection` lê numa thread e enfileira linhas numa `ConcurrentQueue`; o `ClientState` não é thread-safe.
- Unity 6.6: **never** `UxmlFactory`, `UxmlTraits`, `SetRuntimeInputBackend`. Elemento próprio, se precisar, com `[UxmlElement]`.

### Requirements
- TR-platform-004: HUD, janelas e login em UI Toolkit, só desenhando o estado do cliente.
- Meta de 100 jogadores por canal: até 100 placas de nome e barras na tela sem queda de quadro.
- Toda linha nova dos ADRs 0014–0016 aparece por um caminho já previsto.

## Decision

1. **Duas fontes, uma thread, uma ordem.**
   - No mundo, a fonte é o `ClientState`. Antes do mundo (entrada, login, seleção, criação, carregamento), a fonte é o `EntryState`
     (Decisão 13). As views só leem as duas.
   - As duas são lidas e escritas só na thread principal. A thread de rede só enfileira linhas; `KezorGame.DrainIncoming` aplica todas.
   - `KezorGame` ganha `[DefaultExecutionOrder(-100)]` e `UiRoot` `[DefaultExecutionOrder(100)]`. No mesmo quadro: rede → estado →
     eventos do mundo (`ProcessEvents`, `SyncViews`) → interface.

2. **Versão por área, que sobe só quando o valor muda.** O `ClientState` mantém um `int` por área. `Process` compara o valor novo com o
   antigo e só sobe a versão quando algum campo daquela área mudou (chegar a linha não basta). Áreas:
   - `MeVersion`: estrutura da ficha (classe, skills aprendidas, atalhos de skill, atalhos Q W E R, pontos livres, atributos);
   - `EffectsVersion`: lista de buffs e recargas (entrar ou sair um; o tempo restante é valor contínuo);
   - `InventoryVersion`, `EquipmentVersion`, `VaultVersion`, `TradeVersion`, `PartyVersion`, `ShopVersion`, `RankVersion`, `AscVersion`;
   - `GuildVersion` (guilda, membros e canal, aliança, saldo do cofre), `WarVersion`, `PromptVersion` (convites de grupo, troca, guilda,
     aliança, guerra e perguntas);
   - `EventVersion` (toasts e faixa de evento), `EntitiesVersion` (entidade entrou, saiu ou `!`), `MapVersion` (mapa, `MyId`, trânsito),
     `SiegeVersion` (lados e cores), `LogVersion` (sobe a cada linha de chat; substitui o `Log.Count`, o que conserta o chat parado);
   - por entidade: `EntityState.InfoVersion`, que sobe quando um `+` muda a ficha de um id conhecido (guilda, título, lado, loja).
   Os 6 nomes que já existem ficam. Vida, mana, experiência, ouro, vigor, escudo, posições e tempos **não** têm versão: são valor contínuo.

3. **Dois jeitos de desenhar, e só dois.**
   - **Estrutura** (lista, tabela, grade, linhas de convite, texto de placa): refaz só quando a versão de que depende muda. Listas longas
     reaproveitam elementos de um pool.
   - **Valor contínuo** (vida, mana, experiência, ouro, recarga, tempo de buff, placar e relógio da guerra, posição de placa, minimapa,
     posição do próprio herói): lido a cada quadro. Número vira texto só quando muda: `Kz.SetInt(label, ref last, value)`,
     `Kz.SetTime(label, ref last, seconds)` guardam o último valor e só formatam se ele mudou. Posição de placa usa `style.translate` com
     `UsageHints.DynamicTransform`, não `left/top`, para não recalcular o layout.
   - **Never** montar assinatura em texto, `string.Join`, LINQ, lambda ou lista nova por quadro para descobrir se mudou.
   - **Regime parado** = nenhuma linha nova da rede, nenhum clique e nenhum valor contínuo mudando. Nele, o quadro inteiro do `PlayerLoop`
     da interface (`UiRoot.Update` e o repaint do painel) **must** alocar 0 B de GC. Em combate, só o que mudou formata texto.

4. **Janelas.** `GameWindow` (que continua herdando de `KzWindow`, com moldura, arrasto e posição salva) vira um método-modelo:

   ```csharp
   public abstract class GameWindow : KzWindow
   {
       public abstract bool Wanted { get; }            // lê UiState
       public abstract void Close();                   // chama UiState/KezorGame
       protected abstract int StructureVersion { get; }
       protected abstract void Rebuild();              // estrutura
       protected virtual void TickValues() { }         // valor contínuo, sem alocar
       protected virtual void OnOpened() { }           // efeitos próprios ao abrir
       private int _seen; private bool _dirty = true;
       public void NotifyOpened() { _dirty = true; OnOpened(); }   // o WindowManager chama este, não um virtual
       public void Refresh()                                       // não virtual
       {
           int v = StructureVersion;
           if (_dirty || v != _seen) { _dirty = false; _seen = v; Rebuild(); }
           TickValues();
       }
   }
   ```

   `StructureVersion` é a soma das versões de que a janela depende, mais um `UiState.Version` para o estado que é só do cliente (aba,
   seleção da forja, filtro). Somar é seguro porque toda versão só sobe. O estado aberto/fechado e o estado só da interface saem do
   `KezorGame` para um `UiState` em `Kezor.Client.UI`. O `KezorGame` mantém os pedidos que abrir uma janela dispara (`GUILD INFO`,
   `ASC INFO`, ranking), chamados pelo `UiState`.

5. **Ações.** A view **never** chama `Send`. Toda ação é um método do `KezorGame` (`KezorGame.UiBridge.cs`), que monta o comando:
   `AcceptWar()`, `AcceptGuildInvite()`, `OpenShop(title)`, `Play(name)`, `CreateCharacter(...)`, `DeleteCharacter(name)` e os outros.

6. **Quem escreve no estado.** O `ClientState` muda só por `Process` e por métodos dele que sobem a versão certa: `Reset()` (desconectar:
   limpa entidades e `MyId`, sobe todas as versões), `AddLog(canal, texto)` (sobe `LogVersion`), `ClearPrompt(tipo)` (sobe
   `PromptVersion`), `CloseVault()`, `CloseShopView()`. A view **never** escreve campo do `ClientState` nem do `EntryState`; ela chama o
   método do `KezorGame`, que chama esses.

7. **Eventos.** `ClientState.Events` continua sendo a fila que o **mundo** consome em `ProcessEvents` (som, efeito, número de dano). A
   interface não lê essa fila. Avisos que a interface mostra (toast, faixa de evento) viram estado com `EventVersion` (uma lista curta de
   toasts com prazo em `LocalTime`).

8. **Placas.** `WorldLabels` mantém uma placa por entidade em pool, indexada pelo id, com um conjunto de ids reutilizado (sem lista nova
   por quadro). Com `EntitiesVersion` mudando, solta as placas de ids que saíram; com `!`, solta todas. O texto da placa só é refeito
   quando o `InfoVersion` da entidade muda. Placa fora da tela fica escondida, sem sair do pool. Tipo de entidade desconhecido não ganha
   placa (hoje cairia no ramo de herói, `WorldLabels.cs:89`).

9. **Respostas na ordem (ADR-0004), também com o `Realm`.** O cliente continua casando a resposta sem `@` com o callback mais antigo da
   fila. O servidor garante a ordem: enquanto uma sessão tem um pedido esperando o `Realm` (guilda, cofre, ranking, login, baú), o `World`
   **must** guardar as linhas seguintes daquela sessão, inclusive `PING`, e só tratá-las depois que a resposta do `Realm` for mandada.
   Registrado no ADR-0016 (Decisão 17). Teste: `GUILD INVITE` seguido de `SELL` na mesma sessão recebe as duas respostas nessa ordem.

10. **Texto de jogador.** Todo texto que veio de outro jogador (nome de herói e de guilda, chat, título e anúncio de loja, motivo de
    expulsão, texto de `ERR` que repete um nome) **must** passar por `Kz.Plain(text)`, que troca `<` e `>` como o chat faz hoje, antes de
    entrar num `Label` com rich text. Vale também para as telas de entrada (nome da guilda na seleção, mensagem de erro do login).

11. **Entrada e estado estático.**
    - A interface decide se o clique é dela por `UiRoot.PointerOverUi` e `LastUiPointerFrame`. Com um campo de texto em foco, os atalhos do
      jogo ficam desligados. `InputK` (ADR-0008) continua sendo a única leitura de teclado do jogo; a interface usa os eventos do UI
      Toolkit só dentro dela.
    - Campo `static` em `Kezor.Client` e `Kezor.Client.UI` (`UiRoot.Instance`, `SelectStage._instance`, `PromptsView._ask`,
      `KezorGame.PointerOverUi`, `Kz.ArtCache`, `MinimapTexture.Cache`, cache de sprites de `Items.cs`) **must** ser zerado num método
      `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`. Cache de `Texture2D` criado em código **must** ter
      `Object.Destroy` em cada textura antes de limpar. O `PanelSettings` criado em código é destruído no `OnDestroy` do `UiRoot`. Hoje o
      projeto tem `m_EnterPlayModeOptionsEnabled: 1` com `m_EnterPlayModeOptions: 0` (domain reload ligado); a regra vale para quando ele
      for desligado (política geral na revisão do ADR-0007).

12. **Linhas dos ADRs 0014–0016.**

    | Origem | Linha | Área | Tela |
    |---|---|---|---|
    | ADR-0014 | `@S <t>\|!` | `EntitiesVersion` (todas saem) | placas soltas; `SyncViews` destrói as `EntityView` |
    | ADR-0014 | `+;<ficha>` com id novo / conhecido | `EntitiesVersion` / `InfoVersion` | placa nova / texto da placa e do alvo |
    | ADR-0014 | `~;id;x;z;hp;maxhp;dir` | valor contínuo | posição, barra, minimapa |
    | ADR-0014 | `-;id;motivo` | `EntitiesVersion` | placa solta; o motivo vai para a `EntityView` |
    | ADR-0014 | `@ME` sem X/Z | `MeVersion`/`EffectsVersion` se mudou; o resto contínuo | ficha, ouro, atalhos. A posição própria, o minimapa, as coordenadas e o `InSafeZone` passam a ler `Entities[MyId]` |
    | ADR-0014/15 | `@WELCOME <id> <mapa>` | `MapVersion` (`MyId` pode mudar) | não limpa entidades |
    | ADR-0015 | `@EV TRANSIT;cerco` | `InTransit = true`, `MapVersion` | tela de carregamento até o `!` do `@S` (não no `@WELCOME`); enquanto `InTransit`, os métodos de ação só mandam `PING` |
    | ADR-0015 | `@TRADE CLOSE`, `@VAULT CLOSE`, `@EV PARTY;0;` | `TradeVersion`, `VaultVersion`, `PartyVersion` | fecham as janelas |
    | ADR-0015 | `+;S;id;tipo;lado;nível` e lado na ficha `P` | `EntitiesVersion`/`InfoVersion` | `EntityKind.Structure` com placa e barra; cor do nome pelo lado |
    | ADR-0015 | `@SIEGE SIDES` | `SiegeVersion` | cores e ícones dos lados |
    | ADR-0016 | `@GUILD nome\|cargo\|membro;cargo;online;canal\|…` (campo `canal` novo no fim; 0 = offline) e `@GUILD NONE` | `GuildVersion` | janela da guilda, "Canal N" ou offline |
    | ADR-0016 | `@ALLY principal\|g1,g2,g3` e `@ALLY NONE` (novo) | `GuildVersion` | aba da aliança |
    | ADR-0016 | `@GUILD VAULT <saldo>` (novo; lido antes do formato acima) | `GuildVersion` | saldo do cofre |
    | ADR-0016 | `@EV GINVITE`, `@EV WARINVITE`, `@EV ALLYINVITE;<guilda>;<líder>` (novo) | `PromptVersion` | faixas de convite |
    | ADR-0016 | `@EV WAR`, `@EV WAREND` | `WarVersion`; relógio contínuo | placar da guerra |
    | ADR-0016 | `@EV CHAT;guild\|alliance;…`, `RealmNotice`, "Você foi expulso", `ERR bloqueado na semana do cerco` | `LogVersion` | chat, com aba de aliança; `/a texto` sai como `ASAY texto` |
    | ADR-0016 | `WarUpdate`, `CastleTaxUpdate`, `GuildView` | não chegam ao cliente | o título e o estandarte da dona chegam pela ficha (`InfoVersion`); o imposto só aparece no preço que a loja já manda |
    | castle-siege.md | selo, placar e tempo do cerco | a definir no sistema 29 | HUD do cerco (Open Questions) |

    Fora da tabela: `@TOKEN` e `@BYE` (o `KezorGame` trata) e as linhas sem `@` (respostas, Decisão 9).

13. **Telas de entrada (`EntryState`).** Login, lista de servidores, seleção, criação e carregamento leem um `EntryState` em
    `Kezor.Client` com `EntryVersion`: etapa (`LoginStage`), erro de login, lista de personagens, servidores e canais sondados, prazo de
    reconexão. Só o `KezorGame` escreve nele, na thread principal. As sondagens de servidor que hoje rodam em `Task.Run` entregam o
    resultado numa `ConcurrentQueue` lida no `Update`, nunca escrevendo direto. As telas seguem as Decisões 3, 5 e 10: `Play`,
    `CreateCharacter` e `DeleteCharacter` são métodos do `KezorGame`, e nome de guilda e erro passam por `Kz.Plain`.

14. **Limpeza.** Sai `ToolkitHud` e o comentário sobre o IMGUI. O `docs/UI_GUIDE.md` §Arquitetura passa a listar as Decisões 1–6, 10 e 13.

### Architecture Diagram

```
thread de rede ──linha──▶ ConcurrentQueue ──┐        sondagem (Task.Run) ──▶ ConcurrentQueue ──┐
                                            ▼   (thread principal, [DefaultExecutionOrder(-100)])  ▼
                 KezorGame.Update: DrainIncoming → ClientState.Process / EntryState (sobem *Version se o valor mudou) → ProcessEvents → SyncViews
                                            │
                                            ▼   ([DefaultExecutionOrder(100)])
                 UiRoot.Update → telas de entrada (EntryVersion) · HudView · WorldLabels · PromptsView · WindowManager (só abertas)
                      estrutura: Rebuild se a versão mudou         valor contínuo: TickValues, número só formata se mudou
                                            │
                      ação ─────────────────┴──▶ KezorGame (método) ──▶ Send ──▶ servidor (respostas na ordem, Decisão 9)
```

### Key Interfaces

```csharp
// Kezor.Core.Net (sem Unity)
public sealed partial class ClientState
{
    public int MeVersion, EffectsVersion, InventoryVersion, EquipmentVersion, VaultVersion, TradeVersion, PartyVersion, ShopVersion,
               RankVersion, AscVersion, GuildVersion, WarVersion, PromptVersion, EventVersion, EntitiesVersion, MapVersion,
               SiegeVersion, LogVersion;
    public bool InTransit;
    public long GuildVaultGold;
    public void Reset();
    public void AddLog(string channel, string text);
    public void ClearPrompt(PromptKind kind);
    public void CloseVault();
    public void CloseShopView();
}
public sealed partial class EntityState { public int InfoVersion; }

// Kezor.Client
public sealed class EntryState { public int EntryVersion; /* etapa, erro, personagens, servidores, prazo de reconexão */ }

// Kezor.Client.UI
public sealed class UiState { public int Version; public bool IsOpen(UiPanel p); public void Toggle(UiPanel p); public void CloseAll(); }
public static partial class Kz
{
    public static string Plain(string text);                                  // escapa texto de jogador
    public static void SetInt(Label l, ref long last, long value);            // formata só se mudou
    public static void SetTime(Label l, ref int lastTenths, float seconds);
}
```

`GameWindow` está na Decisão 4.

### Implementation Guidelines
- `ClientState` e `EntryState` **must** ser lidos e escritos só na thread principal.
- Toda linha de `Process` que muda uma área **must** subir a versão daquela área, e só quando o valor muda; teste EditMode por linha da
  tabela da Decisão 12.
- View **must not** montar assinatura em texto nem alocar por quadro para descobrir mudança, nem formatar número que não mudou.
- View **must not** chamar `Send` nem escrever no `ClientState`/`EntryState`.
- Texto de jogador **must** passar por `Kz.Plain`.
- Código novo de UI **must never** usar `UxmlFactory`, `UxmlTraits` ou `SetRuntimeInputBackend`.
- Janela nova **must** seguir o `GameWindow` da Decisão 4 e entrar no `WindowManager`.

## Alternatives Considered

### Alternative 1: Data binding em tempo de execução do UI Toolkit (`dataSource`, `[CreateProperty]`)
- **Description**: as janelas se ligam a modelos de dados e o UI Toolkit atualiza os elementos.
- **Pros**: menos código de "olhar e escrever"; padrão oficial da Unity.
- **Cons**: o `ClientState` está no Core sem Unity (ADR-0001), então cada janela precisaria de um modelo no cliente copiando o estado;
  as 16 telas são montadas por código e teriam de ser reescritas; listas dinâmicas continuariam manuais.
- **Rejection Reason**: escolha de Alex Lima em 2026-11-29 pelo contador de versão; custo alto para o mesmo resultado. Pode ser revisto
  para uma janela nova isolada.

### Alternative 2: Eventos C# no `ClientState` (`GuildChanged`, `InventoryChanged`)
- **Description**: `Process` dispara eventos e as views se inscrevem.
- **Pros**: nada roda quando nada muda.
- **Cons**: a view roda no meio do `DrainIncoming`, antes de as outras linhas do quadro chegarem (estado pela metade); inscrições
  esquecidas vazam com Play Mode sem domain reload; a ordem entre inscritos fica implícita.
- **Rejection Reason**: o contador lido depois de toda a rede do quadro dá o mesmo ganho sem esses riscos.

### Alternative 3: Resposta correlacionada por id (`@REPLY <id>`) no protocolo
- **Description**: cada comando leva um id e a resposta volta com ele, em qualquer ordem.
- **Pros**: o servidor não precisa segurar linhas da sessão.
- **Cons**: muda o ADR-0004 e todo comando dos dois lados; o cliente antigo quebra.
- **Rejection Reason**: segurar as linhas da sessão no `World` enquanto o `Realm` responde (Decisão 9) mantém o protocolo como está, e o
  atraso é de 1 a 2 ticks num comando de texto.

### Alternative 4: Deixar como está
- **Description**: cada janela escolhe o seu jeito.
- **Pros**: nenhum trabalho agora.
- **Cons**: GC por quadro cresce com cada janela nova; o ADR-0016 troca as respostas de lugar; o sistema 29 e o 30 trazem mais telas.
- **Rejection Reason**: TR-platform-004 pede um caminho só, e a meta de 100 jogadores à vista pede orçamento.

## Consequences

### Positive
- Um caminho só de dados para toda tela, inclusive as de entrada.
- GC zero em regime parado; em combate, só o que mudou formata texto.
- Telas novas (cerco, aliança, cofre) entram sem decidir de novo; a tabela da Decisão 12 vira teste.
- A interface nunca mostra estado de um quadro atrás; respostas nunca trocam de callback.
- O chat volta a andar depois de 200 linhas.

### Negative
- Refatoração: 7 assinaturas, 58 `Send` nas views, as janelas para o método-modelo, as telas de entrada para o `EntryState`.
- O `ClientState` ganha 12 contadores, `InfoVersion` por entidade e a obrigação de comparar antes de subir.
- O `World` passa a segurar as linhas de uma sessão enquanto o `Realm` responde (ADR-0016 Decisão 17).

## Risks
- **Versão esquecida numa linha:** a janela não atualiza. Mitigação: o teste por linha da tabela da Decisão 12.
- **Sessão presa esperando o `Realm`:** se o `Realm` não responder, a sessão para de receber respostas. Mitigação: o `Realm` sempre
  responde (ADR-0010/0016); o teste de fila cobre `PING` depois de `GUILD INFO`.
- **Pool de placas crescer sem limite:** cresce só até o pico de entidades que o servidor manda (ADR-0014).

## Open Questions
- ~~PC de referência do cliente: a proposta acima precisa de confirmação de Alex Lima antes da medição.~~ Confirmado por Alex Lima em 2026-11-29.
- Linhas do selo, do placar e do tempo do cerco: definidas nas stories do sistema 29, seguindo a Decisão 12.
- O layout detalhado do HUD (QQ-08) fica para `/ux-design` na Pre-Production.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| systems-index (23) | HUD, janelas e login em UI Toolkit, só desenhando o estado do cliente | Decisões 1–8, 13 (TR-platform-004) |
| guilds-and-war.md | Dependencies: HUD usa `@GUILD`, `@EV WAR`, `WARINVITE`, `WAREND`, nome da guilda no snapshot | Decisões 2 e 12 |
| castle-siege.md | Telas do cerco (lados, estruturas, trânsito) | Decisão 12 (`SiegeVersion`, `InTransit`, `EntityKind.Structure`) |
| social-economy.md | Ranking, loja pessoal e troca na tela | Decisões 2–4 (`RankVersion`, `ShopVersion`, `TradeVersion`) |

## Performance Implications
- **CPU**: no PC de referência, `ProfilerMarker("Kezor.UI")` (em volta do `UiRoot.Update`) ≤ 1,0 ms de mediana em 300 quadros, e o
  marcador de layout e repaint do painel do UI Toolkit ≤ 1,5 ms, com 100 placas e 4 janelas abertas. Refazer uma janela ≤ 2 ms.
- **GC**: 0 B por quadro em regime parado (Decisão 3), medido no `PlayerLoop` inteiro.
- **Memória**: pools de placas e linhas; nada cresce por quadro.
- **Rede**: nenhuma mudança.

## Migration Plan
1. `DefaultExecutionOrder`, sair o `ToolkitHud`, reset dos `static`, destruir o `PanelSettings`. Pronto quando: entrar e sair do Play
   duas vezes não duplica nada.
2. Versões que comparam, `Reset()`/`AddLog()`/`ClearPrompt()`, `InfoVersion`, `LogVersion` (conserta o chat) e o teste por linha da
   tabela da Decisão 12. Junto com o passo 5 do ADR-0014 ou depois dele. Pronto quando: o teste EditMode passa.
3. `Kz.Plain` em todos os textos de jogador, inclusive nas telas de entrada. Pronto quando: o teste do `Kz.Plain` passa e a revisão não
   acha texto de jogador sem ele.
4. `UiState`, `EntryState` e os métodos de ação no `KezorGame` (os 58 `Send`). Pronto quando: `grep "Send("` em `Client/UI` não acha nada.
5. `PromptsView`, `HudView` e `WorldLabels` com versão, `Kz.SetInt`/`SetTime` e `style.translate`. Pronto quando: o teste de GC passa só
   com o HUD.
6. `GameWindow` como método-modelo, janela a janela. Pronto quando: o teste de GC passa com 4 janelas abertas.
7. Servidor: Decisão 17 do ADR-0016 (linhas seguradas enquanto o `Realm` responde), junto com o passo 3 da migração dele.
8. Medição no PC de referência e o `UI_GUIDE.md`. Resultado em `production/qa/`.

## Validation Criteria
- EditMode: cada linha da tabela da Decisão 12 aplicada ao `ClientState` sobe a versão indicada; a mesma linha repetida com o mesmo
  valor não sobe nada; `@S !` sobe `EntitiesVersion`; `@EV TRANSIT` liga `InTransit`, `@WELCOME` não desliga e o `!` desliga.
- EditMode: 250 linhas de chat seguidas sobem `LogVersion` 250 vezes (o chat não para em 200).
- EditMode: `Kz.Plain("<color=red>x</color>")` não contém `<` nem `>`.
- EditMode (servidor): `GUILD INVITE` seguido de `SELL` e `PING` na mesma sessão recebem as respostas nessa ordem.
- PlayMode: teste com `Is.Not.AllocatingGCMemory()` em volta de um quadro da interface com um `ClientState` de fixture (100 entidades,
  inventário, guilda e ranking abertos), depois de 60 quadros de aquecimento.
- PlayMode, build de desenvolvimento no PC de referência: os tempos da seção Performance.
- PlayMode: com domain reload desligado, entrar e sair do Play duas vezes não deixa janela, placa nem `PanelSettings` duplicado.
- Revisão de código: sem `string.Join`, `.Select(` nem `new List` dentro de `Tick`/`Refresh`/`TickValues` em `Client/UI`; sem `Send(` em
  `Client/UI`.

## Related
- ADR-0009 (UI Toolkit; aponta para a Engine Compatibility deste ADR)
- ADR-0004 (respostas na ordem), ADR-0008 (entrada), ADR-0014 (`@S !`, `@ME` sem X/Z), ADR-0015 (`@EV TRANSIT`, entidade `S`),
  ADR-0016 (linhas novas e Decisão 17)
- Revisão do ADR-0007 (política geral de `static` com Play Mode sem domain reload)
- `docs/UI_GUIDE.md`; `architecture.md` (TR-platform-004, Required ADR 8, QQ-06, QQ-08)
