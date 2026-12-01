# Story 004: Ids de entidade únicos por World, nunca reusados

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

- [x] Um só `EntityIds` por `World` para heróis, monstros, drops, estandartes e pets; `_nextCharId` e `_nextEntityId` saem.
- [x] Monstro que renasce ganha id novo (ou muda `InfoSig`, ver story 005). *(Vale pela `InfoSig`, ver Dev Notes.)*
- [x] Depois de 20 000 entradas no mundo, nenhum id repetido entre heróis, monstros e drops vivos.

---

## Implementation Notes

Migration Plan passo 2. Hoje heróis começam em 1 e o resto em 10 000: depois de ~10 000 `PLAY` um herói pode ter o id de um monstro. O id do herói no mundo não é o id salvo (ADR-0011 já tira o id do repositório); conferir que nada salva o id de entidade.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 006: snapshot delta

---

## Files

- `Assets/Scripts/Core/Server/GameServer.cs`
- `Assets/Scripts/Core/Server/EntityIds.cs`
- `Assets/Tests/EditMode/EntityIdTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Sem repetição
  - Given: servidor de teste
  - When: 20 000 `PLAY`/saídas, drops e mortes de monstros
  - Then: ids vivos sem repetição; o contador só sobe
  - Edge cases: `int` não estoura em 30 dias a 1 000 ids/s? (conferir e anotar)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/EntityIdTests.cs` — must exist and pass

**Status**: [x] Logic: `Assets/Tests/EditMode/EntityIdTests.cs` (2 testes) — passando no `dotnet test` (409 no total)

---

## Dev Notes

*2026-11-30, Claude (bloco autônomo; recomendação aplicada).*

- `Assets/Scripts/Core/Server/EntityIds.cs`: contador que só sobe, começa em 1 e lança `InvalidOperationException` se esgotar (`int`: a 1 000 ids/s dura ~24 dias sem reiniciar; anotado como resposta ao edge case da story).
- `GameServer`: `_nextCharId` e `_nextEntityId` saíram; heróis (`CREATE` e `PLAY`), monstros (`Spawn`), drops (monstro, `DROP`, Fenda) e estandartes usam `_ids.Next()`. `_nextPartyId` continua (grupo não é entidade do snapshot).
- **Recomendação aplicada:** monstro que renasce **mantém** o id (trocar o id exigiria trocar a chave do dicionário de monstros e das listas do evento). O snapshot novo trata o renascimento pela `InfoSig` (story 005), como o próprio ADR permite. O AC 2 fica valendo por esse caminho.
- Nada salva o id de entidade: o repositório JSON dá ids de execução próprios e o servidor reatribui no `PLAY`.
- O teste cria 20 000 heróis (200 ficam online), larga itens no chão e confere ids únicos entre heróis, monstros e drops vivos, e que nenhum herói ganha id de monstro. Achado de passagem: com ~3 000 jogadores online o `CREATE` fica ~1 ms mais lento por jogador (procura linear de nome); anotado para o soak.

---

## Dependencies

- Depends on: None
- Unlocks: production/epics/rede-protocolo-tick/story-006-snapshot-delta-servidor.md
