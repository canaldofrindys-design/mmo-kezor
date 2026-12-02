# Guildas e guerra de guildas — Design Document

> **Reverse-documented from implementation** — gerado por `/reverse-document` a partir de
> `Assets/Scripts/Core/Server/{Guilds,GameServer.Guild,GameServer.War,Ranking}.cs` em 2026-11-29, no commit `3281ff2`.
> Isto registra o que o código **faz**. O que está marcado `INTENT UNKNOWN` foi inferido e não confirmado pelo autor.
> Onde este documento e o código discordarem, não assuma que o documento é o requisito.

---
**Status**: Reverse-Documented
**Source**: `Guilds.cs`, `GameServer.Guild.cs`, `GameServer.War.cs`, `Ranking.cs` (`Guilds`)
**Date**: 2026-11-29
**Verified By**: — (aguardando o autor)
**Implementation Status**: Implemented
**Systems**: 18 (Guildas e guerra de guildas) do `systems-index.md`
---

## Summary

Um herói de nível 100 funda uma guilda com o Hadrik, na vila, sem pagar ouro, como no MU (conferido no OpenMU em 2026-12-02).
Para entrar numa guilda o herói precisa de nível 6. O limite de membros é o nível do líder ÷ 10, com três cargos (líder, oficial e membro), chat próprio e o nome acima da cabeça de cada membro. Dois líderes podem marcar uma
guerra de 10 minutos. Cada abate entre as duas guildas vale 1 ponto e não dá PK. O resultado fica no histórico da
guilda e pesa no ranking de guildas.

> **Quick reference** — Layer: `Meta` · Priority: `Alpha` · Key deps: `Grupo e PK`, `Mapas e eventos`, `Ranking`, `Persistência`

## Overview

A guilda é a identidade de longo prazo do jogador num servidor de até 100 pessoas por canal. Ela não dá bônus de
atributo. Ela dá nome, chat, um placar de vitórias e a guerra, que é o PvP organizado e sem punição. As guildas ficam
salvas em `guilds/<nome>.json`, ao lado dos personagens.

## Player Fantasy

"Somos a guilda X, e o servidor inteiro sabe quando ganhamos." O anúncio da fundação e do resultado da guerra vai para
todos os jogadores. O nome da guilda acima do herói (art bible, seção 4) é o que outros jogadores leem à distância.

## Detailed Design

### 3.1 Fundar

`GUILD CREATE <nome>` só funciona se:
- o herói não está em guilda;
- está na área segura a até 6,5 m do Hadrik;
- o nome tem de 3 a 14 letras ou números e ainda não existe (sem diferença de maiúsculas);
- o herói tem nível 100 ou mais.

Não se paga ouro (MU; `Guild.CreateCost` = 0 fica como botão de ajuste). O fundador vira líder e o servidor inteiro recebe "A guilda X foi fundada por Y!".

### 3.2 Membros e cargos

| Ação | Quem pode | Regra |
|---|---|---|
| `INVITE <nome>` | líder e oficiais | alvo online e sem guilda; guilda com menos de 30. O convite substitui o anterior do alvo e não vence com o tempo. |
| `ACCEPT` / `DECLINE` | convidado | aceita ou recusa o último convite; checa de novo se a guilda está cheia |
| `LEAVE` | qualquer um | se a guilda fica vazia, é dissolvida. Se o líder sai, o primeiro oficial da lista vira líder (ou o primeiro membro). |
| `KICK <nome>` | líder e oficiais | só expulsa quem tem cargo **menor** que o seu. Oficial não expulsa oficial. |
| `PROMOTE` / `DEMOTE <nome>` | só o líder | muda entre oficial e membro. Não existe passar a liderança por comando. |
| `DISBAND` | só o líder | apaga a guilda e o arquivo dela |
| `INFO` | qualquer um | manda a lista de membros com cargo e se estão online |
| `/g texto` (`GSAY`) | qualquer membro | chat da guilda, até 120 caracteres, para os membros online em qualquer mapa |
| `/a texto` (`ASAY`) | qualquer membro de guilda aliada | chat da aliança para os membros online das guildas aliadas, em qualquer canal |

- Não há limite de oficiais.
- O líder não pode apagar o personagem sem antes passar a liderança ou dissolver a guilda (`DELETE` responde com erro).
- Desconectar apaga o convite de guilda pendente.

### 3.3 Guerra de guildas

1. **Declarar:** o líder usa `GUILD WAR <guilda>`. Nenhuma das duas pode estar em guerra. A outra guilda recebe o aviso.
   A declaração vale 120 s (`WarInviteSeconds`).
2. **Aceitar:** o líder da outra guilda usa `WARACCEPT` ou `WARDECLINE`. Ao aceitar, a guerra começa na hora, dura 600 s
   (`WarDuration`) e é anunciada para o servidor inteiro.
3. **Pontos:** um abate de um membro da guilda inimiga vale 1 ponto para a guilda de quem matou. O abate não dá PK
   (`CountWarKill`). O placar vai para as duas guildas a cada ponto.
4. **Lugar:** a guerra vale em todos os mapas, menos na área segura da vila, onde o PvP é proibido.
5. **Fim:** no fim do tempo, o lado com mais pontos ganha uma vitória e o outro uma derrota. Placar igual dá empate para
   os dois. O resultado é salvo e anunciado para todos.
6. **Guilda dissolvida no meio:** a guerra acaba na hora, sem vencedor e sem registro.
7. **`WARINFO`:** mostra o placar e o tempo restante, ou o histórico de vitórias, derrotas e empates.

Uma guilda só pode estar em uma guerra por vez.

### 3.4 Ranking de guildas

Pontuação da guilda = soma da pontuação individual dos membros no ranking + 1 000 por vitória em guerra. O ranking mostra
as 10 maiores. A pontuação individual está em `social-economy.md` §3.4.

### 3.5 Decisões de 2026-11-29 (Alex Lima)

**Sem fogo amigo na guilda.** Já está no código: `CanAttackPlayer` recusa o ataque entre membros da mesma guilda com
"não pode atacar a sua guilda". Teste: `GuildTests.GuildMembersCannotAttackEachOther`.

**Fundar e tamanho seguem o MU.** No código: o limite de membros e o nível 100 para fundar (2026-12-02). Em
2026-12-02 o Claude conferiu no OpenMU: o NPC da guilda só abre a fundação para nível 100 (`TalkNpcAction`), fundar não cobra
ouro (`GuildCreateAction`) e entrar pede nível 6 (`GuildRequestAction`). O OpenMU não tem limite de membros nessas ações; fica o do
MU clássico:
- nível 100 para fundar, no NPC da guilda, sem custo em ouro;
- nível 6 para entrar (`Guild.JoinMinLevel`, conferido no `GUILD ACCEPT`);
- o limite de membros depende do nível do líder (nível ÷ 10);
- o Comandante soma Comando ÷ 10 ao limite (regra do Dark Lord no MU, registrada em `classes-and-attributes.md` §3.4), até 80 membros;

Os testes de guilda passaram a usar heróis de nível 100.

**A guerra vira cerco ao castelo, com a mecânica do MU e limite de 10 minutos.** Implementado no épico `cerco-ao-castelo` (`castle-siege.md`). Leitura do Claude
sobre a resposta:
- A guerra de guildas passa a ter um objetivo: dominar o castelo, como no Cerco (Castle Siege) do MU.
- A guilda atacante precisa romper as defesas e tomar o trono (no MU, o líder segura a coroa enquanto aliados seguram os interruptores).
- O tempo é de 10 minutos. Quem estiver com o castelo no fim do tempo vence. Se ninguém tomar o castelo, a guilda defensora fica com ele.
- O castelo é um mapa novo (sistema 29 do índice) e ainda não existe.
- O design completo está em [castle-siege.md](castle-siege.md).
- A guerra por abates atual (§3.3) continua como um modo separado, como no MU (decidido em 2026-11-29).
- Alianças de até 3 guildas foram aprovadas como pré-requisito do cerco (§3.6).

**Líder que renasce (revisão cruzada de 2026-11-29).** O renascimento volta o líder ao nível 1, e o limite de membros
cai junto. Os membros que já estão na guilda ficam. A guilda só aceita novos convites quando couber no limite novo.
Para o cerco, o nível 200 do líder é conferido só na inscrição.

### 3.6 Aliança de guildas (decidida em 2026-11-29, estilo MU)

- Até 3 guildas por aliança. A guilda que cria a aliança é a principal.
- O líder da principal convida (`GUILD ALLY INVITE <guilda>`) e expulsa as outras. O líder de cada guilda aceita ou sai.
- Uma guilda só pode estar numa aliança.
- Não há fogo amigo entre guildas aliadas, em nenhum mapa (`party-and-pk.md` §3.4).
- Há um chat de aliança (`/a texto`).
- A aliança entra junta no cerco. Na guerra por abates, a guerra continua sendo entre duas guildas, não entre alianças.
- Uma guilda em guerra por abates contra uma aliada precisa sair da aliança antes.
- **Travas da semana do cerco (decidido por Alex Lima em 2026-11-29, 2ª revisão cruzada):** de quinta 12:00 até sábado 21:10, as guildas da dona e das alianças
  atacantes não podem usar `LEAVE`, `KICK`, `DISBAND` nem entrar, sair ou expulsar da aliança (`castle-siege.md` §3.1).
- **Guerra por abates no cerco:** abates dentro da Fortaleza durante a batalha não contam ponto na guerra por abates (`castle-siege.md` §3.6).

### 3.7 Cofre da guilda e cargos no cerco

- Cada guilda tem um cofre de ouro, salvo junto com a guilda. **O cofre é sempre da guilda** (decidido por Alex Lima em 2026-11-29, 2ª revisão cruzada): perder o castelo
  não passa o ouro para a nova dona.
- Entra no cofre: o imposto do castelo (`castle-siege.md` §3.7). Qualquer membro pode depositar ouro.
- Só o líder saca, até 50 000 000 por saque. As melhorias do castelo saem do cofre.
- **Cofre na dissolução (decidido por Alex Lima em 2026-11-29):** a guilda só se dissolve com o cofre vazio. `DISBAND`, a saída do último membro e a dissolução da principal da aliança são recusados enquanto houver ouro no cofre ("Saque o cofre antes de dissolver a guilda."). Técnica em ADR-0016.
- O "vice" do MU (assistente do líder) é o **oficial** do Kezor. Não há cargo novo.

## Formulas

| Fórmula | Expressão | Valor atual |
|---|---|---|
| Custo de fundar | `Guild.CreateCost` | 0, como no MU (OpenMU `GuildCreateAction` não cobra) |
| Nível para entrar | `Guild.JoinMinLevel` | 6, como no MU (OpenMU `GuildRequestAction`) |
| Nível para fundar | `Guild.CreateMinLevel` | 100 (MU, no código desde 2026-12-02) |
| Limite de membros | `Guild.MemberLimit` | `nível do líder ÷ 10` (+ Comando ÷ 10 no Comandante), até `Guild.MemberCap` = 80; sem linha de ranking do líder, `Guild.MaxMembers` = 30 (código desde 2026-12-02) |
| Ponto da guerra | 1 por abate de inimigo | — |
| Resultado | `ScoreA > ScoreB` vitória de A; igual = empate | — |
| Pontuação de guilda | `Σ Score(membro) + 1 000 × Wins` | — |

## Edge Cases

- **Membros da mesma guilda:** desde 2026-11-29 não podem se atacar, igual ao grupo.
- **Herdeiro do líder:** o oficial mais antigo (hora de entrada guardada por membro); sem oficial, o membro mais antigo; empate pela ordem do arquivo (ADR-0016, Decisão 10; código desde 2026-12-02).
- **Convite de guilda não vence:** diferente do grupo (30 s), o convite de guilda fica até o alvo responder, receber outro convite ou sair.
- **Guerra contra guilda pequena:** não há mínimo de membros online. Uma guilda pode declarar guerra contra outra que tem só 1 pessoa online.
- **Abates repetidos:** matar o mesmo inimigo várias vezes conta todos os pontos. O inimigo renasce na vila e volta.
- **Vitória por 0 x 0:** empate. Uma guerra sem ninguém lutando ainda soma um empate no histórico.
- **Fim do tempo com servidor desligado:** a guerra fica só na memória. Se o servidor reinicia, ela some sem resultado.
- **Ranking inflado por vitórias combinadas:** duas guildas podem combinar guerras para somar 1 000 por vitória. Não há limite de guerras por dia.
- **Brasão:** sai do nome da guilda (`GuildEmblem.Of`, sem campo novo no snapshot nem no banco): escudo com campo de uma de seis
  cores, partição opcional (partido, cortado ou asna) e uma figura (estrela, torre, chama, coroa, cruz ou lua) em ouro, prata ou
  carvão. Cores no grupo `interface` da paleta (`brasao_campo`, `brasao_carga`). Vai ao lado do nome do herói; na batalha do cerco o
  ícone do lado toma o lugar dele. Teste: `GuildEmblemTests`.

## Dependencies

| Sistema | Direção | Interface |
|---|---|---|
| Grupo e PK (15, 16) | este fornece | `CountWarKill` tira o PK do abate na guerra |
| Mapas e eventos (13) | este depende | área segura, NPC Hadrik (`role = guild`) |
| Ranking (19) | depende deste | `Wins`, membros da guilda |
| Persistência (21) | este depende | `IGuildRepository`, `guilds/<nome>.json` |
| Contas e personagens (20) | este depende | bloqueio de apagar o personagem líder |
| HUD (23) | depende deste | `@GUILD` (lista e cargos), `@EV WAR`, `WARINVITE`, `WAREND`, nome da guilda no snapshot |
| Cerco ao castelo (29) | depende deste | aliança, cofre, cargos, guilda dona |
| Combate e skills (2) | depende deste | proteção de guilda e aliança na checagem de ataque |
| Classes e atributos (1) | este depende | Comando do Comandante no limite de membros |

## Tuning Knobs

| Parâmetro | Atual | Origem | Efeito |
|---|---|---|---|
| `Guild.CreateMinLevel` | 100 | MU | quando o jogador pode fundar |
| `Guild.CreateCost` | 0 | 0–1 000 000 | dreno de ouro (MU: 0) |
| `Guild.JoinMinLevel` | 6 | 1–20 | quando o novato pode entrar (MU: 6) |
| `Guild.MemberLimit` / `Guild.MemberCap` | nível ÷ 10 (+ Comando ÷ 10), até 80 | MU clássico (o OpenMU não limita nessas ações) | tamanho da guilda |
| Guildas por aliança | 3 | MU | tamanho da aliança |
| Saque máximo do cofre | 50 000 000 | MU | segurança do cofre |
| `WarInviteSeconds` | 120 s | Kezor | prazo para aceitar a guerra |
| `WarDuration` | 600 s | Kezor | duração da guerra |
| Peso da vitória no ranking | 1 000 | Kezor | quanto a guerra pesa |
| Raio do Hadrik | 6,5 m | Kezor | distância para fundar |

## Acceptance Criteria

**Verified (lido no código atual):**
- ✅ Fundar exige nível 100, nome válido e o Hadrik por perto, sem custo em ouro (`GuildTests.CreateNeedsNpcAndLevel_AndIsFreeAsInMu`).
- ✅ Entrar exige nível 6 (`GuildTests.JoinBelowLevelSix_IsRefused_AsInMu`).
- ✅ Só líder e oficiais convidam; só o líder muda cargos e dissolve.
- ✅ Oficial não expulsa oficial nem o líder.
- ✅ A liderança passa para um oficial quando o líder sai.
- ✅ A declaração de guerra vence em 120 s.
- ✅ Abate na guerra soma ponto e não dá PK.
- ✅ O resultado grava vitória, derrota ou empate e é salvo.

**Unclear**:
- ✅ DECIDIDO e aplicado: sem fogo amigo na guilda.
- ✅ DECIDIDO: fundar e tamanho seguem o MU (§3.5). Conferido no OpenMU em 2026-12-02: nível 100, sem ouro, nível 6 para entrar.
- ✅ DECIDIDO: a guerra vira cerco ao castelo em 10 minutos, com a mecânica do MU (§3.5). O mapa do castelo é a Fortaleza de Cinzarrubra (mapas 5 e 105).
- ✅ Brasão da guilda ao lado do nome (2026-12-02). Falta a captura no Unity.
- ✅ O cerco entre guildas (sistema 29) está no código: épico `cerco-ao-castelo`, `castle-siege.md`.

---

**Definition of Done**:
- [x] Autor decide as três perguntas abaixo.
- [x] Regras de guilda do MU conferidas no OpenMU e aplicadas (2026-12-02: fundar sem ouro, nível 6 para entrar; `GuildTests.JoinBelowLevelSix_IsRefused_AsInMu`, `GuildTests.CreateNeedsNpcAndLevel_AndIsFreeAsInMu`).
- [x] GDD do Cerco ao castelo: `castle-siege.md`.
- [x] Código: aliança, cofre e limite de membros pelo nível do líder (2026-12-02, stories guildas-compartilhadas 003 a 005).
- [x] Teste da guerra: dois abates, fim do tempo e resultado salvo: `RankingWarTests.WarCountsKillsWithoutInfamyAndRecordsTheWinner` (lê a vitória e a derrota do JSON salvo; falha se o fim da guerra não grava a guilda).

---

## Open Questions and Follow-Up Work

Respondidas por Alex Lima em 2026-11-29:
1. ~~Fogo amigo?~~ Desligado. Aplicado.
2. ~~Fundar e tamanho?~~ Igual ao MU, conferido no OpenMU (2026-12-02).
3. ~~Fim da guerra?~~ 10 minutos, com o objetivo de dominar o castelo, mecânica do MU.

5. ~~A guerra por abates continua depois do Cerco?~~ Sim, como modo separado (igual ao MU).
4. ~~Brasão da guilda?~~ Feito: sai do nome da guilda (Edge Cases, "Brasão"; 2026-12-02).

## Version History

| Date | Author | Changes |
|------|--------|---------|
| 2026-11-29 | Claude (reverse-doc) | Documentação inicial a partir do código |
| 2026-11-29 | Claude | Decisões: sem fogo amigo, regras do MU, cerco ao castelo (§3.5) |
| 2026-11-29 | Claude | Revisão cruzada: aliança (§3.6), cofre e cargos (§3.7), líder que renasce, valores decididos nas tabelas |
| 2026-11-29 | Claude | 2ª revisão: cofre sempre da guilda, travas da semana do cerco, resumo e sistema 29 corrigidos |

*This document was generated by `/reverse-document design Assets/Scripts/Core/Server/Guilds.cs`*
