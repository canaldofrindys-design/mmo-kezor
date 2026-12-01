<!-- VERTICAL SLICE - NOT FOR PRODUCTION -->
<!-- Validation Question: ver abaixo -->
<!-- Date: 2026-11-30 -->

# Vertical Slice Report: Kezor — "Primeiro brilho"

> **Date**: 2026-11-30 (relatório parcial, dia 1)
> **Slice Duration**: 1 dia até agora (limite do plano: 10 dias)
> **Target Scope**: 3–5 minutos de jogo contínuo (plano: até 10 min com o herói preparado)
> **Source GDD**: design/gdd/game-concept.md · plano: `prototypes/kezor-vertical-slice/PLAN.md`

---

## Validation Question

> Um jogador que nunca viu o Kezor, sem ajuda, sai da vila do Vale de Brasalume, caça até conseguir uma Runa do Eclipse
> e a aplica pela mochila para tentar levar a arma de +6 a +7 em até 10 minutos, e um segundo jogador conectado vê o
> brilho (ou a queda)? E conseguimos deixar esse trecho com qualidade representativa em até 10 dias de trabalho?

---

## Scope Built

**Systems included:** classes e vitais (1, 3), combate (2), drops e monstros (11, 12), Vale e área segura (13),
runas (6), inventário (10), visual do herói e brilho (24), rede e HUD (22, 23). Todos já existiam; a fatia só adicionou
o modo fatia e corrigiu o que o teste expôs.

**Art/audio quality level:** Representative (arte e sons existentes, nada novo).

**Shortcuts taken deliberately:**
- Herói começa preparado (nível 15, arma +6, couro completo), decidido por Alex em 2026-11-30.
- Runa reforçada só no modo fatia (`ServerOptions.RuneDropRate`: ×10 no dia 1, **×5 desde 2026-11-30** por recomendação aplicada, Eclipse em ~40 abates ≈ 4 min), ligado por `Tools/Iniciar-Servidor-Fatia.bat`
  (`KEZOR_SLICE=1` / `--slice`) ou pelo checkbox do servidor dedicado.

**Desvio do skill:** o código da fatia ficou no código do jogo (`Assets/Scripts`), atrás de opções desligadas por padrão,
e não em `prototypes/`. Motivo: o jogo já existe e a fatia valida o loop real, não um protótipo. Os arquivos levam o cabeçalho
"VERTICAL SLICE - NOT FOR PRODUCTION". Antes da Production, decidir se o modo fatia fica como ferramenta de teste ou sai.

**What was cut from original scope:** a volta ao Ferreiro Bram (ver Lessons Learned). Nada mais.

---

## Build Velocity Log

| Day | Completed |
|-----|-----------|
| Day 1 (2026-11-30) | Modo fatia: `RuneDropRate`, `SliceStart`, `GameServer.Slice.cs`, `Drops.Roll(runeRate)`, opção no servidor do PC, no dedicado e no headless, atalho `.bat`, menu do editor, 5 testes EditMode. Ajustes do playtest: couro completo para o herói da fatia (morte no Vale), aviso de objetivo ao entrar, nomes clicáveis dos NPCs no mapa (M) com andar até o NPC, mensagem da Forja para runas simples, **arrastar runa sobre o item aplica a runa** (o fluxo antigo era inutilizável). Também: correção do arredondamento de vida/mana (`MaxHp`/`MaxMp`). |

**Total elapsed:** 1 dia para o loop completo jogável.
**Velocity estimate:** com sistemas já implementados, ~1 dia por loop de jogo validado de ponta a ponta, sendo metade
correção de atrito que só aparece jogando. Usar com cuidado: a amostra é de 1 dia e o desenvolvedor estava junto.

---

## Playtest Results

| Attribute | Value |
|-----------|-------|
| Total sessions | 1 (com várias tentativas no mesmo dia) |
| Internal testers | 1 (Alex Lima, o desenvolvedor) |
| External testers | 0 |
| Avg session length | não medido de ponta a ponta |
| Tempo até o Eclipse cair | ~2 min (meta do plano: ≈4–6 min) |

---

## Observations

**Where the tester succeeded without guidance:**
- Caçar e conseguir o Eclipse: ~2 min.
- Arrastar o Eclipse sobre a arma, depois da correção: +7, +8 e +9 seguidos (3 sucessos, ~12,5% de chance).

**Where the tester was confused or stuck:**
- Morreu no Vale com o primeiro herói da fatia (só armadura e botas). Corrigido com couro completo.
- Ferreiro Bram difícil de achar. Corrigido com nomes clicáveis no mapa (M). Mas a ida ao Bram era um **erro do plano**
  (Claude), não do jogo: runas até +9 se aplicam pela mochila.
- "Combinação inválida" ao pôr o Eclipse na Forja, consequência do mesmo erro. A Forja agora explica.
- **Aplicar a runa era impossível**: clicar pegava a runa no cursor, soltar na arma dava "não cabe aí" e o botão "Aplicar runa"
  ficava embaixo da runa presa. Bug real e anterior à fatia; corrigido (soltar runa sobre equipamento da mochila aplica).

**Emotional reactions observed:** não perguntado ainda (debrief da fase 5 pendente).

---

## Metrics

| Metric | Target | Actual |
|--------|--------|--------|
| Tempo até o objetivo ficar claro | ≤ 2 min | não medido com jogador novo |
| Ciclo completo | ≤ 10 min | parece caber (Eclipse em ~2 min); não cronometrado de ponta a ponta |
| Critical fun blockers found | 0 | 1 achado e corrigido (runa não aplicava) |
| Pipeline blockers found | 0 | 1 (o login só lista o servidor externo; o modo fatia precisou ir no servidor headless) |
| Architecture surprises | 0 | 1 (opção "Servidor deste PC" não existe mais na lista; o host do editor não é usado pelo login) |

**Feel assessment:** não avaliado. Falta perguntar se o momento da runa passa tensão. Observação de design: com runa ×10,
3 Eclipses vieram rápido e a tensão do risco pode sumir. **Aplicado: ×5.**

---

## Recommendation: NOT ASSESSED

O loop é jogável de ponta a ponta e a metade de viabilidade parece boa (1 dia). A metade de experiência não foi validada:
quem jogou foi o próprio desenvolvedor, com orientação, e o debrief não foi feito. Ainda faltam o brilho +7/+9 visível
no herói, o 2º cliente vendo o brilho e uma sessão com alguém que nunca jogou.

**Creative Director review (CD-PLAYTEST):** não rodado — a fatia ainda não foi jogada sem orientação.

---

## If Not Assessed

**Next step:**
1. Alex reinicia `Tools/Iniciar-Servidor-Fatia.bat` (pega o novo aviso de objetivo e o texto da Forja) e confere o brilho +9.
2. Abrir um 2º cliente com outra conta e olhar o herói (critério "2º cliente vê o brilho").
3. Uma sessão com alguém que nunca jogou, cronometrada, pensando em voz alta, sem ajuda.
4. Responder o debrief da fase 5 e re-rodar `/vertical-slice` (retoma de `production/session-state/active.md`).

---

## Lessons Learned

- **Suposição quebrada:** que o fluxo de runa funcionava. Os testes EditMode cobrem a regra (`RuneService`), mas não a
  interação de arrastar; o bug só apareceu jogando. Sugestão: um teste de PlayMode ou uma checklist manual para cada fluxo
  de inventário.
- **Surpresa no pipeline:** o modo fatia teve de ir no servidor headless porque o login só usa a lista oficial.
- **Erro do plano:** o plano mandava levar o Eclipse ao Bram sem conferir o GDD (`items-and-forge.md`: Forja é +10~+15).
  Próxima vez, conferir cada passo do loop no código antes de escrever o objetivo.
- **Escopo, se fosse refazer:** o loop real é mais curto (caçar → aplicar na mochila). A volta à vila só entra quando a
  fatia testar a Forja +10.
