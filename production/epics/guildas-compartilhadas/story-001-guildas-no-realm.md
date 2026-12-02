# Story 001: Guildas, convites, chat e guerra no Realm

> **Epic**: Guildas, aliança, cofre e ranking compartilhados entre canais
> **Status**: In Review
> **Layer**: Feature
> **Type**: Integration
> **Estimate**: L (1–1,5 dia)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/guilds-and-war.md` §3.1–3.3
**Requirement**: `TR-guilds-001`, `TR-guilds-002`, `TR-guilds-005`, `TR-guilds-006`, `TR-guilds-008`
**ADR Governing Implementation**: ADR-0016 (Migration Plan passos 1, 3 e 5)
**ADR Decision Summary**: o Realm é o único dono das guildas; os World mandam pedidos tipados e recebem `GuildView` (cópia de leitura),
`WarUpdate`, `SessionLines` e a resposta, nessa ordem.

## Acceptance Criteria

- [x] Uma guilda só para todos os canais: convite de um canal chega ao herói no outro; `@GUILD` mostra o canal de cada membro.
- [x] Os dois canais recebem a mesma cópia (mesma versão) antes da resposta de quem pediu.
- [x] Convite some quando o convidado sai do jogo.
- [x] Fundar o mesmo nome em dois canais ao mesmo tempo cria uma guilda só; quem perdeu não paga.
- [x] `/g` chega aos membros em qualquer canal.
- [x] Guerra declarada num canal conta abate de outro canal; termina pelo tempo de jogo do Realm; o resultado chega aos dois canais.
- [x] Sem fogo amigo entre membros (pela cópia); membro apagado sai da guilda em todos os canais; o líder não é apagado.
- [x] Sem Realm (testes antigos, servidor sem Realm) o comportamento é o de antes: as regras são as mesmas (`GuildService`).

## Implementation Notes

- `Core/Server/GuildService.cs`: as regras de guilda e guerra saíram do `GameServer` para uma classe só, usada pelo Realm ou, sem
  Realm, pelo próprio canal. Heróis por nome; a presença (`IGuildPresence`) diz o canal de cada um.
- `Core/Server/Realm/Realm.Guilds.cs` + `GuildMessages.cs`: `PresenceUpdate`, `GuildCommandRequest`, `GuildCreateRequest/Commit/Cancel`,
  `GuildChatRequest`, `AddWarPointsRequest`, `GuildHeroDeleted`; respostas `GuildReply`, `SessionLines`, `GuildView`, `GuildRemoved`,
  `WarUpdate`. O Realm entrega primeiro as cópias, depois as linhas, depois os avisos gerais.
- `Core/Server/GuildDirectory.cs`: as cópias no canal (guilda por nome e índice herói → guilda; guerras ativas).
- **Fundar** usa reserva de nome em dois passos (como o `CREATE` de herói): o Realm reserva, o canal cobra o ouro e grava o herói, e só
  então confirma; recusa depois de cobrar devolve o ouro. Diferença do ADR (Decisão 6, `GoldPending` + `{guilda, herói}` num lote): a
  reserva dispensa o herói pendente, porque o ouro sai e é gravado antes de a guilda existir; se o processo cair entre a gravação do herói e
  a da guilda, perde-se a fundação (o ouro já foi cobrado). O cofre (story 004) segue a Decisão 6 inteira.
- O tempo das guerras é o do laço do Realm (`AdvanceGuildTime`, chamado pelo `RealmHost` a cada 0,1 s).
- Troca de canal hoje é sair e entrar: o convite some também na troca de canal (o ADR queria que continuasse). Fica para quando houver
  troca de canal sem desconectar.

## Test Evidence

**Story Type**: Integration
**Status**: [x] `Assets/Tests/EditMode/GuildRealmTests.cs` (9 testes, dois canais no mesmo Realm) + `GuildTests` e `RankingWarTests`
antigos sem mudança, passando no `dotnet test`. Vistos falhando: com o canal mantendo as guildas locais depois de ligar ao Realm, 7 dos 9
falham; sem a reserva de nome no Realm, o teste de fundar nos dois canais falha.
