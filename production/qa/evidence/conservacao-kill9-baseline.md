# Conservação com queda: linha de base (antes do gravador)

> **Story**: `production/epics/persistencia/story-009-conservacao-com-queda.md` (AC-2, a ferramenta e a primeira medida)
> **Data**: 2026-12-01 · **Quem rodou**: Claude (bloco autônomo), container Linux, SQLite, sem TLS
> **Versão**: protocolo 0.19, gravação ainda direta no repositório (antes da Persistência 007 parte 2)

## Ferramentas novas

- `Kezor.Server --audit --data <pasta>` (ou com `--db`): soma o ouro dos heróis e dos baús e cada item (por tipo e nível, contando a
  pilha) em mochilas, corpo e baús, e imprime um resumo (SHA-256 das somas). Mesmo resumo = mesmas somas. Serve também para o operador
  conferir o banco antes e depois de uma manutenção. Código em `Core/Server/EconomyAudit.cs`, testes em `EconomyAuditTests.cs`.
- `Kezor.Server --autosave <s>` (ou `KEZOR_AUTOSAVE`): intervalo do salvamento automático (padrão 60 s).
- `Kezor.Bots --scenario bau`: cada bot vai até a guardiã e fica guardando e tirando ouro e poções do baú (nada é criado nem destruído).

## Como rodar

```
# 1) linha de base: cria as contas e desliga limpo (SIGTERM salva todo mundo)
Kezor.Server 55990 --data D --max 500 --max-per-ip 0 --autosave 2 &
Kezor.Bots --port 55990 --count 50 --scenario bau --seconds 20 --prefix botv
kill -TERM <servidor>;  Kezor.Server --audit --data D        # resumo de referência
# 2) repetir: liga, bots no baú, kill -9 num momento aleatório, confere
Kezor.Server 55990 --data D ... --autosave 2 &  Kezor.Bots ... --scenario bau &  sleep 8..20;  kill -9 <servidor>
Kezor.Server --audit --data D                                 # tem de dar o mesmo resumo
```

## Resultado

Referência: 50 contas, 50 heróis, ouro 1 000 000, 1 400 itens em 5 tipos/níveis, resumo `75edff0f099cf056`.

| Queda (kill -9) | Ouro nos heróis | Ouro nos baús | Itens | Resumo |
|---|---|---|---|---|
| 20 s | 907 345 | 92 655 | 1 400 | `75edff0f099cf056` |
| 8 s | 897 850 | 102 150 | 1 400 | `75edff0f099cf056` |
| 9 s | 884 837 | 115 163 | 1 400 | `75edff0f099cf056` |
| 18 s | 856 775 | 143 225 | 1 400 | `75edff0f099cf056` |
| 15 s | 822 510 | 177 490 | 1 400 | `75edff0f099cf056` |
| 12 s | 791 747 | 208 253 | 1 400 | `75edff0f099cf056` |

Nas 6 quedas nada sumiu nem duplicou: o ouro mudou de lugar (o progresso até o último salvamento ficou), o total não.

## O que isso mostra e o que não mostra

- A janela de risco de hoje é pequena: o herói e a conta são gravados um logo depois do outro, cada um na sua transação. Uma queda
  exatamente entre os dois desfaria ou duplicaria o que passou entre a mochila e o baú. Seis quedas não pegaram essa janela; isso
  **não prova** que ela não existe. O AC-1 da story 009 (herói e conta num lote só, pelo `PersistenceWriter`) fecha a janela de vez.
- Troca entre jogadores não entrou ainda (precisa de dois bots combinando a troca). Fica para quando o gravador gravar os dois heróis
  juntos, que é quando essa medida passa a valer para liberar o teste fechado (Milestone M1).
- Achado na rodada: com `--autosave` menor que o tempo de espalhar o salvamento (5 s), o ciclo novo apagava a fila do anterior e os
  últimos heróis nunca gravavam. Corrigido (o resto da fila grava na hora) e coberto por
  `AutosaveShorterThanTheSpread_StillSavesEveryHeroEachCycle`, visto falhando antes da correção.

## Rodada 2: trocas e baú juntos, com herói e conta numa transação (2026-12-01)

Depois do commit `2162ed2` (herói e conta gravados juntos no SQLite, `IAtomicSaver`) e do cenário novo `Kezor.Bots --scenario troca`
(bots em pares: o ímpar pede, o par aceita; cada lado oferece até 500 de ouro e às vezes uma pilha da mochila, trava e confirma).
Num teste de 30 s com 40 bots de troca saíram 181 trocas concluídas, sem nenhum bot caído.

Cada ciclo: servidor com `--autosave 2`, 40 bots trocando (`bott`) e 30 no baú (`botv`) ao mesmo tempo, `kill -9` no segundo indicado,
depois `Kezor.Server --audit`. Referência (dois desligamentos limpos seguidos): 70 contas, 70 heróis, ouro 1 400 000, 1 960 itens em
5 tipos/níveis, resumo `46613c1ab44ef73c`.

| Queda (kill -9) | Ouro nos heróis | Ouro nos baús | Itens | Resumo |
|---|---|---|---|---|
| 7 s | 1 350 011 | 49 989 | 1 960 | `46613c1ab44ef73c` |
| 13 s | 1 332 357 | 67 643 | 1 960 | `46613c1ab44ef73c` |
| 19 s | 1 314 948 | 85 052 | 1 960 | `46613c1ab44ef73c` |
| 9 s | 1 310 505 | 89 495 | 1 960 | `46613c1ab44ef73c` |
| 16 s | 1 293 985 | 106 015 | 1 960 | `46613c1ab44ef73c` |
| 11 s | 1 283 047 | 116 953 | 1 960 | `46613c1ab44ef73c` |
| 22 s | 1 264 699 | 135 301 | 1 960 | `46613c1ab44ef73c` |
| 5 s | 1 263 946 | 136 054 | 1 960 | `46613c1ab44ef73c` |

Nas 8 quedas o resumo ficou igual. Agora a janela entre gravar o herói e a conta (ou os dois heróis de uma troca) não existe mais no
SQLite: é uma transação, e `SqlTransactionTests.SaveTogether_FailingAccountWrite_LeavesTheHeroUnsaved` prova o tudo ou nada.
Ciclo longo (o AC-2 ao pé da letra): mais duas quedas depois de 150 s e de 170 s com os dois grupos de bots. Na de 170 s os bots de
troca contaram **1 004 trocas concluídas** antes do `kill -9` (e os 30 do baú fizeram centenas de operações no mesmo tempo):

| Queda (kill -9) | Ouro nos heróis | Ouro nos baús | Itens | Resumo |
|---|---|---|---|---|
| 150 s | 1 202 944 | 197 056 | 1 960 | `46613c1ab44ef73c` |
| 170 s (1 004 trocas) | 1 178 427 | 221 573 | 1 960 | `46613c1ab44ef73c` |

Fica para quando existir: repetir com o gravador (Persistência 007 parte 2) e com o imposto de guilda. Script usado: liga o servidor, sobe os dois grupos de bots, `kill -9`, confere.

## Rodada 3: troca, baú e loja de jogador juntos (2026-12-01)

Cenário novo `Kezor.Bots --scenario loja`: em pares, um vende (anuncia um item por 10 a 100 de ouro e abre a loja) e o outro chega
perto, olha a vitrine e compra; os papéis trocam a cada 60 s. Cada ciclo agora sobe 40 bots trocando, 30 no baú e 30 na loja.
Referência (dois desligamentos limpos): 100 contas, 100 heróis, ouro 2 000 000, 2 800 itens, resumo `ce7bdac4ccadcce1`.

| Queda (kill -9) | Ouro nos heróis | Ouro nos baús | Resumo |
|---|---|---|---|
| 8 s | 1 949 995 | 50 005 | `ce7bdac4ccadcce1` |
| 14 s | 1 932 883 | 67 117 | `ce7bdac4ccadcce1` |
| 21 s | 1 918 703 | 81 297 | `ce7bdac4ccadcce1` |
| 11 s | 1 909 775 | 90 225 | `ce7bdac4ccadcce1` |
| 17 s | 1 889 230 | 110 770 | `ce7bdac4ccadcce1` |
| 30 s | 1 866 492 | 133 508 | `ce7bdac4ccadcce1` |

Seis quedas, o resumo igual em todas (2 800 itens o tempo todo). O registro do servidor tem 30 compras na loja de jogador nas oito
rodadas: a loja é o fluxo mais lento dos bots (o vendedor precisa anunciar e abrir antes).

Mais 20 quedas na mesma montagem (troca, baú e loja), em segundos sorteados entre 5 e 40 (semente fixa): 18, 23, 38, 16, 22, 21, 36,
31, 15, 30, 8, 28, 40, 35, 40, 33, 35, 8, 18 e 36 s. O resumo deu `ce7bdac4ccadcce1` nas 20. **Total do dia: 42 quedas por `kill -9`,
nenhuma diferença.**

## Rodada 3: com o gravador (Persistência 007 parte 2), 2026-12-02

Servidor com o `PersistenceWriter` ligado (padrão agora; `--writer off` volta ao caminho antigo): os canais mandam snapshots em lotes e só a
thread do gravador toca o SQLite. Mesmo roteiro da rodada 2: `--autosave 2`, 40 bots de troca (`bott`) e 30 no baú (`botv`) ao mesmo tempo,
`kill -9` no segundo indicado (os bots terminam de entrar por volta de 22 s), depois `Kezor.Server --audit`. Banco novo; referência com dois
desligamentos limpos seguidos (SIGTERM): 70 contas, 70 heróis, ouro 1 400 000, 1 960 itens em 5 tipos/níveis, resumo `46613c1ab44ef73c`.
Numa das rodadas os bots contaram 107 trocas concluídas antes da queda.

| Queda (kill -9) | Ouro nos heróis | Ouro nos baús | Resumo |
|---|---|---|---|
| 31 s | 1 346 570 | 53 430 | `46613c1ab44ef73c` |
| 24 s | 1 345 769 | 54 231 | `46613c1ab44ef73c` |
| 38 s | 1 326 310 | 73 690 | `46613c1ab44ef73c` |
| 27 s | 1 322 225 | 77 775 | `46613c1ab44ef73c` |
| 35 s | 1 301 167 | 98 833 | `46613c1ab44ef73c` |
| 29 s | 1 287 036 | 112 964 | `46613c1ab44ef73c` |
| 42 s | 1 264 497 | 135 503 | `46613c1ab44ef73c` |
| 33 s | 1 252 107 | 147 893 | `46613c1ab44ef73c` |
| 26 s | 1 247 301 | 152 699 | `46613c1ab44ef73c` |
| 40 s | 1 228 744 | 171 256 | `46613c1ab44ef73c` |

Dez quedas com o gravador, nada sumiu nem duplicou. Com o gravador, herói e conta (baú) e os dois lados de uma troca vão no mesmo lote,
numa transação, então a janela entre "herói gravado" e "conta gravada" deixou de existir também no caminho do gravador. O backup feito no
desligamento limpo (`backups/kezor-<data>.db`) abre com `--audit --db sqlite:<cópia>` e dá o mesmo resumo e a mesma divisão herói/baú do banco.
