# Story 002: Laço do servidor dedicado e do host da Unity com TickLoop

> **Epic**: Protocolo, tick e relógio
> **Status**: In Review
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M (4–6 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-11-30

## Context

**GDD**: — (técnico, sem GDD; sistema 22)
**Requirement**: `TR-platform-003`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0014: Orçamento do tick e da banda por canal
**ADR Decision Summary**: Laço de cada `World` com prazo fixo de 33,3 ms (snapshot a cada 3º tick, `dt` com teto de 0,1 s), orçamento medido por parte, ids únicos por `World`, e snapshot separado em ficha (`+`) e movimento (`~`), com saída da vista por diferença de conjuntos (`-`) e recomeço (`!`).
**ADR Version**: 2026-11-30

**Engine**: Unity 6.6 (6000.6.7f1); servidor .NET 8 | **Risk**: LOW
**Engine Notes**: `timeBeginPeriod` só no `Kezor.Server` (P/Invoke `winmm`, atrás de `OperatingSystem.IsWindows()`). Host da Unity por consulta no `Update` (no máximo 1 tick por frame). Verification Required (1) do ADR-0014: Windows 11 em segundo plano.

**Control Manifest Rules (this layer)**:
- Required: o laço dorme até o prazo, nunca um valor fixo depois do trabalho; `dt` com teto de 0,1 s; nunca ticks colados (ADR-0014)
- Required: snapshot por contador de tick (`tick % 3 == 0`); ids só do `EntityIds` do `World` (ADR-0014)
- Forbidden: `UnityEngine` e API .NET 5+ no Core (ADR-0001); `DateTime.Now`/`UtcNow` no Core fora do `SystemClock` (ADR-0013)
- Guardrail: snapshot e tick reaproveitam listas e `StringBuilder` (nada de `.ToList()` por tick) (ADR-0014)
- Required: `timeBeginPeriod` só no `Kezor.Server`, com `timeEndPeriod` ao parar (ADR-0014)

---

## Acceptance Criteria

- [x] `Build/Headless/Program.cs` troca `Thread.Sleep(33)` pelo `TickLoop` (`Sleep(restante − 2 ms)` e `SpinWait` no fim); no Windows chama `timeBeginPeriod(1)` ao ligar e `timeEndPeriod(1)` ao parar.
- [x] O log de status (a cada 5 min) mostra p50, p99 e máximo do tick total e das partes; p99 total acima de 25 ms por 1 min escreve aviso.
- [x] `KezorGame.PumpHost` e `ServerBootstrap.Update` usam o `TickLoop` por consulta: no máximo 1 tick por frame, com o `dt` do `TickLoop`.
- [ ] Medido no container/VPS: 30 ± 1 Hz em 60 s com o servidor vazio. *(Container: 30,0 Hz em 30 s. Falta Windows 11.)*

---

## Implementation Notes

Migration Plan passo 1. O ADR quer o laço dentro do `RealmHost` (Realm e canais 002); enquanto ele não existe, o laço fica no `Program.cs` e muda de lugar junto com aquela story.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Realm e canais 002: o laço passa para a thread do `World`

---

## Files

- `Build/Headless/Program.cs`
- `Assets/Scripts/Client/KezorGame.Host.cs`
- `Assets/Scripts/Client/ServerBootstrap.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Ritmo
  - Setup: `Kezor.Server` vazio
  - Verify: contar ticks em 60 s
  - Pass condition: 1 740–1 860
- **AC-2**: Log
  - Setup: servidor ligado 5 min
  - Verify: linha de status
  - Pass condition: p50/p99/máx por parte
- **AC-3**: Host da Unity (manual)
  - Setup: Play com o servidor deste PC a 144 FPS
  - Verify: ticks por segundo no log
  - Pass condition: ~30, não 144

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: medição no log + teste do `Program.cs` (smoke)

**Status**: [x] Integration: medido no container (902 ticks em 30,05 s = 30,0 Hz, servidor vazio) + `TickLoopTests`; falta a verificação no Windows 11 (Alex)

---

## Dev Notes

*2026-11-30, Claude (bloco autônomo; recomendação aplicada).*

- `Build/Headless/Program.cs`: laço com `TickLoop` (`Sleep(restante − 2 ms)` + `Thread.SpinWait` até o prazo). Mede `Game` (o `game.Tick`), `Pump` (comandos, snapshot e envio juntos, porque o snapshot ainda sai de dentro do `GameServer`; separa na story 006) e `Total`. A cada minuto `TakeStats()`; p99 total > 25 ms escreve `AVISO: tick lento`. A linha de status de 5 min mostra o último minuto. Comando de console novo: `status`.
- `Build/Headless/WinTimer.cs`: `timeBeginPeriod(1)`/`timeEndPeriod(1)` por P/Invoke, só no Windows, `using` no laço.
- Host da Unity (`KezorGame.PumpHost` e `ServerBootstrap.Update`): `TickLoop` por consulta, 1 tick no máximo por frame. **Recomendação aplicada:** aceita o tick até 4 ms antes do prazo; sem essa folga, com `targetFrameRate = 30` o frame chega 0,4 ms antes e o servidor cairia para 15 Hz. Antes o servidor deste PC rodava um tick por frame (a 144 FPS, 144 ticks/s).
- O teto de 0,5 s dentro do `GameServer.Tick` continua (o `TickLoop` já manda no máximo 0,1); a story 003 baixa o de dentro.
- Medido no container: 30,0 Hz. **Falta (Alex):** conferir no Windows 11 com o servidor em segundo plano (Verification Required (1) do ADR-0014) e o servidor deste PC a 144 FPS.
- O laço continua no `Program.cs`; muda para a thread do `World` junto com Realm e canais 002.

---

## Dependencies

- Depends on: production/epics/rede-protocolo-tick/story-001-tickloop.md
- Unlocks: None
