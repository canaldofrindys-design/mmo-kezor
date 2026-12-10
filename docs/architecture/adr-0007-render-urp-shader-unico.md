# ADR-0007: Render URP com shader único de cor por vértice e modelos via Resources

> **Reverse-documented from implementation** — gerado por `/reverse-document architecture` a partir de `Assets/Resources/Shaders/KezorLowPoly.shader, Assets/Resources, Assets/Scripts/Client/ModelLibrary.cs`
> em 2026-11-29, no commit `3281ff2`. Isto registra o que o código **faz**; o que está marcado `INTENT UNKNOWN`
> foi inferido e não confirmado pelo autor. Onde este ADR e o código discordarem, não assuma que o ADR é o requisito.
>
> **Revisão de 2026-11-30 (Proposed).** A seção "Revisão de 2026-11-30" decide regras novas e corrige o corpo. Onde a revisão e o corpo
> discordarem, vale a revisão.
>
> **Nota de 2026-12-10.** O equipamento saiu do corpo do herói: não há mais peças de conjunto, asas, texturas assadas por peça,
> brilho de refino nem aura de Ascendente (TR-items-006 cancelado). O que este ADR diz sobre isso é histórico.

---
**Status**: Reverse-Documented; revisão de 2026-11-30 **Proposed**
**Source**: `Assets/Resources/Shaders/KezorLowPoly.shader, Assets/Resources, Assets/Scripts/Client/ModelLibrary.cs`
**Date**: 2026-11-29 (revisão: 2026-11-30)
**Decision Makers**: inferido do código (INTENT UNKNOWN para o porquê); revisão: Claude (redação), a aceitar por Alex Lima
**Implementation Status**: Deployed (corpo); revisão ainda não implementada
---

## Context

**Problem Statement**: estilo low/mid poly consistente, barato de desenhar e de produzir, com brilho para refino e efeitos.

## Decision

**Approach Taken** (as implemented):

URP 17.6, renderer Forward+, espaço de cor Gamma. Um material/shader principal (`Kezor/LowPoly`): cor por vértice com AO assada,
alfa < 0,5 = emissivo, ambiente e névoa por globais de shader `_Kezor*` por mapa, luz da URP (sombra da luz principal e luzes
adicionais). Terreno com `Kezor/Terrain`, VFX com `Kezor/Fx`. Luzes de cenário: até 8 (`LocalLights.Max`, as mais perto do foco) num
conjunto de 16 `Light` pontuais da URP (`KezorUrp.PointPool`), mais até 8 luzes passageiras de skill (`SkillVfx`). Modelos FBX exportados
do Blender para `Assets/Resources/Models/…` e carregados com `Resources.Load` por `ModelLibrary`; sem o FBX, cai no modelo procedural.

**Key Implementation Details**:
- Bloom e vinheta num `Volume` global da URP criado em código (`KezorUrp.EnsurePost`), para emissivo > 1 (refino +11/+13/+15, épicas,
  asas, aura de Ascendente). Sem tonemapping, por causa do espaço Gamma.
- Shaders em `Assets/Resources/Shaders` para entrar no build.
- Sem Addressables.

**Clarified Rationale**:
- Estilo e produção de arte por código e Blender `[inferred — confirm]`.

**Code Locations**:
- `Assets/Resources/Shaders/KezorLowPoly.shader`, `KezorTerrain.shader`, `KezorFx.shader`, `KezorCommon.hlsl`
- `Assets/Scripts/Client/KezorUrp.cs`, `LocalLights.cs`, `ModelLibrary.cs`, `Models.cs`, `WorldBuilder.cs`, `SkillVfx*.cs`

## Alternatives Considered

*(inferidas do código e do `docs/ARQUITETURA.md`)*

### Alternative 1: Materiais PBR por modelo

**Description**: Texturas e materiais por asset.

**Why Not Chosen**: Mais draw calls e mais produção de arte.

### Alternative 2: Addressables

**Description**: Carregamento assíncrono e catálogos.

**Why Not Chosen**: `Resources` basta no tamanho atual.

## Consequences

### Positive Consequences

✅ Poucos materiais, fácil de batchar.
✅ Fallback procedural: o jogo roda mesmo sem os FBX.

### Negative Consequences (Trade-offs Accepted)

⚠️ Tudo em `Resources` entra no build e na memória do índice; com muito conteúdo pode pesar.
⚠️ O Unity 6.4+ não tem mais o Compatibility Mode da URP: render passes próprios precisam de Render Graph (ver `docs/engine-reference/unity/`).

### Neutral Consequences

ℹ️ `docs/DESIGN.md` ainda fala em "bloom do pipeline Built-in".

## Implementation Notes

- Orçamento: herói equipado ~20–25k tris no LOD0.

## Validation

- `/perf-profile` na vila à noite com 100 jogadores (detalhado na revisão).

## Open Questions and Follow-Up

- Atualizar a menção a Built-in no `DESIGN.md`.

## Revisão de 2026-11-30 (Technical Setup, Required ADR 9)

> Pedida pela `architecture.md` (Required ADRs, item 9; QQ-06; QQ-09): registrar que passes próprios só com Render Graph e a política de
> estado `static`, e conferir os defines de build.

### Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.6 (6000.6.7f1), URP 17.6 |
| **Domain** | Rendering / Core do cliente |
| **Knowledge Risk** | HIGH — URP Compatibility Mode removido no 6.4 (passes só com Render Graph); Render Graph legado obsoleto no 6.5; dynamic batching obsoleto no 6.6; projetos novos do 6.6 entram no Play sem domain reload; defines `UNITY_64`/`DEVELOPMENT_BUILD` com aviso no 6.6 e removidos no 6.8 (`docs/engine-reference/unity/breaking-changes.md`, `deprecated-apis.md`) |
| **References Consulted** | `KezorUrp.cs`, `KezorBloom.cs`, `LocalLights.cs`, `ModelLibrary.cs`, `LowPoly.cs`, `Effects.cs`, `Gear.cs`, `SkillVfx.cs`, `EntityView.cs`, `HeroLineup.cs`, `IconBaker.cs`; shaders em `Assets/Resources/Shaders`; `Assets/Settings/Kezor_URP_{Baixo,Medio,Alto}.asset`, `Kezor_Renderer.asset`; `ProjectSettings/{GraphicsSettings,QualitySettings,EditorSettings,ProjectSettings}.asset`; ADR-0017; revisões em `production/reviews/adr-0007-*.md` |
| **Post-Cutoff APIs Used** | `ScriptableRenderPass.RecordRenderGraph`, `RenderGraph.AddRasterRenderPass` (só se um passe próprio for escrito; hoje não há nenhum); `FrameTimingManager`, `ProfilerRecorder` (medição) |
| **Verification Required** | Primeira captura de desempenho (Decisão 8); antes do primeiro passe próprio, conferir a API de Render Graph na documentação do 6.6 |

### ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0017 (PC de referência, instrumento de 100 heróis, Decisão 11 sobre `static` da UI); ADR-0009 (as Opções de brilho ficam na janela de Opções) |
| **Enables** | Stories dos sistemas 24 (visual do herói, refino, VFX) e 25; passes próprios futuros |

### GDD Requirements Addressed

| Requisito | Como |
|---|---|
| TR-items-006 (brilho de refino +11/+13/+15 e aura de Ascendente) | Emissivo > 1 no `Kezor/LowPoly` pelos campos do item, espalhado pelo Bloom do `Volume` (corpo e Decisão 6) |

### O que o código faz hoje (conferido em 2026-11-30)
- URP ativa em tudo: `GraphicsSettings.m_CustomRenderPipeline` e `customRenderPipeline` dos três níveis (Baixo, Médio, Alto) apontam
  para `Kezor_URP_*`. Renderer em **Forward+** (`Kezor_Renderer.asset`, `m_RenderingMode: 2`); no Forward+ o
  `m_AdditionalLightsPerObjectLimit: 8` não vale. Espaço de cor **Gamma** (`ProjectSettings.asset`, `m_ActiveColorSpace: 0`).
- **SRP Batcher ligado** e **dynamic batching desligado** nos três assets. Os shaders têm `CBUFFER_START(UnityPerMaterial)`; no
  `KezorLowPoly` todas as propriedades que não são textura estão nele, com o mesmo layout nos passes.
- **`MaterialPropertyBlock` em quase todo herói e efeito**: texturas assadas por peça (`Gear.cs:261-269`), tinta, HDR, runa e refino
  (`Gear.cs:403-408, 503-508, 521-532`), `_Flash` em todos os renderers do herói, sem limpar o bloco (`EntityView.cs:389-395`), efeitos
  (`Effects.cs:24-27`, `SkillVfx.cs:228-237`), `Models.cs:289`, `SkinRig.cs:334`. Na URP, renderer com MPB sai do SRP Batcher: hoje
  os heróis não entram nos lotes do SRP Batcher.
- **Nenhum passe próprio**: sem `ScriptableRenderPass`, `ScriptableRendererFeature`, `RecordRenderGraph`, `CommandBuffer`,
  `OnPreRender`/`OnPostRender` ou `RenderPipelineManager`.
- **`KezorBloom` é código morto na URP**: o `Attach` desliga o componente quando `KezorUrp.Active` e o `OnRenderImage` (`Graphics.Blit`)
  nunca roda. Ele só guarda as Opções de brilho (`On`, `Intensity`) que o `KezorUrp.RefreshPost` lê. Chamado por `KezorGame.cs:90-91`,
  `SelectScreen.cs:127`, `HeroLineup.cs:63`; as Opções ficam em `Windows.cs:776-808`. O `Scale` por câmera (0,85 no `HeroLineup`) é
  ignorado pelo `EnsurePost`.
- `LocalLights` também grava `_KezorPoint*` como globais de shader, mas nenhum shader nem o `KezorCommon.hlsl` lê esses globais (código
  morto; não há luz contada duas vezes).
- `Resources.Load` em 18 lugares; sem Addressables; sem `LODGroup`.
- Play Mode: `m_EnterPlayModeOptionsEnabled: 1` com `m_EnterPlayModeOptions: 0`, ou seja, **com** domain reload e scene reload.
- VSync ligado nos três níveis (`vSyncCount: 1`). `m_PerPlatformDefaultQuality.Standalone: 5` aponta para um nível que não existe (só
  há 0 a 2); o editor está no Alto (`m_CurrentQuality: 2`).
- `IconBaker` chama `KezorUrp.SetSun` fora do Play (`IconBaker.cs:191`), e o sol nasce `HideAndDontSave` (`KezorUrp.cs:20-24`): ele
  sobrevive e pode entrar no Play como segunda luz direcional.
- Estado `static` com objetos da Unity: `KezorUrp` (`_sun`, `_points`, `_pointRoot`, `_volume`, `_bloom`, `_vignette`), `KezorLook`
  (`_mat`, `_occluder`, `LowPoly.cs:135,165`), `Effects` (malhas, `:12,69`), `AmbientFx._puff`, `DetailTextures._tex`, `GearFx._fxMat`,
  `Gear._maps`, `SkillVfx` (`_mats`, `_shader`, `_quad`, `_rock`, `_crystal`), `SkillIcons.Cache`, `ModelLibrary._cache`,
  `StaticBatch._src`, `KezorBloom._mat`, `CombatAudio` (`I`, `Clips`, `_bank`), `TownAmbience.Clips`, `KezorAnim._hero`. Estado `static`
  mutável que não é objeto: `IsoCamera`/`Effects._shake*`, `KezorUrp.PointIntensity`, `ModelLibrary.Enabled`. Os da UI estão no ADR-0017.
- Nenhum `UNITY_64` nem `DEVELOPMENT_BUILD` em `Assets/Scripts` nem nos shaders (QQ-09). O `docs/engine-reference/unity/current-best-practices.md:351`
  ainda mostra `DEVELOPMENT_BUILD` como exemplo.

### Decisão da revisão
1. **Um pipeline só: URP.** O Built-in não é suportado. Saem: o `OnRenderImage` e o shader `KezorBloom`; o ramo sem URP de
   `KezorUrp.Shadows`; os globais `_KezorPoint*` de `LocalLights` (fica só o `KezorUrp.SetPoint`). As Opções de brilho viram uma classe
   `BloomOptions` com as mesmas chaves de PlayerPrefs (`kz.bloomOn`, `kz.bloom`), lida pelo `KezorUrp.RefreshPost`. Os chamadores de
   `KezorBloom.Attach` passam a chamar `KezorUrp.EnsurePost(cam)`. O `Scale` por câmera sai (a tela de seleção e o `HeroLineup` ficam
   com o brilho do `Volume` global, como já estão hoje sem ninguém ter decidido). `KezorUrp.Active` deixa de ser guarda de pipeline e
   vira `Debug.Assert` de que a URP está ativa.
2. **Passe próprio só com Render Graph.** Um efeito que precise de passe (contorno, distorção, decalque) **must** ser um
   `ScriptableRendererFeature` com `ScriptableRenderPass.RecordRenderGraph`, registrado no `Kezor_Renderer`. **Never** `OnRenderImage`,
   `Graphics.Blit` em câmera, `CommandBuffer` em câmera, `OnPreRender`/`OnPostRender` nem a API de Render Graph legada.
3. **Batching.** SRP Batcher **must** ficar ligado e dynamic batching desligado nos três níveis. Shader novo **must** ter todas as
   propriedades do material em `CBUFFER_START(UnityPerMaterial)`. O SRP Batcher é obrigatório para **cenário e mundo** (terreno, prédios,
   adereços, chão). Heróis e efeitos continuam com `MaterialPropertyBlock` e fora dos lotes, e o custo deles entra no orçamento da
   Decisão 8. Se a medição não fechar, as alavancas, nesta ordem, são: material em cache por aparência (chave = conjunto de peças, tinta e
   refino), com MPB só no `_Flash` passageiro e `SetPropertyBlock(null)` no fim; depois o GPU Resident Drawer; depois um LOD de herói.
4. **Estado `static` (QQ-06).** O domain reload está ligado e fica ligado. A regra vale desde já, para ele poder ser desligado depois:
   - todo campo `static` que guarda objeto da Unity ou lista de objetos de cena **must** ser zerado num método
     `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` da própria classe; estado `static` mutável que
     não é objeto (tremor da câmera, `PointIntensity`, `Enabled`) volta ao valor inicial no mesmo método;
   - um helper único `KezorObjects.Release(obj)` destrói o que foi criado em código: `Destroy` no Play, `DestroyImmediate` fora dele, e
     **never** destrói asset persistente (`EditorUtility.IsPersistent` no editor; no build, só o que a classe marcou como criado por ela).
     O que veio de `Resources.Load` só é esquecido;
   - `VolumeProfile` criado em código: destruir cada `VolumeComponent` dele e depois o perfil;
   - a limpeza roda também ao sair do Play (`Application.quitting` e, no editor, `EditorApplication.playModeStateChanged` com
     `ExitingPlayMode`), não só ao entrar;
   - ferramenta de editor que cria objeto fora do Play (o sol do `IconBaker`) **must** destruir o que criou ao terminar;
   - tabelas `static readonly` de dados puros (cores, nomes, ids) ficam como estão;
   - desligar o domain reload é decisão de Alex Lima, depois que o teste de Play duplo (Validation) passar.
5. **Defines (QQ-09).** Código novo usa `Debug.isDebugBuild`, `IntPtr.Size`, `UNITY_ENABLE_CHECKS` ou `UNITY_INCLUDE_INSTRUMENTATION`;
   **nunca** `UNITY_64` nem `DEVELOPMENT_BUILD`. O exemplo de `current-best-practices.md:351` é corrigido.
6. **Gamma fica, sem tonemapping.** É o estado atual e a arte foi ajustada nele. Consequência aceita: a URP converte para linear antes do
   Bloom, então os degraus de emissivo de +11/+13/+15 não dão halos proporcionais, e emissivo muito forte satura para branco. Passar para
   Linear é outra decisão, de Alex Lima, e obriga a reajustar a arte.
7. **Resources fica** enquanto couber no orçamento da Decisão 8. Passar dele reabre a Alternativa 2 (Addressables).
8. **Orçamento e medição.**
   - **Cena e máquina:** PC de referência do ADR-0017, nível **Médio** forçado, 1920×1080, build de desenvolvimento, VSync desligado só no
     teste, vila à noite com 100 heróis equipados (refino +15, asas) à vista, criados pelo instrumento de teste do ADR-0017.
   - **Quadro (CPU, 16,6 ms para 60 fps):** render (culling, envio e luzes da URP na thread principal) ≤ 5,0 ms; interface ≤ 2,5 ms
     (ADR-0017); jogo, rede, animação (`KezorAnim`, `SkinRig`) e luzes de cenário ≤ 7,0 ms; folga ≥ 2,1 ms. **GPU** ≤ 12 ms pelo
     `FrameTimingManager`. Mediana e p95 de 300 quadros, por `ProfilerRecorder`.
   - **Memória e abertura:** `resources.assets` + `.resS` no Build Report ≤ 1,5 GB; "Total Committed" do Memory Profiler na vila depois de
     5 min ≤ 3 GB; do clique no `.exe` até a tela de login ≤ 10 s na segunda execução, em SSD.
   - Os números são provisórios: a primeira captura vira a base. Se a base ficar longe da meta, esta revisão volta para ajuste.
9. **Nível padrão.** `m_PerPlatformDefaultQuality.Standalone` passa de 5 (inválido) para 1 (Médio).

### Consequências da revisão
- **Positivas:** um pipeline só; nenhum caminho que quebra no 6.8; a política de `static` permite desligar o domain reload; o orçamento
  diz o que medir e onde.
- **Negativas:** desmontar o `KezorBloom` mexe em quatro chamadores; todo cache `static` ganha reset e o helper de destruir; os heróis
  continuam fora do SRP Batcher até a medição dizer se precisa mudar.

### Validation da revisão
- Revisão de código: `grep` sem `OnRenderImage`, `Graphics.Blit`, `OnPreRender`, `OnPostRender`, `UNITY_64`, `DEVELOPMENT_BUILD`,
  `_KezorPoint` em `Assets/Scripts`; os três `Kezor_URP_*.asset` com `m_UseSRPBatcher: 1` e `m_SupportsDynamicBatching: 0`;
  `Standalone: 1`.
- EditMode `[UnityTest]` de Play duplo: guarda `EditorSettings.enterPlayModeOptions`, liga `DisableDomainReload`, faz `EnterPlayMode` e
  `ExitPlayMode` duas vezes e conta `Light`, `Volume`, `VolumeProfile`, `Mesh`, `Material`, `Texture2D` e `PanelSettings` com
  `Resources.FindObjectsOfTypeAll`; as contagens depois do 2º Play são iguais às do 1º. No fim, volta a opção. O mesmo teste cobre o
  critério do ADR-0017.
- Frame Debugger na vila: cenário e mundo em lotes do SRP Batcher; heróis fora, contados. Captura em `production/qa/`.
- Visual: refino +11, +13 e +15 lado a lado no `HeroLineup`, comparado com a captura de hoje (a Decisão 6 não muda nada).
- `/perf-profile` com a Decisão 8; resultado em `production/qa/perf-adr-0007-0017-<data>.md`, com mediana, p95, os marcadores e o GPU.

### Open Questions da revisão
- ~~PC de referência: o mesmo do ADR-0017, à espera da confirmação de Alex Lima.~~ Confirmado por Alex Lima em 2026-11-29.
- Instrumento de 100 heróis: definido no ADR-0017 (comando de teste do servidor local).

## Version History

| Date | Author | Changes |
|------|--------|---------|
| 2026-11-29 | Claude (reverse-doc) | ADR inicial a partir do código |
| 2026-11-29 | Alex Lima | Respostas: meta de 100 jogadores por canal, migração para SQL Server, só mouse e teclado no PC (a migração para SQL Server foi trocada depois pela DEC-2: SQLite/MySQL, ADR-0011) |
| 2026-11-30 | Claude | Revisão (Required ADR 9): só URP, passes só com Render Graph, SRP Batcher para o cenário, política de `static`, defines, Gamma, orçamento de quadro (Proposed); corpo corrigido (luzes, Bloom, caminho do shader) |

---

> **Retrofit de 2026-11-30**: as seções abaixo foram acrescentadas sem mudar nada acima.

## Status

Accepted

Aceito por Alex Lima em 2026-11-30 (`/architecture-decision accept`).

O corpo era Reverse-Documented; a revisão de 2026-11-30 está Proposed. Os dois são aceitos juntos com `/architecture-decision accept ADR-0007`.

## Engine Compatibility

Igual à da revisão de 2026-11-30 (acima), com a linha de camada que faltava:

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.6 (6000.6.7f1), URP 17.6 |
| **Domain** | Rendering / Core do cliente |
| **Layer** | Presentation |
| **Knowledge Risk** | HIGH (ver a revisão) |
| **References Consulted** | Os da revisão |
| **Post-Cutoff APIs Used** | `ScriptableRenderPass.RecordRenderGraph`, `RenderGraph.AddRasterRenderPass` (só se um passe próprio for escrito); `FrameTimingManager`, `ProfilerRecorder` |
| **Verification Required** | Os da revisão, mais: o GPU Resident Drawer aceita `SkinnedMeshRenderer`? A referência não diz (`modules/rendering.md:35`); conferir na documentação do 6.6 antes de usar a 2ª alavanca da Decisão 3 nos heróis (`SkinRig.cs`) |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0017 (PC de referência, instrumento de 100 heróis, Decisão 11 sobre `static` da UI), ADR-0009 (Opções de brilho na janela de Opções) |
| **Enables** | Nenhum ADR; a medição de desempenho do cliente (`production/qa/perf-adr-0007-0017-<data>.md`) |
| **Blocks** | Qualquer passe de render próprio; desligar o domain reload |
| **Ordering Note** | A mesma tabela da revisão, repetida aqui no nível `##` para o `adr-dep-graph.sh` e o modo accept lerem. |

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| items-and-forge.md | Brilho de refino e aura de Ascendente | TR-items-006 (ver a revisão) |
| combat-and-skills.md | VFX de skill no cliente | `SkillVfx` dentro do orçamento da Decisão 8 (TR-combat-010) |
| game-concept.md | 60 fps com 100 heróis na tela | Orçamento da Decisão 8 (TR-platform-007), junto com o ADR-0017 |
| systems-index.md (24) | Visual do herói montado do snapshot | `Gear`, MPB e orçamento (TR-platform-008) |

## Date

2026-11-30 (revisão; o corpo foi documentado do código em 2026-11-29)
