# Claude Code Game Studios -- Game Studio Agent Architecture

Indie game development managed through 49 coordinated Claude Code subagents.
Each agent owns a specific domain, enforcing separation of concerns and quality.

## Technology Stack

- **Engine**: Unity 6.6 (editor `6000.6.7f1`, `ProjectSettings/ProjectVersion.txt`)
- **Language**: C# 9 (`-nullable:enable` in `Assets/csc.rsp`), API .NET Standard 2.1
- **Version Control**: Git with trunk-based development (GitHub `canaldofrindys-design/mmo-kezor`)
- **Build System**: Unity Build Pipeline (Windows x64 player); dedicated server and tests via .NET 8 (`Build/*.csproj`)
- **Asset Pipeline**: Unity Asset Import Pipeline + `Resources.Load` (no Addressables); models from Blender (`Art/`)

> **Note**: Engine-specialist agents exist for Godot, Unity, and Unreal with
> dedicated sub-specialists. Use the set matching your engine.

## Project Structure

@.claude/docs/directory-structure.md

## Engine Version Reference

<!-- ENGINE-REFERENCE-IMPORT: the line under this comment is engine-specific,
     and there is none until an engine is set. /setup-engine, the grow's record
     step and /project-settings (engine.name) write
     @docs/engine-reference/<engine>/VERSION.md here for the chosen engine. Skills
     that need the pinned version read that file on demand either way. -->
@docs/engine-reference/unity/VERSION.md


## Technical Preferences

`project.yaml` at the repo root is the primary config store — engine, specialists,
naming, platform, performance, modes. Skills resolve it via `resolve_config`
(see `.claude/docs/config-resolution.md`).

`.claude/docs/technical-preferences.md` is the **legacy fallback**, read on demand
when a key is absent from `project.yaml`. It is not imported here: before
`/setup-engine` runs it is almost entirely `[TO BE CONFIGURED]` placeholders, and
after it runs `project.yaml` holds the real values.

## Coordination Rules

@.claude/docs/coordination-rules.md

## Collaboration Protocol

**User-driven collaboration, not autonomous execution.**
Every task follows: **Question -> Options -> Decision -> Draft -> Approval**

- Agents MUST ask "May I write this to [filepath]?" before using Write/Edit tools
  (exempt: `active.md` appends, agent memory, a subagent's new file at the path
  its orchestrating skill named; see `.claude/rules/agent-memory.md`)
- Agents MUST show drafts or summaries before requesting approval
- Multi-file changes require explicit approval for the full changeset
- No commits without user instruction
- A skipped or dismissed question is not an answer: act on nothing, re-ask in
  plain text and wait
- Started outside this file's folder? Warn first: hooks, deny rules and the
  ask-first mode load only when Claude Code starts here

See `docs/COLLABORATIVE-DESIGN-PRINCIPLE.md` for full protocol and examples.

> **First session?** Say "make me a game" (`/prototype`), or run `/start` to begin
> the guided onboarding flow.

## Coding Standards

@.claude/docs/coding-standards.md

## Context Management

Read `.claude/docs/context-management.md` on demand — it is a reference, not
session context. Two of its conventions are load-bearing and cited by name
elsewhere in the repo, so they are restated here rather than lost:

- **`production/session-state/active.md` is the session checkpoint.** The file is
  the memory, not the conversation. Read it first after any compaction, crash, or
  `/clear`.
- **Helpers in `.claude/scripts/` emit observations, never verdicts.** A script
  that scores or judges will eventually contradict a mode or override it cannot
  see. (Cited by `artifact-check.sh` and `adr-dep-graph.sh`.)

## Kezor — projeto

ARPG online isométrico (fantasia sombria mid poly estilizada) com servidor autoritativo. Visão geral em `README.md`;
arquitetura em `docs/ARQUITETURA.md`, regras e números em `docs/DESIGN.md`, interface em `docs/UI_GUIDE.md`.
Escreva textos do jogo, comentários e documentação em **português (pt-BR)**.

| Item | Valor |
|---|---|
| Render | **URP 17.6** (`com.unity.render-pipelines.universal`), Render Graph |
| Shader | `Assets/Shaders/KezorLowPoly.shader` (`Kezor/LowPoly`): cor por vértice, alfa < 0,5 = emissivo |
| Interface | **UI Toolkit** (arte e ícones gerados por código: menu Kezor) |
| Entrada | **Input Manager (Old)** (`activeInputHandler: 0`, `UnityEngine.Input` via `InputK.cs`). Input System só com `KEZOR_INPUTSYSTEM` (pacote não instalado) |
| Testes | `com.unity.test-framework` 1.1.33 (EditMode, NUnit) |
| Integração | `com.coplaydev.unity-mcp` v10.3.0 (`Tools/Conectar-UnityMCP.bat`); Blender MCP: `Tools/Conectar-BlenderMCP.bat` |
| Plataforma | Windows x64 (cliente); servidor dedicado Linux x64 (.NET 8) |

Não troque a versão do editor, o pipeline de render nem o modo de entrada sem pedir.

### Assemblies
- `Kezor.Core` (`Assets/Scripts/Core`): regras em **C# puro, sem UnityEngine** (`noEngineReferences: true`). Roda no cliente, no servidor e nos testes.
- `Kezor.Client` (`Assets/Scripts/Client`): MonoBehaviours, rede, HUD, mundo, modelos. Depende de Core e da URP.
- `Kezor.Editor` (`Assets/Scripts/Editor`): menu **Kezor**, importação de modelos, geração de ícones.
- `Kezor.Tests` (`Assets/Tests/EditMode`): testes NUnit; só referenciam Core.

O servidor é autoritativo: regra nova vai em `Core/Server`; o cliente só mostra o estado (`Core/Net/ClientState.cs`).
O cliente não decide resultado de nada: envia intenções de texto ao servidor. Regra nova de jogo → Core + teste.
Comando novo → o servidor valida tudo (posição, alcance, custo, área segura). Números no protocolo com cultura invariável.

### Comandos (fora do Unity, .NET 8 SDK)
```
dotnet test Build/Tests/Kezor.Tests.csproj -v minimal
cd Build && dotnet run --project Headless -- 55901 --gm-account SuaConta
dotnet build Build/ClientCheck/ClientCheck.csproj
```
No Unity: Window ▸ General ▸ Test Runner ▸ EditMode. Menu Kezor ▸ Criar cena do jogo / do servidor dedicado. Para jogar: ligue `Tools/Iniciar-Servidor.bat` e dê Play em qualquer cena. Comandos batch do editor em `project.yaml` (`commands.*`).

### Convenções
- Todo arquivo novo em `Assets/` precisa do seu `.meta`; não apague `.meta` de arquivos existentes.
- Não versionar `Library/`, `Temp/`, `Logs/`, `UserSettings/` nem builds (já no `.gitignore`).
- Arquivos `.cs` em `Core` entram no build do servidor e dos testes (globs nos `.csproj` de `Build/`).
- Modelos: fonte em `Art/`, exportados para `Assets/Resources/Models/<Classes|Monsters|Npcs|Environment>/`, carregados com `Resources.Load`. Capturas de prévia vão para `Art/previews`.
- Conteúdo 100% original: nada copiado de outros jogos. Créditos em `docs/CREDITOS.md`.
- Há um build antigo do cliente versionado em `Build/` (`MuProtoUnity.exe` e pastas do player) e builds locais em `Builds/`. Não adicione nem atualize builds sem pedir; `Build/Publish/`, `bin/` e `obj/` ficam fora do git.
