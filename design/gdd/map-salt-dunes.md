# Dunas de Sal Rubro — Design Document

> **Proposta do Claude** (bloco autônomo de 2026-12-02, com a autorização de Alex Lima para aplicar as recomendações). Terceiro
> mapa do roteiro do sistema 27 (`maps-and-events.md` §3.9: faixa 200–250, id 8, portal no Pico). Os números seguem as mesmas
> fórmulas das Catacumbas e do Pico e podem ser ajustados por Alex sem mexer no resto.

---
**Status**: Designed (proposta; aguardando revisão de Alex)
**Author**: Claude
**Date**: 2026-12-02
**Implementation Status**: In Progress (épico `dunas-de-sal-rubro`)
**Systems**: sistema 27 (Mapas e eventos do roteiro) e 12 (Monstros e IA)
---

## Summary

Deserto aberto de areia avermelhada e crostas de sal, para heróis de nível 200 a 250. Quatro monstros novos em faixas de 12 níveis e
um chefe, o **Tirano de Sal Rubro**, no centro das ruínas do Templo de Sal, que volta a cada 5 minutos. Chega-se pelo portal atrás
do cume do Pico ou por `/warp DUNAS`.

> **Quick reference** — Layer: `Core` · Priority: `Full Vision` · Key deps: `Mapas e portais`, `Monstros e drops`, `Progressão`

## Overview

Depois do gelo do Pico, o roteiro muda de clima: calor, areia e sal. O mapa é aberto como o Pico, com a caçada indo do oeste
(mais fácil) para o leste (mais difícil), mas o chefe fica dentro de um templo quadrado com quatro passagens estreitas, em vez do anel
de rochas. A experiência rende no mesmo ritmo dos mapas anteriores (cerca de 45 abates por nível).

## Player Fantasy

Sair da nevasca para o sol vermelho das Dunas: areia que queima, colunas de sal brilhando, poços de sal que engolem quem pisa
errado. No leste, as muralhas quebradas do Templo de Sal e, lá dentro, o Tirano que reina sobre o deserto.

## Detailed Design

### 3.1 Mapa

- **Id** 8, nome "Dunas de Sal Rubro", tamanho 160 × 160, mapa aberto, sem área segura, nível mínimo **200**.
- `/warp DUNAS` por **900 000** de ouro. Morrer leva à vila, como em todo mapa.
- **Entrada**: portal atrás do cume do Pico (x 143, z 75), a 21 m da Rainha (aggro 12 m + raio 2 m), que leva à chegada no oeste das
  Dunas (22, 80). Portal de volta no oeste das Dunas (10, 80), que leva ao Pico (138, 75), também fora do aggro da Rainha.
- **Chão** aberto com obstáculos:
  - Poços de sal (raio 4 a 6 m): (60, 80), (34, 56), (34, 104), (90, 80), (110, 18), (110, 142).
  - Colunas de sal (raio 1,2 m): doze, entre os acampamentos.
  - **Templo de Sal**: quadrado de 24 m centrado em (132, 80), muralhas de 1,5 m de espessura. Cada lado tem dois trechos com uma
    passagem de 5 m no meio (oito trechos, quatro passagens). Os cantos são fechados.
- **Acampamentos**:

| Monstro | Centros | Raio | Quantos |
|---|---|---|---|
| Escorpião de Sal | (44, 40) e (44, 120) | 10 | 6 + 6 |
| Gigante de Sal | (76, 26) e (76, 134) | 9 | 5 + 5 |
| Nômade Ressequido | (100, 50) e (100, 110) | 9 | 6 + 6 |
| Vidente das Areias | (140, 40) e (140, 120) | 8 | 6 + 6 |
| Tirano de Sal Rubro | centro do templo (132, 80) | 2 | 1 |

### 3.2 Monstros

| Monstro | Id | Nv | HP | Dano | Defesa | Exp base (fórmula) | Renasce | Comportamento |
|---|---|---|---|---|---|---|---|---|
| Escorpião de Sal | 25 | 206 | 5 800 | 335–400 | 134 | 23 104 | 12 s | agressivo, rápido, ataca a cada 1,2 s |
| Gigante de Sal | 26 | 218 | 7 100 | 560–675 | 142 | 25 974 | 15 s | agressivo, lento, golpe de 2,6 m |
| Nômade Ressequido | 27 | 230 | 6 600 | 500–600 | 150 | 29 012 | 13 s | agressivo, corpo a corpo |
| Vidente das Areias | 28 | 242 | 6 800 | 525–635 | 158 | 32 218 | 13 s | agressiva, alcance de 2,4 m |
| **Tirano de Sal Rubro** | 57 | 248 | 490 000 | 660–800 | 235 | 33 976 | 300 s | chefe: aggro 12 m, golpe de 3,2 m |

- A faixa tem 50 níveis, então os monstros ficam a 12 níveis um do outro (em vez de 10).
- Experiência pela fórmula `BaseExpFor`, como nos mapas anteriores. O monstro não guarda número de experiência (o campo
  `Experience` saiu dos dados em 2026-12-02).
- O Tirano é como a Rainha: 2,2× de tamanho, ouro, item, **4 runas garantidas** e um drop especial: uma das 7 armas do
  Sal Rubro ou o Amuleto do Coração do Colosso (`items-high-tier.md` §3.1).
- Drops comuns: regras de `monsters-and-drops.md` §3.1 sem mudança.

### 3.3 Cliente

- Cena nova de deserto: dunas em ondas (só visual; o servidor é plano), areia avermelhada com crostas de sal claras, poços de sal
  com fundo escuro e brilho rosado, colunas de sal em cristal branco-rosado, pedras e troncos secos desbotados. Calor no ar
  (partículas de areia levadas pelo vento) e luz de sol baixo e quente.
- Templo de Sal: muralhas de arenito com o topo quebrado, piso de lajes no pátio e o trono do Tirano no centro.
- Monstros com tinta sobre modelos existentes: Escorpião = Aranha de Obsidiana vermelho-sal; Gigante = Golem de Basalto rosa-sal;
  Nômade = Carniçal Afogado cor de areia; Vidente = Bruxa do Junco vermelho-areia; Tirano = Arauto das Cinzas rubro e branco.
- Cores novas na paleta (`design/art/paleta.json`): portal das Dunas, `dunas_sal_rubro` e ambiente do mapa. Nada violeta nem dourado
  vivo.

## Formulas

As mesmas das Catacumbas (`map-catacombs.md` §Formulas), aplicadas aos níveis 206 a 248:

| Fórmula | Expressão | Exemplo |
|---|---|---|
| Exp por abate | `BaseExpFor(N) = (N+25)·N/3 + (N−64)·⌊N/4⌋`, × 1,0–1,5 | N = 230: 29 012 × 1,25 = 36 265; ExpToNext(230) = 1 621 420 → ≈ 44,7 abates |
| Vida | `≈ 7 200 + 120 × (N − 106)`; o Gigante tem +15% | N = 206: 19 200; N = 218: 20 640 × 1,15 = 23 736 → 23 700 |
| Dano | mínimo `≈ 225 + 3 × (N − 106)`, máximo `≈ mínimo × 1,2` | N = 242: 633 → 630–760 |
| Taxa de ataque | `≈ 5 × N − 10` | N = 206: 1 020 |
| Taxa de defesa | `≈ 1,35 × N` | N = 230: 311 |
| Chefe | vida `≈ 1,75 ×` a da Rainha | 490 000 |

Com a fórmula, um herói do nível do monstro precisa de 44 a 45 abates por nível em toda a faixa, o mesmo ritmo dos mapas anteriores.

## Edge Cases

- **Herói abaixo do 200 no portal do Pico**: recebe "Dunas de Sal Rubro exige nível 200." e fica no Pico. O `/warp DUNAS` dá o mesmo
  erro.
- **Chegar ao portal do Pico**: ele fica atrás do cume; o caminho passa por uma das oito passagens do anel ou contorna o anel por
  fora (um teste confere que há caminho a pé).
- **Tirano puxado para fora do templo**: volta com vida cheia ao passar do leash de 16 m, como todo chefe; as passagens de 5 m deixam
  ele sair.
- **Grupo fechando uma passagem**: há quatro; ninguém fecha todas.
- **Cliente antigo sem a cena**: cai na cena padrão; o servidor decide a colisão.

## Dependencies

| Sistema | Direção | Interface |
|---|---|---|
| Mapas e portais (13) | este depende | `MapDefinition`, `Obstacles`, `Boxes`, `Portal`, `/warp` |
| Monstros e IA (12) | este depende | `MonsterDefinition`, `SpawnGroup`, IA e A* |
| Drops e ouro (11) | este depende | regras de drop sem mudança; chefe com runas e drop especial |
| Progressão (4) | este depende | curva `Total(N)` para calibrar a experiência |
| Pico (mapa 7) | depende deste | ganha o portal atrás do cume |
| Pântano Lúgubre (mapa 9, `map-gloom-marsh.md`) | depende deste | portal atrás do Templo de Sal (152, 80), fora do aggro do Tirano |

> **Corte de 2026-12-02 (decisão de Alex: seguir a recomendação de `design/balance/ritmo-de-abates.md`).** A vida e a defesa desta tabela já são as cortadas: defesa ×0,7 e vida de ×0,6 (nível 98) a ×0,2 (nível 350), com transição do 66 ao 98. Chefes e monstros de evento não mudaram. Teste: `MonsterCurveTests`.

> **Teto de dano de 2026-12-02 (bloco 2, decisão do Claude com a autorização de Alex).** Do nível 150 em diante o dano médio por
> segundo de um comum fica em até 1,5 por nível (o ritmo das Catacumbas); o dano desta tabela já é o reduzido, e a fórmula de dano
> acima vale só até esse teto. Motivo e medições em `design/balance/ritmo-de-abates.md` (Teto de dano). Teste:
> `MonsterCurveTests.FieldCommonsFrom150_DealAtMostOneAndAHalfDamagePerSecondPerLevel`.

## Tuning Knobs

| Knob | Valor | Faixa segura | Afeta |
|---|---|---|---|
| `MinLevel` | 200 | 190–210 | quem entra |
| `WarpCost` | 900 000 | 600 000–2 000 000 | atalho e escoamento de ouro |
| Nível dos monstros | 206–248 | ±4 por monstro | experiência por abate e quem consegue caçar |
| HP e dano dos monstros | tabela §3.2 | ±20% | perigo e tempo por abate |
| Renascer do Tirano | 300 s | 180–900 s | disputa pelo chefe |
| Passagem do templo | 5 m | 3–8 m | gargalo da briga pelo chefe |

## Acceptance Criteria

- [x] O mapa 8 existe com os números da §3.1; todo acampamento se alcança a pé da chegada. Teste: `SaltDunesTests.Dunes_HaveTheNumbersOfTheDesign_AndEveryCampIsReachable`.
- [x] O templo tem 8 trechos de muralha, uma passagem livre no meio de cada lado e os cantos fechados. Teste: `SaltDunesTests.Temple_HasFourWalls_WithAPassageInTheMiddleOfEachSide`.
- [x] O portal atrás do cume do Pico leva às Dunas (nível 200+) e o do oeste das Dunas volta; os dois pontos ficam fora do aggro da
      Rainha e o portal se alcança a pé. `/warp DUNAS` custa 900 000. Teste: `SaltDunesTests.PeakPortal_NeedsLevel200_AndLeadsToTheDunes_AndBack` e `SaltDunesTests.PeakPortal_StaysOutOfTheQueenAggro_AndTheArrivalIsFree`, `SaltDunesTests.WarpDunas_Costs900k_AndNeedsLevel200`.
- [x] Os 4 monstros e o Tirano nascem nos lugares certos, com os números da §3.2. Teste: `SaltDunesTests.Monsters_FollowTheBandsOfTheDesign_AndTheTyrantIsAMapBoss`.
- [x] Um herói do nível do monstro (206, 230 ou 242) precisa de 40 a 55 abates para subir de nível (sem grupo e taxa 1). Teste: `SaltDunesTests.HeroOfTheMonsterLevel_NeedsAbout45KillsPerLevel`.
- [ ] O cliente monta a cena das Dunas e os monstros com a tinta da §3.3 (captura em `production/qa/evidence/`).

## Open Questions and Follow-Up Work

1. ✅ **Itens do 120+**: o Tirano deixa as armas da faixa do Sal Rubro (`items-high-tier.md`).
2. **Modelos próprios** dos monstros e do Tirano (Blender), no lugar das tintas.
3. ✅ Portal para o Pântano Lúgubre (mapa 9) atrás do Templo de Sal (`map-gloom-marsh.md` §3.1).

## Version History

| Data | Autor | Mudança |
|---|---|---|
| 2026-12-02 | Claude | Proposta inicial (bloco autônomo) |
| 2026-12-02 | Claude | Portal do Pântano Lúgubre atrás do Templo de Sal |
| 2026-12-02 | Claude | Teto de dano dos comuns do 150+ (1,5 por segundo por nível) |
