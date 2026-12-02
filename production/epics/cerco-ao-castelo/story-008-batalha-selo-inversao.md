# Story 008: Batalha: lados, selo, inversão, renascer e Pedra da Vida

> **Epic**: Cerco ao castelo
> **Status**: Ready
> **Layer**: Feature
> **Type**: Logic
> **Estimate**: XL (2 dias)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/castle-siege.md` §3.4–3.6 · **Requirement**: `TR-siege-004`, `TR-siege-006`, `TR-siege-009`
**ADR**: ADR-0015 (`SiegeBattle : IPvpRules`)

## Acceptance Criteria

- [ ] Lado = aliança (até 4); ninguém atinge o próprio lado; área contra outro lado × 0,4; sem PK nem perda de item; abates não contam na guerra por abates.
- [ ] Selo: só com o escudo desligado, um por vez, 30 s com os dois pedestais do mesmo lado; falha se o selador morre, sai, se mexe ou um pedestal esvazia; o pedido que o servidor processa primeiro vale.
- [ ] Selo concluído inverte os lados, restaura as estátuas, religa o escudo e manda quem está no escudo ao próprio ponto; anúncio a cada selo e no fim; às 21:10 a guilda do selo vira dona (o selo do tick das 21:10:00 vale).
- [ ] Renascer no ponto do lado; Pedra da Vida (forja, 60 s para firmar, destrutível, cura a 3 m).
- [ ] Snapshot com lado e cor de cada herói, estruturas, selo, placar e tempo (`@SIEGE`).

## Test Evidence

`Assets/Tests/EditMode/SiegeBattleTests.cs`.
