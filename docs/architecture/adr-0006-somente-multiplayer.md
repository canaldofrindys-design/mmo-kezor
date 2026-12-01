# ADR-0006: Jogo só multiplayer: até o modo local abre um servidor TCP

> **Reverse-documented from implementation** — gerado por `/reverse-document architecture` a partir de `Assets/Scripts/Client/ServerBootstrap.cs, Assets/Scripts/Core/Net/ServerList.cs`
> em 2026-11-29, no commit `3281ff2`. Isto registra o que o código **faz**; o que está marcado `INTENT UNKNOWN`
> foi inferido e não confirmado pelo autor. Onde este ADR e o código discordarem, não assuma que o ADR é o requisito.

---
**Status**: Reverse-Documented
**Source**: `Assets/Scripts/Client/ServerBootstrap.cs, Assets/Scripts/Core/Net/ServerList.cs`
**Date**: 2026-11-29
**Decision Makers**: inferido do código (INTENT UNKNOWN para o porquê)
**Implementation Status**: Deployed
---

## Context

**Problem Statement**: manter um único caminho de código para jogar, sem um modo solo que divirja das regras do servidor.

## Decision

**Approach Taken** (as implemented):

Não existe modo solo nem convidado. O "Servidor deste PC" abre um `TcpServerHost` local (ou entra no que já estiver na porta) e o cliente conecta por TCP como qualquer outro. A lista de servidores vem de `persistentDataPath/kezor/servers.json` ou `StreamingAssets/servers.json`; cada canal é uma porta.

**Key Implementation Details**:
- `STATUS` sem login mostra população e versão de cada canal; canal lotado recusa o `PLAY`.
- Uma conta só pode estar conectada uma vez.
- GM por conta (`--gm-account`).

**Clarified Rationale**:
- Um caminho só, sempre igual ao online `[inferred — confirm]`.

**Code Locations**:
- `Assets/Scripts/Client/ServerBootstrap.cs`
- `Assets/Scripts/Core/Net/ServerList.cs`
- `Assets/Scripts/Core/Server/GameServer.Session.cs`

## Alternatives Considered

*(inferidas do código e do `docs/ARQUITETURA.md`)*

### Alternative 1: Modo solo offline

**Description**: Jogar sem servidor.

**Why Not Chosen**: Duplicaria a lógica ou daria brechas.

## Consequences

### Positive Consequences

✅ O que funciona no local funciona no online.
✅ Testes multijogador são naturais.

### Negative Consequences (Trade-offs Accepted)

⚠️ Jogar exige iniciar um servidor (`Tools/Iniciar-Servidor.bat` ou o local).

### Neutral Consequences

ℹ️ `MaxPlayers` padrão (500) acima da meta de 100 por canal (ver ADR-0003).

## Implementation Notes

- Canal = porta = processo.

## Validation

- `ServerListTests`, `MultiplayerTests`, `AccountTests`.

## Open Questions and Follow-Up

- —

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

Superseded in part by ADR-0010 (canal = `World` com porta própria num processo), marcado em 2026-11-30. Continua valendo: sem modo solo.

Era Reverse-Documented: o código já faz isto. Fica Proposed até `/architecture-decision accept`. Ao aceitar o ADR-0010, passa a `Superseded in part by ADR-0010` (canal = `World` com porta própria num processo). Continua valendo: sem modo solo; o "Servidor deste PC" é um servidor TCP de verdade.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.6 (6000.6.7f1) no cliente; servidor dedicado em .NET 8 |
| **Domain** | Networking |
| **Layer** | Foundation |
| **Knowledge Risk** | LOW — `TcpListener` no editor e no player; `persistentDataPath` e `StreamingAssets` sem mudança no 6.6 |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md`, `breaking-changes.md` §6.3 → 6.6, `deprecated-apis.md` §6.3 → 6.6, `modules/networking.md` |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | O `ServerBootstrap` para e libera a porta ao sair do Play (domain reload ligado hoje; ADR-0007 Decisão 4). |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0002, ADR-0004 |
| **Enables** | ADR-0010, ADR-0012 |
| **Blocks** | Nenhum |
| **Ordering Note** | Revisado em parte pelo ADR-0010. |

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| systems-index.md (20) | Lista de servidores e canais, `STATUS`, uma sessão por conta | TR-platform-001 (parte da lista), TR-inventory-003 |

## Date

2026-11-30 (data do retrofit; a decisão foi documentada do código em 2026-11-29)
