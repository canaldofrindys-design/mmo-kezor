# Vigília da Chama — Design Document

> **Proposta do Claude** (bloco autônomo de 2026-12-02, com a autorização de Alex Lima para aplicar as recomendações). Primeiro dos
> dois eventos planejados do sistema 27 (`maps-and-events.md` §3.9, `docs/DESIGN.md`: "defender a Fonte em ondas"). A mudança de
> lugar (Santuário em vez da Fonte do Vale) está explicada em §3.1. Os números podem ser ajustados por Alex sem mexer no resto.

---
**Status**: Designed (proposta; aguardando revisão de Alex)
**Author**: Claude
**Date**: 2026-12-02
**Implementation Status**: In Progress (épico `vigilia-da-chama`)
**Systems**: sistema 27 (Mapas e eventos do roteiro), 12 (Monstros e IA) e a agenda de eventos (ADR-0013)

## Summary

A cada duas horas, às :45, a Pira do Santuário da Vigília começa a se apagar. Heróis de nível 150+ entram de graça pelo
`/warp VIGILIA` e defendem a Pira de cinco ondas que marcham dos três portões; a última traz o Devorador de Brasas. Derrubar o
Devorador com a Pira acesa premia os cinco que mais causaram dano, com ouro proporcional à chama que sobrou.

## Overview

A Vigília é o evento cooperativo da faixa 150–250: diferente da Invasão (caça livre no Vale) e da Fenda (ondas que só atacam
heróis), aqui os monstros ignoram quem não estiver no caminho e vão direto para um alvo fixo. Perder tempo num monstro deixa
outros passarem. O evento dura no máximo 10 minutos e acaba em vitória (Devorador caído) ou derrota (Pira apagada ou tempo
esgotado). Vinte segundos depois do fim todos voltam ao Vale.

## Player Fantasy

"Somos a última linha diante da Pira." O grupo se divide entre os três portões, ouve a chama baixar a cada monstro que passa e
se junta no centro quando o Devorador atravessa o portão norte. O prêmio cresce com a chama que sobrou, então defender bem vale
mais do que só bater no chefe.

## Detailed Design

### 3.1 Mapa: Santuário da Vigília (id 11)

| Campo | Valor |
|---|---|
| Tamanho | 80 × 80 m, plano, pedra queimada |
| Nível mínimo | 150 |
| `/warp` | `VIGILIA`, custo 0, **só do aviso (30 s antes) até o fim do evento** (`EventOnly`) |
| Chegada | (14, 40), lado oeste |
| Pira | obstáculo de raio 2,5 m no centro (40, 40) |
| Braseiros | 4 obstáculos de raio 1 m em (28,28), (52,28), (28,52), (52,52) |
| Portões | norte (40, 72), leste (72, 40), sul (40, 8): de onde saem as ondas |
| Portal | (6, 40) → Vale de Brasalume, ao lado da Fonte |
| Área segura | nenhuma |

**Por que não na Fonte do Vale**: a vila tem área segura, e monstros não entram nela (regra do servidor usada por todos os mapas).
Abrir a vila ao combate de hora em hora mudaria o ponto de encontro e o comércio. Um mapa só do evento mantém a vila intocada e
deixa a Pira no lugar da Fonte, com a mesma ideia ("defender a chama de Brasalume").

Fora do evento o `/warp VIGILIA` responde "Santuário da Vigília só abre na hora da Vigília da Chama (horas pares, :45)". O
portal do Santuário para o Vale funciona sempre. Quem entra no jogo (login) dentro do Santuário fora do evento aparece no Vale.

### 3.2 Agenda

Horas pares no horário de Brasília (00:45, 02:45, …, 22:45), aviso de 30 s para todos, não pula durante a batalha do cerco
(o cerco é outra instância). Evento já aberto (GM `VIGIL`) pula o horário. Agenda em `EventSchedule.Default` (ADR-0013).

### 3.3 Ondas

| Onda | Monstros | Quantidade | Nível | HP |
|---|---|---|---|---|
| 1 | Faísca Faminta (flutua) | 12 | 160 | 13 700 |
| 2 | Carvoeiro Oco | 12 | 180 | 16 100 |
| 3 | Atiçador de Cinzas | 12 | 200 | 18 500 |
| 4 | Bruto de Escória (bruto) | 12 | 220 | 24 000 |
| 5 | Devorador de Brasas (chefe) + 6 Brutos de escolta | 7 | 240 | 240 000 (chefe) |

- Cada onda se divide pelos três portões (4 por portão, com espalhamento de 4 m).
- A próxima onda sai quando a atual acaba (morta ou queimada na Pira) **ou** 75 s depois de sair, o que vier antes.
- Os monstros marcham até a Pira. Um herói a menos de 7 m (9 m para o Devorador) puxa o monstro para combate; se o herói morrer,
  fugir ou sair do mapa, o monstro volta a marchar (sem curar).
- Os monstros da Vigília não renascem, não têm leash e somem no fim do evento. Matar um dá experiência e drop normais.

### 3.4 Pira e chama

- A Pira começa com 100 de chama.
- Monstro comum que chega à Pira se joga nela: tira **4** de chama e some (sem experiência nem drop).
- O Devorador fica batendo: **10** de chama a cada golpe (intervalo de 1,9 s).
- Chama 0 = derrota imediata. 600 s sem o Devorador cair = derrota.

### 3.5 Prêmio (só na vitória)

Os 5 heróis com mais dano somado nos monstros da Vigília (como a Fenda), ainda conectados:

| Lugar | Runas | Ouro com Pira cheia |
|---|---|---|
| 1º | 3 | 3 500 000 |
| 2º–3º | 2 | 1 800 000 |
| 4º–5º | 1 | 800 000 |

O ouro é multiplicado pela chama que sobrou (§Formulas). O Devorador ainda solta o seu drop de chefe (3 runas garantidas).

### 3.6 Cliente

- Cena do Santuário: chão de pedra queimada, Pira com brilho no centro, braseiros, três arcos de portão.
- HUD: barra de chama no topo ("Pira 76/100 · Onda 3/5") enquanto o herói está no Santuário, a partir de `@EV VIGIL;chama;máx;onda;ondas;ativo`.
- Tintas próprias para os 5 monstros (paleta `vigilia`), até haver modelos.

## Formulas

| Fórmula | Expressão | Valores atuais |
|---|---|---|
| Ouro do prêmio | `G(lugar, chama) = Base(lugar) × (50 + 50 × chama / 100) / 100` (divisão inteira) | `Base` = 3,5M (1º), 1,8M (2º–3º), 0,8M (4º–5º) |
| Chama perdida por onda sem defesa | `12 × 4 = 48` | duas ondas perdidas apagam a Pira |
| Experiência informativa | `BaseExpFor(N) = (N+25)·N/3 + (N−64)·⌊N/4⌋` | 13 707 (160) a 31 760 (240) |
| Status dos monstros | as mesmas fórmulas do roteiro (`map-frost-peak.md` §Formulas) | tabela §3.3 |

Variáveis: `lugar` 1–5; `chama` 0–100 (inteiro).
Exemplos: `G(1, 100)` = 3 500 000; `G(1, 0)` = 1 750 000; `G(2, 50)` = 1 800 000 × 75 / 100 = 1 350 000. Com 40 de chama o
1º lugar (2 450 000) ainda ganha mais que o 2º com a Pira cheia (1 800 000).

### Simulação (2026-12-02)

`Build/Sim` (`dotnet run -c Release --project Build/Sim -- vigil --heroes N --level L [--skills]`): heróis-bot equipados como
jogadores da faixa, um terço em cada portão, vida cheia a cada 0,5 s. Com `--skills` usam o Ciclone de Aço nas ondas e a
Estocada Mortal no Devorador, como um jogador faria. Evidência em `production/qa/evidence/eventos-simulacao.md`.

| Grupo (com skills) | Resultado |
|---|---|
| 6 heróis nível 160 ou 170 | derrota por tempo (o Devorador não cai em 600 s) |
| 12 heróis nível 160 | vitória aos 372 s |
| 12 heróis nível 170 | vitória aos 328 s |
| 6 heróis nível 240 | vitória aos 275 s |

Os números da §3.3 e da §3.4 ficam como estão: um grupo médio (10–12 heróis no começo da faixa) vence; um grupo pequeno só vence
no topo da faixa. Só com golpe básico, 12 heróis nível 170 perdem por tempo; um ajuste feito com essa simulação (Devorador com
180 000, evento de 720 s) foi desfeito quando a simulação com skills mostrou que ele deixava 6 heróis nível 160 vencerem.

## Edge Cases

- **Ninguém defende**: as ondas chegam à Pira, cada uma tira até 48; a 3ª onda apaga a Pira. Anúncio de derrota, sem prêmio.
- **Herói premiado saiu do jogo antes do fim**: perde o lugar; o próximo da lista sobe.
- **Devorador morto por sangramento (DoT) de quem já saiu**: conta como vitória do mesmo jeito.
- **Evento aberto pelo GM fora do horário**: o horário seguinte da agenda é pulado se o evento ainda estiver ativo.
- **Herói abaixo de 150**: `/warp` responde "exige nível 150".
- **Fim do evento com herói morto no Santuário**: volta ao Vale na evacuação (20 s) ou ao renascer.
- **Mundo sem o Santuário** (instância do cerco): a agenda ignora a Vigília e o GM recebe "mundo sem Santuário".

## Dependencies

| Sistema | Direção | Interface |
|---|---|---|
| Agenda de eventos (ADR-0013) | este depende | slot `vigil` em `EventSchedule.Default` |
| Mapas e portais (13) | este depende | `MapDefinition.EventOnly`, `/warp`, portal de saída |
| Monstros e IA (12) | este depende | campos de marcha em `Monster` (`Marching`, `MarchX/Z`, `MarchStop`) |
| Drops e ouro (11) | este depende | `DropSystem.RandomRune`, drop de chefe do Devorador |
| Fenda (evento da Escarpa) | referência | mesmo prêmio por ranking de dano |
| Mapas e eventos (`maps-and-events.md` §3.9) | depende deste | a Vigília sai da lista de eventos planejados |

## Tuning Knobs

| Knob | Valor | Faixa segura | Afeta |
|---|---|---|---|
| `VigilWaveSize` | 12 | 8–20 | pressão em cada portão |
| `VigilWaveSeconds` | 75 | 45–120 | quanto tempo o grupo tem por onda |
| `VigilLeakFlame` | 4 | 2–8 | punição por deixar passar |
| `VigilBossHitFlame` | 10 | 5–20 | urgência no Devorador |
| `VigilDuration` | 600 s | 420–900 | tempo total |
| Ouro base 1º/2º–3º/4º–5º | 3,5M / 1,8M / 0,8M | ±50% | escoamento/entrada de ouro |
| Horário | horas pares, :45 | qualquer slot livre | concorrência com Invasão e Fenda |

## Acceptance Criteria

- [x] O mapa 11 existe com os números da §3.1; a Pira é sólida, cada portão tem caminho até ela, não há área segura (teste).
- [x] `/warp VIGILIA` falha fora do evento e funciona do aviso até o fim; nível 150+ (teste).
- [x] A 1ª onda tem 12 Faíscas; sem defesa elas chegam à Pira, tiram 4 cada e somem (teste).
- [x] Chama 0 encerra em derrota, sem prêmio, e 20 s depois todos estão no Vale (teste).
- [x] Derrubar o Devorador encerra em vitória; o 1º lugar recebe 3 runas e o ouro da fórmula (teste).
- [x] A agenda abre a entrada no aviso e começa às 02:45 de Brasília, nunca em hora ímpar (teste).
- [x] Login dentro do Santuário fora do evento aparece no Vale (teste).
- [ ] O cliente monta o Santuário e mostra a barra da chama (captura em `production/qa/evidence/`).

## Open Questions and Follow-Up Work

1. **Lugar**: Alex pediu "defender a Fonte". Se preferir mesmo a Fonte do Vale, é preciso uma regra de área segura que desliga no
   evento; o resto do servidor (ondas, marcha, prêmio) serve igual.
2. **Prêmio próprio** (cosmético ou título da Vigília) no lugar de runas. **Recomendação aplicada (Claude, 2026-12-02):** ficam as
   runas por enquanto, como os eventos do MU. Um título da Vigília seria o segundo título do jogo (o primeiro é o Campeão da Arena,
   `event-arena.md` §3.8); ele entra junto com um sistema geral de títulos, se Alex quiser.
3. **Modelos próprios** dos 5 monstros (Blender), no lugar das tintas.

## Version History

| Data | Autor | Mudança |
|---|---|---|
| 2026-12-02 | Claude | Proposta inicial (bloco autônomo) |
| 2026-12-02 | Claude | Simulação de grupo (`Build/Sim`): números confirmados, sem mudança |
