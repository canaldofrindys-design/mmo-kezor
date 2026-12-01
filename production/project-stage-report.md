# Project Stage Analysis

**Date**: 2026-11-29
**Stage**: configurado **Concept** · observado **Production**
**Stage Confidence**: CONCERNS — o estágio configurado e o observado não batem

O `project.yaml` diz Concept (o `/start` escolheu porque não há nenhum documento de design no formato do CCGS).
Os artefatos indicam Production: engine configurada, 125 arquivos `.cs` em `Assets/` (98 de jogo, ~21,6 mil linhas;
27 de teste, 187 testes) e uma cena jogável (`Assets/Scenes/Kezor.unity`). O projeto foi construído antes do
CCGS, então o design existe, mas em `docs/` e fora do formato que as skills procuram.

## Completeness Overview
- Design: ~20% — 0 GDDs em `design/`. Existe design legado em `docs/`: `DESIGN.md` (328 linhas), `MECANICAS_MU.md`, `UI_GUIDE.md`, `ESTILO_REFERENCIA.md`
- Code: ~70% — sistemas: Client (37), Core/Server (20), Client/UI (16), Core/Items (8), Editor (5), Core/World, Net, Characters, Combat
- Architecture: ~15% — 0 ADRs; existe `docs/ARQUITETURA.md` (87 linhas)
- Production: 0% — sem épicos, histórias, sprints ou marcos
- Tests: bom para a Core — 187 testes NUnit rodando no CI (`.github/workflows/testes.yml`); o catálogo do CCGS procura `tests.yml` e marca ausente por causa do nome

## Gaps Identified (rigor `full`)
1. Sem `design/gdd/game-concept.md` nem `systems-index.md`. O `DESIGN.md` deve virar o conceito + índice de sistemas, ou o design é refeito a partir do código?
2. Sem GDD por sistema (combate, itens/forja, classes, mundo/monstros/drops, party, servidor). Documentar pelo código com `/reverse-document`?
3. Sem ADRs. As decisões que já estão no código (Core sem UnityEngine, servidor autoritativo, Input Manager antigo, `Resources.Load`, URP + shader único) deveriam virar ADRs?
4. Sem art bible (`design/art/art-bible.md`); `docs/ESTILO_REFERENCIA.md` pode ser a base.
5. Sem UX specs nem padrões de interação; `docs/UI_GUIDE.md` cobre parte.
6. Sem épicos, histórias ou sprint. O trabalho está sendo acompanhado em outro lugar (as threads do projeto)?
7. CI de testes existe como `testes.yml`, não `tests.yml`: falso "ausente" no catálogo.

## Recommended Next Steps
1. `/reverse-document design Assets` — gera o conceito e o índice de sistemas a partir do `DESIGN.md` e do código
2. `/reverse-document architecture` e `/architecture-decision` — registra as decisões já tomadas como ADRs
3. `/art-bible` partindo do `ESTILO_REFERENCIA.md`
4. `/gate-check` para levar o estágio configurado até onde o projeto realmente está
5. `/create-epics` → `/create-stories` → `/sprint-plan` para planejar o próximo trabalho
