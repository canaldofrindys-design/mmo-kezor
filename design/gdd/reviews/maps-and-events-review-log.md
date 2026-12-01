# Design Review Log — maps-and-events.md

## Review — 2026-11-29 — Verdict: APPROVED
Review mode: lean · Workflow: full
Scope signal: M
Specialists: none (lean)
Blocking items: 0 (todos corrigidos nesta revisão) | Recommended: 2
Summary: Mapas, portais, /warp, área segura e eventos (Invasão, Fenda) coerentes com o código e com o cerco. Correções mecânicas aplicadas; sem pendência de design.
Prior verdict resolved: First review
Findings:
- [FIXED] Edge Cases: "6º não herda a vaga" contradizia o código (GameServer.Rift.cs conta só online, o 6º vira 5º premiado). Texto corrigido.
- [FIXED] Edge Cases: prazo do prêmio da Fenda no chão (120/300 s) explicado como exceção ao drop comum (30/90 s).
- [FIXED] Acceptance Criteria: 11 critérios testáveis com relógio falso, nível mínimo e prêmio.
- [RECOMMENDED] Definition of Done: confirmar horários, nível 20 e faixas da seção 3.9 (propostas do Claude).
- [RECOMMENDED] docs/DESIGN.md desatualizado (trabalho mecânico, fora do GDD).

Receipt:
Reviewed-Content-Hash: design/gdd/maps-and-events.md d61d1fe6f8e1b3dd79abfd98166e6d36c4a32acd
review-receipts: not stamped, no such file: design/registry/entities.yaml
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/monsters-and-drops.md fdfabe3962948fa8a6db586a063bdb4791e4629b
Reviewed-Content-Hash: design/gdd/classes-and-attributes.md aacdec30bd45b269b2d119ba2efa5c8ac219b886
Reviewed-Content-Hash: design/gdd/party-and-pk.md ab73d9ad22c58d2f26e8c2991bd242b032356ac9
Reviewed-Content-Hash: design/gdd/castle-siege.md 73f18757228ecf25cd713b6982a3ce1ebcf7df72
Reviewed-Content-Hash: design/gdd/inventory-and-vault.md 65de25707b54af5086a55d7bde9c4edb694ef86a
Reviewed-Content-Hash: design/gdd/game-concept.md 3105ea3a7573d751d3ac1ffcc25800ecf7b5ed2e
