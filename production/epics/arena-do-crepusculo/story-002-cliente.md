# Story 002: Fosso, anel do crepúsculo e placar no cliente

> **Epic**: Arena do Crepúsculo
> **Status**: Complete (código; captura no Unity pendente com Alex)
> **Layer**: Presentation
> **Type**: Visual/Feel
> **Estimate**: S (algumas horas)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/event-arena.md` §3.6 · **Art bible**: paleta em `design/art/paleta.json` (`arena_crepusculo`, `portais.arena`, `ambiente_mapas.arena`)

## Acceptance Criteria

- [x] Cena (`WorldBuilder.Arena`): fosso de areia afundado, mureta com tochas e passagem a oeste, colunas em tambores,
      arquibancada em três degraus com estandartes, aro da área segura.
- [x] `ArenaTwilight`: aro do crepúsculo no chão que segue o raio do `@EV ARENA` (suave entre as atualizações) e só aparece no evento.
- [x] HUD: "Rodada n/3 · de pé x/y · seus pontos p · s"; aviso do evento com a dica da Arena.
- [x] Sol baixo, poeira de areia, luz e névoa próprias, cor do portal, minimapa com fosso, mureta e arquibancada.
- [ ] Captura em `production/qa/evidence/` (precisa do editor Unity).

## Completion Notes

**Completed**: 2026-12-02 (código). `Build/ClientCheck` só com os erros conhecidos do pacote antigo (`painter2D`, `textEdition`).
