# Story 005: InfoSig e MoveSig por entidade, com teste de cada campo

> **Epic**: Protocolo, tick e relógio
> **Status**: In Review
> **Layer**: Foundation
> **Type**: Logic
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

---

## Acceptance Criteria

- [x] Cada entidade calcula `InfoSig` (hash dos campos de ficha, inclusive derivados: guilda, loja, grupo, arma e aparência, lado e cor no cerco, `B.Value`, renascimento) e `MoveSig` (x e z em décimos, hp, maxhp, direção) uma vez por snapshot.
- [x] A linha `+` fica guardada na entidade e só é remontada quando `InfoSig` muda.
- [x] Teste EditMode muda cada campo de `P`, `M`, `B` e `D` (um por vez) e confere que muda `InfoSig` ou `MoveSig`; campo novo sem passar no teste não entra.

---

## Implementation Notes

Migration Plan passo 4 (parte). Hash de 64 bits estável (FNV-1a sobre os campos), sem alocar.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 006: usar as assinaturas no envio

---

## Files

- `Assets/Scripts/Core/Server/GameServer.cs (snapshot)`
- `Assets/Scripts/Core/Server/EntitySignature.cs`
- `Assets/Tests/EditMode/EntitySignatureTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Cada campo
  - Given: entidade de cada tipo
  - When: mudar um campo por vez
  - Then: muda `InfoSig` (ficha) ou `MoveSig` (movimento), nunca nenhum
  - Edge cases: mover 0,04 m não muda `MoveSig` (décimos)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/EntitySignatureTests.cs` — must exist and pass

**Status**: Pronto: `Assets/Tests/EditMode/EntitySigTests.cs` (5 testes: cada campo de P, M, B, D e do movimento muda a assinatura, com trava pelo número de parâmetros; ficha guardada com herói parado e refeita só quando a ficha muda; monstro que renasce com o mesmo id ganha ficha nova). Suite: 416 passando, 5 pulados.

---

## Dev Notes (2026-11-30)

- `Core/Server/EntitySig.cs`: FNV-1a de 64 bits sem alocar. `Player`, `Monster`, `Banner` e `Drop` dão o `InfoSig`; `Move` dá o `MoveSig` (x e z em décimos, hp, maxhp, direção). `SnapEntity` guarda as duas assinaturas, a ficha `+;…` e a linha do `@S` de hoje.
- `GameServer.SendSnapshots` calcula as assinaturas uma vez por entidade por snapshot. A ficha `+` só é remontada quando o `InfoSig` muda; a linha atual do `@S` só quando muda alguma assinatura ou a posição exata (o protocolo de hoje manda 2 casas). O formato que vai pela rede **não mudou**: a troca para `+`/`~`/`-` é a story 006 junto com a 007. *(Atualização do mesmo dia: 006 e 007 foram feitas em seguida; a linha no formato antigo saiu e a entrada guarda a `+` e a `~`.)*
- `Monster.Lives` conta os renascimentos e entra no `InfoSig` (recomendação aplicada antes: o monstro mantém o id ao renascer; Alex confirma).
- Entidade que some do snapshot perde a entrada e volta com ficha nova.
- Lado e cor no cerco: o `P` de hoje não tem esses campos; quando o cerco existir, entram como parâmetro de `EntitySig.Player` e o teste de campos obriga o caso novo.

---

## Dependencies

- Depends on: None
- Unlocks: production/epics/rede-protocolo-tick/story-006-snapshot-delta-servidor.md
