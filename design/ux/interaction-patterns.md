# Interaction Pattern Library

> **Status**: In Design
> **Author**: Alex Lima + ux-designer
> **Last Updated**: 2026-11-30
> **Version**: 1.0
> **Engine**: Unity 6.6 (6000.6.7f1)
> **UI Framework**: Unity UI Toolkit (ADR-0008), tema em `Assets/Resources/UI/Kezor.uss` e `KezorPremium.uss`
> **Related Documents**:
> - `design/art/art-bible.md` — padrões visuais
> - `docs/UI_GUIDE.md` — paleta, tipografia, medidas e estados (a fonte das medidas usadas aqui)
> - `design/accessibility-requirements.md` — compromissos de acessibilidade (Basic reforçado)
> - `design/ux/[screen].md` — specs de tela que citam estes padrões
>
> **Template**: Interaction Pattern Library

> Toda UX spec de tela cita um padrão daqui pelo nome ("usa Janela do jogo") em vez de repetir hover, arrasto, Esc e
> sons. Se uma tela precisar de um comportamento novo, ele entra aqui antes ou junto com a spec que o usa.
>
> **Status**:
> - **Draft**: especificado, ainda não existe no código
> - **Stable**: existe no código e está em uso em pelo menos uma janela (o jogo ainda não foi lançado; "Stable" quer
>   dizer "implementado e usado", não "validado com jogadores")
> - **Deprecated**: sendo retirado

---

## Overview

A interface do Kezor é de um ARPG online de clique para mover, só teclado e mouse. O mundo fica no centro; a interface
mora nas bordas (`UI_GUIDE`, princípio 1). Quase tudo é **janela flutuante** que abre por tecla, não tela cheia com
pilha de navegação: não há "voltar", há abrir e fechar. As decisões que já existem no código e que este documento
fixa como regra:

- **Teclado para abrir, mouse para agir.** Cada janela tem uma tecla (C, I/V, P, G, K, B, M, O, H/F1, A). Dentro da
  janela, tudo se faz com o mouse.
- **Clique direito é o atalho.** Na mochila, equipa ou usa; no equipamento, desequipa; no atalho, limpa; durante um
  arrasto, cancela.
- **Nada bloqueia o mundo.** Não há modal que pare o jogo. Perguntas aparecem numa faixa com Aceitar e Recusar, e o
  herói continua exposto.
- **Esc fecha tudo.** Um toque em Esc fecha todas as janelas abertas. No chat, Esc só limpa e sai do campo.
- **Digitar suspende os atalhos.** Com o foco num campo de texto, nenhuma tecla de jogo dispara.
- **A cor nunca vai sozinha** (`design/accessibility-requirements.md`): todo padrão que usa cor para sinalizar tem um
  segundo sinal (texto, ícone, forma ou número).

Os patterns abaixo foram tirados do código atual (`Assets/Scripts/Client/UI/`, `KezorGame.cs`) e do `UI_GUIDE`.
Ainda não existe nenhuma UX spec de tela; a coluna "Used In" cita as janelas do código.

### How to Use This Library

**Ao desenhar uma tela**: procure no catálogo antes de inventar. Cite o padrão pelo nome na spec. Se nada servir,
proponha um padrão novo aqui.

**Ao implementar uma tela**: a spec diz "usa [Padrão]"; o comportamento completo e a classe do código estão aqui.

**Ao revisar uma spec**: todo elemento interativo cita um padrão daqui ou traz a especificação completa. "Botão
padrão" não vale como referência.

**Ao mudar um padrão Stable**: procure todas as janelas que o usam, avalie o impacto e atualize este documento junto
com o código.

---

## Pattern Catalog

### Pattern Catalog Index

| Pattern Name | Category | Description | Used In (Screens) | Status |
|-------------|----------|-------------|------------------|--------|
| Botão | Input | Ação com estados normal, hover, pressionado, desabilitado; variantes primária e pequena | Todas as janelas | Stable |
| Confirmação em dois cliques | Input | O segundo clique no mesmo botão, dentro de um prazo, confirma uma ação que custa algo | Venda na loja do NPC, loja própria | Stable |
| Troca em duas travas | Input | Cada lado trava a oferta, e só então os dois confirmam | Troca | Stable |
| Toggle | Input | Liga/desliga com rótulo | Opções | Stable |
| Slider | Input | Valor contínuo com o valor escrito ao lado | Opções (escala, volumes, bloom) | Stable |
| Abas | Navigation | Linhas de abas de texto que trocam o conteúdo da janela | Ranking | Stable |
| Campo de texto e chat | Input | Enter abre e envia, Esc limpa e sai; atalhos suspensos enquanto digita | Chat, login, criação de herói | Stable |
| Janela do jogo | Layout / Navigation | Janela flutuante com tecla, título arrastável, X, posição salva | 15 janelas do `WindowManager` | Stable |
| Faixa de pergunta | Feedback | Pergunta não bloqueante com Aceitar e Recusar | Convites de grupo, troca, guilda, guerra; largar item valioso | Stable |
| Aviso (toast) | Feedback | Faixa no alto da tela, some sozinha, no máximo 3 | Nível, mapa, evento, convite, guerra | Stable |
| Dica de item | Feedback | Nome, refino, opções, conjunto e comparação com o equipado | Mochila, equipamento, lojas, cofre, troca | Stable |
| Dica de skill | Feedback | Nome, custo, recarga e efeito | Atalhos, janela Personagem | Stable |
| Casa da grade | Game-Specific | Grade de casas de 40 px onde o item ocupa w × h | Mochila, cofre, loja própria, troca | Stable |
| Arrastar item | Game-Specific | Pegar, mover e soltar item entre grades, equipamento e atalhos | Mochila, cofre, equipamento, atalhos Q W E R, lojas | Stable |
| Atalho de skill | Game-Specific | Casa da barra com recarga radial, segundos e tinta de sem mana | Barra da base (1–0) | Stable |
| Atalho de consumível | Game-Specific | Casa Q W E R abastecida por arrasto da mochila | Barra da base | Stable |
| Orbe de vida e mana | Game-Specific | Líquido animado com o número escrito | HUD | Stable |
| Barra de valor | Game-Specific | Barra fina com preenchimento; experiência segmentada com % | HUD (experiência, Vigor, Escudo) | Stable |
| Quadro do alvo | Game-Specific | Nome, nível, vida em número e barra do alvo | HUD | Stable |
| Ícone de buff | Game-Specific | Ícone com tempo embaixo; aura sem tempo e com borda | HUD | Stable |
| Número de dano | Game-Specific | Número flutuante sobre o alvo | Combate | Stable |
| Placa de nome | Game-Specific | Nome, guilda e sinais sobre o herói no mundo | Mundo | Stable |
| Placar de evento | Game-Specific | Painel fixo com placar e tempo restante | Guerra de guildas; cerco e eventos (planejado) | Stable (guerra) / Draft (cerco) |
| Minimapa | Game-Specific | Mapa redondo com norte e nome do mapa | HUD | Stable |
| Esc e fechar | Navigation | Esc fecha todas as janelas; no chat, só sai do campo | Todas | Stable |
| Foco e frente | Navigation | Janela aberta vem para a frente; campo focado bloqueia atalhos | Todas | Stable |
| Erro do servidor | Feedback | Como uma recusa chega ao jogador | Chat (linha `err`) | Stable (parcial) |
| Reconexão | Feedback | Estado de conexão perdida e nova tentativa | Login, jogo | Stable |
| Lista vazia | Feedback | Texto explicando o vazio e como encher | Lojas, cofre, guilda | Draft |

---

## Patterns

### Standard Control Patterns

#### Botão

**Category**: Input
**Status**: Stable
**Used In**: todas as janelas
**Código**: `Kz.Btn(texto, ação, classes)`; classes `kz-btn`, `kz-btn--primary`, `kz-btn--small`

**Description**: o botão do Kezor é uma chapa de ferro chanfrada com aro de bronze. A variante primária marca a ação
principal da janela (uma por janela, no máximo). A pequena serve para linhas de lista e para a faixa de pergunta.

**Specification**:

| State | Visual (`UI_GUIDE`) | Notes |
|-------|--------|-------|
| Normal | ferro com aro de bronze | — |
| Hover | ferro mais claro, aro bronze claro, brilho de brasa embaixo | Sem som de hover (evita cansar no grind) |
| Pressionado | ferro escuro, aro âmbar | A ação dispara no clique (soltar), não no apertar |
| Desabilitado | cinza sem brilho, texto `--text-off` | O texto do botão diz por quê quando dá (ex.: "Selecione um item da mochila para vender") |

- Botões que pedem uma ordem levam o número no texto ("1. Travar oferta", "2. Confirmar troca").
- Ação que custa ouro ou item escreve o valor no próprio botão ("Vender Espada +7 por 12.400").

**Accessibility**: o estado desabilitado muda o texto e o brilho, não só a cor. Alvo mínimo de clique de 28 px na
referência de 1600×900. Escala com a "Escala da interface".

**When to Use**: toda ação de um clique dentro de uma janela.
**When NOT to Use**: ações que se perdem sem volta (use Confirmação em dois cliques) ou que dependem do outro jogador
(use Troca em duas travas).

---

#### Confirmação em dois cliques

**Category**: Input
**Status**: Stable
**Used In**: venda ao NPC (`KezorGame.SellSlot`), venda pela loja própria (duplo clique)

**Description**: ação que custa algo de verdade e não se desfaz se confirma com um segundo clique no mesmo lugar, sem
abrir caixa de diálogo. O primeiro clique arma e mostra o que vai acontecer; o segundo, dentro do prazo, executa.

**Specification**:
- Prazo: **10 s** entre o primeiro e o segundo clique (`social-economy.md`). Depois disso, desarma.
- Armado, o botão ou o item mostra o texto do efeito ("Clique de novo para vender por 12.400").
- Clique em outro item ou Esc desarma.
- Som de aviso (`ui_warn`) ao armar; som de moeda ao executar.

**Accessibility**: 10 s é bem acima do mínimo de 5 s de leitura. O estado armado é texto, não só cor.

**When to Use**: venda, destruir item, sair da guilda.
**When NOT to Use**: Forja (o risco já é a escolha do jogador e está escrito na janela antes do clique); largar item
valioso no chão usa a Faixa de pergunta.

---

#### Troca em duas travas

**Category**: Input
**Status**: Stable
**Used In**: Troca (`TradeWindow`)

**Description**: quando duas pessoas precisam concordar, cada uma trava a sua oferta, e o botão de confirmar só liga
depois que as duas travaram. Mudar a oferta destrava os dois lados.

**Specification**:
- "1. Travar oferta" → "2. Confirmar troca". O 2 fica desabilitado até os dois lados travarem.
- A linha de estado de cada lado diz em texto: aberta, travada, confirmada.
- O servidor faz a troca só quando os dois confirmaram (ADR-0010).

**Accessibility**: estado sempre em texto.

**When to Use**: toda ação que move itens entre dois jogadores.
**When NOT to Use**: compra na loja de outro jogador (o preço já está fixo; use Botão).

---

#### Toggle

**Category**: Input
**Status**: Stable
**Used In**: Opções (minimapa, interface clássica, VSync, tela cheia, bloom)
**Código**: `new Toggle(rótulo)` com a classe `kz-toggle`

**Specification**: o rótulo diz o que fica ligado ("Mostrar minimapa"), nunca uma negação. Efeito na hora, salvo em
PlayerPrefs. Quando o efeito só vale depois (ex.: glifos da interface clássica), o rótulo ou a linha de baixo avisa.

**Accessibility**: a marca do toggle muda de forma (vazio/marcado), não só de cor.

---

#### Slider

**Category**: Input
**Status**: Stable
**Used In**: Opções (escala da interface, volume geral, efeitos, ambiente, interface, intensidade do bloom)
**Código**: `new Slider(min, max)` com `kz-slider` e um `Label` acima com o valor

**Specification**:
- O valor atual aparece em texto acima do controle (ex.: "Escala da interface: 110%").
- A escala anda em passos de 5%; volumes de 0 a 100%.
- Efeito na hora, salvo em PlayerPrefs.

**Accessibility**: a escala da interface vai de 75% a 150% (meta do `accessibility-requirements.md`; hoje 80%–140%).

---

#### Abas

**Category**: Navigation
**Status**: Stable
**Used In**: Ranking (Geral, Guildas e uma aba por classe, em linhas de 5)

**Specification**: aba ativa com aro âmbar e texto `--text`; inativas com texto `--text-2`. Clique troca o conteúdo e,
quando os dados vêm do servidor, pede a página nova (`OpenRanking`). A janela lembra a última aba aberta.

**Accessibility**: a aba ativa muda o aro e o peso do texto, não só a cor.

---

#### Campo de texto e chat

**Category**: Input
**Status**: Stable
**Used In**: chat da HUD, login, criação de herói

**Specification**:
- Enter (ou Enter do teclado numérico) abre o chat; com texto, envia.
- Esc limpa o campo e tira o foco, sem fechar janelas.
- Enquanto um campo tem foco, nenhum atalho de jogo dispara (`GUIUtility.keyboardControl`).

**Accessibility**: o chat segue a escala da interface. Corpo de 14 px na referência.

---

### Game-Specific UI Patterns

#### Janela do jogo

**Category**: Layout / Navigation
**Status**: Stable
**Used In**: Personagem (C), Mochila (I ou V), Cofre, Troca, Loja do NPC, Forja, Grupo (P), Guilda (G), Ranking (K),
Loja própria (B), Loja de outro jogador, Mapa (M), Opções (O), Ajuda (H ou F1), Ascensão (A)
**Código**: `KzWindow` / `GameWindow`, gerenciadas pelo `WindowManager`

**Description**: toda tela de jogo é uma janela flutuante sobre o mundo, nunca tela cheia.

**Specification**:
- A tecla abre e fecha (alterna). Janelas de NPC (Loja, Forja, Cofre) abrem pelo clique no NPC.
- Arrasta pelo título; a posição fica salva por janela em PlayerPrefs.
- Fecha no X ou com Esc (Esc fecha todas).
- Ao abrir: vem para a frente, toca `ui_open`; ao fechar, `ui_close`.
- Moldura facetada com faixa de título em Cinzel (`UI_GUIDE`); painel com padding de 12 px.
- O conteúdo se atualiza a cada quadro enquanto aberta (`Refresh`); a janela só lê o `ClientState` e chama o
  `KezorGame` (regra de arquitetura do `UI_GUIDE`).

**Accessibility**: a escala da interface vale para todas. Testar em 75% e 150% que a janela inteira cabe em
1366×768. Teclas de janela entram no remapeamento.

**When to Use**: todo conteúdo que o jogador abre e fecha.
**When NOT to Use**: informação que precisa estar sempre visível (vai na HUD) ou pergunta de sim/não (Faixa de pergunta).

---

#### Faixa de pergunta

**Category**: Feedback
**Status**: Stable
**Used In**: convite de grupo, troca, guilda, declaração de guerra (só para o líder), largar item valioso no chão
**Código**: `PromptsView`, `PromptsView.Ask(texto, sim)`

**Description**: pergunta de sim/não que não para o jogo. Aparece numa coluna de faixas na HUD com Aceitar e Recusar.

**Specification**:
- Várias faixas podem estar abertas ao mesmo tempo; a pergunta local (`Ask`) vai no topo.
- A faixa fica até o jogador responder ou o convite expirar no servidor. Não some por tempo no cliente.
- O nome de quem convida vem destacado em cor e sempre escrito; a frase diz a ação ("quer trocar com você").

**Accessibility**: cumpre o "nada some antes de 5 s". A cor do nome é só reforço; a frase carrega a informação.

**When to Use**: convite de outro jogador; confirmação de algo que o jogador fez sem querer (largar item).
**When NOT to Use**: confirmação de venda (Confirmação em dois cliques).

---

#### Aviso (toast)

**Category**: Feedback
**Status**: Stable
**Used In**: nível novo, entrada em mapa, início e fim de evento, convite de grupo, declaração de guerra
**Código**: `HudView.Toast(texto, tipo, segundos)`; tipos `level`, `event`, `bad` e o neutro

**Specification**:
- Faixa hexagonal no alto da tela; no máximo 3 visíveis, a mais antiga sai quando entra a quarta.
- Duração padrão 3,2 s; mapa 2,6 s; evento, convite e guerra 5 s. Entra e sai com fade de 400 ms.
- O texto é a mensagem inteira; o tipo muda a moldura e a cor.

**Accessibility**: aviso que pede ação (evento, convite, guerra) fica **pelo menos 5 s** e também vai para o chat
(regra do `accessibility-requirements.md`). O aviso de evento passou de 4 s para 5 s em 2026-12-03.

**When to Use**: algo aconteceu e o jogador só precisa saber.
**When NOT to Use**: algo que exige resposta (Faixa de pergunta) ou que precisa ficar visível (Placar de evento).

---

#### Dica de item

**Category**: Feedback
**Status**: Stable
**Used In**: toda casa de item
**Código**: `ItemTooltip`

**Specification**: aparece no hover da casa. Mostra o nome na cor da raridade, o nível de refino (+N), as opções, o
bônus de conjunto e a comparação com o item equipado no mesmo lugar.

**Accessibility**: o rótulo da raridade vai em texto e a comparação ganha ▲/▼ (itens abertos no audit de cor do
`accessibility-requirements.md`). Requisito não atendido ganha "✗" antes da linha.

---

#### Dica de skill

**Category**: Feedback
**Status**: Stable
**Used In**: atalhos da barra, janela Personagem
**Código**: `SkillTooltip`

**Specification**: nome, custo de mana, recarga, alcance e efeito, no hover. Skill não aprendida diz o requisito.

---

#### Casa da grade

**Category**: Game-Specific
**Status**: Stable
**Used In**: Mochila, Cofre, Loja própria, Troca
**Código**: `GridView`, `KzSlot`

**Specification**:

| State | Visual | Notes |
|-------|--------|-------|
| Vazia | poço escuro com aro de bronze | Casas de 40 px |
| Com item | ícone no formato w × h | Ícone do Blender a 96 px por casa, reduzido |
| Hover | aro bronze claro | Abre a Dica de item |
| Selecionada | aro âmbar 2 px com brilho | Usada pela venda ao NPC |
| Destino ao arrastar | área verde (cabe) ou vermelha (não cabe) | Precisa de sinal de forma (ver Accessibility) |
| Desabilitada | ícone a 40% | Ex.: item travado na troca |

**Accessibility**: destino "não cabe" ganha contorno tracejado e "✗"; o +N aparece no canto do ícone.

---

#### Arrastar item

**Category**: Game-Specific
**Status**: Stable
**Used In**: Mochila, Cofre, equipamento, atalhos Q W E R, Loja própria, Troca
**Código**: `DragDrop`

**Specification**:
- **Clique** pega o item, que fica preso ao cursor (`Holding`); outro clique solta no destino.
- **Clique direito** durante o arrasto devolve o item para onde estava.
- **Clique direito** na mochila (sem arrasto) equipa ou usa; no equipamento, desequipa.
- **Duplo clique** no equipamento desequipa; na Loja própria, põe à venda.
- Clique no chão do mundo com item preso larga o item (só itens da mochila); item valioso abre a Faixa de pergunta
  antes (`DropOnGround`).
- O servidor valida todo movimento; o cliente só mostra.

**Accessibility**: o arrasto é clique-move-clique, não segurar o botão. Isso já atende quem não consegue segurar o mouse
apertado. Clique direito como atalho cobre quem tem dificuldade em mirar o destino.

**When to Use**: todo movimento de item.
**When NOT to Use**: escolher um item para uma ação da janela (ex.: venda ao NPC usa a seleção da Casa da grade).

---

#### Atalho de skill

**Category**: Game-Specific
**Status**: Stable
**Used In**: barra da base (1–9 e 0)

**Specification**:

| State | Visual (`UI_GUIDE`) |
|-------|--------|
| Pronta | ícone normal, slot de 56 px |
| Selecionada (vai no botão direito) | aro âmbar 2 px com brilho |
| Sem mana | ícone tingido de azul |
| Em recarga | setor radial escuro que encolhe, com os segundos restantes |
| Vazia | poço escuro |

- 1–0 escolhem a skill ativa; o **botão direito** do mouse usa a skill no alvo ou no chão.
- **Ctrl + número** com o mouse sobre uma skill da janela Personagem põe a skill naquele atalho.
- A skill nova entra no primeiro atalho livre; os atalhos ficam salvos no herói (servidor).

**Accessibility**: recarga mostra os segundos em número, não só o setor. "Sem mana" precisa de um segundo sinal
(ícone de gota riscada ou o custo em vermelho com "✗"): ver Gaps.

---

#### Atalho de consumível

**Category**: Game-Specific
**Status**: Stable
**Used In**: barra da base (Q W E R)

**Specification**: abastece arrastando o item da mochila. A tecla usa um. Clique direito na casa limpa o atalho
(`QUICK q 0`). Proposta: mostrar a quantidade que resta na mochila e, com 0, o ícone a 40% com o número "0".

---

#### Orbe de vida e mana

**Category**: Game-Specific
**Status**: Stable
**Used In**: HUD
**Código**: `OrbLiquid`, `HudCrystals`

**Specification**: vida à esquerda, mana à direita, sempre nessa ordem. Líquido animado com onda; o número atual/máximo
escrito sobre a orbe.

**Accessibility**: posição fixa e número escrito tiram a dependência da cor. Recomendado: pulso na orbe de vida abaixo
de 25% (Gaps).

---

#### Barra de valor

**Category**: Game-Specific
**Status**: Stable
**Used In**: experiência (10 segmentos com %), Vigor e Escudo, vida do alvo
**Código**: `KzBar`

**Specification**: preenchimento da esquerda para a direita, com o valor ou a porcentagem escrita. A experiência é
segmentada e mostra a % inteira no fim da barra; a dica traz o valor exato com duas casas e quanto falta. O
`UI_GUIDE` diz 10 partes, mas a dica do código diz "Cada segmento é 5%" (20 partes): ver Open Questions.

---

#### Quadro do alvo

**Category**: Game-Specific
**Status**: Stable
**Used In**: HUD

**Specification**: nome, nível, vida em número e barra do alvo selecionado. Chefe ganha moldura âmbar e o nome em
Cinzel. Some quando o alvo morre ou sai do alcance.

---

#### Ícone de buff

**Category**: Game-Specific
**Status**: Stable
**Used In**: HUD

**Specification**: ícone com o tempo restante embaixo. Auras de estandarte têm borda verde e nenhum tempo (duram
enquanto o herói está no raio). Hover mostra nome e efeito.

**Accessibility**: a aura se distingue pela falta do tempo, além da borda.

---

#### Número de dano

**Category**: Game-Specific
**Status**: Stable
**Used In**: combate

**Specification**: Inter de 18 a 30 px com contorno escuro (`UI_GUIDE`, princípio 4); sobe e some sobre o alvo.
Crítico sai 1,25× maior e em azul claro (`Effects.cs`). Cada tipo de golpe tem cor própria.

**Accessibility**: crítico se distingue pelo tamanho, não só pela cor.

---

#### Placa de nome

**Category**: Game-Specific
**Status**: Stable
**Used In**: mundo
**Código**: `WorldLabels`

**Specification**: nome do herói e, embaixo, ‹Guilda›. Sinais:

| Sinal | Cor | Segundo sinal |
|-------|-----|---------------|
| PK | nome vermelho | caveira (`party-and-pk.md`) |
| Grupo | nome em `#8fd0ff` | ícone de elo |
| Guilda inimiga na guerra | ‹Guilda› em vermelho | **falta**: espadas cruzadas (Gaps) |
| Lados do cerco | escudo, espadas e coroa na cor do lado | forma do ícone; as três espadas ainda iguais (Gaps) |

---

#### Placar de evento

**Category**: Game-Specific
**Status**: Stable (guerra de guildas) / Draft (cerco, Fenda, Vigília, Arena)
**Used In**: `PromptsView` (guerra)

**Specification**: painel escuro fixo no alto, só durante o evento. Nomes dos lados, placar e tempo restante (mm:ss).
No cerco, também o objetivo atual em texto ("Derrube as estátuas: 2/4", "Selo: 18 s").

**Accessibility**: os lados vão por nome além da cor; o objetivo atual fica sempre visível.

---

#### Minimapa

**Category**: Game-Specific
**Status**: Stable
**Used In**: HUD
**Código**: `MinimapTexture`

**Specification**: redondo, anel de bronze, marcador do norte e nome do mapa. Liga e desliga nas Opções. A linha do
herói na HUD diz o nome da zona e "área segura" quando é o caso.

---

### Navigation Patterns

#### Esc e fechar

**Category**: Navigation
**Status**: Stable

**Specification**:
- Esc com o chat focado: limpa e sai do chat. Só isso.
- Esc no jogo: fecha **todas** as janelas abertas (`CloseAll`).
- Esc não abre menu. As Opções abrem pela tecla O.

---

#### Foco e frente

**Category**: Navigation
**Status**: Stable

**Specification**:
- Janela que abre vem para a frente das outras.
- Clique numa janela a traz para a frente.
- Campo de texto com foco suspende todos os atalhos.
- Nas telas de entrada (login, seleção), Enter confirma e as setas ou A/D trocam de herói.

---

### Feedback and Loading Patterns

#### Erro do servidor

**Category**: Feedback
**Status**: Stable
**Código**: `ClientState.AddLog("err", texto)` (chat) e `RefusalFeed` (`Core/Net/RefusalFeed.cs`) com `HudView.TickRefusal`

**Specification**: uma recusa vira uma linha de erro no chat com a razão em texto (ex.: "Só itens da mochila podem
ser largados no chão."). Desde 2026-12-03 a recusa de algo que o jogador fez também aparece na **linha de recusa**:
- Uma linha só, centralizada acima da barra de skills, com a razão em vermelho (`--danger`) sobre uma faixa escura,
  15 px em negrito. Não pega clique.
- Fica 3 s depois da última recusa (`RefusalFeed.ShowSeconds`); entra e sai com fade de 150 ms.
- Uma recusa nova troca o texto. A mesma recusa repetida soma "(×N)" em vez de empilhar.
- Toca `ui_error` (dois toques graves e secos, sem buzina). A mesma recusa repetida só toca de novo depois de 1,5 s
  (`RefusalFeed.SoundGap`), para o clique contínuo não virar rajada.
- Comandos que o cliente manda sozinho para ler dados (`… INFO`, `… LIST`, `SHOP MINE`, `PING`, `REFRESH`), a prévia
  da Forja e os de conta e seleção de herói ficam **só no chat** (`RefusalFeed.IsQuiet`). `FAIL` (falha da Forja ou da
  runa) é resultado, não recusa, e não entra na linha.

**Por que não o Aviso (toast) `bad`**: os Avisos ficam no alto e são no máximo 3; recusas seguidas tirariam da tela o
aviso de evento ou de guerra. A linha de recusa fica perto de onde o jogador está olhando (barra e herói) e nunca
disputa espaço com os Avisos.

**Accessibility**: a razão é sempre texto; a cor e o som só reforçam (`accessibility-requirements.md`). Continua no chat,
onde fica para ler depois.

---

#### Reconexão

**Category**: Feedback
**Status**: Stable
**Used In**: login, jogo (`KezorGame`)

**Specification**: ao perder a conexão, a tela volta ao servidor com o texto "Conexão perdida. Voltando para o servidor
(n/N)..." e tenta de novo nos intervalos de `ReconnectDelays`. Sem resposta, mostra "Sem resposta do servidor: motivo".

---

#### Lista vazia

**Category**: Feedback
**Status**: Draft

**Specification (proposta)**: grade ou lista vazia mostra uma frase que diz como enchê-la (ex.: a Loja própria já diz
"Arraste itens da mochila para cá"). Nunca um painel vazio sem texto.

---

## Animation Standards

| Animation Type | Duration (ms) | Easing Function | Notes |
|---------------|--------------|----------------|-------|
| Botão hover entrar / sair | 80 / 60 | ease-out / ease-in | Brilho de brasa embaixo |
| Janela abrir / fechar | 0 | — | Hoje aparece e some na hora, com som. Manter: o jogo é de reação rápida |
| Aviso entrar / sair | 400 | ease-out / ease-in | Fade por classe USS (`hud-toast--hidden`) |
| Dica aparecer | 0 após 250 de espera | — | A primeira dica espera 250 ms com o ponteiro parado; logo depois de uma dica (0,5 s), a próxima abre na hora (`HoverDelay`). Vale para a dica de item e as dicas da HUD |
| Preenchimento de barra | 300 | ease-out | Experiência e vida do alvo (classe `kz-bar--anim`); trocar de alvo pula a animação (`KzBar.Snap`) |
| Orbe | contínuo | — | Onda do líquido; não é sinal de jogo |
| Número de dano | ver `Effects.cs` | ease-out | Sobe e some |

**Motion reduction**: fora do escopo (Basic reforçado). Nenhum sinal de jogo depende só de uma animação.

---

## Sound Standards

Os sons de interface passam pelo canal "interface" (`KezorAudio.Ui`) e são tocados por `CombatAudio.Ui(nome, volume)`.

| Interaction Event | Sound Category | Notes |
|------------------|---------------|-------|
| Janela abre / fecha | `ui_open` / `ui_close` | Já existem |
| Botão clicado | UI Confirm | Curto; sem som de hover |
| Confirmação em dois cliques armada | UI Warning | Proposto |
| Venda, compra | Moeda | — |
| Aviso de evento | UI Notification forte | Junto com o texto, nunca sozinho |
| Erro do servidor | UI Error (`ui_error`) | "Não" seco, sem buzina; mesma recusa repetida só toca de novo depois de 1,5 s |
| Item pego do chão | Gameplay — Item | — |
| Nível novo | Gameplay — Progressão | — |
| Forja: sucesso / quebra | Forja | Junto com a mudança visual na janela |

Regra: nenhum som carrega informação sozinho (`accessibility-requirements.md`).

---

## Gaps & Patterns Needed

| Gap | Why | Patterns affected | Priority |
|-----|-----|-------------------|----------|
| Três jeitos de confirmar (dois cliques, duas travas, faixa) | Cada um tem um motivo, mas a regra de qual usar precisa ficar firme antes das specs | Confirmação em dois cliques, Troca em duas travas, Faixa de pergunta | Média — as regras de uso acima já separam |
| ~~Recusa só no chat~~ | Resolvido em 2026-12-03: linha de recusa acima da barra com `ui_error` (`RefusalFeed`) | Erro do servidor | Feito |
| Tela de remapear teclas | Compromisso de acessibilidade; não existe | Novo: Captura de tecla | Alta |
| Sinal sem cor: guilda inimiga, espadas do cerco, raridade, comparação, destino ao arrastar, sem mana | Audit de cor | Placa de nome, Dica de item, Casa da grade, Atalho de skill | Alta |
| ~~Aviso de evento dura 4 s~~ | Resolvido em 2026-12-03: 5 s | Aviso (toast) | Feito |
| Ctrl de ataque forçado alternável | Compromisso de acessibilidade | Novo: Modo alternar com ícone na HUD | Média |
| ~~Pulso na orbe com vida baixa~~ | Já existia: borda de brasa pulsando abaixo de 25% de vida (`HudCrystal.Warn`), conferido em 2026-12-03 | Orbe de vida e mana | Feito |
| Lista vazia sem texto em algumas janelas | — | Lista vazia | Baixa |
| Escala da interface 80–140% → 75–150% | Compromisso de acessibilidade | Slider | Baixa |

---

## Open Questions

| Question | Owner | Deadline | Resolution |
|----------|-------|----------|-----------|
| A Forja deve ganhar Confirmação em dois cliques no refino +10 ou mais, onde o item pode quebrar? | Alex | Antes da UX spec da Forja | — |
| Esc deve fechar só a janela da frente em vez de todas? | Alex | Antes da UX spec da HUD | — |
| A dica deve esperar 250 ms antes de aparecer, ou aparecer na hora como hoje? | Alex | `/ux-design hud` | Recomendação aplicada (Claude, 2026-12-03): espera 250 ms só a primeira; com uma dica aberta ou fechada há menos de 0,5 s, a próxima abre na hora. Não pisca ao passar o mouse a caminho do mundo e varrer a mochila continua rápido. Alex pode mudar (`HoverDelay.Seconds`) |
| Experiência em 10 partes (`UI_GUIDE`) ou 20 partes de 5% (dica do código)? Um dos dois está desatualizado | Alex | `/ux-design hud` | — |
| Quantos Avisos ao mesmo tempo no cerco, com 100 heróis? Hoje são 3 | Alex | Primeiro teste do cerco | — |
