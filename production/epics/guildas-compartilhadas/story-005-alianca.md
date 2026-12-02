# Story 005: Aliança de até 3 guildas e chat de aliança

> **Epic**: Guildas, aliança, cofre e ranking compartilhados entre canais
> **Status**: Ready
> **Layer**: Feature
> **Type**: Integration
> **Estimate**: M (4–6 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/guilds-and-war.md` §3.6 · **Requirement**: `TR-guilds-003`, `TR-guilds-005`
**ADR**: ADR-0016, Decisões 11 e 18 (Migration Plan passo 7)

## Acceptance Criteria

- [ ] `GUILD ALLY INVITE|ACCEPT|DECLINE|LEAVE|KICK`; até 3 guildas com uma principal; sem guerra entre aliadas; `ALLY LEAVE` da principal desfaz.
- [ ] Sem fogo amigo entre aliadas; `ASAY <texto>` entrega `@EV CHAT;alliance;<herói>;<texto>` a todos os membros das aliadas.
- [ ] `@ALLY principal|g1,g2,g3` e `@ALLY NONE` junto com o `@GUILD`.

## Test Evidence

`Assets/Tests/EditMode/GuildAllianceTests.cs`.
