# ADR-0004: Protocolo de texto por linha e snapshots a 10 Hz com AOI

> **Reverse-documented from implementation** — gerado por `/reverse-document architecture` a partir de `Assets/Scripts/Core/Server/Protocol.cs, TcpServerHost.cs, Assets/Scripts/Core/Net`
> em 2026-11-29, no commit `3281ff2`. Isto registra o que o código **faz**; o que está marcado `INTENT UNKNOWN`
> foi inferido e não confirmado pelo autor. Onde este ADR e o código discordarem, não assuma que o ADR é o requisito.

---
**Status**: Reverse-Documented
**Source**: `Assets/Scripts/Core/Server/Protocol.cs, TcpServerHost.cs, Assets/Scripts/Core/Net`
**Date**: 2026-11-29
**Decision Makers**: Alex Lima (respostas em 2026-11-29); resto inferido do código
**Implementation Status**: Deployed
---

## Context

**Problem Statement**: cliente e servidor precisam de um formato de mensagem fácil de ler, depurar e testar.

## Decision

**Approach Taken** (as implemented):

TCP com uma mensagem de texto UTF-8 por linha. Cliente → servidor: comandos (`AUTH`, `PLAY`, `MOVE`, `SKILL`, `TRADE`, `GUILD`…). Servidor → cliente: respostas `OK/ERR/FAIL` na mesma ordem dos comandos e mensagens `@` (`@S` snapshot, `@ME`, `@INV`, `@EV`, `@TRADE`, `@GUILD`, `@ASC`…). Números em cultura invariável; textos livres passam por `Protocol.Clean`.

**Key Implementation Details**:
- Linha máx. 512 bytes (`MaxLineLength`), máx. 60 mensagens/s por conexão (`MaxMessagesPerSecond`, excesso descartado).
- `@S` a 10 Hz com as entidades do mesmo mapa num raio de 60 m (`ViewRange = 60f`).
- `@ME` e `@INV` só quando mudam.
- Enums que vão no protocolo só ganham valores novos no fim (`HitType`, `BuffKind`).
- `STATUS` funciona sem login (lista de servidores).

**Clarified Rationale**:
- Fácil de depurar e testar `[inferred — confirm]`.
- Precisa aguentar 100 jogadores por canal (autor, 2026-11-29).

**Code Locations**:
- `Assets/Scripts/Core/Server/Protocol.cs`
- `Assets/Scripts/Core/Server/TcpServerHost.cs`
- `Assets/Scripts/Core/Net/ClientState.cs`, `Connections.cs`

## Alternatives Considered

*(inferidas do código e do `docs/ARQUITETURA.md`)*

### Alternative 1: Protocolo binário com opcodes e delta de snapshot

**Description**: Menor banda e parsing mais barato.

**Why Not Chosen**: Listado como passo futuro no `ARQUITETURA.md`.

### Alternative 2: UDP

**Description**: Menor latência.

**Why Not Chosen**: TCP basta para clique-para-mover e é mais simples.

## Consequences

### Positive Consequences

✅ Mensagens legíveis no log e nos testes.
✅ Comandos de GM e console usam o mesmo formato.

### Negative Consequences (Trade-offs Accepted)

⚠️ Snapshots completos em texto a 10 Hz custam banda: com 100 jogadores juntos na vila, cada `@S` leva até 100 entidades para cada um dos 100 clientes.
⚠️ Sem criptografia (TLS listado como passo futuro).

### Neutral Consequences

ℹ️ `docs/ARQUITETURA.md` ainda diz raio de 45 u; o código usa 60 m.

## Implementation Notes

- Parser por `Split` com `;` e `|`; `Protocol.Clean` remove esses separadores de textos livres.

## Validation

- Medir bytes/s por cliente com 100 jogadores na praça; se passar do aceitável, priorizar delta de snapshot.

## Open Questions and Follow-Up

- Atualizar o `ARQUITETURA.md` (raio de 60 m).
- Definir quando entra TLS (senha trafega em texto no `AUTH`).

## Version History

| Date | Author | Changes |
|------|--------|---------|
| 2026-11-29 | Claude (reverse-doc) | ADR inicial a partir do código |
| 2026-11-29 | Alex Lima | Respostas: meta de 100 jogadores por canal, migração para SQL Server, só mouse e teclado no PC |
| 2026-11-30 | Claude (Protocolo 006–007) | `@S` com ficha e movimento: ver ADR-0014. Desde o `GameVersion` 0.19 o `@S` manda só o que mudou (`!`, `+`, `~`, `-`), o `@ME` vai sem X e Z e há o comando `REFRESH`. |

---

> **Retrofit de 2026-11-30** (`/architecture-decision retrofit`): as seções abaixo foram acrescentadas sem mudar nada acima.
> O `**Status**: Reverse-Documented` do topo fica como registro de origem; o status que vale é o `## Status` abaixo.

## Status

Accepted

Aceito por Alex Lima em 2026-11-30 (`/architecture-decision accept`).

Superseded in part by ADR-0014 (`@S` com ficha e movimento), marcado em 2026-11-30. Continua valendo: texto por linha, respostas na ordem, enums só crescem no fim.

Era Reverse-Documented: o código já faz isto. Fica Proposed até `/architecture-decision accept`. Ao aceitar o ADR-0014, passa a `Superseded in part by ADR-0014` (o `@S` deixa de ser completo). Continua valendo: texto por linha, respostas na ordem, enums só crescem no fim.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.6 (6000.6.7f1) no cliente; servidor dedicado em .NET 8 |
| **Domain** | Networking |
| **Layer** | Foundation |
| **Knowledge Risk** | LOW — `System.Net.Sockets` e texto UTF-8; o TLS por baixo está no ADR-0012 (MEDIUM, UnityTLS) |
| **References Consulted** | `docs/engine-reference/unity/modules/networking.md`, `docs/engine-reference/unity/VERSION.md`, `breaking-changes.md` §6.3 → 6.6, `deprecated-apis.md` §6.3 → 6.6 |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | Nenhuma além da do ADR-0012 (TLS 1.2 no player). |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001, ADR-0002 |
| **Enables** | ADR-0010, ADR-0012, ADR-0014, ADR-0017 |
| **Blocks** | Nenhum |
| **Ordering Note** | Revisado em parte pelo ADR-0014 (`@S` com ficha e movimento). |

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| systems-index.md (22) | Texto por linha, respostas na ordem, snapshot a 10 Hz, AOI | TR-platform-003, TR-maps-003 |
| combat-and-skills.md | §3.2: `HitType` numerado | TR-combat-003 |
| inventory-and-vault.md | §3.3: versão da grade | TR-inventory-005 |
| monsters-and-drops.md | §3.3: `@EV DIE`, `GOLD`, `EXP` | TR-monsters-008 |
| party-and-pk.md, social-economy.md | Chat de grupo; linhas da economia | TR-party-007, TR-economy-006 |

## Date

2026-11-30 (data do retrofit; a decisão foi documentada do código em 2026-11-29)
