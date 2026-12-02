# A primeira runa na primeira sessão

> **Pergunta** (`design/player-journey.md`, Open Questions): com a taxa normal (sem o ×5 da fatia), a primeira runa cai na
> primeira sessão de 1 a 2 h? **Autor**: Claude (bloco autônomo de 2026-12-02). **Fonte dos números**: `DropSystem.Roll`
> (`Assets/Scripts/Core/World/Drops.cs`).

## Regra do código

| Item | Valor | Onde |
|---|---|---|
| Chance de runa por abate de monstro comum | 25 por mil (2,5%), vezes `RuneDropRate` (1 no jogo normal, 5 na fatia) | `DropSystem.RuneChancePerMil` |
| Qual runa | sorteio entre 5 casas: Cristal do Vórtice (2 casas), Runa Vital, Runa do Eclipse, Runa da Aurora | `DropSystem.RunePool` |
| Chance de Runa do Eclipse por abate | 2,5% × 1/5 = **0,5%** | — |
| Ritmo de abates | 4 por minuto, sozinho (suposição de `horas-por-faixa.md`; o simulador confirma até o nível 60 e dá 1 a 2 do 100 em diante, ver `ritmo-de-abates.md`) | — |

A chance não depende do nível do monstro, então vale do Vale ao fim do roteiro.

## Fórmula

`P(pelo menos uma em n abates) = 1 − (1 − p)^n`, com `n = 4 × minutos` e `p` = 0,025 (qualquer runa) ou 0,005 (Eclipse).

| Sessão | Abates | Alguma runa | Runa do Eclipse | Runas esperadas |
|---|---|---|---|---|
| 30 min | 120 | 95,2% | 45,2% | 3,0 |
| 1 h | 240 | 99,8% | 69,9% | 6,0 |
| 1 h 30 | 360 | > 99,9% | 83,5% | 9,0 |
| 2 h | 480 | > 99,9% | 91,0% | 12,0 |
| 1 h na fatia (×5) | 240 | 100% | 99,8% | 30,0 |

**Conferido com o código** (`DropSystem.Roll` de verdade, Lodo Musgoso nível 2, `SystemRandom(11)`, 20 000 sessões por linha):

| Abates | Alguma runa | Runa do Eclipse | Runas por sessão |
|---|---|---|---|
| 120 | 95,1% | 45,3% | 2,99 |
| 240 | 99,7% | 70,0% | 5,97 |
| 360 | 100,0% | 83,2% | 8,97 |
| 480 | 100,0% | 90,9% | 11,97 |
| 240 (×5) | 100,0% | 99,8% | 30,06 |

A simulação bate com a fórmula (diferença ≤ 0,3 ponto).

## Conclusão

- **Alguma runa cai na primeira sessão** de 1 a 2 h praticamente sempre, com a taxa normal. O pilar "a runa é o momento" aparece.
- **A primeira Runa do Eclipse** (a que leva ao +7 e ao +8, com o risco de voltar a +0) cai em 7 de cada 10 sessões de 1 h e em 9 de cada 10 de 2 h. O jogador que
  não tiver sorte na primeira sessão tem a Aurora para subir até +6 e a Vital para a opção.
- **Recomendação: manter a taxa normal** (2,5%, `RuneDropRate` 1) no lançamento; o ×5 fica só na fatia. O número a medir no
  playtest é o ritmo de abates: com 2 abates por minuto (herói fraco ou mapa vazio de monstros), o Eclipse em 1 h cai para 45%.
