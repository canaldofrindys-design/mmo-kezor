# ADR-0003: Simulação do servidor numa thread só, com tick fixo

> **Reverse-documented from implementation** — gerado por `/reverse-document architecture` a partir de `Assets/Scripts/Core/Server/GameServer.cs, TcpServerHost.cs, Build/Headless/Program.cs`
> em 2026-11-29, no commit `3281ff2`. Isto registra o que o código **faz**; o que está marcado `INTENT UNKNOWN`
> foi inferido e não confirmado pelo autor. Onde este ADR e o código discordarem, não assuma que o ADR é o requisito.

---
**Status**: Reverse-Documented
**Source**: `Assets/Scripts/Core/Server/GameServer.cs, TcpServerHost.cs, Build/Headless/Program.cs`
**Date**: 2026-11-29
**Decision Makers**: Alex Lima (respostas em 2026-11-29); resto inferido do código
**Implementation Status**: Deployed
---

## Context

**Problem Statement**: a simulação (movimento, IA, combate, drops, eventos) precisa ser determinística e simples de depurar, sem condições de corrida.

## Decision

**Approach Taken** (as implemented):

`GameServer.Tick(dt)` roda numa única thread: regeneração → intenções dos jogadores → IA dos monstros → expiração de itens → eventos → snapshots. As threads de rede do `TcpServerHost` só enfileiram linhas; o host chama `Tick` e depois `Pump/Flush` na mesma thread. A lógica não tem locks.

**Key Implementation Details**:
- Servidor dedicado: ~30 ticks/s (`Thread.Sleep(33)` em `Build/Headless/Program.cs`).
- `ServerBootstrap` (servidor dentro do Unity) usa `tickRate = 30`.
- Snapshot a cada `SnapshotInterval = 0,1 s` (10 Hz).

**Clarified Rationale**:
- Simplicidade e ausência de locks `[inferred — confirm]`.
- **Meta: 100 jogadores por canal** (autor, 2026-11-29). Um canal = um processo = uma porta.

**Code Locations**:
- `Assets/Scripts/Core/Server/GameServer.cs`
- `Assets/Scripts/Core/Server/TcpServerHost.cs`
- `Build/Headless/Program.cs`

## Alternatives Considered

*(inferidas do código e do `docs/ARQUITETURA.md`)*

### Alternative 1: Simulação multithread por região

**Description**: Paralelizar mapas ou áreas.

**Why Not Chosen**: Complexidade e locks; desnecessário para 100 jogadores por canal `[inferred]`.

### Alternative 2: Um processo por mapa atrás de um gateway

**Description**: Escalar horizontalmente.

**Why Not Chosen**: Listado como passo futuro no `ARQUITETURA.md`.

## Consequences

### Positive Consequences

✅ Sem condições de corrida na regra de jogo.
✅ Testes chamam `Tick` direto, sem rede.

### Negative Consequences (Trade-offs Accepted)

⚠️ Todos os mapas do canal dividem uma thread: um mapa pesado atrasa os outros.
⚠️ `Thread.Sleep(33)` não compensa o tempo gasto no tick (o intervalo real passa de 33 ms quando o tick demora).

### Neutral Consequences

ℹ️ Escalar além de um canal = abrir mais processos/portas (já suportado pelo `servers.json`).

## Implementation Notes

- Padrão: fila de entrada + loop de jogo único (game loop clássico).

## Validation

- Rodar `/soak-test` com 100 bots num canal e medir o tempo do tick (meta: bem abaixo de 33 ms).

## Open Questions and Follow-Up

- `ServerOptions.MaxPlayers` é 500 por padrão, mas a meta é 100 por canal: alinhar o padrão (ou o `--max` dos servidores) com a meta.
- Trocar o `Sleep(33)` fixo por um loop que desconta o tempo do tick.

## Version History

| Date | Author | Changes |
|------|--------|---------|
| 2026-11-29 | Claude (reverse-doc) | ADR inicial a partir do código |
| 2026-11-29 | Alex Lima | Respostas: meta de 100 jogadores por canal, migração para SQL Server, só mouse e teclado no PC |

---

> **Retrofit de 2026-11-30** (`/architecture-decision retrofit`): as seções abaixo foram acrescentadas sem mudar nada acima.
> O `**Status**: Reverse-Documented` do topo fica como registro de origem; o status que vale é o `## Status` abaixo.

## Status

Accepted

Aceito por Alex Lima em 2026-11-30 (`/architecture-decision accept`).

Superseded in part by ADR-0010 (uma thread por `World`) e ADR-0014 (laço com prazo fixo), marcado em 2026-11-30 junto com o aceite deles. Continua valendo: simulação sem locks.

Era Reverse-Documented: o código já faz isto. Fica Proposed até `/architecture-decision accept`. Ao aceitar o ADR-0010 e o ADR-0014, passa a `Superseded in part by ADR-0010, ADR-0014` (uma thread por `World`; laço com prazo fixo). Continua valendo: simulação sem locks.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.6 (6000.6.7f1) no cliente; servidor dedicado em .NET 8 |
| **Domain** | Core / Threading |
| **Layer** | Foundation |
| **Knowledge Risk** | LOW — `System.Threading` padrão; sem API da Unity |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md`, `breaking-changes.md` §6.3 → 6.6, `deprecated-apis.md` §6.3 → 6.6 |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | Nenhuma além das do ADR-0010 (threads paradas e com `Join` ao sair do Play). |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 |
| **Enables** | ADR-0010, ADR-0014 |
| **Blocks** | Nenhum |
| **Ordering Note** | Revisado em parte pelo ADR-0010 (uma thread por `World`) e pelo ADR-0014 (laço sem `Sleep(33)` fixo). |

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| systems-index.md (22) | Tick de ~30 Hz, snapshot a 10 Hz, 100 jogadores por canal | Uma thread de simulação sem locks (TR-platform-003) |

## Date

2026-11-30 (data do retrofit; a decisão foi documentada do código em 2026-11-29)
