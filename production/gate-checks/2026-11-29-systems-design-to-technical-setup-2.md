## Gate Check: Systems Design → Technical Setup (2ª tentativa)

**Date**: 2026-11-29
**Checked by**: gate-check skill (seguido à mão)
**Config**: workflow full, review_mode full, qa.level full (rigor: full); system_overrides: nenhum
**Anterior**: `2026-11-29-systems-design-to-technical-setup-1.md` (FAIL, 3 bloqueios)

### Required Artifacts: 3/3
- [x] `design/gdd/systems-index.md`: 30 sistemas, prioridade MVP definida, MVP marcados "Implemented · Approved"
- [x] Todos os GDDs MVP existem e passam no `/design-review`
  - 7 GDDs, todos APPROVED em 2026-11-29 (lean, registros em `design/gdd/reviews/`, recibos de hash iguais aos arquivos atuais):
    classes-and-attributes, combat-and-skills, progression, items-and-forge, monsters-and-drops, maps-and-events, inventory-and-vault.
  - Sistema 3 (Vitais) coberto por combat/classes. Sistemas 20–23 (técnicos) sem GDD por decisão de Alex Lima em 2026-11-29:
    serão cobertos por ADRs na Technical Setup.
- [x] Relatório de revisão cruzada: `design/gdd/gdd-cross-review-2026-11-29e.md`, veredito CONCERNS, 0 bloqueios

### Quality Checks: 5/7
- [x] 8 seções em todos os GDDs (`gdd-structure-check.sh`: 11 PRESENT, nenhum PLACEHOLDER); nenhum veredito MAJOR REVISION
- [x] Veredito do `/review-all-gdds` não é FAIL (CONCERNS)
- [ ] Achados da revisão cruzada resolvidos ou aceitos: avisos abertos ainda não aceitos pelo autor (S5-W5, S5-I1–I4, D4-W1–W4,
      C4-W4–W6, inflação de ouro, carga de atenção, Ascensão quase inalcançável)
- [~] Dependências bidirecionais: as tabelas dos GDDs batem com o índice (corrigido nesta rodada), mas o Combate (MVP) depende
      de PK (16) e Guildas (18), que são Alpha, e o Inventário depende de 20/21, que não têm GDD; o Dependency Map em camadas
      está resumido demais
- [x] Prioridade MVP definida
- [~] Referências velhas: `docs/UI_GUIDE.md` e `docs/DESIGN.md` citados pela art bible e pelo ADR-0007 não estão em `docs/`;
      `game-concept.md` não cita o cerco (D4-W4); cabeçalho do índice ainda "Draft"
- [x] Testes: não exigidos neste gate

### Director Panel Assessment (4 de 4, workflow full)

Creative Director: CONCERNS
  - O MVP não tem sistema social (grupo é Vertical Slice; troca, guildas, ranking são Alpha): no MVP o pilar 3 é só o servidor autoritativo.
  - HUD (23) vai para ADR, mas é experiência do jogador e precisa de spec de UX.
  - Ascensão no R = 50 e inflação de ouro abertos, pesando nos pilares 1 e 2.
  - Fantasia da Forja ainda `[inferred — confirm]` em items-and-forge.md; game-concept sem o cerco.

Technical Director: CONCERNS
  - Os GDDs dão base para arquitetar. Risco de engine (URP, UI Toolkit 6.6, Input Manager) coberto nos ADR-0007/0008/0009.
  - Dependências do índice: Combate → 16/18 (Alpha), Inventário → 20/21; Dependency Map não bate com a tabela.
  - Orçamentos só como meta: tick < 33 ms sem soak test, `Sleep(33)` não desconta o tick, `MaxPlayers` 500 contra meta 100;
    banda por cliente sem número (ADR-0004); TLS do AUTH em aberto.
  - A instância do cerco entre canais não cabe no ADR-0003 (uma thread por canal): ADR obrigatório na Technical Setup.
  - (Apontou contradição de versão no VERSION.md; conferido: o arquivo fixa 6.6 e cita 6.3 LTS só como linha do template. Sem achado.)

Producer: CONCERNS
  - Avisos da revisão cruzada sem aceite explícito.
  - Revisões em modo lean, sem especialistas, num projeto full.
  - Correções S5-W1–W4 feitas depois da 5ª rodada, sem rodada cruzada que as confirme.
  - Technical Setup sem ordem: ADRs 0001–0009 todos "Reverse-Documented", nenhum Accepted; ordem sugerida 20 → 21/22 → 23.
  - Migração para SQL Server (ADR-0005, Partial, INTENT UNKNOWN) pode dominar a fase de um dev solo.
  - Escopo Large para um dev; as 5 rodadas gastaram mais no cerco (Full Vision) que no MVP. Registro de entidades ausente.

Art Director: READY
  - Âncora visual aprovada e igual à art bible §1; seções 1–4 da art bible revisadas; ADR-0007 coerente com a arte.
  - A decidir antes da arte do cerco: cores dos lados (violeta colide com +13, vermelho com PK). Caminho `docs/UI_GUIDE.md` quebrado.

### Blockers
Nenhum.

### Concerns (para aceitar ou corrigir)
1. Avisos abertos da revisão cruzada 2026-11-29e sem aceite explícito.
2. Dependências do MVP em sistemas Alpha (Combate → PK, Guildas) e Dependency Map resumido.
3. Pilar 3 sem sistema social no MVP.
4. HUD só como ADR, sem spec de UX.
5. Orçamentos de servidor e de banda sem número medido; instância do cerco entre canais sem ADR.
6. ADRs existentes só "Reverse-Documented"; sem ordem de trabalho para a Technical Setup; risco da migração SQL Server.
7. Revisões de design em modo lean; correções S5 sem nova rodada cruzada; registro de entidades ausente.
8. Índice "Draft", Dependency Map resumido, game-concept sem o cerco. (Os caminhos `docs/UI_GUIDE.md` e `docs/DESIGN.md`
   existem no projeto; o painel leu uma cópia parcial de `docs/`. Achado descartado.)

### Recommendations
- Na Technical Setup, começar pelos ADRs 20 (contas e canais) → 21 (persistência, decidir o escopo do SQL Server) → 22 (protocolo,
  com orçamento de banda) → 23 (HUD), mais um ADR da instância do cerco; aceitar ou revisar os ADR-0001–0009.
- Rodar `/consistency-check` para criar `design/registry/entities.yaml`.
- Correções mecânicas: cabeçalho do índice, Dependency Map, caminhos quebrados, cerco no game-concept.

### Verdict: CONCERNS

Chain-of-Verification: 5 perguntas checadas — veredito inalterado.
- [TOOL ACTION] Grep no índice: 10 linhas MVP com "Implemented · Approved"; cabeçalho "Draft" (concern 8 confirmado).
- [TOOL ACTION] Lido `VERSION.md` l. 5–9 e 31–33: o pin é 6.6; a "contradição" do TD não se confirma.
- Algum concern vira bloqueio? Não: o gate pede "resolvidos ou explicitamente aceitos", e o aceite resolve o item 1; os demais são trabalho da Technical Setup.
- FAIL suavizado? Não: os 3 bloqueios da 1ª tentativa estão fechados (GDDs MVP, revisões, dependências das tabelas).
- Juntos bloqueiam? Não: nenhum muda a estrutura de estado nem impede escrever os ADRs.

Estágio avançado para "Technical Setup" depois do aceite abaixo.

### Correções antes do aceite (2026-11-29, escolha de Alex Lima: "Corrigir os pequenos e avançar")
- `systems-index.md`: cabeçalho passa a "Approved para o MVP"; Dependency Map refeito com os números da tabela, incluindo
  20–23 e a nota de que Combate → PK/Guildas vale só no PvP.
- `game-concept.md`: o cerco ao castelo entra em Fellowship, Core Mechanics e Retention Hooks.

### Accepted Risks
- 1. Avisos abertos da revisão cruzada 2026-11-29e — aceitos por Alex Lima, 2026-11-29
- 2. Combate (MVP) dependendo de PK e Guildas (Alpha) — aceito por Alex Lima, 2026-11-29
- 3. Pilar 3 sem sistema social no MVP — aceito por Alex Lima, 2026-11-29
- 4. HUD só como ADR, sem spec de UX — aceito por Alex Lima, 2026-11-29
- 5. Orçamentos de servidor e banda sem medida; instância do cerco sem ADR — aceito por Alex Lima, 2026-11-29
- 6. ADRs só "Reverse-Documented", sem ordem de trabalho; risco da migração SQL Server — aceito por Alex Lima, 2026-11-29
- 7. Revisões em modo lean; correções S5 sem nova rodada; registro de entidades ausente — aceito por Alex Lima, 2026-11-29
