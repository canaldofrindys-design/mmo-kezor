# Classes e atributos — Design Document

> **Decisão de 2026-12-10: classe única.** O jogo recomeça só com o **Guardião Rúnico**. Arcanista do Véu, Patrulheiro
> Selvagem, Lâmina Arcana, Comandante do Estandarte, Invocadora de Ecos e Punho de Brasa saíram do código com as skills,
> conjuntos, armas, asas de classe, profissões e ramos da Ascensão. O que este documento diz dessas classes fica como
> histórico e não vale para o jogo atual (`docs/DESIGN.md`, seção "Classe: só o Guardião Rúnico").

> **Reverse-documented from implementation** — gerado por `/reverse-document` a partir de
> `Assets/Scripts/Core/Characters/{CharacterClass,Character}.cs` em 2026-11-29, no commit `3281ff2`.
> Isto registra o que o código **faz**. O que está marcado `INTENT UNKNOWN` foi inferido e não confirmado pelo autor.
> Onde este documento e o código discordarem, não assuma que o documento é o requisito.

---
**Status**: Approved (design review lean, 2026-11-29; reverse-documented)
**Source**: `Assets/Scripts/Core/Characters/CharacterClass.cs`, `Assets/Scripts/Core/Characters/Character.cs`
**Date**: 2026-11-29
**Verified By**: Alex Lima (regras do MU; Comando só para o Comandante; velocidade igual; sem redistribuir pontos)
**Implementation Status**: Implemented (falta o atributo Comando)
---

## Summary

Sete classes originais do Kezor, cada uma no papel de uma classe do MU Online, com os mesmos atributos iniciais, pontos
por nível e fórmulas de vida, mana, AG, dano, defesa e taxas do MU (conferidos no OpenMU). O jogador distribui os pontos
livres em Força, Agilidade, Vitalidade e Energia. É a base de todas as outras fórmulas.

---

## 1. Overview

**Purpose**: dar a cada classe uma identidade de jogo diferente e fazer cada ponto distribuído mudar o herói de forma previsível.

**Scope**: definição das classes, atributos, pontos por nível, distribuição de pontos, vida, mana, AG (Vigor), escudo (SD),
dano, defesa, taxas, velocidade, multiplicador de skill, alcance e velocidade de movimento.
Fora: skills (ver combat-and-skills.md), experiência e renascimento (ver progression.md), itens (ver items-and-forge.md).

**Design Intent** (clarified):
- Atributos iniciais, pontos por nível e fórmulas iguais aos do MU (decidido por Alex Lima).
- O atributo **Comando** existe no MU para o Dark Lord. No Kezor, entra só para o Comandante (decidido por Alex Lima em 2026-11-29). Implementado em 2026-12-02 (seção 3.4).
- Todas as classes andam na mesma velocidade, 5,5 u/s, como no MU (decidido por Alex Lima em 2026-11-29; o código foi igualado no mesmo dia).
- Não existe redistribuir pontos, como no MU (decidido por Alex Lima em 2026-11-29).

---

## 2. Player Fantasy

Escolher um caminho claro (muralha, magia em área, arqueiro, híbrido, líder de grupo, invocadora ou lutador veloz) e ver
cada ponto distribuído virar mais vida, mais dano ou mais velocidade. `[inferred — confirm]`

---

## 3. Detailed Design

### 3.1 Core Mechanics

**Classes** (código, nome, papel no MU, papel no Kezor):

| Código | Classe | Papel no MU | Papel |
|---|---|---|---|
| GUA | Guardião Rúnico | Dark Knight | Linha de frente, combos |
| ARC | Arcanista do Véu | Dark Wizard | Magia em área |
| PAT | Patrulheiro Selvagem | Fairy Elf | Ataque à distância, buffs de grupo |
| LAM | Lâmina Arcana | Magic Gladiator | Híbrido: espada e magia |
| COM | Comandante do Estandarte | Dark Lord | Suporte e controle (estandartes) |
| INV | Invocadora de Ecos | Summoner | Invocações e maldições |
| PUN | Punho de Brasa | Rage Fighter | Corpo a corpo veloz |

**Atributos iniciais e pontos por nível** (FOR/AGI/VIT/ENE):

| Classe | Inicial | Pontos/nível | Alcance básico | Movimento |
|---|---|---|---|---|
| Guardião | 28/20/25/10 | 5 | 2,3 | 5,5 |
| Arcanista | 18/18/15/30 | 5 | 7 | 5,5 |
| Patrulheiro | 22/25/20/15 | 5 | 8 | 5,5 |
| Lâmina Arcana | 26/26/26/26 | 7 | 2,4 | 5,5 |
| Comandante | 26/20/20/15 | 7 | 2,9 | 5,5 |
| Invocadora | 21/21/18/23 | 5 | 6,5 | 5,5 |
| Punho de Brasa | 32/27/25/20 | 7 | 1,9 | 5,5 |

**Distribuição de pontos** (`Character.AddPoints`): o jogador gasta pontos livres em um atributo por vez. Não passa dos pontos
livres nem de 32 767 por atributo. Não existe tirar pontos (decidido); só o renascimento volta aos atributos iniciais.

**Vida, mana e AG**: ver tabela de fórmulas (seção 4). AG é o "Vigor" da interface.

**Recuperação** (a cada 3 s): mana +3,7% do máximo (mínimo 1); AG + fração da classe (Guardião 5%, demais 3%) + 2, e +3 na
zona segura. A vida não volta sozinha (poção, opção de item ou bônus).

**Escudo (SD)**: só segura golpes de jogadores (90% no SD, 10% na vida). Recarrega só na zona segura, 10% por segundo,
depois de 6 s sem apanhar. Sai de combate após 5 s sem atacar nem apanhar.

**Status de combate** (`Character.GetCombatStats`): dano físico e mágico, defesa, taxa de ataque, taxa de defesa, velocidade
e multiplicador de skill vêm dos atributos (seção 4). Depois somam itens, conjunto, asas, mascote, Ascensão e buffs. A
defesa final do herói no combate é a metade da soma, como no MU (`CombatStats.DefenseBase`).

### 3.2 State and Data

- `ClassDefinition` (estático por classe): atributos iniciais, pontos por nível, constantes das fórmulas, alcance, movimento, papel, lore.
- `Character`: Class, Stats (FOR/AGI/VIT/ENE), FreePoints, Hp, Mp, Vigor, Shield.

**Persistence**: classe, atributos e pontos livres são salvos no personagem. Vida, mana, AG e SD são recalculados.

### 3.3 Integration Points

**Dependencies**: nenhuma (sistema de fundação).
**Dependents**: guildas (Comando do Comandante no limite de membros), combate e skills (dano, taxas, requisitos), itens (requisitos de FOR/AGI/ENE e classe), progressão (pontos
por nível, renascimento), grupo (bônus por classes diferentes), visual do herói, tela de criação.
**API Surface**: `ClassDefinition.Get`, `ClassDefinition.TryParse`, `ClassDefinition.MaskOf`, `Character.AddPoints`,
`Character.MaxHp`, `MaxMp`, `MaxVigor`, `MaxShield`, `GetCombatStats`, comando de servidor de adicionar pontos (`GameServer.Commands`).

### 3.4 Comando

Desenho decidido por Claude a pedido de Alex Lima em 2026-11-29, seguindo o Dark Lord do MU. Atributo, pontos, save e janela
implementados em 2026-11-30 (story `classes-e-vitais/002`); requisitos e estandartes em 2026-12-02 (story `combate-e-skills/003`).

- **Quem tem**: só o Comandante. É o 5º atributo (FOR, AGI, VIT, ENE e COM).
- **Valor inicial**: 25, como no MU. Recebe pontos dos mesmos 7 por nível. Máximo de 32 767.
- **Renascimento**: volta para 25, como os outros atributos.
- **Estandartes**: os bônus crescem com Comando e Energia. O bônus do MU para a skill equivalente (Aumento de Dano Crítico do
  Dark Lord, conferido no OpenMU em 2026-12-02: `COM/25 + ENE/30` de dano crítico) entra assim, porque o Comando vai até 32 767 e
  a soma direta daria auras de centenas de por cento:
  - Fúria: `15% + (COM/25 + ENE/30) / 4`, até **+50%** de dano;
  - Muralha: `20 + (COM/25 + ENE/30) / 2` de defesa (e metade disso em % de taxa de defesa), até **+100**;
  - Vento: `20% + (COM/25 + ENE/30) / 10` de velocidade, até **+35%**.
  O teto vale antes da Maestria (que soma até +60% sobre o valor). Exemplo: COM 1 500 e ENE 800 → Fúria +36%, Muralha +63,
  Vento +28%. Antes era só a energia (Fúria e Muralha +1 a cada 50 de energia; Vento fixo).
- **Requisitos** (conferidos no OpenMU, `SkillsInitializer` da Season 6): Estandarte da Fúria pede **comando 300** (Aumento de
  Dano Crítico: energia 102, liderança 300, 50 de mana e 50 de AG, iguais aos da Fúria) e Ordem: Cerco de Ferro pede **comando 70**
  (Grito de Fogo: 130 de dano, energia 150, liderança 70). Estocada de Lança (Força) e Ordem: Investida! (Explosão de Fogo) não
  pedem liderança no MU. Muralha e Vento são do Kezor e não pedem Comando. Quem já aprendeu a Fúria continua com o livro, mas só
  usa com comando 300.
- **Itens**: cetros e equipamentos do Comandante pedem Comando onde o equivalente do MU pede.
- **Guilda**: se o Comandante é líder, a guilda ganha `Comando ÷ 10` vagas além de `nível ÷ 10`, até 80 membros (regra do Dark Lord no MU; no código; o OpenMU não traz essa regra, ver `guilds-and-war.md` §3.5).
- **Fora por enquanto**: Corvo e Cavalo do Dark Lord (mascotes que usam Comando no MU). Entram junto com mascotes, se o autor quiser.
- **Mudanças fora do Core**: janela Personagem (5º botão), protocolo (comando de adicionar pontos com COM) e o personagem salvo.

---

## 4. Formulas

| Classe | Vida | Mana | AG máximo |
|---|---|---|---|
| Guardião | 35 + 2·Nv + 3·VIT | 10 + 0,5·Nv + ENE | ENE + 0,3·VIT + 0,2·AGI + 0,15·FOR |
| Arcanista | 30 + Nv + 2·VIT | 2·Nv + 2·ENE | 0,2·ENE + 0,3·VIT + 0,4·AGI + 0,2·FOR |
| Patrulheiro | 39 + Nv + 2·VIT | 6 + 1,5·Nv + 1,5·ENE | 0,2·ENE + 0,3·VIT + 0,2·AGI + 0,3·FOR |
| Lâmina Arcana | 57 + Nv + 2·VIT | 7 + Nv + 2·ENE | 0,15·ENE + 0,3·VIT + 0,25·AGI + 0,2·FOR |
| Comandante | 48,5 + 1,5·Nv + 2·VIT | 38 + Nv + 1,5·(ENE − 15) | 0,15·ENE + 0,1·VIT + 0,2·AGI + 0,3·FOR |
| Invocadora | 39 + Nv + 2·VIT | 6 + 1,5·Nv + 1,7·ENE | 0,15·ENE + 0,3·VIT + 0,25·AGI + 0,2·FOR |
| Punho de Brasa | 57 + 1,3·Nv + 2·VIT | 7 + Nv + 1,3·ENE | ENE + 0,3·VIT + 0,2·AGI + 0,15·FOR |

| Classe | Dano físico mín ~ máx | Dano mágico | Defesa | Taxa de ataque | Taxa de defesa | Velocidade | Mult. de skill |
|---|---|---|---|---|---|---|---|
| Guardião | FOR/6 ~ FOR/4 | — | AGI/3 | 5·Nv + 1,5·AGI + FOR/4 | AGI/3 | AGI/15 | 200% + ENE/10 % |
| Arcanista | FOR/8 ~ FOR/4 | ENE/9 ~ ENE/4 | AGI/4 | igual | AGI/3 | AGI/10 (magia) | 100% |
| Patrulheiro | FOR/14 + AGI/7 ~ FOR/8 + AGI/4 | — | AGI/10 | igual | AGI/4 | AGI/50 | 100% |
| Lâmina Arcana | FOR/6 + ENE/12 ~ FOR/4 + ENE/8 | ENE/9 ~ ENE/4 | AGI/5 | igual | AGI/3 | AGI/15 | 200% |
| Comandante | FOR/7 + ENE/14 ~ FOR/5 + ENE/10 | — | AGI/7 | 5·Nv + 2,5·AGI + FOR/6 | AGI/7 | AGI/10 | 200% + ENE/20 % |
| Invocadora | (FOR+AGI)/7 ~ (FOR+AGI)/4 | ENE/9 ~ ENE/4 | AGI/3 | igual | AGI/4 | AGI/20 (magia) | 100% |
| Punho de Brasa | FOR/7 + VIT/15 ~ FOR/5 + VIT/12 | — | AGI/8 | 3·Nv + 1,25·AGI + FOR/6 | AGI/10 | AGI/9 | 50% + ENE/10 % |

| Fórmula | Expressão | Verified? |
|---|---|---|
| SD máximo | `1,2·(FOR+AGI+VIT+ENE) + defesa + Nv²/30`, + % da Ascensão | ✅ MU |
| Divisão do golpe no SD (PvP) | 90% SD, 10% vida | ✅ MU |
| Recuperação de mana | 3,7% do máximo a cada 3 s | ✅ conferido no OpenMU em 2026-12-02 (`Stats.Regeneration.Interval` = 3 s; `CharacterClassInitialization`: mana 0,037, AG +2 e +3 na zona segura, Cavaleiro 0,05) |
| Recuperação de AG | fração da classe + 2 (+3 na zona segura) a cada 3 s | ✅ idem |
| Limite de atributo | 32 767 | ✅ MU |

Variáveis: Nv = nível; FOR, AGI, VIT, ENE = atributos totais (base + pontos gastos). Divisões são inteiras (arredondam para baixo).
**Arredondamento** (design-review 2026-11-29): vida, mana, AG e SD finais são truncados para inteiro (parte inteira, como o `(int)` do código).

**Clarifications**:
- `docs/MECANICAS_MU.md` §1–3 ainda mostra colunas "hoje" antigas (ex.: Lâmina 24/20/20/22 com 5 pontos). O código já usa os valores do MU acima. Este documento segue o código.
- Os % de multiplicador por energia vêm de `SkillMultiplierPerEnergy` (0,001 por ponto = ENE/10 %; 0,0005 = ENE/20 %).

---

## 5. Edge Cases

**Handled in Code**:
- ✅ Gastar mais pontos do que tem, quantidade ≤ 0 ou passar de 32 767: recusado com mensagem.
- ✅ AG máximo nunca é menor que 1.
- ✅ Morto: SD zera e não recarrega.
- ✅ Subir de nível enche vida e mana.
- ✅ Invocadora usa FOR+AGI no dano físico (`StrAgiCombined`).

**Unclear**:
- ⚠️ INTENT UNKNOWN: alcance do ataque básico por classe é próprio do Kezor (o MU usa o alcance da arma).
- ✅ Redistribuir pontos não existe, de propósito (decidido).

---

## 6. Dependencies

**Design**: nenhuma (sistema de fundação).
**Depended on by**: combat-and-skills.md, progression.md, items-and-forge.md, party-and-pk.md (bônus por classes), guilds-and-war.md (Comando no limite de membros).
**Content**: tela de criação (lore e papel), janela Personagem (tecla C) com os botões de atributo.

---

## 7. Tuning Knobs

| Parameter | Current Value | Rationale | Needs Tuning? |
|---|---|---|---|
| Atributos iniciais e pontos por nível | tabela 3.1 | MU | ❌ |
| Constantes de vida, mana, AG, dano, defesa | tabela 4 | MU | ❌ |
| `MaxStatValue` | 32 767 | MU | ❌ |
| `RecoveryInterval` | 3 s | MU (OpenMU `Regeneration.Interval`) | ✅ |
| `MoveSpeed` | 5,0 para todas (era 5,5; foi a 6,8 e voltou; `movimento-e-camera.md`) | Kezor (decidido em 2026-12-10) | ❌ |
| `BasicRange` por classe | 1,9 a 8 u | Kezor | ⚠️ |
| `CombatSeconds` | 5 s | Kezor | ⚠️ |

---

## 8. Acceptance Criteria

**What Exists**:
- ✅ Sete classes com atributos, fórmulas e skills próprias, cobertas por `ClassTests` (12 testes, ex.: `EveryClassDealsDamageAtLevel100`), `CharacterTests` e `MuMechanicsTests`.

**What's Missing**:
- ✅ Atributo Comando do Comandante (sistema 26 do índice): no código desde 2026-12-02 (§3.4).

**Critérios testáveis** (design-review 2026-11-29; cada um vira um teste de EditMode). Todos com teste em 2026-11-30 (`ClassCriteriaTests`):
- [x] Guardião no nível 1 com os atributos iniciais (VIT 25, ENE 10): vida máxima 112 e mana máxima 20.
- [x] Arcanista no nível 1 com os atributos iniciais (VIT 15, ENE 30): vida máxima 61 e mana máxima 62.
- [x] Cada classe ganha os pontos por nível da tabela 3.1 (5 ou 7) a cada nível.
- [x] `AddPoints` recusa quantidade ≤ 0, acima dos pontos livres ou que leve o atributo acima de 32 767, e não muda nada.
- [x] Não existe comando para tirar pontos de um atributo.
- [x] Num golpe de jogador de 100 de dano com SD cheio, o SD perde 90 e a vida perde 10.
- [x] O SD recarrega 10% do máximo por segundo só na zona segura e só depois de 6 s sem apanhar; fora dela, não recarrega.
- [x] A cada 3 s a mana sobe 3,7% do máximo (mínimo 1).
- [x] As sete classes andam a 5,5 u/s.
- [x] Morto, o SD fica em 0 e não recarrega.

**Definition of Done**:
- [x] Atributo Comando implementado para o Comandante (atributo, pontos, save e janela; os efeitos entraram depois, story combate-e-skills 003).
- [x] `docs/MECANICAS_MU.md` §1–3 atualizado (nota de estado em 2026-12-02; as colunas "hoje" ficam como o antes do PR).
- [x] Intervalo de 3 s da recuperação conferido com o OpenMU (2026-12-02). Diferença que fica: no MU o herói **sentado** recupera vida (3% a cada 5 s) e mais mana; o Kezor não tem a ação de sentar, então a vida só volta por poção, opção ou bônus.

---

## Open Questions and Follow-Up Work

1. ~~Velocidade de movimento por classe~~: **decidido**, igual para todas (Alex Lima, 2026-11-29).
2. ~~Redistribuir pontos~~: **decidido**, não existe (Alex Lima, 2026-11-29).
3. ~~Comando~~: **decidido**, desenho na seção 3.4 (Claude, a pedido de Alex Lima, 2026-11-29). Requisitos por skill e fórmula dos estandartes conferidos no OpenMU e aplicados em 2026-12-02 (§3.4).

## Version History

| Date | Author | Changes |
|------|--------|---------|
| 2026-11-29 | Claude (reverse-doc) | Documentação inicial a partir do código |
| 2026-11-29 | Alex Lima / Claude | Velocidade igual, sem redistribuir pontos, desenho do Comando |
| 2026-11-29 | Claude | Revisão cruzada: bônus de Comando no limite da guilda |
| 2026-11-29 | Claude | Design review (lean): critérios testáveis, arredondamento, dependências com direção |
| 2026-12-10 | Alex Lima / Claude | Classe única: só o Guardião Rúnico; as outras 6 classes saíram do código (o Comando e o §3.4 ficam como histórico) |

*This document was generated by `/reverse-document design Assets/Scripts/Core/Characters`*
