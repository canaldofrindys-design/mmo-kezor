# Kezor — guia para o Claude

ARPG online isométrico (fantasia sombria low poly) com servidor autoritativo. Visão geral para jogadores em `README.md`;
arquitetura em `docs/ARQUITETURA.md`, regras e números em `docs/DESIGN.md`, interface em `docs/UI_GUIDE.md`.
Escreva textos do jogo, comentários e documentação em **português (pt-BR)**.

## Engine
| Item | Valor |
|---|---|
| Engine | **Unity 6** — editor fixado em `6000.6.7f1` (`ProjectSettings/ProjectVersion.txt`) |
| Linguagem | C# 9 (`LangVersion 9.0`), `nullable` ligado (`Assets/csc.rsp`: `-nullable:enable`) |
| API | .NET Standard 2.1 (`apiCompatibilityLevel: 6`) |
| Render | **URP 17.6** (`com.unity.render-pipelines.universal`), `Assets/Settings`, `UniversalRenderPipelineGlobalSettings.asset` |
| Shader | `Assets/Shaders/KezorLowPoly.shader` (`Kezor/LowPoly`): cor por vértice, alfa < 0,5 = emissivo; material único para todos os modelos |
| Interface | **UI Toolkit** (arte e ícones gerados por código: menus Kezor ▸ Gerar arte da UI / Gerar ícones) |
| Entrada | **Input Manager (Old)** (`activeInputHandler: 0`, `UnityEngine.Input` via `InputK.cs`). O Input System é opcional: só compila com `KEZOR_INPUTSYSTEM` |
| Testes | `com.unity.test-framework` 1.1.33 (EditMode, NUnit) |
| Integração | `com.coplaydev.unity-mcp` v10.3.0 (MCP for Unity; ligar com `Tools/Conectar-UnityMCP.bat`). Blender MCP: `Tools/Conectar-BlenderMCP.bat` |
| Plataforma alvo | Windows x64 (cliente); servidor dedicado em Linux x64 (.NET 8) |

Não troque a versão do editor, o pipeline de render nem o modo de entrada sem pedir.

## Assemblies
- `Kezor.Core` (`Assets/Scripts/Core`): regras do jogo em **C# puro, sem UnityEngine** (`noEngineReferences: true`).
  Roda no cliente, no servidor dedicado e nos testes. Nunca use `UnityEngine` aqui.
- `Kezor.Client` (`Assets/Scripts/Client`): MonoBehaviours, rede, HUD, mundo, modelos. Depende de Core e da URP.
- `Kezor.Editor` (`Assets/Scripts/Editor`): menu **Kezor**, importação de modelos, geração de ícones.
- `Kezor.Tests` (`Assets/Tests/EditMode`): testes NUnit; só referenciam Core.

O servidor é autoritativo: toda regra nova vai em `Core/Server` e o cliente só mostra o estado (`Core/Net/ClientState.cs`).

## Comandos (fora do Unity, precisa do .NET 8 SDK)
```
dotnet test Build/Tests/Kezor.Tests.csproj -v minimal          # mesmos testes do CI (.github/workflows/testes.yml)
cd Build && dotnet run --project Headless -- 55901 --gm-account SuaConta   # servidor dedicado
dotnet build Build/ClientCheck/ClientCheck.csproj               # checa se o cliente compila (usa as DLLs do Unity 6 instalado no Windows)
```
No Unity: Window ▸ General ▸ Test Runner ▸ EditMode. Para jogar: ligue `Tools/Iniciar-Servidor.bat` e dê Play em qualquer cena.

## Convenções
- Todo arquivo novo em `Assets/` precisa do seu `.meta` (crie junto ou deixe o Unity gerar e commite).
- Arquivos `.cs` em `Core` entram automaticamente no build do servidor e dos testes (globs nos `.csproj` de `Build/`).
- Modelos: fonte em `Art/Kezor_Models.blend` (scripts em `Art/scripts/`), exportados para
  `Assets/Resources/Models/<Classes|Monsters|Npcs|Environment>/` e carregados por `ModelLibrary` com `Resources.Load`.
  Se o FBX faltar, `Models.cs`/`WorldBuilder.cs` caem no modelo procedural.
- Conteúdo 100% original: nada de nomes, arte ou textos copiados de outros jogos. Créditos de assets licenciados em `docs/CREDITOS.md`.
- Há um build antigo do cliente versionado em `Build/` (`MuProtoUnity.exe` e pastas do player). Não adicione nem atualize builds
  sem pedir; `Build/Publish/`, `bin/` e `obj/` ficam fora do git.
