# Story 005: Segundo canal no mesmo processo

> **Epic**: Realm e canais
> **Status**: In Review
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M (4–6 h)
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

- [x] `--channels 55901,55902` no `Program.cs` sobe dois `World`, um por porta, no mesmo `Realm`; `StreamingAssets/servers.json` lista o Canal 2. Teste: `ServerListTests`; `Build/Headless/Program.cs` (`--channels`), `Tools/Iniciar-Servidor-2canais.bat` e o Canal 2 no `servers.json` (2026-12-02; o `Publicar-Servidor` continua pondo só o Canal 1 do VPS).
- [x] Dois clientes com a mesma conta, um em cada canal: o segundo recebe "esta conta já está conectada".
- [x] ADR-0003 e ADR-0006 recebem a linha `Superseded in part by ADR-0010` no Status.

---

## Implementation Notes

Migration Plan passos 5 e 7. Sem `--channels`, o host sobe só o 55901 (igual a hoje). O `Iniciar-Servidor.bat` não muda; um `Iniciar-Servidor-2canais.bat` opcional pode passar a flag. O teste de baú com dois canais fica no épico Inventário (precisa do lease).

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Épico Inventário e baú: dois clientes abrindo o baú
- Épico Soak: 2 × 100 bots

---

## Files

- `Build/Headless/Program.cs`
- `Assets/StreamingAssets/servers.json`
- `docs/architecture/adr-0003-servidor-thread-unica.md`
- `docs/architecture/adr-0006-somente-multiplayer.md`
- `Assets/Tests/EditMode/RealmTwoChannelTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Dois canais sobem
  - Given: host com `--channels 55901,55902`
  - When: dois clientes de teste conectam um em cada porta
  - Then: os dois recebem a lista de personagens
  - Edge cases: porta repetida na lista é recusada com mensagem clara
- **AC-2**: Mesma conta nos dois canais
  - Given: conta `alex` logada no 55901
  - When: login de `alex` no 55902
  - Then: `ERR` "esta conta já está conectada"
  - Edge cases: depois do logout no 55901, o 55902 entra
- **AC-3**: ADRs marcados
  - Setup: abrir os dois ADRs
  - Verify: a linha de Status
  - Pass condition: os dois têm `Superseded in part by ADR-0010`

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: `Assets/Tests/EditMode/RealmTwoChannelTests.cs`

**Status**: [x] `RealmLoginTests.cs` (dois canais no mesmo Realm) e teste de verdade com `--channels` descrito nas Dev Notes

---

## Dev Notes (2026-12-01)

- `--channels 55901,55902` (ou `KEZOR_CHANNELS`) sobe um `GameServer` por porta no mesmo `RealmHost`; canal N = `--channel` + índice. Sem a flag, só a porta de sempre. O log de cada canal sai com `[canal N]`.
- Com mais de um canal, o repositório é envolvido por `SynchronizedRepository` (Build/Headless/Data): uma gravação de cada vez, até o `PersistenceWriter` (Persistência 007).
- Testado de verdade: dois canais (55931, 55932) com SQLite; conta criada no canal 1, AUTH no canal 2 recebeu "esta conta já está conectada"; depois de sair do canal 1, entrou e jogou no canal 2.
- **Desvio (recomendação aplicada)**: o `servers.json` **não** lista o Canal 2 ainda. Guildas e ranking não são compartilhados entre canais (ADR-0016): cada canal carrega as guildas na partida e não vê o que o outro muda, e o VPS roda um canal só, então o Canal 2 na lista daria "não conectou". O servidor avisa no log que dois canais é experimental. Listar o Canal 2 quando o épico de guildas compartilhadas existir.
- ADR-0003 e ADR-0006 já tinham a linha `Superseded in part by ADR-0010` (marcada em 2026-11-30).
- Teste automático: `RealmLoginTests.SameAccountOnTwoChannels_SecondIsRefused` e `RegisterSameNameOnTwoChannelsAtOnce_OnlyOneWins`.

---

## Dependencies

- Depends on: production/epics/realm-e-canais/story-002-gameserver-iworld-realmhost.md
- Unlocks: production/epics/soak-100-bots/ (stories a criar)
