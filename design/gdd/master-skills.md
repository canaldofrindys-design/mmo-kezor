# Maestria de skills (skills de mestre) — Design Document

> **Proposta do Claude** (bloco autônomo de 2026-12-02, com a autorização de Alex Lima para aplicar as recomendações). Sistema 28
> do `systems-index.md`: "Skills de mestre (além da Ascensão, decidido)". Alex decidiu em 2026-11-29 que as skills de mestre do MU
> **entram** e que a Ascensão **não** as substitui (`progression.md` §1). Os números abaixo são proposta e podem mudar sem mexer
> no resto.

---
**Status**: Designed (proposta; aguardando revisão de Alex)
**Author**: Claude
**Date**: 2026-12-02
**Implementation Status**: In Progress (épico `maestria-de-skills`)
**Systems**: 28 (Skills de mestre), 4 (Progressão: Ascensão) e 2 (Combate e skills)

## Summary

No MU, o nível de mestre dá pontos para uma árvore que mistura atributos passivos e reforços de skills. O Kezor já tem a parte
passiva: a Árvore da Ascensão. A Maestria é a outra metade: cada nível de Ascensão dá também 1 ponto de Maestria, gasto em ranks
das skills que o herói conhece. Cada rank deixa aquela skill mais forte e mais barata.

## Overview

- Mesma fonte de progresso da Ascensão (sem barra nova de experiência): níveis de Ascensão 1 a 200.
- Dois bolsos separados: pontos da Árvore (atributos do herói) e pontos de Maestria (skills). Gastar num não tira do outro.
- Cada skill da classe (menos o ataque básico) tem ranks de 1 a 20. O custo do rank sobe a cada 5: dominar uma skill custa 50
  pontos, então os 200 pontos dominam 4 skills ou ficam espalhados. A escolha é a build.
- Permanente como a Ascensão: renascer não apaga.

## Player Fantasy

"Esta é a minha skill." O herói no 400 já é forte; a Maestria deixa ele escolher qual golpe vira a assinatura: a Chuva de Brasas
que limpa a tela, o estandarte que dura o cerco inteiro, o eco que não some.

## Detailed Design

### 3.1 Pontos

- Liberação: junto com a Ascensão (primeiro nível 400).
- `PontosDeMaestria = NívelDeAscensão − GastoNaMaestria`. A Árvore continua com `NívelDeAscensão − GastoNaÁrvore`.

### 3.2 Ranks e custo

| Ranks | Custo por rank | Acumulado no fim da faixa |
|---|---|---|
| 1–5 | 1 | 5 |
| 6–10 | 2 | 15 |
| 11–15 | 3 | 30 |
| 16–20 | 4 | 50 |

Só se compra rank de skill que o herói **tem agora** (`HasSkill`: inata, aprendida pelo livro ou dada pela arma equipada) e que é
da classe dele. Um rank por clique ou `MST LEARN <skill>`.

### 3.3 Efeitos por rank

| Tipo da skill | Efeito por rank | No rank 20 |
|---|---|---|
| Dano (todas) | +2% de dano da skill (multiplica o golpe final) | +40% |
| Todas | −1% de mana | −20% |
| Dano com chaga (DoT) | a chaga também +2% | +40% |
| Dano com lentidão | lentidão +3% de tempo | +60% |
| Buff próprio e de grupo | efeito +3% e duração +3% | +60% |
| Estandarte (aura) | efeito +3% e duração +3% | +60% |
| Invocação (eco) | duração +3% | +60% |

O efeito vale no PvP também (é a skill que ficou mais forte, como no MU).

### 3.4 Redistribuir

`MST RESET` devolve todos os pontos de Maestria pelo mesmo preço da Árvore: 500 mil de ouro por ponto gasto (mínimo 1 milhão).
A Árvore e a Maestria se redistribuem separadas.

### 3.5 Protocolo e cliente

- `MST INFO`, `MST LEARN <skill>`, `MST RESET`.
- O estado vai no `@ASC` (campos 7 e 8): `...;pontos de Maestria;skill:rank,skill:rank`. Cliente antigo ignora os campos.
- Janela da Ascensão (tecla A): botão "Maestria" troca a vista para a lista das skills da classe (ícone, nome, rank n/20,
  efeito atual e custo do próximo rank). Skill que o herói não tem fica apagada; com pontos para o próximo rank, a borda fica em
  brasa. "Redistribuir" segue a vista aberta.
- Save: `asc.mastery` com pares `[skill, rank]`.

## Formulas

| Fórmula | Expressão | Valores |
|---|---|---|
| Custo do rank `r` | `C(r) = ⌊(r − 1) / 5⌋ + 1` | 1, 2, 3, 4 |
| Custo acumulado | `T(r) = Σ C(i), i = 1..r` | `T(5)` = 5, `T(10)` = 15, `T(20)` = 50 |
| Dano | `golpe × (1 + 2r / 100)` | rank 10: ×1,20 |
| Mana | `custo − ⌊custo × r / 100⌋` | Fornalha do Véu (160) no rank 10: 144 |
| Buff, aura, eco, lentidão | `valor + ⌊valor × 3r / 100⌋`, `duração × (1 + 3r / 100)` | Lâmina Ressonante (15%, 15 s) no rank 10: 19%, 19,5 s |

Variáveis: `r` = rank da skill (0–20). Exemplos de build com 200 pontos: 4 skills no 20 (4 × 50); ou 6 skills no 15 (6 × 30 = 180)
mais uma no 10 (15) e outra no 5 (5). A escolha fica com o jogador.

## Edge Cases

- **Skill de arma** (ex.: Redemoinho do Vórtice): só sobe rank com a arma equipada; o rank fica salvo e volta a valer quando a arma
  volta.
- **Livro ainda não lido**: "aprenda <skill> antes de dominá-la".
- **Rank 20**: "<skill> já está no rank máximo".
- **Pontos insuficientes para a faixa**: "o rank 6 pede 2 ponto(s) de Maestria".
- **Save com mais gasto que o nível** (nível reduzido por GM ou arquivo mexido): os ranks mais novos são devolvidos até caber.
- **Skill de outra classe no save**: ignorada no carregamento.
- **Buff pequeno** (ex.: +2 de defesa): o arredondamento para baixo faz o efeito subir aos saltos; a duração sobe sempre.

## Dependencies

| Sistema | Direção | Interface |
|---|---|---|
| Progressão: Ascensão (4, `progression.md`) | este depende | `AscensionState.Level`, `Unlocked`, `Touch()`; mesma janela (tecla A) |
| Combate e skills (2, `combat-and-skills.md`) | este depende | `CombatResolver.Resolve` (multiplicador), `Character.ManaCostOf`, buffs, estandartes, ecos e maldições em `GameServer.Skills` |
| Persistência (21) | este depende | `asc.mastery` no save (`SaveData`) |
| Cerco, Arena e guerras | afetados | skills mais fortes no PvP do 400 |

## Tuning Knobs

| Knob | Valor | Faixa segura | Afeta |
|---|---|---|---|
| `MaxRank` | 20 | 10–30 | teto de cada skill |
| `RanksPerBand` | 5 | 3–10 | quão rápido o custo sobe |
| `DamagePercentPerRank` | 2 | 1–3 | força das skills de dano |
| `ManaCutPercentPerRank` | 1 | 0–2 | economia de mana |
| `BuffPercentPerRank` | 3 | 2–5 | buffs, estandartes, ecos, lentidão |
| Preço de redistribuir | o da Árvore | — | quanto custa mudar de build |

## Acceptance Criteria

- [x] O custo dos ranks é 1/2/3/4 por faixa de 5; o rank 20 custa 50 no total (teste).
- [x] Pontos de Maestria saem do nível de Ascensão e não se misturam com os da Árvore (teste).
- [x] Só skills da classe, conhecidas agora, depois do 400; o ataque básico não tem Maestria; rank 20 é o máximo (teste).
- [x] Mana −1% por rank (Fornalha do Véu 160 → 144 no rank 10) (teste).
- [x] Dano +2% por rank no mesmo sorteio (rank 10 = +20%) (teste).
- [x] Buff +3% de efeito e de duração por rank (Lâmina Ressonante no rank 10) (teste).
- [x] `MST INFO/LEARN/RESET`, `@ASC` com os campos novos lidos pelo cliente, save e carga, redistribuir por ouro (teste).
- [x] Save com mais gasto que o nível devolve os pontos (teste).
- [ ] Janela: aba Maestria com a lista das skills (captura em `production/qa/evidence/`, editor Unity com Alex).

## Open Questions and Follow-Up Work

1. **Fonte dos pontos**: proposta = 1 ponto por nível de Ascensão, sem barra nova. Se Alex preferir uma fonte própria (ex.: missões
   ou renascimentos), só a fórmula da §3.1 muda.
2. **Reforços com efeito novo** (como no MU: skill que ganha alcance, área ou um segundo efeito no rank 20): ficam para depois da
   revisão; hoje todo rank é percentual.
3. **Equilíbrio no PvP**: medir no playtest da Arena com Alex.

## Version History

| Data | Autor | Mudança |
|---|---|---|
| 2026-12-02 | Claude | Proposta inicial (bloco autônomo) |
