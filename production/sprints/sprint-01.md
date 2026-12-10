# Sprint 1 — 2026-12-01 to 2026-12-14

> Gerado em 2026-11-30 por Claude (`/sprint-plan new`, modo autônomo autorizado por Alex Lima). **PR-SPRINT**: CONCERNS (2026-11-30) — recomendações aplicadas; ver seção no fim.

## Sprint Goal
Fechar a Vertical Slice com veredito e pôr o `Realm` de pé com um canal, sem mudar o comportamento do jogo, enquanto os testes de itens travam o que a fatia mostrou.

## Goal Prerequisites
| Needed to show the goal | Status |
|-------------------------|--------|
| Commitar as mudanças atuais de Alex (`GameServer*.cs`, `Windows.cs`, slice) antes de mexer no Realm | ⚠️ Pendente (Alex) |
| Servidor fatia (`Tools/Iniciar-Servidor-Fatia.bat`) | ✅ Pronto |
| Um jogador novo para o playtest | ⚠️ Alex precisa marcar |

## Milestone Context
- Current Milestone: M1 — Fundação de um canal (`production/milestones/m1-fundacao-um-canal.md`)
- Milestone Deadline: 2027-02-22 (estimativa)
- Sprints Remaining: 6 (incluindo este)

## Capacity
- Total days: 8 dias de trabalho de Alex com Claude (suposição: dev solo, meio período; **Alex, corrija se for diferente**)
- Buffer (20%): 1,6 dia
- Available: 6,4 dias
- Planejado: Must 5,0 + Should 1,0 = 6,0 dias (Nice fica só como extra, fora da conta)

## Tasks

### Must Have (Critical Path)
| ID | Task | Agent/Owner | Est. Days | Dependencies | Acceptance Criteria |
|----|------|-------------|-----------|-------------|-------------------|
| C-0 | Commitar as mudanças atuais de Alex (`GameServer*.cs`, `Windows.cs`, `Items.cs`, fatia) — **dia 1, antes de tudo** | Alex Lima | 0,1 | — | `git status` limpo nos arquivos do servidor |
| VS-1 | Fechar a Vertical Slice: ~~brilho no herói, 2º cliente vê~~ (cancelado em 2026-12-10), playtest com jogador novo, veredito no REPORT — **semana 1; marcar o jogador novo já** | Alex Lima | 0,5 | Servidor fatia | `REPORT.md` com veredito; `prototypes/kezor-vertical-slice/` atualizado |
| I-006 | ~~[Brilho do refino visível no herói e para outros](../epics/itens-runas-forja/story-006-brilho-no-heroi.md) | Alex Lima | 0,3 | VS-1 (mesma sessão) | **Cancelada em 2026-12-10** (equipamento não aparece no corpo)~~ |
| I-007 | [Teste que trava o arrastar da runa](../epics/itens-runas-forja/story-007-teste-arrastar-runa.md) | Claude + Alex | 0,4 | — | ACs da story; `DropIntent` no Core ou num asmdef pequeno próprio, sem referenciar `Kezor.Client` nos testes |
| R-001 | [Realm mínimo: login e sessão única](../epics/realm-e-canais/story-001-realm-login-sessao-unica.md) | Claude + Alex | 0,7 | Commit das mudanças atuais | ACs da story |
| R-002 | [GameServer vira World e o host sobe o Realm](../epics/realm-e-canais/story-002-gameserver-iworld-realmhost.md) | Claude + Alex | 2,5 | R-001 | ACs da story; Play três vezes sem erro. Fazer em duas metades: (a) `IWorld` + `AUTH`→`LoginRequest` testado com `Pump()`; (b) threads do host + ciclo do editor. Plano B de (b): se o ciclo do editor travar, o `ServerBootstrap` continua no modo de hoje e só o host dedicado usa o `RealmHost` |
| I-001 | [Testes dos critérios do GDD que ainda faltam](../epics/itens-runas-forja/story-001-criterios-que-faltam-teste.md) | Claude | 0,5 | — | ACs da story. Teste novo que falhar vira story nova para o Sprint 2, não entra neste |

### Should Have
| ID | Task | Agent/Owner | Est. Days | Dependencies | Acceptance Criteria |
|----|------|-------------|-----------|-------------|-------------------|
| R-003 | [Teste da regra de campos](../epics/realm-e-canais/story-003-regra-de-campos.md) | Claude | 0,2 | R-002 | ACs da story |
| I-002 | [Custo da Forja escala com o nível de drop](../epics/itens-runas-forja/story-002-custo-por-nivel-de-drop.md) | Claude + Alex | 0,4 | R-002 (mexe em `GameServer.Commands.cs`) | ACs da story |
| I-003 | [Item vinculado: uma checagem só](../epics/itens-runas-forja/story-003-vinculado-checagem-unica.md) | Claude + Alex | 0,4 | R-002 (mexe nos partials do `GameServer`) | ACs da story |

### Nice to Have

*Só se sobrar tempo; fora da conta de capacidade (PR-SPRINT). Mexem em arquivos do `GameServer`: só depois do R-002.*

| ID | Task | Agent/Owner | Est. Days | Dependencies | Acceptance Criteria |
|----|------|-------------|-----------|-------------|-------------------|
| R-004 | [Anúncio do servidor para todos os canais](../epics/realm-e-canais/story-004-anuncio-do-servidor.md) | Claude + Alex | 0,6 | R-002 | ACs da story |
| I-005 | [Mudança de durabilidade chega ao cliente](../epics/itens-runas-forja/story-005-durabilidade-chega-ao-cliente.md) | Claude | 0,4 | — | ACs da story |

## Ordem

C-0 → VS-1/I-006 (semana 1) → R-001 → R-002a → R-002b → R-003 → I-001/I-007 (podem correr em paralelo desde o início, não tocam o `GameServer`) → I-003/I-002.

## Andamento

- 2026-11-30 (Claude, bloco autônomo): R-001, R-003, I-001, I-002, I-003 e I-007 implementados e passando no `dotnet test` do `Build/Tests` (244 testes). Estão **In Review**: falta Alex rodar o Test Runner do Unity e revisar.
- Extra (fora do sprint): Persistência 001 e 002 (contratos, repositório em memória e o `PersistenceWriter`; código novo, sem tocar no `GameServer`), In Review.
- Extra (fora do sprint, só teste): INV-001 Testes dos critérios de inventário e baú, In Review.
- Extra (fora do sprint, só teste): Classes 001 (21 casos) e Combate 001 (8 fórmulas), In Review. Nenhum bug achado.
- Extra (fora do sprint): Mapas 001 (testes de portal e passo na vila) e Persistência 003 (espera crescente, `pending/` e importação no boot), In Review. 305 testes passando no `dotnet test`.
- Extra (fora do sprint): Combate 002 (6 testes de servidor) e Mapas 003 (Invasão só para nível 20: código em `GameServer.cs`, `GameServer.Skills.cs` e `Monster.cs`, 5 testes), In Review. 316 testes passando.
- Extra (fora do sprint): Mapas 002 (Invasão e Fenda em horário fixo de Brasília: `IClock`, `EventSchedule` e `ScheduleCursor` do ADR-0013), In Review. 326 testes passando. A Invasão agora é toda hora cheia; para testar, `GM EVENT`.
- Extra (fora do sprint): Classes 002 (atributo Comando do Comandante: pontos, save, `@ME` e janela Personagem), In Review. 332 testes passando.
- Extra (fora do sprint): Persistência 004 (repositório JSON com transação: `.tmp`, `File.Replace` com 3 tentativas e volta do `.bak`), In Review, código novo sem mexer no `FileRepository.cs`. 339 testes passando.
- Extra (fora do sprint): Persistência 005 (SQLite/MySQL com transação e `schema_version` 2), In Review. 344 testes passando.
- Extra (fora do sprint): Itens 005 (durabilidade só manda o inventário ao cruzar 20% ou chegar a 0; antes mandava a cada golpe), In Review. 348 testes passando.
- Extra (fora do sprint): Inventário 004 (pilha que não cabe: completa as pilhas e o resto fica no chão, conferido no OpenMU), saiu de Blocked para In Review. 350 testes passando.
- Extra (fora do sprint): épico Login seguro e TLS ganhou 7 stories. Feitas: 001 (pin SPKI e `--gen-cert`), 002 (TLS no servidor dedicado, prazo e limite de handshake, linha limitada em bytes) e 004 (bloqueio por tentativas), In Review; 003 (cliente e sonda com TLS e pin) In Progress, falta o teste no player. O TLS ainda **não está ligado** no VPS (duas constantes, ver story 003). 389 testes passando.
- Extra (fora do sprint): épico Protocolo, tick e relógio (rede-protocolo-tick), as 9 stories In Review. Tick fixo de 30 Hz com `TickLoop` e snapshot a cada 3 ticks (10 Hz), ids únicos por World, relógio de parede e banimento em horário de Brasília, contratos do protocolo, e o snapshot novo que manda só o que mudou (`GameVersion` **0.19**: servidor e cliente têm de ser atualizados juntos). A 007 espera o teste de jogo do Alex na Unity.
- Extra (fora do sprint): épico Soak de 100 bots, 001 (programa `Build/Bots`) e 002 (tráfego no log de status e no comando `status`) In Review. Banda por jogador com 100 bots: praça 85,4 → 2,3 KB/s, combate 38,2 → 12,8 KB/s (meta 32). O login ainda trava o tick enquanto muitos entram (hash na thread do jogo): resolve com Login seguro 005, que depende do Realm. 0 ids fora de sincronia nos 100 clientes.
- Extra (fora do sprint): Persistência 006 (importação dos saves JSON numa transação: arquivo ruim não grava nada e o servidor não sobe, com o nome do arquivo no log), In Review.
- Extra (fora do sprint): Login seguro 005 parte 1 (`PasswordWorker`: hash de senha em threads próprias, com limites por sessão, IP e total), In Progress. Ainda não ligado ao jogo: a parte 2 precisa do R-002. 431 testes passando.
- 2026-12-01 (Claude): R-002 implementado, In Review. `GameServer` é um `IWorld`: AUTH, RESUME e REGISTER pedem a conta ao Realm e a sessão guarda as linhas seguintes (inclusive PING) até a resposta, respondendo na ordem. `RealmHost` sobe o Realm e o canal em threads próprias (Stop idempotente, Join de até 5 s); o servidor dedicado e o `ServerBootstrap` usam o host. 443 testes passando no `dotnet test`. Falta Alex: Test Runner do Unity e o Play três vezes no editor (AC-3).
- 2026-12-01 (Claude, bloco autônomo, fora do sprint): Login seguro 005 parte 2 (hash no `PasswordWorker` ligado ao jogo pelo Realm), 006 (código de volta do Realm, vale em qualquer canal) e 007 (KICK/BAN/MUTE/senha nova pelo Realm, aplicados no canal dono da conta; comando `PASS` e `resetpass` no console), e Realm e canais 004 (anúncio para todos os canais), 005 (`--channels` no servidor dedicado; o `servers.json` ainda **não** lista o Canal 2) e 006 (canal que cai salva os heróis e solta as contas; Realm que cai desliga tudo salvando). Todos In Review. 468 testes passando.
- 2026-12-01: soak com 2 canais × 100 bots ao mesmo tempo: 200/200 no mundo, PING p99 41 ms (antes 123–627), nenhum minuto com tick lento durante a entrada. Os bots agora tentam de novo quando o servidor responde "ocupado" (limite do worker de senha). Evidência em `production/qa/evidence/soak-baseline.md`.
- 2026-12-01 (fora do sprint): revisão do código novo achou duas corridas entre canais e corrigi: RESUME que toma a conta de outra conexão agora espera o canal antigo salvar, e BAN de conta offline trava a conta até gravar. Persistência 007 parte 1 (nome de herói único entre canais pelo Realm; autosave espalhado em fatias por tick), In Progress; a parte 2 (gravador) tem plano em `production/epics/persistencia/plano-story-007-parte-2.md`. 476 testes passando.
- 2026-12-01 (fora do sprint): Baú 002 (baú da conta com um dono por vez no Realm: lease que cai ao fechar, sair de perto, 120 s parado, voltar para a seleção ou sair; o cliente não muda) e Baú 003 (teste com o host de verdade, dois canais e TCP), In Review. 487 testes passando (5 ignorados).
- 2026-12-01 (fora do sprint): soak de 10 min em combate achou ticks de até 340 ms (A* refeito a cada tick e colisão lenta na vila); corrigido, p99 do primeiro minuto 171 → 9,6 ms. Persistência 009 ganhou a ferramenta de conservação (`--audit`, `--autosave`, bots no baú) e uma primeira medida: 6 quedas por kill -9 sem sumir nem duplicar nada. 495 testes passando.
- 2026-12-01 (fora do sprint): Persistência 009 AC-1 sem o gravador: herói e conta (baú) e os dois lados de uma troca ou da loja de jogador gravados numa transação do SQLite. Bots de troca (`--scenario troca`) e mais 8 quedas por kill -9 com trocas e baú juntos, resumo igual. 501 testes passando.
- 2026-12-01 (fora do sprint, tarde): Itens 004 (Forja sem estado parcial) em revisão, com um bug achado e corrigido (mochila cheia fazia as asas novas sumirem depois de cobrar). Cliente não trava mais com linha do servidor ilegível. Fuzz de comandos e de economia, soak misto de 10 min em 2 canais (0 caídos, 5 105 trocas), custo do autosave medido (abaixo de 1 ms sem o gravador), backup ligado conferido sob carga (Persistência 008 AC-2 e AC-4), scripts do soak no VPS. 510 testes passando.
- 2026-12-01 (fora do sprint, noite): Itens 006 com os dados conferidos por teste (o 2º cliente recebe cada faixa de brilho; falta a Unity), teste de que parar o host grava todos os canais, achado sobre falha do banco sem o gravador (anotado no plano da 007) e soak de 75 min com combate, troca, baú e loja juntos (0 caídos, memória estável). 519 testes passando.
- 2026-12-02 (Claude, bloco autônomo, fora do sprint): Persistência 007 parte 2 e 008 (o servidor lê e grava só pelo gravador; desligamento na ordem do ADR-0011; 10 quedas por kill -9 com o resumo igual) e o épico Guildas compartilhadas, stories 001 a 005 (guildas, convites, chat e guerra no Realm; ranking único; hora de entrada, herdeiro e limite de membros pelo nível do líder; cofre com depósito, saque e resgate do canal que cai; aliança e chat `/a`), todas In Review no PR #24. A medição de tick com 100 bots achou o login em massa travando até 2,9 s com o gravador (leitura esperando o cochilo da thread ociosa), corrigido. 581 testes passando. Falta Alex: Test Runner do Unity, captura da janela da guilda nova e o Play ×20 da Persistência 008.
- 2026-12-02 (Claude, bloco autônomo, fora do sprint): épico Cerco ao castelo, stories 005 (Fortaleza, mapas 5 e 105, portões, estátuas e torres; greybox), 008 (batalha com lados, selo de 30 s, inversão e Pedra da Vida), 007 (World 0 da batalha e trânsito entre canais pelo Realm; o servidor dedicado sobe o World 0), 010 (cliente: janela do Capitão, ícones de lado, placar e tela de trânsito) e 011 (carga 4×25: o tick p99 caiu de 240 para 5 ms depois de corrigir o A* até o portão e atrás dele), no PR #24. 650 testes passando. Falta Alex: aprovar o layout da Fortaleza, capturas no Unity (janela, placar, trânsito) e o quadro de 16,6 ms com 100 heróis.
- Desvio da ordem: I-002 e I-003 foram feitos antes do R-002. O R-002 espera o C-0 (commit das mudanças do Alex); as edições de I-002/I-003 em `GameServer*.cs` são de 1 linha cada, então não atrapalham o R-002.

## Carryover from Previous Sprint
| Task | Reason | New Estimate |
|------|--------|-------------|
| — | Primeiro sprint | — |

## Risks
| Risk | Probability | Impact | Mitigation |
|------|------------|--------|------------|
| R-002 maior que o previsto (toca `GameServer`, host e editor) | Média | Alto | Fatiar: primeiro o host dedicado, depois o `ServerBootstrap`; R-003/R-004 saem se apertar |
| Playtest com jogador novo não acontece | Média | Médio | Veredito da fatia com o que houver e a pendência anotada |
| Conflito com mudanças não commitadas | Média | Alto | Pré-requisito: commit antes do R-001 |

## Dependencies on External Factors
- Um jogador novo disponível para o playtest da fatia.
- Alex compila e roda os testes no PC dele (o ambiente do Claude não compila Unity).

## Definition of Done for this Sprint
- [ ] All Must Have tasks completed
- [ ] All tasks pass acceptance criteria
- [ ] QA plan exists (`production/qa/qa-plan-sprint-01-2026-12-01.md`, from `/qa-plan sprint`)
- [ ] All Logic/Integration stories have passing unit/integration tests
- [ ] Smoke check passed (`/smoke-check sprint`)
- [ ] QA sign-off report: APPROVED or APPROVED WITH CONDITIONS (`/team-qa sprint`)
- [ ] No S1 or S2 bugs in delivered features
- [ ] Design documents updated for any deviations
- [ ] Code reviewed and merged

## PR-SPRINT

**Veredito: CONCERNS** (producer, 2026-11-30). Recomendações aplicadas com a autorização de Alex Lima:

- R-002 subestimado: 1,5 → 2,5 dias, em duas metades, com plano B para o ciclo do editor.
- Carga acima da capacidade: R-004 e I-005 viraram extra, fora da conta.
- Pré-requisito sem dono: virou a tarefa C-0 (dia 1).
- Dependência escondida: I-002, I-003 e I-005 mexem nos partials do `GameServer`; só depois do R-002.
- VS-1 depende de um jogador de fora: semana 1, marcar já.
- I-007: `DropIntent` no Core ou num asmdef próprio, para o teste não puxar o assembly do cliente.
- I-001: teste que falhar vira story do Sprint 2.
