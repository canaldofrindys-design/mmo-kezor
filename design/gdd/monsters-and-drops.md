# Monstros, IA e drops — Design Document

> **Decisão de 2026-12-10: classe única.** O jogo recomeça só com o **Guardião Rúnico**. Arcanista do Véu, Patrulheiro
> Selvagem, Lâmina Arcana, Comandante do Estandarte, Invocadora de Ecos e Punho de Brasa saíram do código com as skills,
> conjuntos, armas, asas de classe, profissões e ramos da Ascensão. O que este documento diz dessas classes fica como
> histórico e não vale para o jogo atual (`docs/DESIGN.md`, seção "Classe: só o Guardião Rúnico").

> **Reverse-documented from implementation** — gerado por `/reverse-document` a partir de
> `Assets/Scripts/Core/World/{Monster,Drops,Pathfinder}.cs` e `Assets/Scripts/Core/Server/GameServer.cs` em 2026-11-29, no commit `3281ff2`.
> Isto registra o que o código **faz**. O que está marcado `INTENT UNKNOWN` foi inferido e não confirmado pelo autor.
> Onde este documento e o código discordarem, não assuma que o documento é o requisito.

---
**Status**: Approved (design review lean, 2026-11-29; reverse-documented)
**Source**: `Assets/Scripts/Core/World/Monster.cs`, `Assets/Scripts/Core/World/Drops.cs`, `Assets/Scripts/Core/Server/GameServer.cs` (`OnMonsterKilled`, IA dos monstros)
**Date**: 2026-11-29
**Verified By**: — (aguardando o autor)
**Implementation Status**: Implemented
---

## Summary

O bestiário original do Kezor tem 18 monstros hostis em 4 mapas e 2 eventos, mais 2 ecos aliados da Invocadora. Os monstros
vagam, perseguem quem chega perto, desistem longe do ponto de origem e renascem. Ao morrer, dão experiência, ouro e drops
(itens, runas, poções, penas, joias e orbes de skill) para quem causou mais dano. Sistemas 11 e 12 do índice.

---

## 1. Overview

**Purpose**: ser o alvo do grind (pilar 1). Cada faixa de mapa tem monstros do nível certo, e cada morte pode render algo.

**Scope**: definição dos monstros, IA (estados, aggro, perseguição com A*, coleira), renascimento, quem recebe a morte,
ouro, tabela de drop e itens no chão (reserva e sumiço).
Fora: fórmula de experiência e divisão em grupo (ver progression.md), fórmulas de combate (ver combat-and-skills.md),
itens e opções (ver items-and-forge.md), eventos (sistema 14, `maps-and-events.md`).

---

## 2. Player Fantasy

Limpar uma área, ver o drop brilhar no chão e saber que ele é seu por alguns segundos. Encarar um chefe sabendo que o drop
especial é garantido. `[inferred — confirm]`

---

## 3. Detailed Design

### 3.1 Core Mechanics

**Bestiário** (nível, vida, renascimento em segundos; `-1` = de evento, não renasce):

| Mapa / evento | Monstro | Nível | Vida | Renasce |
|---|---|---|---|---|
| Vale de Brasalume | Lodo Musgoso (passivo) | 2 | 60 | 5 s |
| Vale | Lobo Cinzento | 8 | 180 | 8 s |
| Vale | Aranha Tecelã | 14 | 330 | 9 s |
| Vale | Ossada Errante | 22 | 620 | 10 s |
| Vale | Golem de Basalto | 35 | 1 500 | 20 s |
| Pântano de Turfa Negra (20–45) | Rastejante da Turfa | 24 | 750 | 9 s |
| Pântano | Bruxa do Junco | 30 | 980 | 10 s |
| Pântano | Carniçal Afogado | 36 | 1 300 | 10 s |
| Pântano | Mariposa Fátua | 42 | 1 500 | 11 s |
| Cripta de Vidro Negro (45–80) | Sentinela de Vidro | 50 | 2 400 | 12 s |
| Cripta | Aranha de Obsidiana | 58 | 2 900 | 12 s |
| Cripta | Espectro Vítreo | 66 | 3 300 | 13 s |
| Cripta (chefe) | Soberano de Vidro Negro | 78 | 30 000 | 240 s |
| Escarpa da Geada Rubra (80–120) | Lince da Geada | 82 | 3 400 | 10 s |
| Escarpa | Vigia de Gelo Rubro | 90 | 4 600 | 14 s |
| Escarpa | Ossada Congelada | 98 | 3 600 | 12 s |
| Escarpa | Serpe de Geada | 106 | 4 000 | 13 s |
| Invasão das Cinzas | Cria das Cinzas | 18 | 400 | evento |
| Invasão das Cinzas (chefe) | Arauto das Cinzas | 30 | 6 000 | evento |
| Fenda da Geada Rubra | Estilhaço da Fenda | 95 | 5 000 | evento |
| Fenda da Geada Rubra (chefe) | Colosso da Geada Rubra | 115 | 90 000 | evento |
| Aliado da Invocadora | Eco Sombrio / Eco Luminoso | 1 | 300 / 700 | — |

A Escarpa (e os mapas 6 a 10) usam a vida cortada em 2026-12-02: Lince ×0,8, Vigia ×0,7, Ossada e Serpe ×0,6, e defesa de ×0,85 a ×0,7. Motivo e medição em `design/balance/ritmo-de-abates.md` (Decisão).

Cada monstro também tem dano, defesa, taxa de ataque e de defesa, intervalo de ataque (padrão 1,6 s), alcance (1,8 u),
velocidade (3,2 u/s) e escala. Os ecos escalam com a energia de quem invocou (`Power`).

**IA** (servidor, a cada tique):
- **Parado → Vagando**: escolhe um ponto livre num raio de 5 u da origem e anda a 45% da velocidade.
- **Aggro**: monstro agressivo pega o herói mais perto dentro de 6 u (eventos e chefes: 9 a 14 u). O Lodo Musgoso é passivo.
  Apanhar também faz o monstro perseguir quem bateu.
- **Perseguição**: usa A* (`Pathfinder`) e recalcula o caminho se o alvo andou mais de 1,5 u ou a cada 1 s. Para a 85% do alcance e ataca a cada intervalo.
- **Coleira**: desiste se o alvo morrer, mudar de mapa, entrar na zona segura ou se o monstro passar de 16 u da origem
  (monstros de evento não têm coleira). Volta a 140% da velocidade e, ao chegar, enche a vida e esquece o dano recebido.
- Monstro nunca entra na zona segura da vila.

**Quem recebe a morte**: quem causou mais dano (`TopDamager`), não quem deu o último golpe. Se essa pessoa está num grupo,
a experiência é dividida (progression.md).

**Ouro** (zen do MU): cai em 50% das mortes (chefe: sempre) e vale a experiência ganha pelo dono + 7. A opção excelente de
zen soma +40% por opção, e o mascote Coletor soma o seu bônus.

**Drops** (`DropSystem.Roll`, chances por mil):

| Drop | Chance | Regra |
|---|---|---|
| Item de equipamento | 12% (chefe 100%) | Qualquer item com nível de drop ≤ nível do monstro + 5; refino +0 a +min(nível/10, 6) |
| — Sorte | 25% do item | MU (OpenMU) |
| — Skill | 50% do item | Só armas e escudos que têm skill (MU) |
| — Opção adicional | 25% do item | nível 1 a 3 (+4 a +12), MU |
| — Ascendente (excelente) | 0,1% do item (chefe 20%) | 1 opção, 20% de chance de 2; cai +0 e com a skill da arma (MU) |
| Runa | 2,5% | Cristal do Vórtice (peso 2), Runa Vital, Runa do Eclipse, Runa da Aurora |
| Runas garantidas | chefes de evento | Arauto 3, Soberano 2, Colosso 4 |
| Poção | 9% | 1 a 3; tipo pelo nível do monstro (20+ e 70+ dão poções maiores) |
| Pena de Brasa | 4% a partir do nível 14 | Chefe: sempre 3 |
| Orbe/pergaminho de skill | 1,5% (chefe 30%) | Nível de drop ≤ nível do monstro + 5 |
| Joia | 1,2% (chefe 25%) | Nível de drop ≤ nível do monstro + 5 |
| Drop especial | chefes: sempre 1 | Soberano: armas épicas e asas; Colosso: lista própria |

**Itens no chão**: caem perto do monstro, ficam reservados ao dono e ao grupo dele por 30 s e somem após 90 s (decidido por Alex Lima em 2026-11-29).

**Este GDD é o dono das chances de drop.** `items-and-forge.md` e `combat-and-skills.md` citam os números só como referência.

**Drops do cerco ao castelo (revisão cruzada de 2026-11-29; no código em `DropSystem.Roll`, depois dos outros drops):**

| Item | Chance | Quem deixa cair |
|---|---|---|
| Insígnia da Fortaleza | 3‰ | monstros de nível 80 ou mais |
| Runa da Muralha | 1‰ (chefe 10%) | monstros de nível 80 ou mais |

Os dois itens estão definidos em `items-and-forge.md` §3.4 e são usados em `castle-siege.md`.

### 3.2 State and Data

- `MonsterDefinition` (estático): números do monstro, renascimento, agressivo, alcances, chefe, runas garantidas, drops especiais, flutuar.
- `Monster` (vivo): vida, posição, origem, estado (Parado, Vagando, Perseguindo, Voltando), alvo, caminho A*, dano recebido por herói, maldições, dono (ecos).
- `GroundItem`: item, posição, dono, grupo do dono, reservado até, some em.

**Persistence**: nada é salvo. Monstros e itens no chão são recriados quando o servidor sobe.

### 3.3 Integration Points

**Dependencies**: combate (dano, acerto), mapas (spawns, zona segura, linha livre, A*), itens (banco de itens e opções).
**Dependents**: grupo e PK (dono do drop, `TopDamager`), cerco (drops da Insígnia e da Runa da Muralha), progressão (experiência), economia (ouro, runas, joias, penas), eventos (Invasão, Fenda), skills (ecos, maldições), cliente (`@EV DIE`, `GOLD`, `EXP`).
**API Surface**: `MonsterCatalog.Get`, `DropSystem.Roll`, `DropSystem.RollExcellent`, `Monster.TopDamager`, `GameServer.OnMonsterKilled`.

---

## 4. Formulas

| Formula | Expression | Purpose | Verified? |
|---|---|---|---|
| Ouro por morte | `exp do dono + 7`, 50% das mortes; × (1 + 40%·opções de zen) | sumidouro/fonte de ouro | ✅ MU; 50% conferido no OpenMU em 2026-12-02 |
| Ascendente | 1 ‰ dos itens que caem (chefe 200 ‰) | raridade | ✅ MU |
| Refino do item que cai | `0 .. min(NvM/10, 6)` | qualidade do drop | Kezor `[inferred]` |
| Pool de drop | nível de drop ≤ `NvM + 5` | faixa de item por mapa | Kezor |
| Demais chances | tabela 3.1 | ritmo de drop | MU (decidido; valores a extrair do OpenMU) |
| Coleira | 16 u da origem | evitar arrastar monstros | Kezor |

Variáveis: NvM = nível do monstro; ‰ = por mil.

**Clarifications**:
- `MonsterDefinition` não tem experiência nem ouro máximo: a experiência vem da fórmula do MU (progression.md) e o ouro da regra acima. Os campos `Experience` e `GoldDropMax`, que não eram usados, saíram dos dados em 2026-12-02.

---

## 5. Edge Cases

**Handled in Code**:
- ✅ Monstro de evento morto é removido (não renasce).
- ✅ Monstro que desiste volta com vida cheia e zera o dano recebido (ninguém "rouba" a morte depois).
- ✅ Monstro não pisa na zona segura; se o alvo entra nela, ele volta.
- ✅ Item reservado não pode ser pego por quem não é dono nem do grupo (mensagem "reservado para outro jogador").
- ✅ Herói morto: monstros que o perseguiam voltam.
- ✅ Item que um herói largou (DROP ou queda de assassino) e outro pega: quem largou é gravado sem o item antes da passagem; uma queda do servidor no meio perde o item, nunca o duplica (2026-12-02, `GroundItemTests.HeroPicksWhatAnotherDropped_TheDropperIsSavedFirst_SoACrashNeverLeavesTheItemOnBoth`).

**Unclear**:
- ✅ DECIDIDO (Alex Lima, 2026-11-29): os monstros acima do nível 115 chegam junto com os mapas do roteiro (sistema 27).
  Cada mapa novo traz sua faixa de monstros até o nível 400.
- ✅ DECIDIDO (Alex Lima, 2026-11-29): as chances de drop seguem as do MU. As chances atuais do Kezor (item 12%, runa 2,5%,
  poção 9%, pena 4%, joia 1,2%) são provisórias até os valores do OpenMU serem extraídos e aplicados em `DropSystem`.
- ⚠️ A morte vai para quem causou mais dano. No MU é igual para o item, mas confirmar se é a regra desejada.

---

## 6. Dependencies

**Design**: progression.md (fórmula de experiência), combat-and-skills.md (dano, ecos, maldições), items-and-forge.md (itens, runas, opções), maps-and-events.md (spawns, zona segura, A*).
**Depended on by**: party-and-pk.md (dono do drop), castle-siege.md (drops do cerco), maps-and-events.md (monstros dos eventos), social-economy.md (ouro), inventory-and-vault.md (pegar do chão).
**Content**: spawns por mapa em `MapDefinition`; modelos e animações dos monstros no cliente.

---

## 7. Tuning Knobs

| Parameter | Current Value | Rationale | Needs Tuning? |
|---|---|---|---|
| `ItemChancePerMil` | 120 | Kezor | ⚠️ |
| `RuneChancePerMil` | 25 | Kezor | ⚠️ |
| `PotionChancePerMil` | 90 | Kezor | ⚠️ |
| `AscendedChancePerMil` | 1 (chefe 200) | MU | ❌ |
| `ZenChancePercent` / `ZenBase` | 50 / 7 | MU | ❌ |
| `FeatherChancePerMil` / nível mínimo | 40 / 14 | Kezor | ⚠️ |
| `JewelChancePerMil` | 12 (chefe 250) | Kezor | ⚠️ |
| `SkillBookChancePerMil` | 15 (chefe 300) | MU (orbes) | ⚠️ |
| `ReservedSeconds` / `GroundItemSeconds` | 30 / 90 s | decidido | ✅ |
| `LeashRange` | 16 u | Kezor | ⚠️ |
| `AggroRange` | 6 u (eventos 9–14) | Kezor | ⚠️ |

---

## 8. Acceptance Criteria

**What Exists**:
- ✅ IA com A*, coleira e zona segura, coberta por `MonsterAiTests` (3 testes). Experiência e dano de monstro em `MuMechanicsTests`.

**What's Missing**:
- ✅ Monstros para os níveis 120 a 400: os mapas do roteiro (`maps-and-events.md` §3.9).
- ✅ Testes da tabela de drop (`DropRulesTests`, `ItemCriteriaTests`) e da reserva de itens no chão (`GroundItemTests`, 2026-12-02).

**Critérios testáveis** (design-review 2026-11-29; cada um vira um teste de EditMode):
- [x] Monstro agressivo pega o herói mais perto a até 6 u (`ServerTests.AggressiveMonstersChaseButNeverEnterTown`); o Lodo Musgoso não ataca quem não bate nele.
- [x] Monstro que passa de 16 u da origem volta, enche a vida e zera o dano recebido.
- [x] Monstro nunca entra na zona segura; se o alvo entra, ele volta (`MonsterAiTests`).
- [x] A morte vai para quem causou mais dano, não para o último golpe (`DropRulesTests.KillBelongsToTheTopDamager_NotTheLastHit`).
- [x] Com semente fixa, `DropSystem.Roll` só sorteia itens com nível de drop ≤ nível do monstro + 5 e refino ≤ min(nível ÷ 10, 6).
- [x] Chefe sempre deixa ouro, um item e o drop especial dele (`DropRulesTests.Boss_AlwaysDropsAnItem_AndItsSpecialDrop`; o ouro garantido é o `m.Def.Boss ||` de `OnMonsterKilled`).
- [x] Item no chão fica reservado ao dono e ao grupo dele por 30 s e some aos 90 s; outro jogador recebe "reservado para outro jogador".
- [x] Monstro de evento não renasce; monstro comum renasce no tempo da tabela (`ServerTests.MonstersRespawn`, `InvasionEventSpawnsBossAndEnds`).
- [x] Monstro nível 80+ deixa a Insígnia com 3‰ (implementado em 2026-12-02, cerco story 002) e a Runa da Muralha com 1‰ (implementado em 2026-12-02, cerco story 006).

**Definition of Done**:
- [x] Chances de drop do MU extraídas do OpenMU (`design/balance/drops-mu.md`); as opções do item aplicadas, as taxas que mudam o ritmo ficam com Alex.
- [x] `Experience` e `GoldDropMax` removidos dos dados (2026-12-02).
- [x] Teste de `DropSystem.Roll` com semente fixa (`DropRulesTests`).

---

## Open Questions and Follow-Up Work

Respondidas por Alex Lima em 2026-11-29:
1. ~~Chances do Kezor ou do MU?~~ Seguir o MU. Feito em 2026-12-02 (`design/balance/drops-mu.md`): sorte 25%, skill 50%, opção 1 a 3 e excelente +0 com skill vieram do OpenMU; as chances por morte já batiam com o MU. Ficam para Alex duas diferenças de propósito: a faixa de itens que cai (o MU só dá itens até 12 níveis abaixo do monstro, e as tabelas do Kezor têm buracos de 70 a 100 níveis) e as runas (2,5% aqui, 0,1% no grupo de joias do OpenMU).
2. ~~15 s de reserva e 90 s no chão?~~ Reserva de 30 s, some aos 90 s. Aplicado em `GameServer.ReservedSeconds`.
3. ~~Monstros acima do 115?~~ Chegam com os mapas do roteiro (sistema 27).

## Version History

| Date | Author | Changes |
|------|--------|---------|
| 2026-11-29 | Claude (reverse-doc) | Documentação inicial a partir do código |
| 2026-11-29 | Claude | Decisões: drops do MU, reserva 30 s, monstros novos com os mapas |
| 2026-11-29 | Claude | Revisão cruzada: dono das chances de drop, drops do cerco |
| 2026-11-29 | Claude | Design review (lean): critérios testáveis, ouro marcado a confirmar, dependências com direção |

*This document was generated by `/reverse-document design Assets/Scripts/Core/World`*
