# Story 003: Entrada de cada membro, herdeiro e limite pelo nível do líder

> **Epic**: Guildas, aliança, cofre e ranking compartilhados entre canais
> **Status**: Ready
> **Layer**: Feature
> **Type**: Logic
> **Estimate**: M (3–5 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/guilds-and-war.md` §3.1, §3.5 · **Requirement**: `TR-guilds-001`, `TR-guilds-004`
**ADR**: ADR-0016, Decisões 9 e 10 (Migration Plan passo 2)

## Acceptance Criteria

- [ ] `GuildSave` versão 2 guarda, por membro, cargo e `JoinedUtc`; arquivo da versão 1 carrega com `JoinedUtc = Created`, na ordem do arquivo.
- [ ] Líder que sai: herdeiro é o oficial mais antigo; sem oficial, o membro mais antigo; empate pela ordem do arquivo.
- [ ] Limite de membros = nível do líder ÷ 10 (+ Comando ÷ 10 no Comandante), até 80; conferido em `INVITE` e em `ACCEPT`; renascer não expulsa.

## Test Evidence

`Assets/Tests/EditMode/GuildMembershipTests.cs`.
