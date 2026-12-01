# UX Spec: Menu do sistema (o "pause" de um MMO)

> **Status**: In Design (tela nova; escrito por Claude em 2026-11-30 no bloco autônomo autorizado por Alex Lima — **recomendação aplicada, Alex confirma**)
> **Author**: Claude (papel de ux-designer); Alex Lima aprova
> **Last Updated**: 2026-11-30
> **Journey Phase(s)**: todas (a partir de Orientation)
> **Screen / Flow Name**: `SystemMenu`
> **Platform Target**: PC Windows x64, teclado e mouse; referência 1600×900
> **Related GDDs**: `design/gdd/game-concept.md` (servidor autoritativo; não é single-player), `design/gdd/party-and-pk.md` (PvP)
> **Related ADRs**: ADR-0009 (UI Toolkit), ADR-0017 (HUD e janelas), ADR-0002 (servidor autoritativo)
> **Related UX Specs**: `design/ux/hud.md`, `design/ux/main-menu.md`, `design/ux/interaction-patterns.md` (Janela do jogo, Esc e fechar)
> **Accessibility Tier**: Basic reforçado
> **Template**: UX Spec

> **Overlay**: abre por cima do mundo, que **continua rodando** (o servidor não pausa). É uma tela, não parte do HUD.

---

## 1. Purpose & Player Need

Um lugar óbvio para sair do jogo, trocar de personagem ou de servidor e abrir as Opções. Hoje isso existe só **dentro** da janela Opções (seção Conexão: "Trocar personagem", "Trocar de servidor") e não há "Sair do jogo" dentro do mundo: o jogador fecha a janela do Windows. Esc só fecha as janelas abertas.

## 2. Player Context on Arrival

Quer parar de jogar, ir jantar, trocar de herói ou só mexer no som. Pode estar no meio do combate. **Importante para o jogador:** o jogo não pausa, e ele precisa saber disso antes de largar o teclado no meio do Vale.

## 3. Navigation Position

Abre do mundo. Leva para: Opções (janela existente), seleção de personagem, tela inicial, fechar o jogo.

## 4. Entry & Exit Points

| Entra por | Sai para |
|-----------|----------|
| **Esc com nenhuma janela aberta** (Esc com janela aberta continua fechando tudo, padrão "Esc e fechar") | Voltar ao jogo (Esc de novo ou botão) |
| Botão novo no menu do HUD (ou o botão Opções vira "Menu") | Opções |
| | Seleção (`BackToCharacterSelect`) |
| | Tela inicial (`BackToServerList`) |
| | Fechar o jogo (`Application.Quit` depois de salvar/desconectar) |

## 5. Layout Specification

### 5.1 ASCII Wireframe

```
          ┌──────── Menu ────────┐
          │ O jogo não pausa:    │
          │ seu herói continua   │
          │ no mundo.            │
          │                      │
          │ [ Voltar ao jogo ]   │  ← primário
          │ [ Opções         ]   │
          │ [ Ajuda (H)      ]   │
          │ ──────────────────   │
          │ [ Trocar personagem ]│
          │ [ Trocar de servidor]│
          │ [ Sair do jogo     ] │
          └──────────────────────┘
```

### 5.2 Layout Zones
Painel único centralizado, largura ~320 px na referência; o mundo fica visível em volta (sem escurecer mais que a vinheta normal, para o jogador ver se está sendo atacado).

### 5.3 Component Inventory

| Componente | Padrão | Código |
|------------|--------|--------|
| Painel | Janela do jogo | `GameWindow` novo `SystemMenuWindow` em `Windows.cs` |
| Aviso "O jogo não pausa" | Texto | — |
| Botões | Botão (primário em "Voltar ao jogo") | `Kz.Btn` |

### 5.4 Information Hierarchy
1. O jogo não pausa. 2. Voltar ao jogo. 3. Opções. 4. Saídas.

## 6. States & Variants

| Estado | O que muda |
|--------|-----------|
| Fora de combate | As saídas agem na hora |
| **Em combate** (levou ou deu dano nos últimos 5 s) | "Trocar personagem", "Trocar de servidor" e "Sair do jogo" mostram contagem de 5 s ("Saindo em 5…") e cancelam se o herói levar dano; o servidor também confere (recomendação aplicada, como no MU: evita fugir da luta fechando o jogo) |
| Morto | Igual a fora de combate |
| Na troca/loja pessoal aberta | As saídas cancelam a troca antes (o servidor já faz isso ao sair) |

## 7. Interaction Map

### 7.1 Navigation Inputs
Esc abre/fecha (só quando nenhuma janela está aberta); setas/Tab percorrem os botões; Enter aciona o focado.

### 7.2 Action Inputs
Clique nos botões. Atalhos do jogo continuam funcionando com o menu aberto (poções Q W E R), para o jogador se salvar se for atacado.

### 7.3 State-Specific Behaviors
A contagem de 5 s aparece no próprio botão; clicar de novo cancela.

## 8. Data Requirements

Estado de combate do próprio herói (último dano recebido/dado, já conhecido no cliente pelos `@EV`); confirmação do servidor para sair (comando existente `SELECT` para trocar personagem; desconexão para as outras).

## 9. Events Fired

`SELECT` (trocar personagem). Saída com contagem: recomendação de um comando `QUIT` em que o servidor responde depois de 5 s sem combate; até existir, o cliente faz a contagem e desconecta (o servidor salva ao desconectar).

## 10. Transitions & Animations
Abre e fecha sem animação (padrão das janelas).

## 11. Input Method Completeness Checklist
- [ ] Mouse em tudo
- [ ] Esc abre e fecha sem conflitar com "Esc fecha tudo"
- [ ] Teclado percorre os botões

## 12. Accessibility
Aviso em texto (não só ícone). A contagem é escrita, não só uma barra. Escala com "Escala da interface".

## 13. Localization Considerations
Textos curtos; botões com espaço para +30%.

## 14. Acceptance Criteria

- [ ] Esc com nenhuma janela aberta abre o menu; Esc com janelas abertas só fecha as janelas (sem abrir o menu no mesmo toque).
- [ ] "Sair do jogo" dentro do mundo salva o herói e fecha o jogo.
- [ ] Em combate, as saídas esperam 5 s e cancelam se o herói levar dano.
- [ ] O mundo continua rodando com o menu aberto e as poções funcionam.
- [ ] A seção Conexão sai da janela Opções (para não ter dois lugares) ou fica como atalho — **decisão aplicada: sai, e as Opções ficam só com configurações**.

## 15. Open Questions

- A contagem de 5 s vale só para PvP ou para qualquer combate? Recomendação aplicada: qualquer combate (mais simples e mais justo).
- Precisa de story: abrir uma no épico de HUD/UI quando ele for criado (Presentation, fora do M1 por enquanto).
