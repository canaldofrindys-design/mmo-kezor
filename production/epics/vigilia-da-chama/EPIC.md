# Epic: Vigília da Chama (evento, Santuário da Vigília, nível 150+)

> **Layer**: Core
> **GDD**: `design/gdd/event-vigil.md`, `design/gdd/maps-and-events.md` §3.9 (eventos do sistema 27)
> **Architecture Module**: agenda de eventos (ADR-0013, `EventSchedule`), `GameServer.Vigil`, marcha na IA dos monstros (`Monster.Marching`), `MapDefinition.EventOnly`, cliente `WorldBuilder.Vigil` e HUD
> **Status**: In Review
> **Engine Risk**: LOW (mesmas peças da Fenda; a marcha é um ramo novo da IA)
> **Stories**: 2 criadas em 2026-12-02
> **Manifest Version**: 2026-11-30

## Overview

Evento cooperativo nas horas pares às :45: cinco ondas marcham dos três portões do Santuário até a Pira; o grupo defende a chama e
derruba o Devorador de Brasas. Prêmio por dano, proporcional à chama que sobrou. Primeiro dos dois eventos planejados do roteiro.

## Stories

| # | Story | Type | Status |
|---|---|---|---|
| 001 | [Santuário, ondas, marcha, agenda e prêmio no servidor](story-001-servidor.md) | Logic | Complete |
| 002 | [Cena do Santuário, barra da Pira e monstros no cliente](story-002-cliente.md) | Visual/Feel | Complete (código; captura no Unity com Alex) |
| 003 | [Simulação de grupo e ajuste do Devorador](story-003-simulacao-e-ajuste.md) | Config/Data | Complete |

## Definition of Done

- [x] Critérios do GDD com teste em `VigilTests` (9 testes), menos a captura do cliente.
- [ ] Captura da cena e da barra da Pira em `production/qa/evidence/` (editor Unity, com Alex).
- [ ] Alex decide se a Vigília fica no Santuário ou na Fonte do Vale (Open Question 1 do GDD).
