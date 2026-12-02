# Story 003: Entrada de cada membro, herdeiro e limite pelo nível do líder

> **Epic**: Guildas, aliança, cofre e ranking compartilhados entre canais
> **Status**: In Review
> **Layer**: Feature
> **Type**: Logic
> **Estimate**: M (3–5 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/guilds-and-war.md` §3.1, §3.5 · **Requirement**: `TR-guilds-001`, `TR-guilds-004`
**ADR**: ADR-0016, Decisões 9 e 10 (Migration Plan passo 2)

## Acceptance Criteria

- [x] `GuildSave` versão 2 guarda, por membro, cargo e `JoinedUtc`; arquivo da versão 1 carrega com `JoinedUtc = Created`, na ordem do arquivo.
- [x] Líder que sai: herdeiro é o oficial mais antigo; sem oficial, o membro mais antigo; empate pela ordem do arquivo.
- [x] Limite de membros = nível do líder ÷ 10 (+ Comando ÷ 10 no Comandante), até 80; conferido em `INVITE` e em `ACCEPT`; renascer não expulsa.

## Test Evidence

`Assets/Tests/EditMode/GuildMembershipTests.cs`.

## Dev Notes (2026-12-02)

- `Guild` (`Guilds.cs`): `Joined` e a ordem dos membros (`MemberOrder`), `AddMember`/`RemoveMember`, `Heir()` e
  `MemberLimit(nível, classe, Comando)` com teto `MemberCap = 80`. `GuildSave` grava a versão 2 (`joined` por membro, na ordem);
  a versão 1 carrega com a hora da fundação.
- `GuildService`: hora de entrada pelo `IClock` (ADR-0013); limite em `INVITE` e de novo em `ACCEPT`, pela linha de ranking do
  líder (`IGuildPresence.RankingOf`: no Realm, o ranking da story 002; sem Realm, o do canal, atualizado se o líder está online).
  Sem linha de ranking do líder, vale `Guild.MaxMembers` (30). Renascer baixa o limite e não expulsa ninguém.
- `RankingEntry`/`RankingRow` ganharam `Command` (o JSON do ranking grava `cmd`; arquivo antigo lê 0).
- O valor do MU (nível ÷ 10, Comando ÷ 10, até 80) é o decidido no GDD §3.5; a conferência no OpenMU (Verification Required do
  ADR-0016) continua aberta.
- Testes: `GuildMembershipTests` (14). Mutação: com o herdeiro antigo ("primeiro oficial do dicionário"), o teste do herdeiro falha.
