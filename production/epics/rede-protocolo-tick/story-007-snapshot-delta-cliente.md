# Story 007: Cliente aplica o snapshot novo e pede REFRESH

> **Epic**: Protocolo, tick e relógio
> **Status**: In Review
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M (1 dia)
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
- Required: o cliente apaga entidade só com `-` ou `!` e nunca cria entidade a partir de `~` (ADR-0014)

---

## Acceptance Criteria

- [x] `ClientState.ParseSnapshot`: `!` limpa; `+` cria/atualiza; `~` só mexe em quem existe; `-` apaga (motivo 1 → animação de morte).
- [x] `~` ou `-` com id desconhecido: ignora, loga e manda `REFRESH` (no máximo 1 a cada 10 s).
- [x] `ParseMe`/`@WELCOME` não apagam mais entidades; a posição do próprio herói vem do `~` dele.
- [x] Depois de 200 snapshots com bots andando, entrando e saindo, o conjunto do `ClientState` é igual ao `Known` de cada cliente.
- [x] `GameVersion` 0.19; nota no ADR-0004 (`@S com ficha e movimento: ver ADR-0014`).

---

## Implementation Notes

Migration Plan passos 5 e 6. Sai no mesmo build da story 006.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 006: servidor

---

## Files

- `Assets/Scripts/Core/Net/ClientState.cs`
- `Assets/Scripts/Core/Server/Protocol.cs`
- `docs/architecture/adr-0004-protocolo-texto.md`
- `Assets/Tests/EditMode/ClientSnapshotTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Aplicar
  - Given: `ClientState` vazio
  - When: `@S 1|!|+;P;…|~;…`
  - Then: entidade criada e movida
  - Edge cases: `~` de id desconhecido → sem entidade e `REFRESH`
- **AC-2**: Sincronia
  - Given: 20 bots e 2 clientes de teste
  - When: 200 snapshots
  - Then: `ClientState` = `Known`
  - Edge cases: troca de mapa no meio

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: `Assets/Tests/EditMode/ClientSnapshotTests.cs` — must exist and pass

**Status**: Pronto nos testes: `Assets/Tests/EditMode/SnapshotDeltaTests.cs` (UnknownIdIsIgnoredAndAsksForRefreshOnce, MapChangeSendsMeBeforeARestartAndTheClientKeepsTheNewMap, ClientViewMatchesKnownAfter200Snapshots). **Falta** o teste de jogo do Alex na Unity: andar, trocar de mapa, ver outro jogador entrar e sair, matar monstro e esperar renascer.

---

## Dev Notes (2026-11-30)

- `ClientState.ParseSnapshot`: `!` limpa, `+` cria ou atualiza a ficha (`ParsePlus`), `~` só mexe em quem existe e atualiza `Me.X`/`Me.Z` quando é o próprio herói, `-` apaga e dispara `EntityRemoved(entidade, motivo)`.
- A animação de morte continua vindo do `@EV DIE` (como antes); o evento `EntityRemoved` fica pronto para a vista usar o motivo se precisar.
- `~`/`-` com id desconhecido: ignora, escreve no log do jogo e liga `RefreshWanted` (no máximo 1 a cada 10 s); `KezorGame.DrainIncoming` manda o `REFRESH`.
- `@WELCOME` e `@ME` com mapa novo só sobem `MapVersion`; não apagam mais entidades. `@ME` com X e Z vazios mantém a posição (cliente 0.19 aceita os dois).
- `EntityState.Rebirths` novo (vem no `+;P`).
- `GameVersion` 0.19 e nota no ADR-0004 feitas.

---

## Dependencies

- Depends on: production/epics/rede-protocolo-tick/story-006-snapshot-delta-servidor.md
- Unlocks: production/epics/soak-100-bots/
