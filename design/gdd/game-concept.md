---
status: reverse-documented
source: Assets/ (código) + docs/DESIGN.md + docs/MECANICAS_MU.md
date: 2026-11-29
verified-by: Alex Lima (pilares e intenção confirmados em 2026-11-29)
---

# Game Concept: Kezor

> **Reverse-documented from implementation** — gerado por `/reverse-document` a partir de `Assets/`,
> `docs/DESIGN.md` e `docs/MECANICAS_MU.md` em 2026-11-29, no commit `3281ff2`.
> Isto registra o que o código **faz**. O que está marcado `INTENT UNKNOWN` foi inferido e não confirmado pelo autor.
> Onde este documento e o código discordarem, não assuma que o documento é o requisito.

---

## Elevator Pitch

Kezor é um ARPG online isométrico de fantasia sombria mid poly estilizada, com servidor autoritativo, em que heróis caçam nos
arredores de uma vila murada para ficar fortes antes da próxima Invasão das Cinzas. As regras e fórmulas seguem as do
MU Online clássico (confirmado pelo autor). Nomes, arte, textos e sons são 100% originais do Kezor.

## Core Identity

| Aspect | Detail |
| ---- | ---- |
| **Genre** | ARPG online (MMO de grind), isométrico, clique para mover |
| **Platform** | PC (cliente Windows x64); servidor dedicado Linux x64 (.NET 8) |
| **Target Audience** | Jogadores de 25 a 45 anos de MMORPG clássico de grind, PvP e refino de itens (confirmado por Alex Lima em 2026-11-29) |
| **Player Count** | MMO: todos do canal dividem o mundo; grupo até 5, guilda com limite pelo nível do líder (regra do MU) e alianças de até 3 guildas. Sem modo solo nem convidado |
| **Session Length** | 1 a 2 horas (decidido por Alex Lima em 2026-11-30): cabe uma Invasão das Cinzas por hora e uma Fenda da Geada Rubra a cada 2 h |
| **Monetization** | nenhuma (objetivo do projeto: hobby) |
| **Estimated Scope** | Large (9+ meses) — 7 classes, 4 mapas jogáveis, 5 mapas no roteiro |
| **Comparable Titles** | MU Online (regras e fórmulas de referência). Vendas: not researched |

## Core Fantasy

Ser um herói que sai de uma vila sitiada, enfrenta o Bosque Cinzento e mapas cada vez mais perigosos, e volta mais forte
a cada nível, item refinado e asa forjada. O herói **mostra** o que conquistou: a armadura, a arma brilhando pelo nível
de runa, as asas e a montaria aparecem para todos.

## Unique Hook

As regras do MU Online clássico (atributos, fórmulas de dano, tabela de experiência, runas, refino e asas), num mundo e
numa arte próprios: a vila de Brasalume, o Véu, as Cinzas e sete classes originais. O servidor autoritativo valida tudo,
e o cliente só mostra o estado.

## Player Experience Analysis (MDA Framework)

### Target Aesthetics (What the player FEELS)

| Aesthetic | Priority | How We Deliver It |
| ---- | ---- | ---- |
| **Challenge** | 1 | Curva longa de experiência (nível 400, 50 renascimentos, Ascensão até 200) e refino de risco |
| **Fellowship** | 2 | Grupo com bônus de exp, guilda, guerra de guildas, alianças, cerco ao castelo, troca, loja pessoal, chat |
| **Expression** | 3 | 7 classes, distribuição de pontos, conjuntos, asas, montarias, mascotes, brilho de runa |
| **Fantasy** | 4 | Vila sitiada, Véu e Cinzas, herói equipado e visível |
| **Sensation** | 5 | VFX de skill feitos em código, bloom, noite do Vale, ambiente vivo |
| **Discovery** | 6 | Mapas por faixa de nível, drops raros, chefes, eventos |
| **Narrative** | 7 | Premissa curta; sem missões nem diálogo ramificado no código |
| **Submission** | N/A | — |

### Key Dynamics (Emergent player behaviors)

- Grind por faixa de nível, trocando de mapa quando a experiência por monstro cai.
- Grupos de classes diferentes para ganhar mais experiência (bônus de 230% a 300%).
- Economia entre jogadores (troca, loja pessoal) girando em torno de runas e itens Ascendentes.
- Risco calculado na Forja: a falha destrói o item (como no MU).

### Core Mechanics (Systems we build)

1. Combate em tempo real com fórmulas do MU (acerto, dano, defesa, crítico, excelente).
2. Skills aprendidas por orbe/pergaminho ou dadas pela arma, com mana e AG próprios.
3. Progressão: nível 400, renascimento, Árvore da Ascensão.
4. Itens com refino por runas, Forja Arcana, opções, Sorte, Ascendente, conjuntos e asas.
5. Mundo multijogador com servidor autoritativo, eventos, PvP, guildas e cerco ao castelo semanal (`castle-siege.md`, Full Vision).

## Player Motivation Profile

### Primary Psychological Needs Served

| Need | How This Game Satisfies It | Strength |
| ---- | ---- | ---- |
| **Autonomy** | Distribuição de pontos, escolha de mapa, skills e equipamento | Supporting |
| **Competence** | Nível, refino, ranking geral e por classe | Core |
| **Relatedness** | Grupo, guilda, guerra, troca, chat | Core |

## Core Loop

### Moment-to-Moment (30 seconds)
Clicar no monstro (ataque contínuo), usar skills nos atalhos 1–0, beber poções nos atalhos Q W E R, recolher o drop.

### Short-Term (5-15 minutes)
Limpar uma área, subir de nível, distribuir pontos, voltar à vila para vender, guardar no baú ou refinar.

### Session-Level (30-120 minutes)
Trocar de mapa por faixa de nível, fazer grupo, participar da Invasão das Cinzas (toda hora cheia, nível 20+), da Fenda da Geada Rubra (a cada 2 h), da Arena do Crepúsculo (horas ímpares às :15, nível 100+, PvP por rodadas) ou da Vigília da Chama (horas pares às :45, nível 150+, defesa em grupo).

### Long-Term Progression
Nível 400 → renascimento (até 50) → Árvore da Ascensão e Maestria de skills (permanentes, até 200). Equipamento de +0 a +15,
asas de 4 níveis, conjuntos, ranking.

### Retention Hooks
Drops raros (Ascendente 0,1%), chefes com drop garantido (e drop especial nos chefes do roteiro), ranking geral, de guildas e da Arena da semana, guilda e guerra, cerco ao castelo aos sábados, refino de alto risco, Maestria das skills depois do 400.

## Game Pillars

Confirmados pelo autor em 2026-11-29.

### Pillar 1: Progressão longa e grind recompensador
A curva é longa de propósito (tabela de experiência do MU, nível 400, renascimentos, Ascensão). Cada abate conta.

### Pillar 2: Risco na Forja
Refinar alto é caro e arriscado como no MU: o Eclipse pode derrubar o item, a Forja +10~+15 destrói o item na falha.
Levar um item de +9 a +15 sem Sorte dá cerca de 1% (confirmado como intencional: "segue a mecânica do MU").

### Pillar 3: MMO social com servidor autoritativo
Todo o mundo é compartilhado e o servidor decide tudo (posição, alcance, custo, área segura, resultado de combate e de
refino). O cliente não decide nada.

### Anti-Pillars (What This Game Is NOT)

- **Não é single-player**: não há modo solo nem convidado.
- **Não copia conteúdo**: regras e números do MU, sim; nomes, arte, textos, sons e visual de outros jogos, nunca.
- **Não é um MU "facilitado"**: as fórmulas seguem o MU, mesmo onde punem (confirmado pelo autor).

## Visual Identity Anchor

Aprovado por Alex Lima em 2026-11-29. Fonte e detalhes: `design/art/art-bible.md` §1.

**Regra visual:** Tudo o que o herói conquistou precisa ser lido à distância, em brasa e cinza, com formas que só existem em Kezor.

"Fiel ao estilo do MU" quer dizer seguir as convenções do gênero e o sentimento do MU (equipamento pesado e brilhante como
status, brilho de refino, asas grandes, barra inferior com orbes), com formas, motivos e arte do Kezor.

1. **O equipamento é o placar** (pilar 1). Quando o detalhe ou o brilho de uma peça for ambíguo, escolha o que mostra em
   que ponto da curva o herói está. Um set de nível alto nunca tem silhueta mais fraca que um de nível baixo.
2. **A runa conta o risco** (pilar 2). Quando o efeito de um item refinado for ambíguo, use só a cor e a camada da tabela
   de refino (+7 a +15). Essas cores e os anéis de chão ficam reservados ao refino.
3. **Cem heróis, uma leitura** (pilar 3). Quando uma forma, cor ou efeito for ambíguo, escolha o que continua legível com
   100 jogadores na tela, a 60 fps, na câmera isométrica. Peças de terceiros recebem a paleta, o material e um motivo do
   Kezor, ou ficam de fora.

## Inspiration and References

| Reference | What We Take From It | What We Do Differently | Why It Matters |
| ---- | ---- | ---- | ---- |
| MU Online clássico (via OpenMU, MIT) | Regras, fórmulas, tabelas, refino, asas, skills | Mundo, classes, nomes e arte originais; renascimento e Ascensão próprios | É a referência de regra do projeto |

## Target Player Profile

| Attribute | Detail |
| ---- | ---- |
| **Age range** | 25 a 45 anos (confirmado por Alex Lima em 2026-11-29) |
| **Gaming experience** | Mid-core a hardcore (confirmado em 2026-11-29) |

## Open Questions

- ~~Duração de sessão pretendida~~: resolvida em 2026-11-30, 1 a 2 horas. (Público-alvo confirmado: 25 a 45 anos, mid-core a hardcore.)
- ~~O roteiro de mapas segue a faixa do MU?~~ Decidido em 2026-11-29: faixas novas do 120 ao 400, sem sobreposição (`maps-and-events.md` §3.9).
