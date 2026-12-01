# ADR-0005: Persistência: JSON em arquivo hoje, migração planejada para SQL Server

> **Reverse-documented from implementation** — gerado por `/reverse-document architecture` a partir de `Assets/Scripts/Core/Server/{Accounts,CharacterRepository,FileRepository,Guilds,Ranking,MiniJson}.cs`
> em 2026-11-29, no commit `3281ff2`. Isto registra o que o código **faz**; o que está marcado `INTENT UNKNOWN`
> foi inferido e não confirmado pelo autor. Onde este ADR e o código discordarem, não assuma que o ADR é o requisito.

---
**Status**: Reverse-Documented
**Source**: `Assets/Scripts/Core/Server/{Accounts,CharacterRepository,FileRepository,Guilds,Ranking,MiniJson}.cs`
**Date**: 2026-11-29
**Decision Makers**: Alex Lima (migrar para SQL Server, 2026-11-29); resto inferido
**Implementation Status**: Partial (JSON em produção; SQL Server planejado)
---

## Context

**Problem Statement**: contas, personagens, baú, guildas e ranking precisam sobreviver a reinícios do servidor, e a camada de dados precisa crescer para muitos jogadores.

## Decision

**Approach Taken** (as implemented):

Hoje: repositórios por interface (`IAccountRepository`, `ICharacterRepository`, `IGuildRepository`, `IRankingRepository`), com implementação em memória (local e testes) e em arquivos JSON (`accounts/`, `characters/`, `guilds/`, `ranking.json`), escritos de forma atômica via `.tmp`, com o `MiniJson` próprio. Salva ao desconectar, a cada `AutosaveSeconds` e no desligamento. Senhas: hash PBKDF2-SHA256; até 5 personagens por conta.

**Decidido (autor, 2026-11-29): migrar para SQL Server.**

**Key Implementation Details**:
- As interfaces de repositório já isolam o armazenamento: o SQL Server entra como novas implementações, sem mudar a regra de jogo.
- Como o Core não usa pacotes, o cliente SQL (ex.: `Microsoft.Data.SqlClient`) deve ficar no host do servidor (`Build/Headless`) ou num assembly próprio, **não** no `Kezor.Core`.
- Autosave periódico + salvar ao sair.

**Clarified Rationale**:
- SQL Server escolhido pelo autor (2026-11-29). Motivo: INTENT UNKNOWN (familiaridade, hospedagem?).

**Code Locations**:
- `Assets/Scripts/Core/Server/FileRepository.cs`, `Accounts.cs`, `CharacterRepository.cs`, `Guilds.cs`, `Ranking.cs`, `MiniJson.cs`

## Alternatives Considered

*(inferidas do código e do `docs/ARQUITETURA.md`)*

### Alternative 1: PostgreSQL ou SQLite

**Description**: Citados no `ARQUITETURA.md`.

**Why Not Chosen**: O autor escolheu SQL Server.

### Alternative 2: Continuar em JSON

**Description**: Zero dependência.

**Why Not Chosen**: Não escala nem permite consultas (ranking, auditoria).

## Consequences

### Positive Consequences

✅ A troca de armazenamento não mexe na regra de jogo (interfaces já existem).

### Negative Consequences (Trade-offs Accepted)

⚠️ Servidor dedicado roda em Linux: exige SQL Server para Linux ou instância remota/gerenciada.
⚠️ Nova dependência só no host do servidor.
⚠️ Precisa de migração dos JSON existentes.

### Neutral Consequences

ℹ️ Escrita atômica via `.tmp` evita arquivo corrompido em queda.

## Implementation Notes

- Testes usam os repositórios em memória.

## Validation

- Testes de integração com SQL Server (ex.: em container) antes de trocar em produção.

## Open Questions and Follow-Up

- Criar ADR próprio da migração: esquema, transações (troca e baú precisam ser atômicos), ferramenta de migração dos JSON, onde o SQL Server roda.
- Revisar se o salvamento passa a ser por transação em vez de autosave em lote.

## Version History

| Date | Author | Changes |
|------|--------|---------|
| 2026-11-29 | Claude (reverse-doc) | ADR inicial a partir do código |
| 2026-11-29 | Alex Lima | Respostas: meta de 100 jogadores por canal, migração para SQL Server, só mouse e teclado no PC |

---

> **Retrofit de 2026-11-30** (`/architecture-decision retrofit`): as seções abaixo foram acrescentadas sem mudar nada acima.
> O `**Status**: Reverse-Documented` do topo fica como registro de origem; o status que vale é o `## Status` abaixo.

## Status

Superseded by ADR-0011

O código grava em SQLite ou MySQL, e Alex Lima decidiu manter assim em 2026-11-29 (DEC-2 da `architecture.md`). O plano de SQL Server não vale mais.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.6 (6000.6.7f1) no cliente; servidor dedicado em .NET 8 |
| **Domain** | Save/Load |
| **Layer** | Foundation |
| **Knowledge Risk** | LOW — só no servidor; ver o ADR-0011 |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md`, `breaking-changes.md` §6.3 → 6.6, `deprecated-apis.md` §6.3 → 6.6 |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | Nenhuma (substituído). |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | None |
| **Enables** | Nenhum (substituído) |
| **Blocks** | Nenhum |
| **Ordering Note** | Substituído por inteiro pelo ADR-0011. |

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| systems-index.md (21) | Persistência de personagens | Coberto pelo ADR-0011, não por este |

## Date

2026-11-30 (data do retrofit; a decisão foi documentada do código em 2026-11-29)
