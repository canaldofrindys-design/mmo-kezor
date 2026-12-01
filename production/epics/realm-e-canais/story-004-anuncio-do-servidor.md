# Story 004: Anúncio do servidor para todos os canais

> **Epic**: Realm e canais
> **Status**: In Review
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M (3–5 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-01

## Context

**GDD**: `design/gdd/maps-and-events.md`
**Requirement**: `TR-maps-008`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0010: Realm e canais: um processo com todos os canais
**ADR Decision Summary**: Um processo hospeda todos os canais; cada canal é um `World` com thread própria e o que é do servidor inteiro fica num `Realm` ator, que só conversa por filas de records imutáveis.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.6 (6000.6.7f1); servidor .NET 8 | **Risk**: LOW
**Engine Notes**: Nenhuma API da Unity no Core. No servidor do editor (Play sem domain reload, `m_EnterPlayModeOptions: 0`) as threads de `World`/`Realm` precisam parar com `Join` em `OnDisable`/`OnApplicationQuit`/`beforeAssemblyReload`; sem `Thread.Abort`.

**Control Manifest Rules (this layer)**:
- Required: código novo em `Assets/Scripts/Core/Server/Realm/`; `GameServer` implementa `IWorld` (ADR-0010)
- Required: entre threads só records imutáveis por `ConcurrentQueue`; cada thread lê a caixa no começo do próprio tick (ADR-0010)
- Forbidden: locks na lógica do tick; `UnityEngine` no Core; API .NET 5+ ou C# 10+ no Core (ADR-0001, ADR-0003)
- Guardrail: cada canal mantém o próprio orçamento de tick (~30 Hz); um canal cheio não atrasa outro (ADR-0010, ADR-0014)

---

## Acceptance Criteria

- [x] Um `World` manda `AnnounceRequest` ao `Realm` e todos os `World` recebem e repassam a todas as sessões como `@EV CHAT;notice;…` no tick em que leem a caixa.
- [x] Os anúncios que hoje saem só do processo (evento, vitória, abate PvP) passam por esse caminho.
- [x] Texto livre passa por `Protocol.Clean` e a linha fica em até 512 bytes.

---

## Implementation Notes

Hoje o anúncio vai só para as sessões do `GameServer`. Com o `Realm`, o pedido sai do `World` de origem e volta para todos, inclusive para ele mesmo (sem caminho especial). Achar os pontos de chamada com `grep -n "notice" Assets/Scripts/Core/Server`. O `@EV` sai na fila no tick em que é lido e vai para a rede no `Flush` do mesmo tick (ADR-0014 Decisão 12).

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Épico Mapas e portais: o conteúdo de cada anúncio de evento

---

## Files

- `Assets/Scripts/Core/Server/Realm/Realm.cs`
- `Assets/Scripts/Core/Server/GameServer.cs`
- `Assets/Tests/EditMode/RealmAnnounceTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Anúncio chega a todos os canais
  - Given: `Realm` com dois `World` de teste e uma sessão em cada
  - When: o World 1 manda `AnnounceRequest("Vitória da Guilda X")` e os dois fazem `Pump`
  - Then: as duas sessões têm uma linha `@EV CHAT;notice;` com o texto
  - Edge cases: World sem sessões não quebra
- **AC-2**: Pontos existentes migrados
  - Given: um abate PvP no World 1
  - When: o tick roda
  - Then: o anúncio sai pelo `Realm` (o teste conta 1 `AnnounceRequest`)
  - Edge cases: o anúncio não sai duas vezes no World de origem
- **AC-3**: Texto limpo e curto
  - Given: texto com `;`, quebra de linha e 600 bytes
  - When: anunciado
  - Then: a linha final não tem `;` extra nem `\n` e cabe em 512 bytes
  - Edge cases: texto vazio é ignorado

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: `Assets/Tests/EditMode/RealmAnnounceTests.cs`

**Status**: [x] `Assets/Tests/EditMode/RealmLoginTests.cs` (testes `Announce_*`), passando no `dotnet test`

---

## Dev Notes (2026-12-01)

- `GameServer.AnnounceAll(linha)` manda `AnnounceRequest` ao Realm, que devolve `AnnounceReply` para todos os Worlds (inclusive o de origem); cada World repassa a todas as sessões no começo do tick seguinte. Sem Realm, vai direto para as sessões, como antes.
- Passam pelo Realm: o aviso do console/GM (`Announce`), a vitória da Invasão, o Colosso da Fenda, guilda fundada, início e resultado de guerra de guildas e o abate PvP (`SysRealm`).
- **Decisão**: os avisos de começo de evento (Invasão e Fenda abrindo) continuam só no canal: cada canal tem o seu evento pela agenda, e repassar duplicaria o aviso.
- A linha é cortada em 512 bytes UTF-8 (`MaxAnnounceBytes`) e o texto passa por `Protocol.Clean`.
- Testes em `RealmLoginTests.cs` (`Announce_*`).

---

## Dependencies

- Depends on: production/epics/realm-e-canais/story-002-gameserver-iworld-realmhost.md
- Unlocks: None
