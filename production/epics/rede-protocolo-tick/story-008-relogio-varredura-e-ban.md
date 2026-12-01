# Story 008: Relógio: varredura de DateTime.Now no Core, banimento e fuso

> **Epic**: Protocolo, tick e relógio
> **Status**: In Review
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S (3–4 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-11-30

## Context

**GDD**: — (técnico, sem GDD; sistema 22)
**Requirement**: `TR-maps-004`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0013: Relógio do servidor e agenda de horários fixos
**ADR Decision Summary**: Hora de parede só por `IClock` injetável (`SystemClock` em produção, `FakeClock` nos testes), agenda fixa no fuso de Brasília (`ServerZone`), duração em tempo de jogo.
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

- [x] Teste de varredura: nenhum `DateTime.Now`/`UtcNow`/`Today`, `DateTimeOffset.Now`/`UtcNow` ou `TimeZoneInfo.Local` em `Assets/Scripts/Core` fora do `SystemClock` e da lista de E/S permitida (rede e fila de gravação, que medem tempo de parede de socket e de disco).
- [x] Banimento, mute e expiração de conta usam o `IClock` do servidor: `GM BAN 1 dia` com `FakeClock`, avançar 24 h + 1 s libera o login.
- [x] `ServerZone.Resolve` com fuso inexistente devolve −03:00 e escreve o aviso.
- [x] Invasão aberta por `GM EVENT` às 13:58 → o horário das 14:00 é pulado, com log; `FakeClock.Set` 5 min para trás depois das 18:00 não dispara de novo.

---

## Implementation Notes

Critérios do ADR-0013 que a story 002 de Mapas não cobriu. Os critérios do cerco (`SiegeCalendar` no `Realm`) ficam no épico do cerco. **Recomendação aplicada:** `TcpServerHost` e a fila de persistência ficam na lista de E/S permitida (medem prazo de socket e de disco, não horário de jogo).

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Épico do cerco: `Realm` com `FakeClock`

---

## Files

- `Assets/Scripts/Core/Server/GameServer.Admin.cs`
- `Assets/Scripts/Core/Server/Accounts.cs`
- `Assets/Scripts/Core/Server/Guilds.cs`
- `Assets/Tests/EditMode/ClockSweepTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Varredura
  - Given: as fontes do Core
  - When: procurar os padrões proibidos
  - Then: só `Clock.cs` e a lista de E/S
  - Edge cases: comentário não conta
- **AC-2**: Ban
  - Given: `FakeClock` e conta banida 1 dia
  - When: avançar 24 h + 1 s
  - Then: login passa
  - Edge cases: `Days 0` continua para sempre
- **AC-3**: Fuso e GM EVENT
  - Given: fuso `Nada/Nenhum`; `GM EVENT` às 13:58
  - When: `Resolve`; avançar até 14:00:30
  - Then: −03:00 com aviso; Invasão das 14:00 pulada com log
  - Edge cases: relógio para trás

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/ClockSweepTests.cs` — must exist and pass

**Status**: [x] Logic: `Assets/Tests/EditMode/ClockSweepTests.cs` (6 testes) — passando no `dotnet test` (407 no total)

---

## Dev Notes

*2026-11-30, Claude (bloco autônomo; recomendação aplicada, Alex confirma).*

- `GameServer.WallNow` (`_opt.Clock.UtcNow.UtcDateTime`) no lugar de `DateTime.UtcNow` em banir, silenciar, `INFO`, conferência de banimento no `AUTH` e no `RESUME`, e na criação de conta e de guilda.
- `Account.Created` e `Guild.Created` não leem mais o relógio do sistema no inicializador: quem cria preenche (`Register` e `GUILD CREATE`). Conta salva sem `created` (não deve existir: todo save grava o campo) carregaria `0001-01-01` em vez de "agora"; nada no jogo usa esse campo além de gravar.
- O texto "até dd/MM/yyyy HH:mm" do banimento passa a sair no fuso do servidor, com "(Brasília)", em vez do fuso da máquina (`ToLocalTime`).
- `ServerZone.ResolveFrom(log, ids...)` novo (sem cache, para teste); `Resolve` usa ele.
- Varredura com lista de E/S permitida: `Time/Clock.cs`, `Server/TcpServerHost.cs`, `Server/Persistence/PendingStore.cs`, `Server/Persistence/PersistenceWriter.cs` (prazo de socket e de disco, não horário de jogo). Também proíbe `.ToLocalTime()`.
- `GM EVENT` às 13:58 e relógio voltando 6 min: já funcionavam (agenda da story 002 de Mapas); os testes só confirmam.
- Testes de login usam 1 000 iterações de hash (o mínimo do `Verify`; com 10 o `AUTH` sempre falha).

---

## Dependencies

- Depends on: production/epics/mapas-e-portais/story-002-eventos-com-horario-fixo.md
- Unlocks: None
