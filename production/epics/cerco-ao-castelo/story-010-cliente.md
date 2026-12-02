# Story 010: Cliente: Capitão, janela do cerco, cores dos lados e tela de trânsito

> **Epic**: Cerco ao castelo
> **Status**: Complete (código; capturas no Unity pendentes com Alex)
> **Layer**: Presentation
> **Type**: UI
> **Estimate**: L (1–2 dias)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/castle-siege.md` §3.4, `docs/UI_GUIDE.md` · **Requirement**: `TR-siege-009`
**ADR**: ADR-0015 Decisão 13, ADR-0017

## Acceptance Criteria

- [x] Modelo e diálogo do Capitão da Fortaleza; janela do cerco (fase, dona, inscrição, Insígnias, lista de 25, melhorias, imposto).
- [x] Ícones de lado (escudo azul, espadas vermelha/âmbar/violeta, coroa do líder) sem usar as cores do refino.
- [x] `@EV TRANSIT` mostra a tela de carregamento e o `@S !` reconstrói a cena.

## Test Evidence

Capturas em `production/qa/evidence/` de cada tela (regra de UI).

## Completion Notes

**Completed**: 2026-12-02 (código) · **Tests**: `SiegeBattleTests` (ficha `P` com lado e coroa lida pelo cliente; `TransitEvent_HoldsUntilTheNextWelcome`).
O cliente compila no `Build/ClientCheck` só com os 6 erros antigos (KezorUrp/Painter2D), os mesmos de antes.

- **Capitão Varek**: roupa própria (aço escurecido, tabardo carmim, friso de brasa, 1,08×) e a fala abre a janela do cerco.
- **Janela do cerco** (`UI/SiegeWindow.cs`): fase, dona e imposto, atacantes (resposta de `SIEGE INFO`), lista de 25 (`SIEGE LIST`),
  inscrição, Insígnias, pôr/tirar/selador, as 4 melhorias e o imposto. A janela só manda comandos; a resposta aparece em âmbar.
- **Ícones de lado** (`UI/SiegeIcons.cs`, desenhados com o `UiRaster`): escudo azul de quem defende agora, espada vermelha/âmbar/violeta
  dos atacantes na ordem da classificação, coroa na cor do lado para o líder da guilda principal (servidor manda `;lado;líder` no fim da
  ficha `P`). Depois da inversão, o ex-defensor fica com a cor que o novo defensor deixou. Nomes e estruturas ganham a cor do lado.
- **Placar da batalha** (`UI/SiegeHud.cs`, só no mapa 105): tempo, escudo, barra do selo e abates por lado.
- **Trânsito**: `@EV TRANSIT;cerco|volta` mostra a tela de carregamento com o texto da ida ou da volta, os cliques no mundo param e a tela
  fecha no próximo `@WELCOME` (com troca de mapa pela troca de sempre; sem troca, na hora). O `@S !` já limpa as entidades.
- Pedra da Vida ganhou modelo (menir com veios verdes).

**Evidência**: `production/qa/evidence/cerco-010-icones-lados.png` (prévia dos ícones com as mesmas formas e cores). As capturas da
janela, do placar e da tela de trânsito dentro do jogo precisam do editor Unity, que não roda neste ambiente: ficam com Alex.
