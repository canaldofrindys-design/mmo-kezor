# Story 006: Canal que cai não derruba os outros

> **Epic**: Realm e canais
> **Status**: In Review
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M (3–4 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-01

## Context

**GDD**: — (técnico)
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

- [x] Uma exceção no `Tick` de um `World` é pega no laço, logada, gera `SaveBatch` de todos os heróis dele e manda `WorldStopped(N)` ao `Realm`; só aquele canal desconecta.
- [x] O `Realm` libera as contas do canal que caiu, e essas contas conseguem entrar em outro canal.
- [x] Uma exceção no `Realm` derruba o processo depois do `DrainAndStop`.

---

## Implementation Notes

Regra do manifesto (ADR-0010, ADR-0016). Os pendentes de ouro vão no `GoldRescue`. Até o épico Persistência existir, o `SaveBatch` vai para o repositório atual (JSON/memória) por uma interface, sem SQL aqui.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Épico Persistência: gravar o `SaveBatch` fora da thread

---

## Files

- `Assets/Scripts/Core/Server/Realm/RealmHost.cs`
- `Assets/Scripts/Core/Server/Realm/Realm.cs`
- `Assets/Tests/EditMode/RealmCrashTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: World que cai
  - Given: dois `World`, um com um hook de teste que lança no `Tick`
  - When: o tick roda
  - Then: só as sessões dele desconectam; o outro World segue tickando; há 1 `WorldStopped`
  - Edge cases: o `SaveBatch` contém todos os heróis daquele World
- **AC-2**: Contas liberadas
  - Given: `alex` no World que caiu
  - When: `alex` loga no outro World
  - Then: entra
  - Edge cases: nenhuma conta do World que segue é liberada
- **AC-3**: Realm que cai
  - Given: hook de teste que lança no `Realm`
  - When: o host processa
  - Then: `DrainAndStop` roda e o host sinaliza parada
  - Edge cases: não fica thread viva

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/RealmCrashTests.cs` — must exist and pass

**Status**: [x] `Assets/Tests/EditMode/RealmCrashTests.cs`, passando no `dotnet test`

---

## Dev Notes (2026-12-01)

- `RealmHost`: exceção no tick (ou no `OnTick`) de um canal é logada e para só aquele canal: ele salva todos os heróis (`SaveAll`, que é o `SaveBatch` de hoje), manda `WorldStopped(N)` ao Realm e fecha a rede dele. Os outros canais seguem.
- O Realm solta as contas do canal parado (e começa o prazo do código de volta delas); essas contas entram em outro canal.
- Exceção no Realm: a thread do Realm para e chama `RealmCrashed`; o servidor dedicado responde com `RequestStop("erro no Realm")`, que para os canais salvando todo mundo e sai com código 1. O `ServerBootstrap` só loga.
- Testes em `Assets/Tests/EditMode/RealmCrashTests.cs`.

---

## Dependencies

- Depends on: production/epics/realm-e-canais/story-002-gameserver-iworld-realmhost.md
- Unlocks: production/epics/persistencia/ (stories a criar)
