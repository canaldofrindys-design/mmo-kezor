# Horas por faixa de nível (1 ao 400)

> **Proposta do Claude** (bloco autônomo de 2026-12-02). Responde à Open Question 4 de `design/gdd/progression.md` ("meta de horas
> por faixa de nível, a definir com os GDDs dos mapas do roteiro"). Todos os números saem das fórmulas do código; a única
> suposição é o ritmo de abates, e ela está escrita.

**Fonte**: `Character.TotalExpForLevel`, `GameServer.BaseExpFor` (× 1,25, a média do sorteio de 1,0 a 1,5), os níveis dos monstros
comuns de todos os mapas (sem chefes nem eventos). Script: `Tools/balance/horas-por-faixa.py`.

## Suposições

| Suposição | Valor | Por quê |
|---|---|---|
| Monstro caçado | o comum de nível mais alto que não passe do nível do herói + 5 | é o que rende mais sem perder o bônus |
| Ritmo | 4 abates por minuto, sozinho | 15 s por monstro do próprio nível com equipamento da faixa. **Medido em 2026-12-02** (`ritmo-de-abates.md`): vale até o 60; do 100 em diante o simulador dá 1 a 2 por minuto |
| Grupo e taxa | sem grupo, taxa 1× (`--exp 1`) | o MU oficial |

Com 8 abates por minuto (área, grupo bom) as horas caem pela metade. A taxa do servidor (`--exp` ou `KEZOR_EXP`) divide todas.

## Resultado (um ciclo, do 1 ao 400)

| Faixa | Abates | Abates por nível | Horas (1×) | Horas (10×) | Acumulado (1×) | Acumulado (10×) |
|---|---|---|---|---|---|---|
| 1–20 | 386 | 20 | 1,6 | 0,2 | 2 | 0,2 |
| 20–45 | 1.037 | 41 | 4,3 | 0,4 | 6 | 0,6 |
| 45–80 | 1.911 | 55 | 8,0 | 0,8 | 14 | 1,4 |
| 80–120 | 2.039 | 51 | 8,5 | 0,8 | 22 | 2,2 |
| 120–160 | 1.875 | 47 | 7,8 | 0,8 | 30 | 3,0 |
| 160–200 | 1.824 | 46 | 7,6 | 0,8 | 38 | 3,8 |
| 200–250 | 2.257 | 45 | 9,4 | 0,9 | 47 | 4,7 |
| 250–300 | 4.019 | 80 | 16,7 | 1,7 | 64 | 6,4 |
| 300–400 | 38.657 | 387 | 161,1 | 16,1 | 225 | 22,5 |

## Leitura

1. **Do 1 ao 300 o ritmo é plano**: 41 a 55 abates por nível em todo mapa do roteiro, de 8 a 9 horas por faixa (1×). Isso era o
   objetivo dos GDDs dos mapas e se confirma com a conta de todos os níveis, não só o do meio de cada faixa.
2. **O 300–400 é 72% do ciclo** (161 de 225 horas). É a parcela do MU acima do 256 (`1000·(N−247)·(N−256)²`), de propósito
   (`map-broken-citadel.md` Open Question 1). No MU oficial essa é a parte de meses.
3. **Renascimentos**: o herói renasce no 400 e volta ao 1 com 500 pontos a mais por renascimento, então cada ciclo seguinte é mais
   rápido no começo, mas o 300–400 continua mandando. Com 50 renascimentos a 1× seriam mais de 11 000 horas: por isso servidores
   privados com renascimento usam taxa alta.

## Proposta de meta

| Item | Meta | Como se chega |
|---|---|---|
| Faixas do 1 ao 300 | 6 a 10 h cada a 1× (≈ 1 h a 10×) | já está assim; mudar só se o playtest medir ritmo muito diferente de 4/min |
| Faixa 300–400 | a do MU (≈ 160 h a 1×) | manter; se Alex quiser acelerar, a taxa do servidor ou um bônus de exp da Cidadela |
| Taxa do servidor de lançamento | **10×** | um ciclo em ≈ 22 h de caça; 50 renascimentos em meses, não anos |

A taxa de lançamento é decisão de Alex (operação do servidor, não regra do jogo). O número entra como recomendação no
`kezor.env` do VPS (`KEZOR_EXP=10`); nada muda no código.

## Para medir no playtest

- Primeira medição no servidor (simulador, sem playtest): `ritmo-de-abates.md`. Do 100 ao 400 as horas desta tabela ficam de 2 a 4
  vezes maiores enquanto a vida e a defesa dos monstros não forem revistas (recomendação lá).

- Abates por minuto reais em cada faixa (o `/soak` e o log do servidor já contam abates por herói).
- Se o ritmo real for muito acima de 4/min, a faixa 1–120 vai sentir rápida demais; o ajuste fica na taxa, não na curva.
