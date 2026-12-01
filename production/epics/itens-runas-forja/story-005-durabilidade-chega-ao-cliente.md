# Story 005: Mudança de durabilidade chega ao cliente

> **Epic**: Itens, runas e Forja Arcana
> **Status**: In Review
> **Layer**: Core
> **Type**: Logic
> **Estimate**: S (2–3 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-11-30

## Context

**GDD**: `design/gdd/items-and-forge.md`
**Requirement**: `TR-items-008`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0002: Servidor autoritativo: o cliente só envia intenções
**ADR Decision Summary**: O cliente manda só intenções (`RUNE`, `MIX`, `IMOVE`…); chance, sorteio, custo e resultado são do servidor, no `Kezor.Core` sem UnityEngine (ADR-0001), dentro do tick sem locks (ADR-0003).
**ADR Version**: 2026-11-30

**Engine**: Unity 6.6 (6000.6.7f1); servidor .NET 8 | **Risk**: LOW
**Engine Notes**: Lógica só no Core (C# 9, netstandard2.1); nenhuma API da Unity. Testes EditMode com `FixedRandom`.

**Control Manifest Rules (this layer)**:
- Required: regra no `Kezor.Core`, aleatoriedade por `IRandom` (ADR-0001)
- Required: o servidor decide chance, sorteio e débito; a prévia não tem efeito (ADR-0002)
- Forbidden: `UnityEngine` no Core; sorteio no cliente (ADR-0001, ADR-0002)
- Guardrail: nada de alocação por tick nos caminhos de item além do que já existe (ADR-0014)

---

## Acceptance Criteria

- [x] Quando a durabilidade de um item equipado cruza 20% (para baixo ou para cima) ou chega a 0, o servidor manda ao dono a linha de inventário/equipamento atualizada no mesmo tick.
- [x] O status efetivo não é salvo: depois de salvar e carregar, os status são recalculados dos campos e dão o mesmo valor.
- [x] Fora desses cruzamentos, gastar durabilidade não manda linha nova (sem tráfego por golpe).

---

## Implementation Notes

Achar onde a durabilidade é gasta em combate e onde o `REPAIR` restaura. Mandar só nos cruzamentos de faixa (100–20%, <20%, 0) para não gerar uma linha por golpe (orçamento de banda do ADR-0014).

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 001: o teste do corte pela metade

---

## Files

- `Assets/Scripts/Core/Server/GameServer.Combat.cs (ou onde a durabilidade cai)`
- `Assets/Tests/EditMode/DurabilitySyncTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Cruzar 20% avisa
  - Given: arma 11/50 equipada
  - When: perde 2 pontos (cai para 9, abaixo de 10)
  - Then: o outbox do dono tem 1 linha de equipamento com `dur` 9
  - Edge cases: `REPAIR` volta acima de 20% e também avisa
- **AC-2**: Status não salvo
  - Given: herói com arma +9 gasta
  - When: salvar e carregar pelo `FileRepository`
  - Then: dano igual antes e depois; o JSON não tem campo de status calculado
  - Edge cases: —
- **AC-3**: Sem linha por golpe
  - Given: arma 50/50
  - When: perde 1 ponto
  - Then: nenhuma linha nova
  - Edge cases: chegar a 0 avisa

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/DurabilitySyncTests.cs` — must exist and pass

**Status**: [x] Criado e passando no `dotnet test` (falta o Test Runner do Unity)

---

## Dev Notes

Implementado por Claude em 2026-11-30. `dotnet test`: os 4 testes de `DurabilitySyncTests` passam; 348 no total.
- **Achado:** antes, cada ponto de durabilidade gasto chamava `Inventory.Touch()`, e o servidor mandava o inventário inteiro de novo a cada golpe que gastava a arma ou a armadura.
- Agora `Character.WearEquipment` só chama `Touch()` quando a faixa muda (`Character.DurabilityBand`: normal, abaixo de 20%, quebrado), usando a mesma regra dos status (`dur × 5 < máximo`). O `REPAIR` já avisava.
- Os status não são salvos: o JSON só tem os campos do item, e depois de carregar o dano é o mesmo.
- O arquivo citado na story (`GameServer.Combat.cs`) não existe; a durabilidade cai em `Character.cs`.

---

## Dependencies

- Depends on: None
- Unlocks: None
