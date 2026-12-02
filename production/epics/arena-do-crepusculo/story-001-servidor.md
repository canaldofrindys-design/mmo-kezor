# Story 001: Arena, rodadas, crepúsculo, pontos, agenda e prêmio no servidor

> **Epic**: Arena do Crepúsculo
> **Status**: Complete
> **Layer**: Core
> **Type**: Logic
> **Estimate**: M (um dia)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/event-arena.md` §3.1–3.5 · **ADR**: ADR-0013 (agenda), ADR-0015 Decisão 2 (regras de PvP por World)

## Acceptance Criteria

- [x] Mapa 12 (`TwilightArena`): fosso com 5 colunas, arquibancada segura no oeste fora do crepúsculo, portal para o Vale.
- [x] Entrada de 60 s (agenda: horas ímpares às :15, pulada se cair na batalha do cerco; GM `ARENA`); fecha no início; menos de 2 = cancelada.
- [x] 3 rodadas: anel de partida, vida cheia, crepúsculo `R(t)` de 20 a 4 m em 90 s, 8%/s fora, fim com 1 de pé ou 120 s, pausa de 10 s.
- [x] PvP da Arena: todos contra todos (grupo e guilda não protegem), só lutadores de pé na rodada, fora da arquibancada.
- [x] Morte na Arena: sem PK nem guerra, desperta na arquibancada, fora até a próxima rodada.
- [x] Pontos 2/3/1, desempate por abates e quedas; pódio com 4+ lutadores: 3/2/1 runas e 2,5M/1,2M/0,6M.
- [x] Fim: evacuação em 20 s; login na Arena fora do evento cai no Vale.
- [x] `@EV ARENA;...` por herói (pontos próprios) a cada segundo da rodada; o `ClientState` lê.

## Completion Notes

**Completed**: 2026-12-02. `ArenaTests` (12 testes); suíte inteira verde.

- O PvP geral (`DefaultPvpRules`) não mudou: o `GameServer` desvia para `ArenaCanAttack` só no mapa 12, e `OnPlayerKilled` desvia
  para `OnArenaDeath` antes de qualquer PK, guerra ou cerco.
- `/warp` e portais perguntam `EventMapOpen` (Vigília e Arena), no lugar do teste só da Vigília.

**Evidência**: `production/qa/evidence/arena-crepusculo-simulacao.png` (servidor com 6 heróis nível 200 atacando o mais próximo:
posições na 1ª rodada, raio do crepúsculo e heróis de pé nas 3 rodadas, placar final com o pódio).
