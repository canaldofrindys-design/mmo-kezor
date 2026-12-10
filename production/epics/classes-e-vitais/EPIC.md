# Epic: Classes, atributos e vitais

> **Layer**: Core
> **GDD**: design/gdd/classes-and-attributes.md
> **Architecture Module**: Classes (`CharacterClass`, `ClassDefinition`), Personagem (`Character`)
> **Status**: Ready
> **Engine Risk**: LOW
> **Stories**: Not yet created — run `/create-stories classes-e-vitais`
> **Manifest Version**: 2026-11-30

## Overview

> **2026-12-10**: classe única (Guardião Rúnico). As outras 6 classes e o atributo Comando saíram do código; TR-classes-005 cancelado.

7 classes (hoje 1), atributos, pontos por nível, vida, mana, AG e SD calculados (não salvos) e ticks de vitais no servidor. Implementado e aprovado; o épico fecha com testes o que os critérios de aceitação do GDD ainda não provam. **Pode começar já**: os testes viram rede de segurança para os refactors da Foundation. A persistência de classe e atributos (TR-classes-003) é do épico Persistência.

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|------------------|-------------|
| ADR-0001 | Kezor.Core em C# puro, sem UnityEngine | LOW |
| ADR-0002 | Servidor autoritativo: o cliente só envia intenções | LOW |
| ADR-0003 | Simulação do servidor numa thread só, com tick fixo | LOW |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-classes-001 | 7 classes com definição estática (ClassDefinition: atributos iniciais, pontos por nível, constantes, alcance, movimento) lida por servidor e cliente | ADR-0001, ADR-0002, ADR-0003 ✅ |
| TR-classes-002 | Vida, mana, AG e SD recalculados (truncados) a partir de atributos, nível, itens e Ascensão; não salvos | ADR-0001, ADR-0002, ADR-0003 ✅ |
| TR-classes-004 | Distribuição de pontos só pelo servidor (comando validado); não existe comando para tirar pontos | ADR-0002, ADR-0004 ✅ |
| TR-classes-005 | 5º atributo Comando só para o Comandante (inicial 25, máx. 32 767, volta a 25 no renascimento) no modelo, no comando de pontos e na janela Personagem | ADR-0001, ADR-0002, ADR-0003, ADR-0011 ✅ |
| TR-classes-006 | Ticks de vitais no servidor: mana e AG a cada 3 s; SD 10%/s só na área segura após 6 s sem apanhar; fim de combate após 5 s | ADR-0001, ADR-0002, ADR-0003 ✅ |
| TR-classes-007 | Status de combate em camadas (atributos, itens, conjunto, asas, mascote, Ascensão, buffs), recalculados quando uma camada muda | ADR-0001, ADR-0002, ADR-0003 ✅ |

**Requirements covered by Accepted ADRs**: 6 / 6 · **Untraced**: None

## Stories

| # | Story | Type | Status | Requirement |
|---|---|---|---|---|
| 001 | [Testes dos critérios do GDD de classes e vitais](story-001-criterios-que-faltam-teste.md) | Logic | In Review | `TR-classes-001`, `TR-classes-002`, `TR-classes-004`, `TR-classes-006` |
| 002 | [Atributo Comando do Comandante](story-002-atributo-comando.md) | Logic | In Review | `TR-classes-005` |

## Definition of Done

- Every story implemented, reviewed and closed with `/story-done`
- Every acceptance criterion of design/gdd/classes-and-attributes.md verified
- Logic and Integration stories have passing tests in the test root (`Assets/Tests/EditMode`, `Assets/Tests/PlayMode`)
- Visual/Feel and UI stories have retained screenshots in `production/qa/evidence/`; o sign-off de Visual/Feel é do próprio Alex Lima (dev solo; recomendação do PR-EPIC aplicada)

> Escrito em 2026-11-30 por Claude com autorização de Alex Lima para aplicar as recomendações (`/create-epics`, modo autônomo). PR-EPIC: CONCERNS, recomendações aplicadas (Realm separado de TLS, soak em épico próprio por último, cada TR com um dono, Core pode começar antes da Foundation).
