# Pântano Lúgubre — Design Document

> **Proposta do Claude** (bloco autônomo de 2026-12-02, com a autorização de Alex Lima para aplicar as recomendações). Quarto
> mapa do roteiro do sistema 27 (`maps-and-events.md` §3.9: faixa 250–300, id 9, portal nas Dunas). Os números seguem as mesmas
> fórmulas dos mapas anteriores e podem ser ajustados por Alex sem mexer no resto.

---
**Status**: Designed (proposta; aguardando revisão de Alex)
**Author**: Claude
**Date**: 2026-12-02
**Implementation Status**: In Progress (épico `pantano-lugubre`)
**Systems**: sistema 27 (Mapas e eventos do roteiro) e 12 (Monstros e IA)
---

## Summary

Brejo escuro e aberto, cheio de poças fundas, névoa fria e luzes-fátuas, para heróis de nível 250 a 300. Quatro monstros novos e um
chefe, o **Afogador Ancestral**, numa ilha no leste cercada por um anel de poças com só duas passagens. Chega-se pelo portal atrás
do Templo de Sal das Dunas ou por `/warp LUGUBRE`.

> **Quick reference** — Layer: `Core` · Priority: `Full Vision` · Key deps: `Mapas e portais`, `Monstros e drops`, `Progressão`

## Overview

É o primeiro mapa depois do nível 256, onde a curva do MU (`progression.md`) começa a cobrar mais experiência por nível. O mapa não
muda essa regra: a experiência por abate segue a mesma fórmula, então cada nível passa a pedir mais abates (de cerca de 44 no 256
para cerca de 144 no 298). O Pântano Lúgubre é o lugar dessa virada: monstros mais fortes e a ilha do chefe com só dois caminhos de
terra firme, onde a briga de PK por passagem fica mais dura que no Templo de Sal (quatro passagens) e no Pico (oito).

## Player Fantasy

Deixar o sol das Dunas e afundar no frio do Pântano Lúgubre: água parada e preta, árvores mortas, luzes-fátuas que somem quando
alguém chega perto, e gemidos que vêm da ilha onde o Afogador Ancestral puxa os incautos para o fundo.

## Detailed Design

### 3.1 Mapa

- **Id** 9, nome "Pântano Lúgubre", tamanho 170 × 170, mapa aberto, sem área segura, nível mínimo **250**.
- `/warp LUGUBRE` por **1 400 000** de ouro. Morrer leva à vila, como em todo mapa.
- **Entrada**: portal atrás do Templo de Sal das Dunas (x 152, z 80), a 20 m do Tirano (aggro 12 m + raio 2 m), que leva à chegada
  no oeste do Pântano (22, 85). Portal de volta no oeste do Pântano (10, 85), que leva às Dunas (150, 86), também fora do aggro.
- **Chão** aberto com poças fundas (o passo para nelas, como no Pântano de Turfa Negra):
  - Poças do brejo (raio 4 a 6,5 m): (60, 85), (34, 62), (34, 108), (88, 85), (62, 20), (62, 150), (118, 25), (118, 145),
    (90, 60), (90, 110).
  - **Anel da ilha**: dez poças de raio 4,5 m a 15 m da ilha (145, 85), uma a cada 30°, menos em 90° (norte) e 180° (oeste). Entre
    duas poças vizinhas o anel é fechado; as duas passagens têm cerca de 6 m.
- **Acampamentos**:

| Monstro | Centros | Raio | Quantos |
|---|---|---|---|
| Sanguessuga Lúgubre | (44, 45) e (44, 125) | 9 | 6 + 6 |
| Ogro do Lodo | (78, 30) e (78, 140) | 9 | 5 + 5 |
| Lamentadora | (104, 58) e (104, 112) | 9 | 6 + 6 |
| Guardião Afogado | (140, 40) e (140, 130) | 8 | 6 + 6 |
| Afogador Ancestral | ilha (145, 85) | 2 | 1 |

### 3.2 Monstros

| Monstro | Id | Nv | HP | Dano | Defesa | Exp base (fórmula) | Renasce | Comportamento |
|---|---|---|---|---|---|---|---|---|
| Sanguessuga Lúgubre | 29 | 256 | 6 900 | 415–500 | 167 | 36 267 | 12 s | agressiva, rápida, ataca a cada 1,2 s |
| Ogro do Lodo | 30 | 268 | 8 000 | 710–855 | 174 | 39 843 | 15 s | agressivo, lento, golpe de 2,6 m |
| Lamentadora | 31 | 280 | 7 000 | 610–730 | 182 | 43 587 | 13 s | agressiva, flutua, alcance de 2,4 m |
| Guardião Afogado | 32 | 292 | 7 100 | 635–760 | 190 | 47 499 | 13 s | agressivo, corpo a corpo |
| **Afogador Ancestral** | 58 | 298 | 860 000 | 800–970 | 280 | 49 401 | 300 s | chefe: aggro 12 m, golpe de 3,2 m |

- Experiência pela fórmula `BaseExpFor`; o monstro não guarda número de experiência.
- O Afogador é como o Tirano: 2,2× de tamanho, ouro, item, **4 runas garantidas** e um drop especial: uma das 7 armas da
  faixa do Pântano Lúgubre (nível 260, desde 2026-12-02; antes eram as do Sal Rubro) ou o Amuleto do Coração do Colosso
  (`items-high-tier.md` §3.1). A Sanguessuga e os comuns seguintes também soltam essa faixa pela regra geral.
- Drops comuns: regras de `monsters-and-drops.md` §3.1 sem mudança.

### 3.3 Cliente

- Cena do Pântano de Turfa Negra com outra paleta: água preta-azulada, margem de lodo escuro, juncos cinzentos, mais árvores mortas,
  luzes-fátuas verde-frias flutuando (pontos de brilho) e névoa baixa e fria.
- Ilha do Afogador: chão de pedra afundada, um anel de pilares quebrados e um altar de pedra com brilho verde-frio no centro.
- Monstros com tinta sobre modelos existentes: Sanguessuga = Rastejante da Turfa cinza-esverdeado; Ogro = Carniçal Afogado cor de
  lodo; Lamentadora = Espectro Vítreo verde-pálido; Guardião = Sentinela de Vidro ferrugem e musgo; Afogador = Soberano de Vidro
  Negro preto-esverdeado. Nada violeta nem dourado vivo.
- Cores novas na paleta (`design/art/paleta.json`): portal do Pântano Lúgubre, `pantano_lugubre` e ambiente do mapa.

## Formulas

As mesmas das Catacumbas (`map-catacombs.md` §Formulas), aplicadas aos níveis 256 a 298, com a curva de nível completa do MU:

| Fórmula | Expressão | Exemplo |
|---|---|---|
| Exp por abate | `BaseExpFor(N) = (N+25)·N/3 + (N−64)·⌊N/4⌋`, × 1,0–1,5 | N = 280: 43 587 × 1,25 = 54 484 |
| Exp para subir | `Total(N) = 10·(N+8)·(N−1)²` + `1000·(N−247)·(N−256)²` se N > 256 | ExpToNext(280) = 4 635 920 → ≈ 85 abates |
| Vida | `≈ 7 200 + 120 × (N − 106)`; o Ogro tem +15% | N = 268: 26 640 × 1,15 = 30 636 → 30 600 |
| Dano | mínimo `≈ 225 + 3 × (N − 106)`, máximo `≈ mínimo × 1,2` | N = 292: 783 → 785–940 |
| Taxa de ataque / defesa | `≈ 5 × N − 10` / `≈ 1,35 × N` | N = 256: 1 270 / 346 |
| Chefe | vida `≈ 1,75 ×` a do Tirano | 860 000 |

**Abates por nível com monstro do mesmo nível** (sem grupo, taxa 1): 256 → 44; 262 → 49; 268 → 58; 274 → 70; 280 → 85;
286 → 103; 292 → 122; 298 → 144. O bônus de grupo e a taxa do servidor dividem esses números.

## Edge Cases

- **Herói abaixo do 250 no portal das Dunas**: recebe "Pântano Lúgubre exige nível 250." e fica nas Dunas. O `/warp LUGUBRE` dá o
  mesmo erro.
- **Chegar ao portal das Dunas**: ele fica atrás do templo; o caminho contorna as muralhas por fora (um teste confere).
- **Passagens da ilha fechadas por um grupo**: há duas; um grupo grande pode fechar as duas. É a disputa pensada para este mapa.
- **Afogador puxado para fora da ilha**: volta com vida cheia ao passar do leash de 16 m.
- **Cliente antigo sem a cena**: cai na cena padrão; o servidor decide a colisão.

## Dependencies

| Sistema | Direção | Interface |
|---|---|---|
| Mapas e portais (13) | este depende | `MapDefinition`, `Obstacles`, `Portal`, `/warp` |
| Monstros e IA (12) | este depende | `MonsterDefinition`, `SpawnGroup`, IA e A* |
| Drops e ouro (11) | este depende | regras de drop sem mudança; chefe com runas e drop especial |
| Progressão (4) | este depende | curva `Total(N)` com a parcela do 256+ |
| Dunas (mapa 8) | depende deste | ganha o portal atrás do Templo de Sal |
| Cidadela Partida (mapa 10, `map-broken-citadel.md`) | depende deste | portal no nordeste (152, 155), longe da ilha |

> **Corte de 2026-12-02 (decisão de Alex: seguir a recomendação de `design/balance/ritmo-de-abates.md`).** A vida e a defesa desta tabela já são as cortadas: defesa ×0,7 e vida de ×0,6 (nível 98) a ×0,2 (nível 350), com transição do 66 ao 98. Chefes e monstros de evento não mudaram. Teste: `MonsterCurveTests`.

> **Teto de dano de 2026-12-02 (bloco 2, decisão do Claude com a autorização de Alex).** Do nível 150 em diante o dano médio por
> segundo de um comum fica em até 1,5 por nível (o ritmo das Catacumbas); o dano desta tabela já é o reduzido, e a fórmula de dano
> acima vale só até esse teto. Motivo e medições em `design/balance/ritmo-de-abates.md` (Teto de dano). Teste:
> `MonsterCurveTests.FieldCommonsFrom150_DealAtMostOneAndAHalfDamagePerSecondPerLevel`.

## Tuning Knobs

| Knob | Valor | Faixa segura | Afeta |
|---|---|---|---|
| `MinLevel` | 250 | 240–260 | quem entra |
| `WarpCost` | 1 400 000 | 900 000–3 000 000 | atalho e escoamento de ouro |
| Nível dos monstros | 256–298 | ±4 por monstro | experiência por abate e quem consegue caçar |
| HP e dano dos monstros | tabela §3.2 | ±20% | perigo e tempo por abate |
| Renascer do Afogador | 300 s | 180–900 s | disputa pelo chefe |
| Passagens da ilha | 2 (norte e oeste) | 1–4 | gargalo da briga pelo chefe |

## Acceptance Criteria

- [x] O mapa 9 existe com os números da §3.1; todo acampamento se alcança a pé da chegada. Teste: `GloomMarshTests.Marsh_HasTheNumbersOfTheDesign_AndEveryCampIsReachable`.
- [x] O anel da ilha tem 10 poças, é fechado entre poças vizinhas e livre só no meio das passagens norte e oeste. Teste: `GloomMarshTests.IsleRing_IsClosed_ExceptAtTheTwoPassages`.
- [x] O portal atrás do templo das Dunas leva ao Pântano (nível 250+) e o do oeste volta; os dois pontos ficam fora do aggro do
      Tirano e o portal se alcança a pé. `/warp LUGUBRE` custa 1 400 000. Teste: `GloomMarshTests.DunesPortal_NeedsLevel250_AndLeadsToTheMarsh_AndBack` e `GloomMarshTests.DunesPortal_StaysOutOfTheTyrantAggro_AndIsReachable`, `GloomMarshTests.WarpLugubre_Costs1400k_AndNeedsLevel250`.
- [x] Os 4 monstros e o Afogador nascem nos lugares certos, com os números da §3.2. Teste: `GloomMarshTests.Monsters_FollowTheBandsOfTheDesign_AndTheDrownerIsAMapBoss`.
- [x] Abates por nível com monstro do mesmo nível: 256 entre 40 e 55; 280 entre 80 e 90; 292 entre 115 e 130 (curva do MU). Teste: `GloomMarshTests.HeroOfTheMonsterLevel_KillsPerLevel_FollowTheMuCurve`.
- [ ] O cliente monta a cena do Pântano Lúgubre e os monstros com a tinta da §3.3 (captura em `production/qa/evidence/`).

## Open Questions and Follow-Up Work

1. **Ritmo depois do 256**: a curva do MU deixa cada nível do 256 ao 300 de 1× a 3× mais lento. É o MU de propósito; se Alex quiser
   suavizar, o lugar é a taxa do servidor ou um bônus de exp do mapa, não a fórmula.
2. ✅ **Itens do 120+**: o Afogador deixa as armas da faixa do Pântano Lúgubre (nível 260, desde 2026-12-02; `items-high-tier.md`).
3. **Modelos próprios** dos monstros e do Afogador (Blender), no lugar das tintas.
4. ✅ Portal para a Cidadela Partida (mapa 10) no nordeste (`map-broken-citadel.md` §3.1).

## Version History

| Data | Autor | Mudança |
|---|---|---|
| 2026-12-02 | Claude | Proposta inicial (bloco autônomo) |
| 2026-12-02 | Claude | Portal da Cidadela Partida no nordeste |
| 2026-12-02 | Claude | Teto de dano dos comuns do 150+ (1,5 por segundo por nível) |
| 2026-12-02 | Claude | Faixa de armas do Pântano Lúgubre (nível 260) no drop do Afogador |
