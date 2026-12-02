# Story 001: Realm mínimo: login e sessão única

> **Epic**: Realm e canais
> **Status**: In Review
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M (4–6 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-11-30

## Context

**GDD**: — (técnico, sem GDD; sistema 20)
**Requirement**: `TR-inventory-003`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0010: Realm e canais: um processo com todos os canais
**ADR Decision Summary**: Um processo hospeda todos os canais; cada canal é um `World` com thread própria e o que é do servidor inteiro fica num `Realm` ator, que só conversa por filas de records imutáveis.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.6 (6000.6.7f1); servidor .NET 8 | **Risk**: LOW
**Engine Notes**: Nenhuma API da Unity no Core. No servidor do editor (Play sem domain reload, `m_EnterPlayModeOptions: 0`) as threads de `World`/`Realm` precisam parar com `Join` em `OnDisable`/`OnApplicationQuit`/`beforeAssemblyReload`; sem `Thread.Abort`.

**Control Manifest Rules (this layer)**:
- Required: código novo em `Assets/Scripts/Core/Server/Realm/`; `GameServer` implementa `IWorld` (ADR-0010)
- Required: entre threads só records imutáveis por `ConcurrentQueue`; cada thread lê a caixa no começo do próprio tick (ADR-0010)
- Forbidden: locks na lógica do tick; `UnityEngine` no Core; API .NET 5+ ou C# 10+ no Core (ADR-0001, ADR-0003)
- Guardrail: cada canal mantém o próprio orçamento de tick (~30 Hz); um canal cheio não atrasa outro (ADR-0010, ADR-0014)

---

## Acceptance Criteria

- [x] Existem `IRealm`, `IWorld`, `RealmBuilder` e os records `LoginRequest`/`LoginReply` em `Core/Server/Realm/`, compilando também no `Build/Core` (netstandard2.1, C# 9). Teste: `Core/Server/Realm/` e `dotnet build Build/Core`.
- [x] Com o `Realm` em teste, a mesma conta pede login pelo canal 1 e depois pelo canal 2: o segundo recebe `ERR` "esta conta já está conectada" e o primeiro continua dono. Teste: `RealmTests.SameAccountIsRefusedOnAnotherChannel`.
- [x] Quando a sessão dona sai (`Logout`/desconexão), um novo login da conta passa. Teste: `RealmTests.LogoutOfTheOwnerFreesTheAccount`.
- [x] `RealmBuilder.Build()` zera o estado `static` do Core e um teste chama `Build()` duas vezes seguidas sem herdar sessão da primeira. Teste: `RealmTests.EachBuildStartsEmpty`.

---

## Implementation Notes

Migration Plan passo 1 do ADR-0010. O `Realm` desta story só sabe de contas online e de quem é a sessão dona (`AccountId → SessionId, WorldId`). Baú, ranking, guildas e cerco **não** entram (outros épicos/passos). Os testes chamam o `Realm` de forma síncrona por um método `Pump()` que esvazia a caixa de entrada, sem subir thread, para ficarem determinísticos. Os records ganham o polyfill `IsExternalInit` se ainda não existir em `Core/Common/`.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 002: ligar o `GameServer` ao `Realm` (`Auth` → `LoginRequest`) e subir o `RealmHost` com threads
- Épico Inventário e baú: lease do baú no `Realm`

---

## Files

- `Assets/Scripts/Core/Server/Realm/IRealm.cs`
- `Assets/Scripts/Core/Server/Realm/IWorld.cs`
- `Assets/Scripts/Core/Server/Realm/RealmMessages.cs`
- `Assets/Scripts/Core/Server/Realm/Realm.cs`
- `Assets/Scripts/Core/Server/Realm/RealmBuilder.cs`
- `Assets/Tests/EditMode/RealmTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Contratos compilam no Core
  - Given: o projeto `Build/Core/Kezor.Core.csproj`
  - When: `dotnet build`
  - Then: compila sem `UnityEngine` e sem aviso de C# 10+
  - Edge cases: record sem `IsExternalInit` quebra no Unity, conferir o polyfill
- **AC-2**: Sessão única entre canais
  - Given: `Realm` novo; conta `alex` logada pela sessão S1 no World 1
  - When: `LoginRequest(alex, S2, World 2)` e `Pump()`
  - Then: S2 recebe `LoginReply` de recusa com o texto "esta conta já está conectada"; o dono continua S1/World 1
  - Edge cases: o mesmo pedido repetido pela S1 (reconexão no mesmo World) também é recusado; nome de conta com maiúsculas diferentes conta como a mesma conta
- **AC-3**: Logout libera a conta
  - Given: `alex` dona por S1
  - When: `LogoutNotice(S1)`, `Pump()` e novo `LoginRequest(alex, S2)`
  - Then: S2 vira dona
  - Edge cases: `LogoutNotice` de uma sessão que não é dona não libera a conta
- **AC-4**: Build zera o estado static
  - Given: um `Realm` montado com `alex` logada
  - When: `RealmBuilder.Build()` de novo
  - Then: o novo `Realm` aceita `alex`
  - Edge cases: rodar os testes em qualquer ordem dá o mesmo resultado

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/RealmTests.cs` — must exist and pass

**Status**: [x] Criado e passando no `dotnet test` (falta o Test Runner do Unity)

---

## Dev Notes

Implementado por Claude em 2026-11-30 (bloco autônomo). Testado fora do Unity com `dotnet test` no `Build/Tests` (235 de 235 passando, 5 pulados que precisam de banco).
- Arquivos: `Assets/Scripts/Core/Common/IsExternalInit.cs`, `Assets/Scripts/Core/Server/Realm/{IRealm,IWorld,RealmMessages,Realm,RealmBuilder}.cs`, `Assets/Tests/EditMode/RealmTests.cs` (7 testes).
- **Desvio do AC-4**: o `Realm` não tem estado `static`, então cada `Build()` já começa vazio (testado). O `Build()` **não** zera o contador `static` de UID dos itens: zerar repetiria IDs de itens carregados. Os outros `static` mutáveis do Core são só o cache de mapas. Anotado no `RealmBuilder`.
- Falta: rodar no Test Runner do Unity (Alex) e `/code-review`.

---

## Dependencies

- Depends on: None (primeira story do épico)
- Unlocks: production/epics/realm-e-canais/story-002-gameserver-iworld-realmhost.md
