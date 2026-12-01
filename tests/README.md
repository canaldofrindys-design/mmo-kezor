# Test Infrastructure

**Engine**: Unity 6.6 (6000.6.7f1), URP 17.6; servidor dedicado em .NET 8
**Test Framework**: Unity Test Framework 1.8.0 (pacote embutido do editor, ver `Packages/packages-lock.json`) e NUnit 3.14 no `dotnet test`
**CI**: `.github/workflows/tests.yml` (Unity, EditMode e PlayMode) e `.github/workflows/testes.yml` (`dotnet test` e build do servidor)
**Setup date**: 2026-11-30

## Directory Layout

Os testes de unidade e integração ficam na raiz de testes da Unity, porque a Unity só compila `Assets/` e `Packages/`:

```
Assets/Tests/
  EditMode/       # Kezor.Tests.asmdef: regras do Kezor.Core (sem Play). Também compilados pelo dotnet em Build/Tests
  PlayMode/       # Kezor.PlayModeTests.asmdef: cliente rodando (render, UI, cena)
tests/
  smoke/          # Lista de caminhos críticos para o /smoke-check
```

```
production/qa/
  evidence/       # Capturas e registros de teste manual assinados
```

> **A evidência manual fica em `production/qa/evidence/`, não em `tests/`**: é lá que todo consumidor lê.

## Running Tests

Sem Unity (rápido; é o que o `testes.yml` roda):
```
dotnet test Build/Tests/Kezor.Tests.csproj -v minimal
```

Com o editor (use o executável do editor; `Unity` no `PATH` pode ser outra ferramenta):
```
"C:/Program Files/Unity/Hub/Editor/6000.6.7f1/Editor/Unity.exe" -batchmode -runTests -projectPath . -testPlatform EditMode -testResults test-results/editmode.xml
"C:/Program Files/Unity/Hub/Editor/6000.6.7f1/Editor/Unity.exe" -batchmode -runTests -projectPath . -testPlatform PlayMode -testResults test-results/playmode.xml
```
- Saída **0**: todos passaram. **2**: algum falhou. **1** (erro de compilação, sem arquivo de resultado), **3** (execução falhou),
  **4** (`-testPlatform` desconhecido) ou qualquer outro valor diferente de 0: FAIL.
- Apague `test-results/editmode.xml` (e o `playmode.xml`) antes de cada execução, para nunca ler um resultado velho.
- Leia o `<test-run>` do arquivo: `testcasecount="0"` quer dizer que nada foi compilado ou achado. Isso é "não avaliado", nunca "passou".
- Não ponha `-quit`: o `-runTests` sai sozinho.
- Uma execução EditMode não roda os testes de `Assets/Tests/PlayMode/`; o `/smoke-check` roda as duas.

## Test Naming

Classe `[System]Tests` em `[System]Tests.cs`, método `[Scenario]_[Expected]`
— `CombatTests.cs` → `BaseAttack_ReturnsExpectedDamage()` (`.claude/rules/test-standards.md`).

Teste de EditMode que entra no `Kezor.Core` não pode usar `UnityEngine`: ele também é compilado pelo `dotnet test`.
