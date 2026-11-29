# Kezor: guia para o Claude

## Engine
- **Unity 6** (`6000.6.7f1`, ver `ProjectSettings/ProjectVersion.txt`). Não mude a versão do editor sem pedido.
- Render: **URP 17.6** (`com.unity.render-pipelines.universal`). Shaders próprios em `Assets/Shaders/` precisam funcionar no URP.
- Entrada: `activeInputHandler: 0` (Input Manager antigo). O cliente usa `UnityEngine.Input`; o Input System só entra via define `KEZOR_INPUTSYSTEM`.
- C#: `-nullable:enable` (`Assets/csc.rsp`), API .NET Standard 2.1.
- Integração com o editor: **MCP for Unity** (`com.coplaydev.unity-mcp`), conectado por `Tools/Conectar-UnityMCP.ps1`. Blender por `Tools/Conectar-BlenderMCP.ps1`.

## Arquitetura (resumo; detalhes em `docs/ARQUITETURA.md`)
- `Assets/Scripts/Core/` (**Kezor.Core**, `noEngineReferences`): toda regra de jogo, servidor autoritativo e protocolo. **Nunca** use `UnityEngine` aqui; tem que compilar no `dotnet` puro.
- `Assets/Scripts/Client/` (**Kezor.Client**): só visual, HUD e entrada. Não decide resultado de nada; envia intenções de texto ao servidor.
- `Assets/Scripts/Editor/` (**Kezor.Editor**): menu "Kezor" e ferramentas de editor (ex.: `IconBaker`).
- `Assets/Tests/EditMode/`: testes NUnit da Core.
- Regra nova de jogo → Core + teste. Comando novo → servidor valida tudo (posição, alcance, custo, área segura).

## Comandos
- Testes (sem Unity): `dotnet test Build/Tests/Kezor.Tests.csproj -v minimal` (o mesmo que o CI em `.github/workflows/testes.yml`, .NET 8).
- Checar se o cliente compila fora do Unity: `dotnet build Build/ClientCheck/ClientCheck.csproj`.
- Servidor dedicado: `cd Build && dotnet run --project Headless -- 55901 [--gm]`.
- No Unity: Test Runner ▸ EditMode; menu Kezor ▸ Criar cena do jogo / do servidor dedicado.

## Convenções
- Textos do jogo, comentários e docs em **português do Brasil**. Formatação de números com cultura invariável no protocolo.
- Todo arquivo novo em `Assets/` precisa do `.meta` gerado pelo Unity; não apague `.meta` de arquivos existentes.
- Não versionar `Library/`, `Temp/`, `Logs/`, `UserSettings/` nem builds (já no `.gitignore`).
- Arte, nomes, itens e monstros são originais: não copie assets, nomes ou visual de jogos existentes. Créditos de modelos licenciados em `docs/CREDITOS.md`.
- Fontes de arte (Blender) ficam em `Art/`; capturas de prévia vão para `Art/previews`.
