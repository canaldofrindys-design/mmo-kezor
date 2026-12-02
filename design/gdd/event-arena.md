# Arena do Crepúsculo — Design Document

> **Proposta do Claude** (bloco autônomo de 2026-12-02, com a autorização de Alex Lima para aplicar as recomendações). Segundo e
> último evento planejado do sistema 27 (`maps-and-events.md` §3.9, `docs/DESIGN.md`: "PvP por rodadas"). Os números podem ser
> ajustados por Alex sem mexer no resto.

---
**Status**: Designed (proposta; aguardando revisão de Alex)
**Author**: Claude
**Date**: 2026-12-02
**Implementation Status**: In Progress (épico `arena-do-crepusculo`)
**Systems**: sistema 27 (Mapas e eventos do roteiro), PvP (`party-and-pk.md`, ADR-0015 Decisão 2) e a agenda de eventos (ADR-0013)

## Summary

A cada duas horas, às :15 das horas ímpares, a Arena do Crepúsculo abre por 60 segundos. Quem entra (nível 100+, `/warp ARENA`,
de graça) luta três rodadas de todos contra todos num fosso que o crepúsculo vai fechando. Abates e ficar de pé dão pontos; o
pódio leva runas e ouro quando pelo menos quatro heróis lutaram.

## Overview

A Arena é o PvP organizado do Kezor: sem PK, sem perda, sem guilda nem grupo protegendo ninguém. Cada rodada começa com todos em
volta do fosso com vida cheia; o círculo do crepúsculo encolhe de 20 m para 4 m em 90 s e queima quem fica fora, então ninguém
consegue fugir para sempre. Quem cai espera na arquibancada (segura) até a próxima rodada. São 3 rodadas de até 2 minutos com 10 s
de pausa: no máximo cerca de 7 minutos.

## Player Fantasy

"Hoje eu provo quem é o melhor do servidor." Um duelo de todos contra todos curto, com começo, meio e fim, em que a habilidade e o
equipamento contam mais do que o tamanho da guilda. Cair não custa nada além do orgulho, então vale entrar sempre.

## Detailed Design

### 3.1 Mapa: Arena do Crepúsculo (id 12)

| Campo | Valor |
|---|---|
| Tamanho | 64 × 64 m |
| Nível mínimo | 100 |
| `/warp` | `ARENA`, custo 0, **só nos 60 s de entrada** (`EventOnly`) |
| Fosso | centro (38, 32), mureta visual a 22,5 m; o crepúsculo começa em 20 m |
| Colunas | 5 obstáculos de raio 1,3 m: (31,39), (45,39), (31,25), (45,25) e (38,32) no centro |
| Arquibancada | área segura de raio 5 m em (8, 32), oeste; chegada em (9, 32) |
| Portal | (4, 35,5) → Vale de Brasalume, ao lado da Fonte |

A arquibancada fica fora do círculo inicial (30 m do centro contra 20 + 5): ninguém se esconde nela durante a rodada.

### 3.2 Agenda e entrada

- Horas ímpares no horário de Brasília (01:15, 03:15, …, 23:15). A Fenda é às :30 das mesmas horas (nível 80+): a Arena acaba antes.
- **Entrada**: o aviso sai 60 s antes e abre o `/warp ARENA` e o portal. No início, todos os heróis vivos na Arena viram lutadores
  e a entrada de lutadores fecha. Depois disso o `/warp` e o portal levam como **espectador** (§3.7).
- A batalha do cerco (sábado 21:00–21:10) termina antes das 21:15; a Arena tem o mesmo marcador da Invasão
  (`SkipDuringSiegeBattle`) para ser pulada se a batalha um dia passar desse horário.
- Menos de 2 lutadores: a Arena é cancelada e todos voltam ao Vale em 10 s.

### 3.3 Rodadas

1. Todos os lutadores vão para o anel de partida (raio 14 m, espaçados por igual), com vida e mana cheias.
2. O crepúsculo fecha linearmente de 20 m a 4 m nos primeiros 90 s e fica em 4 m.
3. Uma vez por segundo, quem está de pé **fora** do círculo perde 8% da vida máxima (a arquibancada não protege disso).
4. A rodada acaba quando sobra 1 de pé (ou nenhum) ou aos 120 s.
5. Pausa de 10 s: todos voltam à arquibancada, com vida cheia. Depois, a próxima rodada; após a 3ª, o fim.

### 3.4 Combate na Arena

- Todos contra todos: grupo, guilda e aliança **não** protegem dentro da Arena.
- Só se ataca durante a rodada, entre dois lutadores de pé, ambos fora da arquibancada.
- Área de skill continua sem atingir heróis (regra geral do PvP).
- Abate na Arena não dá PK, não conta ponto de guerra e não manda ao Vale: o herói desperta na arquibancada com vida cheia e fica
  fora até a próxima rodada.
- Sair da Arena (portal) ou do jogo tira o herói da rodada; os pontos ficam, mas o prêmio exige estar conectado no fim.

### 3.5 Pontos e prêmio

| Ação | Pontos |
|---|---|
| Abater um lutador | +2 |
| Último de pé na rodada | +3 |
| De pé quando o tempo acaba (mais de um) | +1 cada |
| Cair pelo crepúsculo | 0 para todos |

Desempate: mais abates, depois menos quedas. Com **4 lutadores ou mais**, o pódio (conectado) recebe:

| Lugar | Runas | Ouro |
|---|---|---|
| 1º | 3 | 2 500 000 |
| 2º | 2 | 1 200 000 |
| 3º | 1 | 600 000 |

Com 2 ou 3 lutadores a Arena acontece e anuncia o pódio, sem prêmio (evita farmar ouro com um herói alternativo). 20 s depois do
fim todos voltam ao Vale.

### 3.6 Cliente

- Cena: fosso de areia escura afundado, mureta de pedra com tochas, cinco colunas em tambores, arquibancada em três degraus com
  estandartes, aro da área segura.
- Anel do crepúsculo no chão (cor `arena_crepusculo.crepusculo`, vinho, nunca violeta) que acompanha o raio do servidor.
- HUD: faixa "Rodada 2/3 · de pé 5/8 · seus pontos 7 · 64 s" a partir de `@EV ARENA;rodada;rodadas;vivos;lutadores;raio;segundos;pontos;ativa;espectador`.
- Sol baixo, poeira de areia no ar, cor própria do portal.

### 3.7 Espectadores

- Do início da 1ª rodada ao fim, o `/warp ARENA` e o portal continuam abertos, mas quem chega só **assiste**: não entra no
  ranking, não ataca e não é atacado (a regra da §3.4 pede dois lutadores de pé).
- Lutador que sai da Arena (portal, `/warp` ou desconexão) depois do início fica fora das rodadas seguintes; os pontos ficam. Se
  voltar, volta como espectador. Isso fecha a brecha de sair para se curar fora e voltar na rodada seguinte.
- Uma vez por segundo durante a rodada, quem não está lutando (espectador ou caído) e saiu da arquibancada volta para ela: o
  fosso é só de quem está de pé. O crepúsculo não queima quem assiste.
- A faixa do HUD mostra "assistindo da arquibancada" no lugar dos pontos (campo 9 do `@EV ARENA`, `1` = espectador).

### 3.8 Ranking semanal

- A semana começa na segunda 00:00 de Brasília. Os pontos de cada Arena **com prêmio** (4+ lutadores) somam no ranking da
  semana, para todos os lutadores, até os que saíram antes do fim (o prêmio continua exigindo estar conectado). Arena sem prêmio
  não conta, pelo mesmo motivo do prêmio: alts.
- `RANKING ARENA` (aba "Arena" na janela do ranking): top 10 da semana por pontos; desempate pela pontuação geral e pelo nome.
  Protocolo `@RANK ARENA|pos;nome;classe;pontos;guilda`.
- Com canais, o ranking da Arena vive no Realm junto com o ranking geral (ADR-0016, Decisão 14): o canal manda
  `ArenaPointsSubmit` no fim da Arena. A linha do ranking guarda a semana e os pontos (`aw`, `ap` no JSON salvo).
- **Campeão da semana** (2026-12-02): o 1º da semana anterior ganha o título **Campeão da Arena** sobre o nome, a semana inteira,
  mesmo que volte a lutar. O ranking guarda a semana do título na linha do herói (`cw` no JSON) antes que a primeira Arena da
  semana nova zere os pontos da anterior. Com canais, o Realm confere uma vez por segundo e avisa todos os canais
  (`ArenaChampionNotice`); o cliente recebe `@EV CHAMP;nome`. Semana anterior sem Arena com prêmio: sem campeão.

## Formulas

| Fórmula | Expressão | Valores atuais |
|---|---|---|
| Raio do crepúsculo | `R(t) = R0 + (Rmin − R0) × min(1, t / Tf)` | `R0` = 20 m, `Rmin` = 4 m, `Tf` = 90 s |
| Queima por segundo | `Q = max(1, ⌊VidaMáx × P / 100⌋)` | `P` = 8 (morte em 13 s fora do círculo) |
| Pontos de um herói | `2 × abates + 3 × (rodadas como último de pé) + 1 × (rodadas de pé no tempo esgotado)` | máximo com 8 lutadores: 3 × (2 × 7 + 3) = 51 |

Variáveis: `t` = segundos desde o início da rodada (0–120); `VidaMáx` = vida máxima do herói.
Exemplos: `R(45)` = 20 − 16 × 0,5 = 12 m; `R(90)` = `R(115)` = 4 m. Herói com 5 000 de vida perde 400 por segundo fora do círculo.
Na simulação de 6 heróis nível 200 (evidência), o 1º fez 9 pontos e cada rodada durou de 12 s a 70 s.

## Edge Cases

- **Um só herói na entrada**: cancelada ("menos de 2 heróis"), volta ao Vale em 10 s, sem prêmio.
- **Dois heróis do mesmo jogador (alts)**: com menos de 4 lutadores não há prêmio; com 4 ou mais, o abuso exige 4 contas.
- **Todos caem ao mesmo tempo** (ex.: crepúsculo no último segundo): a rodada termina sem último de pé; ninguém ganha o bônus.
- **Tempo esgota com vários de pé**: +1 para cada um.
- **Herói morre por reflexo de dano**: conta como abate de quem refletiu, se ele for lutador de pé.
- **Herói desconecta na rodada**: sai da rodada; não recebe prêmio no fim.
- **Login dentro da Arena fora do evento**: aparece no Vale.
- **GM `ARENA`**: com a Arena fechada abre 60 s de entrada; com a entrada aberta começa na hora; em andamento, recusa.

## Dependencies

| Sistema | Direção | Interface |
|---|---|---|
| Agenda de eventos (ADR-0013) | este depende | slot `arena` em `EventSchedule.Default`, aviso de 60 s, pulado se cair na batalha do cerco |
| PvP (`party-and-pk.md`, ADR-0015 Decisão 2) | este depende | `GameServer.CanAttackPlayer` desvia para a regra da Arena no mapa 12; `OnPlayerKilled` não dá PK nem guerra |
| Mapas e portais (13) | este depende | `MapDefinition.EventOnly`, área segura, `/warp`, portal de saída |
| Drops e ouro (11) | este depende | `DropSystem.RandomRune` |
| Vigília da Chama (`event-vigil.md`) | referência | mesmo padrão de mapa de evento, evacuação e login |
| Mapas e eventos (`maps-and-events.md` §3.9) | depende deste | a Arena sai da lista de eventos planejados |

## Tuning Knobs

| Knob | Valor | Faixa segura | Afeta |
|---|---|---|---|
| `ArenaRounds` | 3 | 2–5 | duração total |
| `ArenaRoundSeconds` | 120 | 90–180 | teto de cada rodada |
| `ArenaShrinkSeconds` | 90 | 60–120 | ritmo do círculo |
| `ArenaMinRadius` | 4 m | 2–8 m | aperto do fim de rodada |
| `ArenaTwilightPercent` | 8% | 4–15% | quanto tempo se aguenta fora |
| `ArenaKillPoints` / `LastStanding` / `Timeout` | 2 / 3 / 1 | 1–5 | agressividade contra sobrevivência |
| `ArenaRewardMinFighters` | 4 | 3–8 | proteção contra farm de alts |
| Ouro do pódio | 2,5M / 1,2M / 0,6M | ±50% | entrada de ouro |
| Horário | ímpares, :15 | qualquer slot livre | concorrência com os outros eventos |

## Acceptance Criteria

- [x] O mapa 12 existe com os números da §3.1; arquibancada segura e fora do crepúsculo; anel de partida livre (teste).
- [x] O raio do crepúsculo segue a fórmula: 20, 12, 4, 4 m aos 0, 45, 90, 115 s (teste).
- [x] `/warp ARENA` só do aviso ao fim; depois do início quem chega é espectador (teste).
- [x] Espectador não ataca nem é atacado, não queima e volta à arquibancada se entrar no fosso; lutador que sai e volta não
  luta mais, mas mantém os pontos (testes).
- [x] A Arena com prêmio soma os pontos no ranking da semana; sem prêmio não soma; a semana vira na segunda 00:00 de Brasília;
  `RANKING ARENA` responde com o top e a posição, também pelo Realm com dois canais (testes).
- [x] Membros do mesmo grupo se atacam na Arena; abate dá +2, não dá PK, e o caído desperta na arquibancada fora da rodada (teste).
- [x] Último de pé ganha +3; pausa de 10 s; a rodada seguinte volta com todos de pé (teste).
- [x] Fora do círculo (até na arquibancada) perde 8% da vida por segundo e é eliminado, sem ponto para ninguém (teste).
- [x] 3 rodadas com 4 heróis: o 1º recebe 3 runas e 2 500 000; 20 s depois todos no Vale (teste).
- [x] Com 2 heróis não há ouro; com 1 a Arena é cancelada e ele volta ao Vale (testes).
- [x] A agenda abre a entrada às 03:14 e começa às 03:15 de Brasília, nunca em hora par (teste).
- [x] O `ClientState` lê o `@EV ARENA` e o login fora do evento cai no Vale (testes).
- [x] O 1º da semana anterior é o campeão da semana inteira, guardado no ranking e avisado a todos os canais (`ArenaTests.ArenaChampion_IsLastWeeksFirst_KeepsTheTitleAllWeek_AndSurvivesTheSave`, `ArenaChampion_WithoutRealm_IsAnnouncedAndSentToWhoLogsIn`, `RankingRealmTests.ArenaChampion_ComesFromTheRealm_ToBothChannels`).
- [ ] O título "Campeão da Arena" aparece sobre o nome do campeão (captura em `production/qa/evidence/`).
- [ ] O cliente monta o fosso, o anel do crepúsculo e a faixa da rodada (captura em `production/qa/evidence/`).

## Open Questions and Follow-Up Work

1. ✅ **Ranking da Arena** (semanal, por pontos): feito (§3.8). ✅ **Título do campeão** da semana: feito (§3.8, 2026-12-02), só
   para a Arena; um sistema geral de títulos fica para quando houver outro título.
2. **Equilíbrio entre classes no PvP**: a simulação (um herói de cada uma das 6 classes, todos nível 200, sem equipamento) deu de
   0 a 9 pontos. Um bot que só ataca o mais próximo não prova nada sobre classes: precisa de playtest real com Alex.
3. ✅ **Espectadores**: feito (§3.7).

## Version History

| Data | Autor | Mudança |
|---|---|---|
| 2026-12-02 | Claude | Proposta inicial (bloco autônomo) |
| 2026-12-02 | Claude | Espectadores (§3.7); quem sai depois do início não volta às rodadas |
| 2026-12-02 | Claude | Ranking semanal da Arena (§3.8) |
| 2026-12-02 | Claude | Título de campeão da semana (§3.8) |
