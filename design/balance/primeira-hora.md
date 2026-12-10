# Primeira hora de um jogador novo (simulada)

> **Decisão de 2026-12-10: classe única.** O jogo recomeça só com o **Guardião Rúnico**. Arcanista do Véu, Patrulheiro
> Selvagem, Lâmina Arcana, Comandante do Estandarte, Invocadora de Ecos e Punho de Brasa saíram do código com as skills,
> conjuntos, armas, asas de classe, profissões e ramos da Ascensão. O que este documento diz dessas classes fica como
> histórico e não vale para o jogo atual (`docs/DESIGN.md`, seção "Classe: só o Guardião Rúnico").

> Medição do Claude (bloco autônomo de 2026-12-02, bloco 2), para o guia da primeira hora (`design/gdd/first-hour-guide.md`).
> Ferramenta: `dotnet run -c Release --project Build/Sim -- novato --minutes 60 --exp 10` (ou `--exp 1`).

## Como o simulador joga

Herói novo de cada classe, com o kit inicial. Caça no Vale o monstro mais forte que não passa do nível dele + 1, distribui os pontos
a cada nível pela tela (`ADD`, e depois a divisão do GM KIT), usa a skill de dano, pega o que cai perto e veste o que for melhor,
bebe poção (Q) abaixo de 40% da vida e, sem poção, volta à vila, compra até 30 Poções Rubras e espera a vida voltar.

**Limites.** Ele se teleporta para perto do monstro (o tempo de caminhada não entra: é o tempo mínimo). Só caça no Vale.

Desde a segunda medição ele **puxa um monstro por vez**: entre os do nível mais alto que caça, escolhe o que tem menos vizinhos
dentro do alcance de aggro e chega pelo lado de fora do grupo. A primeira medição parava no meio do grupo de 5 ou 6 monstros (ainda
disponível com `--pack`), e por isso o número de poções saía inflado.

## Resultado (60 minutos)

| Classe | Taxa 1× (90 min) | Taxa 10× (60 min) |
|---|---|---|
| Guardião | nível 10 | nível 17 a 20 |
| Arcanista | nível 10 | nível 13 |
| Patrulheiro | nível 11 | nível 16 a 20 |
| Lâmina | nível 14 | nível 20 em 7 min |
| Comandante | nível 10 | nível 20 em 39 a 53 min |
| Invocadora | nível 10 | nível 13 a 18 |
| Punho de Brasa | nível 13 | nível 20 em 9 a 13 min |

(Duas rodadas a 10× com pequenas mudanças de posição deram as faixas mostradas.)

### Segunda medição: puxando um por vez

| Classe | Taxa 1× (60 min) | Taxa 10× (60 min) | Poções/h a 10× |
|---|---|---|---|
| Guardião | nível 9, 5,2 abates/min | nível 19 | 411 |
| Arcanista | nível 9, 5,3/min | nível 19 | 358 |
| Patrulheiro | nível 9, 5,4/min | nível 20 em 35 min | 124 |
| Lâmina | nível 12, 8,1/min | nível 20 em 5 min | 17 |
| Comandante | nível 10, 9,9/min (26 min esperando a vida) | nível 20 em 27 min | 234 |
| Invocadora | nível 9, 5,3/min | nível 19 | 328 |
| Punho de Brasa | nível 10, 6,0/min | nível 20 em 9 min | 45 |

Puxando um por vez, **Arcanista e Invocadora chegam ao nível 19 na primeira hora a 10×** (antes, 13). O buraco entre a Tecelã (14) e
a Ossada (22) continua o trecho mais lento, mas não trava o guia. A 1× as classes ficam juntas (5 a 10 abates por minuto, nível 9 a 12
em uma hora). **Decisão (Claude, 2026-12-02):** não mexer no balanço do começo agora. A diferença da Lâmina e do Punho a 10× vem de
subirem de faixa mais cedo e pegarem o monstro mais forte antes; o ritmo das outras cabe na primeira hora. O número que decide é o do
playtest real (ver Próximo passo).

### Herói de nível 1 fora do portão

20 tentativas por classe (10 no monstro sozinho), herói recém-criado com o kit inicial e sem poção, atacando de longe (magos) ou de
perto. "Grupo" é o que acontece de verdade fora do portão: os Lobos são agressivos (aggro de 6 m num grupo de raio 9 m) e vêm
juntos. "Sozinho" tira os outros do grupo de perto, só para comparar.

| Classe | Lodo Musgoso (2) | Grupo de Lobos (8) | Um Lobo sozinho |
|---|---|---|---|
| Guardião | 20 de 20, 3,7 s por abate | 0 de 20 | 10 de 10 |
| Arcanista | 20 de 20, 7,6 s | 0 de 20 | 0 de 10 |
| Patrulheiro | 20 de 20, 3,7 s | 0 de 20 | 9 de 10 |
| Lâmina | 20 de 20, 3,2 s | 0 de 20 | 10 de 10 |
| Comandante | 20 de 20, 3,7 s | 0 de 20 | 10 de 10 |
| Invocadora | 20 de 20, 4,0 s | 0 de 20 | 6 de 10 |
| Punho de Brasa | 20 de 20, 3,8 s | 1 de 20 | 10 de 10 |

O herói desperta na Fonte, ao sul da praça, e o portão mais perto é o sul (45 m). **Fora dele ficavam os Lobos**, agressivos, a uns
40 m do portão. **Decisão (Claude, 2026-12-02):** os grupos do portão norte e do sul trocaram de lugar. Agora o primeiro monstro fora do
portão mais perto é o Lodo, que não ataca primeiro; os Lobos ficam ao norte e no nordeste. O guia (passos 1, 2, 7 e 9) e as falas das
sentinelas apontam os lugares certos. Teste: `ValeFirstContactTests`.

### Terceira medição: pergaminhos de skill

Desde esta medição o simulador também faz o que um jogador de MU faz na vila: vende o equipamento que não usa quando a mochila
enche, compra os pergaminhos de skill da classe que a Mercadora vende (quando cumpre os requisitos e o pergaminho custa até metade
do ouro) e mantém os ecos da Invocadora. Antes ele lutava a primeira hora inteira só com a skill inicial (`--no-books` repete isso).

| Classe | 10×, sem pergaminhos | 10×, com pergaminhos | Poções/h |
|---|---|---|---|
| Arcanista | nível 18 em 60 min | **nível 20 em 29 min** (Centelha Rubra e Onda do Véu) | 343 → 104 |
| Invocadora | nível 20 em 59 min (o Eco pedia energia 90) | **nível 20 em 23 min** (Eco Sombrio com energia 45) | 318 → 92 |
| Guardião | nível 20 em 49 min | igual | 304 |
| Patrulheiro | nível 20 em 43 min | igual | 235 |
| Comandante | nível 20 em 51 min | igual | 447 |
| Lâmina | nível 20 em 5 min | igual | 19 |
| Punho de Brasa | nível 20 em 11 min | igual | 68 |

**Decisões (Claude, 2026-12-02):**

1. **O passo 8 do guia aponta os pergaminhos**: "Volte à vila e compre com a Mercadora Tália, no largo do mercado: ela vende poções
   e os pergaminhos de skill da sua classe." Para a Arcanista, o pergaminho da Centelha Rubra (300 ouro, energia 40) corta pela
   metade o tempo até o nível 20; sem o guia, um jogador novo pode não saber que a loja vende skills.
2. **O Eco Sombrio pede energia 45 (era 90).** O pergaminho cai do nível 3 e custa 150 na loja, mas com energia 90 a Invocadora só
   o lia por volta do nível 19, e lutava a primeira hora com o Sussurro do Eco (dano 8). Com 45, quem põe metade dos pontos em
   energia lê no nível 10. O eco continua escalando com a energia e o nível (`combat-and-skills.md`), então o eco do nível 10 é
   fraco perto do eco do 100. Testes: `FirstBooksTests`.

3. **O passo 6 do guia (equipar) diz que as Luvas de Couro estão na loja.** O drop é um sorteio entre os itens de todas as classes,
   e a 10× o Comandante e o Punho de Brasa passaram a primeira hora sem nenhum item da própria classe: ficavam parados no passo 6 e
   sem os prêmios do 7 ao 10. Com o texto novo, quem não acha item compra as Luvas (250 ouro; o herói começa sem luvas). Na rodada
   seguinte as 7 classes chegaram ao 20 dentro da hora, e todas menos a Lâmina (que chega ao 20 em 5 min, antes de comprar algo no
   passo 8) fecharam o guia.

A 1× nada muda na primeira hora (nível 8 a 10 em 60 min; a energia ainda não chega aos requisitos).

### Quarta medição: simulador corrigido (2026-12-02, noite)

Três falhas do simulador deixavam as medições acima longe do jogo, e foram corrigidas: **(1)** as mortes no Vale não eram contadas
(o herói desperta no mesmo mapa); **(2)** o herói não bebia Poção Cerúlea, então lutava sem skill quando a mana acabava; **(3)** na
vila ele "esperava a vida voltar", mas no Kezor a vida não volta sozinha (MU, `docs/MECANICAS_MU.md`), e o `ATTACK` ainda ativo o
levava de volta à luta. Agora ele bebe as poções que comprou e compra a poção maior quando o ouro deixa. As decisões acima (portão
sul, pergaminhos, Eco com energia 45, Luvas no passo 6) continuam valendo com o simulador corrigido (Invocadora com energia 90:
nível 20 em 32 min; com 45: 12 min. Arcanista sem pergaminhos: nível 19 em 60 min, com 9 mortes; com eles: 18 min).

| Classe | 10×: nível 20 em | 1×: nível em 60 min | Mortes até o 20 |
|---|---|---|---|
| Guardião | 22 min | 10 | 0 |
| Arcanista | 18 min | 11 | 0 |
| Patrulheiro | 24 min | 11 | 0 |
| Lâmina | 5 min | 18 | 0 |
| Comandante | 6 min | 13 | 0 |
| Invocadora | 12 min | 10 | 0 |
| Punho de Brasa | 8 min | 15 | 0 |

**O guia cabe na primeira hora para as 7 classes a 10×.** A 1× a primeira hora fica entre o nível 10 e o 18; a Lâmina é a mais
rápida em qualquer taxa (base 26/26/26/26 e 7 pontos por nível, como o Gladiador do MU).

### Segunda fase: do 20 ao 45 a 10× (Pântano de Turfa)

`--until 45 --minutes 180`. Do 20 em diante o simulador usa o portal para o Pântano de Turfa quando lá há monstro mais forte que
ele caça (até o nível dele + 1).

| Classe | 30 em | Em 180 min | Abates/min | Mortes | Arma no fim |
|---|---|---|---|---|---|
| Guardião | 51 min | 34, sem ouro | 0,9 | 130 | Machado de Guerra (loja) |
| Arcanista | 60 min | 34, sem ouro | 1,0 | 145 | Varinha de Âmbar (loja) |
| Patrulheiro | 42 min | 34, sem ouro | 0,9 | 196 | Arco de Caça |
| Lâmina | 24 min | 43 | 1,2 | 0 | Sabre do Crepúsculo Arcano (loja) |
| Comandante | 41 min | 34, sem ouro | 0,9 | 252 | Lança do Recruta (sem força para a de 15) |
| Invocadora | 27 min | **45 em 65 min** | 3,6 | 0 | Sino de Prata Velada (loja) |
| Punho de Brasa | 16 min | **45 em 42 min** | 5,5 | 0 | Manoplas de Ferro Fundido (loja) |

**Leitura:**
1. Do 20 ao 45 **5 das 7 classes caem para 1 abate por minuto**, gastam todo o ouro em poção e passam a morrer. Invocadora (ecos)
   e Punho de Brasa passam bem.
2. **A arma da classe quase nunca cai**: o drop sorteia entre 90 a 140 itens de todas as classes, e cada classe tem 2 ou 3 armas
   abaixo do nível 45, então cerca de 0,3% dos abates dão uma arma da própria classe. Antes da mudança abaixo, Guardião, Arcanista,
   Patrulheiro, Lâmina e Comandante chegavam ao 34–43 **com a arma do nível 1**.
3. A arma de nível 15 acelera o abate em cerca de 25% a 30% no nível 30 (Guardião contra a Bruxa do Junco: 14 s com a Lâmina de
   Ferro, 10 s com o Machado; Patrulheiro 34 s → 26 s; Comandante 14 s → 11 s). Ajuda, mas não resolve o item 1.
4. O resto vem do ritmo de 10×: o herói sobe de nível mais rápido do que o equipamento cai. O simulador caça até o nível dele + 1
   (Carniçal 36 no nível 35 custa ao Guardião 3 vidas por abate); um jogador escolheria monstros mais fáceis, e com 1× ele junta
   mais drops por nível. Por isso **não mexi na vida nem no dano do Pântano de Turfa**: o número que decide é o playtest.

**Decisão (Claude, 2026-12-02):** a Mercadora Tália vende a **arma de nível de drop 15 de cada classe por 6 000 ouro**
(`ItemDatabase.WeaponShopPriceDl15`; Machado de Guerra, Varinha de Âmbar, Arco Composto, Sabre do Crepúsculo Arcano, Lança de
Vanguarda, Sino de Prata Velada, Manoplas de Ferro Fundido). No MU as lojas das primeiras cidades também vendem armas de meio
caminho. As de nível 30 em diante continuam só no drop. Testes: `ShopWeaponTests`.

**Pergunta para o Alex (playtest do 20 ao 45):** quanto tempo e quantas poções um jogador de verdade gasta do 20 ao 30 com cada
classe? Se for perto do simulador, as alternativas são: subir a chance de o drop ser da classe de quem matou (hoje é uniforme),
vender também a arma de 30 ou cortar a vida do Pântano de Turfa.

## Leitura (primeira medição, no meio do grupo)

1. **A 10×, a taxa recomendada para o lançamento** (`horas-por-faixa.md`), o guia cabe na primeira hora para as classes de corpo a
   corpo: nível 20 entre 7 e 57 minutos. A 1× o guia leva várias sessões (a conta de `horas-por-faixa.md` dá 1,6 h do 1 ao 20 com
   4 abates por minuto; o simulador, sem caminhar, fica no nível 10 a 14 em 90 minutos).
2. **Arcanista e Invocadora são as mais lentas no começo** (nível 13 em 60 minutos a 10×). Do 13 ao 21 só há a Aranha Tecelã (14) no
   Vale; a Ossada Errante (22) vem depois. É o trecho em que elas mais bebem poção.
3. **O passo 6 do guia (equipar um item)** só fecha quando o jogador veste algo. Quem nunca veste nada fica parado no passo 6 e não
   recebe os prêmios dos passos de nível. Fica assim: vestir o que cai é uma das coisas que o guia ensina.
4. **Ouro**: nenhuma classe ficou sem ouro para poções (sobram de 9 mil a 90 mil depois de comprar centenas).

## Próximo passo

Medir no playtest de verdade (herói novo, sem GM) quanto tempo leva do 1 ao 20 e quantas poções foram usadas, para trocar a
estimativa do simulador por um número real.
