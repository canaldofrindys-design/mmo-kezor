# Story 002: Cena do Santuário, barra da Pira e monstros no cliente

> **Epic**: Vigília da Chama
> **Status**: Complete (código; captura no Unity pendente com Alex)
> **Layer**: Presentation
> **Type**: Visual/Feel
> **Estimate**: S (algumas horas)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/event-vigil.md` §3.6 · **Art bible**: paleta em `design/art/paleta.json` (`santuario_vigilia`, `portais.vigilia`, `ambiente_mapas.vigilia`)

## Acceptance Criteria

- [x] Cena (`WorldBuilder.Vigil`): pátio de pedra queimada com cinza em volta da Pira e trilhas dos portões, muralha baixa, Pira em
      degraus com chamas emissivas e luz, 4 braseiros, 3 arcos de portão com brasa.
- [x] Brasas no ar, luz e névoa próprias, cor do portal, minimapa com a Pira e os braseiros.
- [x] HUD: faixa "Pira 76/100 · Onda 3/5" no Santuário durante o evento; aviso de cada evento diz para onde ir.
- [x] Os 5 monstros com tinta própria sobre modelos existentes.
- [ ] Captura em `production/qa/evidence/` (precisa do editor Unity).

## Completion Notes

**Completed**: 2026-12-02 (código). `Build/ClientCheck` só com os erros conhecidos do pacote antigo (`painter2D`, `textEdition`).

- O aviso de evento no HUD dizia sempre "portão sul" (texto da Invasão), até para a Fenda. Agora cada evento tem a sua dica e o
  fim diz "O evento terminou.".
