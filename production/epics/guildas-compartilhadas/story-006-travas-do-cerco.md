# Story 006: Travas da semana do cerco

> **Epic**: Guildas, aliança, cofre e ranking compartilhados entre canais
> **Status**: Blocked (depende do cerco, ADR-0015)
> **Layer**: Feature
> **Type**: Logic
> **Estimate**: M (3–4 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/castle-siege.md` §3.1–3.2 · **Requirement**: `TR-guilds-004`
**ADR**: ADR-0016, Decisão 12; ADR-0013 (`SiegeCalendar.LocksActive`)

## Acceptance Criteria

- [ ] No anúncio do cerco o Realm grava o conjunto travado (dona, aliadas e alianças atacantes) em `realm:siege:<semana>`.
- [ ] De quinta 12:00 a sábado 21:10 (Brasília), `LEAVE`, `KICK`, `DISBAND`, aliança e `DELCHAR` de membro travado: `ERR bloqueado na semana do cerco`.

## Dependencies

Depende das inscrições do cerco (sistema 29, ADR-0015).
