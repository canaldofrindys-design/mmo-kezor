# Story 006: Snapshot com ficha e movimento no servidor (+, ~, -, !)

> **Epic**: Protocolo, tick e relógio
> **Status**: In Review
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: L (1,5–2 dias)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-11-30

## Context

**GDD**: — (técnico, sem GDD; sistema 22)
**Requirement**: `TR-platform-003`, `TR-maps-003`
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

- [x] Formato `@S <tempo>[|!]|item|…` com `+;<ficha>`, `~;<id>;<x>;<z>;<hp>;<maxhp>;<dir>` e `-;<id>;<motivo>` (0 saiu da vista, 1 morreu, 2 mudou de mapa/canal).
- [x] Cada sessão guarda `Known`; `-` = `Known − V`; `+` = novo ou `InfoSig` mudou; `~` = `MoveSig` mudou; parado e sem mudança não aparece.
- [x] Recomeço `!` no `PLAY`, troca de mapa e `RESUME`; `@ME` sai antes do `@S !`; `@ME` sem X e Z.
- [x] Comando `REFRESH` responde com `!` (no máximo 1 a cada 10 s por sessão).
- [x] 100 heróis parados na praça: `@S` sem itens depois do primeiro; com 10 andando, só 10 `~`.

---

## Implementation Notes

Migration Plan passo 4. Tem de sair junto com a story 007 (cliente) e o `GameVersion` 0.19; cliente velho é recusado no `HELLO`.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 007: cliente

---

## Files

- `Assets/Scripts/Core/Server/GameServer.cs (snapshot)`
- `Assets/Scripts/Core/Server/ClientView.cs`
- `Assets/Tests/EditMode/SnapshotDeltaTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Entrar, parar, andar, sair
  - Given: dois heróis
  - When: B entra na vista, para, anda, sai/faz logout
  - Then: `+` uma vez; nada; `~` só dele; `-;id;0`
  - Edge cases: ida para o cerco → `-;id;2`
- **AC-2**: Ficha muda
  - Given: B visto por A
  - When: B entra numa guilda / troca a arma
  - Then: `+` de B no próximo snapshot
  - Edge cases: —
- **AC-3**: Monstro
  - Given: monstro visto
  - When: morre e renasce
  - Then: `-;id;1` e depois `+`
  - Edge cases: —
- **AC-4**: Recomeço
  - Given: herói troca de mapa
  - When: próximo snapshot
  - Then: `@ME` antes de `@S …|!`
  - Edge cases: `REFRESH` duas vezes em 10 s → só um `!`

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/SnapshotDeltaTests.cs` — must exist and pass

**Status**: Pronto: `Assets/Tests/EditMode/SnapshotDeltaTests.cs` (7 testes: entra uma vez, parado não manda, anda só com ~, ficha nova com +; - com motivo 0, 1 e renascer com +; troca de mapa com @ME antes do @S !; REFRESH a cada 10 s; 100 heróis parados sem nada e 10 andando com 10 ~; cliente igual ao Known depois de 200 snapshots). As ~300 linhas de teste antigas que leem o @S pelo ClientState continuam passando. Medida com 100 bots: `production/qa/evidence/soak-baseline.md` (praça 85,4 → 2,3 KB/s; combate 38,2 → 12,8 KB/s). Suite: 423 passando, 5 pulados.

---

## Dev Notes (2026-11-30)

- `GameServer.SendSnapshots`: monta `+` e `~` no máximo uma vez por entidade (`SnapEntity`), e cada sessão compara com o seu `Known` (`KnownEntity`: assinaturas e rodada em que foi vista). Entidade nova para quem vê sai como `+` seguido de `~` (a ficha não tem posição).
- `-` vem com motivo: 1 monstro morto, 2 a entidade existe mas em outro mapa, 0 o resto (fora do alcance, logout, item pego ou vencido).
- `Session.Restart` liga em `EnterWorld` (PLAY, CREATE, LOGIN, RESUME) e em `Transfer` (troca de mapa); o próximo `@S` começa com `!` e limpa o `Known`.
- O `@ME` agora sai antes do `@S` em todo snapshot (no recomeço é obrigatório; nos outros não faz diferença) e vai com X e Z vazios: assim ele não muda a cada passo e não é reenviado 10 vezes por segundo.
- `REFRESH`: no máximo 1 a cada 10 s por sessão; responde `OK` e o próximo `@S` recomeça.
- `GameVersion` 0.19: cliente 0.18 é recusado no `HELLO`.

---

## Dependencies

- Depends on: production/epics/rede-protocolo-tick/story-004-ids-unicos-por-world.md, production/epics/rede-protocolo-tick/story-005-assinaturas-ficha-movimento.md
- Unlocks: production/epics/rede-protocolo-tick/story-007-snapshot-delta-cliente.md
