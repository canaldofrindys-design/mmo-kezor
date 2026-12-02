# Story 004: `WorldOptions` e `IPvpRules` com o PvP de hoje

> **Epic**: Cerco ao castelo
> **Status**: Ready
> **Layer**: Core
> **Type**: Logic
> **Estimate**: M (4–6 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/party-and-pk.md` §3.4–3.5, `design/gdd/castle-siege.md` §3.4 · **Requirement**: `TR-siege-006`
**ADR**: ADR-0015 Decisões 1–2 (Migration Plan passos 1–2)

## Acceptance Criteria

- [ ] `GameServer` recebe `WorldOptions` (mapas, eventos, ranking e guildas locais); o padrão monta o canal de hoje sem mudança.
- [ ] O combate pergunta a um `IPvpRules` do `World`: pode atacar, multiplicador de área e se o abate dá PK; `DefaultPvpRules` reproduz as regras de hoje (vila, grupo, guilda, aliada, nível 6, guerra).
- [ ] Todos os testes de PvP de hoje passam sem mudar; um teste troca as regras e confere que o combate obedece.

## Test Evidence

`Assets/Tests/EditMode/PvpRulesTests.cs` e a suíte de PvP existente.
