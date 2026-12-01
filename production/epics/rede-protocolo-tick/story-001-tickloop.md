# Story 001: TickLoop com prazo fixo e medição por parte

> **Epic**: Protocolo, tick e relógio
> **Status**: In Review
> **Layer**: Foundation
> **Type**: Logic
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
**Engine Notes**: Core em netstandard2.1 / C# 9, sem `UnityEngine`. Testes EditMode rodam também no `dotnet test` do `Build/Tests`.

**Control Manifest Rules (this layer)**:
- Required: o laço dorme até o prazo, nunca um valor fixo depois do trabalho; `dt` com teto de 0,1 s; nunca ticks colados (ADR-0014)
- Required: snapshot por contador de tick (`tick % 3 == 0`); ids só do `EntityIds` do `World` (ADR-0014)
- Forbidden: `UnityEngine` e API .NET 5+ no Core (ADR-0001); `DateTime.Now`/`UtcNow` no Core fora do `SystemClock` (ADR-0013)
- Guardrail: snapshot e tick reaproveitam listas e `StringBuilder` (nada de `.ToList()` por tick) (ADR-0014)

---

## Acceptance Criteria

- [x] `TickLoop(Func<long> nowTicks, hz = 30, maxDt = 0.1)` no Core: `NextDelayMs()`, `BeginTick()` (devolve `dt` real com teto), `IsSnapshotTick` (1 de cada 3), `Mark(TickPart)`, `TakeStats()`.
- [x] Com relógio falso: tick de 50 ms seguido de ticks curtos não roda dois colados; atraso de 200 ms recomeça o prazo a partir de agora; snapshot sai em exatamente 1 de cada 3 ticks.
- [x] `TakeStats()` devolve p50, p99 e máximo por parte (`Game`, `Snapshot`, `Pump`, `Total`) da janela, e quantos ticks atrasaram; sem alocação por tick depois do aquecimento.

---

## Implementation Notes

Migration Plan passo 1 do ADR-0014 (só a classe; ligar no servidor é a story 002). Relógio injetado em ticks de `Stopwatch` (`Stopwatch.Frequency`). Percentis por buffer circular fixo do último minuto (1 800 amostras por parte).

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 002: usar no `Program.cs` e no host da Unity

---

## Files

- `Assets/Scripts/Core/Server/TickLoop.cs`
- `Assets/Tests/EditMode/TickLoopTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Prazo
  - Given: relógio falso e `TickLoop` a 30 Hz
  - When: tick de 50 ms e depois ticks de 1 ms
  - Then: `NextDelayMs()` > 0 depois do atrasado (nenhum tick colado)
  - Edge cases: atraso de 200 ms → prazo recomeça; `dt` nunca passa de 0,1
- **AC-2**: Snapshot
  - Given: 300 ticks
  - When: contar `IsSnapshotTick`
  - Then: exatamente 100
  - Edge cases: começa no tick 0
- **AC-3**: Estatística
  - Given: marcas com durações conhecidas
  - When: `TakeStats()`
  - Then: p50, p99 e máximo certos; `Late` conta os atrasados
  - Edge cases: janela vazia

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/TickLoopTests.cs` — must exist and pass

**Status**: [x] Logic: `Assets/Tests/EditMode/TickLoopTests.cs` (6 testes) — passando no `dotnet test`

---

## Dev Notes

*2026-11-30, Claude (bloco autônomo).*

- `Assets/Scripts/Core/Server/TickLoop.cs`. Diferença do esboço do ADR: o construtor recebe também `ticksPerSecond` (`Stopwatch.Frequency`), para o relógio falso dos testes usar microssegundos. `TickStats` é classe e tem `Describe()` para o log.
- O prazo mantém a fase: depois de um tick atrasado o seguinte começa na hora e o próximo volta ao prazo original; nunca dois ticks no mesmo instante. Atraso de mais de 100 ms recomeça o prazo a partir de agora. `dt` com teto de 0,1 s.
- "Atrasado" = começou mais de 1 ms depois do prazo. Janela fixa de 1 800 amostras por parte (sem alocar por tick); `TakeStats()` aloca só para o log.
- Teste extra: consulta por frame (host da Unity), aceitando até 4 ms antes do prazo, mantém 30 Hz com frames de 32,9 ms e a 144 FPS.

---

## Dependencies

- Depends on: None
- Unlocks: production/epics/rede-protocolo-tick/story-002-laco-do-servidor.md
