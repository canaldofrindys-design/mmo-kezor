# Story 003: Teste da regra de campos entre World e Realm

> **Epic**: Realm e canais
> **Status**: In Review
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S (1–2 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-11-30

## Context

**GDD**: — (técnico)
**Requirement**: `TR-inventory-003`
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

- [x] Um teste EditMode, por reflexão, falha se um campo de `GameServer` tiver tipo do namespace `Realm` que não seja record, `IRealm` ou fila. Teste: `RealmFieldRuleTests.GameServerHoldsNoMutableRealmReference`.
- [x] O teste lista o nome do campo e o tipo culpado na mensagem de falha. Teste: `RealmFieldRuleTests.TheRuleCatchesAConcreteRealmField` (a mensagem traz campo e tipo, visto em 2026-12-02 com o `ChannelBoard`).

---

## Implementation Notes

Validation Criteria do ADR-0010 ("nenhum World com referência mutável do Realm"). Varre campos de instância e `static`, públicos e privados, inclusive das partes do `partial class`. Um record é reconhecido pelo método `<Clone>$` gerado pelo compilador.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 002: a implementação do `IWorld`

---

## Files

- `Assets/Tests/EditMode/RealmFieldRuleTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Regra de campos
  - Given: `GameServer` depois da story 002
  - When: o teste varre os campos
  - Then: passa
  - Edge cases: adicionar de propósito um campo `Realm _realm` num build local faz o teste falhar com o nome do campo

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/RealmFieldRuleTests.cs` — must exist and pass

**Status**: [x] Criado e passando no `dotnet test` (falta o Test Runner do Unity)

---

## Dev Notes

Implementado por Claude em 2026-11-30, antes do R-002 (a regra já vale e vai travar o R-002). `dotnet test`: passa.
- Arquivo: `Assets/Tests/EditMode/RealmFieldRuleTests.cs` (2 testes: a regra no `GameServer` e a prova de que ela pega um campo `Realm`).
- Falta: rodar de novo depois do R-002 e no Unity.

---

## Dependencies

- Depends on: production/epics/realm-e-canais/story-002-gameserver-iworld-realmhost.md
- Unlocks: None
