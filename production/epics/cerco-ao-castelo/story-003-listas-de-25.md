# Story 003: Listas de 25 e seladores

> **Epic**: Cerco ao castelo
> **Status**: Complete
> **Layer**: Feature
> **Type**: Logic
> **Estimate**: M (3–4 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/castle-siege.md` §3.2 · **Requirement**: `TR-siege-007`
**ADR**: ADR-0015 Decisões 4–5, ADR-0016 Decisão 10 (`JoinedUtc` contra `LocksStartUtc`)

## Acceptance Criteria

- [x] `SIEGE LIST ADD|REMOVE <herói>` e `SIEGE SEALER <herói>` pelo líder da principal (atacante ou dona), de quinta 12:00 até sábado 20:59; travada às 21:00.
- [x] Até 25 por aliança; um herói só numa lista; quem entrou na guilda depois de quinta 12:00 não entra; seladores: o líder e um oficial da principal.
- [x] Sem lista marcada, às 21:00 entram os 25 membros online de maior nível da aliança.

## Test Evidence

`Assets/Tests/EditMode/SiegeListTests.cs`.

## Completion Notes

**Completed**: 2026-12-02 · **Tests**: `SiegeListTests` (7). Mutações: sem gravar a semana na mudança e sem a checagem de quem entrou depois de quinta 12:00 quebram um teste cada.
**Como ficou**: `SiegeLists` (Core) guarda a lista de cada lado (a principal da aliança atacante, ou a principal da dona; a dona sem aliança é o próprio lado). O Realm grava as listas em `realm:siege:<semana>` (`lists`) a cada mudança e lê de volta ao ligar. `SIEGE LIST` mostra a lista em qualquer lugar; mudar pede o Capitão. O líder sela sempre que está na lista; `SIEGE SEALER` marca o oficial da principal (tirar o oficial da lista desmarca). `Realm.SiegeRoster(lado)` dá quem entra às 21:00 (lista marcada ou os 25 de maior nível online) para a story da instância.
