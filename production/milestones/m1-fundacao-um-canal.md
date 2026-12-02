# Milestone: M1 — Fundação de um canal

## Overview

- **Target Date**: 2027-02-22 (estimativa; revisar no fim do Sprint 2)
- **Type**: Alpha (fundação técnica + loop da Vertical Slice fechado)
- **Duration**: 12 semanas
- **Number of Sprints**: 6 sprints de 2 semanas

> Criado em 2026-11-30 por Claude, aplicando a recomendação do PR-EPIC ("registrar um marco; não estimar a Foundation com a velocidade da fatia; orçar 1–2 semanas por épico Foundation") com a autorização de Alex Lima para aplicar as recomendações. **Alex: revise a data e o escopo quando voltar.**

## Milestone Goal

O jogo roda num servidor com `Realm` e um ou dois canais no mesmo processo, gravando em SQLite com transação, com login seguro, e aguenta 100 bots por canal dentro do orçamento de tick. O loop da Vertical Slice ("Primeiro brilho": vila → caça → runa → brilho) está fechado com veredito e os sistemas Core têm testes que travam as regras do GDD. No fim dá para abrir um teste fechado com amigos sem medo de duplicar item.

## Success Criteria

- [ ] Vertical Slice com veredito no `prototypes/kezor-vertical-slice/REPORT.md` (brilho visto, 2º cliente vê, 1 playtest com jogador novo)
- [x] Mesma conta recusada em dois canais (teste EditMode e teste com dois clientes). Evidência: `production/qa/evidence/mesma-conta-dois-canais-2026-12-02.md`.
- [ ] Personagem, mochila, baú e ouro gravados em SQLite numa transação; derrubar o processo no meio de uma Forja não deixa estado parcial
  *(2026-12-02, Claude: a Forja muda só o herói, na thread do jogo, e o herói vai inteiro num lote; o imposto, que vai a outro registro, agora grava o herói antes do cofre (`SiegeTaxTests.TaxedPurchase_SavesTheBuyerBeforeTheOwnerVault_SoACrashNeverDuplicatesTheTax`). Já medidos: 400 mortes no meio do `Save` sem JSON cortado (`matar-no-meio-da-gravacao-2026-12-02.md`) e dezenas de quedas `kill -9` com baú, troca e loja de jogador no SQLite (42 num só dia, mais 10 com o gravador) sem ouro nem item a mais ou a menos (`conservacao-kill9-baseline.md`). Falta a rodada com um bot que use a Forja, para fechar o texto do critério.)*
- [ ] Login com senha em hash e TLS no servidor dedicado (ADR-0012)
- [x] Soak 1 canal × 100 bots por 30 min com tick médio dentro do orçamento do ADR-0014 (container, 2026-12-02: p99 pior 5,4 ms, 0 quedas; `production/qa/evidence/soak-1x100-30min-2026-12-02.md`. A medida no VPS segue na story `soak-100-bots/story-003`)
- [x] Todos os critérios testáveis dos GDDs Core (classes, combate, itens, inventário, mapas) com teste EditMode (2026-12-02: os cinco GDDs com todos os critérios ticados e o nome do teste; o único aberto é a confirmação de Alex na §3.9 de `maps-and-events.md`)
- [ ] All S1 and S2 bugs resolved
- [ ] Build de desenvolvimento estável por 3 dias seguidos (entrada de UI conferida no build, pendência do gate)

## Feature List

### Must Ship (Milestone Fails Without These)

| Feature | Design Doc | Owner | Sprint Target | Status |
|---------|-----------|-------|--------------|--------|
| Fechar a Vertical Slice | prototypes/kezor-vertical-slice/PLAN.md | Alex Lima | Sprint 1 | Em andamento |
| Realm e canais | ADR-0010 · production/epics/realm-e-canais | Alex Lima + Claude | Sprint 1–2 | 6 stories Ready |
| Persistência SQLite/MySQL | ADR-0011 · production/epics/persistencia | Alex Lima + Claude | Sprint 2–3 | Épico pronto, sem stories |
| Login seguro e TLS | ADR-0012 · production/epics/seguranca-login-tls | Alex Lima + Claude | Sprint 4 | Épico pronto, sem stories |
| Protocolo, tick e relógio | ADR-0013, ADR-0014 · production/epics/rede-protocolo-tick | Alex Lima + Claude | Sprint 4–5 | Épico pronto, sem stories |
| Soak de 100 bots | ADR-0014 · production/epics/soak-100-bots | Alex Lima + Claude | Sprint 6 | Épico pronto, sem stories |

### Should Ship (Planned but Cuttable)

| Feature | Design Doc | Owner | Sprint Target | Cut Impact | Status |
|---------|-----------|-------|--------------|-----------|--------|
| Testes dos GDDs Core (5 épicos) | design/gdd/*.md | Claude | Sprint 1–6, em paralelo | Regras podem quebrar sem aviso na migração | Itens: 7 stories |
| Segundo canal aberto | ADR-0010 passo 5 | Alex Lima | Sprint 2 | Só um canal no teste fechado | — |

### Stretch Goals (Only if Ahead of Schedule)

| Feature | Design Doc | Owner | Value Add |
|---------|-----------|-------|----------|
| Soak 2 canais × 100 bots | ADR-0010 Validation | Alex Lima | Prova a meta do ADR-0010 inteira |

## Quality Gates

| Gate | Threshold | Measurement Method |
|------|-----------|-------------------|
| Testes | 100% verdes (EditMode e PlayMode) | Test Runner do Unity |
| Tick do servidor | Média dentro do orçamento do ADR-0014 com 100 bots | Log do soak |
| Critical bugs | 0 open S1 | `production/qa/` |
| High-severity bugs | 0 open S2 | `production/qa/` |
| Quedas do servidor | 0 em 30 min de soak | Log do soak |

## Risk Register

| Risk | Probability | Impact | Mitigation | Owner | Status |
|------|------------|--------|-----------|-------|--------|
| A velocidade da fatia (1 dia) não vale para a Foundation | Alta | Alto | Orçar 1–2 semanas por épico Foundation; revisar a data no fim do Sprint 2 | Alex Lima | Aberto |
| Mudanças não commitadas de Alex em `GameServer*.cs` conflitam com o Realm | Média | Alto | Commitar o trabalho atual antes do Sprint 1; edições pontuais | Alex Lima | Aberto |
| Threads no servidor do editor (Play sem domain reload) | Média | Médio | Story 002 do Realm tem o teste de Play três vezes | Claude | Aberto |
| Dev solo: tempo disponível incerto | Alta | Médio | Sprint com 20% de folga e "Should/Nice" cortáveis | Alex Lima | Aberto |

## Dependencies

- Realm antes de Persistência (o `PersistenceWriter` recebe lotes dos `World` e do `Realm`).
- Persistência antes de TLS/login seguro (contas em SQLite).
- Soak por último (precisa de tudo acima).
- Itens story 004 (Forja atômica) depende da Persistência.
