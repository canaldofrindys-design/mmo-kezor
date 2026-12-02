# Story 002: Aba Maestria na janela da Ascensão

> **Epic**: Maestria de skills
> **Status**: Complete (código; captura no Unity pendente com Alex)
> **Layer**: Presentation
> **Type**: UI
> **Estimate**: S (algumas horas)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/master-skills.md` §3.5 · **UI**: `docs/UI_GUIDE.md` (janela da Ascensão, tecla A)

## Acceptance Criteria

- [x] Botão "Maestria" / "Árvore" no cabeçalho troca a vista; o cabeçalho mostra os pontos de Maestria.
- [x] Lista das skills da classe em duas/três colunas: ícone, nome, rank n/20, efeito atual (ou do rank 1) e custo do próximo rank.
- [x] Skill que o herói não tem fica apagada; com pontos para o próximo rank, borda em brasa; aprendida, borda dourada.
- [x] Clique manda `MST LEARN <skill>`; "Redistribuir" manda `MST RESET` na vista da Maestria.
- [ ] Captura em `production/qa/evidence/` (precisa do editor Unity).

## Completion Notes

**Completed**: 2026-12-02 (código). `Build/ClientCheck` só com os erros conhecidos do pacote antigo (`painter2D`, `textEdition`).
Estilos novos `.mst-*` em `Assets/Resources/UI/Kezor.uss`.
