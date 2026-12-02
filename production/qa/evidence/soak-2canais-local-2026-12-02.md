# Soak local: 2 canais × 60 bots (Realm com dois canais e o World do cerco)

> **Story**: `production/epics/soak-100-bots/story-003-soak-no-vps.md` (prévia no container; a medida oficial continua no VPS)
> **Data**: 2026-12-02 · **Quem rodou**: Claude (bloco autônomo), no container Linux (servidor e bots na mesma máquina, sem TLS)
> **Versão**: Kezor 0.19, com a vaga guardada do cerco (`GameServer.ChannelSlots.cs`), o quadro de ocupação dos canais
> (`ChannelBoard`), o campeão da Arena e o placar da Fenda

## Como rodar

```
Kezor.Server 55901 --channels 55901,55902 --data <pasta> --allow-plaintext --max-per-ip 0
Kezor.Bots --host 127.0.0.1 --port 55901 --count 60 --scenario combate --seconds 240 --prefix soa
Kezor.Bots --host 127.0.0.1 --port 55902 --count 60 --scenario combate --seconds 240 --prefix sob
```

## Resultado

| Canal | No mundo | Caídos | Banda por cliente (média / p99) | `@S` | `@EV` | PING p50 / p99 / máx | `@S` fora de sincronia |
|---|---|---|---|---|---|---|---|
| 1 (55901) | 60/60 | 0 | 9,4 / 9,5 KB/s | 9,1 KB/s | 0,3 KB/s | 20,8 / 43,1 / 152,3 ms | 0 |
| 2 (55902) | 60/60 | 0 | 10,2 / 10,2 KB/s | 9,9 KB/s | 0,3 KB/s | 20,8 / 44,1 / 75,8 ms | 0 |

Meta do ADR-0014: média ≤ 32 KB/s por cliente. O log do servidor não teve erro nem exceção.

## O que isso mostra

1. Os dois canais no mesmo Realm, com o World do cerco ligado, aguentam 120 bots em combate sem queda e sem `@S` fora de sincronia.
2. As mudanças do dia (vaga guardada, quadro de canais a cada 1 s, campeão da Arena a cada 1 s) não mudaram banda nem PING.
3. O "servidor ocupado no login" (115 e 133 novas tentativas) é o limite do `PasswordWorker` funcionando: os bots tentam de novo
   e todos entram.
4. Não substitui a story 003: lá os bots rodam em outra máquina contra o VPS, com TLS e 100 por canal.
