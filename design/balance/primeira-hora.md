# Primeira hora de um jogador novo (simulada)

> Medição do Claude (bloco autônomo de 2026-12-02, bloco 2), para o guia da primeira hora (`design/gdd/first-hour-guide.md`).
> Ferramenta: `dotnet run -c Release --project Build/Sim -- novato --minutes 60 --exp 10` (ou `--exp 1`).

## Como o simulador joga

Herói novo de cada classe, com o kit inicial. Caça no Vale o monstro mais forte que não passa do nível dele + 1, distribui os pontos
a cada nível pela tela (`ADD`, e depois a divisão do GM KIT), usa a skill de dano, pega o que cai perto e veste o que for melhor,
bebe poção (Q) abaixo de 40% da vida e, sem poção, volta à vila, compra até 30 Poções Rubras e espera a vida voltar.

**Limites.** Ele se teleporta para perto do monstro (o tempo de caminhada não entra: é o tempo mínimo). Só caça no Vale.

Desde a segunda medição ele **puxa um monstro por vez**: entre os do nível mais alto que caça, escolhe o que tem menos vizinhos
dentro do alcance de aggro e chega pelo lado de fora do grupo. A primeira medição parava no meio do grupo de 5 ou 6 monstros (ainda
disponível com `--pack`), e por isso o número de poções saía inflado.

## Resultado (60 minutos)

| Classe | Taxa 1× (90 min) | Taxa 10× (60 min) |
|---|---|---|
| Guardião | nível 10 | nível 17 a 20 |
| Arcanista | nível 10 | nível 13 |
| Patrulheiro | nível 11 | nível 16 a 20 |
| Lâmina | nível 14 | nível 20 em 7 min |
| Comandante | nível 10 | nível 20 em 39 a 53 min |
| Invocadora | nível 10 | nível 13 a 18 |
| Punho de Brasa | nível 13 | nível 20 em 9 a 13 min |

(Duas rodadas a 10× com pequenas mudanças de posição deram as faixas mostradas.)

### Segunda medição: puxando um por vez

| Classe | Taxa 1× (60 min) | Taxa 10× (60 min) | Poções/h a 10× |
|---|---|---|---|
| Guardião | nível 9, 5,2 abates/min | nível 19 | 411 |
| Arcanista | nível 9, 5,3/min | nível 19 | 358 |
| Patrulheiro | nível 9, 5,4/min | nível 20 em 35 min | 124 |
| Lâmina | nível 12, 8,1/min | nível 20 em 5 min | 17 |
| Comandante | nível 10, 9,9/min (26 min esperando a vida) | nível 20 em 27 min | 234 |
| Invocadora | nível 9, 5,3/min | nível 19 | 328 |
| Punho de Brasa | nível 10, 6,0/min | nível 20 em 9 min | 45 |

Puxando um por vez, **Arcanista e Invocadora chegam ao nível 19 na primeira hora a 10×** (antes, 13). O buraco entre a Tecelã (14) e
a Ossada (22) continua o trecho mais lento, mas não trava o guia. A 1× as classes ficam juntas (5 a 10 abates por minuto, nível 9 a 12
em uma hora). **Decisão (Claude, 2026-12-02):** não mexer no balanço do começo agora. A diferença da Lâmina e do Punho a 10× vem de
subirem de faixa mais cedo e pegarem o monstro mais forte antes; o ritmo das outras cabe na primeira hora. O número que decide é o do
playtest real (ver Próximo passo).

## Leitura (primeira medição, no meio do grupo)

1. **A 10×, a taxa recomendada para o lançamento** (`horas-por-faixa.md`), o guia cabe na primeira hora para as classes de corpo a
   corpo: nível 20 entre 7 e 57 minutos. A 1× o guia leva várias sessões (a conta de `horas-por-faixa.md` dá 1,6 h do 1 ao 20 com
   4 abates por minuto; o simulador, sem caminhar, fica no nível 10 a 14 em 90 minutos).
2. **Arcanista e Invocadora são as mais lentas no começo** (nível 13 em 60 minutos a 10×). Do 13 ao 21 só há a Aranha Tecelã (14) no
   Vale; a Ossada Errante (22) vem depois. É o trecho em que elas mais bebem poção.
3. **O passo 6 do guia (equipar um item)** só fecha quando o jogador veste algo. Quem nunca veste nada fica parado no passo 6 e não
   recebe os prêmios dos passos de nível. Fica assim: vestir o que cai é uma das coisas que o guia ensina.
4. **Ouro**: nenhuma classe ficou sem ouro para poções (sobram de 9 mil a 90 mil depois de comprar centenas).

## Próximo passo

Medir no playtest de verdade (herói novo, sem GM) quanto tempo leva do 1 ao 20 e quantas poções foram usadas, para trocar a
estimativa do simulador por um número real.
