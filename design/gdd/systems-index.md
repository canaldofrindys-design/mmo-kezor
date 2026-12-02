# Systems Index: Kezor

> **Status**: Approved para o MVP (gate Systems Design → Technical Setup, 2026-11-29); reverse-documented
> **Created**: 2026-11-29
> **Last Updated**: 2026-11-29
> **Source Concept**: design/gdd/game-concept.md

> **Reverse-documented from implementation**: gerado por `/reverse-document` a partir de `Assets/` e `docs/` em
> 2026-11-29, no commit `3281ff2`. A coluna Status diz o que existe no código. "Approved" ao lado quer dizer que o GDD do sistema passou
> por `/design-review` (registro em `design/gdd/reviews/`).

---

## Overview

O Kezor é um ARPG online com servidor autoritativo e regras do MU Online. O loop central é caçar, ganhar experiência e
drops, e refinar o equipamento. Ele depende de um núcleo de combate e progressão em C# puro (`Kezor.Core`, sem
UnityEngine). Esse núcleo roda no servidor e nos testes. Em volta dele ficam a economia de itens (runas, Forja, asas), o
mundo (mapas, monstros, eventos) e as camadas sociais (grupo, guilda, troca, ranking). O cliente Unity (`Kezor.Client`)
só apresenta o estado.

---

## Systems Enumeration

| # | System Name | Category | Priority | Status | Design Doc | Depends On |
|---|-------------|----------|----------|--------|------------|------------|
| 1 | Classes e atributos | Core | MVP | Implemented · Approved | [classes-and-attributes.md](classes-and-attributes.md) | — |
| 2 | Combate e skills | Gameplay | MVP | Implemented · Approved | [combat-and-skills.md](combat-and-skills.md) | 1, 4, 5, 16, 18 |
| 3 | Vitais: vida, mana, AG (vigor) e escudo (SD) | Gameplay | MVP | Implemented · Approved | — (dentro de combat-and-skills) | 1 |
| 4 | Progressão: nível, renascimento, Ascensão | Progression | MVP | Implemented · Approved | [progression.md](progression.md) | 1, 2 |
| 5 | Itens e banco de itens | Economy | MVP | Implemented · Approved | [items-and-forge.md](items-and-forge.md) | — |
| 6 | Runas e Forja Arcana (refino, Arma do Vórtice) | Economy | MVP | Implemented · Approved | [items-and-forge.md](items-and-forge.md) | 5 |
| 7 | Asas (forja e bônus) | Economy | Vertical Slice | Implemented | [items-and-forge.md](items-and-forge.md) | 5, 6 |
| 8 | Conjuntos de armadura | Economy | Vertical Slice | Implemented | [sets-and-accessories.md](sets-and-accessories.md) §3.1 (documentado do código em 2026-12-02) | 5 |
| 9 | Joias, montarias e mascotes | Economy | Alpha | Implemented | [sets-and-accessories.md](sets-and-accessories.md) §3.2–3.4 (documentado do código em 2026-12-02) | 5 |
| 10 | Inventário em grade e baú da conta | Economy | MVP | Implemented · Approved | [inventory-and-vault.md](inventory-and-vault.md) | 5, 20, 21 |
| 11 | Drops e ouro | Economy | MVP | Implemented · Approved | [monsters-and-drops.md](monsters-and-drops.md) | 5, 12 |
| 12 | Monstros e IA (A*) | Gameplay | MVP | Implemented · Approved | [monsters-and-drops.md](monsters-and-drops.md) | 2, 13 |
| 13 | Mapas e portais (Vale, Pântano, Cripta, Escarpa) | Core | MVP | Implemented · Approved | [maps-and-events.md](maps-and-events.md) | 1 |
| 14 | Eventos (Invasão das Cinzas, Fenda da Geada Rubra) | Gameplay | Vertical Slice | Implemented | [maps-and-events.md](maps-and-events.md) | 12, 13 |
| 15 | Grupo (party) e divisão de experiência | Progression | Vertical Slice | Implemented | [party-and-pk.md](party-and-pk.md) | 1, 4, 12, 13 |
| 16 | PK e infâmia | Gameplay | Alpha | Implemented | [party-and-pk.md](party-and-pk.md) | 13, 18 |
| 17 | Troca, loja pessoal e lojas de NPC | Economy | Alpha | Implemented | [social-economy.md](social-economy.md) | 5, 10, 13, 29 |
| 18 | Guildas e guerra de guildas | Meta | Alpha | Implemented | [guilds-and-war.md](guilds-and-war.md) | 1, 13, 20, 21 |
| 19 | Ranking | Meta | Alpha | Implemented | [social-economy.md](social-economy.md) | 4, 18 |
| 20 | Contas, servidores e canais (login, STATUS, servers.json) | Persistence | MVP | Implemented | — (técnico: coberto por ADR na Technical Setup, decidido por Alex Lima em 2026-11-29); hoje em `docs/SERVIDOR-*.md` | — |
| 21 | Persistência de personagens (SQLite ou MySQL, ADR-0011) | Persistence | MVP | Implemented | — (técnico: coberto por ADR na Technical Setup, decidido por Alex Lima em 2026-11-29) | 20 |
| 22 | Protocolo e snapshot (10 Hz, AOI 60 m) | Core | MVP | Implemented | — (técnico: coberto por ADR na Technical Setup, decidido por Alex Lima em 2026-11-29); hoje em `docs/ARQUITETURA.md` | 20 |
| 23 | HUD, janelas e login (UI Toolkit) | UI | MVP | Implemented | — (técnico: coberto por ADR na Technical Setup, decidido por Alex Lima em 2026-11-29); hoje em `docs/UI_GUIDE.md` | 22 |
| 24 | Visual do herói: equipamento, brilho de runa, VFX de skill | UI | Vertical Slice | Implemented | — | 5, 2 |
| 25 | Mundo visual: vila, noite, ambiente, áudio | Audio | Vertical Slice | Implemented | — (`docs/ESTILO_REFERENCIA.md`, `docs/SONS_LICENCAS.md`) | 13 |
| 26 | Atributo Comando (só Comandante, decidido) | Gameplay | Alpha | Implemented (Classes 002, In Review) | [classes-and-attributes.md](classes-and-attributes.md) §3.4 | 1, 2 |
| 27 | Mapas e eventos do roteiro (Catacumbas, Pico, Dunas, Pântano Lúgubre, Cidadela, Vigília, Arena) | Gameplay | Full Vision | In Progress (os 5 mapas do roteiro e os 2 eventos implementados, um épico por mapa/evento; faltam as capturas no Unity e a revisão de Alex) | faixas 120–400 em [maps-and-events.md](maps-and-events.md) §3.9; [map-catacombs.md](map-catacombs.md), [map-frost-peak.md](map-frost-peak.md), [map-salt-dunes.md](map-salt-dunes.md), [map-gloom-marsh.md](map-gloom-marsh.md), [map-broken-citadel.md](map-broken-citadel.md), [event-vigil.md](event-vigil.md), [event-arena.md](event-arena.md); itens das faixas em [items-high-tier.md](items-high-tier.md) | 12, 13, 14 |
| 28 | Skills de mestre (além da Ascensão, decidido) | Progression | Full Vision | In Progress (Maestria de skills implementada no servidor e na janela da Ascensão; proposta aguardando Alex) | [master-skills.md](master-skills.md) | 2, 4 |
| 29 | Cerco ao castelo (Fortaleza de Cinzarrubra, mecânica do MU, 10 min) | Meta | Full Vision | Implemented (cerco-ao-castelo 001–011, In Review; capturas e layout com Alex) | [castle-siege.md](castle-siege.md) | 2, 6, 11, 13, 15, 16, 18, 20, 22, 30 |
| 30 | Aliança de guildas (até 3) e cofre da guilda | Meta | Full Vision | Implemented (Guildas compartilhadas 004–005, In Review; travas do cerco esperam o sistema 29) | [guilds-and-war.md](guilds-and-war.md) §3.6–3.7 | 18 |
| 31 | Guia da primeira hora (10 passos até o nível 20) | Onboarding | MVP | Implemented (proposta aguardando Alex) | [first-hour-guide.md](first-hour-guide.md) | 2, 4, 5, 17, 23 |

---

## Dependency Map

A tabela acima é a fonte. Esta lista só agrupa os sistemas por camada, com os mesmos números.

### Foundation Layer (no dependencies)

1. Classes e atributos (1): toda fórmula parte dos atributos e da classe.
2. Itens e banco de itens (5): definições de que combate, drops e Forja dependem.
3. Contas, servidores e canais (20): sem conexão não existe jogo (só multiplayer). Técnico, coberto por ADR.

### Core Layer (depends on foundation)

1. Mapas e portais (13): depende de 1.
2. Vitais (3): depende de 1.
3. Persistência (21): depende de 20. Protocolo e snapshot (22): depende de 20.
4. Runas e Forja (6): depende de 5.
5. Inventário e baú (10): depende de 5, 20, 21.

### Feature Layer (depends on core)

1. Combate e skills (2): depende de 1, 4, 5, 16, 18. As dependências de PK (16) e Guildas (18), que são Alpha, valem só nas
   regras de PvP; aceitas no gate de 2026-11-29.
2. Progressão (4): depende de 1, 2.
3. Monstros e IA (12): depende de 2, 13. Drops e ouro (11): depende de 5, 12.
4. Asas (7): depende de 5, 6. Conjuntos (8) e joias, montarias e mascotes (9): dependem de 5.
5. Grupo (15), PK (16), troca e lojas (17), guildas (18), ranking (19), eventos (14), cerco (29), aliança (30).

### Presentation Layer (depends on features)

1. HUD, janelas e login (23): depende de 22. Técnico, coberto por ADR.
2. Visual do herói e VFX (24): depende de 5, 2.
3. Mundo visual e áudio (25): depende de 13.

---

## Next Systems to Document

Ordem sugerida: ~~Classes e atributos~~ (feito) → ~~Vitais~~ (em classes-and-attributes) → ~~Monstros e drops~~ (feito) → ~~Mapas e eventos~~ (feito) → ~~Grupo/PK~~ (feito) → ~~Guildas/guerra~~ (feito) → ~~Economia social~~ (feito).
