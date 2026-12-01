# TD-ADR: ADR-0007 Render URP, shader único e Resources (revisão de 2026-11-30)

**Revisor:** technical-director · **Data:** 2026-11-30 · **Veredito: CONCERNS**

A revisão responde ao que a `architecture.md` pediu. O item 9 dos Required ADRs pede duas coisas, e as duas estão lá: passe próprio só
com Render Graph (Decisão 2) e a política de `static` (Decisão 4). A QQ-06 tem resposta (sim, reset em `SubsystemRegistration`, com
`Object.Destroy` no que foi criado em código). A QQ-09 tem resposta (o código atual não usa os defines; há regra para o código novo). A
leitura do `EditorSettings` está certa: `m_EnterPlayModeOptionsEnabled: 1` com `m_EnterPlayModeOptions: 0` quer dizer **com** domain
reload. A `architecture.md` diz o contrário, e é ela que precisa de correção.

Os bloqueios estão em seis pontos:

- o PC de referência e o nível de qualidade não batem com o ADR-0017;
- os orçamentos da Decisão 7 não têm justificativa nem forma de medir;
- a validação não roda como está escrita;
- a Decisão 3 parte de uma premissa falsa sobre `MaterialPropertyBlock`, e os heróis já usam isso;
- há erros de fato na seção "O que o código faz hoje" e no corpo antigo, que o `/architecture-review` vai ler como decisão;
- falta a ligação aos requisitos e as dependências (TR-items-006, ADR-0017).

Lido: ADR-0007 inteiro; ADR-0017 (Engine Compatibility, PC de referência, Decisão 11, Performance, Migration Plan, Validation);
`architecture.md` (Engine Knowledge Gap, Module Ownership, TR-items-006, ADR Audit, Traceability, Required ADR 9, QQ-06, QQ-09);
`docs/engine-reference/unity/{breaking-changes,deprecated-apis,current-best-practices}.md`; `KezorUrp.cs`, `KezorBloom.cs`,
`LocalLights.cs`, `ModelLibrary.cs`; e, para conferir, `KezorLowPoly.shader`, `Kezor_URP_Medio.asset`, `Kezor_Renderer.asset`,
`QualitySettings.asset`, `EditorSettings.asset` e `grep` em `Assets/Scripts/Client`.

Limite desta revisão: a cópia que recebi tem só `Kezor_URP_Medio.asset` e não tem `GraphicsSettings.asset`. Não consegui conferir
Baixo, Alto e `m_CustomRenderPipeline`. Também não conferi a contagem de 18 `Resources.Load` (achei 15 linhas nos arquivos enviados).

---

## Blocking findings

### B1. PC de referência e qualidade diferentes do ADR-0017
O ADR-0017 mede "no PC de referência, qualidade padrão do jogo, build de desenvolvimento, vila à noite com 100 heróis de teste". A
Decisão 7 da revisão mede em "qualidade Médio" e não fala do tipo de build. E não existe uma "qualidade padrão" definida no projeto:
`QualitySettings.asset` tem `m_PerPlatformDefaultQuality: Standalone: 5`, mas só há três níveis (0 a 2), e o `m_CurrentQuality` é 2
(Alto). Do jeito que está, as duas medições podem sair de configurações diferentes, e a soma dos orçamentos (UI + render) não vale.

**Correção:**
- Fixar no ADR-0007 o nível que vale para os dois ADRs. Recomendo **Médio**, que é o nível do orçamento, e corrigir
  `m_PerPlatformDefaultQuality` para `Standalone: 1`. Pedir ao ADR-0017 que troque "qualidade padrão do jogo" por "qualidade Médio
  (ADR-0007 Decisão 7)".
- Escrever na Decisão 7: "build de desenvolvimento, Adaptive Performance desligado durante a medição" (`m_UseAdaptivePerformance: 1`
  no asset Médio muda a qualidade no meio da captura).
- Uma captura só para os dois ADRs: mesma cena, mesmos 100 heróis, mesmos 300 quadros, um arquivo em `production/qa/`.

### B2. Orçamentos sem justificativa e sem forma de medir
Os números (5 ms de render na thread principal, 12 ms de GPU, 10 s até o login, 1,5 GB) não vêm de uma medição de base nem de uma
divisão do quadro. O ADR-0017 já gasta até 2,5 ms de CPU com a UI (1,0 ms do `Kezor.UI` + 1,5 ms de layout e repaint). Não se sabe
quanto sobra para jogo, rede, animação (`KezorAnim`, `SkinRig`) e `LocalLights.Upload`. "PlayerLoop de render, culling e envio" não é um
marcador do Profiler. E "memória de `Resources` carregada" não tem instrumento definido.

**Correção:**
- Pôr uma tabela de divisão do quadro de 16,6 ms na CPU: render ≤ 5,0; UI ≤ 2,5 (ADR-0017); jogo, rede e animação ≤ X; folga ≥ 2 ms. A
  soma tem que fechar.
- Nomear os marcadores: na thread principal, `Inl_UniversalRenderPipeline.RenderSingleCameraInternal` (ou o marcador da câmera que o
  Profiler do 6.6 mostrar; conferir na primeira captura e escrever no ADR) mais `LocalLights.Upload` num `ProfilerMarker("Kezor.Lights")`.
  GPU pelo `FrameTimingManager` (ligar "Frame Timing Stats" no Player).
- Memória: trocar "memória de Resources carregada" por duas medidas que dá para tirar: tamanho de `resources.assets` + `.resS` no build
  e "Total Committed" do Memory Profiler na vila depois de 5 min. Dizer o limite de cada uma.
- Abrir o jogo: "do clique no `.exe` até a tela de login, SSD, segunda execução" (ou a primeira, mas escrever qual).
- Marcar os números como provisórios até a primeira captura e escrever que a primeira captura vira a base. Se a base ficar longe da
  meta, o ADR volta para revisão.

### B3. A validação não roda como está escrita
- **100 heróis:** nada diz como eles aparecem na vila. Não há bots (o soak test é do ADR 5, ainda não escrito). **Correção:** nomear o
  instrumento. Pode ser um comando de admin no servidor local que cria 100 heróis equipados (refino +15, asas) em volta da fonte, ou
  uma cena de teste que alimenta o `ClientState` com uma fixture. Usar o mesmo instrumento no ADR-0017.
- **Domain reload desligado "só no teste":** um teste PlayMode não troca essa opção, porque ela é do editor. **Correção:** escrever o
  teste como EditMode `[UnityTest]`. Ele guarda `EditorSettings.enterPlayModeOptions`, liga `DisableDomainReload`, faz
  `yield return new EnterPlayMode()` e `ExitPlayMode()` duas vezes e conta `Light`, `Volume`, `VolumeProfile`, `Mesh`, `Material` e
  `Texture2D` com `Resources.FindObjectsOfTypeAll`. No fim ele volta a opção ao valor de antes. O mesmo teste cobre o critério do ADR-0017
  (janela, placa, `PanelSettings`).
- **Frame Debugger:** com a Decisão 3 corrigida (B4), dizer o que se espera ver: cenário e mundo em lotes do SRP Batcher; heróis com
  `MaterialPropertyBlock` fora deles, com quantos draw calls no máximo. Guardar a captura em `production/qa/`.
- **`/perf-profile`:** dizer o arquivo de saída (ex.: `production/qa/perf-adr-0007-0017-<data>.md`) e os campos: mediana, p95, os
  marcadores do B2 e o GPU.

### B4. A Decisão 3 parte de uma premissa falsa sobre `MaterialPropertyBlock`
"Variação por objeto vai por `MaterialPropertyBlock` só onde o SRP Batcher não se quebra": isso não existe. Um renderer com
`MaterialPropertyBlock` sempre sai do SRP Batcher. E o código já usa isso nos heróis e efeitos: `EntityView.cs:389-395`,
`Gear.cs:261, 403, 503, 521`, `SkillVfx.cs:228`, `Effects.cs:25`. Logo os 100 heróis da Decisão 7 **não** são lotes do SRP Batcher hoje.
Isso é o maior risco do orçamento, e a revisão não o vê.

**Correção:**
- Reescrever a Decisão 3: "Cenário e mundo (malhas do `StaticBatch`, `WorldBuilder`) **must** ficar no SRP Batcher: sem
  `MaterialPropertyBlock`, variação só por cor de vértice. Heróis, monstros e VFX podem usar `MaterialPropertyBlock` (flash de dano,
  tinta, refino). Eles saem do SRP Batcher, e o custo deles entra no orçamento da Decisão 7."
- Na seção "O que o código faz hoje", listar esses usos.
- Na Decisão 7, logo depois de "LOD de herói", pôr a segunda alavanca, se a medição pedir: trocar o MPB dos heróis por instâncias de
  material por aparência (o SRP Batcher aguenta muitos materiais do mesmo shader) ou ligar o GPU Resident Drawer
  (`m_GPUResidentDrawerMode: 0` hoje). Conferir as duas no 6.6 antes.

### B5. Erros de fato que o `/architecture-review` vai ler como decisão
O formato híbrido funciona: o corpo é o registro do código e a revisão vem como Proposed. Mas só funciona se o corpo não disser
coisa falsa, porque o review lê `## Decision` primeiro. Corrigir no lugar, cada um com a marca `[corrigido em 2026-11-30]`:

| Onde | Hoje | Correto |
|---|---|---|
| Cabeçalho "Reverse-documented from" | `Assets/Shaders/KezorLowPoly.shader … Models.cs` | `Assets/Resources/Shaders/KezorLowPoly.shader`, `ModelLibrary.cs` (o carregamento é dele; `Models.cs` é o procedural) |
| Decision, Approach | "luz e névoa globais de shader (até 8 luzes locais à noite)" | Névoa e ambiente por globais `_Kezor*`. Luz pela URP: sol direcional com sombra e até 16 `Light` pontuais (`KezorUrp.PointPool`), as mais perto do foco, somadas pelo Forward+. Na tela de seleção, até 8 (`UploadSet` corta em `LocalLights.Max`). |
| Revisão, "O que o código faz hoje" | "até 8 por objeto (`m_AdditionalLightsPerObjectLimit: 8`). O texto antigo 'até 8 luzes locais' é o limite por objeto" | Errado nas duas partes. No Forward+ (`m_RenderingMode: 2`) o limite por objeto não vale. O "8" antigo é `LocalLights.Max`: o tamanho dos arrays globais `_KezorPointPos`/`_KezorPointCol`, que o `KezorLowPoly.shader` não lê mais (conferir o `KezorTerrain`). |
| Key Implementation Details | "Bloom do pipeline para emissivo > 1" | Bloom e vinheta da URP num `Volume` global criado em código (`KezorUrp.EnsurePost`), threshold 1,0, HDR ligado. O `KezorBloom` (Built-in) não roda na URP. |
| Negative Consequences | "A URP 6.4+ não tem mais Compatibility Mode" | "O Unity 6.4+ (URP 17.4+) não tem mais Compatibility Mode" |
| Validation (corpo) | "`/perf-profile` na vila à noite com 100 jogadores" | "ver Validation da revisão" |
| Version History, linha de Alex Lima | "migração para SQL Server, só mouse e teclado no PC" | Isso não é deste ADR, e "SQL Server" contradiz a DEC-2 (SQLite e MySQL). Tirar a linha ou trocar pelo que Alex respondeu sobre render. Se não respondeu nada, o Decision Makers continua "inferido". |

Mudar também o **Status** para deixar a leitura sem dúvida: `Reverse-Documented (corpo, corrigido em 2026-11-30); Revisão de
2026-11-30: Proposed — onde a revisão e o corpo discordarem, vale a revisão`. Quando a revisão for aceita, juntar as duas partes num
corpo só, com Status Accepted.

### B6. Falta a ligação a requisitos e dependências; a Decisão 1 não tem escopo fechado
- **GDD:** a auditoria marca o ADR-0007 sem "Ligação a GDD" (❌). A rastreabilidade dá TR-items-006 como ✅ por ele, mas o ADR não cita o
  requisito e não fala da "aura de Ascendente". **Correção:** acrescentar na revisão "GDD Requirements Addressed" com TR-items-006
  (brilho de refino +11/+13/+15 e aura de Ascendente pelo emissivo > 1 e Bloom, a partir dos campos do item) e os sistemas 24 e 25.
  Acrescentar também "ADR Dependencies": Depends On ADR-0017 (PC de referência, Decisão 11) e ADR-0009 (UI Toolkit lê as Opções de
  brilho); Enables as stories dos sistemas 24 e 25.
- **Decisão 1:** "`KezorUrp.Active` continua só como guarda para ferramentas de editor que rodam sem pipeline (o `IconBaker` usa a mesma
  URP do projeto)" se contradiz: qual ferramenta roda sem pipeline? **Correção:** dizer o que sai junto com o Built-in. Os ramos `else`
  de `KezorUrp.Shadows`, os arrays globais de `LocalLights` (se o `KezorTerrain` também não os lê) e o shader `KezorBloom`. Dizer também
  o que fica de `Active`. Listar os chamadores que mudam: `KezorGame.cs:90-91`, `SelectScreen.cs:127`, `HeroLineup.cs:63` e
  `Windows.cs:776-808` (Opções). Decidir o `Scale` por câmera: `HeroLineup` põe `bloom.Scale = 0.85f`, mas `EnsurePost(cam, scale)`
  ignora o `scale`. A tela de seleção já perdeu o brilho mais fraco sem ninguém decidir isso. Fica sem (e sai o parâmetro) ou volta com
  um `Volume` local ou uma camada de volume da câmera.

---

## Non-blocking findings

- **N1. Callbacks do `RenderPipelineManager`.** O `deprecated-apis.md` dá esses callbacks como substitutos de `OnPreRender`/`OnPostRender`. A
  Decisão 2 não diz se eles podem ser usados. Sugiro: só para ajustar estado (globais de shader), nunca para desenhar.
- **N2. Alcance da QQ-09.** Estender o `grep` para `*.asmdef` (`defineConstraints`, `versionDefines`), `csc.rsp` e
  `scriptingDefineSymbols` em `ProjectSettings`. E corrigir `current-best-practices.md:351`, que ainda ensina
  `#if UNITY_EDITOR || DEVELOPMENT_BUILD`.
- **N3. `Graphics.Blit`.** A Decisão 2 proíbe "`Graphics.Blit` em câmera", mas a validação proíbe qualquer `Graphics.Blit`. Escolher um
  dos dois. Recomendo proibir em `Assets/Scripts/Client` e permitir em `Assets/Scripts/Editor` (cópia de textura offline).
- **N4. Duas suavizações juntas.** O asset Médio tem `m_MSAA: 2`, e o `EnsurePost` liga SMAA na câmera. São dois custos de GPU para o
  mesmo efeito. Escolher um antes da medição.
- **N5. `VolumeProfile` e seus componentes.** `p.Add<Bloom>` e `p.Add<Vignette>` criam `ScriptableObject`s. O reset do `KezorUrp` tem que
  destruir os componentes e o perfil. Só o `Volume` não basta. Com domain reload desligado, `_volume` vira "null falso" e um perfil novo
  é criado a cada Play.
- **N6. Escopo da regra de `static`.** A Decisão 11 do ADR-0017 fala de "`Kezor.Client` e `Kezor.Client.UI`", e a Decisão 4 daqui
  também cobre `Kezor.Client`. Escrever que a regra geral é a do ADR-0007 e que o ADR-0017 só lista os campos da UI. Escrever também a
  condição para desligar o domain reload: o teste do B3 verde para os dois ADRs e o passo 1 da migração do ADR-0017 feito. A decisão de
  Alex Lima já está certa e bate com o ADR-0017.
- **N7. `StaticBatch._src`.** A revisão chama de `ModelLibrary._src`, mas ele é `StaticBatch._src` (em `ModelLibrary.cs`), um dicionário
  com chave `Mesh`. Entra no reset.
- **N8. Travadas de `Resources.Load`.** A carga é síncrona. O `ModelLibrary.Prefab` carrega no primeiro uso, no meio do jogo. Acrescentar
  à Decisão 6 um limite (ex.: nenhum quadro > 50 ms por carga durante o jogo) ou carregar antes, na tela de carregamento.
- **N9. Plano de migração da revisão.** Falta, como no ADR-0017: (1) `BloomOptions` e sair o `KezorBloom`; (2) resets de `static` e o
  teste EditMode; (3) qualidade padrão e o instrumento dos 100 heróis; (4) a captura. Cada passo com "pronto quando".
- **N10. "References Consulted".** Cita `production/reviews/adr-0007-*.md`, mas a revisão foi escrita antes de existir qualquer review
  desse ADR. Trocar por esta review depois.

---

## Required cross-document edits (`architecture.md`)

Fazer depois de corrigir o ADR. As linhas citadas são as de hoje.

1. **Required ADR 9** (linha 488)
   - Hoje: `9. Revisar ADR-0007: registrar que passes próprios só com Render Graph e a política de estado `static` com Play Mode sem domain reload`
     `(hoje só `KezorGame` usa `[RuntimeInitializeOnLoadMethod]`).`
   - Novo: o mesmo texto, terminando em `… (hoje só `KezorGame` usa `[RuntimeInitializeOnLoadMethod]`). **Escrito: revisão de
     2026-11-30 no ADR-0007 (Proposed)**, com orçamento de quadro e política de defines (QQ-09).`

2. **QQ-06** (linha 517)
   - Hoje: `| QQ-06 | Os caches `static` do cliente precisam ser limpos ao entrar no Play Mode (`[RuntimeInitializeOnLoadMethod]`)? | Média | revisão do ADR-0007 (para `Client/UI`: ADR-0017 Decisão 11) |`
   - Novo: `| QQ-06 | (mesma pergunta) | Média | **Respondida (Proposed)**: sim; ADR-0007 revisão Decisão 4 (regra geral) e ADR-0017 Decisão 11 (campos da UI). O domain reload fica ligado até o teste de Play duplo passar; desligar é decisão de Alex Lima. Fecha quando os dois ADRs forem aceitos |`

3. **QQ-09** (linha 519)
   - Hoje: `| QQ-09 | Defines de build `UNITY_64`/`DEVELOPMENT_BUILD` (aviso no 6.6, removidos no 6.8): conferir no cliente | Baixa | revisão do ADR-0007 |`
   - Novo: `| QQ-09 | (mesma pergunta) | Baixa | **Fechada para o código atual** (conferido em 2026-11-30: nenhum uso em `Assets/Scripts`, shaders, asmdef e defines do projeto). Regra para código novo: ADR-0007 revisão Decisão 5 (Proposed) |`
   - O "asmdef e defines do projeto" só entra depois do `grep` do N2.

4. **Linha do ADR-0007 na tabela de auditoria** (linha 438)
   - Hoje: `| ADR-0007 URP, shader único, Resources | ❌ | URP 17.6 citado | ❌ | sem pass próprio, Render Graph não afeta; falta a política de `static` | ⚠️ |`
   - Novo: `| ADR-0007 URP, shader único, Resources (revisão 2026-11-30, Proposed) | ✅ (na revisão) | Unity 6.6 / URP 17.6 | ✅ TR-items-006 (depois do B6) | nenhum; heróis com `MaterialPropertyBlock` fora do SRP Batcher (risco do orçamento) | ⚠️ até aceitar |`
   - Ajustar também a frase de cima (linha ~432), "nenhum tem a seção Engine Compatibility": acrescentar "(exceto a revisão do ADR-0007)".

5. **Engine Knowledge Gap: Rendering** (linha 31), coluna "Onde toca o Kezor"
   - Hoje termina em: `… então a remoção não quebra nada hoje; o risco volta se um pass próprio for escrito |`
   - Acrescentar: `Regra: ADR-0007 revisão Decisão 2 (só `ScriptableRendererFeature` + `RecordRenderGraph`). Conferido em 2026-11-30: SRP Batcher ligado e dynamic batching desligado; `KezorBloom.OnRenderImage` não roda na URP e sai (Decisão 1).`

6. **Engine Knowledge Gap: Scripting / Play Mode** (linha 33). Esta linha **está errada**.
   - Hoje: `| Scripting / Play Mode | Projeto com `m_EnterPlayModeOptionsEnabled: 1` e `m_EnterPlayModeOptions: 0` (sem recarregar domínio). Campos `static` do cliente sobrevivem entre sessões de Play. | `CombatAudio.I`, caches estáticos de malha e material em `Effects`, `AmbientFx`, `Gear`, `DetailTextures` |`
   - Novo: `| Scripting / Play Mode | O 6.6 entra no Play sem domain reload em projeto novo. Este projeto tem `m_EnterPlayModeOptionsEnabled: 1` com `m_EnterPlayModeOptions: 0`, ou seja, **com** domain reload e scene reload. Os `static` só sobreviveriam se ele fosse desligado. Política: ADR-0007 revisão Decisão 4 e ADR-0017 Decisão 11; desligar é decisão de Alex Lima depois do teste de Play duplo. | `KezorUrp` (sol, luzes, `Volume`), `LocalLights`, `ModelLibrary`/`StaticBatch`, `CombatAudio.I`, caches em `Effects`, `AmbientFx`, `Gear`, `DetailTextures`, `SkillVfx`, `SkillIcons`; UI no ADR-0017 |`
   - Pode descer de HIGH para MEDIUM enquanto o domain reload estiver ligado. Fica a critério de quem edita; se descer, mover a linha.

7. **Engine Knowledge Gap: Asset loading** (linha 40)
   - Hoje: `| Asset loading | `Resources.Load` continua; Addressables mudaram, mas o projeto não usa. | `ModelLibrary.cs` (ADR-0007) |`
   - Novo: `… | `ModelLibrary.cs` (ADR-0007). `Resources` fica enquanto couber no orçamento da revisão (Decisões 6 e 7); passar dele reabre Addressables |`

8. **Engine Knowledge Gap: Build** (linha 41)
   - Hoje: `| Build | Defines `UNITY_64`/`DEVELOPMENT_BUILD` com aviso no 6.6, removidos no 6.8. | Conferir no cliente |`
   - Novo: `| Build | (igual) | Conferido em 2026-11-30: nenhum uso. Código novo usa `Debug.isDebugBuild`/`IntPtr.Size` (ADR-0007 revisão Decisão 5) |`

9. **Module Ownership** (linha 251), Heróis e VFX
   - Hoje: `caches `static` (HIGH com Play Mode sem domain reload)`
   - Novo: `caches `static` (reset pela ADR-0007 Decisão 4; HIGH só se o domain reload for desligado)`
   - Fazer o mesmo na linha 252 (`CombatAudio.I estático (HIGH, mesmo motivo)`).

10. **Document Status** (linhas 5 e 10)
    - `Last Updated: 2026-11-29` → `2026-11-30`.
    - `ADRs Referenced: ADR-0001 a ADR-0009 (Reverse-Documented); …` → acrescentar `; revisão do ADR-0007 de 2026-11-30 (Proposed)`.

11. **Traceability TR-items-006** (linha 447): continua `✅` só se o ADR citar o requisito (B6). Se não citar, fica `⚠️ ADR não cita o requisito`.

Fora da `architecture.md`:
- **ADR-0017:** trocar "qualidade padrão do jogo" por "qualidade Médio (ADR-0007 Decisão 7)" e apontar para o instrumento dos 100 heróis
  do B3.
- **`docs/engine-reference/unity/current-best-practices.md:351`:** trocar o `DEVELOPMENT_BUILD` (N2).
- **`docs/DESIGN.md`:** a pendência "bloom do pipeline Built-in" continua aberta. Corrigir junto com o B5.
