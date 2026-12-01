# Design Review Log — monsters-and-drops.md

## Review — 2026-11-29 — Verdict: APPROVED
Review mode: lean · Workflow: full
Scope signal: M
Specialists: none (lean)
Blocking items: 1 (todos corrigidos nesta revisão) | Recommended: 6
Summary: Primeira revisão: os critérios de aceite não eram mensuráveis e faltavam testes de drop e de reserva no chão. Corrigido na hora com 9 critérios. As chances do MU ainda precisam ser extraídas do OpenMU, o que já está decidido.
Prior verdict resolved: First review
Findings:
- [BLOCKING→FIXED] Acceptance Criteria: sem critério mensurável; reescrito com 9 critérios.
- [RECOMMENDED→FIXED] Formulas: ouro "✅ MU" aqui e "⚠️ a confirmar" em items; alinhado como a confirmar.
- [RECOMMENDED→FIXED] Dependencies: faltava mapas no Design e a lista de dependentes.
- [RECOMMENDED→FIXED] castle-siege Tuning repetia o drop da Insígnia sem apontar o dono.
- [RECOMMENDED] Edge Cases: confirmar com o autor que a morte vai para quem causou mais dano.
- [RECOMMENDED] Formulas: refino do item que cai marcado `[inferred]`.
- [RECOMMENDED] Player Fantasy: ainda `[inferred — confirm]`.

Receipt:
Reviewed-Content-Hash: design/gdd/monsters-and-drops.md fdfabe3962948fa8a6db586a063bdb4791e4629b
review-receipts: not stamped, no such file: design/registry/entities.yaml
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/items-and-forge.md 81ccd89da421c5f744d6d09d1eef2547869fac9b
Reviewed-Content-Hash: design/gdd/combat-and-skills.md 153914bbcaaf707b74e7bff4b0687be61c43a5f1
Reviewed-Content-Hash: design/gdd/maps-and-events.md d61d1fe6f8e1b3dd79abfd98166e6d36c4a32acd
Reviewed-Content-Hash: design/gdd/inventory-and-vault.md 65de25707b54af5086a55d7bde9c4edb694ef86a
Reviewed-Content-Hash: design/gdd/castle-siege.md 73f18757228ecf25cd713b6982a3ce1ebcf7df72
Reviewed-Content-Hash: design/gdd/game-concept.md 3105ea3a7573d751d3ac1ffcc25800ecf7b5ed2e
