<!-- VERTICAL SLICE - NOT FOR PRODUCTION -->
<!-- Validation Question: ver abaixo -->
<!-- Date: 2026-11-30 -->

# Vertical Slice: "Primeiro brilho"

**Status**: aprovado por Alex Lima em 2026-11-30; fase 4 (implementar)
**Decisões de Alex (2026-11-30)**: sessão de 1 a 2 h; loop Vila → caça → Forja → brilho; herói começa preparado (nível 15, arma +6)

## Pergunta de validação

> Um jogador que nunca viu o Kezor, sem ajuda, sai da vila do Vale de Brasalume, caça até conseguir uma Runa do Eclipse
> e a aplica pela mochila para tentar levar a arma de +6 a +7 em **até 10 minutos**, e um segundo jogador conectado **vê** o
> brilho (ou a queda) na arma? E conseguimos deixar esse trecho com qualidade representativa em **até 10 dias de trabalho**?

As duas metades contam: experiência do jogador e viabilidade de produção.

## O ciclo (start → challenge → resolution)

1. **Start (≈1 min):** login, seleção, o herói (nível 15, arma +6 equipada, 3 poções) nasce na Fonte de Brasas.
   A tela precisa dizer, sem tutorial falado, que o objetivo é uma Runa do Eclipse (faixa de pergunta ou aviso de entrada).
2. **Challenge (≈4–6 min):** sair pelo portão, caçar Lobos (8) e Tecelãs (14) nos anéis do Vale, recolher drops até cair
   um Eclipse. Taxa de runa reforçada só no modo fatia (ver abaixo), alvo ≈20 abates.
3. **Resolution (≈1 min):** na mochila, selecionar o Eclipse, "Aplicar runa" e clicar na arma (runas até +9 não usam a Forja do Bram; ela é só para +10~+15):
   - sucesso (50%): arma +7, brilho `#bfe3ff` aparece para os dois jogadores;
   - falha (50%): a arma perde 1 nível (+6 → +5) e o jogador sente o risco (`RuneService`: falha tira 1 nível; +7 e +8 voltariam a +0).
   Em qualquer caso, o ciclo pode recomeçar.

## Sistemas exercitados

| Sistema | GDD | Já implementado? | Trabalho na fatia |
|---|---|---|---|
| 1, 3 Classes e vitais | classes-and-attributes, combat-and-skills | sim | nenhum |
| 2 Combate e skills | combat-and-skills | sim | sensação de golpe, números de dano |
| 11, 12 Drops e monstros | monsters-and-drops | sim | multiplicador de runa no modo fatia |
| 13 Mapa Vale, área segura | maps-and-events | sim | nenhum |
| 6 Runas e Forja | items-and-forge | sim | confirmação e feedback do resultado |
| 10 Inventário | inventory-and-vault | sim | +N visível no ícone (linha aberta da acessibilidade) |
| 24 Visual do herói, brilho | — (sem GDD) | sim | conferir brilho +7 visto por outro cliente |
| 22, 23 Rede e HUD | ADRs | sim | HUD conforme `design/ux/hud.md` no que a fatia usa |

Fora da fatia: grupo, eventos, guilda, troca, asas, sets, Forja +10, renascimento, outros mapas.

## Modo fatia (único código novo)

Sem valores fixos no código (regra do control manifest): tudo em `ServerOptions`, ligado por um preset.
- `RuneDropRate` (novo, padrão 1): multiplica `Drops.RuneChancePerMil`. Fatia: 10 (≈0,5% → ≈5% de Eclipse por abate).
- `SliceStart` (novo, padrão desligado): personagem criado com nível 15, pontos distribuídos pelo padrão da classe,
  arma da classe +6 equipada e 3 poções.
- Preset ligado só por argumento de linha de comando ou arquivo de config do servidor, nunca no build normal.
- Testes EditMode para os dois (padrão = comportamento atual; fatia = valores acima).

## Qualidade de arte e áudio

Representativa onde já existe (modelos, Vale, sons). Brilho +7 deve ser legível nos dois clientes. Sem asset novo.

## Critérios de sucesso (mensuráveis)

- [ ] Testador sem orientação completa o ciclo em ≤ 10 min (cronometrado).
- [ ] Nos primeiros 2 min o testador sabe que precisa de um Eclipse (pergunta direta depois).
- [ ] O 2º cliente vê o brilho +7 (ou a queda de nível) em até 1 s após o resultado.
- [ ] Nenhum bug que impeça o ciclo.
- [ ] O testador descreve o momento da Forja como tenso ou recompensador sem ser induzido (fantasia do pilar 2).
- [ ] Velocidade: dias reais gastos registrados no REPORT.md.

## Limite de tempo

10 dias de trabalho. Checagem no dia 3: se o ciclo não estiver jogável, parar e reavaliar o escopo.

## Playtest

Alex é dev solo: 1 sessão com alguém que nunca jogou (amigo ou gravação OBS), pensando em voz alta, + 1 "passada silenciosa"
do próprio Alex depois de 2–3 dias sem mexer. Relatório em `production/qa/playtests/`.

## Pendências descobertas

- `game-concept.md` cita "Bosque Cinzento", mas o mapa inicial nos GDDs é o Vale de Brasalume. Alinhar o nome.

## Correções

- 2026-11-30: o plano mandava levar o Eclipse ao Ferreiro Bram. Erro do plano (Claude): runas simples se aplicam pela mochila; a Forja só faz +10~+15. Objetivo no jogo e texto da Forja corrigidos. Primeiro playtest de Alex: Eclipse em ~2 min.
