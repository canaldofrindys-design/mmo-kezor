# Combate de grupo e alvo travado — Design Document

> **Decisão de 2026-12-10: classe única.** O jogo recomeça só com o **Guardião Rúnico**. Arcanista do Véu, Patrulheiro
> Selvagem, Lâmina Arcana, Comandante do Estandarte, Invocadora de Ecos e Punho de Brasa saíram do código com as skills,
> conjuntos, armas, asas de classe, profissões e ramos da Ascensão. O que este documento diz dessas classes fica como
> histórico e não vale para o jogo atual (`docs/DESIGN.md`, seção "Classe: só o Guardião Rúnico").

**Status**: Implementado (Direção 2.0, `direcao-mundo-aberto.md` área 4)
**Data**: 2026-12-10
**Código**: `GameServer.Assist.cs`, `GameServer.Skills.cs` (cura de grupo, provocação), `Combat.cs` (skills 60–63),
`Character.HasSkill` (skills de profissão), `Client/KezorGame.Target.cs`
**Testes**: `GroupCombatTests.cs`

## Overview

O combate passa a girar em torno do **alvo travado** e de **papéis no grupo**. Tab trava no monstro mais perto, os
números usam as skills direto no alvo, Y assiste o líder. Cada profissão de suporte ganha a skill que define o papel:
cura (Sineira), cura do grupo (Oráculo), grito de defesa (Arauto) e provocação (Baluarte).

## Player Fantasy

"O Baluarte provoca, a Sineira cura, o resto bate no alvo do líder." Grupos organizados matam mais rápido e sobrevivem
a monstros que um herói sozinho não segura.

## Detailed Rules

### Controles (cliente)
| Tecla | Ação |
|---|---|
| Tab | trava no monstro vivo mais perto (a até 25 m); de novo, passa para o próximo por distância |
| F | ataca o alvo travado (`ATTACK`) |
| 1–0 | escolhe o atalho e, com alvo travado, usa a skill nele (buffs/curas sem alvo saem direto) |
| Y | `ASSIST` no líder do grupo (ou no primeiro membro, se o líder for você) e trava no alvo dele |
| clique | continua igual: clique trava e ataca; botão direito usa a skill do atalho |

O alvo solta sozinho quando morre ou some.

### Assistir (`ASSIST <membro>`)
Só membro do mesmo grupo e mapa. O servidor pega o alvo que o membro está atacando e começa o ataque (as mesmas regras do
`ATTACK`). Responde `OK alvo <id>` ou o motivo.

### Skills de profissão
Ficam fora da lista da classe de base; o herói as tem quando chega ao ofício e caminho delas (entram nos atalhos livres).

| Id | Skill | Profissão | Efeito |
|---|---|---|---|
| 60 | Badalada Curativa | Invocadora, caminho 1, 1º ofício | cura 30 + ENE/3 no aliado mais ferido a 8 m; recarga 1,5 s |
| 61 | Coro da Aurora | Invocadora, caminho 1, 2º ofício | cura 20 + ENE/4 em todo o grupo a 10 m; recarga 6 s |
| 62 | Grito de Reunião | Comandante, caminho 1, 1º ofício | grupo a 10 m: +15 de defesa por 30 s; recarga 20 s |
| 63 | Desafio Rúnico | Guardião, caminho 1, 1º ofício | monstros a 6 m passam a atacar o herói; recarga 8 s |

## Formulas

- Cura = (base + ENE/div) × (1 + Maestria%) × (1 + cura% da profissão). Ex.: Oráculo do Sino (cura +24%), ENE 200,
  Coro: (20 + 50) × 1,24 = 86 por membro.
- Provocação: todo monstro vivo, sem dono, não estrutura, no mesmo mapa e a até `AreaRadius`.

## Edge Cases

- Assistir quem não está atacando: "X não está atacando nada". Fora do grupo ou de outro mapa: recusado.
- Provocação não puxa ecos de outros heróis nem estruturas do cerco.
- Coro sem grupo cura só o próprio herói.

## Dependencies

Profissões (gate das skills), Grupo (`_partyOf`), IA de monstros (`TargetId`, `BroadcastAggro`), HUD (quadro do alvo
usa `SelectedTarget`).

## Tuning Knobs

`TabRange` (15–40 m), valores e recargas das skills 60–63 em `Combat.cs`, `HealPercent` das profissões.

## Acceptance Criteria

- [x] Skill de profissão só aparece no ofício e caminho certos; entra no atalho ao trocar de profissão.
- [x] Coro cura todo o grupo ao alcance com o bônus da profissão e não cura quem está longe.
- [x] Desafio Rúnico faz o monstro perto mudar o alvo para o herói e respeita a recarga.
- [x] `ASSIST` recusa quem não é do grupo e devolve o alvo do membro.

## Bônus por papéis (experiência)

Implementado em `Party.RoleBonusPercent` e `ProfessionDefinition.PartyRole`; testes em `GroupCombatTests`.

- Papéis-chave vêm do **caminho 1** de quatro classes: linha de frente (Guardião e Punho de Brasa), cura (Invocadora) e suporte
  (Comandante). Os outros caminhos contam como dano. Herói sem profissão não tem papel.
- Com **3 ou mais** membros no alcance, cada papel-chave diferente soma **+10 pontos** ao % de experiência do grupo
  (máximo +30). Exemplo: grupo de 5 com classes diferentes = 300% + 30% = 330%.
- **Tuning:** `RoleBonusPerKeyRole` (5–15), `RoleBonusMinMembers` (2–4).
