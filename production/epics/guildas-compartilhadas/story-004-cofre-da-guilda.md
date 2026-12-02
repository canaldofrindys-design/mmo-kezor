# Story 004: Cofre da guilda: depositar e sacar sem perder ouro

> **Epic**: Guildas, aliança, cofre e ranking compartilhados entre canais
> **Status**: Ready
> **Layer**: Feature
> **Type**: Integration
> **Estimate**: L (1 dia)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/guilds-and-war.md` §3.7 · **Requirement**: `TR-guilds-003`
**ADR**: ADR-0016, Decisões 6 e 7 (Migration Plan passo 6)

## Acceptance Criteria

- [ ] `GUILD DEPOSIT <n>` (qualquer membro) e `GUILD WITHDRAW <n>` (só o líder, até 50 000 000 por saque e até o saldo), perto do Hadrik.
- [ ] Cada operação tem `OpId`; o herói fica pendente (sem save periódico) até o Realm responder; recusa devolve o ouro.
- [ ] Guilda e herói gravados no mesmo lote (`SaveBatch` com `GuildItem` + `CharacterItem`).
- [ ] Canal que cai com operação aberta: o Realm decide qual versão do herói grava (`GoldRescue`).
- [ ] Dissolver com saldo > 0 é recusado: "Saque o cofre antes de dissolver a guilda."
- [ ] Conservação: depósitos, saques e quedas aleatórios mantêm Σ heróis + Σ cofres igual.

## Test Evidence

`Assets/Tests/EditMode/GuildVaultTests.cs`.
