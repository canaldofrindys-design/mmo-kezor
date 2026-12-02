# Story 002: Ranking único no Realm

> **Epic**: Guildas, aliança, cofre e ranking compartilhados entre canais
> **Status**: Ready
> **Layer**: Feature
> **Type**: Integration
> **Estimate**: M (4–6 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/social-economy.md` §3.4 · **Requirement**: `TR-economy-004`
**ADR**: ADR-0016, Decisão 14 (Migration Plan passo 4)

## Acceptance Criteria

- [ ] O Realm tem o único `Ranking`; o canal manda `RankingSubmit(RankingRow)` ao entrar, subir de nível, renascer e salvar.
- [ ] `RANKING`, `RANKING <classe>` e `RANKING GUILDAS` respondem do Realm (top 10 e a posição do herói), somando heróis de todos os canais.
- [ ] Apagar personagem tira do ranking (e da guilda) pelo Realm.
- [ ] O Realm grava o ranking (`RankingItem`) quando muda, no máximo a cada 60 s, e no desligamento.

## Test Evidence

`Assets/Tests/EditMode/RankingRealmTests.cs` (dois canais).
