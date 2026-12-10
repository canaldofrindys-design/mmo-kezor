# Conjuntos de armadura, joias, montarias e mascotes — Design Document

> **Decisão de 2026-12-10: classe única.** O jogo recomeça só com o **Guardião Rúnico**. Arcanista do Véu, Patrulheiro
> Selvagem, Lâmina Arcana, Comandante do Estandarte, Invocadora de Ecos e Punho de Brasa saíram do código com as skills,
> conjuntos, armas, asas de classe, profissões e ramos da Ascensão. O que este documento diz dessas classes fica como
> histórico e não vale para o jogo atual (`docs/DESIGN.md`, seção "Classe: só o Guardião Rúnico").

> **Documentado a partir do código** (bloco autônomo de 2026-12-02, com a autorização de Alex Lima para aplicar as recomendações).
> Sistemas 8 e 9 do `systems-index.md` estavam implementados sem GDD; este documento registra as regras como estão no código
> (`ArmorSets.cs`, `ItemDatabase.cs`, `Character.cs`, `GameServer.cs`) e no `docs/DESIGN.md`. Nenhum número foi mudado aqui.

---
**Status**: Designed (documentado do código; aguardando revisão de Alex)
**Author**: Claude
**Date**: 2026-12-02
**Implementation Status**: Implemented
**Systems**: 8 (Conjuntos de armadura) e 9 (Joias, montarias e mascotes)

## Summary

Quatro tipos de equipamento ficam em volta da arma e da armadura: o **conjunto** (as cinco peças iguais dão um bônus a mais), as
**joias** (amuleto e dois anéis, só atributos), a **montaria** (velocidade fora do combate) e o **mascote** (um efeito passivo). Só as
peças de conjunto se desgastam; joias, montarias e mascotes nunca quebram e nunca levam runa.

## Overview

- **Conjunto**: elmo, armadura, calças, luvas e botas do mesmo conjunto, todas com durabilidade acima de 0, ativam o bônus.
  Quatro peças não dão nada. O nível de runa das peças não muda o bônus.
- **Joias**: slots Amuleto, Anel 1 e Anel 2. Dão vida, mana, redução de dano e dano. Ocupam 1×1 na grade.
- **Montaria**: slot próprio; a tecla X (comando `MOUNT`) monta e desmonta. Montado, o herói anda mais rápido. Lutar desmonta.
- **Mascote**: slot próprio; o Diabrete recolhe itens e dá ouro, o Lume protege.

## Player Fantasy

"Fechei o conjunto." A quinta peça é um momento: o herói muda de silhueta (sets dos heróis) e o número sobe de uma vez. As joias e
o mascote são o toque pessoal da build; a montaria é o conforto de quem já tem ouro para gastar.

## Detailed Design

### 3.1 Conjuntos

- 29 conjuntos. Quatro antigos de qualquer classe permitida (Couro: todas; Escamas: Guardião e Patrulheiro; Véu: Arcanista; Placas
  Rúnicas: Guardião), quatro de classe da 1ª leva (Trama Arcana, Bastião, Véu dos Ecos, Couro Ígneo) e três por classe nos sets dos
  heróis (PR #23), com nível de drop 15, 45 e 65. A tabela completa dos bônus está no `docs/DESIGN.md` ("Conjuntos de armadura") e em
  `ArmorSets.Bonus`.
- O conjunto ativo é o da **armadura** (peitoral): conta-se quantas das cinco peças são daquele conjunto e têm durabilidade.
- Bônus possíveis: defesa fixa, taxa de defesa (%), redução do dano recebido (%), dano (%) e poder mágico (%).
- O tooltip mostra "Conjunto X (5 peças): ..." e quantas peças estão vestidas.
- Acima do 65 não há conjunto novo (os do 120+ são da fase de arte, `items-high-tier.md` Q1). Até lá, o conjunto de nível 65 de cada
  classe volta em cada faixa do roteiro (140, 210, 260, 310) com defesa escalada e a cor da faixa; é o mesmo conjunto, então misturar
  faixas também fecha o bônus (`items-high-tier.md` §3.5, desde 2026-12-02).

### 3.2 Joias

| Joia | Slot | Efeito | Requisito | Onde |
|---|---|---|---|---|
| Anel do Pulso Vivo | anel | vida +60 | 10 | loja, drop 8+ |
| Anel da Maré Arcana | anel | mana +50 | 10 | loja, drop 8+ |
| Anel de Basalto | anel | −4% de dano recebido | 15 | loja, drop 12+ |
| Anel da Brasa Afiada | anel | dano +5% | 30 | só drop, 28+ |
| Anel da Geada Rubra | anel | vida +150, −7% de dano recebido | 80 | só drop, 80+ |
| Anel do Ossário | anel | vida +220, −9% de dano recebido | 130 | só drop, 150+ |
| Selo do Rei Partido | anel | vida +400, −12% de dano recebido, dano +8% | 300 | só o Rei Partido |
| Amuleto do Lume | amuleto | vida +120, −3% de dano recebido | 20 | loja, drop 18+ |
| Amuleto da Cinza Rúnica | amuleto | mana +80, dano +6% | 40 | só drop, 36+ |
| Amuleto do Coração do Colosso | amuleto | vida +220, dano +10% | 100 | só chefes das faixas 4 e 5 |
| Amuleto da Miragem de Sal | amuleto | vida +300, mana +120, dano +12% | 210 | só drop, 230+ |

- O anel entra no primeiro dedo livre; com os dois ocupados, troca o Anel 1.
- Joia cai com 1,2% de chance (chefe 25%) de monstro até o nível dele + 5, como as outras peças (`monsters-and-drops.md` §3.1).
- Não se desgasta, não leva runa, sorte, skill nem opção excelente.

### 3.3 Montarias

| Montaria | Velocidade | Requisito | Preço (loja da Tália) |
|---|---|---|---|
| Lagarto de Basalto | +35% | nível 20 | 1 500 000 |
| Lobo de Brasas | +60% | nível 50 | 6 000 000 |

- `MOUNT` (tecla X) monta se houver montaria equipada e o herói estiver de pé; de novo desmonta.
- Atacar, usar skill (com alvo ou utilitária), cair, trocar de mapa ou tirar a montaria desmonta.
- O servidor move o herói: a velocidade montado é do servidor, o cliente não a decide.
- Montado, o limite de passo da vila não vale (`maps-and-events.md`); a pé, na área segura, o passo fica no da vila.
- A velocidade soma com buffs, auras e a Ascensão (multiplicando, ver Fórmulas).

### 3.4 Mascotes

| Mascote | Efeito | Requisito | Preço |
|---|---|---|---|
| Diabrete de Cinza | recolhe os itens do dono no chão a até 6 m, a cada 0,5 s; ouro dos monstros +10% | nível 10 | 300 000 |
| Lume Guardião | defesa +15 e −5% de dano recebido | nível 25 | 800 000 |

- O Diabrete só recolhe o que o dono pode pegar (drop dele ou do grupo dele, ou já liberado depois da reserva), no mesmo mapa, e para
  na primeira peça que não cabe na grade.
- O efeito vale enquanto o mascote está no slot; morto, o Diabrete não recolhe.

## Formulas

| Fórmula | Expressão | Exemplo |
|---|---|---|
| Conjunto ativo | `Complete = set(armadura)` se as 5 peças são do set e têm durabilidade > 0 | 4 peças + 1 quebrada: sem bônus |
| Defesa com conjunto | `(defesa base + itens + b.Defense) / 2` (a metade do MU vem depois do bônus) | Soberano: +42 na soma, +21 na defesa final |
| Taxa de defesa | `taxa + ⌊taxa × b.DefenseRatePercent / 100⌋` | taxa 200 com Sentinela Rubra (18%): 236 |
| Poder mágico | `mágico + ⌊mágico × (b.MagicPercent + outros %) / 100⌋` | 300 com Arquimago (28%): 384 |
| Velocidade | `base × (1 + montaria% / 100) × (1 + (buff + aura + Ascensão)% / 100)` | base 5,0 m/s (era 5,5; 6,8 por algumas horas), Lobo (+60%), sem buff: 8,0 m/s |
| Ouro com Diabrete | `ouro + ⌊ouro × 10 / 100⌋` | 1 000 → 1 100 |

Variáveis: `b` = bônus do conjunto ativo (`ArmorSets.Bonus`); `%` em inteiros. A redução de dano das joias, do conjunto e do Lume
soma na mesma `DamageReductionPercent` do herói (limites em `combat-and-skills.md`).

## Edge Cases

- **Peça quebrada (durabilidade 0)**: o conjunto perde o bônus até o conserto; a peça abaixo de 20% só perde metade dos status dela
  e o bônus continua.
- **Peças de dois conjuntos**: vale só o conjunto do peitoral; sem peitoral não há conjunto.
- **Conjunto de outra classe**: não dá para vestir (requisito de classe do item), então não fecha.
- **Montar caído ou sem montaria**: "você está caído" e "nenhuma montaria equipada".
- **Tirar a montaria montado**: desmonta na hora.
- **Diabrete com a grade cheia**: o item fica no chão; nada se perde.
- **Dois anéis iguais**: permitido, os efeitos somam.
- **Mascote na Arena e no cerco**: o Lume vale (é defesa); o Diabrete recolhe o que for do dono, como em qualquer mapa.

## Dependencies

| Sistema | Direção | Interface |
|---|---|---|
| Itens e banco de itens (5, `items-and-forge.md`) | este depende | `ItemDefinition.Set`, `Jewel*`, `MountSpeedPercent`, `Pet` |
| Combate (2, `combat-and-skills.md`) | depende deste | `GetCombatStats` soma conjunto, joias e Lume; ataque e skill desmontam |
| Inventário (10, `inventory-and-vault.md`) | este depende | slots Amuleto, Anel 1, Anel 2, Montaria e Mascote; tamanhos 1×1 e 2×2 |
| Drops (11, `monsters-and-drops.md`) | este depende | joias e peças de conjunto na tabela de drop; ouro +10% do Diabrete |
| Loja de NPC (17, `social-economy.md`) | este depende | Tália vende montarias, mascotes e joias comuns |
| Visual do herói (24) | depende deste | sets dos heróis, montaria e mascote no snapshot (`@S`) |

## Tuning Knobs

| Knob | Valor | Faixa segura | Afeta |
|---|---|---|---|
| Bônus de cada conjunto | `ArmorSets.Bonus` | defesa 4–50; % 2–30 | força da 5ª peça |
| `MountSpeedPercent` | 35 / 60 | 20–80 | quanto a montaria encurta o caminho |
| `PetCollectRange` | 6 m | 4–10 | alcance do Diabrete |
| `CollectorGoldBonusPercent` | 10 | 5–20 | ouro com o Diabrete |
| `GuardianPetDefense` / `GuardianPetReduction` | 15 / 5% | 10–30 / 3–8% | proteção do Lume |
| Chance de drop de joia | 1,2% (chefe 25%) | 0,5–3% | raridade das joias |

## Acceptance Criteria

- [x] Cada conjunto tem as 5 peças para cada classe que pode vesti-lo (teste `SetTests`).
- [x] 5 peças dão o bônus; 4 não dão (teste `SetTests`).
- [x] Joias mudam vida, mana, resistência e dano; anéis enchem os dois dedos e depois trocam o 1º (teste `JewelryTests`).
- [x] Joias caem, são vendidas e persistem no servidor e no cliente (teste `JewelryTests`).
- [x] Montaria só acelera montado e o servidor valida (teste `GearTests`); montado não tem limite de passo da vila (`MapCriteriaTests`).
- [x] Diabrete recolhe os itens do dono e o Lume soma defesa (teste `GearTests`).
- [ ] Captura do herói montado com mascote e conjunto completo no Unity (`production/qa/evidence/`, com Alex).

## Open Questions and Follow-Up Work

1. **Conjuntos do 120+**: dependem de modelos no Blender (`items-high-tier.md` Q1).
2. **Bônus parcial (2, 3, 4 peças)**: o MU dá bônus por peças; aqui só as 5. Proposta: manter as 5 até o playtest mostrar que
   trocar peça fica ruim demais.
3. **Montaria e mascote acima do 50**: hoje o topo é o Lobo de Brasas. Proposta: uma montaria do roteiro (200+) junto com a arte.

## Version History

| Data | Autor | Mudança |
|---|---|---|
| 2026-12-02 | Claude | Documentado a partir do código (sistemas 8 e 9) |
