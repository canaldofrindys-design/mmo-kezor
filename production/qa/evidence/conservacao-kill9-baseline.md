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
