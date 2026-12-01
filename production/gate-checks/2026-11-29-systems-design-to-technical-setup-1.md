## Gate Check: Systems Design → Technical Setup

**Date**: 2026-11-29
**Checked by**: gate-check skill (seguido à mão)
**Config**: workflow full, review_mode full, qa.level full (rigor: full); system_overrides: nenhum

### Required Artifacts: 2/3
- [x] `design/gdd/systems-index.md` — existe, 30 sistemas, prioridade MVP definida
- [ ] Todos os GDDs MVP existem e passam no `/design-review` — **NÃO**
  - Sistemas MVP sem GDD: 10 (Inventário em grade e baú da conta), 20 (Contas, servidores e canais),
    21 (Persistência de personagens), 22 (Protocolo e snapshot), 23 (HUD, janelas e login).
    Os 20, 22 e 23 só têm documentos técnicos em `docs/` (SERVIDOR-*, ARQUITETURA, UI_GUIDE), sem as 8 seções.
  - Sistema 3 (Vitais) está coberto por `combat-and-skills.md` (aceito).
  - Nenhum GDD passou por `/design-review`: os 10 estão como "Reverse-Documented" ou "Designed", nenhum "Approved"
    (`workflow-catalog`: "each MVP system needs Status: Approved").
- [x] Relatório de revisão cruzada — `design/gdd/gdd-cross-review-2026-11-29e.md`, veredito CONCERNS
  (5ª rodada, escopo desde a última revisão; a 4ª rodada, completa, não tinha bloqueio de consistência nem de design)

### Quality Checks: 3/6
- [x] 8 seções presentes nos 10 GDDs (`gdd-structure-check.sh`: todos PRESENT, nenhum PLACEHOLDER)
- [ ] GDDs MVP aprovados no `/design-review` — não executado (ver acima)
- [x] Veredito do `/review-all-gdds` não é FAIL (CONCERNS)
- [ ] Achados de consistência resolvidos ou aceitos — avisos abertos (dependências, chances de drop repetidas,
      vitais com dois donos, cores dos lados), ainda não aceitos pelo autor
- [ ] Dependências mapeadas e bidirecionais — as tabelas dos GDDs e o índice ainda divergem (C-W12, C4-W6:
      o cerco depende do sistema 20, que não tem GDD)
- [x] Prioridade MVP definida no índice
- [~] Referências velhas — os bloqueios foram resolvidos; sobram avisos menores (ver relatório 2026-11-29e)

### Director Panel
Não executado. O veredito já é FAIL por artefatos obrigatórios ausentes, e o painel (4 diretores em `workflow: full`)
não pode subir um FAIL. Rodar o painel completo na próxima tentativa do gate.

### Blockers
1. **GDDs MVP ausentes (10, 20, 21, 22, 23)** — rodar `/design-system` para cada um, ou o autor decide rebaixar a
   prioridade dos sistemas puramente técnicos (20–23) e cobri-los com ADRs na Technical Setup.
2. **Nenhum GDD aprovado** — rodar `/design-review` em cada GDD MVP (classes, combate, progressão, itens e forja,
   monstros e drops, mapas e eventos) e marcar Approved no índice.
3. **Dependências não bidirecionais** — corrigir as tabelas Dependencies contra o `systems-index.md` (lista em C-W12)
   e incluir o sistema 20 no cerco e nos mapas.

### Recommendations
- Aceitar explicitamente (ou corrigir) os avisos de consistência restantes do relatório 2026-11-29e.
- Rodar `/consistency-check` para criar o registro de entidades.
- Os GDDs fora do MVP (grupo e PK, guildas, economia social, cerco) não bloqueiam este gate.

### Verdict: FAIL

Chain-of-Verification: 5 perguntas checadas — veredito inalterado.
- [TOOL ACTION] Relido o índice: os MVP 10, 20, 21, 22 e 23 têm "—" na coluna Design Doc.
- [TOOL ACTION] Grep do Status nos GDDs: nenhum "Approved".
- O caminho mínimo para PASS são os 3 bloqueios acima; nenhum indica problema profundo de design.
