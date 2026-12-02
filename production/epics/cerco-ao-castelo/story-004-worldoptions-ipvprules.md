# Story 004: `WorldOptions` e `IPvpRules` com o PvP de hoje

> **Epic**: Cerco ao castelo
> **Status**: Complete
> **Layer**: Core
> **Type**: Logic
> **Estimate**: M (4–6 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/party-and-pk.md` §3.4–3.5, `design/gdd/castle-siege.md` §3.4 · **Requirement**: `TR-siege-006`
**ADR**: ADR-0015 Decisões 1–2 (Migration Plan passos 1–2)

## Acceptance Criteria

- [x] `GameServer` recebe `WorldOptions` (mapas, eventos, ranking e guildas locais); o padrão monta o canal de hoje sem mudança.
- [x] O combate pergunta a um `IPvpRules` do `World`: pode atacar, multiplicador de área e se o abate dá PK; `DefaultPvpRules` reproduz as regras de hoje (vila, grupo, guilda, aliada, nível 6, guerra).
- [x] Todos os testes de PvP de hoje passam sem mudar; um teste troca as regras e confere que o combate obedece.

## Test Evidence

`Assets/Tests/EditMode/PvpRulesTests.cs` e a suíte de PvP existente.

## Completion Notes

**Completed**: 2026-12-02 · **Tests**: `PvpRulesTests` (4) e a suíte de PvP de hoje (`ServerTests.PvpBlockedInTownAndForParty`, `MuMechanicsTests.SelfDefenseAndKillingMurderersGiveNoPk`, guerra em `RankingWarTests`) sem mudança: 610 testes passando.
**Como ficou**:
- `ServerOptions.World` (`WorldOptions`): `MapIds` (null = todos; o Vale entra sempre), `Events` (agenda de Invasão, Fenda e anúncio local do cerco), `LocalRankingAndGuilds` e `Rules`. O padrão monta o canal de hoje. Foi para dentro de `ServerOptions` para não mudar o construtor do `GameServer`.
- `IPvpRules` com `CanAttack`, `AreaDamageScale`, `CountsAsPk` e `RespawnPoint`; o canal dá um `IPvpContext` (grupo, guilda, aliada, guerra, legítima defesa, vila). O ponto de guerra continua no canal; a regra só diz se o abate dá PK.
- A área agora pergunta às regras se atinge heróis (hoje: nunca). `OnPortal` e os alvos que não são herói (estruturas, Pedra da Vida) ficam para as stories da instância.
- **Correção junto**: o centro da área passou a ser onde o alvo estava no golpe. Antes, um herói derrubado já despertava em outro lugar e a área seguia para lá (só aparecia com área em herói, então não afetava o jogo de hoje).
