# Story 002: Ranking único no Realm

> **Epic**: Guildas, aliança, cofre e ranking compartilhados entre canais
> **Status**: In Review
> **Layer**: Feature
> **Type**: Integration
> **Estimate**: M (4–6 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/social-economy.md` §3.4 · **Requirement**: `TR-economy-004`
**ADR**: ADR-0016, Decisão 14 (Migration Plan passo 4)

## Acceptance Criteria

- [x] O Realm tem o único `Ranking`; o canal manda `RankingSubmit(RankingRow)` ao entrar, subir de nível, renascer e salvar.
- [x] `RANKING`, `RANKING <classe>` e `RANKING GUILDAS` respondem do Realm (top 10 e a posição do herói), somando heróis de todos os canais.
- [x] Apagar personagem tira do ranking (e da guilda) pelo Realm.
- [x] O Realm grava o ranking (`RankingItem`) quando muda, no máximo a cada 60 s, e no desligamento.

## Test Evidence

`Assets/Tests/EditMode/RankingRealmTests.cs` (dois canais).

## Dev Notes (2026-12-02)

- Realm: `Realm.Ranking.cs` (um `Ranking` só, carregado do repositório do primeiro canal que liga em `AttachGuilds`). Mensagens em
  `GuildMessages.cs`: `RankingRow`, `RankingSubmit`, `RankingRemove`, `RankingQuery`.
- Canal: `GameServer.Ranking.cs`. `RankUpdate` manda a linha quando muda (e sempre ao entrar); chamado ao gravar, ao entrar, ao
  subir de nível (abate e `GM LEVEL`) e ao renascer. `RANKING` com Realm manda primeiro as linhas de quem está online no canal e
  depois a pergunta, na mesma fila: o Realm responde com a linha atualizada.
- A montagem da linha `@RANK` saiu do canal para `Ranking.Answer`, usada nos dois modos: o formato é o mesmo de antes.
- Gravação: o Realm grava quando o ranking mudou, no máximo a cada 60 s (`AdvanceGuildTime`) e no desligamento (`RealmHost`, depois
  da última passada da caixa, que já traz as linhas do `SaveAll` dos canais). Canal ligado ao Realm não grava o ranking.
- Desvio: o `RankingItem` vai pelo `IRankingRepository` do primeiro canal (o `WriterRepository` no servidor dedicado), não por uma
  mensagem própria do Realm ao gravador; o efeito é o mesmo (uma fila, um gravador).
- Testes: `RankingRealmTests` (5). Mutação: com o canal respondendo sozinho, 2 testes falham.
