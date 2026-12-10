# Kezor — Documento de design (vertical slice)

**Premissa.** O Véu entre os mundos rachou e as Cinzas avançam sobre os vales. Brasalume é uma vila murada que mantém acesa
a Fonte de Brasas, a última chama que repele as Cinzas. Heróis caçam no Bosque Cinzento ao redor para ficar fortes antes
que a próxima Invasão chegue ao portão sul.

## Classes
As regras e fórmulas das classes (atributos, pontos por nível, vida, mana, AG, dano, defesa, taxas e velocidade de ataque)
são as do MU Online clássico. A tabela completa, com a equivalência de cada classe, está em `docs/MECANICAS_MU.md`.

| Classe | Código | FOR/AGI/VIT/ENE | Pontos/nível | Alcance básico |
|---|---|---|---|---|
| Guardião Rúnico | GUA | 28/20/25/10 | 5 | 2,3 (corpo a corpo) |
| Arcanista do Véu | ARC | 18/18/15/30 | 5 | 7 |
| Patrulheiro Selvagem | PAT | 22/25/20/15 | 5 | 8 |
| Lâmina Arcana | LAM | 26/26/26/26 | 7 | 2,4 |
| Comandante do Estandarte | COM | 26/20/20/15 | 7 | 2,9 (lança) |
| Invocadora de Ecos | INV | 21/21/18/23 | 5 | 6,5 |
| Punho de Brasa | PUN | 32/27/25/20 | 7 | 1,9 |

As quatro classes novas são **originais do Kezor** (arquétipos genéricos do gênero: híbrido, suporte de auras, invocador e lutador
desarmado). Nenhuma copia nome, kit, visual ou regra de desbloqueio de outro jogo; todas podem ser criadas desde o início.

Nível máx. 400 · tabela de experiência do MU (ver `docs/MECANICAS_MU.md`).
**Renascimento**: no nível 400, custa 1.000.000 × (renascimentos+1) de ouro; volta ao nível 1 com atributos base e 500 pontos por renascimento (máx. 50).
Acerto (MU): se TA > TD, 1 − TD/TA; senão 3%. Skills somam o seu dano ao dano base e usam o multiplicador da classe.

### Skills
Dano das skills (regra do MU): o valor soma de `dano` a `dano × 1,5` ao dano base e o total é multiplicado pela classe
(Guardião 200% + ENE/10%, Lâmina 200%, Comandante 200% + ENE/20%, Punho 50% + ENE/10%, demais 100%).

Como no MU, cada classe nasce com suas skills iniciais e aprende as outras com **orbes e pergaminhos** (requisitos de nível e
atributos, item cai de monstros ou a loja vende os básicos); armas e escudos com a opção **Skill** dão a skill do tipo enquanto
equipados. Cada skill tem a sua mana e o seu AG. A lista completa, com números e de onde vem cada uma, está em
[`MECANICAS_MU.md`, seção 10](MECANICAS_MU.md#10-skills).

**Estandartes** (Comandante): objetos no chão (`B` no snapshot), um de cada tipo por Comandante; a aura vale para o dono e o grupo
dentro do raio de 6 m (não soma dois estandartes do mesmo tipo: vale o maior). O valor cresce com o Comando e a energia, `(COM/25 + ENE/30)` como no MU: Fúria 15% + ¼ disso (até +50%), Muralha 20 + ½ (até +100 de defesa), Vento 20% + 1/10 (até +35%). A Fúria pede comando 300 e a Ordem: Cerco de Ferro, comando 70 (`design/gdd/classes-and-attributes.md` §3.4).
**Ecos** (Invocadora): monstros aliados controlados pelo servidor (A*), força = 1 + ENE/110 + nível/10 (era nível/100 até 2026-12-02: o eco deixava de ferir os monstros da faixa a partir do ~100); atacam o alvo da dona,
não podem ser alvo, e somem ao acabar o tempo, se a dona sair, morrer ou trocar de mapa. O abate conta para a dona.
**Skills sem alvo** (buff, estandarte, eco) pedidas no meio do golpe automático entram numa fila e saem no próximo intervalo, sem parar o ataque.
**Maldições**: lentidão reduz a velocidade do monstro; chaga dá dano por segundo creditado a quem lançou.
**Fluxo de Brasa** (Punho, nv 10+): 5 golpes no mesmo alvo com no máximo 1,5 s entre eles → explosão extra de (FOR+AGI)×0,8 (acerto Combo).

**Equilíbrio**: como no MU, as classes não são equilibradas entre si em cada fase (o antigo teste de equilíbrio entre classes foi removido).

**Combo do Guardião** (nv 10+): 3 skills seguidas, com pelo menos 2 diferentes, em até 3 s → golpe extra de (FOR+AGI+ENE)÷2 (fórmula do MU).

### Tipos de acerto
Normal (aleatório mín–máx) · **Crítico** (dano máximo; +5% por item com Sorte) · **Golpe Ascendente** (máx +20%; itens Ascendentes) · **Combo**.
Dano = base × %skill + fixo − defesa − redução%; piso = max(1, nível/10).

## Itens
- Bônus por nível de refino: +3 por nível até +9; depois +4, +5 … +9 por nível (**+15 = +66**).
- Opção adicional (Runa Vital): +4 por ponto, máx. +28. **Ascendente** (as opções excelentes do MU): +25% do status base
  + uma opção sorteada entre as 6 da arma (+10% Golpe Ascendente, dano + nível/20, +2% de dano, +7 de velocidade, vida ao abater,
  mana ao abater) ou as 6 da armadura (+4% de vida, +4% de mana, −4% de dano recebido, 5% de reflexo, +10% de taxa de defesa,
  +40% de ouro dos monstros). Uma 2ª opção sai em 1 de cada 1000 itens (máximo 2, como no MU).
- Requisito de FOR/AGI cresce 3% por nível. Durabilidade < 20% = status pela metade; 0 = item não conta.
- Conjuntos: Couro (todas), Escamas (Guardião/Patrulheiro), Véu (Arcanista), Placas Rúnicas (Guardião).
- **Itens do roteiro (120–400)**: três faixas de armas, uma por classe (Ossário, nível de drop 140; Sal Rubro, 210; Cidadela Partida,
  310), escaladas das armas da Geada Rubra por `(nível de drop + 40) / 118`; um escudo do Guardião por faixa; Anel do Ossário,
  Amuleto da Miragem de Sal e o Selo do Rei Partido (só do Rei). Cada chefe do roteiro sempre deixa uma arma da sua faixa.
  Detalhes em `design/gdd/items-high-tier.md`.

### Runas
| Runa | Uso | Sucesso | Falha |
|---|---|---|---|
| Runa da Aurora | +0→+6 | 100% | — |
| Runa do Eclipse | +0→+8 | 50% (75% com Sorte) | +7/+8 voltam a +0; abaixo disso cai 1 nível |
| Runa Vital | opção +4 (até +28) | 50% | opção zerada |
| Cristal do Vórtice | catalisador da Forja | — | — |

### Forja Arcana (Ferreiro Bram, só na vila)
| Alvo | Base | com Sorte | Aurora+Eclipse | Vórtice | Ouro |
|---|---|---|---|---|---|
| +10 | 60% | 75% | 1+1 | 1 | 2 kk |
| +11 | 55% | 75% | 2+2 | 1 | 4 kk |
| +12 | 50% | 75% | 3+3 | 1 | 6 kk |
| +13 | 45% | 70% | 4+4 | 1 | 8 kk |
| +14 | 40% | 65% | 5+5 | 1 | 10 kk |
| +15 | 35% | 60% | 6+6 | 1 | 12 kk |
Falha destrói o item; runas sempre consumidas. Chance de levar +9 a +15 sem Sorte ≈ 1%.
**Arma do Vórtice**: equipamentos +4~+8 + 1 Cristal do Vórtice (+8% por Aurora, +5% por Eclipse); taxa = Σ(nível·4 + opção·3 + Sorte 5), máx. 80% → Lâmina do Vórtice.

**Asas** (material: Pena de Brasa, cai de monstros nível 14+ a 4%; o Arauto deixa 3):
| Asas | Receita | Taxa | Ouro | Se falhar |
|---|---|---|---|---|
| Asas de Cinza (nível 40) | arma/armadura +7 ou mais + 5 Penas + 1 Aurora | 50% + 5%/nível acima de +7 (+10% Sorte), máx. 75% | 1 kk | perde tudo |
| Asas do Crepúsculo (nível 80) | Asas de Cinza + 10 Penas + 1 Eclipse + 1 Vórtice | 40% + 3%/nível das asas, máx. 70% | 5 kk | as asas voltam |
| Asas de Brasalume (nível 150) | Asas do Crepúsculo +7 + 20 Penas + 2 Vórtice + 1 Aurora + 1 Eclipse | 30% + 4%/nível acima de +7, máx. 60% | 20 kk | as asas voltam |
| Asas de classe (nível 220) | Asas de Brasalume +9 + 30 Penas + 2 Vórtice + 2 Aurora + 2 Eclipse | 25% + 5%/nível acima de +9 (+10% Sorte), máx. 55% | 50 kk | as asas voltam |

As asas de classe saem conforme a classe de quem forja e só essa classe veste: **Asas Demoníacas** (Guardião, Lâmina
Arcana, Punho de Brasa), **Asas do Grifo** (Patrulheiro, Comandante) e **Asas da Fada Celeste** (Arcanista,
Invocadora). Defesa 40, +46% de dano e 42% de absorção. Por nível de runa, toda asa ganha +2% de dano (as do Crepúsculo, +1%) e +0,5% de absorção.

## Equipamento, asas, montarias e mascotes
- **O equipamento não aparece no corpo do herói** (decisão de 2026-12-10: não cabe num jogo feito por uma pessoa). O herói é
  sempre o corpo da classe com a arma inicial da classe na mão. Arma, escudo, elmo, armadura, calças, luvas, botas e asas
  valem pelos atributos e aparecem como ícone no inventário; o refino (+7 a +15) e a opção Ascendente não acendem brilho nem aura.
- Montaria e mascote continuam visíveis (são companheiros, não peças do corpo). O servidor manda a aparência no snapshot
  (`@S`, campo `id.nível.asc,...,/montado`) e o cliente só usa a montaria e o mascote.
- **Asas** (slot próprio, aceitam runas): dano +12/+32/+39% e absorção 12/25/39% (valores do MU; por nível de runa +2% de dano, +1% nas do Crepúsculo, e +0,5% de absorção)
  e defesa 8/16/28. Absorção total limitada a 80%.
- **Montarias** (loja da Tália; **X** monta/desmonta): Lagarto de Basalto (nível 20, +35% de velocidade, 1,5 kk) e
  Lobo de Brasas (nível 50, +60%, 6 kk). O servidor move o herói, então a velocidade não pode ser forjada pelo cliente.
  Atacar, usar skill, cair ou tirar a montaria desmonta.
- **Mascotes** (loja da Tália): Diabrete de Cinza (nível 10, 300 k) recolhe os itens do dono num raio de 6 m e dá +10% de ouro;
  Lume Guardião (nível 25, 800 k) dá +15 de defesa e −5% de dano recebido.
- **Joias** (slots Amuleto, Anel 1 e Anel 2; só atributos, 1×1, não se desgastam nem aceitam runas): Anel de Basalto (-4% de dano
  recebido), Anel do Pulso Vivo (+60 de vida), Anel da Maré Arcana (+50 de mana), Anel da Brasa Afiada (+5% de dano, só cai),
  Amuleto do Lume (+120 de vida, -3% de dano recebido), Amuleto da Cinza Rúnica (+80 de mana, +6% de dano, só cai).
  O anel entra no primeiro dedo livre; com os dois ocupados troca o Anel 1. Caem com 1,2% de chance (chefe 25%) até o nível do
  monstro + 5; os comuns e o Amuleto do Lume estão na loja da Tália.
- **Armas épicas** (caem do Golem de Basalto e do Arauto): Fendente Rubro (Guardião), Cetro da Aurora Velada (Arcanista)
  e Arco Sussurro de Brasa (Patrulheiro), com faíscas próprias e rastro no golpe.

## Mapa: Vale de Brasalume (340 × 340)
- **Vila de Brasalume v2** (centro do Vale de 340 m; a área segura é o miolo dentro da muralha): muralha a 52 m do centro com quatro portões em arco
  (vão de ~8 m) entre torres redondas.
  - Praça da Fonte de Brasas, onde o herói renasce, com raio de 11 m. Uma rua circular a 20 m e quatro ruas retas até os portões.
  - Distritos:
    - mercado a nordeste (Mercadora Tália, quatro barracas);
    - forja a sudeste (Ferreiro Bram);
    - templo a noroeste (Irmã Vesna);
    - estábulo a sudoeste (Cavalariço Doran);
    - Hadrik (guildas) e Ilsa com o baú, na beira da praça.
  - 24 casas em dois anéis, em quatro modelos: Casa2A, Casa2B, Casa2C e Sobrado2.
  - Postes de lanterna ao longo das ruas e braseiros nos portões. Guardas nos quatro portões e moradores com falas próprias.
  - Monstros, portais (a leste) e o bosque ficam fora da muralha.
- **Escala do cenário**: o herói tem ~1,8 m; casas 7–9 m, torres ~11 m, muralha ~6 m, árvores 5–9 m, arcos de portal ~5 m.
  Os prédios v2 já vêm em tamanho real do Blender (`Art/scripts/kezor_town2.py`). Alcance do baú e da guilda 6,5 m;
  área de visão (AOI) 60 m.
- **Noite do Vale**: luar azul fraco; a luz quente vem de até 8 luzes locais (braseiros dos portões, postes, forja, fonte,
  portais) somadas no shader. Emissivo acima de 1 no buffer HDR (faíscas, brasas, magias)
  com o Bloom da URP; liga/desliga e intensidade nas Opções.
- **Bosque Cinzento**: quanto mais longe da vila, mais forte. Estradas nos 4 sentidos; cantos queimados no sudeste e noroeste.

| Monstro | Nv | HP | Onde | Comportamento |
|---|---|---|---|---|
| Lodo Musgoso | 2 | 60 | portões S/L/O (o sul é o mais perto da Fonte) | passivo |
| Lobo Cinzento | 8 | 180 | portão N, nordeste | agressivo, rápido |
| Aranha Tecelã | 14 | 330 | noroeste, sudeste | agressiva |
| Ossada Errante | 22 | 620 | sudoeste, nordeste | agressiva |
| Golem de Basalto | 35 | 1500 | cantos queimados | agressivo, lento, forte |

Drops por abate: item 12% (refino até +min(nv/10, 6), Sorte 25%, Skill 50% em armas, opção 25% de +4 a +12, Ascendente 0,1% sem refino e com skill, chefe 20%; como no MU, `design/balance/drops-mu.md`) · runa 2,5% · poção 9% · ouro com 50% de chance (exp ganha + 7).
Grupo: até 5 no raio de 25 u; bônus do MU de 160/180/200/220% (2 a 5 membros) ou 230/270/300% com classes todas diferentes (3+), dividido por nível.

## Eventos (horários fixos de Brasília)
- **Invasão das Cinzas**: toda hora cheia (00:00 a 23:00), aviso 30 s antes, só para **nível 20+** (abaixo disso o herói não fere
  nem é alvo dos monstros dela). O **Arauto das Cinzas** (nv 30, 6000 HP) e 8 **Crias das Cinzas** surgem no portão sul. O Arauto
  deixa 3 runas garantidas e item com 20% de chance de Ascendente. Some após 5 min se ninguém vencer. No sábado, a das 21:00 não
  acontece (é a hora do cerco).
- **Fenda da Geada Rubra**: a cada 2 h na meia hora ímpar (01:30, 03:30, ..., 23:30), 10 min, no centro da Escarpa: Estilhaços da
  Fenda (95) e o chefe **Colosso da Geada Rubra** (115).
- **Vigília da Chama**: a cada 2 h às :45 das horas pares (00:45, 02:45, ..., 22:45), até 10 min, **nível 150+**, no Santuário da
  Vigília (`/warp VIGILIA`, de graça, só do aviso até o fim). Quatro ondas de 12 marcham dos três portões até a Pira (cada monstro que
  chega tira 4 de 100 de chama); a 5ª traz o **Devorador de Brasas** (240). Derrubá-lo com a Pira acesa premia os 5 primeiros em dano
  (runas e ouro proporcional à chama). Detalhes em `design/gdd/event-vigil.md`.
- **Arena do Crepúsculo**: a cada 2 h às :15 das horas ímpares (01:15, ..., 23:15), **nível 100+**, `/warp ARENA` de graça nos 60 s
  antes do início. Três rodadas de todos contra todos (grupo e guilda não protegem, sem PK): o crepúsculo fecha o fosso de 20 m a
  4 m e queima 8% da vida por segundo de quem fica fora. Abate +2, último de pé +3. Com 4 heróis ou mais, o pódio leva runas e
  ouro (2,5 M / 1,2 M / 600 k). Quem chega depois do início assiste da arquibancada; os pontos das Arenas com prêmio somam no
  ranking da semana (`RANKING ARENA`, semana a partir de segunda 00:00). Detalhes em `design/gdd/event-arena.md`.
- Se o servidor ligar no meio de um horário, o evento daquele horário não acontece. Para testar: `GM EVENT`, `GM RIFT`, `GM VIGIL`, `GM ARENA` (abre a entrada; de novo, começa).
(Detalhes em `design/gdd/maps-and-events.md` §3.7–3.9; conjuntos, joias, montarias e mascotes em `design/gdd/sets-and-accessories.md`.)

## Conjuntos de armadura (bônus com as 5 peças)
| Conjunto | Classes | Bônus |
|---|---|---|
| Couro | todas | defesa +5, taxa de defesa +5% |
| Escamas | Guardião, Patrulheiro | defesa +12, taxa de defesa +10% |
| Véu | Arcanista | defesa +6, poder mágico +15% |
| Placas Rúnicas | Guardião | defesa +20, −5% dano recebido, dano +5% |
| Trama Arcana | Lâmina Arcana | defesa +10, dano +6%, poder mágico +8% |
| Bastião | Comandante | defesa +18, −4% dano recebido, taxa de defesa +5% |
| Véu dos Ecos | Invocadora | defesa +8, poder mágico +12%, −2% dano recebido |
| Couro Ígneo | Punho de Brasa | defesa +8, dano +10% |

Armas novas: espadas da Lâmina (Lâmina Rúnica Curta, Sabre do Crepúsculo Arcano, Espada da Maré Prismática), lanças do Comandante
(Lança do Recruta, Lança de Vanguarda, Alabarda do Bastião), tomos e sinos da Invocadora (Tomo do Eco Menor, Sino de Prata Velada,
Grimório dos Mil Ecos) e manoplas do Punho (Couro Cru, Ferro Fundido, Punhos de Magma, usadas nas duas mãos). Épicas com rastro e
partículas: **Lâmina Astral Partida** (violeta), **Haste do Juramento Solar** (dourada), **Sino do Silêncio Eterno** (lilás) e
**Núcleo de Brasa Viva** (brasa).

## Mapas
| Mapa | Nível | Como chegar | Destaques |
|---|---|---|---|
| Vale de Brasalume | 1+ | (vila, renascer) | vila murada, baú, loja, forja, evento |
| Pântano de Turfa Negra | 20–45 | portal leste do Vale (o mais ao sul dos dois) ou `/warp PANTANO` (30 k) | poças de turfa intransponíveis, névoa verde; Rastejante da Turfa (24), Bruxa do Junco (30), Carniçal Afogado (36), Mariposa Fátua (42) |
| Cripta de Vidro Negro | 45–80 | portal leste do Vale (o mais ao norte dos dois) ou `/warp CRIPTA` (120 k) | salões e corredores; Sentinela de Vidro (50), Aranha de Obsidiana (58), Espectro Vítreo (66); chefe **Soberano de Vidro Negro** (78, volta a cada 4 min, sempre deixa arma épica ou asas) |
| Escarpa da Geada Rubra | 80–120 | portal leste do Pântano ou `/warp ESCARPA` (250 k) | planalto gelado com fendas e agulhas de gelo; Lince da Geada (82), Vigia de Gelo Rubro (90), Ossada Congelada (98), Serpe de Geada (106); no centro abre a Fenda |
| Catacumbas de Ossário | 120–160 | portal nordeste da Escarpa ou `/warp CATACUMBAS` (400 k) | masmorra de cinco salões, ossos e velas; Vigia Ossudo (124), Mortalha Errante (134), Carniceiro de Ossos (144), Sacerdote Ossário (152); chefe **Arquiconde de Ossário** (158, volta a cada 5 min, 4 runas e drop especial) |
| Pico da Geada Eterna | 160–200 | portal no Salão do Trono das Catacumbas ou `/warp PICO` (600 k) | encosta gelada e aberta que sobe até o cume; Harpia da Nevasca (164), Brutamontes do Pico (174), Eremita da Geada (184), Cavaleiro Hibernal (194); chefe **Rainha da Geada Eterna** (198, volta a cada 5 min) no anel de rochas do cume |
| Dunas de Sal Rubro | 200–250 | portal atrás do cume do Pico ou `/warp DUNAS` (900 k) | deserto de areia avermelhada e sal, com poços de sal e colunas de cristal; Escorpião de Sal (206), Gigante de Sal (218), Nômade Ressequido (230), Vidente das Areias (242); chefe **Tirano de Sal Rubro** (248, volta a cada 5 min) no Templo de Sal |
| Pântano Lúgubre | 250–300 | portal atrás do Templo de Sal das Dunas ou `/warp LUGUBRE` (1,4 M) | brejo escuro de poças fundas e luzes-fátuas; Sanguessuga Lúgubre (256), Ogro do Lodo (268), Lamentadora (280), Guardião Afogado (292); chefe **Afogador Ancestral** (298, volta a cada 5 min) na ilha de duas passagens |
| Cidadela Partida | 300–400 | portal no nordeste do Pântano Lúgubre ou `/warp CIDADELA` (2 M) | fortaleza em ruínas, masmorra de sete salões com brasa nas rachaduras; Sentinela Partida (310), Cão de Brasa Negra (330), Colosso Rachado (350), Juiz Sem Rosto (370), Arauto da Ruptura (388); chefe **Rei Partido** (398, volta a cada 5 min) |
| Fortaleza de Cinzarrubra | — | portal oeste do Vale, fora da muralha (só a guilda dona e as aliadas; sem `/warp`; fechada na batalha) | castelo do cerco com 3 muralhas e 3 portões, 4 estátuas guardiãs no pátio interno e 4 torres de guarda fora dos dois primeiros portões; pedra cinza-avermelhada e braseiros; na batalha de sábado vira a instância única do cerco (mapa 105) |

Voltar ao Vale por `/warp VALE` é grátis. Morrer em qualquer mapa leva à vila.

## Baú da cidade
Ilsa, a Guardiã (praça do Vale): 120 espaços com empilhamento e até 2 bilhões de ouro, só dentro da vila e perto dela.
O baú é da **conta**: os 3 personagens veem o mesmo. Itens vinculados não entram.

## Contas
Até 5 personagens por conta. Senha guardada só como hash PBKDF2-SHA256. Entrar na conta é obrigatório em todo servidor
(o jogo é só multiplayer; não há modo solo nem convidado). Uma conta só pode estar conectada uma vez.

## Multiplayer
- Todos os jogadores do canal dividem o mesmo mundo: se veem (snapshot a 10 Hz dentro do raio de visão), conversam,
  fazem grupo, trocam, montam guilda e lutam PvP fora da vila.
- PK (como no MU): matar um inocente sobe um grau (até 3, 3 h online por grau). Com PK o herói não usa `/warp` (os portais seguem
  abertos) e, ao morrer, tem 10/25/50% (por grau) de deixar cair um item do equipamento ou da mochila, sem dono; vinculado não cai,
  e guerra de guildas e cerco não fazem cair (`design/gdd/party-and-pk.md` §3.7).
- Chat: normal (perto), `/p` grupo, `/g` guilda, `/w Nome texto` sussurro (qualquer mapa), `/online` lista quem está jogando, `/eventos` (ou `/agenda`) mostra o próximo horário de cada evento e do cerco, `/ritmo` mostra abates, mortes e experiência por minuto e por hora desde a entrada no jogo (`/ritmo zerar` recomeça a contagem; serve ao playtest de `design/balance/ritmo-de-abates.md`).
- `SELECT` volta para a seleção de personagem sem desconectar (salva, sai do grupo, cancela troca/loja, avisa os outros).
- `PING` a cada 10 s; o servidor derruba conexões mudas por 60 s e salva o herói (a conta fica livre para entrar de novo).
- GM por conta (`--gm-account` no dedicado; no "Servidor deste PC" a conta do dono).

## Troca entre jogadores
Até 4 m de distância, até 12 itens e ouro de cada lado. Passo 1: travar; passo 2: confirmar. Qualquer mudança destrava os dois.
Itens vinculados não são trocados. A troca é cancelada se alguém se afastar, mudar de mapa ou cair. Na confirmação final o servidor
confere de novo cada item oferecido: se a pilha diminuiu ou o item mudou depois da trava, os dois lados destravam e conferem outra vez.

## Guildas
Fundar com Hadrik, o Arauto das Guildas (nível 100, sem custo em ouro, como no MU); entrar pede nível 6. O limite de membros é o nível do líder ÷ 10 (o Comandante soma Comando ÷ 10), até 80.
Aliança de até 3 guildas (chat `/a`) e cofre da guilda (qualquer membro deposita; só o líder saca, até 50 000 000 por vez).
Guildas, guerra, aliança, cofre e ranking valem para todos os canais (são do Realm). Cargos: **Líder** (tudo), **Oficial**
(convida e expulsa membros), **Membro**. Se o líder sair, a liderança passa a um oficial. Chat de guilda: `/g`. O nome da guilda
aparece acima do herói.

## Loja pessoal
Só dentro da vila. Até 16 itens com preço em ouro e, se quiser, em runas (Aurora, Eclipse, Vital e Cristal do Vórtice, como as
joias do MU: "100 000 + 2 aurora"); o herói fica parado com uma placa com o nome da loja. Compradores a até 6 m
abrem a vitrine e compram; o servidor só vende se o item e o preço forem os anunciados.

## Ranking
Pontuação de herói = 400 × renascimentos + nível + 100 × nível de Ascensão (desempate pela experiência). Rankings: geral, por classe e de guildas
(soma dos membros + 1000 por vitória em guerra). Tecla K.

## Guerra de guildas
O líder declara; o líder da outra guilda tem 2 minutos para aceitar. Dura 10 minutos. Cada abate entre as duas guildas fora da vila
vale 1 ponto e não dá infâmia. Vence quem fizer mais pontos (empate conta como empate); o resultado fica no histórico da guilda.

## Cerco à Fortaleza de Cinzarrubra
Semana do cerco (horário de Brasília): inscrição de domingo a segunda com o **Capitão Varek** (líder de aliança, nível 200 e 20
membros); terça, Insígnias da Fortaleza; quinta 12:00 o anúncio das 3 atacantes e as travas de guilda; sexta e sábado a dona
melhora portões e estátuas (Runas da Muralha e ouro) e cada aliança marca a lista de 25. **Sábado 21:00–21:10** a batalha: cada
aliança é um lado (escudo azul para quem defende, espadas vermelha, âmbar e violeta para os atacantes, coroa para os líderes).
Quem está na lista entra pelo portal do Vale numa instância única (até 100). Derrubados os portões e as estátuas, o escudo cai; o
selador fica 30 s parado no pedestal central com os dois laterais ocupados pelo lado dele e o castelo muda de mãos (os lados se
invertem). Às 21:10 vence quem segura o castelo. A dona cobra de 0 a 10% de imposto nas lojas de NPC. Pedra da Vida (forjada):
ponto de renascer e cura do lado. Na batalha não há troca, loja nem item largado no chão (o herói só grava ao sair). Detalhes em
`design/gdd/castle-siege.md`.

## Roteiro de conteúdo (próximos mapas, todos originais)
Faixas do 120 ao 400, sem sobreposição (`design/gdd/maps-and-events.md` §3.9); cada mapa ganha o seu GDD antes dos números:
- **Catacumbas de Ossário** (120–160, pronto: `design/gdd/map-catacombs.md`), **Pico da Geada Eterna** (160–200, pronto: `design/gdd/map-frost-peak.md`), **Dunas de Sal Rubro** (200–250, pronto: `design/gdd/map-salt-dunes.md`),
  **Pântano Lúgubre** (250–300, pronto: `design/gdd/map-gloom-marsh.md`), **Cidadela Partida** (300–400, pronto: `design/gdd/map-broken-citadel.md`). Ids 6 a 10, nessa ordem.
- Eventos: **Vigília da Chama** (pronto: defender a Pira do Santuário em ondas, `design/gdd/event-vigil.md`), **Arena do Crepúsculo** (pronto: PvP por rodadas, `design/gdd/event-arena.md`), em horários fixos.


## Inventário em grade (itens por tamanho)
Mochila 8×8 e baú 8×15. Cada item ocupa w × h casas a partir do canto superior esquerdo (sem rotação):
| Item | Tamanho |
|---|---|
| Poção, runa, cristal, mascote | 1×1 |
| Espada | 1×3 (grandes e épicas 1×4) |
| Cajado, lança | 1×4 |
| Arco | 2×4 |
| Machado | 2×3 |
| Escudo, elmo, calças, luvas, botas, manoplas, tomo/sino, montaria | 2×2 |
| Armadura | 2×3 |
| Asas | 3×2 |

Pegar, comprar, retirar do baú ou desequipar procura o primeiro lugar onde o item cabe; consumíveis empilham.
`IMOVE de para` move dentro da mochila e `VMOVE` dentro do baú; `VPUT`/`VTAKE` aceitam a casa de destino.
A troca confere se os itens recebidos cabem de verdade (simulação), e equipar desfaz se o item que sai não couber.
Saves antigos são reempacotados ao carregar; o que não couber na mochila vai para o baú.

## HUD v4: Vigor, Escudo e atalhos Q W E R
- **Vigor** (AG do MU, barra vertical amarela ao lado do Cristal de Vida): máximo pela fórmula do MU de cada classe
  (ex.: Guardião ENE + 0,3·VIT + 0,2·AGI + 0,15·FOR). Cada skill gasta o AG próprio (o do MU; as skills só do Kezor gastam 6); o ataque básico não gasta. A cada 3 s volta
  2 + 5% do máximo (Guardião) ou 3% (demais), +3 na zona segura. Sem vigor a skill é recusada ("vigor insuficiente").
- **Escudo** (SD do MU, barra vertical azul ao lado do Cristal de Mana): 1,2·(FOR+AGI+VIT+ENE) + defesa + Nv²/30. Só segura
  golpes de **jogadores**: 90% vai no escudo e 10% na vida (o número mostrado é o dano inteiro). Monstros batem direto na vida.
  Começa vazio, recarrega 10% por segundo **só na zona segura**, depois de 6 s sem apanhar, e zera ao cair.
- **Vida e mana**: a vida não volta sozinha (poções); a mana volta 3,7% do máximo a cada 3 s.
- **Atalhos Q W E R**: arraste uma poção da mochila para o atalho; o número é o total na mochila. O servidor valida (só
  consumíveis, sem repetir o item em dois atalhos) e guarda os atalhos com o personagem (`QUICK n id`, `USEQ n`). Padrão:
  Poção Rubra, Poção Cerúlea, Poção Rubra Maior e vazio. A montaria passou para a tecla X.
- Base da tela: Cristal de Vida, Vigor, Q W E R, skills 1–5, **magia ativa** (a skill escolhida, usada com o botão direito),
  8 botões quadrados de menu, Escudo e Cristal de Mana; experiência em 20 segmentos de 5% com dica detalhada.

## Árvore da Ascensão (nível 400)
- **Liberação**: no nível 400 **depois do último renascimento** (50). Antes disso, no 400 a experiência para, como no MU
  ("nível máximo: renasça para continuar"). Liberada, no 400 toda a experiência de abates vira Ascensão. Quem já tinha Ascensão
  pela regra antiga mantém níveis, pontos e nós, mas só volta a ganhar com 50 renascimentos.
- **Curva própria**: próximo nível = 50 M + 5 M × nível atual. Máximo 200. **1 ponto por nível.**
- **Três ramos por classe**, cada um com 15 nós em 5 linhas × 3 colunas (ranks 5; última linha rank 3):
  - **Bastião** (comum): vida %, defesa, taxa de defesa, redução de dano, vigor, escudo;
  - **Fúria** (comum): dano %, taxa de ataque, crítico, vida por abate, velocidade;
  - **ramo da classe**, exclusivo: Juramento Rúnico, Profundezas do Véu, Lei da Mata, Trama da Lâmina, Legião, Coro dos
    Ecos e Forja Viva. As classes mágicas recebem poder mágico e mana; a Lâmina Arcana mistura dano e magia.
- **Regras**: cada nó pede o de cima (mesma coluna) e cada linha pede 5 pontos gastos no ramo por linha (0, 5, 10, 15, 20).
  45 nós e 207 ranks por classe, então dá para gastar os 200 pontos.
- **Protocolo**: `ASC INFO`, `ASC LEARN <nó>`, `ASC RESET` (redistribui por 500 mil de ouro por ponto gasto, mínimo 1 milhão).
  O servidor manda `@ASC liberado;nível;exp;próximo;pontos;nó:rank,...` quando algo muda. Tudo é salvo no personagem.
- **Janela**: tecla A (ou o botão com a runa no menu), em tela cheia, com os três ramos lado a lado.

## Maestria de skills (skills de mestre)
- Cada nível de Ascensão dá também **1 ponto de Maestria** (bolso separado da Árvore). Cada skill da classe que o herói conhece
  sobe de rank 1 a 20; o rank custa 1, 2, 3 ou 4 pontos (sobe a cada 5), então uma skill no 20 custa 50.
- Por rank: **+2% de dano** (e na chaga), **−1% de mana**, **+3% de efeito e duração** em buffs, estandartes, ecos e lentidão.
- `MST INFO`, `MST LEARN <skill>`, `MST RESET` (mesmo preço da Árvore). Aba "Maestria" na janela da Ascensão. Detalhes em
  `design/gdd/master-skills.md`.

## Login com lista de servidores
- Fluxo: **servidor → conta → seleção em fileira**. O fundo é a vila à noite, com a câmera passeando baixo e devagar.
- **Seleção de herói**: pátio noturno com os 5 discos. O herói escolhido dá um passo à frente, faz uma pose de golpe e fica
  grande no centro (câmera em close); os vizinhos aparecem menores nas laterais. Troca com as setas na tela, ←/→ (ou A/D) ou
  clicando na faixa dos 5 lugares embaixo; a câmera desliza pela fila e os heróis andam até o lugar. Ficha à esquerda (nível,
  renascimentos, guilda e cargo, história da classe). Arrastar gira o herói; duplo clique ou Enter entra.
- **Criação de herói**: no mesmo pátio, o herói de amostra da classe grande no centro; as 7 classes numa coluna à esquerda
  (↑/↓ também trocam), ficha com papel, história e atributos iniciais à direita (opção de ver com o conjunto +9), nome e
  Criar embaixo. O herói criado já volta escolhido na seleção.
- Lista: **Servidor deste PC** (abre um servidor de verdade aqui ou entra no que já estiver aberto na porta), **Entrar por IP** e os servidores do
  `servers.json`. O jogo procura primeiro em `persistentDataPath/kezor/servers.json` e depois no `StreamingAssets/servers.json`
  que vem com o jogo. Cada servidor tem nome, endereço, região e canais (um canal = uma porta). Entradas inválidas são ignoradas.
- **STATUS** (funciona sem login): `OK status nome;canal;online;máximo;versão`. O cliente faz um ping TCP em cada canal a cada
  15 s (ou no botão Atualizar) e mostra população, latência e um ponto verde, amarelo ou vermelho. Canal lotado não deixa
  continuar, e o servidor também recusa o PLAY quando está cheio.
- Lembra o último servidor, o canal e a conta (`PlayerPrefs`); **a senha nunca é salva**.
- O Menu tem Opções, Créditos (licenças OFL de Cinzel e Inter) e Sair do jogo.
- Servidor dedicado: `dotnet run -- 55901 --name "Brasalume" --channel 1 --max 300` (Build/Headless), ou os campos
  serverName/channel/maxPlayers do `ServerBootstrap`.


## Direção de arte mid poly estilizada
- Formas arredondadas e normais suaves; aresta dura só acima de 70°. Cor base na cor do vértice (com AO assada);
  a textura de detalhe procedural só quebra a uniformidade (pele, cabelo, metal, couro, tecido, madeira, pedra, reboco,
  telha, folhagem; terreno: grama, terra, calçamento, cascalho). Emissivo continua pelo alfa < 0,5 da cor do vértice.
- Ambiente vivo: grama e flores balançam com o vento, névoa rasteira nas baixadas, vagalumes à noite, brasas nos fogos.
- Orçamento: herói equipado ~20-25k tris no LOD0 (LOD1/2 automáticos); grama desenhada só num raio de ~60 m.
