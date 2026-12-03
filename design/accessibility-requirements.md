# Accessibility Requirements

> **Status**: Committed
> **Author**: Alex Lima + ux-designer
> **Last Updated**: 2026-11-30
> **Accessibility Tier Target**: Basic (reforçado com 3 itens do Standard)
> **Platform(s)**: PC (Windows x64), teclado e mouse
> **External Standards Targeted**:
> - WCAG 2.1 Level AA, só para contraste de texto (SC 1.4.3) e para não usar cor como único sinal (SC 1.4.1)
> - AbleGamers CVAA Guidelines: parcial (o jogo tem chat; ver Platform Accessibility API Integration)
> - Xbox Accessibility Guidelines (XAG): No
> - PlayStation Accessibility (Sony Guidelines): No
> - Apple / Google Accessibility Guidelines: N/A
> **Accessibility Consultant**: None engaged
> **Linked Documents**: `design/gdd/systems-index.md`, `design/ux/interaction-patterns.md`, `design/art/art-bible.md`, `docs/UI_GUIDE.md`
> **Template**: Accessibility Requirements

> Este documento guarda os compromissos de acessibilidade do projeto inteiro. As notas por tela ficam nas UX specs.
> Se uma feature contrariar um compromisso daqui, muda-se a feature, não o compromisso, a menos que o Alex aprove uma
> revisão formal. Atualize depois de cada `/gate-check`, de cada auditoria e sempre que um sistema novo entrar no
> `systems-index.md`.

---

## Accessibility Tier Definition

### Tier Definitions

| Tier | Core Commitment | Typical Effort |
|------|----------------|----------------|
| **Basic** | Critical player-facing text is readable at standard resolution. No feature requires color discrimination alone. Volume controls exist for music, SFX, and voice independently. The game is completable without photosensitivity risk. | Low — primarily design constraints |
| **Standard** | All of Basic, plus: full input remapping on all platforms, subtitle support with speaker identification, adjustable text size, at least one colorblind mode, and no timed input that cannot be extended or toggled. | Medium — requires dedicated implementation work |
| **Comprehensive** | All of Standard, plus: screen reader support for menus, mono audio option, difficulty assist modes, HUD element repositioning, reduced motion mode, and visual indicators for all gameplay-critical audio. | High — requires platform API integration and significant UI architecture |
| **Exemplary** | All of Comprehensive, plus: full subtitle customization (font, size, color, background, position), high contrast mode, cognitive load assist tools, tactile/haptic alternatives for all audio-only cues, and external third-party accessibility audit. | Very High — requires dedicated accessibility budget and specialist consultation |

### This Project's Commitment

**Target Tier**: Basic, reforçado com três itens do Standard. Escolhido por Alex Lima em 2026-11-30 (`/ux-design accessibility`).

**Rationale**: o Kezor é um ARPG online de grind, isométrico, de clique para mover, só para PC com teclado e mouse, para
um público de 25 a 45 anos mid-core a hardcore (`game-concept.md`). As barreiras mais fortes do gênero são motoras
(clique contínuo, 10 atalhos de skill, 4 de poção, combos com intervalo de 1,5 s) e visuais: o pilar 2 da art bible
("A runa conta o risco") faz da cor do brilho da runa a leitura do refino, e o PK, a raridade e os lados do cerco
também usam cor. O jogo não tem dublagem, então legendas de fala não se aplicam. O projeto tem um dev só, e o nível
Standard completo (modos de daltonismo de verdade, texto ajustável separado, extensão de todo comando com tempo) custaria
semanas de interface que o cronograma não tem. O Basic sozinho deixaria de fora quem precisa remapear teclas ou aumentar
a interface, e o sinal sem cor é barato porque o número +N e os ícones já existem em boa parte da interface.

**Features explicitly in scope (beyond tier baseline)**:
- **Remapeamento de teclas** (Standard): todos os atalhos de teclado (1–0, Q W E R, janelas C/I/A etc., Ctrl de ataque
  forçado) podem ser trocados. Motivo: o combate usa 14 atalhos fixos e o clique contínuo; quem joga com uma mão ou com
  teclado adaptado precisa mudar o layout.
- **Escala da interface de 75% a 150%** (Standard): uma escala só para menus e HUD juntos, salva no cliente. Já existe
  o controle "Escala da interface" de 80% a 140% nas Opções (`OptionsWindow`, passo de 5%); falta alargar a faixa.
  Motivo: o `docs/UI_GUIDE.md` usa corpo de 14 px e legendas de 11 px na referência de 1600×900, pequeno para quem lê
  mal de longe; a escala resolve sem refazer o guia.
- **Sinal sem cor em tudo que hoje é só cor** (vai além do audit do Basic): refino (+N sempre escrito), PK (caveira),
  raridade (texto e moldura), lados do cerco (ícone de espada, escudo e coroa com forma própria), grupo (ícone de elo).

**Features explicitly out of scope**:
- Modos de daltonismo com troca de paleta (Standard). Ver Known Intentional Limitations.
- Tamanho de texto ajustável separado da escala da interface (Standard).
- Leitor de tela nos menus, áudio mono, reposicionar a HUD, modo de pouco movimento (Comprehensive).
- Multiplicador de janela para comandos com tempo (Standard). Ver Known Intentional Limitations.

---

## Visual Accessibility

O Kezor é lido de longe, com 100 heróis na tela (pilar visual 3, "Cem heróis, uma leitura"). A regra deste documento é
que todo sinal de jogo tenha um segundo canal além da cor: número, forma, ícone ou texto.

| Feature | Target Tier | Scope | Status | Implementation Notes |
|---------|-------------|-------|--------|---------------------|
| Minimum text size — menu UI | Basic | Todas as janelas | Partial | Corpo 14 px e mínimo 11 px na referência de 1600×900 em 100% (`docs/UI_GUIDE.md`); a 1080p a interface já sobe para 1,2×. Texto com informação para agir (preço, requisito, aviso de quebra na Forja) nunca abaixo de 12 px. Com a escala em 150% o corpo vira 21 px na referência. |
| Minimum text size — subtitles | N/A | — | N/A | Não há dublagem. Anúncios de evento são texto de chat/HUD e seguem o tamanho da HUD. |
| Minimum text size — HUD | Basic | HUD em jogo | Partial | Números de vida e mana nas orbes, números de dano e o anúncio de evento com no mínimo 14 px na referência a 100%; números de dano de 18 a 30 px (`UI_GUIDE`). |
| Text contrast — UI text on backgrounds | Basic | Todo texto de interface | Not Started | 4,5:1 para corpo, 3:1 para texto grande (WCAG AA). O texto claro sobre carvão do UI_GUIDE já tende a passar; medir os tons de bronze e âmbar sobre ferro. Números de dano usam contorno escuro (UI_GUIDE regra 4). |
| Text contrast — subtitles | N/A | — | N/A | Sem legendas de fala. |
| Colorblind mode — Protanopia | Standard | — | Out of Scope | Fora do escopo; coberto pelo sinal sem cor. Ver Known Intentional Limitations. |
| Colorblind mode — Deuteranopia | Standard | — | Out of Scope | Idem. |
| Colorblind mode — Tritanopia | Standard | — | Out of Scope | Idem. |
| Color-as-only-indicator audit | Basic | Toda interface e jogo | In Progress | Tabela abaixo. Nenhuma linha pode chegar ao lançamento como "Open". |
| UI scaling | Standard (elevado) | Menus e HUD | Partial | Hoje: controle de 80% a 140%, passo de 5%, sobre a escala por resolução (referência 1600×900; `OptionsWindow`, `UiRoot.UserScale`). Meta: 75% a 150%, padrão 100%, uma escala para tudo. Testar todas as janelas em 75% e 150% a 1080p e a 1366×768. |
| High contrast mode | Comprehensive | — | Out of Scope | — |
| Brightness/gamma controls | Basic | Global | Not Started | Controle de brilho nas opções de vídeo, de -50% a +50%, com uma imagem de referência (runa quase invisível no ponto certo). Importante porque o Vale à noite e a Fenda são escuros (art bible §2). |
| Screen flash / strobe warning | Basic | VFX de skill, refino, eventos | Not Started | (1) Aviso de fotossensibilidade na primeira abertura. (2) Auditar os VFX de skill (`SkillVfx.Recipes.cs`) e o brilho de refino contra o limite de 3 flashes por segundo. (3) O bloom nunca na tela inteira (art bible §2), e as Opções já têm liga/desliga e intensidade do bloom (`KezorBloom`). |
| Motion/animation reduction mode | Standard | — | Out of Scope | Só uma opção para desligar o tremor de câmera, se o tremor existir. Ver Open Questions. |
| Subtitles — on/off | N/A | — | N/A | Sem dublagem. |
| Subtitles — speaker identification | N/A | — | N/A | O chat já mostra o nome de quem fala. |
| Subtitles — style customization | Comprehensive | — | Out of Scope | — |
| Subtitles — sound effect captions | Comprehensive | — | Out of Scope | Os avisos de jogo importantes já são texto (ver Auditory Accessibility). |

### Color-as-Only-Indicator Audit

| Location | Color Signal | What It Communicates | Non-Color Backup | Status |
|----------|-------------|---------------------|-----------------|--------|
| Brilho de refino do item (no herói e no ícone) | Cor e camada do brilho da runa (ex.: violeta no +13) | Nível de refino e risco corrido (pilar 2) | O "+N" escrito no nome do item, na dica e no ícone do inventário. No herói, a camada de brilho e os anéis no chão mudam de forma, não só de cor | Resolved — o +N já aparece no canto do ícone na mochila e no equipamento (`ItemIcons.Fill`, `GridView.Refresh`, classe `kz-slot__lvl`), conferido em 2026-11-30 |
| Nome do herói com PK | Nome vermelho | Assassino, pode atacar | Caveira ao lado do nome (`party-and-pk.md`, art bible §4) | Resolved |
| Nome do herói em grupo | Nome em `#8fd0ff` | Membro do seu grupo | Ícone de elo ao lado do nome (`party-and-pk.md` §UI) | Resolved |
| Raridade do item | Cor do nome e da moldura | Comum, excelente, set etc. | Rótulo de texto na dica ("Ascendente", "Épico", "Refinado", "Raro"; `ItemReadout.RarityName`) e moldura com forma própria por raridade | Partial — o nome da raridade sai na dica desde 2026-12-03; falta a moldura com forma própria no ícone |
| Lados do cerco | Escudo azul; espadas vermelha, âmbar e violeta; coroa na cor do lado | Defensor, cada aliança atacante, líderes | Escudo contra espada já difere pela forma. As três espadas precisam de uma marca de forma (1, 2 ou 3 riscos) ou do nome da aliança na dica | Open |
| Orbes de vida e mana | Vermelho e azul | Qual orbe é qual | Posição fixa (vida à esquerda, mana à direita) e o número escrito em cada orbe | Resolved |
| Destino ao arrastar item na mochila | Área verde (cabe) ou vermelha (não cabe) (`UI_GUIDE`) | Se o item cabe ali | Contorno contínuo quando cabe e tracejado com "✗" quando não cabe | Open |
| Comparação na dica do item | Verde se melhora, vermelho se piora (`UI_GUIDE`) | Se o item é melhor que o equipado | Seta ▲ ou ▼ antes do número | Resolved — `ItemReadout.Delta` na dica (2026-12-03) |
| Guilda no nome do herói | ‹Guilda› em vermelho (inimiga na guerra) ou azul (`WorldLabels`) | Guilda inimiga na guerra de guildas | Ícone de espadas cruzadas antes da guilda inimiga | Open |
| Alvo selecionado / foco | Aro âmbar | O que está selecionado | Aro de 2 px com brilho: muda espessura e brilho, não só a cor (`UI_GUIDE` estados) | Resolved |
| Requisito não atendido (item, skill) | Texto vermelho | Não pode usar | Ícone de cadeado ou "✗" antes da linha do requisito | Resolved na dica de item — "✗" antes do requisito, da classe e da durabilidade baixa (`ItemReadout.Requirement`, 2026-12-03). A dica de skill ainda usa só a cor |
| Frio e dessaturação no mundo | Paleta fria = perigo (art bible §2) | Área de perigo | Nome do mapa e nível sugerido no aviso de entrada | Resolved |

---

## Motor Accessibility

O combate é de clique contínuo no monstro com skills nos atalhos 1–0 e poções em Q W E R (`game-concept.md`,
`combat-and-skills.md`). O jogo não tem plataforma nem mira livre. Os pontos de atenção são o clique sustentado, o Ctrl
segurado e as janelas de tempo curtas.

| Feature | Target Tier | Scope | Status | Implementation Notes |
|---------|-------------|-------|--------|---------------------|
| Full input remapping | Standard (elevado) | Todo atalho de teclado e os botões do mouse | Not Started | Todo `KeyCode` fixo passa por uma tabela de ações em `InputK.cs` (hoje há 36 usos diretos de `KeyCode`). Aviso de conflito ao ligar duas ações na mesma tecla. Salvo no cliente (PlayerPrefs ou arquivo), não no servidor. |
| Input method switching | Standard | — | N/A | Só teclado e mouse. |
| One-hand mode | Standard | Combate | Not Started | Com o remapeamento, todos os atalhos cabem num lado do teclado. A única combinação de duas mãos é Ctrl + clique (atacar o próprio lado, `castle-siege.md` §3.4); passa a aceitar alternância (ver abaixo). |
| Hold-to-press alternatives | Standard | Ctrl de ataque forçado; clique contínuo no monstro | Not Started | O ataque ao monstro já é contínuo depois de um clique (não precisa segurar). O Ctrl ganha modo alternar: um toque liga, outro desliga, com ícone na HUD enquanto ligado. Segurar o selo por 30 s no cerco é ficar parado no lugar, não segurar tecla. |
| Rapid input alternatives | Standard | Combo do Punho | Not Started | 5 acertos com no máximo 1,5 s entre eles (`combat-and-skills.md`) vem do ataque automático, não de apertar rápido. Nenhum comando pede mais de 3 toques por segundo. Manter assim: uma skill nova que peça isso precisa de revisão aqui. |
| Input timing adjustments | Standard | — | Out of Scope | Ver Known Intentional Limitations. Janelas existentes: confirmação de venda em 10 s (`social-economy.md`), combo de 1,5 s. |
| Aim assist | Standard | — | N/A | Sem mira livre; o alvo é clicado. Clique com área de acerto generosa no monstro (o colisor de clique maior que o modelo) é recomendado. |
| Auto-sprint / movement assists | Standard | Movimento | Resolved | Clique para mover: segurar o botão do mouse não é exigido. |
| Platforming / traversal assists | — | — | N/A | Sem plataforma. |
| HUD element repositioning | Comprehensive | — | Out of Scope | — |

---

## Cognitive Accessibility

O Kezor é um MMO online: o mundo não pausa. A carga mental mais alta está na Forja (risco de quebra), no cerco (três
ou mais lados, selo, estátuas) e na economia (venda, cofre, imposto).

| Feature | Target Tier | Scope | Status | Implementation Notes |
|---------|-------------|-------|--------|---------------------|
| Difficulty options | Standard | — | N/A | Jogo online compartilhado: a dificuldade é o mapa escolhido. O nível sugerido de cada mapa aparece na entrada e no `/warp`. |
| Pause anywhere | Basic | — | N/A (limitação) | Impossível num MMO com 100 jogadores por canal. A área segura da vila é o "pause": monstros não entram e PK não vale. Ver Known Intentional Limitations. |
| Tutorial persistence | Standard | Dicas de primeira vez | Partial | A janela de Ajuda já existe (H ou F1, `HelpWindow`). Falta: as dicas da HUD (ex.: dica da barra de experiência, `progression.md`) também aparecerem lá. |
| Quest / objective clarity | Standard | Eventos | Partial | Durante um evento, o objetivo atual (ex.: "Derrube as estátuas", "Segure o selo: 18 s") fica visível na HUD o tempo todo. Invasão, Fenda, Vigília e Arena já mostram o objetivo na faixa do evento; o próximo evento aparece com contagem nos últimos 10 min (2026-12-03). Falta o cerco (HUD do cerco). |
| Visual indicators for audio-only information | Basic (elevado) | Todo som de jogo | Not Started | Regra do projeto: nenhum som carrega informação sozinho. Ver o audit em Auditory Accessibility. |
| Reading time for UI | Basic (elevado) | Avisos e anúncios | Not Started | Nenhum aviso com informação para agir some antes de 5 s. Anúncios de evento (`AnnounceBroadcast`, ADR-0010) também entram no chat, onde ficam para ler depois. |
| Cognitive load documentation | Comprehensive | — | Partial | Só o resumo por sistema na Per-Feature Accessibility Matrix. |
| Navigation assists | Standard | Viagem | Resolved | `/warp` para mapas visitados (`maps-and-events.md` §3.4) e minimapa. |

---

## Auditory Accessibility

O jogo não tem voz nem chat de voz. O áudio é música, ambiente e efeitos (`systems-index.md` #25,
`docs/SONS_LICENCAS.md`). Por isso o compromisso aqui é o de volume separado e o de nunca deixar um som sozinho carregar
informação de jogo.

| Feature | Target Tier | Scope | Status | Implementation Notes |
|---------|-------------|-------|--------|---------------------|
| Subtitles for all spoken dialogue | Basic | — | N/A | Sem dublagem. Se entrar voz um dia, esta linha volta a valer com 100% de cobertura. |
| Closed captions for gameplay-critical SFX | Comprehensive | — | Out of Scope | Coberto pelos avisos visuais do audit abaixo. |
| Mono audio option | Comprehensive | — | Out of Scope | — |
| Independent volume controls | Basic | Geral / Efeitos / Ambiente / Interface | Resolved | Já existem nas Opções (O): volume geral (`kz.volume`) e os canais de efeitos, ambiente e interface (`KezorAudio`), de 0 a 100%, salvos em PlayerPrefs. Não há canal de música; se entrar música, ganha um controle próprio. O ADR de áudio do cliente (TR-platform-009) deve manter esses canais. |
| Visual representations for directional audio | Comprehensive | — | Out of Scope | A câmera isométrica mostra a área em volta do herói; o minimapa marca o que fica fora. |
| Hearing aid compatibility mode | Standard | — | Out of Scope | Coberto pela regra de aviso visual. |

### Gameplay-Critical SFX Audit

| Sound Effect | What It Communicates | Visual Backup | Caption Required | Status |
|-------------|---------------------|--------------|-----------------|--------|
| Anúncio de evento (Fenda, Vigília, Arena, cerco) | Evento vai começar, ir agora | Texto do anúncio na HUD e no chat, 30 s antes, com o `/warp` (`maps-and-events.md`) | No | Resolved |
| Item quebrou ou desceu na Forja | Perda | A luz da bigorna se apaga, o item se desfaz em cinza e a janela mostra o resultado em texto (art bible §2) | No | Resolved |
| Refino com sucesso | Ganho | Novo +N e novo brilho no item | No | Resolved |
| Golpe recebido / vida baixa | Perigo, beber poção | Orbe de vida baixando, número de dano; recomendado um pulso na orbe abaixo de 25% | No | Partial |
| Drop de item no chão | Tem item para pegar | Nome do item no chão, na cor e com o rótulo de raridade | No | Partial — depende do rótulo de raridade (audit de cor) |
| Herói com PK por perto | Ameaça | Nome vermelho com caveira | No | Resolved |
| Estátua do cerco começando a se curar | Janela de 10 s para atacar | Barra da estátua e texto na HUD do evento | No | Open — confirmar o aviso visual no GDD do cerco |
| Subir de nível | Pontos para distribuir | Efeito no herói e contador de pontos na janela Personagem | No | Resolved |

---

## Platform Accessibility API Integration

| Platform | API / Standard | Features Planned | Status | Notes |
|----------|---------------|-----------------|--------|-------|
| Xbox (GDK) | XAG | — | N/A | Fora das plataformas (`project.yaml`: PC Windows x64). |
| PlayStation 5 | Sony Accessibility Guidelines | — | N/A | Fora das plataformas. |
| Steam (PC) | Steam Input | Nenhum | N/A | O jogo não planeja controle. Se for para a Steam, o remapeamento no jogo continua obrigatório para teclado e mouse. |
| iOS | UIAccessibility / VoiceOver | — | N/A | Sem versão mobile. |
| Android | AccessibilityService / TalkBack | — | N/A | Sem versão mobile. |
| PC (Screen Reader) | JAWS / NVDA / Windows Narrator | Nenhum | Out of Scope | O UI Toolkit do Unity 6.6 não expõe a árvore de acessibilidade para o leitor de tela do jeito que este nível pediria. Ver Known Intentional Limitations. |

**Chat e CVAA:** o jogo tem chat de texto. O CVAA cobre comunicação em jogos vendidos nos EUA; o chat de texto já é
legível e a escala da interface vale para ele. Não há chat de voz.

---

## Per-Feature Accessibility Matrix

| System | Visual Concerns | Motor Concerns | Cognitive Concerns | Auditory Concerns | Addressed | Notes |
|--------|----------------|---------------|-------------------|------------------|-----------|-------|
| Classes e atributos | Texto da janela C | Botões de atributo pequenos | Distribuir pontos | — | Partial | Botão "+5" ou segurar para repetir com modo alternar |
| Combate e skills | Números de dano, VFX com flash | 14 atalhos, clique contínuo | Combos e recarga | Som de golpe | Partial | Remapeamento e auditoria de flash |
| Progressão (nível, renascimento, Ascensão) | Barra de experiência | — | Regras de renascimento | Som de nível | Yes | Dica da barra pode ser reaberta |
| Itens e Forja | Cor do refino e da raridade | Muitos cliques na Forja | Risco de quebra | Sons de sucesso e quebra | Partial | rótulo de raridade (o +N no ícone já existe) |
| Inventário e cofre | Grade de 40 px | Arrastar e soltar | Tamanho w × h dos itens | — | Partial | Escala da interface; clique direito como alternativa ao arrastar |
| Monstros e drops | Nome do drop no chão | Clicar em item pequeno | — | Som de drop | Partial | Área de clique maior que o item |
| Mapas e eventos | Mapas escuros | — | Horários de evento | Anúncio de evento | Yes | Anúncio em texto, brilho ajustável |
| Grupo e PK | Cor do nome | — | Infâmia e regras de PK | — | Yes | Caveira e elo |
| Guildas e guerra | Cor da guilda | — | Regras da guerra | — | Partial | Conferir se há sinal só de cor no placar |
| Cerco ao castelo | Cores dos lados, 100 heróis | Ctrl para atacar o próprio lado | Três ou mais lados, selo, estátuas | Aviso das estátuas | Partial | Marca de forma nas espadas; Ctrl alternável |
| Economia social (venda, comércio) | Preços | Duplo clique de venda em 10 s | Imposto | — | Yes | 10 s é janela larga |
| HUD | Orbes, minimapa | — | Muita informação no cerco | — | Partial | Será detalhada em `/ux-design hud` |
| Mundo visual e áudio | Noite, Fenda | — | — | Volume | Partial | Brilho e quatro volumes |

---

## Accessibility Test Plan

| Feature | Test Method | Test Cases | Pass Criteria | Responsible | Status |
|---------|------------|------------|--------------|-------------|--------|
| Contraste do texto | Automático — medidor de contraste em capturas | Janelas C, I, Forja, cofre, chat, HUD de dia e à noite | Corpo ≥ 4,5:1; texto grande ≥ 3:1 | Alex | Not Started |
| Sinal sem cor | Manual — Coblis nas capturas | Refino +7 a +15, PK, grupo, raridades, cerco com 4 lados | Toda linha do audit de cor lida sem a cor | Alex | Not Started |
| Remapeamento | Manual — trocar todos os atalhos e jogar 15 min | Atalhos 1–0, Q W E R, janelas, Ctrl | Tudo funciona, conflito avisado, salvo depois de reiniciar | Alex | Not Started |
| Escala da interface | Manual — 75% e 150% em 1920×1080 e 1366×768 | Todas as janelas e a HUD | Nada cortado nem sobreposto, nada fora da tela | Alex | Not Started |
| Ctrl alternável | Manual — ligar o modo e atacar no cerco | Cerco com o próprio lado perto | O ataque ao próprio lado funciona sem segurar tecla; ícone na HUD | Alex | Not Started |
| Volumes | Manual — cada controle em 0% e 100% | Geral, efeitos, ambiente, interface | Cada um muda só o seu grupo; valor salvo | Alex | Not Started |
| Flash | Manual — gravar as skills e o refino e contar quadros | Todas as skills de VFX, brilho +15 | No máximo 3 flashes por segundo | Alex | Not Started |
| Avisos sem som | Manual — jogar com o som desligado | Evento, Forja, PK, drop, cerco | Nenhuma informação do audit de som perdida | Alex | Not Started |

---

## Known Intentional Limitations

| Feature | Tier Required | Why Not Included | Risk / Impact | Mitigation |
|---------|--------------|-----------------|--------------|------------|
| Modos de daltonismo com troca de paleta | Standard | Dev solo; a paleta de runa da art bible é a identidade do jogo e trocá-la exige refazer o brilho de refino | Jogador daltônico (cerca de 8% dos homens) não distingue algumas cores de runa e de lado do cerco | Sinal sem cor obrigatório em todo lugar (audit de cor) |
| Multiplicador de janela de tempo | Standard | As janelas do servidor (combo de 1,5 s, cerco) são regra de jogo para todos; mudar por jogador cria vantagem no PvP | Quem tem reflexo motor lento perde o golpe extra do Punho | Nenhum comando exige toque rápido; janelas de interface (venda em 10 s) já são largas |
| Pausa | Basic | MMO online, o mundo continua | Não dá para parar no meio do mapa | Área segura da vila; o herói pode deslogar lá |
| Leitor de tela | Comprehensive | O UI Toolkit não dá suporte prático para isso no Unity 6.6 | Jogador cego não joga (o jogo é visual demais de qualquer forma) | Nenhuma |
| Texto ajustável separado | Standard | A escala única da interface cobre a necessidade com menos trabalho | Quem quer só o texto maior também aumenta as janelas | Escala até 150% |
| Reposicionar a HUD, pouco movimento, áudio mono | Comprehensive | Fora do nível | Pequeno para o público | Rever no gate de Polish |

---

## Audit History

| Date | Auditor | Type | Scope | Findings Summary | Status |
|------|---------|------|-------|-----------------|--------|
| 2026-11-30 | Alex Lima + ux-designer | Revisão de documento | GDDs, art bible, `docs/UI_GUIDE.md`, `InputK.cs` | Nível escolhido. 7 sinais só de cor abertos (raridade, espadas do cerco, requisito não atendido, +N no ícone, destino ao arrastar, comparação na dica, guilda inimiga). 36 usos fixos de `KeyCode`. Volume (4 controles), escala de 80% a 140%, bloom e Ajuda já existem | Open |
| 2026-11-30 | Claude (Vertical Slice) | Correção | `Items.cs`, `GridView.cs`, `Kezor.uss` | O +N no ícone do inventário já existia (canto superior direito, âmbar). Linha marcada Resolved. Restam 6 sinais só de cor abertos | Resolved |
| 2026-12-03 | Claude | Correção | `Items.cs` (`ItemTooltip`), `Core/Items/ItemReadout.cs` | Dica de item: comparação com ▲/▼, requisito que falta com "✗", nome da raridade escrito (inclui "Raro"). Comparação Resolved, requisito Resolved na dica de item, raridade Partial (falta a moldura). Restam abertos: raridade (moldura), espadas do cerco, destino ao arrastar, guilda inimiga | Partial |

---

## External Resources

| Resource | URL | Relevance |
|----------|-----|-----------|
| WCAG 2.1 (Web Content Accessibility Guidelines) | https://www.w3.org/TR/WCAG21/ | Contraste (SC 1.4.3) e cor como único sinal (SC 1.4.1) |
| Game Accessibility Guidelines | https://gameaccessibilityguidelines.com | Lista por categoria e custo; a parte "Basic" é a base deste nível |
| AbleGamers Player Panel | https://ablegamers.org/player-panel/ | Teste com jogadores com deficiência, se houver orçamento |
| Colour Blindness Simulator (Coblis) | https://www.color-blindness.com/coblis-color-blindness-simulator/ | Teste do audit de cor |
| Accessible Games Database | https://accessible.games | Exemplos de decisões de design |
| CVAA (21st Century Communications and Video Accessibility Act) | https://www.fcc.gov/consumers/guides/21st-century-communications-and-video-accessibility-act-cvaa | O jogo tem chat de texto |

---

## Open Questions

| Question | Owner | Deadline | Resolution |
|----------|-------|----------|-----------|
| O cliente tem tremor de câmera ou flash de tela inteira hoje (`Effects.cs`)? Se tiver, precisa de uma opção para desligar | Alex | Antes do gate de Production | — |
| As três espadas do cerco ganham marca de forma (riscos) ou só o nome da aliança na dica? | Alex | Antes da UX spec do cerco | — |
| O mínimo de 11 px do `UI_GUIDE` fica, ou sobe para 12 px? | Alex | `/ux-design hud` | — |
| O aviso visual das estátuas se curando (janela de 10 s) está no GDD do cerco? | Alex | Antes da UX spec do cerco | — |
| Mapa da jornada do jogador (`design/player-journey.md`) ainda não existe. Escrever a partir de `.claude/docs/templates/player-journey.md` | Alex | Antes das UX specs de tela | — |
