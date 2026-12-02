# Story 005: Aliança de até 3 guildas e chat de aliança

> **Epic**: Guildas, aliança, cofre e ranking compartilhados entre canais
> **Status**: In Review
> **Layer**: Feature
> **Type**: Integration
> **Estimate**: M (4–6 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/guilds-and-war.md` §3.6 · **Requirement**: `TR-guilds-003`, `TR-guilds-005`
**ADR**: ADR-0016, Decisões 11 e 18 (Migration Plan passo 7)

## Acceptance Criteria

- [x] `GUILD ALLY INVITE|ACCEPT|DECLINE|LEAVE|KICK`; até 3 guildas com uma principal; sem guerra entre aliadas; `ALLY LEAVE` da principal desfaz.
- [x] Sem fogo amigo entre aliadas; `ASAY <texto>` entrega `@EV CHAT;alliance;<herói>;<texto>` a todos os membros das aliadas.
- [x] `@ALLY principal|g1,g2,g3` e `@ALLY NONE` junto com o `@GUILD`.

## Test Evidence

`Assets/Tests/EditMode/GuildAllianceTests.cs`.

## Dev Notes (2026-12-02)

- `Guild.Alliance` (nome da principal; a principal aponta para si) e `Guild.Allies` (só na principal, ela primeiro). `GuildSave`
  grava `alliance` e `allies`; ao carregar, aliança que aponta para principal sumida, ou principal que ficou sozinha, é desfeita.
- `GuildService`: `ALLYINVITE/ALLYACCEPT/ALLYDECLINE/ALLYLEAVE/ALLYKICK` (o canal traduz `GUILD ALLY <sub>`), `AllianceChat`,
  `AllianceOf`. `ALLY ACCEPT` confere de novo o tamanho, a aliança das duas e guerra ou declaração com qualquer aliada. `WAR` e
  `WARACCEPT` entre aliadas são recusados. Toda mudança grava e manda a cópia e o `@ALLY` de todas as guildas da aliança.
- Decisão do Claude (o ADR não diz): quando a última aliada sai ou é expulsa, a principal sozinha não forma aliança e ela acaba.
- O convite de aliança exige o líder convidado no jogo e some quando ele sai do jogo (Decisão 8); recusar não avisa a principal.
- Canal: `GuildView.Alliance` (cópia), `GuildDirectory.SameAlliance` para o fogo amigo; `ASAY` passa pelo mute e pelo Realm
  (`AllianceChatRequest`). `@ALLY NONE` sai com o `@GUILD NONE` ao entrar sem guilda.
- Cliente: `ClientState.AllyPrincipal/AllyGuilds/AllyInviteFrom`, `/a texto` no chat, cor própria (`alliance`, aparece na aba
  Guilda), e na janela da guilda: cofre (depositar, sacar, saldo) e aliança (convidar, aceitar, recusar, sair). **Falta a captura de
  tela** da janela (regra de UI): precisa do Unity, fica para o Alex.
- Travas da semana do cerco (Decisão 12) ficam na story 006 (bloqueada pelo calendário do cerco).
- Testes: `GuildAllianceTests` (8, dois canais). Mutações conferidas: sem a checagem de aliada no ataque (1 falha) e na declaração
  de guerra (1 falha).
