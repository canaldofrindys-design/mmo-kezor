# Combate e skills — Design Document

> **Decisão de 2026-12-10: classe única.** O jogo recomeça só com o **Guardião Rúnico**. Arcanista do Véu, Patrulheiro
> Selvagem, Lâmina Arcana, Comandante do Estandarte, Invocadora de Ecos e Punho de Brasa saíram do código com as skills,
> conjuntos, armas, asas de classe, profissões e ramos da Ascensão. O que este documento diz dessas classes fica como
> histórico e não vale para o jogo atual (`docs/DESIGN.md`, seção "Classe: só o Guardião Rúnico").

> **Reverse-documented from implementation** — gerado por `/reverse-document` a partir de `Assets/Scripts/Core/Combat`,
> `Assets/Scripts/Core/Characters` e `Assets/Scripts/Core/Server/GameServer.Skills.cs` em 2026-11-29, no commit `3281ff2`.
> Isto registra o que o código **faz**. O que está marcado `INTENT UNKNOWN` foi inferido e não confirmado pelo autor.
> Onde este documento e o código discordarem, não assuma que o documento é o requisito.

---
**Status**: Approved (design review lean, 2026-11-29; reverse-documented)
**Source**: `Assets/Scripts/Core/Combat/Combat.cs`, `Assets/Scripts/Core/Characters/Character.cs`, `Assets/Scripts/Core/Server/GameServer.Skills.cs`
**Date**: 2026-11-29
**Verified By**: Alex Lima (intenção: "igual ao MU")
**Implementation Status**: Fully implemented (falta o atributo Comando, decidido: entra só para o Comandante)
---

## Summary

O combate resolve cada golpe no servidor com a fórmula do MU Online: chance de acerto, dano base, dano de skill,
excelente/crítico, defesa, piso e multiplicador de skill da classe. As skills vêm da classe, de orbes/pergaminhos ou da
arma com a opção Skill, e cada uma tem mana e AG próprios. O objetivo é reproduzir o MU (confirmado pelo autor).

---

## 1. Overview

**Purpose**: dar ao loop de caça um combate que se comporte como o do MU, com os mesmos números.

**Scope**: resolução de golpe, skills (catálogo, aquisição, custo, requisitos), combo do Guardião, Fluxo de Brasa,
buffs, estandartes, ecos, maldições, vitais (vida, mana, AG, escudo SD). Fora do escopo: IA de monstro, PK, drops.

**Current Implementation**: `CombatResolver.Resolve` calcula o golpe; `SkillCatalog` define 48 skills mais o ataque básico; `ComboTracker`
e `EmberFlow` tratam os golpes extras; `Character` mantém vitais e `TickVitals`; o servidor valida e aplica tudo.

**Design Intent** (clarified):
- Regras e números iguais aos do MU (autor, 2026-11-29). Skills sem equivalente no MU mantêm números do Kezor.
- Servidor autoritativo: o cliente só pede a skill; mana, AG, alcance e requisitos são conferidos no servidor.
- Pilar "progressão longa": skills altas exigem nível 80 a 220, como no MU.

---

## 2. Player Fantasy

Cada classe tem um ritmo próprio: o Guardião encadeia skills em combo, o Punho acumula brasas até explodir, a
Invocadora luta com ecos e chagas, o Comandante finca estandartes para o grupo. `[inferred — confirm]`

---

## 3. Detailed Design

### 3.1 Core Mechanics

**Resolução de golpe** (`CombatResolver.Resolve`):
1. Acerto: se TA > TD, chance = 1 − TD/TA; senão 3% (`MinHitPerMil = 30`).
2. Dano base: físico, mágico ou híbrido (Lâmina: físico + mágico).
3. Skill (Id ≠ 0): mínimo += dano da skill; máximo += dano + dano/2.
4. Tipo: Golpe Ascendente (chance da opção excelente) = máximo × 1,2; senão Crítico (chance de Sorte) = máximo; senão sorteio mín–máx.
5. Subtrai a defesa do alvo. PvM com TD do alvo > TA do atacante: dano × 0,3.
6. `Apply`: piso max(1, nível/10); +% de dano (asas, buffs); −% de absorção do alvo (máx. 80%); × multiplicador de skill
   (classe × `DamagePercent` da skill); escudo SD nos golpes de jogador.

**Aquisição de skill** (`SkillSource`):
- **Innate**: a classe já nasce sabendo.
- **Book**: orbe (Guardião, Patrulheiro) ou pergaminho (demais). Usar o item ensina para sempre. Cai de monstros com nível ≥ nível de drop − 5 (1,5%; chefe 30%). Os de drop até 20 são vendidos na loja da Tália (`ShopDropLevel`, `social-economy.md` §3.3; teste `SkillSystemTests.CheapBooks_AreBoughtFromTalia_AndExpensiveOnesAreNot`).
- **Weapon**: arma/escudo com a opção Skill dá a skill enquanto equipado (espada/manoplas, machado, lança, escudo, arco, Lâmina do Vórtice).
- Requisitos (nível, FOR, AGI, ENE totais) valem para aprender **e** para usar.

**Custo**: mana e AG da skill do MU. Ataque básico não gasta. Sem mana ou AG o servidor recusa ("vigor insuficiente").
Skills próprias do Kezor gastam 6 de AG (`KezorAgCost`).

**Recarga**: skills de ataque não têm recarga, só o intervalo de golpe. Buffs, estandartes e ecos têm recarga própria.

**Combo do Guardião** (nível 10+): 3 skills de combo em até 3 s, com pelo menos 2 diferentes → golpe extra de (FOR+AGI+ENE)/2.

**Fluxo de Brasa** (Punho, nível 10+): 5 acertos no mesmo alvo, no máximo 1,5 s entre eles → golpe extra de (FOR+AGI)×0,8.

**Cura**: Patrulheiro, orbe de drop 8 (loja 800), mana 20, energia 52: cura 5 + ENE/5 de vida (MU, OpenMU `HealEffectInitializer`)
no aliado do grupo mais ferido (em proporção) a até 6 m, ou no próprio herói. No MU o jogador clica no alvo; no Kezor a skill escolhe
sozinha, porque o clique num herói é ataque (`SkillKind.Heal`, teste `SkillSystemTests.RangerHeal_...`).

**Buffs e auras**: Casca do Bosque (2 + ENE/8 de defesa, 60 s, grupo em 8 m), Fúria do Bosque (3 + ENE/7 de dano fixo, 60 s, grupo),
estandartes do Comandante (aura de 6 m, um de cada tipo, não somam), Lâmina Ressonante, Passo da Chama, Postura de Escudo.

**Ecos** (Invocadora): monstros aliados do servidor (A*), até 2, 30 s; força = 1 + ENE/110 + nível/10 (era nível/100 até 2026-12-02: o eco deixava de ferir os monstros da faixa a partir do ~100); não podem ser alvo;
somem se a dona sair, morrer ou trocar de mapa; o abate conta para a dona.

**Maldições**: lentidão (%/s) e chaga (dano por segundo = % do dano mágico, creditado a quem lançou).

**Fila de skills sem alvo**: buff, estandarte e eco pedidos no meio do golpe automático saem no próximo intervalo, sem parar o ataque.

**Atalhos**: teclas 1–9 e 0 (`BarSize = 10`); a skill nova entra no primeiro atalho livre; atalhos salvos no herói.

### 3.2 State and Data

- `SkillDefinition`: Id, Classes, Source, ManaCost, AgCost, FlatDamage, DamagePercent, Magic, Hybrid, Range, AreaRadius,
  ReqLevel/Strength/Agility/Energy, BookDropLevel, BookPrice, Kind, Buff, BuffValue, BuffEnergyDiv, PartyBuff, Duration,
  AuraRadius, Cooldown, SlowPercent/Seconds, DotPercent/Seconds, Hits, SummonId, MaxSummons.
- `CombatStats`: nível, dano mín/máx físico e mágico, defesa, TA, TD, chances de crítico e excelente, redução, bônus de dano,
  vida/mana ao matar, reflexo, bônus de ouro, velocidade de ataque, multiplicador de skill, IsPlayer.
- `HitType`: Miss, Normal, Critical, Surge, Combo, Dot (os novos sempre no fim, pois o número vai no protocolo).

**Persistence**: salvas as skills aprendidas, os atalhos 1–0 e os atalhos Q W E R. Vitais e buffs não são salvos.

### 3.3 Integration Points

**Dependencies**: Classes e atributos (fórmulas de dano, TA/TD, AG), Itens (dano da arma, opções, Sorte, asas), Ascensão (bônus %).
**Dependents**: Monstros, PK, Guerra de guildas, Cerco ao castelo, Eventos (ranking de dano da Fenda), HUD, VFX de skill.

**Permissão de ataque e skills em área (revisão cruzada de 2026-11-29)**:
- A regra de quem pode atacar quem é de `party-and-pk.md` §3.4. Este GDD não a redefine.
- Hoje a skill em área (`AreaRadius > 0`) atinge o alvo escolhido e, além dele, **só monstros** no raio (não ecos).
- Quando a área passar a atingir heróis (PvP e cerco), cada herói no raio passa pela regra única, alvo por alvo, e o dano em
  área contra heróis segue o redutor do cerco (`castle-siege.md` §3.4).
- Estruturas do cerco (portões, estátuas, torres) entram como alvos sem esquiva, com taxa de defesa = defesa (`castle-siege.md` §3.3).
**API Surface**: `CombatResolver.Resolve`, `CombatResolver.Apply`, `CombatResolver.HitChancePerMil`, `SkillCatalog.Find/ForClass/WeaponSkillOf`,
`SkillDefinition.MissingRequirement`, `ComboTracker.Register`, `EmberFlow.Register`, `Character.AbsorbShield`, `Character.TickVitals`.

---

## 4. Formulas

| Formula | Expression | Purpose | Verified? |
|---------|-----------|---------|-----------|
| Acerto | `TA > TD ? 1 − TD/TA : 3%` | chance de acertar | ✅ MU |
| Dano de skill | `[mín + d, máx + 1,5·d]` | soma da skill ao dano base | ✅ MU |
| Golpe Ascendente | `máx × 1,2` | opção excelente | ✅ MU |
| Crítico | `máx` | Sorte (+5% por item) | ✅ MU |
| Penalidade PvM | `dano × 0,3` se TD alvo > TA atacante | monstro muito defensivo | ✅ MU |
| Piso | `max(1, nível/10)` | dano mínimo | ✅ MU |
| Absorção | `−min(redução, 80)%` | asas, opções, joias | ✅ |
| Multiplicador de skill | Guardião 200% + ENE/10%, Lâmina 200%, Comandante 200% + ENE/20%, Punho 50% + ENE/10%, demais 100% | skills por classe | ✅ MU |
| Combo do Guardião | `(FOR + AGI + ENE) / 2` | golpe extra | ✅ MU |
| Fluxo de Brasa | `(FOR + AGI) × 0,8` | golpe extra do Punho | Kezor (sem equivalente) |
| Intervalo de golpe | `max(0,2; 0,8 × 50/(50 + velocidade))` s | velocidade de ataque | ✅ do Kezor: o OpenMU não limita o golpe no servidor (`HitAction` não confere tempo; há só um plug-in opcional de detecção, `SpeedHackDetectPlugIn`), porque no MU a velocidade vira animação no cliente. Como aqui o servidor decide o ritmo, a fórmula fica (conferido em 2026-12-02) |
| Velocidade de ataque | `AGI / divisor da classe` (+7 da opção excelente) | ritmo | ✅ MU (divisores em MECANICAS_MU §3) |
| AG máximo | fórmula por classe (dono: `classes-and-attributes.md` §4) + Ascensão | custo das skills | ✅ MU |
| Recuperação de AG | a cada 3 s: 2 (+3 na zona segura) + 5% do máx (Guardião) ou 3% (demais) | ritmo de skills | ✅ 3 s conferido no OpenMU (2026-12-02) |
| Recuperação de mana | 3,7% do máx a cada 3 s (dono: `classes-and-attributes.md` §4) | ritmo de magia | ✅ 3 s conferido no OpenMU (2026-12-02) |
| Vida | não volta sozinha (poções, opções, descanso) | | ✅ MU |
| Escudo SD máx | `1,2·(FOR+AGI+VIT+ENE) + defesa + Nv²/30` (+ Ascensão %) (dono: `classes-and-attributes.md` §4) | PvP | ✅ MU |
| Escudo em PvP | 90% no SD, 10% na vida | só golpes de jogador | ✅ MU |
| Recarga do SD | 10%/s só na zona segura, após 6 s sem apanhar; zera ao cair | | ✅ MU |
| Energia do pergaminho | `20 + 4 × nível de drop × fator / 100` | requisito | ✅ MU |

**Clarifications**:
- **Dono das vitais** (design-review 2026-11-29): as fórmulas de vida, mana, AG e SD são de `classes-and-attributes.md` §4. As linhas de vitais acima só repetem para leitura; se divergirem, vale o GDD de classes.
- `docs/DESIGN.md` está desatualizado em dois pontos: diz "cada skill gasta 6 de vigor" (o código usa o AG de cada skill)
  e "Combo = (FOR+AGI)×1,5" (o código usa (FOR+AGI+ENE)/2, a fórmula do MU). Este documento segue o código.

---

## 5. Edge Cases

**Handled in Code**:
- ✅ Requisito perdido após renascimento: a skill continua aprendida, mas só sai quando o herói cumpre os requisitos de novo.
- ✅ Heróis salvos antes do sistema de skills recebem as skills de orbe/pergaminho cujos requisitos já cumprem.
- ✅ Dois estandartes do mesmo tipo não somam (vale o maior).
- ✅ Eco some quando a dona sai, morre ou troca de mapa.
- ✅ Absorção limitada a 80%; dano nunca abaixo do piso.
- ✅ SD só absorve golpe de jogador; monstros batem direto na vida.

**Not Yet Handled**:
- ✅ Cura do Patrulheiro com alvo aliado (2026-12-02): o mais ferido do grupo a até 6 m.
- ✅ Atributo Comando: só do Comandante, como no MU (decidido por Alex Lima em 2026-11-29). Implementado em 2026-12-02: Fúria pede comando 300, Cerco de Ferro 70, e os estandartes crescem com o Comando (`classes-and-attributes.md` §3.4).

**Unclear**:
- ⚠️ Skills de mestre (árvore 400+ do MU): a Ascensão **não** as substitui; elas entram depois (decidido por Alex Lima em 2026-11-29).

---

## 6. Dependencies

**Technical**: `Kezor.Core` sem UnityEngine (roda no servidor e nos testes); `IRandom` para sorteios testáveis.
**Design**: progression.md (nível, Ascensão), items-and-forge.md (opções, Sorte, asas), party-and-pk.md (regra única de ataque, buffs de grupo), guilds-and-war.md (proteção de guilda e aliança), classes-and-attributes.md (fórmulas).
**Depended on by**: monsters-and-drops.md, castle-siege.md (dano em estruturas), maps-and-events.md (Fenda).
**Content**: VFX por skill (`SkillVfx.cs`, `SkillVfx.Recipes.cs`, shader `Kezor/Fx`).

---

## 7. Tuning Knobs

| Parameter | Current Value | Rationale | Needs Tuning? |
|-----------|--------------|-----------|---------------|
| `MinHitPerMil` | 30 (3%) | MU | ❌ |
| `KezorAgCost` | 6 | skills sem equivalente no MU | ⚠️ valor do Kezor |
| `ShopDropLevel` | 20 | MU: lojas vendem os básicos | ❌ |
| Chance de orbe/pergaminho | 1,5% (chefe 30%) | MU: não há chance própria; orbes e pergaminhos entram na mesma lista do drop de item (OpenMU `DefaultDropGenerator.GetPossibleList`, `DropsFromMonsters`) | ✏️ valor do Kezor: sorteio separado, porque a lista de item do Kezor só tem peças que levam runa (`drops-mu.md`) |
| `ComboTracker.Window` | 3 s | | ❌ |
| `EmberFlow.Gap` / `Needed` | 1,5 s / 5 | Kezor | ⚠️ |
| `ShieldRatioPercent` | 90 | MU | ❌ |
| `ShieldDelaySeconds` / `ShieldRegenPerSecond` | 6 s / 10% | MU | ❌ |
| `ManaRecovery` | 3,7% | MU | ❌ |
| Intervalo mínimo de golpe | 0,2 s | | ✅ do Kezor (ver Intervalo de golpe) |

**Balance Concerns Identified**:
- ⚠️ As classes deixaram de ser equilibradas entre si de propósito (como no MU). O teste `NewClassesAreBalancedAgainstTheOriginalThree`
  citado no `DESIGN.md` não existe mais em `Assets/Tests/EditMode`: a seção "Equilíbrio" do `DESIGN.md` está desatualizada.

**Recommended Balance Pass**:
- Rodar `/balance-check` no DPS por classe em níveis 50, 150 e 300, comparando com o MU.

---

## 8. Acceptance Criteria

**What Exists**:
- ✅ Fórmula de golpe do MU, coberta por testes NUnit (`CombatTests`, `SkillSystemTests`, `VitalsTests`).
- ✅ 48 skills com custo, requisitos, aquisição e VFX.
- ✅ Combo, Fluxo, buffs, estandartes, ecos e maldições.
- ✅ Vitais do MU (AG, mana, SD).

**What's Missing**:
- ✅ Atributo Comando e as skills que dependem dele (2026-12-02).
- ✅ Cura com alvo aliado (2026-12-02).

**Critérios testáveis** (design-review 2026-11-29; cada um vira um teste de EditMode). Os 8 de fórmula têm teste desde 2026-11-30 (`CombatCriteriaTests`); os 5 de servidor estão na story combate-e-skills 002:
- [x] Com TA 1 000 e TD 500, a chance de acerto é 50%; com TA ≤ TD, é 3%.
- [x] Uma skill de dano 100 sobre um dano base de 50 ~ 80 dá dano de 150 ~ 230 antes da defesa.
- [x] O Golpe Ascendente sai com o máximo × 1,2; o Crítico sai com o máximo.
- [x] Em PvM, se a TD do monstro passa a TA do atacante, o dano depois da defesa é multiplicado por 0,3.
- [x] O dano nunca fica abaixo de max(1, nível ÷ 10): um herói nível 100 causa no mínimo 10.
- [x] Absorção de 95% é limitada a 80%.
- [x] Guardião nível 10+: 3 skills de combo em até 3 s, com pelo menos 2 diferentes, geram um golpe extra de (FOR + AGI + ENE) ÷ 2; 3 vezes a mesma skill não gera.
- [x] Punho nível 10+: 5 acertos no mesmo alvo, com no máximo 1,5 s entre eles, geram um golpe extra de (FOR + AGI) × 0,8; um intervalo maior zera a contagem.
- [x] Sem mana ou AG para a skill, o servidor recusa e não gasta nada.
- [x] Uma skill cujo requisito (nível, FOR, AGI, ENE) o herói não cumpre não sai, mesmo já aprendida.
- [x] Dois estandartes do mesmo tipo no alcance: vale só o maior bônus.
- [x] A skill em área atinge o alvo e só monstros no raio (não ecos, não heróis).
- [x] O eco some quando a dona sai, morre ou troca de mapa.

**Definition of Done**:
- [x] Todos os números marcados "a confirmar" conferidos com o OpenMU (2026-12-02; o que o MU não tem ficou marcado como valor do Kezor).
- [x] `docs/DESIGN.md` atualizado onde diverge do código (2026-12-02).

---

## Open Questions and Follow-Up Work

### Questions Needing User Decision
1. ~~Atributo Comando~~: **decidido**, entra só para o Comandante (decidido por Alex Lima em 2026-11-29). Falta definir: tela, protocolo, save e quais skills pedem Comando.
2. ~~Skills de mestre~~: **decidido**, entram no futuro, além da Ascensão (decidido por Alex Lima em 2026-11-29). Falta definir: como convivem com a Ascensão.

### Flagged Follow-Up Work
- [x] Atualizar `docs/DESIGN.md` (custo de vigor, fórmula do combo): seções "HUD v4" e "Combate".
- [x] Intervalo de 3 s do AG e da mana conferido no OpenMU (2026-12-02). O intervalo de golpe é do Kezor (linha "Intervalo de golpe" acima: o MU não o limita no servidor).
- [x] Criar ADR: "Kezor.Core sem UnityEngine e servidor autoritativo" (ADR-0001 e ADR-0002).

---

## Version History

| Date | Author | Changes |
|------|--------|---------|
| 2026-11-29 | Claude (reverse-doc) | Documentação inicial a partir do código |
| 2026-11-29 | Alex Lima | Intenção: regras iguais às do MU |
| 2026-11-29 | Claude | Revisão cruzada: regra de ataque em área e estruturas do cerco |
| 2026-11-29 | Claude | Design review (lean): critérios testáveis, vitais com dono em classes |
| 2026-12-02 | Claude | Força dos ecos: nível/10 em vez de nível/100 (o eco não feria os monstros da faixa); teste `EchoPowerTests` |

*This document was generated by `/reverse-document design Assets/Scripts/Core/Combat`*
