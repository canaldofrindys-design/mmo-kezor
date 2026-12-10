# Art Bible: Kezor

> **Status**: Draft
> **Owned By**: art-director
> **Last Updated**: 2026-12-01
> **Art Director Sign-Off (AD-ART-BIBLE)**: REVISED 2026-11-29 (seções 1–4). Seções 5–9 escritas por Claude em 2026-12-01 com as
> recomendações aplicadas (pedido do Alex: "a parte artística está fraca, sem padrão nenhum"); falta a revisão do Alex.
> **Paleta em números**: `design/art/paleta.json` (fonte única; `Tools/gerar-paleta.py` gera o C# e o módulo do Blender).

`/art-bible` writes these nine sections in this order and replaces each
section's `[To be designed]` line as that section is approved. A section still
holding its placeholder is incomplete; a later run fills only those.

## 1. Visual Identity Statement

**Regra visual:** Tudo o que o herói conquistou precisa ser lido à distância, em brasa e cinza, com formas que só existem em Kezor.

**Leitura de "fiel ao estilo do MU"** (decidido por Alex Lima em 2026-11-29): o Kezor segue o MU Online nas convenções do
gênero e no sentimento (equipamento pesado e brilhante como status, leitura isométrica de fantasia sombria, brilho de
refino, asas grandes, barra inferior com orbes). As formas, os motivos (brasa, cinza, runas) e toda a arte são do Kezor.
Nada de outro jogo é copiado peça por peça.

### Princípio 1: O equipamento é o placar

> **Revogado em 2026-12-10.** O equipamento não aparece mais no corpo do herói: o herói é sempre o corpo da classe com a
> arma inicial, e o progresso fica nos atributos e nos ícones. Tudo nesta bíblia que fala de sets no corpo, asas, brilho de
> refino e aura vale só como histórico até a nova direção de arte ser decidida.

- **Pilar**: Progressão longa e grind recompensador.
- **Teste**: quando o nível de detalhe ou de brilho de uma peça for ambíguo, escolha o que deixa claro em que ponto da
  curva o herói está, mesmo que a peça fique mais pesada ou mais ornamentada.
- **Razão**: uma curva até o nível 400, com renascimento e Ascensão, só recompensa se o progresso aparecer no corpo do
  herói. Os sets sobem em massa e enfeite: ombreiras mais largas, mais placas, mais filigrana, asas 30% maiores. Um set
  de nível alto nunca pode ter silhueta mais fraca que um de nível baixo. Isso descarta peças discretas ou minimalistas
  no fim da curva.

### Princípio 2: A runa conta o risco

- **Pilar**: Risco na Forja.
- **Teste**: quando o efeito de um item refinado for ambíguo, escolha a cor e a camada de brilho que pertencem à tabela
  de refino (+7 a +15) e nada além disso.
- **Razão**: se a Forja pode destruir o item, cada nível conquistado precisa ser inconfundível e ter valor social. O
  brilho segue só a escala fixa (`#bfe3ff`, `#ffd36a`, `#ff8a2a`, `#a77bff`, `#7af0ff`), e as auras de chão (anel em +11,
  dois anéis em +13, anel ciano maior em +15) ficam reservadas ao refino. Nenhum item comum, skill ou cenário pode usar
  esses anéis ou essas cores no corpo do herói. Isso descarta efeitos "bonitos" que confundam a leitura do risco que o
  jogador correu.

### Princípio 3: Cem heróis, uma leitura

- **Pilar**: MMO social com servidor autoritativo.
- **Teste**: quando uma escolha de forma, cor ou efeito for ambígua, escolha a que continua legível com 100 jogadores na
  tela, a 60 fps numa GTX 1060, na câmera isométrica.
- **Razão**: o mundo é compartilhado, então o herói é visto de cima e de longe, no meio de outros. A silhueta larga no
  topo, o elmo com uma forma por estilo e o contraste de metal polido contra couro fosco garantem a leitura de classe e
  de poder. O orçamento de 20 a 25 mil triângulos e o material em cor de vértice com AO assada valem para tudo. Isso
  também resolve as fontes CC BY misturadas (cavaleiro, samurai, asas de borboleta ou de demônio): toda peça de terceiros
  é recolorida para a paleta do Kezor, recebe o tratamento de material em cor de vértice e ganha pelo menos um motivo
  próprio (filete de brasa, rebite de runa, crista de chama) antes de entrar no jogo. Se a peça não se integra, ela fica
  de fora.

## 2. Mood & Atmosphere

**Regra geral:** a brasa contida (braseiro, tocha, forja, fogueira) significa abrigo e conquista; a brasa solta (cinza caindo, céu em chamas, fogo sem fonte) significa ameaça. O frio e a dessaturação significam perigo. As cores de brilho de runa e os anéis girando no chão nunca aparecem em cenário ou evento (Princípio 2). O bloom só realça fogo, metal polido e brilho de refino. Nunca é aplicado na tela inteira.

| Estado | Emoção-alvo | Luz | Adjetivos | Energia | Elemento que carrega o clima |
|---|---|---|---|---|---|
| Vila de Brasalume | Alívio vigilante: "aqui estou seguro, mas a muralha existe por um motivo" | Quente, contraste médio, fim de tarde vindo do oeste | acolhedora, ruidosa, fortificada, viva | Média | Braseiros e a chaminé da forja soltando faíscas; muralha escura no horizonte |
| Vale de dia | Coragem ao sair | Neutro-quente, contraste médio, sol alto e lateral | aberto, ventoso, verde-cinza, convidativo | Média-alta | Grama balançando; névoa baixa só nas baixadas |
| Vale à noite | Tensão calma, beleza com ameaça | Fria (luar azul), contraste alto, luz de cima | silencioso, azulado, íntimo, inquieto | Baixa-média | Vagalumes âmbar; tochas como ilhas de segurança |
| Masmorra e Cripta | Opressão e cobiça | Fria e escura, contraste muito alto, poças de luz de tocha | sufocante, úmida, antiga, cruel | Média | Feixes de tocha que não alcançam os cantos; poeira suspensa |
| Invasão das Cinzas | Urgência coletiva: "a vila precisa de todos" | Céu laranja-carvão, contraste alto, luz baixa e rasante | caótica, sufocante, heroica, barulhenta | Máxima | Chuva de cinza e brasas caindo; céu fechado |
| Fenda da Geada Rubra | Estranheza hostil | Fria com um rasgo vermelho, contraste alto | cortante, cristalina, sangrenta, alienígena | Alta | Fenda vermelha no céu; gelo com veios rubros |
| Forja: sucesso | Euforia e orgulho público | Pulso quente, flash breve | triunfante, sonora, dourada | Pico curto | Explosão de faíscas e o novo brilho da runa acendendo |
| Forja: item destruído | Perda seca, sem humilhação | A luz da bigorna se apaga e a cor esfria | seca, cinzenta, silenciosa | Queda brusca | O item se desfaz em cinza, com som abafado |
| Morte e derrota | Frustração breve, vontade de voltar | A tela dessatura para cinza, com vinheta | pesada, abafada, curta | Baixa | Cinza subindo do corpo; orbe de vida vazia |
| Login e seleção | Pertencimento e expectativa | Quente, contraste alto, luz de fogo vinda de baixo | solene, épica, ornamentada | Baixa | Heróis junto à fogueira diante da muralha de Brasalume; brasas no ar |

**No jogo (2026-12-02):** as linhas de Morte, Invasão das Cinzas, Masmorra e Cripta e as duas da Forja já mudam a tela inteira
pelo pós-processamento da URP (`Core/Visual/ScreenMood.cs` guarda os números; `Client/KezorMood.cs` aplica). A Invasão também
liga a chuva de cinza e brasas em volta da câmera. Os números de cada clima são as constantes do topo do `ScreenMood`.

## 3. Shape Language

**Heróis: largos no topo, simétricos, ornamentados** (Regra visual; pilares 1 e 3). Ombreiras, elmos e asas formam um triângulo invertido que comunica força e status. A massa sobe com o nível (Princípio 1). Cada classe tem um traço que se lê na distância isométrica:

| Classe | Traço distintivo | Forma base |
|---|---|---|
| Guardião | As ombreiras mais largas do jogo; com escudo, o pavês alto | Bloco retangular |
| Arcanista | Capuz alto pontudo e cajado acima da cabeça | Triângulo vertical |
| Patrulheiro | Arco longo diagonal e aljava | Diagonal |
| Lâmina | Espada longa com a runa acesa na lâmina, mão livre com brilho de magia, manto esfiapado e postura inclinada | Silhueta estreita, em cunha |
| Comandante | Estandarte nas costas e crista alta | Vertical com bandeira |
| Invocadora | Grimório flutuante e manto em sino | Triângulo de base larga (a única larga embaixo) |
| Punho de Brasa | Manoplas enormes com chama, torso com faixas | V com massa nas mãos |

**Monstros: assimétricos, orgânicos, sem metal trabalhado** (pilar 3). Monstro nunca tem a silhueta simétrica nem o rebite de runa dos heróis. Chifres tortos, espinhos e corcunda indicam ameaça. Chefes são grandes e têm uma única peça marcante (coroa, chifre partido).

**Ambiente: formas arredondadas, normais suaves, aresta dura só acima de 70°.** O mundo macio e envelhecido contrasta com o herói afiado e brilhante, que sempre se destaca. Ruínas e muralhas podem ter arestas duras porque são obra humana.

**Interface: facetas, não curvas** (Regra visual; pilar 3). Cantos chanfrados a 45° ecoam o metal das armaduras, não o ambiente. Só as orbes e o minimapa são redondos, porque são o "corpo" do herói (vida, mana, posição). As runas são losangos facetados com centro aceso: a mesma forma no item, na interface e no rebite das armaduras.

## 4. Color System

**Paleta do mundo**

| Cor | Hex | Papel |
|---|---|---|
| Carvão | `#1a1512` | Sombras, ruínas, base de tudo |
| Ferro velho | `#4a3f36` | Pedra trabalhada, muralhas |
| Musgo cinza | `#4f5a3e` | Vegetação dessaturada |
| Ocre de pedra | `#8a7656` | Terra, caminhos, luz de dia |
| Névoa | `#9aa4a8` | Névoa baixa, distância |
| Luar | `#6f86a8` | Luz noturna e masmorra |
| Brasa | `#ff6a1a` | Fogo, tochas, segurança |

O mundo fica dessaturado para que heróis, refino e itens sejam as coisas mais saturadas da tela.

**Temperatura por mapa:** Vale neutro-quente (noite fria); Pântano verde-oliva frio; Cripta azul-acinzentada com tocha (vidro negro, nunca violeta: o violeta é do +13); Escarpa da Geada Rubra branco-azulada e gelada, com o vermelho só na Fenda (corrigido em 2026-12-01: o texto antigo dizia ocre, mas o mapa e o GDD são de geada). Faixas do roteiro (construídas em 2026-12-01 e 2026-12-02, grupos próprios em `design/art/paleta.json`): Catacumbas de Ossário mais fria e escura que a Cripta, osso velho e cera (`catacumbas_ossario`); Pico da Geada Eterna branco-azulado, sem o vermelho da Fenda (`pico_geada_eterna`); Dunas de Sal Rubro ocre-avermelhada e quente, a única quente do roteiro (`dunas_sal_rubro`); Pântano Lúgubre preto-azulado com luz-fátua verde-fria (`pantano_lugubre`); Cidadela Partida pedra cinza-fria com brasa nas rachaduras (`cidadela_partida`). Cerco: Fortaleza de Cinzarrubra em tarde de cinza, pedra cinza-avermelhada e brasa contida (`fortaleza_cinzarrubra`). Eventos: Santuário da Vigília em brasa intensa em volta da Pira (`santuario_vigilia`); Arena do Crepúsculo neutra e escura, com o véu do crepúsculo vinho, nunca violeta (`arena_crepusculo`).

**Interface:** carvão, ferro e bronze com um único acento (brasa/âmbar = foco e ação), como no `docs/UI_GUIDE.md`. Cores de raridade e de runa só aparecem em itens. A interface é mais quente e metálica que o mundo.

**Social:** nome normal `#efe6d4`; grupo `#8fd0ff` com ícone de elo; guilda com o brasão ao lado do nome; PK `#ff6a5a` com caveira; PK alto `#c8261c` com caveira dupla.

**Pares que falham no daltonismo e reforço**

| Par | Reforço |
|---|---|
| Vida `#c8261c` x ok `#8fe08f` | Vida sempre na orbe esquerda; ok com ícone de visto |
| Refinado `#ffd36a` x épico `#ff8a3a` x +11 `#ff8a2a` | Moldura do slot diferente por raridade; número "+11" sempre escrito |
| +13 `#a77bff` x mana `#2457c8` | Contextos separados (item x orbe); +13 tem dois anéis |
| Ascendente `#6dff9e` x comum `#e8e2d0` | Ícone de asa no nome e prefixo em texto |
| PK `#ff6a5a` x grupo/normal | Caveira e som de alerta ao se aproximar |
| Brasa `#ff6a1a` x épico `#ff8a3a` | Épico sempre com moldura e partículas; brasa nunca em nome de item |
| Brasa `#ff6a1a` (destaque da interface) x perigo `#ff6a5a` | Perigo sempre com ícone de alerta (triângulo facetado); o destaque em brasa nunca leva ícone |

Refinado `#ffd36a` é igual ao brilho +9. Isso é intencional, mas o texto "+9" sempre acompanha.

## 5. Character Design Direction

**Um estilo só: mid poly facetado.** Todo personagem (herói, NPC, monstro) é malha de faces planas com cor por vértice e AO
assada, sem textura. O corpo base dos heróis é o mesmo esqueleto de ~4 mil triângulos por classe (`*Base.fbx`), proporção heroica
de 7 cabeças, mãos e pés um pouco maiores que o real para ler na câmera alta. Os modelos antigos em bloco (cabeça cúbica, rosto
de dois pontos, `Art/previews/Classes.png`) saem do jogo: nenhum personagem novo usa esse estilo e os que sobrarem são trocados.

**Como se distingue de longe** (câmera padrão: 50° de inclinação, distância 11 m, herói com 110 a 140 px de altura em 1080p):

| Quem | Forma | Material | Cor | Nunca |
|---|---|---|---|---|
| Herói | Simétrico, largo no topo (seção 3), arma acima da cabeça ou atravessada | Metal polido contra couro e tecido foscos | Paleta `heroi`: metal, couro, bronze e o acento da classe | Cor de monstro (carne, quitina) no corpo |
| NPC da vila | Silhueta comum, sem ombreira nem asa, postura parada | Só tecido e couro | `mundo.tecido_mundo` e `heroi.couro`, um acento por papel (ferreiro brasa, baú bronze) | Brilho, aura, metal trabalhado |
| Monstro | Assimétrico, orgânico, corcunda ou espinho (seção 3) | Carne, quitina, pelo, pedra | Paleta `monstro`; olho ou ferida em brasa | Rebite de runa, simetria de armadura, cor de runa |
| Chefe | Monstro 1,8 a 3 vezes maior com uma peça marcante | Igual ao monstro | Igual ao monstro, com um brilho próprio da paleta `efeitos` | Anel no chão (é do refino) |

**Rosto e pose.** Os heróis não mostram rosto detalhado: elmo, capuz ou viseira (a 120 px um rosto vira ruído). Onde o rosto
aparece (seleção, NPC), são planos simples sem olho pintado em bloco. A pose de espera é heroica e estável (peso nos dois pés,
arma pronta); a de combate inclina o tronco para o alvo. Nada de pose cômica ou rosto de desenho.

**O que sobrevive na distância (LOD).** Detalhe menor que 4 px na câmera padrão (cerca de 6 cm no herói) não entra na malha:
vira cor de vértice ou some. Filigrana é faixa de cor, não geometria. O que sempre precisa ler: silhueta da classe, cor do acento,
brilho de refino, asas. Sem LOD automático por enquanto: o orçamento da seção 8 já é o do zoom mais afastado.

**Brilho de refino não apaga o herói.** Nas faixas +13 e +15 o brilho é uma camada sobre o material: o metal, o couro e a
silhueta continuam legíveis. Se na captura o herói vira uma mancha de uma cor só (como `Art/previews/urp_heroi15_antes.png`),
o brilho está forte demais e deve baixar até o material reaparecer (Princípio 3 vence o exagero).

## 6. Environment Design Language

**Arquitetura de Brasalume:** vila fortificada de pedra escura (`mundo.pedra`), madeira enegrecida (`mundo.madeira`) e telhados
de ardósia ou telha queimada (`mundo.telhado`), com muralha alta e torres. A cultura é de ferreiros e vigias: braseiros, forjas,
estandartes vermelho-ferro, nada de cores alegres de feira. Lojas e barracas usam tecido gasto (`mundo.tecido_mundo`), não listras
saturadas. Água é escura e quase parada (`mundo.agua`); a vila não tem gramado verde vivo, tem terra batida, musgo e canteiros
apagados.

**Mapas de caça:** cada mapa tem uma temperatura (seção 4) e um material dominante: Vale (terra e grama dessaturada), Pântano
(turfa, junco e água negra), Cripta (pedra fria e vidro negro), Escarpa (gelo e rocha com veios vermelhos). Ruínas usam a mesma
pedra da vila, mais gasta: o mundo é um só.

**Faixas do roteiro (120 a 400) e mapas de evento** (atualizado em 2026-12-02; detalhes de cada cena no §3.3 do GDD do mapa):

| Mapa | Material dominante | Marco visível de longe | Luz |
|---|---|---|---|
| Catacumbas de Ossário (6) | Lajes de pedra fria, osso amarelado, cera escorrida | Trono do Arquiconde com gema de brilho de cera | Velas fracas como únicas luzes; mais escuro que a Cripta |
| Pico da Geada Eterna (7) | Neve, gelo velho azul-claro, rocha fria | Trono de gelo da Rainha no cume, com brilho azul-claro | Dia branco e frio, neve caindo forte |
| Dunas de Sal Rubro (8) | Areia avermelhada, crosta e colunas de sal, arenito | Muralhas quebradas do Templo de Sal | Sol baixo e quente; poeira de areia no vento |
| Pântano Lúgubre (9) | Água preta-azulada, lodo, musgo escuro, pedra úmida | Ilha do Afogador cercada de poças | Escuro; luzes-fátuas verde-frias que somem de perto |
| Cidadela Partida (10) | Pedra cinza-escura e basalto, entulho | Trono de basalto com gema de brasa | Tochas e rachaduras de brasa nas colunas partidas |
| Santuário da Vigília (evento) | Pedra queimada, ferro, cinza | A Pira acesa no centro | A Pira e os braseiros; o resto em sombra |
| Fortaleza de Cinzarrubra (5 e 105, cerco) | Pedra de muralha cinza-avermelhada, chão de cinza e terra queimada, ferro nas ameias e nos portões | Três muralhas com torreões e a Torre do Selo no centro | Tarde de cinza, sol de lado; braseiros nos vãos dos portões e brasa contida no anel do escudo |
| Arena do Crepúsculo (evento) | Areia escura e pedra, estandartes vermelho-ferro | O fosso circular e o anel do crepúsculo | Tochas na arquibancada; o fosso fica neutro para os heróis brilharem |

Em todos, o que não tem modelo próprio reaproveita modelos existentes com tinta da paleta do mapa até a fase de arte no Blender.
Nenhum destes mapas usa violeta, dourado vivo nem ciano saturado: são as cores do refino (`reservado_itens`).

**Textura:** nenhuma textura pintada nem PBR. Cor por vértice da paleta, AO assada no Blender e o ruído de detalhe do shader
(`DetailTextures`). Variação de cor entre faces vizinhas de no máximo um degrau da rampa, para a peça não parecer xadrez. Fonte
de luz (tocha, janela, braseiro) é a única coisa clara do cenário, e é emissiva pelo alfa da cor (alfa < 0,5).

**Densidade de objetos:**

| Área | Densidade | Regra |
|---|---|---|
| Praça e ruas da vila | Alta | Um ponto de interesse a cada ~8 m (banca, poste, estandarte), corredor de 4 m livre para andar |
| Vale e Pântano | Média, em grupos | Grupos de 3 a 7 objetos com clareiras entre eles; nada solto e isolado no meio do caminho |
| Cripta | Baixa | Paredes, pilares e tochas; o vazio e o escuro fazem o clima |
| Escarpa | Baixa | Agulhas de gelo e fendas como obstáculo; o horizonte aberto é o cenário |
| Catacumbas e Cidadela | Baixa | Como a Cripta: paredes, colunas e luzes locais; entulho e ossos só junto das paredes, nunca no meio do corredor |
| Pico e Dunas | Baixa a média | Obstáculos grandes e espaçados (rochas do anel, colunas de sal) com horizonte aberto; detalhe pequeno em grupos |
| Pântano Lúgubre | Média, em grupos | Como o Pântano: árvores mortas e juncos em grupos; as poças fundas ficam visíveis (o passo para nelas) |
| Fortaleza | Baixa | Pátios livres para a batalha; entulho só encostado do lado de fora da muralha externa, longe do caminho dos portões; as cores dos lados ficam nos ícones, nunca no cenário |
| Santuário e Arena | Baixa no centro | O centro (Pira, fosso) fica limpo para o combate em massa; braseiros, estandartes e arquibancada só na borda |

**Contar história pelo ambiente:** brasa contida perto de quem protege (vila, acampamento), cinza e ruína onde a Invasão passou,
ossos e armas perto dos ninhos de monstro. Todo mapa tem pelo menos um marco visível de longe (fonte da praça, trono, fenda).

## 7. UI/HUD Visual Direction

A interface segue o `docs/UI_GUIDE.md` (paleta, tokens e componentes) e o `docs/ESTILO_REFERENCIA.md` (molduras e barra). Este
guia só fixa o que faltava:

- **HUD na tela, não no mundo:** barra única embaixo com orbes; no mundo só nome, barra de vida do alvo e números de dano. Placas
  de nome usam as cores sociais da seção 4.
- **Tipografia:** títulos em Cinzel; texto corrido na fonte do UI_GUIDE. Hierarquia: título de janela 20 px, cabeçalho 16 px,
  texto 14 px, nota 12 px (mínimo absoluto, em 1080p; a escala de interface aumenta tudo junto).
- **Ícones:** losango facetado, fundo carvão, desenho em uma cor clara com brilho de brasa no ponto de foco; gerados pelo menu
  Kezor ▸ ícones, nunca baixados prontos.
- **Animação:** curta e seca (120 a 180 ms), sem quicar. Brilho de brasa pulsa só no que pede ação (botão principal, item novo).
- **Conflito decidido:** onde a moldura ornamentada atrapalha a leitura (tooltip comprido, grade do inventário), a moldura
  afina e o conteúdo ganha (Princípio 3).

## 7.1 Direção 2.0: mundo aberto sóbrio (10/12/2026)

Plano em `design/gdd/direcao-mundo-aberto.md` §7. O Kezor deixa o brilho de "MMO de bônus" e vai para um mundo aberto mais
realista e sóbrio, inspirado no clima dos MMORPG ocidentais de mundo aberto, mas com formas, nomes e paleta próprios.

- **Grade da tela:** fora das masmorras a tela fica levemente dessaturada (`ScreenMood.WorldSaturation` = -14) com contraste
  leve (`WorldContrast` = +6). As masmorras ficam mais frias e duras que o mundo aberto (-20 / +16). Travado em
  `ScreenMoodTests.OpenWorldIsSober_DungeonsAreColderAndHarder`.
- **Roupas e NPCs:** tons terrosos (couro, lã tingida, ferro, latão gasto). Brilho só em runa, lente, essência e item encantado,
  nunca em tecido. Referência: Mestra Oriel, dos Ofícios (`Art/previews/npc_mestra_oficios.png`, `Art/scripts/kezor_oficios.py`).
- **Placas de nome com karma:** inocente na cor social normal, em combate PvP (flag) lilás `#c48cff`, caótico vermelho `#ff5a5a`,
  caótico com karma alto vermelho escuro `#c22a2a`. Raça e profissão aparecem na janela do personagem.
- **HUD:** o alvo travado (Tab/F) é a informação principal de combate; efeitos de tela grandes ficam para morte, Invasão e Forja.

## 8. Asset Standards

| Item | Padrão |
|---|---|
| Fonte | Scripts Python do Blender em `Art/scripts/` (todo modelo é gerado ou ajustado por script, para ser refeito igual) e `.blend` em `Art/` |
| Cor | Só da paleta (`from kezor_palette import P` no Blender; `KezorPalette` no C#). Cor nova entra primeiro no `design/art/paleta.json` |
| Exportação | FBX pelo `kezor_export.py`: Forward -Z, Up Y, escala 1, `FBX_SCALE_ALL`, transformações aplicadas; 1 unidade = 1 m; pivô nos pés |
| Pastas | `Assets/Resources/Models/<Classes|Monsters|Npcs|Environment|Equip|Wings|Mounts|Pets>/`, carregados com `Resources.Load` |
| Nomes | PascalCase em português, sem acento: `GolemDeBasalto.fbx`, `ArvoreMorta.fbx`; peça de set: `<Set><Peça>` |
| Material | Um só (`Kezor/LowPoly`), cor por vértice; emissivo por alfa < 0,5; nenhum material ou textura por peça (SRP Batcher) |
| Prévia | Captura em `Art/previews/<nome>.png` a cada modelo novo ou trocado, na luz do mapa onde ele aparece |

**Orçamento de triângulos** (o mesmo para 100 heróis na tela numa GTX 1060, Princípio 3):

| Categoria | Triângulos |
|---|---|
| Corpo base do herói | ~4 000 |
| Set pesado completo (elmo, armadura, calça, luva, bota) | até 10 000 |
| Herói inteiro com arma e asas | 20 000 a 25 000 |
| Arma | 300 a 1 500 |
| Asas | até 4 000 |
| Monstro comum | 1 500 a 4 000 |
| Chefe | até 12 000 |
| NPC | até 6 000 |
| Objeto pequeno (barril, caixote, poste) | 50 a 800 |
| Prédio | 1 000 a 4 000 |

**Conflito decidido:** asas grandes e set pesado (Princípio 1) contra 100 heróis na tela (Princípio 3): o set pesado tem teto de
10 mil, e o que passa disso vira cor de vértice, não malha.

**Como ficar dentro do orçamento nos scripts do Blender** (decidido em 2026-12-10, depois de medir os modelos da Direção 2.0):
- Cenário (props, prédios, marcos) é montado **facetado**: a função `build_*` do script desliga o arredondamento das caixas
  (`global ROUND; old, ROUND = ROUND, False`, devolvendo no `finally`). Facetado combina com o mid poly e corta de 2 a 7 vezes
  os triângulos (o mausoléu foi de 22 mil para 3 mil).
- Monstros e NPCs continuam **arredondados** (facetados viram bloquinhos, contra a regra de monstro orgânico). Para caber no
  teto, use caixas de um segmento por canto (`BIG_SIZE = 0.9` durante a montagem) e `midpoly(level=0)`; subdivisão inteira
  (`level=1`) só em chefe, e só se a prévia mostrar diferença.
- Meça antes de exportar (triângulos do objeto avaliado, filhos incluídos) e anote o número na tabela de `Art/PROGRESSO.md`.

## 9. Reference Direction

Referências de **gênero e sentimento**, nunca de forma (seção 1 e `docs/ESTILO_REFERENCIA.md`, Limites):

| Referência | O que tirar | O que evitar |
|---|---|---|
| MMORPGs isométricos de fantasia dos anos 2000 (o gênero do MU Online) | Equipamento como status, brilho de refino, asas grandes, barra com orbes | Copiar peça, set, asa ou moldura; usar arquivo de outro jogo |
| ARPGs de fantasia sombria com luz de tocha | Poças de luz quente num mundo escuro; a tocha como segurança | Realismo, sangue exagerado, textura pintada |
| Arte low poly facetada com cor por vértice | Faces planas legíveis, gradiente por vértice, silhueta limpa | Estilo "de bloco" infantil (cabeça cúbica, olho de pixel) e cores de brinquedo |
| Ilustração de forja e metalurgia | Brasa, metal aquecido, faísca, ferramenta pesada | Estética steampunk de engrenagens |
