# Mapas, portais e eventos — Design Document

> **Decisão de 2026-12-10: classe única.** O jogo recomeça só com o **Guardião Rúnico**. Arcanista do Véu, Patrulheiro
> Selvagem, Lâmina Arcana, Comandante do Estandarte, Invocadora de Ecos e Punho de Brasa saíram do código com as skills,
> conjuntos, armas, asas de classe, profissões e ramos da Ascensão. O que este documento diz dessas classes fica como
> histórico e não vale para o jogo atual (`docs/DESIGN.md`, seção "Classe: só o Guardião Rúnico").

> **Reverse-documented from implementation** — gerado por `/reverse-document` a partir de
> `Assets/Scripts/Core/World/MapDefinition.cs` e `Assets/Scripts/Core/Server/GameServer{,.Commands,.Rift}.cs` em 2026-11-29, no commit `3281ff2`.
> Isto registra o que o código **faz**. O que está marcado `INTENT UNKNOWN` foi inferido e não confirmado pelo autor.
> Onde este documento e o código discordarem, não assuma que o documento é o requisito.

---
**Status**: Approved (design review lean, 2026-11-29; reverse-documented)
**Source**: `Assets/Scripts/Core/World/MapDefinition.cs`, `Assets/Scripts/Core/Server/GameServer.cs` (`CheckPortals`, `Transfer`, morte), `GameServer.Commands.cs` (`Warp`, `TickEvent`, `StartInvasion`), `GameServer.Rift.cs`
**Date**: 2026-11-29
**Verified By**: — (aguardando o autor)
**Implementation Status**: Implemented
**Systems**: 13 (Mapas e portais) e 14 (Eventos) do `systems-index.md`
---

## Summary

Kezor tem 4 mapas ligados por portais e pelo comando `/warp`: o Vale de Brasalume (vila murada e área inicial), o Pântano
de Turfa Negra (20+), a Cripta de Vidro Negro (45+) e a Escarpa da Geada Rubra (80+). A vila é a única área segura e o
único lugar de serviços. Dois eventos automáticos chamam os jogadores: a Invasão das Cinzas no portão sul da vila e a
Fenda da Geada Rubra no centro da Escarpa, que premia os 5 jogadores que mais causaram dano.

> **Quick reference** — Layer: `Core` (mapas) e `Gameplay` (eventos) · Priority: `MVP` / `Vertical Slice` · Key deps: `Monstros e drops`, `Classes e atributos`

## Overview

O mundo é uma escada de mapas por nível. O herói nasce e renasce na Fonte de Brasas, no centro de Brasalume. Fora da
muralha fica o Vale, com monstros de nível 2 a 35 em anéis cada vez mais fortes. Dois portais a leste da vila levam ao
Pântano e à Cripta, e o Pântano tem um portal para a Escarpa. Quem tem ouro pode usar `/warp` para ir direto a qualquer
mapa que o nível permita. Morrer leva de volta à vila, exceto nos mapas com renascer próprio (§3.6). Os eventos acontecem por relógio do servidor e
são anunciados para todos os mapas 30 segundos antes.

## Player Fantasy

"A vila é minha casa, e o mundo lá fora fica mais perigoso a cada portal." O jogador sente o avanço pelo mapa em que
consegue caçar, e os eventos são o momento em que o servidor inteiro corre para o mesmo lugar (pilar "Cem heróis, uma
leitura" da art bible). A Invasão defende a casa, e a Fenda é a disputa de elite do fim do conteúdo atual.

## Detailed Design

### 3.1 Mapas

| Id | Mapa | Tamanho | Nível mínimo | `/warp` (código, custo) | Área segura | Chegada / renascer | Monstros (nível) |
|---|---|---|---|---|---|---|---|
| 1 | Vale de Brasalume | 340 × 340 m | 1 | `VALE`, grátis | círculo de raio 73,8 m no centro (170, 170) | Fonte de Brasas (170, 163) | Lodo (2), Lobo (8), Tecelã (14), Ossada (22), Golem (35) — lista em `monsters-and-drops.md` §3.1 |
| 2 | Pântano de Turfa Negra | 140 × 140 m | 20 | `PANTANO`, 30 000 | nenhuma | (20, 70) | Rastejante (24), Bruxa (30), Carniçal (36), Mariposa (42) |
| 3 | Cripta de Vidro Negro | 120 × 120 m | 45 | `CRIPTA`, 120 000 | nenhuma | (20, 60) | Sentinela (50), Aranha (58), Espectro (66), chefe Soberano (78) |
| 4 | Escarpa da Geada Rubra | 150 × 150 m | 80 | `ESCARPA`, 250 000 | nenhuma | (18, 75) | Lince (82), Vigia (90), Ossada Congelada (98), Serpe (106) |
| 5 | Fortaleza de Cinzarrubra (cerco, design) | 200 × 200 m (sugestão) | só a dona e as aliadas, e na batalha só as listas de 25 | sem `/warp`; portal no Vale | nenhuma | um ponto por lado (`castle-siege.md` §3.6) | nenhum; estruturas do cerco |

**Terreno por mapa:**
- **Vale:** cidade murada quadrada de 104 m de lado (muralha a 52 m do centro), com quatro portões de 5,6 m de vão,
  praça da Fonte de raio 15 m, rua em quadrado a 30 m e quatro avenidas. Casas, torres e adereços são obstáculos.
  Os monstros ficam em três anéis fora da muralha: o anel próximo (Lodo e Lobo a ~100 m do centro), o anel médio
  (Tecelã e Ossada a ~120–150 m) e o fundo do bosque (Golem a ~170 m, nos cantos).
- **Pântano:** charco plano com 10 poças de turfa que não dá para atravessar.
- **Cripta:** só se anda dentro de 9 retângulos de chão (átrio, 4 salões e 4 corredores). O chefe fica no salão do trono, a leste.
  Oito pilares de cristal são obstáculos.
- **Escarpa:** planalto aberto com 8 fendas fundas e 12 agulhas de gelo como obstáculos. A Fenda do evento abre em (92, 75).

**NPCs (só no Vale):** Mercadora Tália (loja), Ferreiro Bram (forja), Ilsa (baú), Hadrik (guildas), quatro sentinelas
nos portões e cinco moradores com falas próprias. Todos ficam dentro da área segura.

### 3.2 Área segura

- Só o Vale tem área segura: um círculo de raio `52 × 1,42 = 73,84` m em volta do centro da vila.
- Dentro dela:
  - PvP é proibido ("PvP proibido na vila").
  - Monstros não entram. Um monstro que tentar entrar para e volta para casa, e um monstro não mira em quem está dentro.
  - O herói a pé trota a no máximo 4,4 m/s (era 2,2 até 2026-12-10, ver `movimento-e-camera.md`). Montado, anda na velocidade normal.
- Forja, loja pessoal, baú, mercadora e guilda só funcionam dentro dela (`RequireTown` e checagens de `InSafeZone`).
- Os outros mapas não têm área segura nem serviços.

### 3.3 Portais

| Portal | Onde | Destino | Exige |
|---|---|---|---|
| Vale → Pântano | (262, 158), fora do portão leste | Pântano (20, 70) | nível 20 |
| Vale → Cripta | (262, 182), fora do portão leste | Cripta (20, 60) | nível 45 |
| Pântano → Vale | (12, 70) | Vale (256, 150) | — |
| Pântano → Escarpa | (127, 70) | Escarpa (22, 75) | nível 80 |
| Cripta → Vale | (13, 60) | Vale (256, 190) | — |
| Escarpa → Pântano | (10, 75) | Pântano (119, 70) | — |

- **Entrada:** basta pisar no círculo de raio 2 m. O portal é grátis.
- **Nível baixo:** se o nível é menor que o mínimo do destino, o herói recebe "<mapa> exige nível N" e fica onde está.
- **Espera:** depois de chegar ou de tentar entrar, o herói espera 2 s antes de usar outro portal. Isso evita que ele volte na hora.

### 3.4 `/warp`

- **Listar:** `/warp` sem argumento lista os destinos com o nível mínimo e o custo de cada um.
- **Viajar:** `/warp <código ou id>` leva ao ponto de chegada do mapa, com até 1,5 m de variação. Só funciona se:
  - o destino existe;
  - o herói não está caído;
  - o nível é pelo menos o mínimo do destino;
  - o ouro cobre o custo;
  - passaram 5 s desde o último ataque do próprio herói;
  - o herói não tem PK (`party-and-pk.md` §3.7, no código desde 2026-12-02);
  - o destino não é a Fortaleza (mapa 5). Ela não tem `/warp`: entra-se só pelo portal do Vale (`castle-siege.md` §3.6).
- **Custo:** o ouro é cobrado na hora. Voltar ao Vale é grátis.
- **Este GDD é o dono das regras de viagem.** Os outros GDDs só pedem bloqueios, que entram nesta lista.
- **Fortaleza, mapa 5 (3ª revisão cruzada, 2026-11-29):**
  - Fora da batalha, é um mapa comum em cada canal. O portal do Vale só deixa passar a dona e as aliadas.
  - Na batalha (sábado 21:00 a 21:10), o portal do Vale de qualquer canal leva à instância única do cerco, só para quem
    está numa lista de 25. A instância tem limite próprio de 100.
  - **Às 21:00 (4ª revisão cruzada, 2026-11-29):** a Fortaleza comum se esvazia em todos os canais. Quem está lá vai para a Fonte de Brasas do
    mesmo canal, e o mapa comum fica fechado até 21:10.
  - **Canal de origem:** ao entrar na instância, o servidor guarda o canal de origem e uma vaga nele até 21:15.
    Ao sair, o herói volta para essa vaga. Só quem volta depois das 21:15 (por exemplo, reconectando) e acha o canal
    cheio vai para o canal com mais vagas. No código: quem está na batalha ocupa a vaga do canal de origem; quem caiu dela tem a
    vaga guardada até 21:15 (`GameServer.ChannelSlots.cs`); com o canal cheio, o PLAY responde "canal lotado: o Canal N tem mais
    vagas", com N lido no quadro de ocupação dos canais do Realm (`ChannelBoard`).
  - **Saída às 21:10:** a nova dona e as aliadas vão para a Fortaleza comum do canal de origem. Os outros vão para a
    Fonte de Brasas do canal de origem.
  - **Login:** quem entra no jogo salvo no mapa 5 sem acesso naquela hora (fora da lista na batalha, ou não sendo da
    dona fora dela) aparece na Fonte de Brasas. Quem cai durante a batalha e volta antes das 21:10 entra de novo na
    instância, se ainda estiver na lista. Das 21:00 às 21:10, quem entra salvo no mapa 5 e não caiu da batalha
    aparece na Fonte de Brasas, mesmo estando numa lista; ele entra na batalha pelo portal (5ª revisão cruzada).
  - **Reinício do servidor durante a batalha:** a instância some, a batalha é cancelada (`castle-siege.md`) e todos
    entram na Fonte de Brasas no próximo login.

### 3.5 Troca de mapa (`Transfer`)

Vale para portal, `/warp` e morte. O herói:
- desmonta;
- perde o caminho e a intenção atuais;
- recebe a espera de 2 s de portal;
- solta todos os monstros que o perseguiam, que voltam para casa.

### 3.6 Morte

- O herói desperta na Fonte de Brasas do Vale (170, 163), com até 2 m de variação, em qualquer mapa.
- **Exceção (revisão cruzada de 2026-11-29):** um mapa ou evento pode ter ponto de renascer próprio. Hoje só o cerco usa isso
  (ponto de cada lado e Pedra da Vida, `castle-siege.md` §3.6).
- Volta com vida e mana cheias.
- A morte comum não custa nada (decidido). O PK pode perder um item, que cai onde ele morreu (`party-and-pk.md` §3.7).
- Combo e fluxo do Punho de Brasa são zerados.
- **Primeiro contato (2026-12-02):** o portão sul é o mais perto da Fonte, então fora dele ficam os Lodos (passivos); os Lobos
  ficam no portão norte e no nordeste. Antes era o contrário, e um herói de nível 1 de qualquer classe morria para o grupo de Lobos
  que vem junto (de 19 a 20 de 20 tentativas, `design/balance/primeira-hora.md`). Teste: `ValeFirstContactTests`.
- **Aviso (2026-12-02):** quem cai para um monstro recebe "Você caiu para <monstro> (nível N) e despertou na vila." Se o monstro
  estava 5 ou mais níveis acima, o aviso soma "Ele estava X níveis acima de você: cace monstros perto do seu nível por enquanto."
  Outras mortes (PvP, evento) mantêm a mensagem de sempre. `Core/Server/DeathNote.cs`, testes em `DeathNoteTests`.

### 3.7 Evento: Invasão das Cinzas

- **Mapa:** Vale.
- **Quando:**
  - Primeira invasão 180 s depois que o servidor liga.
  - As seguintes, 900 s depois do fim da anterior.
  - Aviso para todos os mapas 30 s antes.
- **O que surge:** em (170, 86,2), 10 m ao sul da borda da área segura, diante do portão sul:
  - o Arauto das Cinzas (nível 30, 6 000 de vida, chefe, raio de passeio de 3 m);
  - 8 Crias das Cinzas (nível 18) em círculo de 5 m.
- **Sem respawn:** os monstros do evento não renascem.
- **Fim por vitória:** quando todos os monstros do evento morrem. O anúncio "X derrotou o Arauto" sai na morte do Arauto.
- **Fim por tempo:** depois de 300 s, os que sobraram somem e sai o anúncio "terminou sem vencedor".
- **Prêmio:** só o drop do Arauto (3 runas garantidas, item garantido com 20% de Ascendente, ver `monsters-and-drops.md`).
  Não há prêmio por contribuição.
- **Nível:** não há nível mínimo para participar.
- **GM:** `GM EVENT` adianta o relógio. O console do servidor tem `StartInvasionNow`.

### 3.8 Evento: Fenda da Geada Rubra

- **Mapa:** Escarpa, nível 80+.
- **Quando:**
  - Primeira abertura 900 s depois que o servidor liga.
  - As seguintes, 2 400 s depois do fim da anterior.
  - Aviso para todos os mapas 30 s antes, com o atalho `/warp ESCARPA` (quem tem PK vai pelos portais).
- **Ondas, em volta de (92, 75):**
  1. 8 Estilhaços da Fenda (nível 95), em círculo de 6 m.
  2. Quando a onda 1 inteira morre, mais 8 Estilhaços.
  3. Quando a onda 2 morre, o Colosso da Geada Rubra (nível 115, 90 000 de vida, chefe).
- **Contagem de dano:** quando um monstro da Fenda morre, o dano que cada jogador causou nele entra no placar do evento.
- **Placar na tela** (2026-12-02): uma vez por segundo, quem está na Escarpa recebe a onda, o próprio lugar no placar, o próprio
  dano, o tempo que falta e quantos estão no placar (`@EV RIFT`); a faixa do evento no HUD mostra isso. Só mostra: o prêmio é
  decidido pelo servidor no fim.
- **Vitória:** a morte do Colosso fecha a Fenda. Os 5 primeiros do placar que ainda estão online recebem o prêmio direto
  no inventário. Com o inventário cheio, o prêmio fica no chão aos pés do herói, reservado por 120 s, e some aos 300 s.
- **Fim por tempo:** 600 s depois da abertura, os monstros somem, ninguém ganha prêmio e o placar é zerado.
- **Drop do Colosso:** além do prêmio por placar, o Colosso dá o drop normal de chefe (4 runas garantidas).
- **GM:** `GM RIFT` abre a Fenda na hora.

### 3.9 Decisões de 2026-11-29 (Alex Lima) e proposta de valores

Estas regras foram decididas e ainda não estão no código. Os valores marcados como "proposta" são do Claude e podem ser ajustados.

**Eventos em horários fixos do dia (como no MU).** O relógio relativo some. Cada evento tem uma lista de horários no fuso
do servidor (Brasília, UTC−3), e o aviso de 30 s continua. Proposta:

| Evento | Horários | Vezes por dia |
|---|---|---|
| Invasão das Cinzas | toda hora cheia (00:00, 01:00, ..., 23:00) | 24 |
| Fenda da Geada Rubra | a cada 2 h, na meia hora ímpar (01:30, 03:30, ..., 23:30) | 12 |

A duração continua a mesma (Invasão 300 s, Fenda 600 s). Se o servidor ligar no meio de um horário, o evento daquele horário não acontece.

**Choque com o cerco:** no sábado, a Invasão das 21:00 não acontece, porque é a hora da batalha do cerco (`castle-siege.md` §3.1).

**Agenda dentro do jogo** (2026-12-02, proposta do Claude): `/eventos` (ou `/agenda`) mostra no chat o próximo horário de cada
evento (Invasão, Fenda, Vigília, Arena) na hora de Brasília, com quanto falta, e a próxima batalha do cerco ("batalha agora"
durante ela). Funciona também na tela de seleção. Assim o jogador não depende só do aviso de 30 a 60 s. Teste: `AgendaTests`.

**Invasão só para níveis mais altos.** Proposta: nível mínimo 20, o mesmo do Pântano.
- Herói abaixo do 20 não causa dano nos monstros da Invasão e não é alvo deles. Ele recebe uma mensagem ao tentar atacar.
- Isso protege quem acabou de começar no Vale sem fechar o mapa inicial.
- O anúncio diz "nível 20+".

**Faixas novas do roteiro (sistema 27), do 120 ao 400 sem sobreposição.** Proposta:

| Mapa planejado | Faixa | Entrada |
|---|---|---|
| Catacumbas de Ossário | 120–160 | portal na Escarpa |
| Pico da Geada Eterna | 160–200 | portal nas Catacumbas |
| Dunas de Sal Rubro | 200–250 | portal no Pico |
| Pântano Lúgubre | 250–300 | portal nas Dunas |
| Cidadela Partida | 300–400 | portal no Pântano Lúgubre |

Cada mapa novo traz seus monstros e um chefe na faixa dele, como decidido em `monsters-and-drops.md`.

**Implementado em 2026-12-02** (propostas do Claude, aguardando revisão de Alex): um GDD por mapa, com os números e a planta —
[map-catacombs.md](map-catacombs.md), [map-frost-peak.md](map-frost-peak.md), [map-salt-dunes.md](map-salt-dunes.md),
[map-gloom-marsh.md](map-gloom-marsh.md) e [map-broken-citadel.md](map-broken-citadel.md). Planta dos cinco em
`production/qa/evidence/roteiro-120-400-plantas.png`.
Os ids seguem a ordem: 5 é a Fortaleza de Cinzarrubra, e os mapas do roteiro usam 6 a 10, na ordem da tabela.
Decidido na revisão cruzada: nenhum número acima do nível 120 é ajustado antes de cada mapa ter o seu GDD (`progression.md`).

**Mapa 5, Fortaleza de Cinzarrubra (cerco):** design em `castle-siege.md` §3.3. Portal no Vale, ao lado dos outros dois
portais do portão leste. Ele só abre para os 25 inscritos de cada aliança na hora da batalha e para a guilda dona e as
aliadas fora dela. Fora da batalha, ela é um mapa comum em cada canal; na batalha, uma instância única com limite
próprio de 100 (regras de viagem em §3.4). A Vigília da Chama tem GDD próprio (`event-vigil.md`: Santuário da Vigília,
mapa 11, horas pares às :45) e a Arena do Crepúsculo também (`event-arena.md`: PvP por rodadas, mapa 12, horas ímpares às :15).

## Formulas

| Fórmula | Expressão | Valores atuais |
|---|---|---|
| Raio da área segura do Vale | `TownWallRadius × 1,42` | `52 × 1,42 = 73,84` m |
| Ponto da Invasão | `(SafeX, SafeZ − SafeRadius − 10)` | (170, 86,2) |
| Ciclo da Invasão | `EventInterval + duração real` (o relógio só corre fora do evento) | 900 s + até 300 s, ou seja 15 a 20 min |
| Ciclo da Fenda | `RiftInterval + duração real` | 2 400 s + até 600 s, ou seja 40 a 50 min |
| Prêmio da Fenda por posição | 1º: 3 runas + 3 000 000 de ouro; 2º–3º: 2 runas + 1 500 000; 4º–5º: 1 runa + 700 000 | 5 premiados |
| Ouro total da Fenda por vitória | `3 000 000 + 2 × 1 500 000 + 2 × 700 000` | 7 400 000 |
| Velocidade na vila | `min(MoveSpeed, 4,4)` se a pé e dentro da área segura | 4,4 m/s (era 2,2) |

## Edge Cases

- **Área segura maior que a muralha:** o círculo de 73,84 m passa 21,8 m além da muralha no meio de cada lado, porque a
  muralha a 52 m é um quadrado. Os cantos do quadrado (73,5 m) ficam por pouco dentro do círculo. Há uma faixa segura
  fora dos portões. `[inferred]` Parece intencional para proteger quem sai pelo portão.
- **Invasão no mapa inicial:** o Arauto (30) e as Crias (18) surgem no Vale, onde há heróis de nível 1. As Crias têm aggro
  de 10 m e o Arauto de 12 m, mas não entram na área segura, que começa 10 m ao norte do ponto de surgimento.
- **Invasão vencida pela metade:** se o Arauto morre e uma Cria sobra até os 300 s, o evento acaba com a mensagem "sem vencedor",
  mesmo depois do anúncio de vitória.
- **Fenda com jogadores offline:** quem sai do jogo antes do fim perde o prêmio. A posição conta só quem está online
  (`GameServer.Rift.cs`): se o 2º do placar saiu, o 3º leva o prêmio de 2º lugar e o 6º entra como 5º premiado.
- **Dano em monstro que sobreviveu:** só entra no placar quando o monstro morre. Na vitória, todos os monstros já morreram, então isso não muda o resultado.
- **`/warp` em combate:** a espera de 5 s olha só o último ataque do próprio herói. Quem está apanhando sem atacar pode
  usar `/warp` na hora.
- **Posição salva em prédio:** `LayoutVersion = 4`. Se o layout da vila mudar, uma posição salva dentro de parede vai para
  o ponto livre mais próximo.
- **Servidor sem a Escarpa (testes):** a Fenda não roda.
- **Prazo do prêmio da Fenda no chão:** 120 s de reserva e 300 s até sumir (`GameServer.Rift.cs`). É mais longo que o drop comum
  (30 s / 90 s, dono: `monsters-and-drops.md`) de propósito, porque o prêmio é pessoal e o herói pode estar no meio do combate.

## Dependencies

| Sistema | Direção | Interface |
|---|---|---|
| Monstros e drops (11, 12) | depende deste | os mapas definem os spawns (`SpawnGroup`); monstros usam `IsBlocked`, A*, área segura e coleira |
| Classes e atributos (1) | este depende | nível do herói para portais e `/warp`, `MoveSpeed` |
| Movimento e pathfinding | este fornece | `IsBlocked`, `TryStep`, `LineClear`, `Floors`, obstáculos |
| Forja, loja, baú, guilda | este fornece | `InSafeZone` / `RequireTown` |
| Grupo e PK (15, 16) | este fornece / este depende | proibição de PvP na vila; morte e renascer / PK sem `/warp` |
| Cerco ao castelo (29) | depende deste | mapa 5, horário fixo, portal com acesso controlado, renascer próprio |
| Combate e skills (2) | este depende | dano na Fenda (placar) |
| Mapas e eventos do roteiro (27) | depende deste | mesmo formato de `MapDefinition` e eventos |
| Cliente Unity | depende deste | desenha os mesmos obstáculos, poças e portais por posição fixa |

## Tuning Knobs

| Parâmetro | Atual | Faixa segura | Origem | Efeito |
|---|---|---|---|---|
| `EventFirstDelay` / `EventInterval` / `EventDuration` | 180 / 900 / 300 s | — | Kezor | ritmo da Invasão |
| `RiftFirstDelay` / `RiftInterval` / `RiftDuration` | 900 / 2 400 / 600 s | — | Kezor | ritmo da Fenda |
| `RiftWaveSize` | 8 | 6–12 | Kezor | tamanho das ondas |
| `RiftRewardedPlayers` | 5 | 3–10 | Kezor | quantos ganham prêmio |
| Prêmio da Fenda | 3 M / 1,5 M / 0,7 M + 3/2/1 runas | — | Kezor | ouro que entra na economia |
| `PortalCooldown` | 2 s | 1–3 s | Kezor | evita ida e volta |
| Raio do portal | 2 m | — | Kezor | tamanho do arco |
| `WarpCost` | 0 / 30 k / 120 k / 250 k | — | Kezor | custo de viagem |
| `MinLevel` | 1 / 20 / 45 / 80 | — | Kezor | escada de mapas |
| Espera de `/warp` após ataque | 5 s | — | Kezor | fuga de combate |
| `TownWalkSpeed` | 4,4 m/s (era 2,2) | — | Kezor | ritmo dentro da vila (`movimento-e-camera.md`) |
| `ViewRange` (AOI) | 60 m | — | Kezor | o que cada cliente recebe |

## Acceptance Criteria

**Verified (lido no código atual):**
- ✅ Portal recusa herói abaixo do nível do destino e mostra a mensagem.
- ✅ Depois de atravessar, o herói não volta pelo portal antes de 2 s.
- ✅ `/warp` cobra o ouro, exige o nível e recusa herói caído.
- ✅ Morrer em qualquer mapa leva à Fonte do Vale com vida e mana cheias.
- ✅ Monstro não entra na área segura e não ataca quem está nela.
- ✅ PvP é recusado dentro da vila.
- ✅ A Invasão começa com aviso 30 s antes e termina sozinha após 300 s.
- ✅ A Fenda solta 2 ondas e depois o Colosso; a vitória premia os 5 que mais causaram dano.

**Critérios testáveis (para o código decidido):**
- [x] Com relógio falso às 13:59:30, o aviso da Invasão sai; às 14:00:00 o Arauto e 8 Crias surgem em (170, 86,2).
- [x] Com relógio falso às 15:29:30, sai o aviso da Fenda com `/warp ESCARPA`; às 15:30:00 a onda 1 (8 Estilhaços) surge.
- [x] No sábado às 21:00, a Invasão não começa; nos outros dias, começa.
- [x] Servidor ligado às 14:00:10 não começa a Invasão das 14:00; a próxima é às 15:00.
- [x] Herói nível 19 ataca uma Cria: dano 0, mensagem de nível mínimo; a Cria não o escolhe como alvo. Herói nível 20 causa dano normal.
- [x] Invasão com uma Cria viva aos 300 s: os monstros somem e sai "terminou sem vencedor".
- [x] Fenda vencida com 6 jogadores no placar e o 2º offline: o 1º recebe 3 M e 3 runas, o 3º e o 4º recebem 1,5 M e 2 runas, o 5º e o 6º recebem 700 000 e 1 runa; o 2º não recebe nada. Teste: `RiftPrizeTests.SixOnTheBoard_SecondOffline_PrizesFollowTheOrderAndTheSecondGetsNothing`.
- [x] Prêmio da Fenda com mochila cheia: fica no chão aos pés do herói, outro jogador recebe "reservado para outro jogador" até 120 s, e o item some aos 300 s. Teste: `RiftPrizeTests.FullBag_PrizeStaysOnTheGround_ReservedFor120s_AndGoneAt300s`.
- [x] Fenda sem matar o Colosso em 600 s: os monstros somem e ninguém recebe prêmio. Teste: `RiftPrizeTests.ColossusAliveAfter600s_MonstersVanish_AndNobodyGetsAPrize`.
- [x] Quem está na Escarpa vê a onda, o próprio lugar e o dano a cada segundo, e o placar fecha com a Fenda. Teste: `RiftPrizeTests.HeroAtTheEscarp_SeesHisPlaceAndDamageEverySecond_AndTheBoardClosesWithTheRift` (a faixa no HUD pede captura no Unity).
- [x] Herói nível 19 no portal do Pântano (20): recusado com a mensagem; nível 20: atravessa e não volta antes de 2 s.
- [x] Herói de pé dentro da área segura do Vale anda a no máximo 4,4 m/s (era 2,2); fora dela, na velocidade normal.

**Unclear**:
- ✅ O `docs/DESIGN.md` foi alinhado ao código em 2026-12-02: Vale de 340 m, muralha a 52 m (a área segura é o miolo dentro dela) e
  os dois portais a leste, lado a lado. A Escarpa já está na tabela de mapas.
- ✅ DECIDIDO: o roteiro antigo do DESIGN.md (Catacumbas 40–70 ... Cidadela 200+) é substituído pelas faixas de 120 a 400 da seção 3.9.
- ✅ DECIDIDO: os eventos passam a ter horários fixos do dia (seção 3.9). No código desde 2026-11-30 (`Core/Time/Schedule.cs`, story `mapas-e-portais/story-002`).
- ✅ DECIDIDO: a Invasão fica só para níveis mais altos (proposta: 20+). O código ainda não tem nível mínimo.

---

**Definition of Done**:
- [x] Autor confirma as faixas de nível dos mapas e do roteiro.
- [x] Autor confirma o tipo de relógio dos eventos.
- [ ] Autor confirma os horários, o nível 20 da Invasão e as faixas da seção 3.9.
- [x] Código: agenda de horários fixos no lugar de `EventInterval` e `RiftInterval`, com teste usando relógio falso.
- [x] Código: nível mínimo da Invasão (dano e aggro), com teste.
- [x] `docs/DESIGN.md` atualizado com o tamanho atual do Vale, a Escarpa e a Fenda. (Vale de 340 m, Escarpa e Fenda na seção de mapas.)
- [x] Teste da Fenda com dois jogadores, conferindo a ordem do prêmio. Teste: `RiftTests.RiftOpensOnTimerWithWavesThenColossusAndRewardsTopDamage`.

---

## Open Questions and Follow-Up Work

Respondidas por Alex Lima em 2026-11-29:
1. ~~Relógio relativo ou horários fixos?~~ Horários fixos do dia. Proposta na seção 3.9.
2. ~~Refazer as faixas do roteiro?~~ Sim. Proposta na seção 3.9 (120 a 400).
3. ~~Invasão aberta a todos?~~ Só níveis mais altos. Proposta: 20+.

Pendente:
4. ~~Atualizar o `docs/DESIGN.md` para o mapa atual.~~ Feito em 2026-12-02 (eventos fixos, Escarpa, Fortaleza, cerco, faixas 120–400).

## Version History

| Date | Author | Changes |
|------|--------|---------|
| 2026-11-29 | Claude (reverse-doc) | Documentação inicial a partir do código |
| 2026-11-29 | Claude | Decisões: horários fixos, Invasão para níveis altos, faixas 120–400 (seção 3.9) |
| 2026-11-29 | Claude | Revisão cruzada: nomes dos monstros, /warp com PK e cerco, renascer por mapa, mapa 5, choque de horário |
| 2026-11-29 | Claude | 2ª revisão: Fortaleza em instância própria e na tabela de mapas, sem /warp, Overview corrigido |
| 2026-11-29 | Claude | 3ª revisão: mapa 5 por canal e instância da batalha, canal de origem, login e reinício |
| 2026-11-29 | Claude | 4ª revisão: Fortaleza comum esvazia e fecha às 21:00, vaga guardada no canal de origem |
| 2026-11-29 | Claude | Design review lean: critérios testáveis, prazo do prêmio da Fenda explicado |

*This document was generated by `/reverse-document design Assets/Scripts/Core/World/MapDefinition.cs`*
