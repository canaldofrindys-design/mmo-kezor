# HUD Design

> **Status**: In Design
> **Author**: Alex Lima + ux-designer
> **Last Updated**: 2026-11-30
> **Platform Targets**: PC Windows x64, teclado e mouse; referência de layout 1600×900, escala por altura (`docs/UI_GUIDE.md`)
> **Template**: HUD Design
> **Journey Phase(s)**: todas a partir de First Contact (`design/player-journey.md`, rascunho de 2026-11-30)
> **Fontes**: GDDs com dependência "HUD (23)" (`castle-siege`, `guilds-and-war`, `inventory-and-vault`, `party-and-pk`,
> `progression`, `social-economy`), `combat-and-skills`, `maps-and-events`, ADR-0013, ADR-0015, ADR-0016, ADR-0017,
> `docs/UI_GUIDE.md`, código atual (`HudView.cs`, `HudCrystals.cs`, `Windows.cs` `PromptsView`, `WorldLabels.cs`),
> `design/accessibility-requirements.md` (Basic reforçado), `design/ux/interaction-patterns.md`

---

## HUD Philosophy

**Decidido por Alex Lima em 2026-11-30:** *Densa nas bordas, livre no centro.* Tudo o que decide uma luta (vida, mana, atalhos,
alvo, buffs) fica sempre à vista nas bordas, como num ARPG clássico de grind; o centro da tela é do herói e do mundo
(`UI_GUIDE`, princípio 1). O que só vale em certos momentos (placar de evento, cerco, convites) aparece quando o momento
chega e some depois.

Rejeitada: *Adaptativa* (barra e orbes recolhidas fora de combate). O grind passa quase todo o tempo em combate, e o
código já segue a filosofia escolhida.

---

## Information Architecture

### Full Information Inventory

Tudo o que os sistemas pedem para mostrar na tela. A coluna "Hoje" diz se o código já desenha.

| # | Informação | Sistema / fonte | Hoje |
|---|---|---|---|
| 1 | Vida atual/máxima | Combate, Classes | Orbe esquerda (`HudCrystals`) |
| 2 | Mana atual/máxima | Combate, Classes | Orbe direita |
| 3 | Vigor (AG) e Escudo | Combate, PK (`ShieldRatioPercent`) | Barras com moldura (tema clássico) |
| 4 | Experiência, % e quanto falta | Progressão | Barra segmentada + dica |
| 5 | Nível, classe, renascimento | Progressão, Classes | Quadro do herói |
| 6 | Pontos livres de atributo | Classes | "+N pontos (C)" |
| 7 | Nome do mapa/zona e "área segura" | Mapas e eventos | Linha da zona |
| 8 | Ouro | Economia | Quadro do herói |
| 9 | Atalhos de skill 1–0, ativa, recarga, sem mana | Combate | Barra da base |
| 10 | Atalhos de consumível Q W E R | Inventário | Barra da base |
| 11 | Buffs e auras com tempo | Combate, Guildas (estandarte) | Ícones de buff |
| 12 | Alvo: nome, nível, vida; chefe | Combate, Monstros | Quadro do alvo |
| 13 | Grupo: membros e vida | Grupo e PK | Lista do grupo |
| 14 | Minimapa, norte, coordenadas, nome do mapa | Mapas | Minimapa |
| 15 | Chat com abas (geral, grupo, guilda, aliança, avisos, erros) | Social, Guildas (ADR-0016) | Chat |
| 16 | Avisos (nível, mapa, evento, convite, guerra) | vários | Toasts |
| 17 | Convites e perguntas (grupo, troca, guilda, aliança, guerra, largar item) | Grupo, Social, Guildas | Faixa de pergunta |
| 18 | Placar e tempo da guerra de guildas | Guildas e guerra | Placar de evento |
| 19 | Próximo evento: nome e contagem (`@EV NEXT`) | Mapas e eventos, ADR-0013 | Contagem embaixo do minimapa nos últimos 10 min, com a hora de Brasília na dica (2026-12-03) |
| 20 | Placar de dano da Fenda (TR-maps-005) | Mapas e eventos | Faixa do evento: lugar, dano e tempo (conferido em 2026-12-03) |
| 21 | Cerco: ícones dos lados, barra do selo, placar, tempo, objetivo | Cerco (§ dependências "HUD (23)") | Não |
| 22 | Tela de trânsito (`@EV TRANSIT`) | Cerco, ADR-0015 | Não |
| 23 | Placas no mundo: nome, guilda, PK, grupo, loja, lado | Grupo e PK, Social, Cerco | `WorldLabels` |
| 24 | Botões do menu (janelas) | HUD | Menu da barra |
| 25 | Ctrl de ataque forçado ligado (modo alternar) | Acessibilidade | Não |
| 26 | Dicas (tooltip) de HUD | HUD | Dica |

Nenhum GDD tem uma seção chamada "UI Requirements"; os pedidos vieram das tabelas de dependência ("HUD (23) | depende
deste") e das linhas **Content** de cada GDD. `classes-and-attributes`, `items-and-forge` e `monsters-and-drops` só pedem
janelas e arte, não HUD: confirmar com Alex que não pedem nada na HUD.

### Categorization

**Proposta (aguardando Alex):**

| Categoria | Itens |
|---|---|
| **Must Show** (sempre) | 1 vida, 2 mana, 3 vigor e escudo, 4 experiência, 9 skills, 10 consumíveis, 11 buffs, 14 minimapa, 15 chat, 7 zona e área segura, 5 nível |
| **Contextual** (quando vale) | 12 alvo (com alvo), 13 grupo (em grupo), 16 avisos, 17 convites, 18 guerra (em guerra), 19 próximo evento (até 10 min antes), 20 Fenda (no evento), 21 cerco (no mapa 105), 22 trânsito, 6 pontos livres (quando > 0), 25 Ctrl ligado |
| **On Demand** (o jogador pede) | 8 ouro (na mochila e no quadro; ver Open Questions), 26 dicas (hover), 24 menu (sempre visível, mas só age no clique) |
| **Hidden** (só no mundo) | 23 placas (no mundo, não na HUD) |

---

## Layout Zones

[To be designed]

---

## HUD Element Specifications

[To be designed]

---

## HUD States by Gameplay Context

[To be designed]

---

## Information Hierarchy

[To be designed]

---

## Visual Budget

[To be designed]

---

## Feedback & Notification Systems

[To be designed]

---

## Platform Adaptation

[To be designed]

---

## Accessibility

[To be designed]

---

## Tuning Knobs

[To be designed]

---

## Acceptance Criteria

[To be designed]

---

## Open Questions

| Question | Owner | Deadline | Resolution |
|----------|-------|----------|-----------|
| Filosofia da HUD: densa nas bordas (proposta) ou adaptativa? | Alex | Antes de Layout Zones | Densa nas bordas, centro livre (Alex, 2026-11-30) |
| Categorização da Information Architecture: aprovar ou mudar | Alex | Antes de Layout Zones | Recomendação aplicada (Claude, 2026-12-02, com a autorização de Alex para aplicar recomendações): fica como está; Alex pode mudar |
| O ouro fica sempre no quadro do herói (hoje) ou só na mochila? | Alex | Antes de Layout Zones | Recomendação aplicada (Claude, 2026-12-02): fica nos dois, como hoje. Ouro é o número que mais muda durante a caça e o evento (prêmio, venda, conserto); escondê-lo na mochila obriga a abrir uma janela para conferir |
| Experiência em 10 partes (`UI_GUIDE`) ou 20 de 5% (código)? | Alex | HUD Element Specifications | Recomendação aplicada (Claude, 2026-12-02): 20 de 5%, como no código; o `UI_GUIDE` foi corrigido. No 300–400 um nível leva horas, e 5% por parte mostra progresso dentro da sessão |
| Mapa da jornada do jogador (`design/player-journey.md`) | Alex | Antes das próximas UX specs | Escrito (Draft de 2026-11-30, aguardando Alex) |
| `classes-and-attributes`, `items-and-forge` e `monsters-and-drops` não pedem nada na HUD? | Alex | Antes de HUD Element Specifications | Conferido (Claude, 2026-12-02): os três pedem janelas (atributos, Forja, dica do item) e o quadro do alvo, que já está na HUD; nenhum elemento novo |
