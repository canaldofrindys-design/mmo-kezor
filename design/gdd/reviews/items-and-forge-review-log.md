# Design Review Log — items-and-forge.md

## Review — 2026-11-29 — Verdict: APPROVED
Review mode: lean · Workflow: full
Scope signal: L
Specialists: none (lean)
Blocking items: 2 (todos corrigidos nesta revisão) | Recommended: 5
Summary: Primeira revisão: a tabela de fórmulas não tinha o fator de custo decidido, as chances de drop seguiam repetidas nos Tuning Knobs e os critérios de aceite só citavam os testes. Corrigido na hora, com 12 critérios mensuráveis. Sobra a simulação de custo de refino.
Prior verdict resolved: First review
Findings:
- [BLOCKING→FIXED] Formulas: o custo de refino superior não tinha o fator decidido em §3.1; e não dizia de qual item vem o fator da Arma do Vórtice (agora: o de maior nível de drop).
- [BLOCKING→FIXED] Acceptance Criteria: sem critério mensurável; reescrito com 12 critérios.
- [RECOMMENDED→FIXED] Tuning Knobs: chances de drop sem o dono (monsters-and-drops.md).
- [RECOMMENDED→FIXED] Edge Cases: Eclipse falhando em +0 não estava escrito (o código mantém +0).
- [RECOMMENDED→FIXED] Version History citava §3.6 em vez de §3.4.
- [RECOMMENDED] Balance: /balance-check do custo esperado de +9 e +13 com o fator novo.
- [RECOMMENDED] Player Fantasy: ainda `[inferred — confirm]`.

Receipt:
Reviewed-Content-Hash: design/gdd/items-and-forge.md 81ccd89da421c5f744d6d09d1eef2547869fac9b
review-receipts: not stamped, no such file: design/registry/entities.yaml
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/monsters-and-drops.md fdfabe3962948fa8a6db586a063bdb4791e4629b
Reviewed-Content-Hash: design/gdd/inventory-and-vault.md 65de25707b54af5086a55d7bde9c4edb694ef86a
Reviewed-Content-Hash: design/gdd/classes-and-attributes.md aacdec30bd45b269b2d119ba2efa5c8ac219b886
Reviewed-Content-Hash: design/gdd/game-concept.md 3105ea3a7573d751d3ac1ffcc25800ecf7b5ed2e
