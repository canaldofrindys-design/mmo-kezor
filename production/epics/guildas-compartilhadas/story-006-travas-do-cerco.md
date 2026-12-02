# Story 006: Travas da semana do cerco

> **Epic**: Guildas, aliança, cofre e ranking compartilhados entre canais
> **Status**: Complete
> **Layer**: Feature
> **Type**: Logic
> **Estimate**: M (3–4 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/castle-siege.md` §3.1–3.2 · **Requirement**: `TR-guilds-004`
**ADR**: ADR-0016, Decisão 12; ADR-0013 (`SiegeCalendar.LocksActive`)

## Acceptance Criteria

- [x] No anúncio do cerco o Realm grava o conjunto travado (dona, aliadas e alianças atacantes) em `realm:siege:<semana>`.
- [x] De quinta 12:00 a sábado 21:10 (Brasília), `LEAVE`, `KICK`, `DISBAND`, aliança e `DELCHAR` de membro travado: `ERR bloqueado na semana do cerco`.

## Dependencies

Depende das inscrições do cerco (sistema 29, ADR-0015).

## Completion Notes

**Completed**: 2026-12-02 · **Tests**: `GuildSiegeLockTests` (4). Mutações: sem a trava no DELCHAR e sem a aliança da dona no conjunto travado quebram um teste cada.
**Como ficou**: o conjunto travado é calculado no anúncio de quinta 12:00 (cerco story 002) e gravado em `realm:siege:<semana>` (`locked`). O `GuildService` recebe a pergunta `SiegeLocked` do dono das guildas; os canais recebem o conjunto na cópia `SiegeAttackersUpdate` e travam o `DELCHAR`. Travados: `LEAVE`, `KICK`, `DISBAND`, `ALLYLEAVE`, `ALLYKICK`, `ALLYINVITE` (as duas guildas) e `ALLYACCEPT` (as duas). `INVITE` e `ACCEPT` de membro ficam livres.
