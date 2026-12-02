# Soak no container: 2 canais × 100 bots em combate, 10 min

> **Story**: `production/epics/soak-100-bots/story-003-soak-no-vps.md` (prévia no container; a medida oficial continua no VPS de
> 2 vCPU, com os bots em outra máquina e TLS). **Data**: 2026-12-02 · **Quem rodou**: Claude (bloco autônomo).
> **Máquina**: container Linux de 4 vCPU, servidor e os 200 bots na mesma máquina, texto puro, build Release.

## Como rodar

```
Kezor.Server 55901 --channels 55901,55902 --data <pasta> --allow-plaintext --max-per-ip 0
Kezor.Bots --host 127.0.0.1 --port 55901 --count 100 --scenario combate --seconds 600 --prefix sca
Kezor.Bots --host 127.0.0.1 --port 55902 --count 100 --scenario combate --seconds 600 --prefix scb
```

## Resultado

| Canal | No mundo | Caídos | Banda por cliente (média / p99) | `@S` | PING p50 / p99 / máx | `@S` fora de sincronia |
|---|---|---|---|---|---|---|
| 1 (55901) | 100/100 | 0 | 17,1 / 17,3 KB/s | 16,8 KB/s | 20,9 / 44,9 / 110,2 ms | 0 |
| 2 (55902) | 100/100 | 0 | 17,1 / 17,4 KB/s | 16,8 KB/s | 20,9 / 45,4 / 102,5 ms | 0 |

Tick do servidor (linha de 5 em 5 min do log, os 200 heróis no mesmo processo):

| Minuto | Ticks | p50 | p99 | Máx | Atrasados |
|---|---|---|---|---|---|
| 11:50 | 1 800 (30,0 Hz) | 1,2 ms | 5,1 ms | 16,9 ms | 9 |
| 11:55 | 1 800 (30,0 Hz) | 1,3 ms | 5,6 ms | 10,3 ms | 28 |

Metas da story 003 e do ADR-0014: p99 do tick ≤ 25 ms (aqui 5,6 ms), média ≤ 32 KB/s por cliente (aqui 17,1), nenhuma conexão
derrubada (0), tick em 30 ± 1 Hz (30,0). O log não teve erro nem exceção.

## O que isso mostra e o que não mostra

1. Com 100 heróis em combate por canal, a banda por cliente sobe de cerca de 10 KB/s (60 bots) para 17 KB/s: o `@S` cresce com
   quem está perto, como esperado pelo AOI. Ainda fica na metade da meta.
2. O tick fica em 30 Hz com folga de 4× no p99, mesmo dividindo a CPU com os 200 bots.
3. Os "atrasados" (9 e 28 de 1 800) são ticks que passaram do intervalo de 33 ms por um instante; o relógio do laço recupera e o
   minuto fecha com 1 800 ticks.
4. **Não fecha a story 003**: ela pede o VPS de referência, bots em outra máquina, TLS e o cenário da praça. Os critérios ficam
   abertos até Alex rodar lá.

## Segunda rodada: praça (12:00 a 12:08)

Mesma linha de comando, `--scenario praca` (heróis parados na vila, 10% andando), 600 s.

| Canal | No mundo | Caídos | Banda por cliente (média / p99) | PING p50 / p99 / máx | `@S` fora de sincronia |
|---|---|---|---|---|---|
| 1 | 100/100 | 0 | 1,9 / 2,1 KB/s | 20,5 / 41,7 / 91,7 ms | 0 |
| 2 | 100/100 | 0 | 2,0 / 2,2 KB/s | 20,5 / 41,9 / 71,4 ms | 0 |

| Minuto | Ticks | p50 | p99 | Máx | Atrasados |
|---|---|---|---|---|---|
| 12:02 | 1 801 | 1,2 ms | 6,4 ms | 15,2 ms | 50 (a suíte de testes rodou na mesma máquina nesse minuto) |
| 12:07 | 1 801 | 1,2 ms | 3,6 ms | 8,3 ms | 5 |

Com o snapshot por diferença (Protocolo 005–007) a praça caiu de 85 KB/s por cliente na linha de base de 2026-11-30
(`soak-baseline.md`) para 2 KB/s.
