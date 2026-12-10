# Itens do roteiro 120–400 — Design Document

> **Decisão de 2026-12-10: classe única.** O jogo recomeça só com o **Guardião Rúnico**. Arcanista do Véu, Patrulheiro
> Selvagem, Lâmina Arcana, Comandante do Estandarte, Invocadora de Ecos e Punho de Brasa saíram do código com as skills,
> conjuntos, armas, asas de classe, profissões e ramos da Ascensão. O que este documento diz dessas classes fica como
> histórico e não vale para o jogo atual (`docs/DESIGN.md`, seção "Classe: só o Guardião Rúnico").

> **Proposta do Claude** (bloco autônomo de 2026-12-02, com a autorização de Alex Lima para aplicar as recomendações). Responde à
> Open Question 1 das Catacumbas (`map-catacombs.md`): até aqui o item de maior nível de drop era 80, então os mapas do 120 ao 400
> soltavam os mesmos itens da Escarpa. Os números podem ser ajustados por Alex sem mexer no resto.

---
**Status**: Designed (proposta; aguardando revisão de Alex)
**Author**: Claude
**Date**: 2026-12-02
**Implementation Status**: In Progress (épico `itens-do-roteiro`)
**Systems**: 5 (Itens e banco de itens), 6 (Forja Arcana), 11 (Drops e ouro) e 27 (Mapas e eventos do roteiro)

## Summary

Quatro faixas novas de armas, uma arma por classe em cada faixa (28 armas), um escudo do Guardião por faixa e três joias. Cada faixa pertence a um trecho do roteiro:
Ossário (Catacumbas e Pico, nível de drop 140), Sal Rubro (Dunas, 210), Pântano Lúgubre (260) e Cidadela Partida (Cidadela, 310).
A faixa do Pântano foi acrescentada em 2026-12-02 (bloco 2): entre o 210 e o 310 nenhuma classe trocava de arma, e o Pântano era o
mapa mais duro do roteiro (`design/balance/ritmo-de-abates.md`). Os
chefes do trecho sempre deixam uma arma da sua faixa; os monstros comuns as soltam pela regra geral de drop.

## Overview

- **Armas**: escaladas das armas da Geada Rubra (tier 3, nível de drop 78) por uma única fórmula (§Formulas), com o mesmo tipo,
  a mesma classe e a mesma skill de arma. Assim a ordem de força entre as classes não muda; só sobe o patamar.
- **Joias**: um anel que cai a partir do Ossário, um amuleto que cai a partir das Dunas e um anel que só o Rei Partido deixa.
- **Armaduras** (desde 2026-12-02, bloco 2, §3.5): o conjunto mais alto de cada classe (nível 65) volta em cada faixa, com a defesa
  escalada e a tinta da faixa, até os conjuntos próprios do 120+ ficarem prontos no Blender (Open Questions).
- Nenhuma regra nova de drop: `Drops.Roll` já sorteia entre os itens com nível de drop ≤ nível do monstro + 5.

## Player Fantasy

"A arma que eu tirei do Arquiconde." Cada trecho do roteiro tem um troféu com nome do lugar: ossos e cera nas Catacumbas, sal
rosado nas Dunas, brasa negra na Cidadela. Derrubar o chefe do mapa é a forma certa de trocar de arma; caçar nos salões é a forma
lenta.

## Detailed Design

### 3.1 Faixas

| Tier | Faixa | Nível de drop | Onde cai sempre | Onde cai pela regra geral |
|---|---|---|---|---|
| 4 | Ossário | 140 | Arquiconde de Ossário (158), Rainha da Geada Eterna (198) | monstros nível 135+ (Carniceiro, Sacerdote e todo o Pico em diante) |
| 5 | Sal Rubro | 210 | Tirano de Sal Rubro (248) | monstros nível 205+ (Dunas em diante, Bruto de Escória e Devorador da Vigília) |
| 6 | Pântano Lúgubre | 260 | Afogador Ancestral (298) | monstros nível 255+ (Pântano Lúgubre em diante) |
| 7 | Cidadela Partida | 310 | Rei Partido (398) | monstros nível 305+ (Cidadela) |

Os chefes da faixa sorteiam 1 entre as 7 armas da faixa (mais o Amuleto do Coração do Colosso nas faixas 4 e 5, e o Selo do Rei
Partido no Rei), como antes faziam com as armas da Geada Rubra.

### 3.2 Armas

**Ossário (tier 4, nível de drop 140)**

| Id | Arma | Classe | Dano | Poder mágico | Requisitos | Dur. |
|---|---|---|---|---|---|---|
| 77 | Montante do Ossário | Guardião | 97–131 | — | FOR 228 | 76 |
| 78 | Cajado da Vela Funérea | Arcanista | 32–47 | 70% | FOR 45, ENE 244 | 70 |
| 79 | Arco de Costela Ossária | Patrulheiro | 70–96 | — | AGI 251 | 70 |
| 80 | Lâmina do Arquiconde | Lâmina | 85–114 | 42% | FOR 205, ENE 152 | 74 |
| 81 | Lança do Trono de Crânios | Comandante | 91–122 | — | FOR 225 | 76 |
| 82 | Réquiem de Cera | Invocadora | 32–47 | 70% | FOR 18, ENE 244 | 70 |
| 83 | Punhos de Osso Fundido | Punho | 68–93 | — | FOR 186, AGI 186 | 74 |

**Sal Rubro (tier 5, nível de drop 210)**

| Id | Arma | Classe | Dano | Poder mágico | Requisitos | Dur. |
|---|---|---|---|---|---|---|
| 84 | Espadão do Sal Rubro | Guardião | 135–182 | — | FOR 317 | 82 |
| 85 | Cetro da Miragem | Arcanista | 44–65 | 82% | FOR 63, ENE 338 | 76 |
| 86 | Arco das Dunas Rubras | Patrulheiro | 97–133 | — | AGI 349 | 76 |
| 87 | Sabre do Vidente de Sal | Lâmina | 118–158 | 50% | FOR 286, ENE 211 | 80 |
| 88 | Alabarda do Tirano | Comandante | 127–169 | — | FOR 313 | 82 |
| 89 | Cântico das Areias | Invocadora | 44–65 | 82% | FOR 25, ENE 338 | 76 |
| 90 | Manoplas de Cristal de Sal | Punho | 95–129 | — | FOR 258, AGI 258 | 80 |

**Pântano Lúgubre (tier 6, nível de drop 260)**, faixa acrescentada em 2026-12-02 (bloco 2)

| Id | Arma | Classe | Dano | Poder mágico | Requisitos | Dur. |
|---|---|---|---|---|---|---|
| 98 | Montante do Lodo Lúgubre | Guardião | 162–218 | — | FOR 381 | 88 |
| 99 | Cajado da Lamentadora | Arcanista | 53–78 | 94% | FOR 76, ENE 406 | 82 |
| 105 | Arco do Junco Afogado | Patrulheiro | 116–160 | — | AGI 419 | 82 |
| 106 | Lâmina da Névoa Lúgubre | Lâmina | 142–190 | 58% | FOR 343, ENE 254 | 86 |
| 107 | Lança do Guardião Afogado | Comandante | 152–203 | — | FOR 376 | 88 |
| 108 | Lamento Encadernado | Invocadora | 53–78 | 94% | FOR 30, ENE 406 | 82 |
| 109 | Punhos do Lodo Negro | Punho | 114–155 | — | FOR 310, AGI 310 | 86 |

**Cidadela Partida (tier 7, nível de drop 310)**

| Id | Arma | Classe | Dano | Poder mágico | Requisitos | Dur. |
|---|---|---|---|---|---|---|
| 91 | Montante da Ruptura | Guardião | 189–255 | — | FOR 444 | 94 |
| 92 | Cajado do Rei Partido | Arcanista | 62–91 | 106% | FOR 88, ENE 474 | 88 |
| 93 | Arco da Muralha Partida | Patrulheiro | 136–186 | — | AGI 489 | 88 |
| 94 | Lâmina do Juiz Sem Rosto | Lâmina | 166–222 | 66% | FOR 400, ENE 296 | 92 |
| 95 | Lança do Arauto | Comandante | 177–237 | — | FOR 438 | 94 |
| 96 | Códice da Coroa Partida | Invocadora | 62–91 | 106% | FOR 35, ENE 474 | 88 |
| 97 | Punhos da Brasa Negra | Punho | 133–180 | — | FOR 361, AGI 361 | 92 |

Sem nível mínimo: como no MU, quem segura a arma são os atributos. Um herói do nível de drop da faixa tem pontos de sobra para os
requisitos (5 pontos por nível: no 310 são mais de 1 500).

**Escudos do Guardião** (como o Pavês do Juramento; mesmas faixas das armas)

| Id | Escudo | Defesa | Requisitos | Dur. | Nível de drop |
|---|---|---|---|---|---|
| 122 | Pavês de Ossos | 32 | FOR 200 | 52 | 140 |
| 123 | Escudo do Sal Rubro | 44 | FOR 290 | 58 | 210 |
| 125 | Escudo do Pântano Lúgubre | 52 | FOR 345 | 61 | 260 |
| 124 | Baluarte Partido | 60 | FOR 400 | 64 | 310 |

O Pavês do Juramento (nível de drop 25) tem 16 de defesa; os escudos sobem cerca de 12 a 16 por faixa, como as peças de armadura
dos conjuntos mais altos (o peitoral do Soberano tem 48).

### 3.3 Joias

| Id | Joia | Efeito | Nível | Nível de drop | Valor |
|---|---|---|---|---|---|
| 608 | Anel do Ossário | vida +220, resistência +9% | 130 | 150 | 4 000 000 |
| 609 | Amuleto da Miragem de Sal | vida +300, mana +120, dano +12% | 210 | 230 | 9 000 000 |
| 610 | Selo do Rei Partido | vida +400, resistência +12%, dano +8% | 300 | só do Rei Partido | 20 000 000 |

### 3.4 Cliente

- As armas e os escudos reaproveitam modelos existentes com tinta (como a Geada Rubra), até haver modelos próprios:
  - Ossário: modelos da Geada Rubra, cor de osso amarelado.
  - Sal Rubro: modelos das armas épicas, sal rosado.
  - Cidadela Partida: modelos das armas épicas, brasa negra.
  - Escudos: o Pavês do Juramento com a tinta da faixa.
- Ícones: Kezor ▸ Gerar ícones monta os ícones pelos mesmos modelos (sem tinta, como os da Geada Rubra).

### 3.5 Armaduras do roteiro (provisórias, até a arte nova)

**Por que.** Sem armadura acima do nível 65 a defesa do herói ficava parada do 65 ao 400, enquanto o golpe dos monstros (que perde
só a defesa, valor fixo) subia de ~365 nas Catacumbas para ~1 050 na Cidadela. Medido no simulador, a Lâmina morria 30 vezes em 10
minutos no Pântano Lúgubre (`design/balance/ritmo-de-abates.md`).

**Regra.** Para cada classe, as 5 peças do conjunto de nível 65 (Soberano, Arquimago, Sentinela, Cervo de Prata, Estandarte Negro,
Rainha e Samurai Rubro) ganham uma cópia em cada faixa de arma (tier 4 a 7, nível de drop 140, 210, 260 e 310):

- defesa e requisitos `⌊v₆₅ × (DL + 40) / (65 + 40)⌋`; durabilidade +6 por faixa;
- o **mesmo conjunto** (`ArmorSet`) e o mesmo bônus de 5 peças: misturar faixas do mesmo conjunto também fecha o bônus;
- nome "peça + faixa": Peitoral do Soberano do Ossário, do Sal Rubro, do Pântano, da Cidadela;
- caem pela regra geral de drop (nível de drop ≤ nível do monstro + 5); chefes não têm drop especial de armadura;
- ids `3000 + 100 × tier + 10 × classe + peça` (`ItemDatabase.HighTierArmor`, 140 peças);
- no cliente usam o modelo da peça de nível 65 com a tinta da faixa (osso, sal rosado, lodo, brasa negra), como as armas.

| Peça (Guardião) | 65 | Ossário (140) | Sal Rubro (210) | Pântano (260) | Cidadela (310) |
|---|---|---|---|---|---|
| Peitoral do Soberano: defesa | 48 | 82 | 114 | 137 | 160 |
| Peitoral do Soberano: FOR | 175 | 300 | 416 | 500 | 583 |

## Formulas

| Fórmula | Expressão | Variáveis | Exemplo |
|---|---|---|---|
| Dano e requisitos | `v₄₋₇ = ⌊v₃ × (DL + 40) / (78 + 40)⌋` | `v₃` = valor da arma tier 3 da mesma classe; `DL` = nível de drop da faixa (140, 210, 260, 310) | Montante do Ossário: 64 × 180 / 118 = 97; FOR 150 → 228 |
| Poder mágico | `mp₃ + 12 × (tier − 3)`; `+8` na espada do Lâmina (mp₃ < 50) | `mp₃` = 58 (cajado, códice) ou 34 (espada) | Cajado do Rei Partido: 58 + 48 = 106% |
| Durabilidade | `dur₃ + 6 × (tier − 3)` | — | Montante da Ruptura: 70 + 18 = 88 |
| Fator por faixa | `(DL + 40) / 118` | — | 1,53 (Ossário), 2,12 (Sal Rubro), 2,54 (Pântano), 2,97 (Cidadela) |

O `+40` suaviza a curva no começo: a arma do 310 bate 2,97× a do 78, não 4×, porque a força do herói (que também cresce) já
carrega a maior parte do dano no nível alto.

## Edge Cases

- **Monstro abaixo da faixa**: o Vigia Ossudo (124) solta itens até o nível de drop 129, então nada da faixa do Ossário (teste).
- **Requisito sobe com o refino**: FOR e AGI pedidas crescem 3% por nível de runa (regra geral); a +15 o Montante da Ruptura
  pede FOR 444 × 1,45 ≈ 644, ainda dentro do que um herói do 310 tem.
- **Custo da Forja**: o fator de custo pelo nível do item (`ForgeCost`) tem teto no nível de drop 100, então as armas novas custam
  o mesmo que um item de nível 100 (3×). Mudar o teto é decisão de economia (Open Questions).
- **Cliente antigo**: um cliente sem o id no `WeaponModels` mostra o herói sem a arma na mão; o servidor decide o resto.

## Dependencies

| Sistema | Direção | Interface |
|---|---|---|
| Itens e Forja (5 e 6, `items-and-forge.md`) | este depende | `ItemDefinition`, `ItemDatabase.HighTierWeapon`, `ForgeCost` |
| Drops (11, `monsters-and-drops.md`) | este depende | `Drops.Roll` sem mudança; `MonsterDefinition.SpecialDrops` dos chefes |
| Mapas do roteiro (`map-catacombs.md`, `map-frost-peak.md`, `map-salt-dunes.md`, `map-gloom-marsh.md`, `map-broken-citadel.md`) | dependem deste | os chefes soltam a arma da sua faixa |
| Cliente (`Gear.WeaponModels`, `Gear.WeaponTints`) | depende deste | modelo e tinta por id |

## Tuning Knobs

| Knob | Valor | Faixa segura | Afeta |
|---|---|---|---|
| Nível de drop das faixas | 140 / 210 / 260 / 310 | ±20 | em que mapa cada faixa começa a cair |
| Suavização da curva (`+40`) | 40 | 0–80 | quanto a arma alta supera a do 78 |
| Poder mágico por faixa | +12 (+8 na espada) | 8–16 | força dos magos contra os de corpo a corpo |
| Durabilidade por faixa | +6 | 4–10 | custo de conserto |
| Joias | tabela §3.3 | ±30% | vida e dano no fim do jogo |

## Acceptance Criteria

- [x] Cada faixa tem 1 arma por classe (7), no nível de drop da faixa (teste).
- [x] O Montante do Ossário segue a fórmula (97–131, FOR 228, dur. 76) e o dano sobe de faixa em faixa para toda classe (teste).
- [x] O poder mágico sobe 12 por faixa (8 na espada do Lâmina) (teste).
- [x] Os chefes do roteiro soltam a arma da sua faixa; só o Rei Partido solta o Selo (teste).
- [x] Um monstro abaixo da faixa nunca solta arma ou joia acima do seu nível + 5 (teste).
- [x] Os 4 escudos do Guardião seguem as faixas e a defesa sobe de faixa em faixa (teste).
- [x] Um Guardião do 300 com os pontos certos empunha o Montante da Ruptura; um do 100 não (teste).
- [x] Cada faixa tem as 5 peças do conjunto de nível 65 de cada classe; o Peitoral do Soberano do Ossário segue a fórmula (82, FOR
  300, dur. 72); a defesa sobe de faixa em faixa; o conjunto da Cidadela fecha o bônus do Soberano; a Sanguessuga solta peças do
  Pântano e nada acima do seu nível + 5 (`HighTierArmorTests`).
- [ ] As armas aparecem na mão com a tinta da faixa e os ícones gerados (captura em `production/qa/evidence/`, editor Unity com Alex).

## Open Questions and Follow-Up Work

1. **Armaduras do 120+**: conjuntos novos por classe pedem modelos no Blender (mesmo fluxo dos sets dos heróis). Até lá valem as
   cópias com tinta da §3.5; quando os modelos chegarem, troca-se o visual sem mudar os números.
2. **Teto do custo da Forja** (`ForgeCost.MaxDropLevel` = 100): o balance check (`design/balance/custo-de-refino.md`) mostra que
   subir o teto para 310 mudaria o custo esperado do +15 em 9% a 23%, porque as runas são quase todo o custo. **Recomendação:
   manter o teto.**
3. **Modelos próprios** das 28 armas, no lugar das tintas.

## Version History

| Data | Autor | Mudança |
|---|---|---|
| 2026-12-02 | Claude | Proposta inicial (bloco autônomo) |
| 2026-12-02 | Claude | Faixa do Pântano Lúgubre (tier 6, nível 260): 7 armas (ids 98, 99, 105–109) e o Escudo do Pântano Lúgubre (125), tinta de lodo; o Afogador Ancestral passa a soltar esta faixa. A Cidadela vira tier 7 e ganha mais um passo de poder mágico (+12, +8 na espada) e de durabilidade (+6) |
| 2026-12-02 | Claude | §3.5 Armaduras do roteiro (provisórias): o conjunto de nível 65 de cada classe em cada faixa, com defesa escalada e tinta |
