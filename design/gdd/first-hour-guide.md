# Guia da primeira hora — Design Document

> **Decisão de 2026-12-10: classe única.** O jogo recomeça só com o **Guardião Rúnico**. Arcanista do Véu, Patrulheiro
> Selvagem, Lâmina Arcana, Comandante do Estandarte, Invocadora de Ecos e Punho de Brasa saíram do código com as skills,
> conjuntos, armas, asas de classe, profissões e ramos da Ascensão. O que este documento diz dessas classes fica como
> histórico e não vale para o jogo atual (`docs/DESIGN.md`, seção "Classe: só o Guardião Rúnico").

> **Proposta do Claude** (bloco autônomo de 2026-12-02; Alex escolheu "Primeira hora do jogador novo" e autorizou aplicar as
> recomendações). Os textos e os prêmios podem ser ajustados por Alex sem mexer no resto: ficam todos em
> `Assets/Scripts/Core/Characters/Guide.cs` (`GuideCatalog.Steps`).

---
**Status**: Designed (proposta; aguardando revisão de Alex)
**Author**: Claude
**Date**: 2026-12-02
**Implementation Status**: Implemented (servidor, salvamento, painel do HUD)
**Systems**: sistema 31 (este), 4 (Progressão), 11 (Drops e ouro), 17 (Lojas), 23 (HUD)

## Overview

Um herói novo vê, no canto direito da tela, um painel "Guia N/10" com uma tarefa por vez, do primeiro passo fora da vila até o
nível 20. O servidor confere cada tarefa sozinho (o cliente só mostra o texto) e, ao cumprir, dá ouro e poções e mostra a próxima.
Ao fim, o painel some. Heróis criados antes do guia, ou que já nascem acima do nível 20 pelo GM, não recebem o guia.

## Player Fantasy

"Sei sempre o que fazer agora." Nos primeiros minutos o jogador aprende a andar, atacar, distribuir pontos, usar skill e poção,
equipar e comprar, sem abrir um manual, e cada passo paga o suficiente para ele não ficar sem poção.

## Detailed Rules

1. Herói criado depois desta versão começa no passo 1. O passo atual vai ao cliente ao entrar no mundo e a cada mudança:
   `@EV GUIA;<passo>;<total>;<texto>` (passo 0 = concluído, painel escondido).
2. Só o sinal do passo atual conta. Sinais de outros passos são ignorados (não adianta matar monstros no passo 1).
3. Sinais:
   - **Saiu da vila**: conferido a cada tick, herói vivo fora da área segura.
   - **Abate**: o mesmo ponto em que o servidor soma `Hunt.Kills`.
   - **Pontos, equipar, poção, skill, compra**: comando `ADD`, `EQUIP`, `USE`/`USEQ`, `SKILL`, `BUY` com resposta "OK".
   - **Nível**: conferido a cada tick; vale o maior nível alcançado (subir dois níveis de uma vez fecha o passo).
4. Ao cumprir: soma o ouro, põe as poções no inventário (se couber; se não couber, só o ouro), manda a mensagem de sistema
   "Guia: passo X de 10 cumprido! +ouro, itens" e o passo seguinte.
5. O progresso (passo e contagem) é salvo com o herói (`"guide": [passo, contagem]`). Reconectar volta no mesmo passo.
6. Save sem a chave `guide` (herói de antes do guia) carrega como concluído.
7. Herói que ainda está no passo 1 e já tem nível acima do último passo de nível (20), por exemplo pelo `GM LEVEL`, perde o guia
   sem prêmio. Quem já começou o guia segue até o fim.

### Passos

| # | Tarefa | Sinal | Prêmio |
|---|---|---|---|
| 1 | Sair da vila por um portão | Saiu da vila | 500 ouro |
| 2 | Derrotar 3 monstros | Abate ×3 | 1.000 ouro + 10 Poção Rubra |
| 3 | Distribuir pontos (C, +) | Pontos | 1.000 ouro |
| 4 | Usar a skill (1 ou botão direito) | Skill | 1.500 ouro + 10 Poção Cerúlea |
| 5 | Beber poção (Q) | Poção | 1.500 ouro |
| 6 | Pegar e equipar um item (I) | Equipar | 2.000 ouro |
| 7 | Chegar ao nível 6 | Nível 6 | 3.000 ouro + 20 Poção Rubra |
| 8 | Comprar algo com a Mercadora Tália | Compra | 3.000 ouro |
| 9 | Chegar ao nível 12 | Nível 12 | 6.000 ouro |
| 10 | Chegar ao nível 20 (aviso da Invasão) | Nível 20 | 15.000 ouro + 30 Poção Rubra |

O passo 6 sugere as Luvas de Couro da loja para quem não acha item da classe (o herói começa sem luvas), e o passo 8 aponta os pergaminhos de skill da classe na Mercadora (desde 2026-12-02; com eles a Arcanista chega ao 20 na metade
do tempo, `design/balance/primeira-hora.md`). Os textos dos passos 1, 2, 7 e 9 apontam lugares (desde 2026-12-02): o portão sul, em frente à Fonte, com os Lodos lá fora; os
Lobos ao norte; as Aranhas a noroeste e a sudeste. Qualquer portão e qualquer monstro continuam valendo para o passo; o texto só
evita mandar o herói de nível 1 para os Lobos (`maps-and-events.md` §3.6, Primeiro contato).

## Formulas

Ouro total do guia = soma dos prêmios = 34.500. Poções: 60 Rubras e 10 Cerúleas. Não há outra conta: o guia é uma lista fixa.

## Edge Cases

- **Inventário cheio**: o ouro entra, as poções não; a mensagem só cita o que entrou.
- **Morrer no passo 1 fora da vila**: morto não conta como "saiu da vila"; conta ao voltar vivo para fora.
- **Comando que falhou** (sem ouro, item que a classe não usa): resposta não começa com "OK", não conta.
- **Herói antigo / GM de nível alto**: ver regras 6 e 7.
- **Reconexão**: o passo vem do save; o servidor manda a linha do guia ao entrar no mundo.

## Dependencies

Progressão (nível), Combate (abates, skill), Itens e lojas (equipar, comprar, poções 2000 e 2002 do `ItemDatabase`),
salvamento (`SaveData` em `FileRepository.cs`, usado por todos os repositórios), HUD (`HudView`, `.hud-guide` em `Kezor.uss`).

## Tuning Knobs

- Textos, ordem, contagem e prêmios de cada passo: `GuideCatalog.Steps`.
- Último nível do guia: o maior `Count` entre os passos de nível (hoje 20); a regra 7 acompanha sozinha.
- Posição e tamanho do painel: `.hud-guide` em `Assets/Resources/UI/Kezor.uss`.

## Acceptance Criteria

Testes em `Assets/Tests/EditMode/GuideTests.cs`:

- `Progress_CountsOnlyTheSignalOfTheCurrentStep`, `Progress_LevelStep_ClosesWhenTheLevelIsReached_EvenSkippingLevels`.
- `NewHero_SeesTheFirstStepOnEnter`.
- `EveryClass_CanFinishTheWholeGuide_AndGetsEveryPrize` (as 7 classes, do passo 1 ao 10, pelos comandos de verdade).
- `HeroAlreadyPastTheGuide_DropsItSilently_WithoutPrizes`.
- `ClientView_ShowsTheStepTheServerSent_AndHidesItWhenDone`.
- `Save_KeepsTheStep_AndAnOldSaveWithoutTheGuideCountsAsDone`.

Visual: criar um herói novo e ver o painel "Guia 1/10" à direita, abaixo do mini-mapa (captura pendente no Unity de Alex).
