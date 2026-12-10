# PvP aberto com karma — Design Document

**Status**: Implementado (Direção 2.0, `direcao-mundo-aberto.md` área 2)
**Data**: 2026-12-10
**Substitui**: os graus de PK com tempo de `party-and-pk.md` §3.5–3.7 (o resto daquele GDD continua valendo)
**Código**: `Character.cs` (karma), `PvpRules.cs` (`CountsAsPk`, `FlagsAttacker`), `PkPenalty.cs`, `GameServer.cs`
**Testes**: `KarmaTests.cs`, `PkPenaltyTests.cs`, `MuMechanicsTests.cs`

## Overview

Fora da vila qualquer herói de nível 6+ pode atacar outro (grupo, guilda e aliança continuam protegidos). Quem bate num
herói que não é caótico levanta a **bandeira de combate** (nome roxo, 30 s). Matar um **inocente** (sem karma e sem
bandeira) dá **karma** e deixa o herói **caótico** (nome vermelho). O karma não some com o tempo: só caçando monstros.

## Player Fantasy

"O mundo é perigoso, mas quem mata inocentes paga caro." O jogador decide se revida (e levanta a própria bandeira) ou se
foge; o caótico carrega a dívida e o risco de perder itens até pagá-la caçando.

## Detailed Rules

### 3.1 Estados do nome (campo `Infamy` do snapshot)
| Valor | Estado | Cor | Quando |
|---|---|---|---|
| 0 | Inocente | normal | sem karma e sem bandeira |
| 1 | Em combate | roxo `#c48cff` | bateu em alguém não caótico há menos de 30 s |
| 2 | Caótico | vermelho `#ff5a5a` | karma > 0 |
| 3 | Caótico (karma alto) | vermelho-escuro `#c22a2a` | karma ≥ 1000 |

### 3.2 Bandeira de combate
Todo golpe que acerta (ataque ou skill) num herói **não caótico** renova a bandeira do atacante por 30 s. Não levanta
bandeira: bater em caótico, guerra de guildas, Arena, batalha do cerco.

### 3.3 Karma
Matar um herói dá karma quando a vítima é inocente, não há guerra entre as guildas e não é legítima defesa (a vítima não
bateu no assassino nos últimos 60 s). Matar quem está com bandeira ou caótico não dá karma.

### 3.4 Pagar o karma
Cada monstro que dá experiência ao caótico queima karma. Ao zerar: "Seu karma foi pago". Os abates (`PkCount`) ficam
para sempre na ficha.

### 3.5 Penalidades do caótico
- Ao morrer (para monstro ou herói, menos na guerra e no cerco) pode deixar cair um item não vinculado, sem dono.
- Não usa o teleporte (`WARP`); os portais continuam abertos.

## Formulas

- Karma do abate `n` (0-based) = min(2000, 240 + 60·n). Ex.: 1º = 240, 2º = 300, 5º = 480.
- Karma queimado por monstro = 1 + nível do monstro / 50 (divisão inteira). Ex.: monstro 100 → 3; 1º abate (240) ≈ 80 monstros.
- Chance de perder item = min(60%, 10% + 3%·abates). Ex.: 1 abate → 13%; 17+ abates → 60%.
- Teto do karma: 100.000.

## Edge Cases

- Saves antigos com graus de PK (`infamy` 1–3): cada grau vira um abate, com o karma correspondente.
- A bandeira não é salva: ao relogar o herói volta inocente (o karma é salvo).
- Duas pessoas que se batem ficam as duas com bandeira: quem morrer não dá karma a ninguém.
- Caótico no nível máximo sem ganho de experiência ainda queima karma ao matar monstros.

## Dependencies

Grupo/guilda/guerra (`IPvpContext`), Arena e Cerco (regras próprias), Persistência (`karma`, `pkcount`), Interface (cor
do nome, ficha do alvo, janela do personagem, minimapa).

## Tuning Knobs

| Botão | Onde | Faixa segura | Efeito |
|---|---|---|---|
| `FlagSeconds` | `Character` | 15–60 s | janela para revidar sem karma |
| `KarmaBase`, `KarmaPerPk`, `KarmaPerKillCap` | `Character` | 100–500, 20–120, 1000–5000 | peso de cada abate |
| `KarmaBurnFor` | `Character` | 1–10 por monstro | tempo de "redenção" |
| `BaseChance`, `ChancePerPk`, `MaxChance` | `PkPenalty` | 5–20, 1–5, 30–80 | risco do caótico |

## Acceptance Criteria

- [x] Bater num inocente deixa o atacante roxo por 30 s; depois volta ao normal sem karma.
- [x] Matar um inocente dá karma (vermelho); matar quem tem bandeira não dá.
- [x] Caçar monstros paga o karma; o tempo sozinho não paga.
- [x] Caótico não usa o teleporte; pode deixar cair item ao morrer.
- [x] Save antigo com grau de PK vira karma.
