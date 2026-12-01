# Story 003: Snapshot por contador de tick e teto de dt de 0,1 s

> **Epic**: Protocolo, tick e relógio
> **Status**: In Review
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S (2–3 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-11-30

## Context

**GDD**: — (técnico, sem GDD; sistema 22)
**Requirement**: `TR-platform-003`, `TR-maps-003`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0014: Orçamento do tick e da banda por canal
**ADR Decision Summary**: Laço de cada `World` com prazo fixo de 33,3 ms (snapshot a cada 3º tick, `dt` com teto de 0,1 s), orçamento medido por parte, ids únicos por `World`, e snapshot separado em ficha (`+`) e movimento (`~`), com saída da vista por diferença de conjuntos (`-`) e recomeço (`!`).
**ADR Version**: 2026-11-30

**Engine**: Unity 6.6 (6000.6.7f1); servidor .NET 8 | **Risk**: LOW
**Engine Notes**: Core em netstandard2.1 / C# 9, sem `UnityEngine`. Testes EditMode rodam também no `dotnet test` do `Build/Tests`.

**Control Manifest Rules (this layer)**:
- Required: o laço dorme até o prazo, nunca um valor fixo depois do trabalho; `dt` com teto de 0,1 s; nunca ticks colados (ADR-0014)
- Required: snapshot por contador de tick (`tick % 3 == 0`); ids só do `EntityIds` do `World` (ADR-0014)
- Forbidden: `UnityEngine` e API .NET 5+ no Core (ADR-0001); `DateTime.Now`/`UtcNow` no Core fora do `SystemClock` (ADR-0013)
- Guardrail: snapshot e tick reaproveitam listas e `StringBuilder` (nada de `.ToList()` por tick) (ADR-0014)

---

## Acceptance Criteria

- [x] O `GameServer` manda `@S` a cada 3º tick por contador (sai o acumulador `_snapshotAcc`); com 33,3 ms por tick dá 10 Hz.
- [x] O teto de `dt` dentro do `Tick` cai de 0,5 s para 0,1 s.
- [x] `_sessions.Values.ToList()` por tick sai (lista reaproveitada).

---

## Implementation Notes

Migration Plan passo 3. Testes que dependem de "um snapshot depois de 0,1 s" precisam de 3 ticks; conferir `Assets/Tests/EditMode` com `grep -n "Tick(0.1"`. **Mexer em `GameServer.cs` com edições pontuais.**

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 006: formato novo do snapshot

---

## Files

- `Assets/Scripts/Core/Server/GameServer.cs`
- `Assets/Tests/EditMode/SnapshotCadenceTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Cadência
  - Given: servidor com um herói
  - When: 9 ticks de 1/30 s
  - Then: 3 `@S`
  - Edge cases: `Tick(0.5)` conta como 0,1 s de jogo

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/SnapshotCadenceTests.cs` — must exist and pass

**Status**: [x] Logic: `Assets/Tests/EditMode/SnapshotCadenceTests.cs` (3 testes) — passando no `dotnet test` (401 no total)

---

## Dev Notes

*2026-11-30, Claude (bloco autônomo).*

- `ServerOptions.SnapshotInterval` (0,1 s) saiu; entraram `SnapshotEveryTicks = 3` e `MaxTickDt = 0.1f`. O `GameServer.Tick` manda `@S` quando `_tickCount++ % 3 == 0` (o primeiro tick já manda). `_snapshotAcc` saiu.
- O laço de sessões do `Tick` usa uma lista reaproveitada (`_tickSessions`) no lugar de `_sessions.Values.ToList()`.
- 4 testes antigos dependiam do comportamento velho e foram ajustados sem mudar o que conferem: `ClassTests.BannerAuraOnlyForPartyInsideRadius` e `DurabilitySyncTests` (3 ticks em vez de um `Tick(0.2)` para pegar o snapshot), `ServerTests.MonstersRespawn` e `RiftTests.GmCanOpenRiftAndItClosesAloneWhenTimeRunsOut` (ticks de 0,1 s em vez de 0,5 s, porque o tick agora tem teto de 0,1 s).
- Efeito no jogo: com o laço novo (story 002) o snapshot sai a 10 Hz certinho (antes 7,5 Hz no servidor dedicado). Um tick travado de 5 s agora conta como 0,1 s de jogo (antes 0,5 s).

---

## Dependencies

- Depends on: None
- Unlocks: None
