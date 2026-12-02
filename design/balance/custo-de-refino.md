# Custo esperado de refino (+0 ao +15)

> **Balance check do Claude** (bloco autônomo de 2026-12-02). Fecha o item "`/balance-check` no custo esperado de refino" de
> `design/gdd/items-and-forge.md` e responde à Open Question 2 de `design/gdd/items-high-tier.md` (teto do fator de custo).

**Fonte**: `RuneService` (Aurora 100% até +6; Eclipse 50%, 75% com Sorte; falha em +7/+8 volta a +0, abaixo cai 1),
`SuperiorRefineRecipe` (+10 a +15: 60/55/50/45/40/35%, Sorte +25, máximo 75%; falha destrói o item), `ForgeCost`
(`1 + nível de drop ÷ 50`, teto no 100). Script: `Tools/balance/custo-de-refino.py`.

## Suposições

- Runas pelo `Value` do banco de itens: Aurora 9 M, Eclipse 6 M, Cristal do Vórtice 0,8 M. É o valor de referência do jogo,
  não o preço do mercado entre jogadores (que ainda não existe).
- Até o +6 o jogador usa a runa mais barata em custo esperado (o script compara Aurora a Eclipse em cada nível).
- Item que quebra no Refino Superior é trocado por outro +9, feito do zero (custo do +9 incluído).

## Resultado

**Até o +9**: 336 M sem Sorte, 132 M com Sorte (em runas).

| Alvo | Chance de ir do +9 ao alvo sem quebrar (sem / com Sorte) | Custo esperado sem Sorte (fator 1 / 3) | Custo esperado com Sorte (fator 1 / 3) |
|---|---|---|---|
| +10 | 60,0% / 75,0% | 590 M / 596 M | 200 M / 206 M |
| +11 | 33,0% / 56,3% | 1,1 B / 1,2 B | 314 M / 331 M |
| +12 | 16,5% / 42,2% | 2,4 B / 2,5 B | 487 M / 527 M |
| +13 | 7,4% / 29,5% | 5,4 B / 5,6 B | 794 M / 874 M |
| +14 | 3,0% / 19,2% | 13,8 B / 14,4 B | 1,35 B / 1,51 B |
| +15 | 1,0% / 11,5% | 39,7 B / 41,4 B | 2,43 B / 2,72 B |

(M = milhões, B = bilhões de ouro equivalente.)

## Leitura

1. **As runas são o custo; o ouro da Forja quase não pesa.** O fator de custo por nível do item (fator 3 = item de nível de drop
   100+) muda o total em 1% a 12%. O conserto é onde o fator pesa de verdade.
2. **A Sorte é o que decide**: o +15 sai 16× mais barato com Sorte (2,4 B contra 39,7 B). Isso segue o MU e dá valor à opção Sorte
   nos drops (10%) e no mercado.
3. **"Chance de levar +9 a +15 sem Sorte ≈ 1%"** (`docs/DESIGN.md`) confere: 1,04%.
4. **Teto do fator** (`items-high-tier.md` Open Question 2): subir o teto de 100 para 310 levaria o +15 com Sorte de uma arma da
   Cidadela de 2,72 B para 3,34 B (+23%) e sem Sorte de 41,4 B para 44,9 B (+9%). A diferença é pequena perto do custo em runas.
   **Recomendação: manter o teto em 100.** Se a economia do fim de jogo precisar de mais escoamento de ouro, o conserto (que
   escala com o fator a cada uso) escoa mais do que a Forja.

## Para medir no playtest

- Quantas runas entram por hora de caça em cada faixa (drop de 2,5% por abate, 4 garantidas nos chefes do roteiro).
- O preço real das runas na loja pessoal (`social-economy.md`), para trocar o `Value` por preço de mercado nesta conta.
