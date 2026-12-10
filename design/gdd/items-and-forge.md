# Itens, runas e Forja Arcana — Design Document

> **Decisão de 2026-12-10: classe única.** O jogo recomeça só com o **Guardião Rúnico**. Arcanista do Véu, Patrulheiro
> Selvagem, Lâmina Arcana, Comandante do Estandarte, Invocadora de Ecos e Punho de Brasa saíram do código com as skills,
> conjuntos, armas, asas de classe, profissões e ramos da Ascensão. O que este documento diz dessas classes fica como
> histórico e não vale para o jogo atual (`docs/DESIGN.md`, seção "Classe: só o Guardião Rúnico").

> **Reverse-documented from implementation** — gerado por `/reverse-document` a partir de `Assets/Scripts/Core/Items`
> e `Assets/Scripts/Core/World/Drops.cs` em 2026-11-29, no commit `3281ff2`.
> Isto registra o que o código **faz**. O que está marcado `INTENT UNKNOWN` foi inferido e não confirmado pelo autor.
> Onde este documento e o código discordarem, não assuma que o documento é o requisito.

---
**Status**: Approved (design review lean, 2026-11-29; reverse-documented)
**Source**: `Assets/Scripts/Core/Items/{Item,RuneService,ArcaneForge,ArmorSets,ItemDatabase}.cs`, `Assets/Scripts/Core/World/Drops.cs`
**Date**: 2026-11-29
**Verified By**: Alex Lima (intenção: "segue a mecânica do MU", inclusive a destruição na Forja)
**Implementation Status**: Fully implemented
---

## Summary

Os itens seguem o MU: nível de refino +0 a +15, opção adicional (+4 por ponto, até +28), Sorte, opção Skill e opções
excelentes (Ascendente). O refino usa runas (Aurora, Eclipse, Vital) até +9 e a Forja Arcana de +10 a +15, onde a falha
destrói o item. A Forja também cria a Arma do Vórtice e as asas de 4 níveis. É o pilar "Risco na Forja".

---

## 1. Overview

**Purpose**: dar ao loop de caça um alvo de longo prazo (o item perfeito) e um sumidouro de recursos com risco real.

**Scope**: atributos de item por nível e opção, durabilidade, requisitos, runas, Forja (refino superior, Arma do Vórtice,
asas, asas de classe), drops de item. Fora: conjuntos, joias, montarias e mascotes (só citados), inventário e baú (`inventory-and-vault.md`).

**Design Intent** (clarified):
- Regras e números do MU, inclusive punitivos: Eclipse derruba o item, Forja destrói na falha (autor, 2026-11-29).
- Chance de levar +9 a +15 sem Sorte ≈ 1% (produto 0,60·0,55·0,50·0,45·0,40·0,35 ≈ 1,04%): intencional, escassez e prestígio.
- Servidor decide o resultado; o cliente só mostra.

---

## 2. Player Fantasy

A tensão de cada clique na Forja e o orgulho de andar com uma arma +13 brilhando em violeta que todos veem. `[inferred — confirm]`

---

## 3. Detailed Design

### 3.1 Core Mechanics

**Bônus por nível de refino** (`Item.LevelBonus`): +3 por nível até +9; de +10 em diante, +4, +5 … +9 por nível (+15 = +66 no total).
Aplica-se a dano mín/máx da arma e à defesa. Poder mágico % ganha +3 por nível.

**Opção adicional** (Runa Vital): cada ponto soma +4 (dano ou defesa), máx. 7 pontos (+28).

**Ascendente** (opção excelente do MU): +25% do status base e 1 opção especial; 0,1% de chance de uma 2ª opção diferente (máximo 2, como no MU).
- Armas: Golpe Ascendente +10%, dano + nível/20, vida ao matar (vida/8), dano +2%, velocidade de ataque +7, mana ao matar (mana/8).
- Armaduras: +4% de vida, +4% de mana, −4% de dano recebido, reflete 5%, +10% de taxa de defesa, +40% de ouro dos monstros.

**Requisitos**: FOR e AGI pedidas crescem 3% por nível de refino.

**Durabilidade**: máx = base + min(nível, 9) + 2 × (nível − 9) acima de +9. Abaixo de 20% os status caem pela metade; em 0 o item não conta.

**Runas** (`RuneService.Apply`, aplicação direta):

| Runa | Uso | Sucesso | Falha |
|---|---|---|---|
| Aurora (Bless) | +0~+5 → +1 | 100% | — |
| Eclipse (Soul) | +0~+8 → +1 | 50% (75% com Sorte) | +7 e +8 voltam a +0; abaixo disso cai 1 nível |
| Vital (Life) | opção +4 (até +28) | 50% | opção zerada |
| Cristal do Vórtice | catalisador da Forja | — | — |

**Forja Arcana: Refino Superior +10~+15** (só na vila, Ferreiro Bram): item +9 ou mais + (alvo − 9) Auroras + (alvo − 9) Eclipses + 1 Vórtice + ouro.

| Alvo | Base | com Sorte (+25, máx. 75) | Aurora + Eclipse | Ouro |
|---|---|---|---|---|
| +10 | 60% | 75% | 1 + 1 | 2 kk |
| +11 | 55% | 75% | 2 + 2 | 4 kk |
| +12 | 50% | 75% | 3 + 3 | 6 kk |
| +13 | 45% | 70% | 4 + 4 | 8 kk |
| +14 | 40% | 65% | 5 + 5 | 10 kk |
| +15 | 35% | 60% | 6 + 6 | 12 kk |

Falha: o item é destruído (`ForgeFailurePolicy.DestroyItem`, padrão). Runas e cristal sempre consumidos. Sucesso restaura a durabilidade.
Existe a política alternativa `ResetToZero` (volta a +0), hoje não usada. **Decidido: manter** a opção (decidido por Alex Lima em 2026-11-29).

**Arma do Vórtice**: equipamentos +4~+8 + 1 Cristal do Vórtice (+ Auroras e Eclipses opcionais).
Taxa = Σ(nível·4 + opção·3 + Sorte 5) + 8% por Aurora + 5% por Eclipse, máx. 80%; custo 10 mil × taxa. Falha: materiais perdidos.

**Asas** (material: Pena de Brasa; cai de monstros nível 14+ a 4%; chefe deixa 3):

| Asas | Receita | Taxa | Ouro | Se falhar |
|---|---|---|---|---|
| Cinza (nv 40) | arma/armadura +7 ou mais + 5 Penas + 1 Aurora | 50% + 5%/nível acima de +7 (+10% Sorte), máx. 75% | 1 kk | perde tudo |
| Crepúsculo (nv 80) | Asas de Cinza + 10 Penas + 1 Eclipse + 1 Vórtice | 40% + 3%/nível das asas, máx. 70% | 5 kk | as asas voltam |
| Brasalume (nv 150) | Crepúsculo +7 ou mais + 20 Penas + 2 Vórtice + 1 Aurora + 1 Eclipse | 30% + 4%/nível acima de +7, máx. 60% | 20 kk | as asas voltam |
| De classe (nv 220) | Brasalume +9 ou mais + 30 Penas + 2 Vórtice + 2 Aurora + 2 Eclipse | 25% + 5%/nível acima de +9 (+10% Sorte), máx. 55% | 50 kk | as asas voltam |

Asas de classe saem pela classe de quem forja: Demoníacas (Guardião, Lâmina, Punho), Grifo (Patrulheiro, Comandante),
Fada Celeste (Arcanista, Invocadora). Bônus das asas: dano +12/+32/+39/+46%, absorção 12/25/39/42%, defesa 8/16/28/40;
por nível de runa +2% de dano (Crepúsculo +1%, como no MU) e +0,5% de absorção. Absorção total máx. 80%. No MU a absorção
das asas sobe +2% por nível, mas multiplica à parte; aqui ela soma na mesma redução das joias e do conjunto, então fica a metade.

**Drops de item** (`Drops.Roll`, por abate): item 12% (chefe 100%) da lista com nível de drop ≤ nível do monstro + 5;
refino 0 a min(nv/10, 6); Sorte 25%; Skill 50% (só itens com skill); opção 25% (1 a 3 pontos); Ascendente 0,1% (chefe 20%), que cai +0 e com skill (regras do MU, `design/balance/drops-mu.md`).
Também: runa 2,5%, poção 9%, Pena 4% (nv 14+), orbe/pergaminho 1,5% (chefe 30%), joia 1,2% (chefe 25%); ouro 50% de chance, valor exp + 7.

> **Dono das chances de drop:** `monsters-and-drops.md` (decidido: seguir o MU, valores do OpenMU). Os números acima são os
> atuais do código e ficam aqui só como referência.

**Custo que escala com o nível do item (revisão cruzada de 2026-11-29; Alex Lima aprovou; no código em `ForgeCost`, com teto no nível de drop 100):**
- Hoje o ouro que entra cresce com a experiência, mas a forja e o conserto custam o mesmo em qualquer nível.
- Novo fator: `fator = 1 + nível de drop do item ÷ 50`. Um item de nível de drop 100 custa o triplo de um item inicial.
- O fator multiplica:
  - o custo de refino superior (`2 kk × (alvo − 9) × fator`);
  - o custo da Arma do Vórtice;
  - o conserto (`Σ (MaxDur − Dur) × (20 + refino × 15) × fator`, em `social-economy.md` §3.3).
- As asas já têm custo fixo por etapa e ficam como estão.
- Os números entram no `/balance-check` junto com a simulação de custo de refino.

### 3.2 State and Data

- `Item`: Def, Level (0–15), Quantity, Luck, Skill, AdditionalOption (0–7), Ascended (flags), Durability.
- `ItemDefinition`: tipo, slot, dano/defesa base, requisitos, durabilidade base, nível de drop, classes permitidas, tamanho na grade, tier, bônus de asas, vinculado (`Bound`: vale para todo item daquela definição; `ItemDefinition.Bound` no código).
- `IForgeRecipe`: Matches, SuccessRate, GoldCost, Execute (`RefineRecipe`, `VortexWeaponRecipe`, `WingsRecipe`, `ClassWingsRecipe`).

**Persistence**: todos os campos do `Item` são salvos no personagem (mochila, equipamento) ou no baú da conta.

### 3.3 Integration Points

**Dependencies**: banco de itens (`ItemDatabase`), `IRandom`.
**Dependents**: combate (dano, defesa, opções, Sorte, asas), drops, troca e lojas, visual (brilho de runa, aura Ascendente), ranking indireto.
**API Surface**: `RuneService.Apply`, `ArcaneForge` (prévia e execução de receita), `Item.LevelBonus`, `Drops.Roll`, `Drops.RollExcellent`.

### 3.4 Itens do cerco ao castelo (revisão cruzada de 2026-11-29)

| Item | Tipo | Como se obtém | Uso |
|---|---|---|---|
| Insígnia da Fortaleza | empilhável, trocável | drop (`monsters-and-drops.md` §3.1) | inscrição no cerco |
| Runa da Muralha | joia, empilhável, trocável | drop (`monsters-and-drops.md` §3.1) | melhorias do castelo, Pedra da Vida |
| Pedra da Vida | item de forja, vinculado | Forja: 5 Aurora + 5 Eclipse + 1 Runa da Muralha + 1 Cristal do Vórtice + 5 000 000 de ouro, 100% de sucesso | ponto de renascer no cerco (`castle-siege.md` §3.6) |

A Runa da Muralha não entra como preço na loja pessoal. As runas aceitas lá são Aurora, Eclipse, Vital e Cristal do Vórtice (`social-economy.md` §3.6).
**Vinculado** é o item com `Bound`: não troca, não vende em loja pessoal e não cai do PK.

---

## 4. Formulas

| Formula | Expression | Purpose | Verified? |
|---------|-----------|---------|-----------|
| Bônus de nível | `3·min(n,9) + Σ_{l=10..n}(l−6)` | dano/defesa | ✅ MU |
| Opção adicional | `4 × pontos` (máx. 28) | dano/defesa | ✅ MU |
| Ascendente | `+25% do base` | status | ✅ |
| Requisito | `req + req·nível·3/100` | FOR/AGI | ✅ |
| Durabilidade máx | `base + min(n,9) + 2·max(0,n−9)` | | ✅ |
| Taxa de refino superior | `min(base[alvo] + 25·Sorte, 75)` | +10~+15 | ✅ MU |
| Custo de refino superior | `2 kk × (alvo − 9) × fator` | | ✅ (fator implementado em 2026-11-30, `ForgeCost`) |
| Fator de custo | `1 + nível de drop do item ÷ 50` (refino superior, Arma do Vórtice: fator do item principal, o de maior nível de drop; conserto; item que não dropa conta como 100, o teto) | escala o ouro | ✅ implementado em 2026-11-30 (`ForgeCost`) |
| Arma do Vórtice | `min(Σ(4·nv + 3·op + 5·Sorte) + 8·Aurora + 5·Eclipse, 80)` | | ✅ |
| Ouro por monstro | `exp ganha + 7`, 50% de chance | economia | ✅ OpenMU (grupo de ouro 0,5; `BaseMoneyDrop` 7), conferido em 2026-12-02 |

**Clarifications**:
- `docs/DESIGN.md` está desatualizado em três pontos: tabela de runas (diz Eclipse +6→+9 e "+6 cai para +5"; o código faz +0→+8 e cai 1 nível),
  coluna "com Sorte" da Forja (diz 75/75/70/65/60/55; o código dá 75/75/75/70/65/60) e chance de Ascendente (diz 1%; o código usa 0,1%).
  Este documento segue o código.

---

## 5. Edge Cases

**Handled in Code**:
- ✅ Runa fora da faixa é recusada sem ser consumida.
- ✅ Eclipse que falha num item +0 deixa o item em +0 (não existe nível negativo).
- ✅ Vital no máximo (+28) é recusada.
- ✅ Durabilidade 0 = item não conta; < 20% = metade.
- ✅ Asas de tier 2+ voltam intactas na falha.
- ✅ 2ª opção excelente nunca repete a 1ª.

**Not Yet Handled**:
- ✅ Queda de itens ao morrer como assassino (PK): 10/25/50% por grau, um item, vinculado não cai (`party-and-pk.md` §3.7, `PkPenalty`).

**Unclear**:
- ✅ `ResetToZero`: fica no código só como opção. O padrão é **destruir o item na falha**, como no MU (confirmado por Alex Lima em 2026-11-29).

---

## 6. Dependencies

**Design**: combat-and-skills.md (como os status entram no golpe), progression.md (níveis de requisito).
**Depended on by**: monsters-and-drops.md (pool de drop), social-economy.md (preço, conserto), castle-siege.md (itens do cerco), party-and-pk.md (queda do PK).
**Content**: ícones dos itens renderizados no Blender (`IconBaker`), modelos FBX em `Assets/Resources/Models`.

---

## 7. Tuning Knobs

| Parameter | Current Value | Rationale | Needs Tuning? |
|-----------|--------------|-----------|---------------|
| `ItemChancePerMil` | 120 | dono: `monsters-and-drops.md` | conferido: `design/balance/drops-mu.md` (decisão com Alex) |
| `AscendedChancePerMil` | 1 (0,1%) | MU | ❌ |
| `SecondExcellentPerMil` | 1 (0,1%) | | ✅ MU (OpenMU `ExcellentOptions`, `AddChance` 0,001) |
| `RuneChancePerMil` | 25 | dono: `monsters-and-drops.md` | conferido: `design/balance/drops-mu.md` (decisão com Alex) |
| `EclipseBaseRate` / `EclipseLuckBonus` | 50 / 25 | MU | ❌ |
| `VitalRate` | 50 | MU | ❌ |
| Forja `LuckBonus` / `MaxRate` | 25 / 75 | MU | ❌ |
| `FeatherChancePerMil` / `FeatherMinLevel` | 40 / 14 | Kezor; dono: `monsters-and-drops.md` | ⚠️ |
| `JewelChancePerMil` | 12 | Kezor; dono: `monsters-and-drops.md` | ⚠️ |

**Balance Concerns Identified**:
- ⚠️ Com runas a 2,5% e Eclipse a 50%, simular o custo médio (em abates) de chegar a +9 e a +13, para conferir o ritmo de progressão.

---

## 8. Acceptance Criteria

**What Exists**:
- ✅ Refino, runas, Forja, Vórtice e asas de 4 níveis, cobertos por `ItemTests`, `GearTests`, `SetTests`, `MuMechanicsTests`.
- ✅ Opções excelentes do MU completas (6 + 6).

**Critérios testáveis** (design-review 2026-11-29; cada um vira um teste de EditMode). Marcados em 2026-11-30: cobertos por `ItemTests`, `MuMechanicsTests`, `GearTests` e `ItemCriteriaTests` (story itens-runas-forja 001):
- [x] Bônus de nível: +9 dá +27; +15 dá +66.
- [x] Aurora leva +0~+5 a +1 nível com 100%; fora da faixa é recusada e não é consumida.
- [x] Eclipse em +0~+8: 50% de sucesso (75% com Sorte); na falha, +7 e +8 voltam a +0, +1 a +6 caem 1 nível, +0 fica +0.
- [x] Vital soma +4 de opção até +28; na falha, a opção zera; em +28 é recusada.
- [x] Refino superior +10: só com item +9 ou mais, 1 Aurora, 1 Eclipse, 1 Vórtice e o ouro; 60% de sucesso (75% com Sorte).
- [x] Na falha do refino superior, o item é destruído e as runas e o cristal são consumidos; no sucesso, a durabilidade fica cheia.
- [x] A taxa de refino superior nunca passa de 75%.
- [x] Arma do Vórtice: a taxa nunca passa de 80%; na falha, os materiais se perdem.
- [x] Asas de tier 2 ou mais que falham voltam intactas; Asas de Cinza que falham somem com os materiais.
- [x] Durabilidade abaixo de 20% corta os status pela metade; em 0, o item não conta.
- [x] A 2ª opção excelente nunca repete a 1ª.
- [x] Refino superior de item com nível de drop 100 custa 3 × o de um item com nível de drop 0 (`ForgeCostTests`, 2026-11-30).

**Definition of Done**:
- [x] Taxas "a confirmar" conferidas com o OpenMU (2026-12-02, `design/balance/drops-mu.md`; runas e janela de nível ficam para Alex).
- [x] `docs/DESIGN.md` atualizado onde diverge (2026-12-02: asas, opções excelentes, runas).

---

## Open Questions and Follow-Up Work

> Itens do nível 120+ (armas de três faixas e joias do roteiro): [items-high-tier.md](items-high-tier.md).

1. ~~`ResetToZero`~~: **decidido**, fica só como opção; o padrão é destruir.
2. ~~**Ouro por monstro**: a chance de 50% é a do MU?~~ Sim: no OpenMU o grupo de ouro tem chance 0,5 e soma 7 à experiência (2026-12-02, `design/balance/drops-mu.md`).

- [x] Atualizar `docs/DESIGN.md` (runas, Sorte na Forja, chance de Ascendente): seção "Itens".
- [x] `/balance-check` no custo esperado de refino: `design/balance/custo-de-refino.md` (as runas são o custo; a Sorte divide o +15 por 16).

## Version History

| Date | Author | Changes |
|------|--------|---------|
| 2026-11-29 | Claude (reverse-doc) | Documentação inicial a partir do código |
| 2026-11-29 | Alex Lima | Intenção: seguir a mecânica do MU, inclusive a destruição |
| 2026-11-29 | Claude | Revisão cruzada: custo que escala com o nível do item, itens do cerco (§3.4), dono das chances de drop |
| 2026-11-29 | Claude | Design review (lean): fator de custo na tabela de fórmulas, dono das chances de drop nos Tuning Knobs, critérios testáveis |

*This document was generated by `/reverse-document design Assets/Scripts/Core/Items`*
