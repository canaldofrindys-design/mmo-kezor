# ADR-0002: Servidor autoritativo: o cliente só envia intenções

> **Reverse-documented from implementation** — gerado por `/reverse-document architecture` a partir de `Assets/Scripts/Core/Server, Assets/Scripts/Client/KezorGame.cs`
> em 2026-11-29, no commit `3281ff2`. Isto registra o que o código **faz**; o que está marcado `INTENT UNKNOWN`
> foi inferido e não confirmado pelo autor. Onde este ADR e o código discordarem, não assuma que o ADR é o requisito.

---
**Status**: Reverse-Documented
**Source**: `Assets/Scripts/Core/Server, Assets/Scripts/Client/KezorGame.cs`
**Date**: 2026-11-29
**Decision Makers**: Alex Lima (respostas em 2026-11-29); resto inferido do código
**Implementation Status**: Deployed
---

## Context

**Problem Statement**: num MMO com PvP, troca e refino, qualquer decisão no cliente vira trapaça (velocidade, dano, duplicação de itens).

## Decision

**Approach Taken** (as implemented):

O cliente manda só intenções em texto (`MOVE x z`, `ATTACK id`, `SKILL s id`, `PICK id`, `FORGE …`). O servidor move o personagem pela velocidade da classe, anda até o alcance, confere classe, nível, atributos, mana, AG, área segura e regras de PvP, e sorteia **todos** os números aleatórios. O cliente só desenha o `ClientState`.

**Key Implementation Details**:
- `MOVE`: NaN/∞ rejeitados, posição limitada ao mapa, sem teleporte.
- Itens no chão reservados ao dono (e grupo) por 15 s, somem em 90 s.
- Loja, venda, forja e reparo só na área segura da vila.
- Troca protegida contra duplicação (`ReferenceEquals` em cada espaço antes de trocar).
- Montaria: o servidor move o herói, então a velocidade não pode ser forjada no cliente.

**Clarified Rationale**:
- Pilar do jogo "MMO social com servidor autoritativo" (confirmado pelo autor em 2026-11-29).

**Code Locations**:
- `Assets/Scripts/Core/Server/GameServer*.cs`
- `Assets/Scripts/Core/Net/ClientState.cs`
- `Assets/Scripts/Client/KezorGame.cs`

## Alternatives Considered

*(inferidas do código e do `docs/ARQUITETURA.md`)*

### Alternative 1: Cliente com autoridade (P2P ou relay)

**Description**: Cada cliente decide o próprio resultado.

**Why Not Chosen**: Trapaça trivial num jogo com PvP e economia.

### Alternative 2: Autoridade parcial (cliente prevê e o servidor corrige)

**Description**: Predição de movimento no cliente.

**Why Not Chosen**: Ainda não feito; listado como passo futuro no `ARQUITETURA.md`.

## Consequences

### Positive Consequences

✅ Trapaça de dano, velocidade e itens fica no servidor.
✅ Uma regra nova é escrita uma vez, no Core.

### Negative Consequences (Trade-offs Accepted)

⚠️ Sem predição de movimento, a resposta ao clique depende da latência.
⚠️ Todo o custo de CPU da simulação fica no servidor.

### Neutral Consequences

ℹ️ Até o modo local abre um servidor de verdade (ver ADR-0006).

## Implementation Notes

- Toda regra nova vai em `Core/Server`, com teste.

## Validation

- `ServerTests`, `MultiplayerTests`, `TradeTests`, `ShopTests` exercitam as validações.

## Open Questions and Follow-Up

- Avaliar predição de movimento do próprio herói quando a latência real for medida.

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

Era Reverse-Documented: o código já faz isto. Fica Proposed até `/architecture-decision accept`.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.6 (6000.6.7f1) no cliente; servidor dedicado em .NET 8 |
| **Domain** | Networking / Core |
| **Layer** | Foundation |
| **Knowledge Risk** | LOW — regra de servidor, sem API da Unity |
| **References Consulted** | `docs/engine-reference/unity/modules/networking.md`, `docs/engine-reference/unity/VERSION.md`, `breaking-changes.md` §6.3 → 6.6, `deprecated-apis.md` §6.3 → 6.6 |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | Nenhuma de engine. Revisar a predição de movimento quando a latência real for medida (Open Questions acima). |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 |
| **Enables** | ADR-0004, ADR-0010, ADR-0011, ADR-0015, ADR-0016 |
| **Blocks** | Nenhum |
| **Ordering Note** | — |

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| classes-and-attributes.md | §3.1: pontos só pelo servidor | Comando validado no servidor (TR-classes-004) |
| combat-and-skills.md | §3.1, §6: golpe e RNG só no servidor | Servidor decide e sorteia (TR-combat-001) |
| items-and-forge.md | §3.1: sorteio da Forja no servidor, sem estado parcial | TR-items-003, TR-items-004 |
| inventory-and-vault.md | §3.4–3.5: mochila e baú por comando com OK/ERR | TR-inventory-007 |
| maps-and-events.md | §3.2: passo de vila de 2,2 m/s | Servidor limita a velocidade (TR-maps-009) |

## Date

2026-11-30 (data do retrofit; a decisão foi documentada do código em 2026-11-29)
