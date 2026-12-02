# Pico da Geada Eterna — Design Document

> **Proposta do Claude** (bloco autônomo de 2026-12-02, com a autorização de Alex Lima para aplicar as recomendações). Segundo
> mapa do roteiro do sistema 27 (`maps-and-events.md` §3.9: faixa 160–200, id 7, portal nas Catacumbas). Os números seguem as
> mesmas fórmulas das Catacumbas (`map-catacombs.md`) e podem ser ajustados por Alex sem mexer no resto.

---
**Status**: Designed (proposta; aguardando revisão de Alex)
**Author**: Claude
**Date**: 2026-12-02
**Implementation Status**: In Progress (épico `pico-da-geada-eterna`)
**Systems**: sistema 27 (Mapas e eventos do roteiro) e 12 (Monstros e IA)
---

## Summary

Encosta aberta e gelada que sobe do oeste até um cume cercado por oito rochas, para heróis de nível 160 a 200. Quatro monstros
novos em faixas de 10 níveis e uma chefe, a **Rainha da Geada Eterna**, no trono de gelo do cume, que volta a cada 5 minutos.
Chega-se pelo portal no fundo do Salão do Trono das Catacumbas ou por `/warp PICO`.

> **Quick reference** — Layer: `Core` · Priority: `Full Vision` · Key deps: `Mapas e portais`, `Monstros e drops`, `Progressão`

## Overview

Depois das Catacumbas (120–160), o herói precisa de um lugar onde a experiência renda no mesmo ritmo (cerca de 46 abates por nível)
do 160 ao 200. As Catacumbas são uma masmorra fechada; o Pico é o contrário: um mapa aberto como a Escarpa, onde os grupos se
espalham e a caçada vai do oeste (mais fácil) para o leste (mais difícil). O cume tem um anel de rochas com oito passagens, então a
briga pela Rainha acontece em gargalos.

## Player Fantasy

Sair do silêncio fechado das Catacumbas para o vento aberto do Pico: neve funda, agulhas de gelo, fendas sem fundo. A montanha sobe
até o anel de rochas do cume, onde a Rainha da Geada Eterna espera no trono de gelo. Quem chega lá já passou do meio do caminho do
jogo.

## Detailed Design

### 3.1 Mapa

- **Id** 7, nome "Pico da Geada Eterna", tamanho 150 × 150, mapa aberto, sem área segura, nível mínimo **160**.
- `/warp PICO` por **600 000** de ouro. Morrer leva à vila, como em todo mapa.
- **Entrada**: portal no fundo do Salão do Trono das Catacumbas (x 125, z 79), a mais de 14 m do lugar do Arquiconde (aggro 12 m +
  raio de nascimento 2 m), que leva à chegada no oeste do Pico (22, 75). Portal de volta no oeste do Pico (10, 75), que leva ao
  Salão do Trono (119, 79), também fora do aggro do Arquiconde.
- **Chão**: aberto, com obstáculos circulares como a Escarpa:
  - Fendas fundas (raio 4 a 6 m): (58, 75), (30, 52), (30, 98), (86, 75), (86, 18), (86, 132).
  - Agulhas de gelo (raio 1,2 m): dez, entre os acampamentos.
  - **Anel do cume**: oito rochas de raio 3,5 m a 14 m do cume (122, 75), nos ângulos 22,5° + 45°·k. O meio de cada par fica livre
    (passagem de cerca de 3,5 m).
- **Acampamentos** (o mapa sobe de oeste para leste):

| Monstro | Centros | Raio | Quantos |
|---|---|---|---|
| Harpia da Nevasca | (42, 40) e (42, 110) | 9 | 6 + 6 |
| Brutamontes do Pico | (72, 28) e (72, 122) | 9 | 5 + 5 |
| Eremita da Geada | (98, 46) e (98, 104) | 8 | 6 + 6 |
| Cavaleiro Hibernal | (130, 36) e (130, 114) | 8 | 6 + 6 |
| Rainha da Geada Eterna | cume (122, 75) | 2 | 1 |

### 3.2 Monstros

| Monstro | Id | Nv | HP | Dano | Defesa | Exp base (fórmula) | Renasce | Comportamento |
|---|---|---|---|---|---|---|---|---|
| Harpia da Nevasca | 21 | 164 | 4 600 | 265–320 | 109 | 14 432 | 12 s | agressiva, rápida, voa, ataca a cada 1,2 s |
| Brutamontes do Pico | 22 | 174 | 5 500 | 430–515 | 120 | 16 272 | 15 s | agressivo, lento, golpe de 2,6 m |
| Eremita da Geada | 23 | 184 | 5 000 | 400–480 | 119 | 18 338 | 13 s | agressivo, alcance de 2,4 m |
| Cavaleiro Hibernal | 24 | 194 | 5 300 | 420–505 | 133 | 20 402 | 13 s | agressivo, corpo a corpo |
| **Rainha da Geada Eterna** | 56 | 198 | 280 000 | 520–640 | 200 | 21 284 | 300 s | chefe: flutua, aggro 12 m, golpe de 3,2 m |

- A experiência por abate vem da fórmula do MU pelo nível (`GameServer.BaseExpFor`), vezes 1,0–1,5, o bônus de grupo e a taxa do
  servidor. O monstro não guarda número de experiência.
- A Rainha é como o Arquiconde: 2,2× de tamanho, sempre deixa ouro, um item, **4 runas garantidas** e um drop especial: uma das
  7 armas da faixa do Ossário ou o Amuleto do Coração do Colosso (`items-high-tier.md` §3.1).
- Drops comuns: regras de `monsters-and-drops.md` §3.1 sem mudança.

### 3.3 Cliente

- Cena da Escarpa (neve, fendas com brilho azul no fundo, agulhas de gelo, rochas e árvores mortas com geada), com três diferenças:
  o chão sobe em direção ao cume, as oito rochas do anel são penhascos de pedra e gelo (não fendas), e o trono de gelo da Rainha
  fica no cume com brilho azul-claro. Sem a marca rubra da Fenda. Neve caindo mais forte.
- Monstros sem modelo próprio usam os existentes com tinta: Harpia = Mariposa Fátua branco-gelo; Brutamontes = Golem de Basalto
  cinza de neve; Eremita = Bruxa do Junco azul-pálida; Cavaleiro = Sentinela de Vidro aço frio; Rainha = Espectro Vítreo branco
  e azul. Modelos próprios ficam para a fase de arte (Blender).
- Cores novas na paleta (`design/art/paleta.json`): portal do Pico, trono e brilho do cume, ambiente do mapa. Nada violeta nem
  dourado vivo.

## Formulas

As mesmas das Catacumbas (`map-catacombs.md` §Formulas), aplicadas aos níveis 164 a 198:

| Fórmula | Expressão | Exemplo |
|---|---|---|
| Exp por abate | `BaseExpFor(N) = (N+25)·N/3 + (N−64)·⌊N/4⌋`, × 1,0–1,5 | N = 184: 18 338 × 1,25 = 22 923; ExpToNext(184) ≈ 1 043 000 → ≈ 45,5 abates |
| Vida | `≈ 7 200 + 120 × (N − 106)`; o Brutamontes tem +15% | N = 164: 14 160 → 14 200; N = 174: 15 360 × 1,15 = 17 664 → 17 700 |
| Dano | mínimo `≈ 225 + 3 × (N − 106)`, máximo `≈ mínimo × 1,2` | N = 194: 489 → 490–590 |
| Taxa de ataque | `≈ 5 × N − 10` | N = 164: 810 |
| Taxa de defesa | `≈ 1,35 × N` | N = 184: 248 |
| Chefe | vida `≈ 1,75 ×` a do Arquiconde | 280 000 |

Com a fórmula, um herói do mesmo nível do monstro precisa de 45 a 46 abates por nível em toda a faixa (164: 46,1; 184: 45,5;
194: 45,3), o mesmo ritmo das Catacumbas e da Escarpa. Nenhum número de experiência muda.

## Edge Cases

- **Herói abaixo do 160 no portal do Salão do Trono**: recebe "Pico da Geada Eterna exige nível 160." e fica nas Catacumbas. O
  `/warp PICO` dá o mesmo erro.
- **Voltar do Pico com o Arquiconde vivo**: a chegada (119, 79) fica a mais de 14 m do lugar dele, então ele não ataca na chegada.
  Se ele estiver perseguindo alguém perto do portal, pode atacar; é o risco do Salão do Trono.
- **Briga no cume**: as oito passagens do anel têm cerca de 3,5 m; um grupo pode fechar uma, mas não as oito.
- **Rainha arrastada para fora do anel**: volta com vida cheia ao passar do leash de 16 m, como todo chefe.
- **Cliente antigo sem a cena**: cai na cena padrão; o servidor decide a colisão.

## Dependencies

| Sistema | Direção | Interface |
|---|---|---|
| Mapas e portais (13) | este depende | `MapDefinition`, `Obstacles`, `Portal`, `/warp` |
| Monstros e IA (12) | este depende | `MonsterDefinition`, `SpawnGroup`, IA e A* |
| Drops e ouro (11) | este depende | regras de drop sem mudança; chefe com runas e drop especial |
| Progressão (4) | este depende | curva `Total(N)` para calibrar a experiência |
| Catacumbas (mapa 6) | depende deste | ganha o portal no Salão do Trono |
| Dunas de Sal Rubro (mapa 8, `map-salt-dunes.md`) | depende deste | portal atrás do cume (143, 75), fora do aggro da Rainha |

> **Corte de 2026-12-02 (decisão de Alex: seguir a recomendação de `design/balance/ritmo-de-abates.md`).** A vida e a defesa desta tabela já são as cortadas: defesa ×0,7 e vida de ×0,6 (nível 98) a ×0,2 (nível 350), com transição do 66 ao 98. Chefes e monstros de evento não mudaram. Teste: `MonsterCurveTests`.

> **Teto de dano de 2026-12-02 (bloco 2, decisão do Claude com a autorização de Alex).** Do nível 150 em diante o dano médio por
> segundo de um comum fica em até 1,5 por nível (o ritmo das Catacumbas); o dano desta tabela já é o reduzido, e a fórmula de dano
> acima vale só até esse teto. Motivo e medições em `design/balance/ritmo-de-abates.md` (Teto de dano). Teste:
> `MonsterCurveTests.FieldCommonsFrom150_DealAtMostOneAndAHalfDamagePerSecondPerLevel`.

## Tuning Knobs

| Knob | Valor | Faixa segura | Afeta |
|---|---|---|---|
| `MinLevel` | 160 | 150–170 | quem entra |
| `WarpCost` | 600 000 | 400 000–1 500 000 | atalho e escoamento de ouro |
| Nível dos monstros | 164–198 | ±4 por monstro | experiência por abate e quem consegue caçar |
| HP e dano dos monstros | tabela §3.2 | ±20% | perigo e tempo por abate |
| Renascer da Rainha | 300 s | 180–900 s | disputa pela chefe |
| Raio das rochas do anel | 3,5 m | 3,0–4,0 m | largura das passagens do cume |

## Acceptance Criteria

- [x] O mapa 7 existe com os números da §3.1; todo acampamento se alcança a pé da chegada. Teste: `FrostPeakTests.Peak_HasTheNumbersOfTheDesign_AndEveryCampIsReachable`.
- [x] O anel do cume tem 8 rochas e uma passagem livre entre cada par. Teste: `FrostPeakTests.SummitRing_HasEightRocks_WithAWalkablePassageBetweenEachPair`.
- [x] O portal do Salão do Trono leva ao Pico (nível 160+) e o portal do oeste do Pico volta; os dois pontos ficam fora do aggro
      do Arquiconde. `/warp PICO` custa 600 000. Teste: `FrostPeakTests.CatacombsPortal_NeedsLevel160_AndLeadsToThePeak_AndBack` e `FrostPeakTests.ThronePortal_StaysOutOfTheArchcountAggro`, `FrostPeakTests.WarpPico_Costs600k_AndNeedsLevel160`.
- [x] Os 4 monstros e a Rainha nascem nos lugares certos, com os números da §3.2. Teste: `FrostPeakTests.Monsters_FollowTheBandsOfTheDesign_AndTheQueenIsAMapBoss`.
- [x] Um herói do nível do monstro (164, 184 ou 194) precisa de 40 a 55 abates para subir de nível (sem grupo e taxa 1). Teste: `FrostPeakTests.HeroOfTheMonsterLevel_NeedsAbout46KillsPerLevel`.
- [ ] O cliente monta a cena do Pico e os monstros com a tinta da §3.3 (captura em `production/qa/evidence/`).

## Open Questions and Follow-Up Work

1. ✅ **Itens do 120+**: a Rainha deixa as armas da faixa do Ossário (`items-high-tier.md`).
2. **Modelos próprios** dos monstros e da Rainha (Blender), no lugar das tintas.
3. ✅ Portal para as Dunas de Sal Rubro (mapa 8) atrás do cume (`map-salt-dunes.md` §3.1).

## Version History

| Data | Autor | Mudança |
|---|---|---|
| 2026-12-02 | Claude | Proposta inicial (bloco autônomo) |
| 2026-12-02 | Claude | Portal das Dunas de Sal Rubro atrás do cume |
| 2026-12-02 | Claude | Teto de dano dos comuns do 150+ (1,5 por segundo por nível) |
