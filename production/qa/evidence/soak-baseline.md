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

## Soak de 10 min em combate e o pico de tick que ele achou (2026-12-01)

**Rodada longa** (antes da correção): 2 canais × 100 bots em combate, 600 s medidos, mesmo container.

| Medida | Canal 1 | Canal 2 |
|---|---|---|
| No mundo / caídos | 100/100, 0 | 100/100, 0 |
| Banda por cliente (média) | 12,8 KB/s | 18,1 KB/s |
| PING p50 / p99 / máx | 20,6 / 43,2 / 141 ms | 20,7 / 43,7 / 166 ms |
| Ids fora de sincronia | 0 | 0 |

- **Memória estável**: o processo ficou entre 185 e 350 MB de RSS nos 10 minutos (o coletor de lixo do .NET derruba e volta), sem
  crescer. Sem sinal de vazamento.
- **Problema achado**: no primeiro minuto (bots entrando e saindo da vila), `tick p99 171 ms, máx 210 ms`, 157 ticks atrasados; depois
  o p99 ficou entre 18 e 23 ms, colado na meta de 25 ms. Medindo por partes do tick, até **343 ms num tick só no laço dos heróis**.
- **Causa**: (1) quando o destino do `MOVE` não tinha caminho (um ponto dentro de um prédio, que cai num pátio fechado), o A*
  esgotava as 30 000 células e era **refeito a cada tick** enquanto o herói andava; (2) o A* usava `Dictionary`/`SortedSet` (aloca
  por nó); (3) `IsBlocked`, chamado centenas de vezes por `LineClear`, conferia os 75 obstáculos e 117 retângulos da vila um a um.
- **Correção**: destino sem caminho fica marcado até mudar (o herói segue reto, como antes, mas sem refazer a busca); A* com arrays
  reaproveitados e heap binário; `IsBlocked` com uma grade de 8 m que só confere os obstáculos daquela célula (o teste exato é o
  mesmo; `PathingPerfTests` compara com a conferência antiga em 20 000 pontos de cada mapa). Num banco de 200 buscas na vila: 734 →
  151 ms no total; caminho com desvio 2,7 → 0,17 ms cada. Os 491 testes caíram de 45 s para 28 s.

**Depois da correção** (2 canais × 100 bots em combate, 150 s medidos):

| Minuto | tick p50 / p99 / máx | atrasados |
|---|---|---|
| 1º (entrada) | 0,8 / **9,6** / 33 ms (antes 3,0 / 171 / 210) | 25 de 1 795 (antes 157 de 1 484) |
| 2º | 0,7 / **3,7** / 20 ms (antes ~2 / 18–23 / 25–61) | 10 de 1 796 |

Nenhum `AVISO: tick lento`. Banda e PING iguais (19,1 KB/s, p99 44 ms).

## Quanto o autosave custa no tick, gravando direto no SQLite (2026-12-01)

Pergunta: o guardrail do ADR-0011 (autosave não muda o tick em mais de 1 ms na média com 100 bots) já vale sem o `PersistenceWriter`?
É o que decide a urgência da Persistência 007 parte 2. Mesmo banco SQLite, 100 bots no cenário `bau` (andam até a guardiã e mexem no
baú sem parar), canal único, `status` a cada minuto. Duas rodadas de 3 min: autosave praticamente desligado (`--autosave 3600`) e
autosave **a cada 2 s** (30 vezes mais que o padrão de 60 s, para exagerar o efeito). O 1º minuto de cada uma inclui a entrada.

| Autosave | Minuto | tick p50 | p99 | máx | atrasados |
|---|---|---|---|---|---|
| 3600 s | 1 (entrada) | 0,7 ms | 5,4 ms | 23,6 ms | 16 de 1 795 |
| 3600 s | 2 | 0,6 ms | 3,0 ms | 43,7 ms | 10 |
| 3600 s | 3 | 0,6 ms | 2,6 ms | 6,0 ms | 7 |
| 2 s | 1 (entrada) | 1,1 ms | 7,7 ms | 23,5 ms | 10 |
| 2 s | 2 | 1,0 ms | 5,0 ms | 29,8 ms | 15 |
| 2 s | 3 | 1,1 ms | 4,7 ms | 16,5 ms | 8 |

Leitura: gravando 100 heróis e contas a cada 2 s, o p50 do tick sobe uns 0,45 ms e o p99 uns 2 ms. Com o padrão de 60 s, o mesmo
trabalho é dividido por 30: na média, bem abaixo de 0,1 ms. Então **o guardrail de 1 ms já é cumprido com a gravação na thread do
jogo** neste tamanho (100 jogadores, SQLite local). O gravador continua sendo o caminho do ADR-0011 (banco lento ou remoto, MySQL,
desligamento ordenado), mas não é urgente por causa do tick. Ressalva: máquina do container, disco local; no VPS de referência medir de
novo (story soak 003).

## Soak misto de 10 min em 2 canais, depois das mudanças do dia (2026-12-01)

Mesmo processo, `--channels 55981,55982`, SQLite. Canal 1: 100 bots em combate. Canal 2: 60 bots trocando (`--scenario troca`) e 40
no baú. 200 no mundo, **0 caídos** em 560 s medidos. Os bots de troca concluíram **5 105 trocas**.

- Canal 1 (combate), tick por minuto: p50 0,4–0,9 ms; p99 11,0 ms no minuto da entrada e 3,1–4,3 ms depois; máx 32,4 ms na entrada e
  até 19,1 ms depois. Nenhum `AVISO: tick lento` (meta p99 ≤ 25 ms). Banda 17,1 KB/s por cliente em combate (meta ≤ 32).
- Nenhum erro nem exceção no registro do servidor; desligamento pelo console (`sair`) salvou todos.
- Não medido nesta rodada: memória do processo (o monitor pegou o PID do `script`, não o do servidor; a medida de RSS do soak de
  10 min anterior continua valendo).

## Soak de 30 min em 2 canais com memória (2026-12-01)

Mesma montagem da rodada de 10 min (canal 1: 100 em combate; canal 2: 60 trocando e 40 no baú), 29 min medidos, memória (RSS) do
processo do servidor a cada minuto, agora pelo PID certo.

- **0 caídos** nos três grupos; **15 794 trocas** concluídas.
- Tick (canal 1, por minuto): p50 0,5–0,8 ms; p99 9,1 ms no minuto da entrada e 3,0–4,5 ms depois. Nenhum `AVISO: tick lento`.
- **Memória estável**: 333 MB um minuto depois da entrada, 335 MB aos 10 min, 339 MB aos 12 min e 340 MB do minuto 20 ao 29 (+7 MB
  em 28 min, parado na segunda metade). Sem sinal de vazamento. CPU média do processo 32% de um núcleo para 200 jogadores.

## Soak de 75 min em 2 canais com os quatro cenários juntos (2026-12-01, noite)

Canal 1: 100 bots em combate. Canal 2: 40 trocando, 40 no baú e 20 na loja de jogador, ao mesmo tempo. 74 min medidos, mesmo build
da PR (protocolo 0.19), SQLite, autosave padrão.

- **0 caídos** nos quatro grupos (200/200 no mundo até o fim); **26 862 trocas** e **1 494 compras** na loja de jogador.
- Tick por minuto (90 medidas): pior p99 11,0 ms (minuto da entrada), depois 4,0–4,5 ms; p50 0,5–0,6 ms. Nenhum `AVISO: tick lento`.
  O pior máximo de um minuto foi 102,5 ms e 412 ticks atrasados no total (0,3% de cerca de 134 000): picos isolados, não sustentados.
- PING: p50 20 ms, p99 41–43 ms. @S fora de sincronia: 0 nos 200 clientes. Banda em combate 13,8 KB/s por cliente (meta ≤ 32).
- **Memória estável**: 341 MB um minuto depois da entrada, 348 MB aos 10 min, 347 MB aos 40 min, 350 MB no máximo (minuto 31) e
  347 MB no fim. +6 MB em 73 min, sem tendência de subir. CPU média 32% de um núcleo.
- Desligamento pelo console com 200 online: `Desligando` e `Todos os personagens salvos` no mesmo segundo. A conferência do banco depois
  (`--audit`) abre e lista as 200 contas e os 200 heróis.

## Tick com o gravador ligado e desligado (2026-12-02)

100 bots no cenário do baú, 1 canal, autosave a cada 2 s (pior caso de gravação), 5 min por rodada, SQLite, servidor Release
(`/tmp/kz/tick.sh on|off`). Números do log de status de 5 min (último minuto) e do primeiro minuto, que tem a entrada dos 100.

| Rodada | 1º minuto (login dos 100) | Último minuto: p50 / p99 / máx | PING p99 (bots) |
|---|---|---|---|
| `--writer off` (canal grava direto) | sem aviso de tick lento | 0,8 / 5,0 / 14,1 ms | 41,0 ms |
| `--writer on`, antes da correção | **p99 211 ms, máx 2 868 ms** (comandos 168 ms no p99) | 0,7 / 2,6 / 6,3 ms | 41,1 ms |
| `--writer on`, depois da correção | sem aviso de tick lento | 0,7 / 4,0 / 14,2 ms | 41,0 ms |

- O gravador tira a gravação do tick: no regime, o p99 fica igual ou melhor que gravando direto (a diferença entre 2,6 e 4,0 ms é
  ruído entre rodadas).
- O pico do 1º minuto era a leitura de login (`AUTH`, `CHARS`, `PLAY`) esperando o cochilo de 50 ms da thread ociosa do gravador;
  com dezenas de logins no mesmo tick, somava segundos. Corrigido em `PersistenceWriter` (a leitura acorda a thread na hora) e travado
  pelo teste `WriterRepositoryTests.ReadOnAnIdleWriter_DoesNotWaitForTheIdleNap`.
- Desligamento com o gravador: "Gravando no banco o que falta (1 lote)" e "Todos os personagens salvos" no mesmo segundo.

## Cerco: World 0 com 4 lados × 25 heróis (2026-12-02)

> **Story**: `production/epics/cerco-ao-castelo/story-011-carga.md` · **Quem rodou**: Claude (bloco autônomo), mesmo container
> **Como**: `SiegeLoadTests.SiegeWith100Heroes_TickAndBandwidthStayInBudget` (no próprio processo, sem TCP): World 0 só com o mapa
> 105, `SiegeSetup` com 4 lados de 25, todos no pátio do portão externo (todos à vista uns dos outros, pior caso da AOI). A cada
> segundo cada herói ataca um herói de outro lado ou o portão (atacantes). 60 s de jogo a 30 Hz, 2 s de aquecimento fora da conta.
> A banda é a soma das linhas que sairiam para cada cliente (UTF-8 + quebra), por segundo.

| Rodada | Tick p50 / p99 / máx | Banda por cliente (média / p99 por segundo) | Mortes vistas por cliente |
|---|---|---|---|
| Antes da correção | 3,9 / **239,9** / 409 ms | 22,5 / 28,5 KB/s | 144 |
| Depois da correção | 1,4 / **5,2** / 36 ms | 23,4 / 28,4 KB/s | 151 |

Meta: p99 do tick ≤ 33 ms (ADR-0007 Decisão 8, cenário b do soak do ADR-0014) e banda média ≤ 32 KB/s.

**Achado e correção.** Quase todo o tempo do tick estava no A* dos heróis (28 s de busca em 60 s de jogo; 6 400 buscas, todas sem
caminho, 22 576 células cada): (1) atacando o portão, a busca escolhia como destino a célula livre mais perto do centro do portão, que
fica do lado de dentro da muralha; (2) atacantes perseguindo defensores que renasceram atrás dos portões fechados varriam o mapa
inteiro a cada troca de alvo. O `Pathfinder` agora marca as áreas ligadas da grade (uma vez, e de novo quando um portão cai) e recusa na
hora destino em outra área; com destino bloqueado, serve qualquer célula livre a até 4 m dele, a primeira que a busca alcançar. Testes:
`PathingPerfTests.TargetBehindClosedGates_IsRefusedWithoutSearching` e `BlockedTarget_TheGate_EndsOnTheWalkersSide` (vistos falhando
com cada parte da correção desligada).

**Falta**: a rodada com bots de verdade por TCP no VPS (story 003 do soak) e o quadro de 16,6 ms com 100 heróis no PC de referência
(Alex, no Unity).
