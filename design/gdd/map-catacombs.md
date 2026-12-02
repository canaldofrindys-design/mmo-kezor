# Catacumbas de Ossário — Design Document

> **Proposta do Claude** (bloco autônomo de 2026-12-02, com a autorização de Alex Lima para aplicar as recomendações). Primeiro
> mapa do roteiro do sistema 27 (`maps-and-events.md` §3.9: faixa 120–160, id 6, portal na Escarpa). Os números seguem as
> mesmas razões dos mapas que já existem e podem ser ajustados por Alex sem mexer no resto.

---
**Status**: Designed (proposta; aguardando revisão de Alex)
**Author**: Claude
**Date**: 2026-12-02
**Implementation Status**: In Progress (épico `catacumbas-de-ossario`)
**Systems**: sistema 27 (Mapas e eventos do roteiro) e 12 (Monstros e IA)
---

## Summary

Masmorra subterrânea de ossos e cera velha embaixo da Escarpa, para heróis de nível 120 a 160. Cinco salões ligados por
corredores, quatro monstros novos em faixas de 10 níveis e um chefe, o **Arquiconde de Ossário**, que volta a cada 5 minutos.
Chega-se pelo portal no leste da Escarpa ou por `/warp CATACUMBAS`.

> **Quick reference** — Layer: `Core` · Priority: `Full Vision` · Key deps: `Mapas e portais`, `Monstros e drops`, `Progressão`

## Overview

Hoje o conteúdo acaba no nível 120 (Escarpa e Fenda). As Catacumbas dão ao herói de 120 a 160 um lugar onde a experiência rende
no mesmo ritmo dos mapas anteriores (cerca de 47 abates por nível, como na Escarpa) e um chefe de mapa que vale a
viagem. É uma masmorra fechada, como a Cripta: só se anda nos salões e corredores, o que concentra os grupos e as brigas de PK.

## Player Fantasy

Descer da Escarpa gelada para o silêncio das Catacumbas: corredores estreitos, velas de cera, ossos empilhados nas paredes.
Cada salão é mais fundo e mais perigoso que o anterior, e no fim o Arquiconde espera no trono de crânios. É o mapa onde o
herói veterano prova que passou da Escarpa.

## Detailed Design

### 3.1 Mapa

- **Id** 6, nome "Catacumbas de Ossário", tamanho 130 × 130, sem área segura, nível mínimo **120**.
- `/warp CATACUMBAS` por **400 000** de ouro. Morrer leva à vila, como em todo mapa.
- **Entrada**: portal no canto nordeste da Escarpa (x 140, z 138), longe das Serpes do leste, que leva ao átrio das Catacumbas.
  Portal de volta no átrio.
- **Chão** (retângulos `Floors`, como a Cripta; os corredores entram 1 m nos salões):

| Trecho | Retângulo (x0, z0, x1, z1) | Monstros |
|---|---|---|
| Átrio (chegada) | 8, 55 – 28, 75 | — |
| Corredor oeste | 27, 61 – 45, 69 | — |
| Ossário dos Vigias | 44, 48 – 68, 82 | Vigia Ossudo × 7 |
| Corredor norte | 52, 81 – 60, 99 | — |
| Galeria das Mortalhas | 40, 98 – 72, 120 | Mortalha Errante × 7 |
| Corredor sul | 52, 31 – 60, 49 | — |
| Fosso dos Carniceiros | 40, 10 – 72, 32 | Carniceiro de Ossos × 6 |
| Corredor leste | 67, 61 – 87, 69 | — |
| Capela das Vozes | 86, 46 – 104, 84 | Sacerdote Ossário × 6 |
| Corredor do trono | 103, 61 – 113, 69 | — |
| Salão do Trono | 112, 50 – 126, 80 | Arquiconde de Ossário × 1 |

- Pilares de ossos (obstáculos de raio 1 m) nos cantos do Ossário, da Capela e do Salão do Trono.
- A ordem é a da dificuldade: Ossário (124) → Galeria (134) e Fosso (144) → Capela (152) → Trono (158).

### 3.2 Monstros

| Monstro | Id | Nv | HP | Dano | Defesa | Exp base (fórmula) | Renasce | Comportamento |
|---|---|---|---|---|---|---|---|---|
| Vigia Ossudo | 17 | 124 | 4 400 | 270–330 | 83 | 8 019 | 12 s | agressivo, corpo a corpo |
| Mortalha Errante | 18 | 134 | 4 400 | 300–360 | 90 | 9 412 | 12 s | agressiva, rápida, flutua |
| Carniceiro de Ossos | 19 | 144 | 4 800 | 330–400 | 100 | 10 992 | 15 s | agressivo, lento, golpe de 2,6 m |
| Sacerdote Ossário | 20 | 152 | 4 400 | 330–395 | 98 | 12 312 | 13 s | agressivo, alcance de 2,4 m |
| **Arquiconde de Ossário** | 55 | 158 | 160 000 | 380–470 | 160 | 13 304 | 300 s | chefe: aggro 12 m, golpe de 3,2 m |

- A experiência por abate **não é um número do monstro**: vem da fórmula do MU pelo nível (`GameServer.BaseExpFor`, coluna acima),
  vezes 1,0–1,5 sorteado, o bônus de grupo e a taxa do servidor. O monstro não guarda número de experiência.
- Taxa de ataque e de defesa seguem a Escarpa: ataque `≈ 5 × nível`, defesa `≈ 1,4 × nível` (tabela em Formulas).
- O chefe é como o Soberano: 2,2× de tamanho, sempre deixa ouro, um item, **4 runas garantidas** e um drop especial: uma das
  7 armas da faixa do Ossário ou o Amuleto do Coração do Colosso (`items-high-tier.md` §3.1).
- Drops comuns: as regras de `monsters-and-drops.md` §3.1 valem sem mudança (item com nível de drop ≤ nível do monstro + 5, refino
  até +6, Runa da Muralha 1‰ etc.).

### 3.3 Cliente

- Cena de masmorra igual à da Cripta (lajes, paredes de 2 m nas bordas, pilares), com outra paleta: osso amarelado, cera e brasa
  fraca de velas. Nada violeta nem dourado vivo (cores do refino).
- Monstros sem modelo próprio reaproveitam os modelos existentes com tinta (como a Escarpa): Vigia = Ossada Errante cor de osso
  velho; Mortalha = Espectro Vítreo esverdeado; Carniceiro = Golem de Basalto cor de osso; Sacerdote = Bruxa do Junco cor de cera;
  Arquiconde = Soberano de Vidro Negro cor de osso e ferrugem. Modelos próprios ficam para a fase de arte (Blender).

## Formulas

| Fórmula | Expressão | Variáveis | Exemplo |
|---|---|---|---|
| Exp por abate | `BaseExpFor(N) = (N+25)·N/3 + (N−64)·⌊N/4⌋`, × 1,0–1,5 (média 1,25) | N = nível do monstro (herói até N+10); `ExpToNext(N) = Total(N+1) − Total(N)`, `Total(N) = 10·(N+8)·(N−1)²` | N = 134: 9 412 × 1,25 = 11 765; ExpToNext(134) = 558 700 → ≈ 47 abates por nível |
| Vida | `≈ 7 200 + 120 × (N − 106)` (comuns); a carne do Carniceiro tem +15% | N = nível | N = 124: 9 360 → 9 600 |
| Dano | mínimo `≈ 225 + 3 × (N − 106)`, máximo `≈ mínimo × 1,2` | — | N = 144: 339 → 330–400 |
| Taxa de ataque | `≈ 5 × N − 10` | — | N = 124: 610 |
| Taxa de defesa | `≈ 1,35 × N` | — | N = 134: 180 |
| Chefe | vida `≈ 1,8 ×` a do Colosso; exp pela mesma fórmula | — | 160 000 de vida |

Com a fórmula, um herói do mesmo nível do monstro precisa de 46 a 48 abates por nível em toda a faixa, o mesmo ritmo da Escarpa
(49–50), antes do bônus de grupo e da taxa do servidor. Por isso nenhum número de experiência muda (a regra de não mexer acima do 120
fica respeitada).

## Edge Cases

- **Herói abaixo do 120 no portal**: recebe "Catacumbas de Ossário exige nível 120." e fica na Escarpa (regra dos portais, §3.3 de
  `maps-and-events.md`). O `/warp` dá o mesmo erro.
- **Herói salvo dentro das Catacumbas que perdeu nível** (não acontece hoje): entra onde saiu; o nível mínimo só vale na porta.
- **Chefe morto com o herói morto**: o drop fica no chão reservado ao dono por 15 s, como em todo mapa.
- **Ninguém mata o chefe**: ele não some; volta a vida cheia se deixar o salão (leash de 16 m e retorno).
- **Mapa sem a cena no cliente antigo**: o cliente desenha pela `ArtId`; um cliente sem a cena nova cai na cena padrão e o jogo
  continua (o servidor decide a colisão).

## Dependencies

| Sistema | Direção | Interface |
|---|---|---|
| Mapas e portais (13) | este depende | `MapDefinition`, `Floors`, `Portal`, `/warp` |
| Monstros e IA (12) | este depende | `MonsterDefinition`, `SpawnGroup`, IA e A* |
| Drops e ouro (11) | este depende | regras de drop sem mudança; chefe com runas e drop especial |
| Progressão (4) | este depende | curva `Total(N)` para calibrar a experiência |
| Escarpa (mapa 4) | depende deste | ganha o portal leste para as Catacumbas |
| Pico da Geada Eterna (mapa 7, `map-frost-peak.md`) | depende deste | portal no fundo do Salão do Trono (125, 79), fora do aggro do Arquiconde |

> **Corte de 2026-12-02 (decisão de Alex: seguir a recomendação de `design/balance/ritmo-de-abates.md`).** A vida e a defesa desta tabela já são as cortadas: defesa ×0,7 e vida de ×0,6 (nível 98) a ×0,2 (nível 350), com transição do 66 ao 98. Chefes e monstros de evento não mudaram. Teste: `MonsterCurveTests`.

> **Teto de dano de 2026-12-02 (bloco 2, decisão do Claude com a autorização de Alex).** Do nível 150 em diante o dano médio por
> segundo de um comum fica em até 1,5 por nível (o ritmo das Catacumbas); o dano desta tabela já é o reduzido, e a fórmula de dano
> acima vale só até esse teto. Motivo e medições em `design/balance/ritmo-de-abates.md` (Teto de dano). Teste:
> `MonsterCurveTests.FieldCommonsFrom150_DealAtMostOneAndAHalfDamagePerSecondPerLevel`.

## Tuning Knobs

| Knob | Valor | Faixa segura | Afeta |
|---|---|---|---|
| `MinLevel` | 120 | 110–130 | quem entra |
| `WarpCost` | 400 000 | 250 000–1 000 000 | atalho e escoamento de ouro |
| Nível dos monstros | 124–158 | ±4 por monstro | experiência por abate (pela fórmula) e quem consegue caçar |
| HP e dano dos monstros | tabela §3.2 | ±20% | perigo e tempo por abate |
| Renascer do chefe | 300 s | 180–900 s | disputa pelo chefe |
| Contagem por salão | 6–7 | 4–9 | densidade e disputa |

## Acceptance Criteria

- [x] O mapa 6 existe com os retângulos da §3.1; um herói só anda dentro deles (colisão do servidor). Teste: `CatacombsTests.Catacombs_AreADungeon_WithEveryHallReachableFromTheAtrium`.
- [x] Portal leste da Escarpa leva ao átrio (nível 120+); o portal do átrio volta à Escarpa; `/warp CATACUMBAS` custa 400 000. Teste: `CatacombsTests.EscarpaPortal_NeedsLevel120_AndLeadsToTheAtrium_AndBack` e `CatacombsTests.WarpCatacumbas_Costs400k_AndNeedsLevel120`.
- [x] Os 4 monstros e o chefe nascem nos salões certos, com os números da §3.2. Teste: `CatacombsTests.Monsters_FollowTheBandsOfTheDesign_AndTheBossIsAMapBoss`.
- [x] Um herói de nível 134 precisa de 40 a 55 abates da Mortalha Errante para subir de nível (sem grupo e taxa 1). Teste: `CatacombsTests.Level134_NeedsAbout47ShroudKillsPerLevel`.
- [x] O Arquiconde deixa ouro, item, 4 runas e um drop especial e volta em 300 s. Teste: `CatacombsTests.Monsters_FollowTheBandsOfTheDesign_AndTheBossIsAMapBoss` e `DropRulesTests.Boss_AlwaysDropsAnItem_AndItsSpecialDrop`.
- [ ] O cliente monta a cena das Catacumbas e os monstros com a tinta da §3.3 (captura em `production/qa/evidence/`).

## Open Questions and Follow-Up Work

1. ✅ **Itens do 120+**: armas da faixa do Ossário (nível de drop 140), que o Arquiconde sempre deixa, e o Anel do Ossário
   (`items-high-tier.md`). Antes o item de maior nível de drop era 80.
2. **Modelos próprios** dos monstros e do chefe (Blender), no lugar das tintas.
3. ✅ Portal para o Pico da Geada Eterna (mapa 7) no fundo do Salão do Trono (`map-frost-peak.md` §3.1).

## Version History

| Data | Autor | Mudança |
|---|---|---|
| 2026-12-02 | Claude | Proposta inicial (bloco autônomo) |
| 2026-12-02 | Claude | Portal do Pico da Geada Eterna no Salão do Trono |
| 2026-12-02 | Claude | Teto de dano dos comuns do 150+ (1,5 por segundo por nível) |
