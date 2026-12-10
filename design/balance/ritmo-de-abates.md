# Ritmo de abates por faixa (medido no servidor)

> **Decisão de 2026-12-10: classe única.** O jogo recomeça só com o **Guardião Rúnico**. Arcanista do Véu, Patrulheiro
> Selvagem, Lâmina Arcana, Comandante do Estandarte, Invocadora de Ecos e Punho de Brasa saíram do código com as skills,
> conjuntos, armas, asas de classe, profissões e ramos da Ascensão. O que este documento diz dessas classes fica como
> histórico e não vale para o jogo atual (`docs/DESIGN.md`, seção "Classe: só o Guardião Rúnico").

> **Pergunta**: `horas-por-faixa.md` e `primeira-runa.md` supõem **4 abates por minuto** sozinho ("15 s por monstro do próprio nível
> com equipamento da faixa, sem medição ainda"). Quanto é de verdade? **Autor**: Claude (bloco autônomo de 2026-12-02).
> **Ferramenta**: `Build/Ritmo` (`cd Build/Ritmo && dotnet run -c Release -- GUA 10 skill`).

## Como foi medido

Um herói sozinho num `GameServer` de verdade, sem rede, 10 minutos simulados por nível (ticks de 0,1 s), com as regras do código:

| Item | Valor |
|---|---|
| Pontos | física 55% FOR e 25% AGI; arqueiro 55% AGI e 25% FOR; Lâmina 40% FOR e 35% ENE (híbrida); mágica até 30 de FOR (para o cajado), 55% ENE e 20% AGI; o resto em VIT |
| Equipamento | em cada slot, o melhor que a classe e os atributos aceitam entre os que caem até o nível + 10 (`DropLevel`); refino +0 ou +7 (asas e joias sem refino). Sem montaria nem mascote |
| Combate | todas as skills (`GM SKILLS`); em cada monstro, `ATTACK` e a skill de alvo mais forte da classe |
| Monstro | o comum (sem chefe, sem mapa de evento) de nível mais alto até o nível + 5, a regra de `horas-por-faixa.md`; abate contado em toda morte desse monstro no mapa (a skill de área conta) |
| Poções | mana sem limite; quando a vida cai a 1/3, cura metade, sem gastar tempo. Morte: 10 s perdidos e volta ao mesmo lugar |

Os números são, portanto, um **teto** para quem fica parado batendo: o jogador de verdade gasta tempo com poção e anda, mas também
recua e puxa um monstro por vez (o simulador não recua).

## Resultado: abates por minuto (+0 / +7) e mortes em 10 min (†)

| Nível | Mapa (monstro) | Guardião | Punho de Brasa | Lâmina | Arcanista | Patrulheiro |
|---|---|---|---|---|---|---|
| 15 | Vale (14) | 14,9 / 18,0 | 20,2 / 23,4 | 17,1 / 21,8 | 4,0 / 4,4 | 5,4 / 6,8 |
| 35 | Pântano de Turfa (36) | 7,3 / 7,1 | 9,4 / 10,9 | 3,9 / 3,8 | 0,9 (4†) / 1,2 (1†) | 2,1 / 3,0 |
| 60 | Cripta (58) | 3,4 / 4,3 | 8,0 / 9,1 | 2,3 / 2,9 | 1,2 (18†) / 2,4 (6†) | 1,2 / 1,8 |
| 100 | Escarpa (98) | 1,8 / 2,4 | 5,9 (2†) / 6,9 | 0,8 (6†) / 1,6 (1†) | 0,7 (37†) / 6,6 (8†) | 0,2 (15†) / 0,8 (1†) |
| 140 | Catacumbas (144) | 0,8 / 1,0 | 3,2 (7†) / 3,6 (5†) | 0,7 / 0,9 | 1,4 (8†) / 2,2 (3†) | 0,3 (1†) / 0,5 |
| 180 | Pico (184) | 0,4 (3†) / 1,0 (1†) | 0,7 (13†) / 1,2 (5†) | 0,5 (5†) / 0,6 (5†) | 0,0 (42†) / 1,6 (20†) | 0,0 (24†) / 0,1 (13†) |
| 225 | Dunas (230) | 0,9 (1†) / 1,2 (1†) | 1,0 (2†) / 0,8 (10†) | 0,4 (8†) / 0,6 (5†) | 0,8 (23†) / 1,0 (18†) | 0,1 (11†) / 0,4 (3†) |
| 275 | Pântano Lúgubre (280) | 0,1 (28†) / 0,2 (18†) | 0,0 (48†) / 0,0 (39†) | 0,0 (33†) / 0,0 (42†) | 0,0 (52†) / 0,2 (42†) | 0,0 (35†) / 0,0 (36†) |
| 350 | Cidadela (350) | 0,5 / 0,6 (2†) | 0,4 (17†) / 0,6 (14†) | 0,3 (9†) / 0,5 (3†) | 0,0 (32†) / 0,0 (27†) | 0,0 (33†) / 0,0 (29†) |

Caçando 20 níveis abaixo (`OFFSET=-20`, +7) melhora no meio, mas não no fim: Guardião 6,4 no 100, 3,0 no 140, 2,2 no 225 e 0,4 no 350;
Punho de Brasa 16,2 no 100 e 10,8 no 140, mas 15 mortes no 225; Arcanista 14,0 no 100 e 0,0 com 21 mortes no 350.

## Por que: o dano do herói mal passa a defesa do monstro

`DUMP=1` mostra o herói (Guardião +7) ao lado do monstro que ele caça:

| Nível | Herói: vida, dano, defesa | Monstro: vida, dano, defesa | Dano por golpe (dano médio − defesa) | Golpes para matar |
|---|---|---|---|---|
| 15 | 245, 47–60, 98 | Aranha Tecelã 14: 330, 20–28, 10 | ≈ 43 | ≈ 8 |
| 60 | 410, 104–138, 162 | Aranha de Obsidiana 58: 2 900, 100–124, 52 | ≈ 69 | ≈ 42 |
| 100 | 760, 135–182, 197 | Ossada Congelada 98: 6 000, 200–245, 92 | ≈ 66 | ≈ 90 |
| 140 | 1 180, 186–254, 213 | Carniceiro de Ossos 144: 13 800, 330–400, 145 | ≈ 75 | ≈ 180 |
| 275 | 2 155, 286–398, 247 | Lamentadora 280: 28 100, 745–895, 260 | ≈ 82 | ≈ 340 |
| 350 | 2 530, 374–522, 271 | Colosso Rachado 350: 42 000, 957–1 150, 326 | ≈ 122 | ≈ 340 |

(Antes de skill, crítico e bônus das asas, que multiplicam o golpe por 1,2 a 2; a ordem de grandeza não muda.)

A vida do monstro cresce ~140 por nível e a defesa ~0,9 por nível; o dano do herói cresce ~1 por nível. Do lado da defesa, a
Lamentadora tira ~400 por golpe (depois da redução de 26%) de um herói com 2 155 de vida: três golpes juntos derrubam.

## Leitura

1. **Até o nível 60 a suposição de 4 por minuto vale** (ou sobra) para as classes de corpo a corpo. Arcanista e Patrulheiro ficam
   abaixo porque o simulador não recua; isso é limitação da medição, não do jogo. Um recuo simples (afastar 7 m quando o monstro
   chega a 3 m) foi testado e ficou pior: o monstro alcança e o herói passa o tempo andando. Medir essas classes no playtest.
2. **Do 100 em diante o ritmo cai para 1 a 2 por minuto** com equipamento +7 da faixa, e **do 180 em diante o herói morre** com
   frequência no monstro do próprio nível. Com isso, as horas de `horas-por-faixa.md` do 100 ao 400 ficam de 2 a 4 vezes maiores.
3. **Entre as classes de corpo a corpo, o Punho de Brasa faz de 2 a 3 vezes o Guardião** do 35 ao 140 (7 pontos por nível e o ataque
   mais rápido). A Lâmina, com metade dos pontos em ENE, fica abaixo do Guardião do 60 em diante. As duas diferenças são candidatas a
   olhar no playtest de classes; a distribuição de pontos do simulador é uma só por classe, e jogador bom distribui melhor.
4. A causa é a escala do monstro (vida e defesa), não a curva de experiência. A Escarpa (98) já existia antes do roteiro, então o
   desvio começa no fim do jogo original e os mapas 6 a 10 o seguem.

## Horas por faixa com o ritmo medido

A mesma conta de `horas-por-faixa.md` (abates por faixa, taxa 1×), trocando os 4 por minuto pelo ritmo do Guardião +7 da tabela acima:

| Faixa | Abates/min (Guardião +7) | Horas com 4/min | Horas com o ritmo medido |
|---|---|---|---|
| 1–20 | 18,0 | 1,6 | 0,4 |
| 20–45 | 7,1 | 4,3 | 2,4 |
| 45–80 | 4,3 | 8,0 | 7,4 |
| 80–120 | 2,4 | 8,5 | 14 |
| 120–160 | 1,0 | 7,8 | 31 |
| 160–200 | 1,0 | 7,6 | 30 |
| 200–250 | 1,2 | 9,4 | 31 |
| 250–300 | 0,2 | 16,7 | 335 |
| 300–400 | 0,6 | 161 | 1 074 |
| **Ciclo** | | **225** | **≈ 1 530** |

Até o 80 a conta original vale; do 120 em diante as faixas ficam 4 vezes mais longas, e o 250–300 (Pântano Lúgubre, onde o herói
morre sem parar) vira o gargalo do jogo, à frente até do 300–400.

## Decisão (2026-12-02)

Alex pediu para seguir a recomendação abaixo, e ela foi aplicada em `Assets/Scripts/Core/World/Monster.cs`, só nos monstros comuns
de mapa (chefes, Fenda e Vigília têm balanço próprio e não mudaram):

- **defesa ×0,7** do nível 98 em diante;
- **vida ×0,6** no 98, **×0,35** no 144, **×0,3** do 184 ao 230, **×0,25** no 280 e **×0,2** do 350 em diante, com interpolação linear
  por nível entre esses pontos (arredondada a 100);
- **transição do 66 ao 98** (vida de ×1 a ×0,6, defesa de ×1 a ×0,7). A recomendação falava "do 98 em diante", mas sem a transição
  o Vigia de Gelo Rubro (90) e o Lince (82) ficariam com mais vida e defesa que a Ossada (98) e a curva da Escarpa inverteria;
- o Carniceiro de Ossos ficou com defesa 100 (a conta dava 102, acima de 0,7 por nível).

O teste `MonsterCurveTests` trava as três regras: defesa de comum do 98+ até 0,7 por nível, nenhum comum com mais de 3 vezes a vida da
Aranha de Obsidiana (58) e nenhum comum do 98+ com menos vida que ela.

### Medido de novo depois do corte (+7, 10 min, `REFINE=7 dotnet run -c Release -- <classe> 10 skill`)

| Nível | Guardião | Punho de Brasa | Lâmina | Arcanista | Patrulheiro |
|---|---|---|---|---|---|
| 60 (sem mudança) | 4,3 | 9,1 | 2,9 | 2,4 (6†) | 1,8 |
| 100 | 5,2 | 12,4 | 3,3 | 9,9 (2†) | 1,9 (1†) |
| 140 | 4,4 | 13,6 | 3,0 (3†) | 4,4 (10†) | 1,5 (8†) |
| 180 | 4,3 (1†) | 4,5 (12†) | 2,3 (13†) | 5,6 (16†) | 1,2 (16†) |
| 225 | 4,4 (2†) | 4,4 (8†) | 2,8 (6†) | 5,7 (6†) | 2,4 (9†) |
| 275 | 3,3 (12†) | 0,4 (44†) | 0,1 (42†) | 2,4 (37†) | 0,6 (29†) |
| 350 | 5,1 (4†) | 6,0 (8†) | 3,6 (6†) | 1,3 (28†) | 0,9 (24†) |

A meta de **3 ou mais por minuto no Guardião +7 até o 350 foi atingida** (de 1,0 a 2,4 antes, agora de 3,3 a 5,2). A outra meta,
menos de 1 morte em 10 minutos, **não**: do 180 em diante o herói ainda morre, e o **Pântano Lúgubre (275) continua o ponto mais
duro**, com 29 a 44 mortes nas classes frágeis. O próximo botão, como dizia a recomendação, é o dano dos monstros (sobretudo os do
Pântano Lúgubre) ou o equipamento que cai até o 285; fica para depois do playtest com `/ritmo`.

## Teto de dano (2026-12-02, bloco 2)

Decisão do Claude, com a autorização de Alex para seguir as recomendações. Aplicada em `Assets/Scripts/Core/World/Monster.cs`, só
nos comuns de mapa do nível 150 em diante (chefes, Fenda e Vigília não mudaram).

**Por que.** Do nível 140 ao 350 a vida do herói só dobra (Lâmina +7: 1 107 → 2 351; Arcanista: 904 → 1 938), porque a armadura
para no nível 65 (não existe conjunto acima dele: é trabalho da fase de arte, `items-high-tier.md` Q1) e a vida por nível cresce
menos que o nível. Já o dano médio por segundo dos comuns passava de cerca de 1,5 por nível nas Catacumbas para 1,8 do Pico em
diante, e 2,2 a 2,5 nos monstros rápidos (Harpia, Escorpião, Sanguessuga, Cão de Brasa). Um bando de cinco Lamentadoras tirava a
vida inteira de uma Lâmina em menos de 2 segundos.

**Regra.** Dano médio por segundo `(mínimo + máximo) / 2 / intervalo ≤ 1,5 × nível`. Quem passava foi reduzido na mesma proporção
no mínimo e no máximo (arredondado a 5): de ×0,92 (Sacerdote Ossário) a ×0,6 (Cão de Brasa Negra); os lentos de golpe de 2 s já
estavam abaixo e não mudaram (o Colosso perdeu 7 pontos de arredondamento). Teste:
`MonsterCurveTests.FieldCommonsFrom150_DealAtMostOneAndAHalfDamagePerSecondPerLevel`.

### Medido depois do teto (+7, 10 min; abates por minuto e mortes †)

| Nível | Guardião | Comandante | Punho de Brasa | Lâmina | Arcanista | Invocador | Patrulheiro |
|---|---|---|---|---|---|---|---|
| 140 (sem mudança) | 4,4 | 5,2 (1†) | 13,6 | 3,0 (3†) | 4,4 (10†) | 0,9 (12†) | 1,5 (8†) |
| 180 | 4,6 | 6,4 (1†) | 5,3 (8†) | 3,0 (6†) | 5,4 (17†) | 1,3 (13†) | 1,0 (13†) |
| 225 | 5,2 | 6,3 (2†) | 5,0 (2†) | 2,6 (7†) | 5,3 (8†) | 1,8 (8†) | 2,1 (6†) |
| 275 | 5,8 | 5,2 (8†) | 5,7 (9†) | 0,6 (37†) | 5,4 (22†) | 2,0 (12†) | 1,0 (20†) |
| 350 | 5,0 (6†) | 7,5 (5†) | 6,1 (8†) | 2,9 (12†) | 1,9 (26†) | 0,3 (23†) | 0,9 (28†) |

No Pântano Lúgubre (275) as mortes caíram de 12 para 0 no Guardião, de 44 para 9 no Punho, de 35 para 8 no Comandante e de 32 para
12 no Invocador. O que continua, e por quê:

- **Classes frágeis à distância (Arcanista, Invocador, Patrulheiro) morrem já no 140**, faixa que não mudou. O simulador para dentro
  do bando e não recua; um jogador de verdade puxa um ou dois por vez. Não é um problema de número de monstro.
- **A Lâmina no Pântano (0,6 por minuto)**: o golpe dela tira só uns 190 da Lamentadora (dano 329–464 menos defesa 182) e a arma
  melhor que ela usa no 275 é do nível 210; entre o 210 e o 310 não há arma nova para nenhuma classe (`items-high-tier.md`, faixas 4 a
  6). É o próximo ponto: uma faixa de armas no Pântano (por volta do 260).
- **A armadura do 120+** continua o buraco maior; quando os conjuntos novos chegarem (fase de arte), este teto pode subir.

### Faixa de armas do Pântano e pontos do GM KIT (2026-12-02, bloco 2)

- **Faixa nova de armas no nível 260** (`items-high-tier.md`, tier 6): uma por classe e um escudo do Guardião, soltas pelo Afogador
  Ancestral e pelos comuns do Pântano. A Cidadela virou tier 7.
- **GM KIT e o simulador pagam primeiro os requisitos da arma da faixa** (`GameServer.SpendKitPoints`). Antes o Arcanista e a
  Lâmina do 275 e do 350 ficavam com armas do nível 78 a 210 porque a divisão de pontos não chegava à força pedida; a Lâmina agora
  põe 15% em agilidade (a taxa de defesa dela era 8, e todo golpe a acertava).

Medido de novo (+7, 10 min; abates por minuto e mortes †):

| Nível | Guardião | Comandante | Punho de Brasa | Lâmina | Arcanista | Invocador | Patrulheiro |
|---|---|---|---|---|---|---|---|
| 140 | 5,1 | 5,8 (1†) | 13,5 (2†) | 3,2 (1†) | 6,5 (10†) | 1,1 (15†) | 2,5 (2†) |
| 180 | 4,7 | 5,3 (5†) | 4,0 (15†) | 2,2 (16†) | 5,2 (20†) | 1,1 (14†) | 1,7 (13†) |
| 225 | 5,4 | 6,6 (5†) | 7,5 (1†) | 2,8 (8†) | 7,5 (6†) | 1,6 (8†) | 2,1 (6†) |
| 275 | 6,3 (2†) | 3,6 (27†) | 3,8 (22†) | 1,0 (30†) | 4,8 (31†) | 1,9 (20†) | 1,3 (26†) |
| 350 | 3,5 (12†) | 8,0 (10†) | 4,0 (30†) | 2,0 (25†) | 1,3 (37†) | 0,4 (29†) | 0,9 (28†) |

**Leitura honesta.** O ritmo de abates subiu onde a arma nova entrou (Lâmina no 275: de 0,1 a 1,0; Arcanista com o cajado da
faixa), mas o número de mortes do simulador agora oscila muito entre uma rodada e outra: com os pontos indo para a arma, sobra menos
vitalidade, e o simulador fica parado no meio do bando em vez de puxar um monstro por vez. **Daqui em diante, mortes se medem no
playtest de verdade** (`GM LEVEL` + `GM KIT` + `/ritmo`), não no simulador. O simulador segue bom para comparar abates por minuto.

### Armaduras do roteiro (2026-12-02, bloco 2)

O conjunto de nível 65 de cada classe ganhou uma cópia em cada faixa (140, 210, 260, 310) com a defesa escalada
(`items-high-tier.md` §3.5). Medido de novo (+7, 10 min; abates por minuto e mortes †):

| Nível | Guardião | Comandante | Punho de Brasa | Lâmina | Arcanista | Invocador | Patrulheiro |
|---|---|---|---|---|---|---|---|
| 140 | 5,1 | 6,1 | 14,2 | 3,2 | 5,8 (2†) | 1,1 (15†) | 1,9 (7†) |
| 180 | 4,7 | 4,3 (11†) | 4,5 (12†) | 2,6 (12†) | 5,6 (17†) | 1,1 (14†) | 1,7 (14†) |
| 225 | 5,3 | 7,6 | 7,4 (1†) | 3,4 (1†) | 7,9 (6†) | 1,4 (12†) | 2,1 (5†) |
| 275 | 6,1 | 7,9 (2†) | 5,0 (16†) | 3,5 (8†) | 4,8 (31†) | 1,2 (27†) | 1,6 (20†) |
| 350 | 5,2 (3†) | 9,4 (2†) | 9,1 (6†) | 4,3 (6†) | 1,6 (33†) | 0,4 (29†) | 1,5 (19†) |

As classes de corpo a corpo ficaram jogáveis do 140 ao 350: a Lâmina no Pântano foi de 1,0 abate por minuto com 30 mortes para 3,5
com 8; o Comandante, de 27 mortes para 2. **O que continua:** Arcanista, Invocador e Patrulheiro usam mantos e couro de defesa baixa
e morrem no simulador já no 140 (faixa que não mudou), porque ele fica parado no bando. E o **Invocador abate pouco em toda faixa**
(0,4 a 1,4 por minuto), um problema da classe e não do mapa: próximo item a olhar, com o playtest.

### Ecos da Invocadora (2026-12-02, bloco 2)

O Eco Sombrio tinha força `1 + ENE/110 + nível/100` e golpe de 10–16 vezes a força: no 60 batia 35 num monstro de defesa 52, e no
350 batia 151 num de defesa 228. O eco não feria nada da faixa desde o começo. A força agora usa **nível/10**
(`combat-and-skills.md`, teste `EchoPowerTests`) e o simulador mantém os ecos invocados. Invocadora +7, abates por minuto: 60: 0,9 → 1,7;
140: 1,1 → 2,0; 225: 1,4 → 3,1; 275: 1,2 → 2,0; 350: 0,4 → 0,6. Do 275 em diante ela ainda morre muito no simulador (manto de
defesa baixa, parada no bando).

O simulador também renova os buffs próprios (Casca e Fúria do Bosque etc.). No Patrulheiro não mudou nada: os buffs dele crescem com
a energia (ENE/7, ENE/8), e a divisão de pontos de caça não põe energia. Ele fica em 1,5 a 2,1 abates por minuto, metade do Guardião:
sem o multiplicador ×2 de skill das classes de corpo a corpo, como o elfo do MU, que caça melhor em grupo. Fica como está (DESIGN.md:
as classes não são equilibradas entre si em cada fase).

## Recomendação (a que foi seguida)

- **Não mudei números de monstro neste bloco.** A Escarpa está num GDD aprovado (`maps-and-events.md`) e os mapas 6 a 10 são
  proposta minha ainda sem a revisão de Alex; um corte de vida e defesa muda a sensação do jogo inteiro do 100 em diante e mexe nas
  simulações já feitas da Vigília e da Fenda. Cortar só os mapas 6 a 10 (que são proposta minha) também não serve: o Vigia Ossudo (124) ficaria com menos vida que a
  Ossada Congelada (98) da Escarpa, e a curva inverteria. É um ajuste de uma linha por monstro quando Alex decidir.
- **Ajuste recomendado**, se o playtest confirmar: a Cripta (58) é a referência, porque ali o Guardião +7 precisa de ~40 golpes
  básicos e faz 4 abates por minuto com skills. Com a defesa dos comuns ×0,7, a vida que dá os mesmos 40 golpes é
  `vida = 40 × (dano médio do herói − defesa × 0,7)`:

  | Monstro | Vida hoje | Vida para 40 golpes | Fator |
  |---|---|---|---|
  | Ossada Congelada (98, Escarpa) | 6 000 | ≈ 3 800 | ×0,6 |
  | Carniceiro de Ossos (144, Catacumbas) | 13 800 | ≈ 4 700 | ×0,35 |
  | Eremita da Geada (184, Pico) | 16 600 | ≈ 5 000 | ×0,3 |
  | Nômade Ressequido (230, Dunas) | 22 100 | ≈ 6 500 | ×0,3 |
  | Lamentadora (280, Pântano Lúgubre) | 28 100 | ≈ 6 400 | ×0,25 |
  | Colosso Rachado (350, Cidadela) | 42 000 | ≈ 8 800 | ×0,2 |

  Ou seja: **defesa ×0,7 em todos os comuns do 98 em diante, vida ×0,6 na Escarpa e de ×0,35 a ×0,2 nos mapas 6 a 10** (Tuning
  Knobs de cada GDD de mapa). É um corte grande, por isso fica com Alex. As mortes do 180 em diante são o segundo botão (dano dos
  monstros); medir de novo depois do corte de vida antes de mexer nele. Para conferir: `Build/Ritmo` (10 min de relógio para as 5
  classes), meta de 3 ou mais por minuto no Guardião +7 até o 350 e menos de 1 morte em 10 min.
- **No playtest**, o número a anotar é o mesmo: abates por minuto e mortes por hora num monstro do próprio nível, por classe. O comando `/ritmo` no chat dá esses números direto (abates por minuto, mortes por hora e experiência por hora desde a entrada; `/ritmo zerar` ao chegar no ponto de caça). Para um herói igual ao da medição, com conta GM: `/gm level <nível>`, `/gm kit` (pontos distribuídos como acima e o melhor item de cada slot até o nível + 10, +7; `/gm kit 0` sem refino) e `/gm skills`.
- `primeira-runa.md` usa 4 por minuto; com 2 por minuto (o ritmo medido do 100 ao 225) a primeira Runa do Eclipse em 1 h cai de 70%
  para 45%, e alguma runa continua caindo em 95 de cada 100 sessões de 1 h.
