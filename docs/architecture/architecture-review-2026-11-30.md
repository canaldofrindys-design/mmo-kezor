## Architecture Review Report
Date: 2026-11-30
Mode: full
Workflow: full
Engine: Unity 6.6 (6000.6.7f1), URP 17.6; servidor dedicado .NET 8
GDDs Reviewed: 11 (mais systems-index.md e game-concept.md para os requisitos de plataforma)
ADRs Reviewed: 17

Reviewed-Content-Hash: docs/architecture/adr-0001-core-sem-unityengine.md 65be77aff30ac2024208074fa02451dde6bd505d
Reviewed-Content-Hash: docs/architecture/adr-0002-servidor-autoritativo.md 32928ad4c64a8769ad29a0ce0fa0b76ec107a90c
Reviewed-Content-Hash: docs/architecture/adr-0003-servidor-thread-unica.md e0af88be4c3a1da52752c98a322e1ab7401756cd
Reviewed-Content-Hash: docs/architecture/adr-0004-protocolo-texto.md 795ee6d5d0ac414a3b712a44be771ff775f898a2
Reviewed-Content-Hash: docs/architecture/adr-0005-persistencia-sql-server.md 603ea888ee12e8cdfa31e4263501b059864dcb27
Reviewed-Content-Hash: docs/architecture/adr-0006-somente-multiplayer.md 8291ddedd2f1ea9c64e1241288543f6a6ee5b91f
Reviewed-Content-Hash: docs/architecture/adr-0007-render-urp-shader-unico.md c81292360b0c0bc73269ee6161b6ef4fb916cd72
Reviewed-Content-Hash: docs/architecture/adr-0008-input-manager-antigo.md 98fecb5ad0c6079e5f4ba80d5ecb51f007e0fe0b
Reviewed-Content-Hash: docs/architecture/adr-0009-ui-toolkit.md c640088acc6c1bcf3dd4757aac1d99be019da1f1
Reviewed-Content-Hash: docs/architecture/adr-0010-realm-e-canais.md 94fd115d36d70ad2fbf69a5f1416397e28c6bbc1
Reviewed-Content-Hash: docs/architecture/adr-0011-persistencia-sqlite-mysql.md 5fb6e9a404dded885744655a960756a0d494fd88
Reviewed-Content-Hash: docs/architecture/adr-0012-contas-login-seguranca.md 5e8bc8daddbf9918acd6b89759f1bb4d954e5202
Reviewed-Content-Hash: docs/architecture/adr-0013-relogio-e-agenda.md ac29e12aad1f660122def62a7dd5b6da3cd43e7b
Reviewed-Content-Hash: docs/architecture/adr-0014-orcamento-tick-e-banda.md 116df3e1bb146d55888a5b4b94a797f9c6ed84c7
Reviewed-Content-Hash: docs/architecture/adr-0015-instancia-do-cerco.md 1eacb3d335f31639e92cd59ad9910179573739cc
Reviewed-Content-Hash: docs/architecture/adr-0016-guildas-compartilhadas.md 332153540d8c7928d0da74d4691c5504dc20e38a
Reviewed-Content-Hash: docs/architecture/adr-0017-hud-e-janelas.md 5e522f91ca493d456c846bdf827b7b3a25177062
Reviewed-Content-Hash: design/gdd/castle-siege.md aaa69b0bc70461fd5f0328d4feecc262e81acc87
Reviewed-Content-Hash: design/gdd/classes-and-attributes.md aacdec30bd45b269b2d119ba2efa5c8ac219b886
Reviewed-Content-Hash: design/gdd/combat-and-skills.md 153914bbcaaf707b74e7bff4b0687be61c43a5f1
Reviewed-Content-Hash: design/gdd/game-concept.md 5627bf219c71edfec3fdc93d81cde315c4082460
Reviewed-Content-Hash: design/gdd/gdd-cross-review-2026-11-29.md 0e55e6327c4ca475a6876d96751a39fc486938d2
Reviewed-Content-Hash: design/gdd/gdd-cross-review-2026-11-29b.md 49902ee93ce0ea3f255f01ad17a3e491f4069bc3
Reviewed-Content-Hash: design/gdd/gdd-cross-review-2026-11-29c.md 208afd9ae0491ca478a558a2e14858d69298edbc
Reviewed-Content-Hash: design/gdd/gdd-cross-review-2026-11-29d.md 5e6739c5e189a6bcdcc87e3f6a23da1eb167e1a1
Reviewed-Content-Hash: design/gdd/gdd-cross-review-2026-11-29e.md ede4d3bbe669deef5cb5afcfb5d4a894c59e4ee2
Reviewed-Content-Hash: design/gdd/guilds-and-war.md 2c4e28e856f490cce90327afb4c314c134469a08
Reviewed-Content-Hash: design/gdd/inventory-and-vault.md 65de25707b54af5086a55d7bde9c4edb694ef86a
Reviewed-Content-Hash: design/gdd/items-and-forge.md 81ccd89da421c5f744d6d09d1eef2547869fac9b
Reviewed-Content-Hash: design/gdd/maps-and-events.md d61d1fe6f8e1b3dd79abfd98166e6d36c4a32acd
Reviewed-Content-Hash: design/gdd/monsters-and-drops.md fdfabe3962948fa8a6db586a063bdb4791e4629b
Reviewed-Content-Hash: design/gdd/party-and-pk.md ab73d9ad22c58d2f26e8c2991bd242b032356ac9
Reviewed-Content-Hash: design/gdd/progression.md 909f855170946ef541ff8e8ccc2d093aeee5f920
Reviewed-Content-Hash: design/gdd/social-economy.md eef2288e4fc37fb20b6f4a335843ce8b361769c5
Reviewed-Content-Hash: design/gdd/systems-index.md 68ca2de83ce320a94e7e9a50602d7ce7f36db104
Reviewed-Content-Hash: docs/architecture/tr-registry.yaml ca46f93c1dddbb0dfe5792ad46838cecaa1faeee
Reviewed-Content-Hash: docs/architecture/architecture.md 661fe8e345177251f2b93d1a97b9a5520222935f
Reviewed-Content-Hash: docs/engine-reference/unity/PLUGINS.md 8d99063a63269d629be11e9e00e9f460188b689a
Reviewed-Content-Hash: docs/engine-reference/unity/VERSION.md b3bdb935aef84479e427d2cd831ea2b9858a0956
Reviewed-Content-Hash: docs/engine-reference/unity/breaking-changes.md 584bc9524e262d9dc8c5bfd7bee79443c9370150
Reviewed-Content-Hash: docs/engine-reference/unity/current-best-practices.md c955bab9eaf740bb0a8a24b5f209c62256ea66c9
Reviewed-Content-Hash: docs/engine-reference/unity/deprecated-apis.md 58bfa832ba4b388c6ca99c1f82d9e20178d2a3f9
Reviewed-Content-Hash: docs/engine-reference/unity/modules/animation.md e0601eeba72565d71e1dd2a8bb267eb966d10a5f
Reviewed-Content-Hash: docs/engine-reference/unity/modules/audio.md 56c04c15cb9a356b87a27df5d0fcf67f18db9302
Reviewed-Content-Hash: docs/engine-reference/unity/modules/input.md 1b64a2381167d17c1b796d4d5f93a7e1fcc651e6
Reviewed-Content-Hash: docs/engine-reference/unity/modules/navigation.md 484a867a2fe1acf86b2071f7950b10afaab8ffab
Reviewed-Content-Hash: docs/engine-reference/unity/modules/networking.md ab0ada43362406731784044326eed68fd25aa3b1
Reviewed-Content-Hash: docs/engine-reference/unity/modules/physics.md 191e8d8d502363a99e80670942d251ef819a3976
Reviewed-Content-Hash: docs/engine-reference/unity/modules/rendering.md 292081320361b18c12715f7ed11dae2a38ba5f2d
Reviewed-Content-Hash: docs/engine-reference/unity/modules/ui.md 87de2ff30ce1c8d9499b6bcf084947201852e6ab
Reviewed-Content-Hash: project.yaml f7f0562736cac72115adf0df547ece874acde9d1
Reviewed-Content-Hash: .claude/docs/technical-preferences.md 4c118f29f7a00dc7ed38b8023419ff005d204409
Reviewed-Content-Hash: .claude/skills/architecture-review/SKILL.md 8c1dd9d6f27f396e3b769b939de27d780d7c486a
Reviewed-Content-Hash: .claude/skills/architecture-review/references/1-load.md 9a65759ebdbb2cb1f9744775bfed18cb25e76347
Reviewed-Content-Hash: .claude/skills/architecture-review/references/2-extract-requirements.md d08ea0b0e9ab9760b0d8bfe0cd9115f0bc40f8e2
Reviewed-Content-Hash: .claude/skills/architecture-review/references/3-traceability.md bb7b6b65c5e5e5b8869fa692413aa831615dede7
Reviewed-Content-Hash: .claude/skills/architecture-review/references/4-conflicts.md 0d30f8173b23248a32523a365b606dd1ce9642ab
Reviewed-Content-Hash: .claude/skills/architecture-review/references/5-engine.md 9a0de3ccca214e473e9433450462e0c6e57f9de2
Reviewed-Content-Hash: .claude/skills/architecture-review/references/6-document-coverage.md dcce78482ec2ce60048989b6f9d1f797dd0a9a0e
Reviewed-Content-Hash: .claude/skills/architecture-review/references/7-report.md a43e17378df952791974dab5f10d7a98c16156fe
Reviewed-Content-Hash: .claude/skills/architecture-review/references/8-write.md bf6d8946fc7b9e19eda7f65503a5c8f593a0d2b1
Reviewed-Content-Hash: .claude/skills/architecture-review/references/9-handoff.md ade419da14b200ae3bc8d00ed3f2c04707a6275b
Reviewed-Content-Hash: .claude/skills/architecture-review/references/lens-engine.md d7770f2737d185cf51a338aaf550fa01b773fb07
(docs/consistency-failures.md: not stamped, no such file)

> Rodada feita em partes, na mesma sessão do Technical Setup, porque o `/architecture-review` inteiro não coube na janela de contexto
> do Alex. A extração dos requisitos foi dividida em três leituras de GDD e conferida contra a base provisória da `architecture.md`.
> Freshness check: `RECEIPT: NONE` (não havia relatório anterior). Os 4 cross-reviews de GDD e a pasta `reviews/` não são GDDs de sistema e ficaram fora da contagem.

---

### Traceability Summary
Total requirements: 97 (58 da base provisória, mantidos com o mesmo id, e 39 novos)
✅ Covered (ADR Accepted): 0
🟡 Covered (Proposed ou Reverse-Documented): 89
⚠️ Partial: 7
❌ Gaps: 1

Nenhum ADR está Accepted: os ADR-0001 a 0009 são Reverse-Documented e os ADR-0010 a 0017 (e a revisão do ADR-0007) estão Proposed.
Por isso nenhum requisito conta como ✅, e o veredito fica no máximo em CONCERNS até os aceites.

### Traceability Matrix
| Requirement ID | GDD | Sistema | Requisito | ADR Coverage | Status |
|---|---|---|---|---|---|
| TR-classes-001 | classes-and-attributes | Classes | 7 classes com definição estática (ClassDefinition: atributos iniciais, pontos por nível, constantes, alcance, movimento) lida por servidor e cliente | ADR-0001, ADR-0002, ADR-0003 | 🟡 |
| TR-classes-002 | classes-and-attributes | Classes | Vida, mana, AG e SD recalculados (truncados) a partir de atributos, nível, itens e Ascensão; não salvos | ADR-0001, ADR-0002, ADR-0003 | 🟡 |
| TR-classes-003 | classes-and-attributes | Classes | Classe, atributos (incluindo o Comando do Comandante) e pontos livres persistem no personagem | ADR-0011 | 🟡 |
| TR-classes-004 | classes-and-attributes | Classes | Distribuição de pontos só pelo servidor (comando validado); não existe comando para tirar pontos | ADR-0002, ADR-0004 | 🟡 |
| TR-classes-005 | classes-and-attributes | Classes | 5º atributo Comando só para o Comandante (inicial 25, máx. 32 767, volta a 25 no renascimento) no modelo, no comando de pontos e na janela Personagem | ADR-0001, ADR-0002, ADR-0003, ADR-0011 | 🟡 |
| TR-classes-006 | classes-and-attributes | Vitais | Ticks de vitais no servidor: mana e AG a cada 3 s; SD 10%/s só na área segura após 6 s sem apanhar; fim de combate após 5 s | ADR-0001, ADR-0002, ADR-0003 | 🟡 |
| TR-classes-007 | classes-and-attributes | Classes | Status de combate em camadas (atributos, itens, conjunto, asas, mascote, Ascensão, buffs), recalculados quando uma camada muda | ADR-0001, ADR-0002, ADR-0003 | 🟡 |
| TR-combat-001 | combat-and-skills | Combate | Resolução de golpe no servidor (acerto TA/TD, dano físico/mágico/híbrido, crítico, excelente, defesa, absorção, SD) com RNG só do servidor (IRandom) | ADR-0001, ADR-0002, ADR-0003 | 🟡 |
| TR-combat-002 | combat-and-skills | Combate | Catálogo de skills (48 + ataque básico) com custo de mana/AG, recarga, alcance, área, buffs, DoT, lentidão, invocação | ADR-0001, ADR-0002, ADR-0003 | 🟡 |
| TR-combat-003 | combat-and-skills | Combate | HitType numerado no protocolo; valores novos sempre no fim | ADR-0004 | 🟡 |
| TR-combat-004 | combat-and-skills | Combate | Skills aprendidas e atalhos (1–0, QWER) persistem; buffs e vitais não | ADR-0011 | 🟡 |
| TR-combat-005 | combat-and-skills | Combate | Permissão de ataque herói × herói vem da regra única (party-and-pk §3.4); skill em área passa alvo por alvo, com o redutor do cerco | ADR-0001, ADR-0002, ADR-0003, ADR-0015 | 🟡 |
| TR-combat-006 | combat-and-skills | Combate | Estruturas do cerco como alvos sem esquiva (TD = defesa) | ADR-0015 | 🟡 |
| TR-combat-007 | combat-and-skills | Combate | Estado temporal por herói no servidor: intervalo de golpe max(0,2; 0,8·50/(50+vel)), recargas, janela de combo de 3 s, Fluxo de Brasa e fila de skills | ADR-0001, ADR-0002, ADR-0003, ADR-0014 | ⚠️ |
| TR-combat-008 | combat-and-skills | Combate | Ecos da Invocadora como entidades aliadas do servidor (A*, até 2, 30 s), sem ser alvo, escalando com o Power de quem invocou; abate e DoT creditados a ela | ADR-0001, ADR-0002, ADR-0003 | 🟡 |
| TR-combat-009 | combat-and-skills | Combate | Auras e buffs de grupo por raio, um de cada tipo, o maior vence, sem somar | ADR-0001, ADR-0002, ADR-0003 | 🟡 |
| TR-combat-010 | combat-and-skills | Combate | VFX de skill no cliente (SkillVfx, shader Kezor/Fx) disparados pelo id da skill e pelo HitType recebidos | ADR-0007 | 🟡 |
| TR-progression-001 | progression | Progressão | Curva de experiência até 400, renascimento até 50, experiência parada no 400 antes do R = 50 | ADR-0001, ADR-0002, ADR-0003 | 🟡 |
| TR-progression-002 | progression | Progressão | Árvore da Ascensão (3 ramos × 15 nós, ranks, 200 níveis, custo de reset) liberada no 400 com R = 50, permanente ao renascer, bônus aplicados no combate | ADR-0001, ADR-0002, ADR-0003 | 🟡 |
| TR-progression-003 | progression | Progressão | Nível, experiência, renascimentos, pontos e Ascensão persistem | ADR-0011 | 🟡 |
| TR-progression-004 | progression | Progressão | Taxa de experiência configurável por servidor (ExperienceRate, 1x padrão) | ADR-0001, ADR-0002, ADR-0003 | 🟡 |
| TR-progression-005 | progression | Progressão | Personagem antigo carrega sob regras novas: tabela nova vale dali em diante, Ascensão antiga guardada sem ganho até R = 50 (save com versão) | ADR-0011 | ⚠️ |
| TR-progression-006 | progression | Progressão | Experiência em inteiro de 64 bits no Core, no protocolo e no save | ADR-0001, ADR-0002, ADR-0003, ADR-0004, ADR-0011 | 🟡 |
| TR-items-001 | items-and-forge | Itens | Banco de itens estático (ItemDatabase) com tipo, slot, base, requisitos, durabilidade, nível de drop, classes, tamanho, tier, bônus de asas | ADR-0001, ADR-0002, ADR-0003 | 🟡 |
| TR-items-002 | items-and-forge | Itens | Instância de item com nível 0–15, Sorte, Skill, opção 0–7, até 2 Ascendentes sem repetir, durabilidade, quantidade e vinculado (Bound) | ADR-0001, ADR-0002, ADR-0003 | 🟡 |
| TR-items-003 | items-and-forge | Forja | Receitas da Forja (refino +10~+15, Vórtice, asas, asas de classe, Pedra da Vida) só na vila, chance e custo no servidor, sorteio no servidor; prévia sem efeito | ADR-0001, ADR-0002, ADR-0003 | 🟡 |
| TR-items-004 | items-and-forge | Forja | Resultado da Forja e débito de ouro e itens acontecem juntos (sem estado parcial) | ADR-0002, ADR-0011 | 🟡 |
| TR-items-005 | items-and-forge | Itens | Todos os campos do item persistem na mochila, equipamento ou baú | ADR-0011 | 🟡 |
| TR-items-006 | items-and-forge | Itens | Brilho de refino e aura de Ascendente desenhados pelo cliente a partir dos campos do item | ADR-0007 | 🟡 |
| TR-items-007 | items-and-forge | Runas | Runas (Aurora, Eclipse, Vital) aplicadas com sorteio do servidor; fora da faixa ou no máximo, recusa sem consumir | ADR-0001, ADR-0002, ADR-0003 | 🟡 |
| TR-items-008 | items-and-forge | Itens | Status efetivo do item calculado dos campos e não salvo; durabilidade < 20% corta pela metade e 0 anula, e a mudança chega ao cliente | ADR-0001, ADR-0002, ADR-0003 | 🟡 |
| TR-items-009 | items-and-forge | Itens | Item vinculado recusado em baú, troca, loja pessoal e queda do PK, por uma checagem única | ADR-0001, ADR-0002, ADR-0003 | 🟡 |
| TR-monsters-001 | monsters-and-drops | Monstros | Monstros com máquina de estados (Parado, Vagando, Perseguindo, Voltando), coleira de 16 u e aggro; ao voltar, enche a vida e zera o dano | ADR-0001, ADR-0002, ADR-0003 | 🟡 |
| TR-monsters-002 | monsters-and-drops | Monstros | A* sobre a grade de bloqueio do mapa, com área segura proibida | ADR-0001, ADR-0002, ADR-0003 | 🟡 |
| TR-monsters-003 | monsters-and-drops | Monstros | Dano por herói guardado no monstro (TopDamager) para dono do drop e placares; se o maior saiu, vale o último golpe | ADR-0001, ADR-0002, ADR-0003 | 🟡 |
| TR-monsters-004 | monsters-and-drops | Drops | Tabela de drops por dados e trocável (chances provisórias): itens, runas, poções, joias, ouro, garantidos de chefe e drops do cerco | ADR-0001, ADR-0002, ADR-0003 | 🟡 |
| TR-monsters-005 | monsters-and-drops | Drops | Item no chão reservado ao dono e ao grupo por 30 s, some aos 90 s | ADR-0001, ADR-0002, ADR-0003 | 🟡 |
| TR-monsters-006 | monsters-and-drops | Monstros | Nada de monstro ou chão persiste; tudo é recriado quando o servidor sobe | ADR-0011 | 🟡 |
| TR-monsters-007 | monsters-and-drops | Drops | DropSystem com RNG injetável e semente fixa para testes EditMode determinísticos | ADR-0001, ADR-0002 | 🟡 |
| TR-monsters-008 | monsters-and-drops | Monstros | Eventos de morte e recompensa (@EV DIE, GOLD, EXP) do servidor para o cliente | ADR-0004 | 🟡 |
| TR-maps-001 | maps-and-events | Mapas | MapDefinition com obstáculos, bloqueio, área segura, portais, spawns e renascer, igual no servidor e no cliente | ADR-0001, ADR-0002, ADR-0003 | 🟡 |
| TR-maps-002 | maps-and-events | Mapas | Uma Transfer para portal, /warp e morte (desmonta, limpa caminho, espera de 2 s, solta aggro); /warp confere nível, custo, 5 s após ataque, PK, e recusa o mapa 5 | ADR-0001, ADR-0002, ADR-0003 | 🟡 |
| TR-maps-003 | maps-and-events | Mapas | AOI de 60 m: o cliente só recebe o que está perto | ADR-0004, ADR-0014 | 🟡 |
| TR-maps-004 | maps-and-events | Eventos | Agenda por horário fixo (fuso de Brasília), aviso 30 s antes, sem Invasão no sábado 21:00, horário perdido não roda, testável com relógio falso | ADR-0013 | 🟡 |
| TR-maps-005 | maps-and-events | Eventos | Placar de dano da Fenda (só online) e prêmio no inventário ou no chão (120/300 s) | ADR-0013 | 🟡 |
| TR-maps-006 | maps-and-events | Mapas | Posição salva com LayoutVersion; posição dentro de parede vai para o ponto livre mais próximo | ADR-0011 | 🟡 |
| TR-maps-007 | maps-and-events | Mapas | Posição de login conforme o mapa salvo, a hora e o acesso (mapa 5 → Fonte de Brasas); a instância some se o servidor reiniciar | ADR-0015 | 🟡 |
| TR-maps-008 | maps-and-events | Eventos | Anúncio do servidor para todos os mapas e canais (evento, vitória, abate PvP) | ADR-0010 | ⚠️ |
| TR-maps-009 | maps-and-events | Mapas | Velocidade a pé limitada a 2,2 m/s na área segura pelo servidor; o cliente prevê o mesmo teto | ADR-0002 | ⚠️ |
| TR-inventory-001 | inventory-and-vault | Inventário | Grade 8 × 8 por herói, item pela casa do canto, retangular sem rotação, pilhas, mover e trocar entre itens do mesmo tamanho | ADR-0001, ADR-0002, ADR-0003 | 🟡 |
| TR-inventory-002 | inventory-and-vault | Baú | Baú 8 × 15 e até 2 000 000 000 de ouro por conta, compartilhado pelos personagens | ADR-0010 | 🟡 |
| TR-inventory-003 | inventory-and-vault | Baú | Uma sessão por conta em todo o servidor (todos os canais) | ADR-0010, ADR-0012 | 🟡 |
| TR-inventory-004 | inventory-and-vault | Inventário | CanReceive simula a entrada, já tirando o que sai, antes de troca e compra | ADR-0001, ADR-0002, ADR-0003 | 🟡 |
| TR-inventory-005 | inventory-and-vault | Inventário | Versão da grade; o servidor reenvia a grade quando a versão muda | ADR-0004, ADR-0017 | 🟡 |
| TR-inventory-006 | inventory-and-vault | Baú | Mochila salva com o personagem e baú com a conta, sem perder item entre as duas gravações | ADR-0010, ADR-0011 | 🟡 |
| TR-inventory-007 | inventory-and-vault | Inventário | Toda operação de mochila e baú é um comando (IMOVE, VPUT, VTAKE, VGOLDIN…) com OK/ERR; o cliente só mostra | ADR-0002, ADR-0004 | 🟡 |
| TR-inventory-008 | inventory-and-vault | Baú | Sessão do baú presa à distância da NPC (6,5 m), conferida a cada tick; o servidor fecha e avisa (@VAULT CLOSE) | ADR-0010 | 🟡 |
| TR-party-001 | party-and-pk | Grupo | Grupo até 5; experiência para vivos no mesmo mapa a até 25 m, TopDamager sempre recebe, média de nível, bônus por 3+ classes, divisão por nível; convite de 30 s | ADR-0001, ADR-0002, ADR-0003 | 🟡 |
| TR-party-002 | party-and-pk | PK | Regra única e ordenada de quem pode atacar quem (mesmo herói/outro mapa/caído → vila → guilda ou aliança → grupo, exceto cerco → nível < 6), por alvo | ADR-0001, ADR-0002, ADR-0003, ADR-0015 | 🟡 |
| TR-party-003 | party-and-pk | PK | Grau de PK e infâmia persistem e caem só com o herói online, 3 h por grau | ADR-0011 | 🟡 |
| TR-party-004 | party-and-pk | PK | Registro de acertos (atacante, vítima, hora) com janela de 60 s para legítima defesa, e exceções por guerra e cerco | ADR-0001, ADR-0002, ADR-0003 | 🟡 |
| TR-party-005 | party-and-pk | PK | Morte do PK (proposta): sorteio de 10/25/50% entre mochila e equipamento, sem vinculados; item cai sem dono antes da Transfer | ADR-0001, ADR-0002, ADR-0003 | 🟡 |
| TR-party-006 | party-and-pk | Grupo | O snapshot leva o grupo e a infâmia de cada herói (cor do nome e ícone) | ADR-0014 | 🟡 |
| TR-party-007 | party-and-pk | Grupo | Chat de grupo entre mapas (/p) | ADR-0004 | 🟡 |
| TR-guilds-001 | guilds-and-war | Guildas | Cargos (líder, oficial, membro); limite = nível do líder ÷ 10 (+ Comando ÷ 10, até 80), recalculado no renascimento sem expulsar; guerra por abates de 600 s com placar | ADR-0016 | 🟡 |
| TR-guilds-002 | guilds-and-war | Guildas | Guildas visíveis e iguais em todos os canais (membro em canal diferente) | ADR-0010, ADR-0016 | 🟡 |
| TR-guilds-003 | guilds-and-war | Aliança | Aliança de até 3 com guilda principal, sem fogo amigo e com chat; cofre da guilda: todos depositam, só o líder saca até 50 000 000; dissolver só com cofre vazio | ADR-0016 | 🟡 |
| TR-guilds-004 | guilds-and-war | Guildas | Guildas persistem; travas de quinta 12:00 a sábado 21:10 em LEAVE, KICK, DISBAND e aliança | ADR-0011, ADR-0013, ADR-0016 | 🟡 |
| TR-guilds-005 | guilds-and-war | Guildas | Chat de guilda e aliança (/g, /a, até 120 caracteres) e avisos entregues a todos os destinatários online em qualquer canal | ADR-0016 | 🟡 |
| TR-guilds-006 | guilds-and-war | Guildas | Guerra por abates só na memória (some no reinício); só o resultado final é salvo; abates no cerco não contam | ADR-0016 | 🟡 |
| TR-guilds-007 | guilds-and-war | Guildas | Nome da guilda (depois brasão e título) no snapshot de cada herói, desenhado acima da cabeça | ADR-0014, ADR-0016, ADR-0017 | 🟡 |
| TR-guilds-008 | guilds-and-war | Guildas | O personagem líder não pode ser apagado (Contas pergunta à Guilda) | ADR-0016 | 🟡 |
| TR-economy-001 | social-economy | Troca | Troca com confirmação dupla e execução atômica (até 12 itens; mudança destrava; cancela a 6 m, troca de mapa, morte, desconexão) | ADR-0002, ADR-0011 | 🟡 |
| TR-economy-002 | social-economy | Loja pessoal | Loja na vila, até 16 anúncios, compra atômica pelo preço anunciado (ouro e runas), anúncio sai se o item mudar; vinculados recusados | ADR-0011 | 🟡 |
| TR-economy-003 | social-economy | Lojas NPC | Mercadora com catálogo, preço, revenda e conserto; imposto do castelo (0–10%) sobre compra e forja vai ao cofre da dona | ADR-0016 | 🟡 |
| TR-economy-004 | social-economy | Ranking | Ranking salvo e comum a todos os canais; pontuação 400 × R + nível + 100 × Ascensão; geral, por classe e de guildas; apagado sai | ADR-0010, ADR-0011, ADR-0016 | 🟡 |
| TR-economy-005 | social-economy | Troca | Troca e venda na loja gravam os dois personagens na hora e vão para um log, que gera o relatório de ouro em circulação | ADR-0011 | ⚠️ |
| TR-economy-006 | social-economy | Protocolo | Linhas da economia (@TRADE, @PSHOP com runas, @RANK, SHOP ADD) e a placa da loja no snapshot | ADR-0004, ADR-0017 | 🟡 |
| TR-siege-001 | castle-siege | Cerco | Ciclo semanal por relógio de Brasília: inscrição dom 00:00–seg 23:59, Insígnias ter–qua, anúncio qui 12:00, preparação até sáb 20:59, batalha sáb 21:00–21:10, travas até 21:10 | ADR-0013 | 🟡 |
| TR-siege-002 | castle-siege | Cerco | Instância única da batalha com limite de 100, de todos os canais, vaga guardada no canal de origem até 21:15 | ADR-0010, ADR-0014, ADR-0015 | 🟡 |
| TR-siege-003 | castle-siege | Cerco | Portões, estátuas, torres e armas de cerco com vida e defesa; cura da estátua sem atacante a 15 m; melhorias pagas só na preparação | ADR-0015 | ⚠️ |
| TR-siege-004 | castle-siege | Cerco | Um selo por vez, só com o escudo desligado; selador e 2 pedestais por 30 s; ordem fixa no tick; inversão de lados, renasceres, estátuas e escudo | ADR-0015 | 🟡 |
| TR-siege-005 | castle-siege | Cerco | Persistem a dona da Fortaleza, os níveis das estruturas e o imposto (que começa em 0% para a nova dona); o cofre é da guilda | ADR-0011, ADR-0013, ADR-0016 | 🟡 |
| TR-siege-006 | castle-siege | Cerco | Lado = aliança (até 4 lados); grupo ignorado, área em outro lado × 0,4, buff só no mesmo lado, sem PK nem perda de item | ADR-0015 | 🟡 |
| TR-siege-007 | castle-siege | Cerco | Listas de 25 por aliança com até 2 seladores, cada herói numa lista, travadas às 21:00; sem lista, os 25 de maior nível online | ADR-0015 | 🟡 |
| TR-siege-008 | castle-siege | Cerco | A batalha não persiste: reinício cancela, a dona antiga fica, e o caso vai ao log | ADR-0013, ADR-0015 | 🟡 |
| TR-siege-009 | castle-siege | Cerco | Snapshot da instância com lado e cor de cada herói, estruturas, selo, placar e tempo; Pedra da Vida como renascer destrutível | ADR-0015, ADR-0017 | 🟡 |
| TR-siege-010 | castle-siege | Cerco | Cerco com 100 jogadores no mapa dentro do orçamento de quadro (teste de carga) | ADR-0007, ADR-0014 | ⚠️ |
| TR-platform-001 | systems-index (20) | Contas e canais | Login com hash PBKDF2, bloqueio por tentativas, banimento, lista de servidores e canais | ADR-0012 | 🟡 |
| TR-platform-002 | systems-index (21) | Persistência | Salvar ao sair, a cada AutosaveSeconds e no desligamento; backup do banco | ADR-0011 | 🟡 |
| TR-platform-003 | systems-index (22) | Protocolo | Texto por linha, respostas na ordem, snapshot a 10 Hz, tick de ~30 Hz, meta de 100 jogadores por canal | ADR-0004, ADR-0014 | 🟡 |
| TR-platform-004 | systems-index (23) | HUD | HUD, janelas e login em UI Toolkit, só desenhando o ClientState | ADR-0009, ADR-0017 | 🟡 |
| TR-platform-005 | systems-index | Plataforma | Kezor.Core em C# puro (netstandard2.1, sem UnityEngine), igual no servidor, nos testes e no cliente | ADR-0001 | 🟡 |
| TR-platform-006 | game-concept | Plataforma | Cliente PC Windows x64; servidor dedicado Linux x64 em .NET 8 | ADR-0001, ADR-0011, ADR-0012 | 🟡 |
| TR-platform-007 | game-concept | Render | Cliente a 60 fps com 100 heróis na tela, câmera isométrica e clique para mover | ADR-0007, ADR-0017 | 🟡 |
| TR-platform-008 | systems-index (24) | Visual do herói | Visual do herói montado do snapshot (equipamento, asas, montaria, mascote, refino), VFX de skill em código e bloom | ADR-0007, ADR-0014 | 🟡 |
| TR-platform-009 | systems-index (25) | Mundo e áudio | Mundo visual e áudio: noite, ambiente e sons com licença registrada (SONS_LICENCAS.md) | — | ❌ |

### Coverage Gaps (no ADR exists)
- ⚠️ **TR-combat-007** (combat-and-skills): Estado temporal por herói no servidor: intervalo de golpe max(0,2; 0,8·50/(50+vel)), recargas, janela de combo de 3 s, Fluxo de Brasa e fila de skills. *Por que parcial:* Nenhum ADR diz se o aviso de golpe sai na hora ou só no snapshot de 10 Hz; com golpe a cada 0,2 s o retorno no cliente fica em passos de 100 ms.
- ⚠️ **TR-progression-005** (progression): Personagem antigo carrega sob regras novas: tabela nova vale dali em diante, Ascensão antiga guardada sem ganho até R = 50 (save com versão). *Por que parcial:* O ADR-0011 versiona o banco (schema_version) e cada snapshot (Version), mas não o formato do JSON do personagem quando a regra muda.
- ⚠️ **TR-maps-008** (maps-and-events): Anúncio do servidor para todos os mapas e canais (evento, vitória, abate PvP). *Por que parcial:* O ADR-0010 não define um pedido de anúncio global pelo Realm; cada World só fala com os próprios clientes.
- ⚠️ **TR-maps-009** (maps-and-events): Velocidade a pé limitada a 2,2 m/s na área segura pelo servidor; o cliente prevê o mesmo teto. *Por que parcial:* O ADR-0002 adia a predição de movimento; o GDD fala em o cliente prever o teto.
- ⚠️ **TR-economy-005** (social-economy): Troca e venda na loja gravam os dois personagens na hora e vão para um log, que gera o relatório de ouro em circulação. *Por que parcial:* O ADR-0011 grava os dois heróis no mesmo lote; o log da transação e o relatório de ouro não têm decisão.
- ⚠️ **TR-siege-003** (castle-siege): Portões, estátuas, torres e armas de cerco com vida e defesa; cura da estátua sem atacante a 15 m; melhorias pagas só na preparação. *Por que parcial:* Nenhum ADR diz como a grade de bloqueio do A* muda quando um portão cai.
- ⚠️ **TR-siege-010** (castle-siege): Cerco com 100 jogadores no mapa dentro do orçamento de quadro (teste de carga). *Por que parcial:* O GDD diz 16,6 ms por quadro sem dizer se é o cliente (ADR-0007 Decisão 8) ou o servidor (tick do ADR-0014).

- ❌ **TR-platform-009** (systems-index (25) → Mundo e áudio): Mundo visual e áudio: noite, ambiente e sons com licença registrada (SONS_LICENCAS.md).
  Sugestão: `/architecture-decision "Áudio do cliente: mixer, carga dos sons e licenças"` · Domínio: Audio · Risco de engine: LOW

### Cross-ADR Conflicts

Nenhum conflito bloqueante. Os quatro abaixo são decisões antigas que os ADRs novos já substituem e dizem que substituem; falta só
marcar o ADR antigo quando o novo for aceito (está no Migration Plan de cada um).

## Conflict: ADR-0005 vs ADR-0011
Type: Data ownership / persistência
ADR-0005 claims: JSON em arquivo hoje, migração planejada para SQL Server.
ADR-0011 claims: SQLite (padrão) ou MySQL pelo `SqlRepository`, com `PersistenceWriter` e transação por lote; "Supersedes ADR-0005 por inteiro".
Impact: quem ler o ADR-0005 sozinho planeja um SQL Server que não existe.
Resolution options:
  1. Ao aceitar o ADR-0011, marcar o ADR-0005 `Superseded by ADR-0011` (Migration Plan do ADR-0011, passo 8). **Recomendado.**
  2. Apagar o plano de SQL Server do ADR-0005 agora.

## Conflict: ADR-0003 vs ADR-0010 e ADR-0014
Type: Pattern / threads
ADR-0003 claims: uma thread por processo; um canal = um processo = uma porta; laço com `Thread.Sleep(33)` fixo.
ADR-0010 claims: um processo com todos os canais, uma thread por `World`, `Realm` como ator (DEC-1, DEC-3). ADR-0014: laço que desconta o tick.
Impact: as duas regras não valem juntas.
Resolution options:
  1. Ao aceitar o ADR-0010 e o ADR-0014, marcar o ADR-0003 `Superseded in part by ADR-0010, ADR-0014`. **Recomendado.**

## Conflict: ADR-0006 vs ADR-0010
Type: Integration
ADR-0006 claims: cada canal é um processo com a sua porta no `servers.json`.
ADR-0010 claims: cada canal é um `World` com porta própria dentro de um processo; `servers.json` sem mudança.
Impact: só o texto do ADR-0006; o formato do `servers.json` não muda.
Resolution options:
  1. Ao aceitar o ADR-0010, marcar o ADR-0006 `Superseded in part by ADR-0010`. **Recomendado.**

## Conflict: ADR-0004 vs ADR-0014
Type: Integration / protocolo
ADR-0004 claims: `@S` completo a 10 Hz com AOI.
ADR-0014 claims: `@S` com ficha e movimento (`+`/`~`/`-`), `GameVersion` sobe e cliente velho é recusado.
Impact: o ADR-0004 descreve um formato que vai deixar de existir.
Resolution options:
  1. Ao aceitar o ADR-0014, marcar o ADR-0004 `Superseded in part by ADR-0014`. **Recomendado.**

Orçamento de quadro: sem conflito. A interface do ADR-0017 (1,0 ms do `Kezor.UI` + 1,5 ms de layout e repaint) soma os 2,5 ms que o
ADR-0007 Decisão 8 reserva para a UI. Estado: o `Realm` é dono do baú, das guildas, do cofre e do ranking (ADR-0010, ADR-0016) sem
outro ADR reclamar o mesmo dado.

### ADR Dependency Order

Saída do `adr-dep-graph.sh`: 17 ADRs, 31 arestas, nenhum ciclo.
`NO_DEPS_SECTION`: ADR-0001 a ADR-0009. Os nove Reverse-Documented não têm a seção ADR Dependencies; o ADR-0007 tem, mas dentro da
revisão de 2026-11-30, num `###`, e o script não a lê (o ADR-0007 depende do ADR-0017 e do ADR-0009). O que eles dependem é
desconhecido para o script, não "nada".

⚠️ ADR-0010 a ADR-0017 dependem de ADRs que não estão Accepted (ADR-0001, 0002, 0003, 0004, 0009 são Reverse-Documented, e os
Proposed dependem uns dos outros). Nenhum pode ser implementado com segurança antes dos aceites.

### Recommended ADR Implementation Order (topologically sorted)
Foundation (sem dependências; retrofit e aceite primeiro):
  1. ADR-0001: Core sem UnityEngine
  2. ADR-0002: Servidor autoritativo
  3. ADR-0003: Thread única, tick fixo (aceitar já como superado em parte)
  4. ADR-0004: Protocolo de texto (aceitar já como superado em parte)
  5. ADR-0005: Persistência SQL Server → `Superseded by ADR-0011`
  6. ADR-0006: Só multiplayer (superado em parte)
  7. ADR-0008: Input Manager antigo
  8. ADR-0009: UI Toolkit
Depende da Foundation:
  9. ADR-0010: Realm e canais (requer 0001–0004)
  10. ADR-0011: Persistência SQLite/MySQL (requer 0001, 0010)
  11. ADR-0012: Contas e login (requer 0004, 0010, 0011)
  12. ADR-0013: Relógio e agenda (requer 0010, 0011)
  13. ADR-0014: Orçamento do tick e da banda (requer 0004, 0010–0013)
Feature:
  14. ADR-0015: Instância do cerco (requer 0010, 0011, 0013, 0014)
  15. ADR-0016: Guildas compartilhadas (requer 0010–0013, 0015)
Presentation:
  16. ADR-0017: HUD e janelas (requer 0001, 0004, 0009, 0014–0016)
  17. ADR-0007 (revisão): Render URP (requer 0017, 0009)

### GDD Revision Flags

Nenhum GDD contradiz um comportamento de engine conferido. Quatro textos de GDD ficaram para trás dos ADRs ou estão ambíguos:

| GDD | Assumption | Reality (from ADR/engine-reference) | Action |
|-----|-----------|--------------------------------------|--------|
| castle-siege.md (Acceptance) | "O cerco cabe no orçamento de 16,6 ms por quadro com 100 jogadores" | Cliente: 16,6 ms com a divisão do ADR-0007 Decisão 8. Servidor: tick de 33 ms com o orçamento do ADR-0014 | Dizer os dois alvos na linha |
| systems-index.md (#21) | "Persistência de personagens (FileRepository)" | SQLite ou MySQL pelo `SqlRepository` (ADR-0011) | Trocar o nome do sistema |
| maps-and-events.md (§3.2) | "O cliente prevê o mesmo teto" de 2,2 m/s | O ADR-0002 adia a predição de movimento | Esclarecer se é predição ou só animação no cliente |
| items-and-forge.md (§3.2) | Lista de campos do `Item` sem `Bound` | §3.4 usa o `Bound` como campo do item | Pôr o `Bound` na lista |

Nenhum deles muda o status no systems-index (nenhum é conflito com engine).

### Engine Compatibility Issues

### Engine Audit Results
Engine: Unity 6.6 (6000.6.7f1), URP 17.6
ADRs with Engine Compatibility section: 9 / 17 (ADR-0010 a ADR-0017 e a revisão do ADR-0007)

Deprecated API References:
  - ADR-0008: Input Manager antigo (`activeInputHandler: 0`, `UnityEngine.Input` por `InputK`). Deprecated desde o Unity 6.0
    (`modules/input.md:12`, `breaking-changes.md:38`); os guias do 6.4 a 6.6 não anunciam remoção (`breaking-changes.md:161`). O ADR
    aceita o custo, mas não tem Engine Compatibility para registrar o risco.
  - ADR-0007: `Resources.Load` (deprecated em favor de Addressables em `deprecated-apis.md`). Mantido de propósito pela Decisão 7, com
    gatilho para reabrir (orçamento de memória e abertura da Decisão 8). Sem ação.

Stale Version References:
  - Nenhuma. Todos os ADRs com versão dizem 6000.6.7f1. O `VERSION.md` já diz que o Kezor está no 6.6 e o template no 6.3.

Post-Cutoff API Conflicts:
  - Nenhum. Só o ADR-0007 (Render Graph, `FrameTimingManager`) e o ADR-0017 (`textEdition.placeholder`, `[UxmlElement]`,
    `UsageHints.DynamicTransform`) listam APIs novas, e não se cruzam.

Missing Engine Compatibility Sections (pontos cegos):
  - ADR-0001 a ADR-0006: lado do servidor e Core, risco LOW, mas sem a seção.
  - ADR-0008 (entrada) e ADR-0009 (UI): engine pura. O ADR-0009 aponta para a seção do ADR-0017; o ADR-0008 não tem nada.

### Engine Specialist Findings
- **ADR-0008 com o 6.6:** o 6.6 removeu o `DefaultEventSystem.LegacyInputProcessor` (`breaking-changes.md:183`). O ADR-0017 diz que a
  interface usa os eventos do UI Toolkit e que o `InputK` lê o teclado do jogo. Que o UI Toolkit continua recebendo clique e teclado
  com `activeInputHandler: 0` no player do 6.6 é **unverified** pela referência. Conferir num build de desenvolvimento e registrar no
  Engine Compatibility do ADR-0008 (retrofit).
- **ADR-0007 Decisão 3, segunda alavanca:** o GPU Resident Drawer é a alavanca para os heróis, mas os heróis usam `SkinnedMeshRenderer`
  (`SkinRig.cs`). A referência (`modules/rendering.md:35`) não diz se o GPU Resident Drawer aceita malha com skin: **unverified**.
  Conferir na documentação do 6.6 antes de contar com ela; se não aceitar, a ordem das alavancas vira cache de material e depois LOD.
- **Partículas:** `AmbientFx` usa `ParticleSystem`. A referência chama de "Legacy Particle System" o que deve virar VFX Graph
  (`deprecated-apis.md`), sem dizer se fala do Shuriken. Nenhum ADR trata de partículas: **unverified**; sem ação até a referência dizer.
- **Antipadrões da Unity conferidos no código** (`Assets/Scripts`): nenhum `Find`, `FindObjectOfType`, `SendMessage`,
  `DontDestroyOnLoad` ou `GetInstanceID`. `Resources.Load` e o Input Manager antigo estão decididos com custo aceito (acima). A
  ordem de execução (`[DefaultExecutionOrder]`) ainda não existe no código; o ADR-0017 a define.
- **100 heróis como MonoBehaviour sem um caso contra DOTS:** o ADR-0007 Decisão 8 dá o orçamento e as alavancas, mas nenhum ADR diz
  por que não DOTS (o `project.yaml` lista o `unity-dots-specialist`). Pôr uma linha em Alternatives no ADR-0007 quando a primeira
  medição sair.
- **ADR-0012:** `SslStream` pelo UnityTLS só com TLS 1.2 continua em Verification Required (MEDIUM). Sem mudança.

### Architecture Document Coverage
- Todos os sistemas do `systems-index.md` de 1 a 25, 29 e 30 estão no System Layer Map. Faltam 26 (Comando, dentro do 1), 27 e 28
  (Not Started): só anotar.
- Seções que ficaram para trás: a Technical Requirements Baseline (58 provisórios; agora são 97 no `tr-registry.yaml`), o ADR Audit
  (só os 9 ADRs antigos), a Traceability Coverage (lista como lacunas o que os ADR-0010 a 0016 já cobrem) e a lista de Required ADRs
  (todos escritos).
- Data Flow: não há caminho para um anúncio global entre canais (TR-maps-008).
- Nenhuma arquitetura órfã: todo módulo da `architecture.md` tem GDD ou é Foundation.

---

### Verdict: CONCERNS

Toda a cobertura está em ADRs que não foram aceitos (89 🟡). Há 7 requisitos parciais e 1 lacuna (áudio), nenhum na Foundation ou no
Core que bloqueie, e nenhum conflito bloqueante entre ADRs: os quatro conflitos já têm a substituição escrita nos ADRs novos.

### Blocking Issues (must resolve before PASS)
Não há (o veredito não é FAIL). Para chegar a PASS:
1. Fazer o retrofit dos ADR-0001 a 0004, 0006, 0008 e 0009 (Engine Compatibility, ADR Dependencies, GDD Requirements Addressed) e
   marcar o ADR-0005 como superado.
2. Aceitar os ADRs na ordem acima.
3. Fechar os 7 parciais e a lacuna.

### Required ADRs
Ajustes pequenos em ADRs que já existem (antes de aceitar cada um):
1. ADR-0010: pedido de anúncio global pelo `Realm` (TR-maps-008).
2. ADR-0011: versão do formato do JSON do personagem e o que fazer com save antigo sob regra nova (TR-progression-005); e o log de
   troca e loja com o relatório de ouro (TR-economy-005).
3. ADR-0014: se os `@EV` de golpe saem na hora ou junto do snapshot (TR-combat-007).
4. ADR-0015: grade de bloqueio do A* quando um portão cai (TR-siege-003).
5. ADR-0002: esclarecer, com o GDD de mapas, o que o cliente faz com o teto de 2,2 m/s (TR-maps-009).
6. ADR-0007 e ADR-0014 com o GDD do cerco: os dois alvos de desempenho (TR-siege-010).
ADR novo (pode esperar a implementação):
7. `/architecture-decision "Áudio do cliente: mixer, carga dos sons e licenças"` (TR-platform-009, Presentation).

---

### Depois da revisão (2026-11-30, mesma sessão)

Os itens abaixo mudaram os documentos depois deste relatório; o veredito acima é o da revisão e não foi reescrito.
- **Correção:** TR-maps-009 não era parcial. O `maps-and-events.md` §3.2 não fala em predição no cliente; só o servidor limita a
  2,2 m/s (`GameServer.cs:707`). O texto do registro foi corrigido e a linha do GDD saiu da lista de revisão.
- **Correção:** o `Bound` é da definição do item (`ItemDefinition.Bound`, `Item.cs:76`), não da instância. TR-items-001 ganhou o
  `Bound` e TR-items-002 o perdeu; o GDD de itens ganhou o campo na lista do `ItemDefinition`.
- **Retrofit** dos ADR-0001 a 0009: `## Status`, `## Engine Compatibility` (com Layer), `## ADR Dependencies`, `## GDD Requirements
  Addressed` e `## Date`. ADR-0005 → `Superseded by ADR-0011`.
- **Parciais fechados:** ADR-0010 (`AnnounceRequest`/`AnnounceBroadcast`), ADR-0011 (Decisões 10 e 11: versão do JSON e
  `economy_log`), ADR-0014 (Decisão 12: `@EV` no fim do tick), ADR-0015 (casas bloqueadas pelos portões), GDD do cerco (dois alvos
  de desempenho), `systems-index.md` #21. Fica a lacuna do áudio (TR-platform-009).
- O índice `requirements-traceability.md` foi atualizado: 96 🟡, 0 parciais, 1 lacuna. Rodar `/architecture-review` de novo
  depois dos aceites.
