# Kezor — Crônicas de Brasalume

ARPG online isométrico de **fantasia sombria low poly**, feito em **Unity (C#)** com **servidor autoritativo**.
Mecânicas clássicas do gênero (atributos por ponto, renascimento, refino +0~+15 com runas, forja com chance de falha,
itens Ascendentes, combos, PvP, grupo, evento de invasão), com **mundo, classes, itens, monstros e arte 100% originais**.

> Este *vertical slice* tem 4 mapas (Vale de Brasalume com a vila e o Bosque Cinzento, Pântano de Turfa Negra, a masmorra Cripta de Vidro Negro e a Escarpa da Geada Rubra, nível 80+), 7 classes, 23 monstros (incluindo 2 ecos invocáveis),
> ~45 itens, 4 runas, 2 receitas de forja e 2 eventos (Invasão das Cinzas no Vale e Fenda da Geada Rubra na Escarpa, com prêmio para quem mais causou dano). Tudo é gerado por código (malhas low poly procedurais), sem assets externos.

## Como jogar no Unity
1. Abra a pasta `C:\MuProtoUnity` no **Unity Hub** (Add ▸ Add project from disk). Use o **Unity 6 (6000.6.7f1)**, a versão do projeto (URP 17.6).
2. Abra qualquer cena (a vazia serve) e aperte **Play**. O jogo se monta sozinho (`KezorGame` se cria automaticamente).
   - Opcional: menu **Kezor ▸ Criar cena do jogo (cliente)** salva `Assets/Scenes/Kezor.unity` e coloca no Build Settings.
3. O jogo é **só multiplayer** (como os MMOs clássicos). Antes do Play, ligue o servidor: duplo clique em
   `Tools\Iniciar-Servidor.bat` e deixe a janela preta aberta. No jogo, escolha o servidor **Kezor** na lista e clique **Continuar**.
   O endereço do servidor vai dentro do jogo (`Assets/StreamingAssets/servers.json`): ninguém digita IP.
4. Na primeira vez marque **Criar conta nova**, digite conta e senha (6+ caracteres) e clique **Criar conta e entrar**.
   Depois crie seu herói na tela de seleção e clique **Entrar**. Nas próximas vezes é só conta e senha.
   - Heróis do antigo “Jogar local” foram copiados para o servidor deste PC na conta **jogadorlocal**, senha **kezor-local**.

Se a Unity pedir para mudar o *Active Input Handling*, deixe em **Input Manager (Old)** ou **Both** (o cliente usa `UnityEngine.Input`).

### Controles
| Ação | Comando |
|---|---|
| Andar | clicar/segurar no chão |
| Atacar (contínuo) | clicar no monstro |
| Skill | teclas **1-9 e 0** escolhem o atalho, **botão direito** usa no alvo (buffs, estandartes e ecos não precisam de alvo). Na janela **C**, mouse sobre a skill + **Ctrl + número** põe no atalho |
| Aprender skill | use o **orbe/pergaminho** da skill na mochila (cai de monstros; os básicos a Mercadora Tália vende). Arma ou escudo com **Skill** dá a skill dele enquanto equipado |
| Poções | **Q W E R** (atalhos; arraste a poção da mochila para o slot) |
| Montar / desmontar | **X** (com montaria equipada) |
| Alvo e grupo | **Tab** trava no monstro mais perto (de novo: o próximo) · **F** ataca o alvo travado · **Y** assiste o líder do grupo |
| Viajar | portais fora do portão leste ou `/warp` (lista), `/warp PANTANO`, `/warp CRIPTA`, `/warp VALE` |
| Baú | fale com **Ilsa, a Guardiã** na praça; arraste itens entre o baú e a mochila |
| Troca | **T** com o mouse sobre outro jogador (ou `/trade Nome`); travar e depois confirmar |
| Guilda | **G** abre a guilda; fundar com **Hadrik** na praça; chat da guilda `/g texto`; guerra: `/guild war NomeDaGuilda` |
| Loja pessoal | **B** monta a barraca (só na vila); clique num vendedor para ver a vitrine |
| Ranking | **K** (geral, por classe e de guildas) |
| Pegar item | clicar no item ou **Espaço** |
| Janelas | **C** personagem · **I** inventário · **P** grupo · **G** guilda · **N** crafting · **A** Árvore da Ascensão · **K** ranking · **B** / **U** loja de venda / de compra · **M** mapa e viagem · **O** opções · **H** ajuda · **Esc** fecha |
| Trocar teclas | **O** (Opções) ▸ Teclas: clique na tecla da ação e aperte a nova (as letras acima são as de fábrica). Mouse, Ctrl, Enter e Esc ficam fixos |
| Chat | **Enter** (`/p texto` = grupo · `/g texto` = guilda · `/w Nome texto` = sussurro · `/online` = quem está jogando · `/eventos` = horários dos eventos · `/comando` envia um comando cru, ex.: `/gm level 50`) |
| Trocar personagem / servidor | **O** (Opções) ▸ Conexão |
| Câmera | livre: **botão direito** (ou do meio) arrastando gira e inclina · **setas** giram · roda = zoom (2,6 a 40 m) · **Home** = atrás do herói · ao andar ela volta devagar para as costas do herói (Opções ▸ Câmera) |

NPCs da vila: **Mercadora Tália** (loja/venda), **Ferreiro Bram** (Forja Arcana e reparo), **Sentinela Orvo**.

### Classes
| Classe | Papel |
|---|---|
| Guardião Rúnico | linha de frente, combo de skills |
| Arcanista do Véu | magia em área |
| Patrulheiro Selvagem | arco, à distância |
| **Lâmina Arcana** | híbrido: força e energia somam no mesmo golpe |
| **Comandante do Estandarte** | lança e estandartes com auras para o grupo; ordens em área |
| **Invocadora de Ecos** | até 2 ecos que lutam por ela; maldições de lentidão e dano contínuo |
| **Punho de Brasa** | manoplas, ataques rápidos e o Fluxo de Brasa (5 golpes seguidos = explosão) |

Detalhes, números e o teste de equilíbrio em `docs/DESIGN.md`.

### Interface
Interface em **UI Toolkit** com estilo próprio (carvão, metal envelhecido e brasa), guia em `docs/UI_GUIDE.md`:
HUD com orbes animadas, barra de skills com recarga radial, buffs com timer, quadro do alvo, minimapa redondo, chat com abas e
toasts; 14 janelas arrastáveis (posição salva) com tooltip de item com comparação e arrastar/soltar; telas de login, seleção e criação com
o herói 3D grande no pátio noturno (troca com setas, arrastar gira); tela de carregamento entre mapas. Escala automática de 720p a 4K e opção de escala (O).
Arte da interface e ícones são gerados em código: menus **Kezor ▸ Gerar arte da UI** e **Kezor ▸ Gerar ícones**.

### Multiplayer (o único modo)
Todo mundo entra do mesmo jeito: **servidor → conta e senha → seleção de personagem → mundo** dividido com os outros jogadores
do canal (todos se veem, conversam, formam grupo, trocam itens, fazem guilda e PvP). O servidor é autoritativo: toda regra roda
nele e os saves ficam no servidor. A tela de login mostra a lista oficial de servidores, que vai dentro do jogo
(`Assets/StreamingAssets/servers.json`: nome, endereço e canais), com população e ping de cada canal.
- Para testar, o servidor roda neste PC (`Tools/Iniciar-Servidor.bat`, endereço `127.0.0.1`). A conta GM informada nele tem
  `/gm level 50`, `/gm gold 10000000`, `/gm runes`, `/gm event`, `/gm rift`, `/gm heal`, `/gm item <id> [nível]`, `/gm kit [refino]` (pontos e equipamento da faixa do nível, com poções em Q e W: depois de `/gm level`, para testar o `/ritmo`) e os comandos de moderação.
- Para os amigos, publique no VPS (`Tools/Publicar-Servidor.bat`): ele troca o endereço do servidor Kezor no `servers.json` pelo IP do
  VPS. Gere o build depois disso e mande a pasta.

**Testar com 2 jogadores sozinho:** com o servidor ligado, dê Play no Unity e abra também um build do jogo (File ▸ Build And Run).
Entre com outra conta no build.

Se ninguém mandar nada por 60 s (cabo puxado, jogo travado) o servidor derruba a conexão e salva o herói; o jogo manda um PING a
cada 10 s, então isso só acontece quando a conexão morreu de verdade. Uma conta só pode estar conectada uma vez.

## Servidor dedicado
- **Ligar o servidor neste PC**: duplo clique em `Tools/Iniciar-Servidor.bat` e escolha o servidor Kezor na lista do jogo (o endereço vai dentro do jogo, em `StreamingAssets/servers.json`) (guia, e o que deixa a conexão robusta: `docs/SERVIDOR-E-CLIENTE.md`).
- **Online 24h num VPS**: duplo clique em `Tools/Publicar-Servidor.bat` (monta, envia e instala; guia completo em `docs/SERVIDOR-ONLINE.md`).
- **Moderação**: contas GM usam `/gm kick|ban|unban|mute|unmute|info|goto|bring|aviso` no chat; tudo vai para o registro diário do servidor (veja "Moderação (GM) e registros" em `docs/SERVIDOR-ONLINE.md`).
- **Sem Unity** (recomendado para deixar ligado): `cd Build && dotnet run --project Headless -- 55901 --gm-account SuaConta`
  (`--gm-account` dá GM a uma conta e pode repetir; `--gm` dá GM para todos, só para teste). Todo jogador entra com conta e cria até
  5 personagens. Os saves ficam num **banco SQL**: SQLite em `data/kezor.db` (padrão) ou MySQL/MariaDB com
  `--db "mysql:Server=...;Database=kezor;User ID=...;Password=..."` (`--db json` volta para arquivos). Saves `.json` antigos da pasta
  `data/` são importados sozinhos na primeira vez. Nome, canal e limite: `--name`, `--channel`, `--max`.
- **No Unity**: menu **Kezor ▸ Criar cena do servidor dedicado** (usa `ServerBootstrap`) e gere um build *Dedicated Server*.
- Dá para testar na mão com `telnet`/`nc localhost 55901` e digitar `HELP`.

## Testes
- `cd Build && dotnet test Tests/Kezor.Tests.csproj` (875 testes em 2026-12-02, 5 pulados sem MySQL; entre eles: guia da primeira hora, aviso da morte com o monstro e o nível, Lodos no portão mais perto da Fonte, pergaminhos da primeira hora (10 passos até o nível 20, prêmios, salvamento), conexão robusta pela rede (versão, volta depois de queda sem senha, conexão fantasma, freio de senha, limite por IP, motivo de saída, jogador lento), moderação por GM pela rede (expulsar, banir, desbanir, silenciar, ir até / trazer), Escarpa e evento da Fenda (ondas, Colosso, prêmio por dano), banco SQL (SQLite e MySQL: contas, heróis, guildas, ranking, reinício do servidor, importação dos JSON, backup), multiplayer por TCP de verdade (vários jogadores se vendo, chat, sussurro, grupo, trocar de personagem, conta duplicada, queda por inatividade, GM por conta), inventário em grade (encaixe, cheio, mover, troca, baú, equipar, migração), interface (buffs e recargas no protocolo), 7 classes e simulação de DPS, estandartes, ecos, maldições, Fluxo de Brasa, combate, itens, runas, forja, conjuntos, IA com A*, troca, guildas, loja pessoal, ranking, guerra de guildas, asas, montarias, mascotes, aparência, mapas e portais, baú, contas e saves, movimento e colisão, IA, drops, grupo, PvP, evento, protocolo TCP e cultura pt-BR).
- No Unity: **Window ▸ General ▸ Test Runner ▸ EditMode**.
- `Build/ClientCheck` compila o cliente fora do Unity (referências do UnityEngine via NuGet) para pegar erros cedo. Sem o Unity 6
  instalado, ele usa tipos falsos da URP e do Painter2D (`Build/ClientCheck/Stubs/`) para o compilador conferir o corpo de todos os
  métodos; sobram só os erros conhecidos do pacote antigo: `MeshGenerationContext.painter2D` (4) e `TextField.textEdition` (5).
  Qualquer outro erro é novo.
- `Build/Bots`: bots de carga pela rede (`dotnet run -c Release --project Bots -- --count 100 --scenario combate`), para os soaks
  (`production/epics/soak-100-bots`).
- `Build/Ritmo`: herói simulado num servidor sem rede que mede abates por minuto por faixa, classe e refino
  (`design/balance/ritmo-de-abates.md`).

## Estrutura
```
Assets/
  Scripts/Core/      regras do jogo em C# puro (sem UnityEngine): roda no cliente, no servidor dedicado e nos testes
    Characters/ Combat/ Items/ World/ Server/ Net/
  Scripts/Client/    Unity: KezorGame (entrada/rede), HUD IMGUI, WorldBuilder, Models, EntityView, Effects, ServerBootstrap
  Scripts/Editor/    menu "Kezor"
  Shaders/           Kezor/LowPoly (cor por vértice + luz flat + névoa; funciona no Built-in e no URP)
  Tests/EditMode/    testes NUnit
Build/               csproj para servidor dedicado, testes e checagem do cliente sem Unity
docs/                ARQUITETURA.md e DESIGN.md
_old_prototype/      protótipo anterior (MuProto), guardado fora de Assets para referência
```

## Arte
Os modelos são **low poly feitos no Blender**: a fonte é `Art/Kezor_Models.blend`, gerada pelos scripts de
`Art/scripts/` (`kezor_lib.py`, `kezor_humans.py`, `kezor_monsters.py`, `kezor_env.py`), e `kezor_export.py`
exporta os FBX para `Assets/Resources/Models/<Classes|Monsters|Npcs|Environment>/`. As cores vão na **cor de vértice**
(alfa < 0,5 = emissivo), e todos os modelos usam o material único `Kezor/LowPoly`.
Prévias: `Art/previews/`. Detalhes de eixos, hierarquia e nomes: `Art/PROGRESSO.md`.

- `Scripts/Client/ModelLibrary.cs` carrega os prefabs com `Resources.Load` e monta o `Rig` pelos nomes dos filhos
  (`Body` → `Head`, `ArmL`, `ArmR`, `LegL`, `LegR`, `Leg0..N`, `Orb0..N`). `StaticBatch` combina instâncias de cenário por chunk.
- `Scripts/Editor/ModelImportPostprocessor.cs` configura a importação: escala 1, hierarquia preservada,
  sem animação nem materiais, e Read/Write ligado só em Environment.
- **Fallback procedural:** se um FBX não existir, ou se o cenário não tiver Read/Write, `Models.cs` e `WorldBuilder.cs`
  montam o modelo antigo com `MeshBuilder` (`Scripts/Client/LowPoly.cs`). Terreno, lanternas, barraca, forja,
  itens no chão e efeitos continuam procedurais. `ModelLibrary.Enabled = false` força tudo procedural.

Mais detalhes: [docs/ARQUITETURA.md](docs/ARQUITETURA.md) · [docs/DESIGN.md](docs/DESIGN.md)
