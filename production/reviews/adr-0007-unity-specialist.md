# Revisão do ADR-0007 (render URP e shader único), seção "Revisão de 2026-11-30": unity-specialist

- **ADR:** `docs/architecture/adr-0007-render-urp-shader-unico.md`, seção "Revisão de 2026-11-30" (Proposed)
- **Revisor:** unity-specialist (URP 17 / Unity 6), Unity 6.6 (6000.6.7f1), URP 17.6
- **Data:** 2026-11-30
- **Lido:** `MuProtoUnity/Assets/Scripts/Client/{KezorUrp,KezorBloom,LocalLights,ModelLibrary,LowPoly,Effects,Gear,SkillVfx,HeroLineup}.cs`,
  `Editor/IconBaker.cs`, `Resources/Shaders/KezorLowPoly.shader`, `Settings/{Kezor_URP_Medio,Kezor_Renderer}.asset`,
  `ProjectSettings/{EditorSettings,QualitySettings}.asset`, `docs/engine-reference/unity/*`; por grep também `EntityView.cs`,
  `KezorGame.cs`, `UI/SelectScreen.cs`, `UI/MinimapTexture.cs`, `UI/Windows.cs`; ADR-0017.

## Veredito: **CONCERNS**

A direção está certa para o Unity 6.6: um pipeline só (URP), passe próprio só com Render Graph, SRP Batcher ligado, nada de
`UNITY_64`/`DEVELOPMENT_BUILD`, e uma regra de `static` pensada para desligar o domain reload. Os fatos de configuração conferem
(Forward+, Play Mode, SRP Batcher, `KezorBloom` morto). Mas a Decisão 3 parte de uma premissa falsa sobre `MaterialPropertyBlock`
e o código atual já tira os heróis do SRP Batcher; a lista de luzes e de `static` tem erros e omissões; a regra de reset não cobre
os objetos que as ferramentas de editor criam fora do Play; e o orçamento de quadro, como está escrito, não é medível (VSync ligado
em todos os níveis). Os 5 pontos abaixo se corrigem no texto do ADR, sem mudar a direção.

---

## Achados bloqueantes

### B1. A Decisão 3 trata `MaterialPropertyBlock` como compatível com o SRP Batcher, e o código já usa MPB em todo herói
- Na URP, um renderer com `MaterialPropertyBlock` **sai do SRP Batcher** (vai para o caminho comum de draw call). Não existe "MPB
  onde o SRP Batcher não se quebra": ele sempre quebra para aquele renderer. O shader não tem `UNITY_INSTANCING_BUFFER`, então
  esses renderers também não ganham GPU instancing.
- O código já põe MPB em quase tudo que é herói e efeito:
  - texturas assadas por peça (`_BaseMap`, `_BumpMap`, `_MaskMap`, `_UseMaps`): `Gear.cs:261-269`;
  - tinta de arma: `Gear.cs:403-408`; brilho HDR: `Gear.cs:503-508`; runa e fluxo de refino: `Gear.cs:521-532`;
  - `_Flash` em **todos** os renderers do herói no primeiro golpe, e o bloco fica para sempre, mesmo com `v = 0`:
    `EntityView.cs:389-395`;
  - efeitos: `Effects.cs:24-27`; marcas de chão por quadro: `SkillVfx.cs:228-237`.
- Consequência: com 100 heróis equipados (várias peças cada, e cada peça em ForwardLit + ShadowCaster + DepthNormals por causa do
  SSAO), a vila à noite roda quase toda fora do SRP Batcher. A Validation "os objetos com `Kezor/LowPoly` aparecem como lotes do
  SRP Batcher" vai falhar com o código de hoje, e o orçamento da Decisão 7 fica ameaçado por CPU de envio.
- **Correção:** reescrever a Decisão 3:
  1. Variação **estável** por objeto (texturas da peça, tinta de arma, nível de runa/refino, `_Hdr`) vai por **instância de material
     em cache por chave** (ex.: `peça + tinta + nível`), criada uma vez e reaproveitada. O SRP Batcher junta materiais diferentes do
     mesmo shader e da mesma variante sem custo extra; o que ele não aceita é MPB.
  2. Variação **passageira** (`_Flash` do golpe) pode usar MPB só enquanto dura, e **must** voltar com `r.SetPropertyBlock(null)`
     quando acaba (hoje `EntityView.SetFlash` nunca limpa).
  3. Efeitos de vida curta (`SkillVfx.DecalRun`, `Effects.Spawn`) podem ficar com MPB, com a regra escrita como exceção aceita.
  4. O cache de materiais novos entra na regra de `static` da Decisão 4 (com `Destroy`).
  5. Validation: no Frame Debugger, conferir o motivo de quebra de lote ("different MaterialPropertyBlock") num herói equipado,
     não só "aparece SRP Batch".

### B2. "O que o código faz hoje" tem erros sobre luzes e sobre a lista de `static`
- **Limite por objeto:** "até 8 por objeto (`m_AdditionalLightsPerObjectLimit: 8`)" (`Kezor_URP_Medio.asset:48`) não vale em
  **Forward+** (`Kezor_Renderer.asset:49`, `m_RenderingMode: 2`): o Forward+ usa o laço de luzes em clusters (`_CLUSTER_LIGHT_LOOP`,
  `KezorLowPoly.shader:73`) e ignora o limite por objeto. O "até 8 luzes locais" antigo é o array global do shader antigo
  (`LocalLights.Max = 8`, `LocalLights.cs:14`, enviado em `_KezorPointPos/_KezorPointCol`, `LocalLights.cs:77-78`).
- **"Até 16 `Light` pontuais ao mesmo tempo":** o `PointPool = 16` (`KezorUrp.cs:54`) só conta as luzes do cenário. O
  `SkillVfx.Flash` cria mais até 8 `Light` pontuais por componente (`SkillVfx.cs:244-266`, `MaxLights = 8`), sem passar pelo pool.
  O teto real hoje é 16 + 8 + o sol (e mais um sol escondido, ver B3).
- **Duas iluminações locais em paralelo:** `LocalLights.Upload` acende as 16 `Light` da URP **e** continua mandando as 8 mais perto
  para os globais `_KezorPoint*` (`LocalLights.cs:58-78`). Não consegui conferir se o `KezorLit` (`KezorCommon.hlsl`, fora do
  pacote) ainda soma esses globais; se somar, as 8 mais perto contam duas vezes. O ADR precisa dizer qual das duas vale.
- **Lista de `static` com objetos da Unity, o que falta ou está com nome errado:**
  - `KezorLook._mat` e `KezorLook._occluder` (`LowPoly.cs:135,165`): o material principal do jogo e o do oclusor, `new Material`.
    **Faltam**, e são os mais importantes.
  - `SkillVfx._shader`, `_shaderTried` (`SkillVfx.cs:18-19`), `_quad` (`:188`), `_rock`, `_crystal` (`:478`). O ADR só cita
    `_mats`. O `_shaderTried` é `bool`, mas precisa de reset junto, senão uma falha de shader num Play vale para o seguinte.
  - `Effects._orb`, `_ring`, `_column`, `_arrow` (`Effects.cs:12`) e `_claw` (`Effects.cs:69`): `Mesh` criadas em código. O ADR
    diz só "Effects"; vale nomear.
  - `KezorBloom._mat` (`KezorBloom.cs:21`, `HideAndDontSave`): some com a Decisão 1, mas até lá está na lista de fato.
  - O `_fxMat` é de `GearFx` (`Gear.cs:479`), não de `Gear`. O `_src` é de `StaticBatch` (`ModelLibrary.cs:124`), não de
    `ModelLibrary`; ele usa `Mesh` como chave e guarda só arrays (só limpar).
  - `LocalLights._all` (`LocalLights.cs:16`) é lista de `struct` (posição, cor), não de objetos da Unity. Precisa de reset por ser
    estado de cena, mas está na categoria errada.
  - Estado `static` que não é objeto e também sobrevive sem domain reload: `IsoCamera._shakeAmp/_shakeEnd/_shakeDur`
    (`Effects.cs:225`, comparado com `Time.time`, que volta a 0 a cada Play), `KezorUrp.PointIntensity` (`KezorUrp.cs:56`),
    `LocalLights.Strength` (`LocalLights.cs:22`), `ModelLibrary.Enabled` (`ModelLibrary.cs:15`), `FpsProbe.Average/Worst`
    (`HeroLineup.cs:112`). A regra só fala de objetos da Unity; precisa de uma linha para "estado mutável `static`".
  - Não conferi (fora do pacote): `AmbientFx`, `DetailTextures`, `SkillIcons.Cache`, `CombatAudio`, `TownAmbience`, `KezorAnim._hero`.
- **Correção:** corrigir as duas frases de luz (o Forward+ não tem limite por objeto; o teto inclui o `SkillVfx.Flash`), decidir se
  os globais `_KezorPoint*` ainda são somados na URP, e trocar a lista de `static` pela lista acima, com `arquivo:linha`.

### B3. A regra de `static` (Decisão 4) não cobre editor fora do Play, assets de `Resources` nem o `VolumeProfile`
O que está certo: zerar em `SubsystemRegistration`, `Destroy` no que foi criado em código, só esquecer o que veio de `Resources`.
Faltam as armadilhas que fazem a regra falhar na prática:
1. **Objetos criados fora do Play.** O `IconBaker` (menu "Kezor/Gerar ícones") chama `KezorUrp.SetSun` (`IconBaker.cs:191`). Fora
   do Play, o `Keep` marca o sol como `HideAndDontSave` (`KezorUrp.cs:20-24`). Esse objeto não é destruído ao entrar nem ao sair do
   Play, nem no domain reload. Depois de cada compilação ou Play, o `_sun` volta a `null` e o próximo `SetSun` cria outro: fica um
   sol direcional escondido e aceso no editor, que entra no Play como **segunda luz direcional** (o `FindObjectsByType<Light>` de
   `KezorGame.cs:94` não acha objetos `DontSave`). O `SetSun` no editor também grava `RenderSettings.fog = false` na cena aberta
   (`KezorUrp.cs:49`). `RuntimeInitializeOnLoadMethod` não roda no editor, então a regra proposta não resolve isso.
   **Correção:** o `IconBaker` cria e destrói a própria `Light` num `finally` (como já faz com a câmera, `IconBaker.cs:229`) e não
   chama `KezorUrp.SetSun`; ou o `KezorUrp` ganha um `ReleaseAll()` chamado pelo `IconBaker` no `finally`. Regra no ADR:
   "ferramenta de editor não cria objeto `HideAndDontSave` sem destruí-lo na mesma chamada".
2. **Um helper só para destruir**, com as guardas:
   `if (o == null) return; #if UNITY_EDITOR if (EditorUtility.IsPersistent(o)) return; #endif if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);`
   - `Object.Destroy` fora do Play dá erro (o próprio `HeroLineup.cs:10` avisa que o `Gear` só roda no Play por isso);
   - `Destroy` num asset (prefab de `ModelLibrary._cache`, texturas de `Gear._maps`, o `Shader` de `SkillVfx._shader`) dá erro
     "Destroying assets is not permitted"; `DestroyImmediate(asset, true)` **apaga o arquivo do projeto**. O `IsPersistent` protege
     contra um cache que mistura os dois tipos.
3. **`VolumeProfile` criado em código** (`KezorUrp.cs:131`): o `p.Add<Bloom>` e `p.Add<Vignette>` criam `VolumeComponent`, que são
   `ScriptableObject` separados. Destruir o perfil não destrói os componentes: é preciso
   `foreach (var c in p.components) Destroy(c);` e depois `Destroy(p)`. Hoje o perfil e os dois componentes vazam a cada Play.
4. **Quando destruir.** Com domain reload desligado, `SubsystemRegistration` só roda no Play **seguinte**. O teste "Memory Profiler
   sem `Mesh`/`Material`/`Texture2D` órfãos" feito depois de sair do Play vai mostrar os objetos do Play anterior. Destruir ao sair
   (`Application.quitting`, que roda ao sair do Play no editor, ou `EditorApplication.playModeStateChanged == ExitingPlayMode`) e
   **também** zerar no `SubsystemRegistration` como rede de segurança.
5. Os `GameObject` com `DontDestroyOnLoad` (sol, luzes, `Volume`) já são destruídos pelo Unity ao sair do Play; o `== null` da Unity
   do `KezorUrp` já se recupera deles (`KezorUrp.cs:33,79,124`). Para esses, só zerar basta. O que vaza de verdade são os assets
   em memória sem cena (`Material`, `Mesh`, `Texture2D`, `VolumeProfile`) e os `HideAndDontSave`. O texto deve separar os dois
   casos.
6. `static readonly List<…>` não pode ser reatribuído: o reset faz `.Clear()` (ex.: `_points`, `KezorUrp.cs:57`).
7. Desde o 6.4, `Object.Destroy` chama `OnDisable` nos filhos (`breaking-changes.md`, 6.4). Um reset que destrói a raiz das luzes
   não deve repetir o `OnDisable` à mão.

### B4. O orçamento de quadro (Decisão 7) não é medível como está escrito
- **VSync ligado nos três níveis** (`vSyncCount: 1`, `QualitySettings.asset:32,85,138`). Num monitor de 60 Hz a mediana é sempre
  16,6 ms, seja qual for a folga. "60 fps de mediana" não mede nada com VSync.
- **"Qualidade Médio" não é o que roda.** `m_CurrentQuality: 2` (Alto) no editor (`QualitySettings.asset:7`), e
  `m_PerPlatformDefaultQuality.Standalone: 5` (`:182`) aponta para um nível que não existe (só há 3: `:10,63,116`). O ADR-0017 fala em
  "qualidade padrão do jogo" e "build de desenvolvimento"; este ADR fala em "Médio" e não diz o tipo de build.
- **"`PlayerLoop` de render, culling e envio"** não é um marcador do Profiler. "Memória de `Resources` carregada" não é uma
  categoria do Memory Profiler (o Unity não separa por origem). "Abrir o jogo até o login" não diz se é a frio ou a quente.
- O `FpsProbe` atual mede média de 2 s e o pior quadro (`HeroLineup.cs:110-119`), não mediana de 300 quadros.
- **Correção** (texto para a Decisão 7):
  - teste com `QualitySettings.vSyncCount = 0` e `Application.targetFrameRate = -1`, nível forçado com
    `QualitySettings.SetQualityLevel(1)` (Médio), build de desenvolvimento como no ADR-0017, 10 s de aquecimento e 300 quadros;
  - tempos pelo `FrameTimingManager` ("Frame Timing Stats" ligado no Player): `cpuMainThreadFrameTime`, `cpuRenderThreadFrameTime`,
    `gpuFrameTime`; mediana **e** p95 (ex.: p95 ≤ 20 ms), senão o engasgo some na mediana;
  - "render na thread principal" pelo `ProfilerRecorder` no marcador de topo do SRP (no Profiler aparece como
    `RenderPipelineManager.DoRenderLoop_Internal()`; conferir o nome no 6.6) e não por `PlayerLoop`;
  - memória: `ProfilerRecorder` de "Total Used Memory", "Texture Memory" e "Mesh Memory" na vila, mais o tamanho do
    `resources.assets` no Build Report;
  - abertura: do início do processo (`Time.realtimeSinceStartup` no primeiro quadro do login), a frio (depois de reiniciar a máquina)
    e a quente, as duas anotadas;
  - corrigir o `Standalone: 5` para um nível válido e dizer qual é o padrão do jogo, igual nos dois ADRs.
- A soma da thread principal precisa fechar com o ADR-0017 (UI ≤ 1,0 ms + layout ≤ 1,5 ms): vale uma linha com a divisão dos
  16,6 ms (render, UI, rede e jogo).

### B5. O espaço de cor Gamma é uma decisão de render não registrada, e muda o bloom HDR
- O ADR afirma Gamma, mas a única evidência no pacote é o comentário de `KezorUrp.cs:137`; o `ProjectSettings.asset`
  (`m_ActiveColorSpace`) não está no pacote. Citar o arquivo e a linha.
- Efeitos de Gamma que o ADR precisa registrar:
  - A URP faz o pós em linear: num projeto Gamma, o bloom e o uber convertem o buffer para linear antes do limiar e voltam depois
    (conferir nos shaders de Bloom e UberPost do pacote 17.6). O limiar 1,0 não muda (1 vira 1), mas o excesso acima de 1 cresce
    mais ou menos como uma potência de 2,2. Assim os degraus `_Hdr` de +11/+13/+15 (0,5/1,0/1,5, `Gear.cs:497`) e o
    `emis = 1,5 × (1 + _Hdr)` do shader (`KezorLowPoly.shader:181`) dão halos bem diferentes entre si, não proporcionais.
  - Sem tonemapping (`KezorUrp.cs:137`), tudo acima de 1 que não vira halo é cortado por canal na saída: cor emissiva forte vira
    branco e muda de tom. Bloom HDR e falta de tonemapping estão ligados e devem ser decididos juntos.
  - A luz da URP (sol, 16 pontuais com `PointIntensity = 3`) é somada em valores Gamma: a queda com a distância fica mais dura que
    o previsto pela URP, e mudar para Linear depois quer dizer reajustar toda a arte de cor de vértice e todas as intensidades.
  - Saída HDR para monitor HDR exige Linear.
- **Correção:** um item na "Decisão da revisão": "Gamma fica; sem tonemapping; o bloom é ajustado em Gamma", com a consequência
  (troca para Linear = reajuste da arte) e uma Validation simples: captura da arma +11/+13/+15 lado a lado na vila à noite,
  conferida por arte.

---

## Achados não bloqueantes

1. **`KezorBloom` morto: confirmado, mas o desmonte perde comportamento.** O `Scale` e o `Threshold` por câmera
   (`SelectScreen.cs:127-128`: 0,85 e 1,1; `HeroLineup.cs:63`: 0,85) não têm efeito na URP; o `scale` de `EnsurePost` nem é usado
   (`KezorUrp.cs:116`). Ou se aceita um bloom só para todas as câmeras, ou a tela de seleção ganha um `Volume` próprio com
   `volumeLayerMask`. O limiar do Built-in era 1,05 com joelho 0,5 (`KezorBloom.cs:17`); o da URP está em 1,0 (`KezorUrp.cs:134`).
2. **Quem chama `Attach`:** além de `SelectScreen` e `HeroLineup`, o `KezorGame.cs:90-91` (`LoadPrefs` e `Attach`). As Opções não
   chamam `Attach`; usam `On`, `Intensity` e `Save` (`Windows.cs:776-780,807`). Corrigir a frase das Consequências.
3. **`Shader.Find("Standard")`** em `LowPoly.cs:145` é resto do Built-in; sai junto na Decisão 1 (troca por erro claro).
4. **`Camera.Render()`** em `IconBaker.cs:222` e `HeroLineup.cs:75,93` funciona na URP, mas o caminho atual do SRP é
   `RenderPipeline.SubmitRenderRequest` (`UniversalRenderPipeline.SingleCameraRequest`). Conferir na documentação do 6.6 antes de
   trocar; não é urgente.
5. **`IconBaker` sem o fallback do Built-in: funciona.** O material vem de `Kezor/LowPoly` (`Fallback Off`,
   `KezorLowPoly.shader:282`) e a URP é a do projeto. No editor ela usa o asset do nível atual (`m_CurrentQuality: 2`, Alto), não o
   Médio; os ícones não passam pelo `Volume` (o `IconBaker` não chama `EnsurePost`). Só o problema do sol escondido (B3).
6. **Custo que o orçamento precisa considerar:** SSAO ativo com fonte DepthNormals (`Kezor_Renderer.asset:67-74`), o que faz um
   pré-passe de profundidade e normais de todos os opacos (100 heróis de 20–25k triângulos passam por ForwardLit, ShadowCaster e
   DepthNormals); MSAA 2× (`Kezor_URP_Medio.asset:28`) **e** SMAA na câmera (`KezorUrp.cs:122`), dois antisserrilhados. Se a GPU não
   fechar nos 12 ms, esses dois vêm antes do LOD de herói.
7. **`multi_compile_instancing` e `enableInstancing = true`** (`KezorLowPoly.shader:70,212,245,267`; `LowPoly.cs:146`;
   `SkillVfx.cs:39`): com SRP Batcher ligado e sem propriedades instanciadas, só dobram as variantes. Tirar, ou declarar
   `UNITY_INSTANCING_BUFFER` se houver uso de `RenderMeshInstanced`.
8. **GPU Resident Drawer** está desligado (`m_GPUResidentDrawerMode: 0`, `Kezor_URP_Medio.asset:85`) e o shader não tem
   `DOTS_INSTANCING_ON`. Vale uma linha no ADR ("fora por enquanto") para não ser ligado sem trocar o shader.
9. **Decisão 2 (Render Graph):** está certa. Sugestões: dizer que "API legada" na URP quer dizer `ScriptableRenderPass.Execute`,
   `Configure` e `OnCameraSetup`; que blit de tela cheia usa `Blitter` ou `RenderGraphUtils.AddBlitPass`; e que
   `RenderPipelineManager.beginCameraRendering` serve para pôr globais, nunca para desenhar. Só há um renderer na lista do Médio
   (`Kezor_URP_Medio.asset:19-20`); conferir que Baixo e Alto usam o mesmo `Kezor_Renderer`, senão a feature precisa entrar nos dois.
   O SSAO já é um `ScriptableRendererFeature` da própria URP (`Kezor_Renderer.asset:27-28`); "nenhum passe próprio" continua certo.
10. **Defines (Decisão 5):** conferido, nenhum `UNITY_64`/`DEVELOPMENT_BUILD` nos scripts nem no shader. Mas o
    `docs/engine-reference/unity/current-best-practices.md:351` ainda ensina `#if UNITY_EDITOR || DEVELOPMENT_BUILD`; corrigir a
    referência para não induzir código novo.
11. **`MinimapTexture`** cria `Texture2D` com `HideAndDontSave` (`UI/MinimapTexture.cs:18`): isso vaza a cada Play **hoje**, mesmo com
    domain reload ligado (assunto do ADR-0017, mas é o mesmo caso do B3).
12. **Nome do arquivo de origem:** o cabeçalho cita `Assets/Shaders/KezorLowPoly.shader` (linha 3); o caminho é
    `Assets/Resources/Shaders/KezorLowPoly.shader`.

---

## O que conferi
- **Play Mode:** `m_EnterPlayModeOptionsEnabled: 1` e `m_EnterPlayModeOptions: 0` (`EditorSettings.asset:29-30`). Com a opção ligada
  e as flags em `None` (0), o Unity recarrega domínio **e** cena. **Correto.** (O padrão novo do 6.6 é "Reload Scene only",
  `breaking-changes.md`, 6.6.)
- **Forward+:** `m_RenderingMode: 2` (`Kezor_Renderer.asset:49`); 0 = Forward, 1 = Deferred, 2 = Forward+. **Correto.** O shader usa
  `_CLUSTER_LIGHT_LOOP`, o nome atual (`KezorLowPoly.shader:73`).
- **SRP Batcher e dynamic batching:** `m_UseSRPBatcher: 1`, `m_SupportsDynamicBatching: 0` (`Kezor_URP_Medio.asset:72-73`).
  **Correto para o Médio**; Baixo e Alto não estão no pacote.
- **Shader compatível com o SRP Batcher:** as 16 propriedades que não são textura (`KezorLowPoly.shader:9-24`) estão todas no
  `CBUFFER_START(UnityPerMaterial)` (`:32-43`), declarado no `HLSLINCLUDE`, então o layout é igual nos 4 passes. As 3 texturas ficam
  fora (correto), e nenhum `_ST` é usado. **Correto.** Os globais `_NoiseMap`, `_KezorSeeTarget`, `_KezorDetailOn`, `_KezorEmissive`
  vêm de `KezorCommon.hlsl`, fora do pacote (não conferido). `KezorTerrain` e `KezorFx` não estão no pacote (não conferidos).
  Confirmar no Inspector do shader ("SRP Batcher: compatible").
- **Pipeline nos 3 níveis:** três `customRenderPipeline` com GUIDs diferentes (`QualitySettings.asset:51,104,157`). Sem os `.meta`
  não dá para ligar os GUIDs aos nomes `Kezor_URP_*`, e o `GraphicsSettings.asset` não está no pacote. **Não verificado.**
- **Gamma:** só o comentário de `KezorUrp.cs:137`. **Não verificado** (B5).
- **Nenhum passe próprio:** grep sem `ScriptableRenderPass`, `RecordRenderGraph`, `CommandBuffer`, `OnPreRender`, `OnPostRender`,
  `RenderPipelineManager` em `Assets/Scripts`; o único `OnRenderImage`/`Graphics.Blit` é o `KezorBloom.cs:60-79`. Pós num `Volume`
  global (`KezorUrp.cs:124-143`). **Correto.**
- **`KezorBloom` morto na URP:** `Attach` desliga o componente quando `KezorUrp.Active` (`KezorBloom.cs:45`), e a URP nunca chama
  `OnRenderImage`. O `Shaders/KezorBloom` nem está em `Resources/Shaders` no pacote. `RefreshPost` lê `On`/`Intensity`
  (`KezorUrp.cs:148-153`). **Correto** (ver não bloqueante 1).
- **`PointPool`:** `const int PointPool = 16` (`KezorUrp.cs:54`), usado em `LocalLights.cs:58`. **Correto, mas incompleto** (B2).
- **`IconBaker` sem o fallback do Built-in:** funciona (não bloqueante 5), com o vazamento do sol (B3).
- **`Resources.Load`:** no pacote são 15 chamadas em 14 linhas; o ADR diz 18 (`Models.cs`, `WorldBuilder.cs` e outros não estão no
  pacote). **Não verificado.** **Sem `LODGroup`:** grep. **Correto.**
- **Defines:** grep sem `UNITY_64`/`DEVELOPMENT_BUILD` em `Assets/Scripts` e no shader. **Correto.**
- **PC de referência:** o ADR-0017 (linhas 39-41) fala em "qualidade padrão do jogo" e "build de desenvolvimento"; este ADR fala em
  "Médio" e não diz o tipo de build (B4).
- Não verificado: medições no Profiler; os assets Baixo e Alto; `GraphicsSettings.asset`; `ProjectSettings.asset`.
