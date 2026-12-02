# Cidadela Partida — Design Document

> **Proposta do Claude** (bloco autônomo de 2026-12-02, com a autorização de Alex Lima para aplicar as recomendações). Último
> mapa do roteiro do sistema 27 (`maps-and-events.md` §3.9: faixa 300–400, id 10, portal no Pântano Lúgubre). Os números seguem as
> mesmas fórmulas dos mapas anteriores e podem ser ajustados por Alex sem mexer no resto.

---
**Status**: Designed (proposta; aguardando revisão de Alex)
**Author**: Claude
**Date**: 2026-12-02
**Implementation Status**: In Progress (épico `cidadela-partida`)
**Systems**: sistema 27 (Mapas e eventos do roteiro) e 12 (Monstros e IA)
---

## Summary

A última fortaleza do roteiro, partida ao meio e em ruínas, para heróis de nível 300 a 400. Masmorra de sete salões ligados por
corredores, cinco monstros novos a cada 20 níveis e o chefe final de mapa, o **Rei Partido**, que volta a cada 5 minutos. Chega-se
pelo portal no nordeste do Pântano Lúgubre ou por `/warp CIDADELA`. No 400, a experiência vira Ascensão (`progression.md`).

> **Quick reference** — Layer: `Core` · Priority: `Full Vision` · Key deps: `Mapas e portais`, `Monstros e drops`, `Progressão`

## Overview

A faixa 300–400 é a mais longa do jogo: a curva do MU cobra de 190 a 620 abates por nível com monstro do mesmo nível. Um mapa aberto
espalharia demais os poucos heróis dessa faixa; por isso a Cidadela volta a ser masmorra, como as Catacumbas: os salões concentram
os grupos e a briga de PK. A ordem é a da dificuldade: Praça (310) → Muralha Norte (330) e Quartel Sul (350) → Salão dos Juízes (370)
→ Santuário da Ruptura (388) → Trono (398).

## Player Fantasy

Atravessar a ponte para dentro da cidadela que um dia guardou o mundo e hoje está rachada ao meio, com brasa ainda viva nas fendas das
pedras. Cada salão é um pedaço do que ela foi: a praça, a muralha, o quartel, o tribunal, o santuário. No fundo, o Rei Partido
continua sentado no trono, esperando quem chegou ao fim do caminho.

## Detailed Design

### 3.1 Mapa

- **Id** 10, nome "Cidadela Partida", tamanho 180 × 180, sem área segura, nível mínimo **300**.
- `/warp CIDADELA` por **2 000 000** de ouro. Morrer leva à vila, como em todo mapa.
- **Entrada**: portal no nordeste do Pântano Lúgubre (x 152, z 155), longe da ilha do Afogador, que leva ao pátio de chegada (20, 85).
  Portal de volta no pátio (11, 85), que leva ao Pântano Lúgubre (146, 152).
- **Chão** (retângulos `Floors`, como as Catacumbas; os corredores entram 1 m nos salões):

| Trecho | Retângulo (x0, z0, x1, z1) | Monstros |
|---|---|---|
| Pátio de chegada | 8, 75 – 30, 95 | — |
| Ponte oeste | 29, 81 – 49, 89 | — |
| Praça Partida | 48, 62 – 80, 108 | Sentinela Partida × 7 |
| Corredor norte | 60, 107 – 68, 125 | — |
| Muralha Norte | 46, 124 – 82, 150 | Cão de Brasa Negra × 7 |
| Corredor sul | 60, 45 – 68, 63 | — |
| Quartel Sul | 46, 20 – 82, 46 | Colosso Rachado × 6 |
| Corredor leste | 79, 81 – 101, 89 | — |
| Salão dos Juízes | 100, 60 – 126, 110 | Juiz Sem Rosto × 6 |
| Corredor do santuário | 125, 81 – 137, 89 | — |
| Santuário da Ruptura | 136, 58 – 156, 112 | Arauto da Ruptura × 6 |
| Corredor do trono | 155, 81 – 163, 89 | — |
| Trono do Rei Partido | 162, 70 – 176, 100 | Rei Partido × 1 |

- Colunas partidas (obstáculos de raio 1,2 m) nos cantos da Praça, dos Juízes, do Santuário e do Trono.

### 3.2 Monstros

| Monstro | Id | Nv | HP | Dano | Defesa | Exp base (fórmula) | Renasce | Comportamento |
|---|---|---|---|---|---|---|---|---|
| Sentinela Partida | 33 | 310 | 7 200 | 675–810 | 202 | 53 559 | 12 s | agressiva, corpo a corpo |
| Cão de Brasa Negra | 34 | 330 | 7 300 | 540–645 | 215 | 60 862 | 12 s | agressivo, rápido, ataca a cada 1,2 s |
| Colosso Rachado | 35 | 350 | 8 400 | 950–1 145 | 228 | 68 632 | 15 s | agressivo, lento, golpe de 2,6 m |
| Juiz Sem Rosto | 36 | 370 | 7 800 | 805–965 | 241 | 76 869 | 13 s | agressivo, alcance de 2,4 m |
| Arauto da Ruptura | 37 | 388 | 8 200 | 845–1 015 | 253 | 84 843 | 13 s | agressivo, flutua |
| **Rei Partido** | 59 | 398 | 1 500 000 | 1 100–1 330 | 370 | 89 184 | 300 s | chefe: aggro 12 m, golpe de 3,2 m |

- A faixa tem 100 níveis; os monstros ficam a cerca de 20 níveis um do outro.
- Experiência pela fórmula `BaseExpFor`; o monstro não guarda número de experiência.
- O Rei é como os chefes anteriores: 2,3× de tamanho, ouro, item, **4 runas garantidas** e um drop especial: uma das 7 armas da
  Cidadela Partida ou o Selo do Rei Partido (`items-high-tier.md` §3.1).
- Drops comuns: regras de `monsters-and-drops.md` §3.1 sem mudança.

### 3.3 Cliente

- Cena de masmorra igual à das Catacumbas (lajes, paredes nas bordas, colunas), com outra paleta: pedra cinza-escura, basalto e
  brasa viva nas rachaduras (laranja do Kezor, nada violeta nem dourado vivo).
- Colunas partidas em alturas diferentes, com uma racha de brasa; pilhas de entulho junto das paredes; tochas de brasa como luzes
  locais; trono de basalto com uma gema de brasa.
- Monstros com tinta sobre modelos existentes: Sentinela = Sentinela de Vidro cinza de pedra; Cão = Lobo Cinzento preto e brasa;
  Colosso = Golem de Basalto com brasa; Juiz = Ossada Errante cinza-cinza; Arauto = Espectro Vítreo cor de brasa; Rei = Soberano de
  Vidro Negro cinza e brasa.
- Cores novas na paleta (`design/art/paleta.json`): portal da Cidadela, `cidadela_partida` e ambiente do mapa.

## Formulas

As mesmas das Catacumbas (`map-catacombs.md` §Formulas), aplicadas aos níveis 310 a 398, com a curva de nível completa do MU:

| Fórmula | Expressão | Exemplo |
|---|---|---|
| Exp por abate | `BaseExpFor(N) = (N+25)·N/3 + (N−64)·⌊N/4⌋`, × 1,0–1,5 | N = 350: 68 632 × 1,25 = 85 790 |
| Exp para subir | `Total(N) = 10·(N+8)·(N−1)²` + `1000·(N−247)·(N−256)²` se N > 256 | ExpToNext(350) ≈ 32,3 M → ≈ 376 abates |
| Vida | `≈ 7 200 + 120 × (N − 106)`; o Colosso tem +15% | N = 310: 31 680 → 31 700 |
| Dano | mínimo `≈ 225 + 3 × (N − 106)`, máximo `≈ mínimo × 1,2` | N = 370: 1 017 → 1 017–1 220 |
| Taxa de ataque / defesa | `≈ 5 × N − 10` / `≈ 1,35 × N` | N = 330: 1 640 / 446 |
| Chefe | vida `≈ 1,75 ×` a do Afogador | 1 500 000 |

**Abates por nível com monstro do mesmo nível** (sem grupo, taxa 1): 310 → 192; 330 → 280; 350 → 376; 370 → 474; 388 → 562;
398 → 613. O bônus de grupo e a taxa do servidor dividem esses números; a ideia do MU é que o 300–400 leve meses.

## Edge Cases

- **Herói abaixo do 300 no portal do Pântano Lúgubre**: recebe "Cidadela Partida exige nível 300." e fica no Pântano. O
  `/warp CIDADELA` dá o mesmo erro.
- **Herói no 400**: continua caçando; a experiência vira Ascensão (`progression.md`), então a Cidadela segue útil depois do teto.
- **Ninguém mata o Rei**: ele não some; volta com vida cheia se sair do Trono (leash de 16 m).
- **Mapa sem a cena no cliente antigo**: cai na cena padrão; o servidor decide a colisão.

## Dependencies

| Sistema | Direção | Interface |
|---|---|---|
| Mapas e portais (13) | este depende | `MapDefinition`, `Floors`, `Portal`, `/warp` |
| Monstros e IA (12) | este depende | `MonsterDefinition`, `SpawnGroup`, IA e A* |
| Drops e ouro (11) | este depende | regras de drop sem mudança; chefe com runas e drop especial |
| Progressão (4) | este depende | curva `Total(N)` com a parcela do 256+; Ascensão no 400 |
| Pântano Lúgubre (mapa 9) | depende deste | ganha o portal no nordeste |

> **Corte de 2026-12-02 (decisão de Alex: seguir a recomendação de `design/balance/ritmo-de-abates.md`).** A vida e a defesa desta tabela já são as cortadas: defesa ×0,7 e vida de ×0,6 (nível 98) a ×0,2 (nível 350), com transição do 66 ao 98. Chefes e monstros de evento não mudaram. Teste: `MonsterCurveTests`.

> **Teto de dano de 2026-12-02 (bloco 2, decisão do Claude com a autorização de Alex).** Do nível 150 em diante o dano médio por
> segundo de um comum fica em até 1,5 por nível (o ritmo das Catacumbas); o dano desta tabela já é o reduzido, e a fórmula de dano
> acima vale só até esse teto. Motivo e medições em `design/balance/ritmo-de-abates.md` (Teto de dano). Teste:
> `MonsterCurveTests.FieldCommonsFrom150_DealAtMostOneAndAHalfDamagePerSecondPerLevel`.

## Tuning Knobs

| Knob | Valor | Faixa segura | Afeta |
|---|---|---|---|
| `MinLevel` | 300 | 290–310 | quem entra |
| `WarpCost` | 2 000 000 | 1 500 000–5 000 000 | atalho e escoamento de ouro |
| Nível dos monstros | 310–398 | ±5 por monstro | experiência por abate e quem consegue caçar |
| HP e dano dos monstros | tabela §3.2 | ±20% | perigo e tempo por abate |
| Renascer do Rei | 300 s | 180–900 s | disputa pelo chefe |
| Contagem por salão | 6–7 | 4–9 | densidade e disputa |

## Acceptance Criteria

- [x] O mapa 10 existe com os retângulos da §3.1; um herói só anda dentro deles e alcança todos os salões a pé. Teste: `BrokenCitadelTests.Citadel_IsADungeon_WithEveryHallReachableFromTheCourtyard`.
- [x] O portal no nordeste do Pântano Lúgubre leva ao pátio (nível 300+) e o portal do pátio volta; os dois ficam longe da ilha do
      Afogador e o portal se alcança a pé. `/warp CIDADELA` custa 2 000 000. Teste: `BrokenCitadelTests.MarshPortal_NeedsLevel300_AndLeadsToTheCourtyard_AndBack` e `BrokenCitadelTests.MarshPortal_StaysAwayFromTheIsle_AndIsReachable`, `BrokenCitadelTests.WarpCidadela_Costs2M_AndNeedsLevel300`.
- [x] Os 5 monstros e o Rei nascem nos salões certos, com os números da §3.2. Teste: `BrokenCitadelTests.Monsters_FollowTheBandsOfTheDesign_AndTheKingIsAMapBoss`.
- [x] Abates por nível com monstro do mesmo nível: 310 entre 180 e 200; 350 entre 360 e 390; 388 entre 545 e 580. Teste: `BrokenCitadelTests.HeroOfTheMonsterLevel_KillsPerLevel_FollowTheMuCurve`.
- [x] A corrente do roteiro fecha: Escarpa → Catacumbas → Pico → Dunas → Lúgubre → Cidadela, com ida e volta e o nível de cada mapa. Teste: `BrokenCitadelTests.Roadmap_EveryMapLeadsToTheNext_FromTheValeToTheCitadel`.
- [ ] O cliente monta a cena da Cidadela e os monstros com a tinta da §3.3 (captura em `production/qa/evidence/`).

## Open Questions and Follow-Up Work

1. **Ritmo do 300–400**: é o do MU (meses de caça). Se Alex quiser acelerar, o lugar é a taxa do servidor ou um bônus de exp do mapa.
2. ✅ **Itens do 120+**: o Rei Partido deixa as armas da Cidadela Partida e o Selo (`items-high-tier.md`).
3. **Modelos próprios** dos monstros e do Rei (Blender), no lugar das tintas.
4. ✅ Os eventos planejados têm os seus GDDs: `event-vigil.md` e `event-arena.md`.

## Version History

| Data | Autor | Mudança |
|---|---|---|
| 2026-12-02 | Claude | Proposta inicial (bloco autônomo) |
| 2026-12-02 | Claude | Teto de dano dos comuns do 150+ (1,5 por segundo por nível) |
