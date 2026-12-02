# Story 010: Cliente: Capitão, janela do cerco, cores dos lados e tela de trânsito

> **Epic**: Cerco ao castelo
> **Status**: Ready
> **Layer**: Presentation
> **Type**: UI
> **Estimate**: L (1–2 dias)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/castle-siege.md` §3.4, `docs/UI_GUIDE.md` · **Requirement**: `TR-siege-009`
**ADR**: ADR-0015 Decisão 13, ADR-0017

## Acceptance Criteria

- [ ] Modelo e diálogo do Capitão da Fortaleza; janela do cerco (fase, dona, inscrição, Insígnias, lista de 25, melhorias, imposto).
- [ ] Ícones de lado (escudo azul, espadas vermelha/âmbar/violeta, coroa do líder) sem usar as cores do refino.
- [ ] `@EV TRANSIT` mostra a tela de carregamento e o `@S !` reconstrói a cena.

## Test Evidence

Capturas em `production/qa/evidence/` de cada tela (regra de UI).
