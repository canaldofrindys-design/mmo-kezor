# Progressão: nível, renascimento e Ascensão — Design Document

> **Decisão de 2026-12-10: classe única.** O jogo recomeça só com o **Guardião Rúnico**. Arcanista do Véu, Patrulheiro
> Selvagem, Lâmina Arcana, Comandante do Estandarte, Invocadora de Ecos e Punho de Brasa saíram do código com as skills,
> conjuntos, armas, asas de classe, profissões e ramos da Ascensão. O que este documento diz dessas classes fica como
> histórico e não vale para o jogo atual (`docs/DESIGN.md`, seção "Classe: só o Guardião Rúnico").

> **Reverse-documented from implementation** — gerado por `/reverse-document` a partir de `Assets/Scripts/Core/Characters`,
> `Assets/Scripts/Core/Server/GameServer.cs` e `Party.cs` em 2026-11-29, no commit `3281ff2`.
> Isto registra o que o código **faz**. O que está marcado `INTENT UNKNOWN` foi inferido e não confirmado pelo autor.
> Onde este documento e o código discordarem, não assuma que o documento é o requisito.

---
**Status**: Approved (design review lean, 2026-11-29; reverse-documented)
**Source**: `Assets/Scripts/Core/Characters/{Character,CharacterClass,Ascension}.cs`, `Assets/Scripts/Core/Server/{GameServer,Party,Ranking}.cs`
**Date**: 2026-11-29
**Verified By**: Alex Lima (pilar "progressão longa e grind recompensador"; regras do MU)
**Implementation Status**: Fully implemented (taxa de servidor configurável)
---

## Summary

O herói sobe até o nível 400 pela tabela de experiência do MU, renasce até 50 vezes (regra comum de servidores privados
do MU) e, no nível 400 depois do último renascimento (R = 50), ganha a Árvore da Ascensão: 200 níveis permanentes com
três ramos por classe (decidido em 2026-11-29; o código ainda libera no primeiro 400).
É o pilar "progressão longa e grind recompensador".

---

## 1. Overview

**Purpose**: manter o jogador caçando por muito tempo, com marcos claros (nível, renascimento, nó da Ascensão, ranking).

**Scope**: experiência por monstro, tabela de níveis, pontos de atributo, divisão em grupo, renascimento, Ascensão, pontuação de ranking.
Fora: fórmulas de atributo por classe (ver `classes-and-attributes.md` §4).

**Design Intent** (clarified):
- Tabela e experiência por monstro iguais às do MU, com taxa do servidor 1x por padrão (`ExperienceRate`).
- Renascimento: não existe no MU oficial; o modelo segue os servidores privados (nível 400, ouro, volta ao 1 com pontos bônus).
- Ascensão: sistema próprio do Kezor. **Não** substitui as skills de mestre do MU, que entram depois (decidido por Alex Lima em 2026-11-29).

---

## 2. Player Fantasy

Ver o herói renascer cada vez mais forte e carregar para sempre o que conquistou na Ascensão. `[inferred — confirm]`

---

## 3. Detailed Design

### 3.1 Core Mechanics

**Experiência e nível**:
- Experiência total para o nível N: `10·(N+8)·(N−1)²`, e do 256 em diante soma `1000·(N−247)·(N−256)²`. Máx. 400.
- O herói guarda a experiência dentro do nível (`ExpToNext = Total(N+1) − Total(N)`).
- Pontos por nível: 5 (Guardião, Arcanista, Patrulheiro, Invocadora) ou 7 (Lâmina, Comandante, Punho). Atributo máx. 32 767.

**Experiência por monstro** (`GameServer.BaseExpFor`):
- `(NvM + 25)·NvM / 3`; se o herói passa o monstro em mais de 10 níveis, × `(NvM + 10)/Nv`; monstro 65+ soma `(NvM − 64)·(NvM/4)`.
- O servidor sorteia de 100% a 150% e aplica a taxa do servidor.

**Grupo** (`Party.ExpPercent`, até 5 membros no raio de 25 u):
- A base usa a média de nível do grupo e é multiplicada pelo bônus: comum 2/3/4/5 = 160/180/200/220%; todas as classes
  diferentes (3+) = 230/270/300%. Depois é dividida por nível entre os membros.

**Renascimento** (`Character.TryRebirth`): no nível 400, custa `1 000 000 × (renascimentos + 1)` de ouro; volta ao nível 1
com os atributos base da classe e `500 × renascimentos` pontos livres. Máx. 50.

**Árvore da Ascensão** (`AscensionTree`, `Ascension`):
- Libera só no 400 com R = 50 (decisão abaixo, no código desde 2026-12-02: `Character.AtMaxLevelWithoutGain`,
  `AscensionTree.UnlockRebirths`). No 400, toda a experiência de abates vira Ascensão. Permanente.
- Abaixo do 400 a Ascensão não recebe experiência.
- Próximo nível = `50 M + 5 M × nível atual`. Máx. 200. 1 ponto por nível.
- 3 ramos por classe (Bastião, Fúria e o ramo da classe), cada um com 15 nós em 5 linhas × 3 colunas; ranks 5 (última linha 3).
- Cada nó pede o de cima; a linha N pede 5·N pontos gastos no ramo. 45 nós e 207 ranks por classe.
- Reset: `max(1 M, 500 mil × pontos gastos)` de ouro.

**Ranking**: pontuação = `400 × renascimentos + nível + 100 × nível de Ascensão` (desempate pela experiência); geral, por classe e de guildas.

**Decisões da revisão cruzada (Alex Lima aprovou as recomendações em 2026-11-29; no código desde 2026-12-02, menos o que diz "congelados"):**
- **Objetivo do fim de jogo:** o Renascimento vem primeiro. O herói renasce até o máximo (50). A Ascensão é a etapa
  seguinte: libera só no nível 400 **depois do último renascimento** (R = 50), não mais no primeiro 400. Assim, os dois
  sistemas deixam de disputar a mesma experiência.
- **No 400 com R < 50** (design-review 2026-11-29, segue o MU, que para a experiência no nível máximo): a experiência
  de abates não acumula. O herói vê "nível máximo: renasça para continuar" e precisa renascer para voltar a ganhar.
- **Heróis que já têm Ascensão:** mantêm o que já ganharam (níveis, pontos e nós), mas só voltam a ganhar experiência de
  Ascensão quando chegarem a R = 50 no nível 400.
- **Ranking:** a pontuação passa a ser `400 × R + nível + 100 × nível de Ascensão`. Com R = 50 e Ascensão 200, isso dá
  20 400 + 20 000. O dono da fórmula é `social-economy.md` §3.4.
- **Nada acima do 120 é ajustado agora:** curva de experiência, taxa do servidor e drops acima do nível 120 ficam
  congelados até os mapas do roteiro (`maps-and-events.md` §3.9) terem GDD, com monstros, drops e uma meta de horas por faixa.

### 3.2 State and Data

- `Character`: Level, Experience, Rebirths, FreePoints, Stats, Ascension.
- `Ascension`: Unlocked, Level, Exp, Points, Ranks (nó → rank).

**Persistence**: tudo acima é salvo no personagem.

### 3.3 Integration Points

**Dependencies**: combate (abates), classes (pontos por nível, atributos base).
**Dependents**: grupo (divisão de experiência, `party-and-pk.md`), requisitos de skill e item, ranking, bônus da Ascensão em combate (vida %, defesa, dano %, crítico, vigor, escudo, velocidade, vida por abate, magia).
**API Surface**: `Character.TotalExpForLevel`, `Character.ExpToNext`, `Character.GainExperience`, `Character.TryRebirth`, `Character.RebirthGoldCost`,
`GameServer.BaseExpFor`, `Party.ExpPercent`, `AscensionTree.ExpToNext`, `AscensionTree.ResetCost`.

---

## 4. Formulas

| Formula | Expression | Purpose | Verified? |
|---------|-----------|---------|-----------|
| Exp total | `10·(N+8)·(N−1)²` (+ `1000·(N−247)·(N−256)²` se N > 256) | curva de nível | ✅ MU |
| Exp por monstro | `(M+25)·M/3`, × `(M+10)/Nv` se Nv > M+10, + `(M−64)·(M/4)` se M ≥ 65; × 100–150% | ganho | ✅ MU |
| Bônus de grupo | 160/180/200/220%; classes diferentes 230/270/300% | grupo | ⚠️ tabela do MU clássico; o OpenMU troca por `1,05^(n−1)` configurável (`PartyExperienceBonus`, lido em 2026-12-02), então não serve de conferência. Fica a tabela clássica |
| Custo de renascimento | `1 M × (R + 1)` | sumidouro de ouro | Kezor (servidor privado) |
| Pontos do renascimento | `500 × R` | | Kezor |
| Exp da Ascensão | `50 M + 5 M × nível` | curva própria | Kezor |
| Reset da Ascensão | `max(1 M, 500 k × gastos)` | | Kezor |
| Ranking | `400 × R + nível + 100 × nível de Ascensão` (dono: `social-economy.md` §3.4) | | Kezor (decidido e no código desde 2026-12-02) |

**Clarifications**:
- `docs/DESIGN.md` ainda descreve o grupo como "+15% por membro no raio de 25 u". O código usa a tabela do MU acima. Este documento segue o código.

---

## 5. Edge Cases

**Handled in Code**:
- ✅ No 400 a experiência zera e vai toda para a Ascensão.
- ✅ Renascimento bloqueado abaixo do 400, no limite de 50 ou sem ouro.
- ✅ Heróis salvos mantêm os atributos; a tabela nova vale dali em diante (pode subir de nível no próximo abate).
- ✅ Requisitos de skill reavaliados após renascimento.

**Unclear**:
- ✅ Ranking: a Ascensão conta com peso 100 por nível (decidido na revisão cruzada de 2026-11-29; no código desde 2026-12-02).

---

## 6. Dependencies

**Design**: combat-and-skills.md, classes-and-attributes.md.
**Depended on by**: party-and-pk.md (experiência do grupo), items-and-forge.md (requisitos), social-economy.md (ranking), combat-and-skills.md (bônus da Ascensão).
**Content**: janela da Ascensão (tecla A), dica da barra de experiência na HUD.

---

## 7. Tuning Knobs

| Parameter | Current Value | Rationale | Needs Tuning? |
|-----------|--------------|-----------|---------------|
| `MaxLevel` | 400 | MU | ❌ |
| `MaxRebirths` | 50 | servidor privado | ⚠️ |
| `RebirthBonusPoints` | 500 | servidor privado | ⚠️ |
| `ExperienceRate` (servidor) | 1x | MU oficial | ⚠️ por servidor |
| `AscensionTree.MaxLevel` | 200 | Kezor | ⚠️ |
| Raio do grupo | 25 u | | ❌ |

**Recommended Balance Pass**:
- `/balance-check` no tempo esperado até o 400 com taxa 1x, por faixa de mapa.

---

## 8. Acceptance Criteria

**What Exists**:
- ✅ Tabela do MU, experiência por monstro, grupo, renascimento, Ascensão e ranking, cobertos por `CharacterTests`, `AscensionTests`, `MuMechanicsTests`, `RankingWarTests`.

**What's Missing**:
- ❌ Skills de mestre do MU (decidido: entram, além da Ascensão). Proposta em `master-skills.md` (Maestria de skills: 1 ponto por
  nível de Ascensão, ranks por skill).
- ✅ Nível de Ascensão na pontuação do ranking (`RankingEntry.Score`, 2026-12-02).

**Critérios testáveis** (design-review 2026-11-29; cada um vira um teste de EditMode):
- [x] Experiência total do nível 2 = 10·10·1 = 100; do nível 300 inclui a parcela `1000·(N−247)·(N−256)²`.
- [x] Monstro nível 10 dá `(35·10)/3` = 116 de base; com o herói nível 30 (passa em mais de 10), × 20/30.
- [x] O sorteio final fica entre 100% e 150% da base, × a taxa do servidor (`MuMechanicsTests.MonsterExperienceUsesTheMuFormula`, `ServerExperienceRateMultiplies`).
- [x] Grupo de 3 com classes comuns aplica 180%; grupo de 3 com 3 classes diferentes aplica 230%.
- [x] Renascer no 400 com R = 0 custa 1 000 000 e deixa o herói no nível 1 com os atributos base e 500 × R pontos livres (R já somado).
- [x] Renascer é recusado abaixo do 400, com R = 50 ou sem ouro, e nada muda (`AscensionTests.Rebirth_IsRefused...`).
- [x] No 400 com R < 50, abates não dão experiência nem Ascensão (`AscensionTests.At400BeforeTheLastRebirth_...`).
- [x] No 400 com R = 50, a experiência de abates vai para a Ascensão; o próximo nível custa 50 M + 5 M × nível (`AscensionTests.UnlocksAtLevel400WithTheLastRebirth_...`).
- [x] Renascer não muda o nível, os pontos nem os nós da Ascensão (`AscensionTests.Rebirth_KeepsAscension...`).
- [x] A pontuação do ranking é `400 × R + nível + 100 × nível de Ascensão`.

**Definition of Done**:
- [x] Bônus de grupo conferido com o OpenMU (2026-12-02: o OpenMU usa `1,05^(n−1)` configurável; fica a tabela clássica, ver Tuning).
- [x] `docs/DESIGN.md` atualizado (grupo).

---

## Open Questions and Follow-Up Work

1. ~~Ascensão vs. skills de mestre~~: **decidido**, não substitui (decidido por Alex Lima em 2026-11-29).
2. ~~Ranking~~: **decidido**, a Ascensão conta com peso 100: `400 × R + nível + 100 × Ascensão` (2026-11-29).
3. ~~Renascimento × Ascensão~~: **decidido**, Renascimento primeiro e Ascensão depois do R = 50 (2026-11-29).
4. **Proposta** (2026-12-02): meta de horas por faixa em `design/balance/horas-por-faixa.md`: 6 a 10 h por faixa do 1 ao 300 a 1×,
   o 300–400 como no MU (≈ 160 h a 1×) e taxa de lançamento 10×. Aguarda Alex.

## Version History

| Date | Author | Changes |
|------|--------|---------|
| 2026-11-29 | Claude (reverse-doc) | Documentação inicial a partir do código |
| 2026-11-29 | Alex Lima | Intenção: progressão longa, regras do MU |
| 2026-11-29 | Claude | Revisão cruzada: Ascensão depois do R = 50, peso no ranking, ajustes acima do 120 congelados |
| 2026-11-29 | Claude | 2ª revisão: resumo e fórmula do ranking alinhados às decisões |
| 2026-11-29 | Claude | Design review (lean): "hoje" × "decidido" separados, experiência parada no 400 com R < 50, critérios testáveis |

*This document was generated by `/reverse-document design Assets/Scripts/Core/Characters`*

---

## Direção 2.0 — progressão mais lenta (2026-12-10)

Parte da conversão descrita em `direcao-mundo-aberto.md` (área 3). Implementado em `Character.DeathExpPenalty`,
`GameServer.OnPlayerKilled`; testes em `DeathPenaltyTests.cs`.

- **Morte custa experiência.** Ao cair (para monstro ou herói) o herói perde **3%** da experiência do nível atual
  (`ExpToNext(nível) × 3 / 100`), **6%** se for caótico. Nunca perde nível: a perda para no que já tem dentro do nível.
- **Sem perda:** abaixo do nível 10, no nível máximo, na Arena, na guerra de guildas e na batalha do cerco.
- **Ritmo do servidor:** o servidor dedicado e o servidor do editor sobem com taxa de experiência **0,5x** por padrão
  (`--exp`/`KEZOR_EXP` e `ServerBootstrap.experienceRate` mudam). Os testes seguem em 1x.
- **Menos pontos depois do 1º ofício.** Até trocar de profissão o herói ganha os pontos da classe por nível (5 ou 7);
  depois do 1º ofício ganha 3/5 disso (5 → 3, 7 → 4), porque a profissão passa a dar o crescimento do papel
  (`Character.PointsPerLevelNow`; teste `GroupCombatTests.PointsPerLevelDropAfterTheFirstProfession`).
- **Tuning:** `DeathExpLossPercent` (faixa segura 1–10), `DeathExpMinLevel` (5–20), taxa do servidor (0,25–1x).
- **Próxima etapa (registrada em `direcao-mundo-aberto.md` §4):** teto de nível 85 sem renascimento, com rebalanceamento
  de monstros, mapas e itens.
