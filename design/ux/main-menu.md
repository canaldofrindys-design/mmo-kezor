# UX Spec: Tela inicial (servidores, conta e menu)

> **Status**: In Design (documenta o que existe e lista as lacunas; escrito por Claude em 2026-11-30 no bloco autônomo autorizado por Alex Lima)
> **Author**: Claude (papel de ux-designer); Alex Lima aprova
> **Last Updated**: 2026-11-30
> **Journey Phase(s)**: First Contact (0–5 min) — `design/player-journey.md`
> **Screen / Flow Name**: `LoginScreen` (lista de servidores → conta e senha → seleção)
> **Platform Target**: PC Windows x64, teclado e mouse; referência 1600×900, escala por altura (`docs/UI_GUIDE.md`)
> **Related GDDs**: `design/gdd/game-concept.md` (anti-pilar "não é single-player"), `design/gdd/inventory-and-vault.md` (sessão única)
> **Related ADRs**: ADR-0009 (UI Toolkit), ADR-0012 (contas, login e segurança), ADR-0006 (somente multiplayer), ADR-0010 (canais)
> **Related UX Specs**: `design/ux/system-menu.md` (menu do sistema dentro do jogo), `design/ux/interaction-patterns.md` (Botão, Campo de texto, Esc e fechar), seleção de personagem (sem spec ainda)
> **Accessibility Tier**: Basic reforçado (`design/accessibility-requirements.md`)
> **Template**: UX Spec

---

## 1. Purpose & Player Need

Pôr o jogador dentro do mundo com o menor número de passos: escolher o servidor (sem digitar IP), entrar com conta e senha ou criar a conta, e seguir para a seleção de personagem. É a primeira tela do jogo e responde à pergunta da fase First Contact ("isso é sério?") com um fundo 3D vivo, o logotipo e uma lista de servidores com status real.

## 2. Player Context on Arrival

Acabou de abrir o jogo. Primeira vez: não tem conta, não sabe qual servidor escolher. Veterano: quer apertar Enter duas vezes e estar jogando (o jogo lembra o último servidor, canal e conta, nunca a senha). Pode estar voltando de uma queda de conexão ou de "Trocar de servidor".

## 3. Navigation Position

Raiz do fluxo. `LoginScreen` (servidor → conta) → `SelectScreen` (seleção/criação) → mundo. Do mundo, o menu do sistema volta para a seleção ("Trocar personagem") ou para esta tela ("Trocar de servidor"). Opções e Créditos abrem por cima desta tela.

## 4. Entry & Exit Points

| Entra por | Sai para |
|-----------|----------|
| Abrir o jogo | Seleção de personagem (login aceito) |
| "Trocar de servidor" no jogo ou "Sair da conta" na seleção | Opções (sobreposição) |
| Queda de conexão sem retomada | Créditos (sobreposição) |
| | Fechar o jogo ("Sair do jogo") |

## 5. Layout Specification

### 5.1 ASCII Wireframe

```
┌──────────────────────────────────────────────────────────────────────────────┐
│ [Menu]                                                                       │
│                                KEZOR                                         │
│                        Crônicas de Brasalume                                 │
│                                                                              │
│                 ┌──── Escolha o servidor ──── [Atualizar] ┐                  │
│                 │ ● Kezor        Online  · 12 · 38 ms     │                  │
│                 │ Canais: [ 1 ] [ 2 ]                     │                  │
│                 │ (erro do servidor, se houver)           │                  │
│                 │               [ Continuar ]             │                  │
│                 └─────────────────────────────────────────┘                  │
│        (fundo 3D: passeio cinematográfico pelo Vale, vinheta)                │
│ Kezor <versão> · fantasia sombria low poly · servidor autoritativo           │
└──────────────────────────────────────────────────────────────────────────────┘
Passo 2 (mesmo lugar): Conta [____] · Senha [••••] · [ ] Criar conta nova · aviso do hash · [Voltar] [Entrar]
```

### 5.2 Layout Zones

| Zona | Conteúdo |
|------|----------|
| Topo esquerdo | Botão Menu (Opções, Créditos, Sair do jogo) |
| Centro alto | Logotipo e subtítulo |
| Centro | Painel do passo atual (servidores ou conta) |
| Rodapé | Versão do jogo |

### 5.3 Component Inventory

| Componente | Padrão (`interaction-patterns.md`) | Código |
|------------|-------------------------------------|--------|
| Lista de servidores com status por ping (`STATUS`), população e latência | Lista selecionável | `LoginScreen` `_list`, `Probe` a cada 15 s |
| Botões de canal | Botão | `_chanBtns` |
| Conta, Senha (máscara •), Criar conta | Campo de texto, Toggle | `_account`, `_password`, `_register` |
| Continuar / Entrar (primários), Voltar, Atualizar | Botão | `Kz.Btn` |
| Mensagens de erro | Texto de erro | `_serverError`, `_accError` |
| Linhas de porta/IP direto (LAN) | Campo de texto | `_lanRow`, `_ipRow` (só desenvolvimento) |

### 5.4 Information Hierarchy

1. Qual servidor está online (cor + palavra "Online"/"Offline", nunca só cor). 2. O botão para seguir. 3. Erros. 4. Canal. 5. Menu e versão.

## 6. States & Variants

| Estado | O que muda |
|--------|-----------|
| Carregando status | Servidor mostra "…" até o primeiro ping |
| Servidor offline | Linha esmaecida com "Offline"; Continuar mostra erro ao tentar |
| Passo conta | Painel de servidores some; painel de conta aparece com nome do servidor e canal |
| Conectando | Entrar desabilitado; Enter ignorado (`G._connecting`) |
| Erro de login | Texto do servidor no `_accError` ("senha errada", "esta conta já está conectada") |
| Criar conta | Mesmo painel com o toggle ligado; senha de 6+ caracteres |

## 7. Interaction Map

### 7.1 Navigation Inputs
Tab entre campos; Enter = Continuar (passo 1) ou Entrar (passo 2); Esc fecha Menu/Créditos/Opções.

### 7.2 Action Inputs
Clique no servidor seleciona; clique no canal seleciona; Atualizar refaz os pings.

### 7.3 State-Specific Behaviors
Enter durante "conectando" não faz nada. Voltar limpa o erro de login.

## 8. Data Requirements

`StreamingAssets/servers.json` (nome, endereço, canais); resposta de `STATUS` (online, população); PlayerPrefs `kz.lastServer`, `kz.lastChannel`, `kz.lastAccount`. A senha nunca é guardada.

## 9. Events Fired

`AUTH`/`REGISTER` ao servidor (ADR-0012). Com o Realm (ADR-0010), o `AUTH` vira `LoginRequest`; o texto de sessão duplicada continua igual.

## 10. Transitions & Animations

Fade do fundo (`login__fade`) ao entrar; troca de painel sem animação. Recomendado: nenhuma animação nova (público veterano quer rapidez).

## 11. Input Method Completeness Checklist

- [x] Mouse em tudo
- [x] Teclado: Enter nos dois passos, Esc nas sobreposições
- [ ] Tab percorre os campos na ordem visual (**conferir no build**)
- [ ] Navegação só por teclado na lista de servidores (setas) — **lacuna, recomendado**

## 12. Accessibility

Status do servidor com palavra, não só cor. Texto mínimo da referência 1600×900 escala com "Escala da interface". Erros em texto, perto do campo. Pendência do gate: conferir entrada de UI no build de desenvolvimento.

## 13. Localization Considerations

Textos em português no código; botões com espaço para +30% (inglês/espanhol). Erros vêm do servidor como texto: para traduzir, o servidor precisaria mandar códigos (fora de escopo agora).

## 14. Acceptance Criteria

- [ ] Um jogador novo cria a conta e chega à seleção em menos de 60 s sem ajuda (playtest).
- [ ] Veterano: abrir o jogo → Enter → Enter (senha digitada) → seleção, com servidor, canal e conta lembrados.
- [ ] Servidor offline é visível sem depender de cor.
- [ ] Login duplicado mostra "esta conta já está conectada" (também com dois canais, depois do Realm).
- [ ] As linhas de IP/porta direto não aparecem no build de lançamento (**lacuna: conferir a condição em `LoginScreen`**).

## 15. Open Questions

- As linhas de LAN/IP direto ficam só no editor/desenvolvimento? Recomendação aplicada: sim, escondidas no build de lançamento.
- Recuperação de senha: fora do M1 (ADR-0012 não cobre e-mail).
