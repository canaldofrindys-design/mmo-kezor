# Soak: linha de base com 100 bots (desenho atual)

> **Story**: `production/epics/soak-100-bots/story-001-bot-de-carga.md`
> **Data**: 2026-11-30 · **Quem rodou**: Claude (bloco autônomo), no container Linux (servidor e bots na mesma máquina, sem TLS)
> **Versão**: protocolo 0.18, snapshot completo (antes de Protocolo 005–007), laço com `TickLoop` a 30 Hz, snapshot a cada 3 ticks (10 Hz)

## Como rodar

```
Kezor.Server 55991 --data <pasta> --max 500 --max-per-ip 0
Kezor.Bots --port 55991 --count 100 --scenario praca   --seconds 60
Kezor.Bots --port 55991 --count 100 --scenario combate --seconds 60
```

## Resultado

| Cenário | No mundo | Caídos | Banda por cliente (média / p99) | `@S` | `@EV` | PING p50 / p99 / máx |
|---|---|---|---|---|---|---|
| Praça (10% andando) | 100/100 | 0 | **85,4 / 86,3 KB/s** | 85,1 KB/s | 0,0 KB/s | 23,5 / 194 / 648 ms |
| Combate | 100/100 | 0 | 38,2 / 38,8 KB/s | 37,6 KB/s | 0,1 KB/s | 51 / 639 / 731 ms |

Meta do ADR-0014: média ≤ 32 KB/s por cliente, p99 do tick ≤ 25 ms.

## O que isso mostra

1. **Banda: 85 KB/s por jogador na praça, 2,7× a meta.** Quase tudo é `@S` (ficha inteira de cada herói à vista, 10 vezes por segundo). É exatamente o que o snapshot com ficha e movimento (Protocolo 005–007) resolve: parado e sem mudança não manda nada.
2. **Login trava o mundo.** No minuto em que os 100 bots entraram, o log do servidor deu `tick p99 624 ms, máx 3 859 ms` — o hash PBKDF2 (120 000 iterações) roda na thread do jogo a cada `REGISTER`/`AUTH`. É o problema que o `PasswordWorker` (Login seguro 005) resolve. Com os bots já dentro, o p99 do tick ficou abaixo de 25 ms (nenhum aviso).
3. **PING p99 alto** (194–640 ms) tem duas causas misturadas: os picos de login acima e a disputa de CPU entre servidor e 100 bots no mesmo container. A medida de verdade é no VPS com os bots em outra máquina (story 003).
4. **Combate:** os bots saem da vila procurando monstro e se espalham, então veem menos gente e recebem menos `@S`; poucos golpes (`@EV` 0,1 KB/s). O cenário de combate num ponto só (como o cerco) precisa de um ponto de encontro fixo fora da vila — anotado para a story 003.

## Próximo passo

Rodar de novo depois de Protocolo 005–007 (snapshot novo) e Login 005 (hash fora da thread do jogo), e depois no VPS com 2 canais (story 003).

## Depois do snapshot novo (protocolo 0.19, Protocolo 005–007)

Mesmo container, mesmos comandos, 2026-11-30.

| Cenário | No mundo | Caídos | Banda por cliente (média / p99) | `@S` | `@EV` | PING p50 / p99 / máx |
|---|---|---|---|---|---|---|
| Praça (10% andando) | 100/100 | 0 | **2,3 / 2,3 KB/s** (antes 85,4) | 2,0 KB/s | 0,0 KB/s | 20,7 / 123 / 513 ms |
| Combate | 100/100 | 0 | **12,8 / 13,0 KB/s** (antes 38,2) | 12,6 KB/s | 0,1 KB/s | 40,9 / 627 / 773 ms |

- A banda ficou bem abaixo da meta de 32 KB/s nos dois cenários: herói parado não manda nada, quem anda manda só o `~`.
- O login continua travando o mundo enquanto os 100 entram (`tick p99 632 ms, máx 4 735 ms` no minuto da entrada). Isso só some com o `PasswordWorker` (Login seguro 005), que depende do `Realm`.
- Sincronia: numa segunda rodada de combate (14,8 KB/s por cliente) os 100 clientes terminaram com **0** ids desconhecidos no `@S` (contador novo `ClientState.UnknownIds`, impresso pelo `Kezor.Bots`).
- A medida que vale para a meta continua sendo a story 003 (VPS, 2 canais, bots em outra máquina).

## Dois canais com Realm e `PasswordWorker` (2026-12-01)

> **Stories**: `realm-e-canais` 002/005, `seguranca-login-tls` 005 · **Quem rodou**: Claude (bloco autônomo), mesmo container
> **Versão**: protocolo 0.19, `RealmHost` (Realm + 2 canais, cada um na sua thread), hash PBKDF2 no `PasswordWorker` (120 000 iterações), SQLite

```
Kezor.Server --channels 55991,55992 --data <pasta> --max 500 --max-per-ip 0
Kezor.Bots --port 55991 --count 100 --scenario praca --seconds 60 --prefix bota
Kezor.Bots --port 55992 --count 100 --scenario praca --seconds 60 --prefix botb   (ao mesmo tempo)
```

| Canal | No mundo | Caídos | Banda por cliente (média / p99) | `@S` | PING p50 / p99 / máx | "Servidor ocupado" no login |
|---|---|---|---|---|---|---|
| 1 | 100/100 | 0 | 2,0 / 2,3 KB/s | 1,9 KB/s | 20,5 / 41,3 / 122 ms | 149 novas tentativas em 64 bots |
| 2 | 100/100 | 0 | 2,1 / 2,2 KB/s | 2,0 KB/s | 20,5 / 41,4 / 133 ms | 170 novas tentativas em 67 bots |

- **O login não trava mais o mundo.** Antes: `tick p99 632 ms, máx 4 735 ms` no minuto em que 100 bots entravam. Agora, com 200 bots entrando
  nos dois canais ao mesmo tempo, o servidor não deu nenhum `AVISO: tick lento` (p99 ≤ 25 ms) em nenhum minuto. Numa rodada anterior, com o
  comando `status` no console: `tick p50 0,1 ms, p99 1,3 ms, máx 18,3 ms, 3 atrasados de 894`.
- **PING p99 caiu de 123–627 ms para 41 ms**: os picos eram o hash na thread do jogo.
- **0 ids fora de sincronia** no `@S` nos 200 clientes.
- **"Servidor ocupado" é esperado.** O worker aceita 2 hashes por IP e 32 no total ao mesmo tempo (ADR-0012), e aqui os 200 bots vêm do mesmo IP.
  Na primeira rodada os bots desistiam na primeira recusa (61 e 39 caíram com `REGISTER: ERR servidor ocupado`). Agora o bot faz o que um
  cliente de verdade deve fazer: espera 0,5–2,5 s e tenta de novo (até 20 vezes). Com isso os 200 entraram. Jogadores de verdade vêm de IPs
  diferentes, então o limite por IP quase não aparece; o limite total (32) só aparece com mais de 32 logins no mesmo segundo ou dois.
- O cliente Unity mostra o erro "servidor ocupado, tente em alguns segundos" na tela de login; ele não tenta de novo sozinho (o jogador
  clica de novo). Não mudei isso.
- Desligamento com SIGTERM depois da rodada: "Todos os personagens salvos" nos dois canais.

Falta a medida que vale para a meta: VPS, bots em outra máquina (story 003 do soak).
