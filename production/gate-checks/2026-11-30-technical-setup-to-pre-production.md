## Gate Check: Technical Setup → Pre-Production

**Date**: 2026-11-30
**Checked by**: gate-check skill (seguido à mão)
**Config**: workflow full, review_mode full, qa.level full (rigor: full); system_overrides: nenhum
**Anterior**: `2026-11-29-systems-design-to-technical-setup-2.md`

### Required Artifacts: 7/7
- [x] ADRs: 16 Accepted (ADR-0005 superado), todos com `## Engine Compatibility` (6000.6.7f1) e `## GDD Requirements Addressed`; grafo de dependências sem ciclo
- [x] `docs/architecture/architecture.md` com ADR Audit
- [x] `docs/architecture/requirements-traceability.md`: único gap TR-platform-009 (áudio do cliente, Presentation)
- [x] `docs/architecture/control-manifest.md` (16 ADRs, regras por camada, Forbidden APIs, Unresolved)
- [x] `.claude/docs/technical-preferences.md`: convenções de nome e orçamentos de performance
- [x] `design/accessibility-requirements.md`: tier Básico reforçado, Committed
- [x] `design/ux/interaction-patterns.md` (29 padrões) e `design/ux/hud.md` (iniciado: filosofia decidida, inventário de 26 itens)

### Quality Checks
- [x] Rendering, input e estado cobertos (ADR-0007, 0008, 0011, 0017)
- [~] APIs depreciadas usadas de propósito e documentadas: Input Manager via `InputK` (ADR-0008) e `Resources.Load` (ADR-0007 D7)
- [~] `architecture-review-2026-11-30.md` é anterior às aceitações dos ADRs; rodar `/architecture-review` de novo
- [~] Tabela de perguntas abertas desatualizada: QQ-03/04/07 ainda apontam "ADR 3/5/1"; QQ-06/09 ainda dizem "(Proposed)"
- [x] Testes (rodados por Alex no Test Runner em 2026-11-30): EditMode 202/202 e PlayMode 3/3. Primeira execução deu 201/202: `LifeAndManaFollowMuFormulas(EmberFist)` esperava 34 de mana e dava 33 (erro de float no `(int)`); corrigido em `Character.cs` (folga de 0,001 em `MaxHp`/`MaxMp`) e reexecutado verde. `tests.yml` no CI ainda não confirmado verde

### Director Panel Assessment (4 de 4, workflow full)

Creative Director: CONCERNS
  - Sistemas da fantasia central (24 visual do herói, 8 sets, 7 asas) sem GDD aprovado, todos Vertical Slice.
  - Duração da sessão INTENT UNKNOWN; pilar 1 não pode ser julgado sem ela.
  - Confirmação em dois cliques no Forge +10 é pergunta do pilar 2.
  - Linhas de acessibilidade abertas (raridade, lados do cerco, +N no ícone) protegem os pilares 2 e 3.
  - Falta `design/player-journey.md`.

Technical Director: CONCERNS
  - Verificar entrada da UI Toolkit com `activeInputHandler: 0` (login e chat dependem disso) antes da primeira história de UI.
  - Verificar callback TLS 1.2 do `SslStream` (Mono e IL2CPP) e GPU Resident Drawer com `SkinnedMeshRenderer`.
  - Orçamentos definidos mas nada medido; captura de carga de um canal cheio cedo.
  - Infra de teste presente mas não provada; versão do Test Framework em technical-preferences parece velha; cobertura mínima `[TO BE CONFIGURED]`.

Producer: CONCERNS
  - Escopo Large (7 classes, 4 mapas) para um dev solo; planejar pela capacidade real.
  - Vertical Slice sem objetivo definido: um mapa e um loop.
  - Primeira tarefa da Pre-Production: estado de runtime (testes e verificações de engine).
  - Cofre da guilda (sistema 30, Full Vision) pode esperar.

Art Director: CONCERNS
  - Cores das espadas do cerco sem hex no art bible §4; violeta colide com +13 e âmbar com o acento da UI.
  - Tema padrão da UI (ouro, rubi) não bate com o art bible (carvão, ferro, bronze, acento âmbar).
  - Gamma sem tonemapping pode confundir +7 e +15; teste da escala de brilho.
  - Vertex color vs textura por peça; definir no §8.
  - Sinais além da cor sem direção de arte; cores de runas só no código.

### Chain-of-Verification
Conferido no dispositivo em 2026-11-30: 16 ADRs com status Accepted; linhas QQ-03/04/07 de `architecture.md` ainda com "ADR 3/5/1";
`game-concept.md` l.31 Session Length INTENT UNKNOWN e l.33 escopo Large; `test-results/` ausente (testes depois rodados por Alex no editor); estágio atual Technical Setup.
Nenhum achado dos diretores contradito.

### Verdict: CONCERNS (aceito)
Alex Lima aceitou os riscos em 2026-11-30 ("Aceitar e avançar"). Estágio avança para **Pre-Production**.

### Primeiras tarefas da Pre-Production
1. ~~Rodar EditMode/PlayMode no Unity~~ (feito: 202/202 e 3/3); confirmar `tests.yml` verde no CI.
2. UI Toolkit com `activeInputHandler: 0`: login e chat funcionam no Play do editor (Alex, 2026-11-30); falta repetir num development build. Ainda abertos: TLS do `SslStream`, GPU Resident Drawer com malha skinada.
3. Definir duração da sessão e o objetivo da Vertical Slice (um mapa, um loop).
4. Rodar `/architecture-review` de novo e marcar QQ-03/04/07 como resolvidas.
5. Art bible §4: cores do cerco, sinais além da cor, cores das runas; reconciliar tema da UI; teste da escala de brilho.
6. GDD ou `/design-review` leve para sistemas 7, 8 e 24; `design/player-journey.md`.
