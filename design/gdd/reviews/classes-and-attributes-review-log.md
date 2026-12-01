# Design Review Log — classes-and-attributes.md

## Review — 2026-11-29 — Verdict: APPROVED
Review mode: lean · Workflow: full
Scope signal: M
Specialists: none (lean)
Blocking items: 1 (todos corrigidos nesta revisão) | Recommended: 5
Summary: Primeira revisão: os critérios de aceite só citavam os testes existentes. Corrigido na hora com 10 critérios mensuráveis, a regra de arredondamento e a direção das dependências. Sem pendência que bloqueie.
Prior verdict resolved: First review
Findings:
- [BLOCKING→FIXED] Acceptance Criteria: só "Sete classes ... cobertas por testes", sem critério mensurável; reescrito com 10 critérios numéricos.
- [RECOMMENDED→FIXED] Formulas: arredondamento das vitais não estava escrito (o código trunca).
- [RECOMMENDED→FIXED] Dependencies: §6 listava dependentes como "Design"; separado em Design / Depended on by.
- [RECOMMENDED] Player Fantasy: ainda marcada `[inferred — confirm]`; o autor precisa confirmar.
- [RECOMMENDED] Formulas: intervalo de 3 s da recuperação de mana e AG ainda a conferir no OpenMU.
- [RECOMMENDED] 3.4 Comando: requisitos por skill e fórmula dos estandartes a conferir no OpenMU.

Receipt:
Reviewed-Content-Hash: design/gdd/classes-and-attributes.md aacdec30bd45b269b2d119ba2efa5c8ac219b886
review-receipts: not stamped, no such file: design/registry/entities.yaml
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/combat-and-skills.md 153914bbcaaf707b74e7bff4b0687be61c43a5f1
Reviewed-Content-Hash: design/gdd/progression.md 909f855170946ef541ff8e8ccc2d093aeee5f920
Reviewed-Content-Hash: design/gdd/items-and-forge.md 81ccd89da421c5f744d6d09d1eef2547869fac9b
Reviewed-Content-Hash: design/gdd/game-concept.md 3105ea3a7573d751d3ac1ffcc25800ecf7b5ed2e
