# Story 002: Invasão e Fenda com horário fixo e relógio falso

> **Epic**: Mapas, portais e área segura
> **Status**: In Review
> **Layer**: Core
> **Type**: Logic
> **Estimate**: L (1–1,5 dia)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-11-30

## Context

**GDD**: `design/gdd/maps-and-events.md`
**Requirement**: `TR-maps-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0013: Relógio e agenda
**ADR Decision Summary**: Eventos com horário fixo do dia, lidos de um relógio injetável (`IClock`), para testar com relógio falso; o servidor não confia no relógio do cliente.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.6 (6000.6.7f1); servidor .NET 8 | **Risk**: LOW
**Engine Notes**: Lógica no Core (C# 9), sem UnityEngine; testes EditMode, rodados também no `dotnet test` do `Build/Tests`.

**Control Manifest Rules (this layer)**:
- Required: regra no `Kezor.Core`, aleatoriedade por `IRandom` (ADR-0001)
- Required: o servidor decide; o cliente só envia intenção (ADR-0002)
- Forbidden: `UnityEngine` no Core (ADR-0001)
- Guardrail: nada de alocação nova por tick (ADR-0014)
- Required: hora lida de `IClock` injetável (ADR-0013)

---

## Acceptance Criteria

- [x] Com relógio falso às 13:59:30 sai o aviso da Invasão; às 14:00:00 o Arauto e 8 Crias surgem em (170, 86,2).
- [x] Às 15:29:30 sai o aviso da Fenda com `/warp ESCARPA`; às 15:30:00 a onda 1 surge.
- [x] No sábado às 21:00 a Invasão não começa (cerco); nos outros dias começa.
- [x] Servidor ligado às 14:00:10 não começa a Invasão das 14:00; a próxima é às 15:00.
- [x] `EventInterval` e `RiftInterval` saem do código.

---

## Implementation Notes

Decidido no GDD (seção 3.9) e no ADR-0013; o código ainda usa relógio relativo. Depende do `IClock` do épico Protocolo, tick e relógio — se ele ainda não existir, criar o `IClock` mínimo aqui.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 003: nível mínimo da Invasão
- Épico Protocolo, tick e relógio

---

## Files

- `Assets/Scripts/Core/Server/GameServer.cs (eventos)`
- `Assets/Scripts/Core/Server/GameServer.Rift.cs`
- `Assets/Tests/EditMode/EventScheduleTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Agenda
  - Given: servidor com relógio falso
  - When: avançar até cada horário
  - Then: aviso e surgimento nos horários do GDD
  - Edge cases: virada de dia; sábado 21:00

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/EventScheduleTests.cs`

**Status**: [x] Criado e passando no `dotnet test` (falta o Test Runner do Unity)

---

## Dev Notes

Implementado por Claude em 2026-11-30. `dotnet test`: 326 testes passando (10 novos em `EventScheduleTests` para a agenda).
- Novo `Assets/Scripts/Core/Time/`: `Clock.cs` (`IClock`, `SystemClock`, `FakeClock`, `ServerZone`: America/Sao_Paulo → Windows → −03:00 fixo) e `Schedule.cs` (`LocalSlot`, `ScheduledEvent`, `Occurrence`, `EventSchedule` com `Default`, `ScheduleCursor`, `SiegeCalendar`), como na seção Key Interfaces do ADR-0013.
- `GameServer`: `TickSchedule()` pergunta ao cursor a cada tick; aviso 30 s antes e início; evento já aberto pelo GM pula o horário. O fim continua em tempo de jogo (300 s e 600 s).
- `ServerOptions`: saíram `EventInterval`, `RiftInterval` e `RiftFirstDelay`; entraram `Clock` e `Schedule`. `EventFirstDelay` agora é uma carência depois de ligar (padrão 0; os testes antigos usam 99999 para desligar a agenda). `GM EVENT` abre a Invasão na hora.
- `RiftTests.RiftOpensOnTimer...` mudou: usa um relógio falso às 01:29:25 de Brasília em vez de `RiftFirstDelay = 40` (edição pequena num teste do Alex, conferida antes).
- O cursor segue o ADR: ligar no meio não dispara o que passou; relógio que volta não repete; pulo de mais de 120 s só dispara o último de cada evento; aviso e início no mesmo passo, só o início. O `SiegeCalendar` já calcula as fases da semana (só a agenda usa por enquanto).
- **Muda o jogo:** antes a primeira Invasão vinha 3 min depois de ligar e repetia a cada 15 min; agora é toda hora cheia de Brasília. Para testar sem esperar, use `GM EVENT` e `GM RIFT`.
- Falta (outras stories): `@EV NEXT` para o HUD contar o tempo (ADR-0013, Decisão 9) e o `RealmBuilder.WithClock`.

---

## Dependencies

- Depends on: production/epics/rede-protocolo-tick/ (IClock; stories a criar)
- Unlocks: production/epics/mapas-e-portais/story-003-invasao-nivel-20.md
