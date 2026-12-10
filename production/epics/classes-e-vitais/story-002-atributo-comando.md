# Story 002: Atributo Comando do Comandante

> **Epic**: Classes, atributos e vitais
> **Status**: Cancelled (2026-12-10: o Comandante saiu do jogo; classe única)
> **Layer**: Core
> **Type**: Logic
> **Estimate**: M (4–6 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-11-30

## Context

**GDD**: `design/gdd/classes-and-attributes.md`
**Requirement**: `TR-classes-005`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0002: Servidor autoritativo: o cliente só envia intenções
**ADR Decision Summary**: Regra e números no `Kezor.Core` (sem UnityEngine), decididos pelo servidor dentro do tick; o cliente só mostra.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.6 (6000.6.7f1); servidor .NET 8 | **Risk**: LOW
**Engine Notes**: Lógica no Core (C# 9), sem UnityEngine; testes EditMode, rodados também no `dotnet test` do `Build/Tests`.

**Control Manifest Rules (this layer)**:
- Required: regra no `Kezor.Core`, aleatoriedade por `IRandom` (ADR-0001)
- Required: o servidor decide; o cliente só envia intenção (ADR-0002)
- Forbidden: `UnityEngine` no Core (ADR-0001)
- Guardrail: nada de alocação nova por tick (ADR-0014)

---

## Acceptance Criteria

- [x] O Comandante tem o 5º atributo Comando (inicial 25, máximo 32 767) no modelo e no comando `ADD CMD <n>`; as outras classes recebem `ERR`.
- [x] Comando volta a 25 no renascimento e é salvo com o personagem (JSON com versão).
- [x] A janela do personagem mostra Comando só para o Comandante.

---

## Implementation Notes

Item da Definition of Done do GDD de classes ("Atributo Comando implementado"). Conferir no GDD o que o Comando afeta (estandartes, ordens) antes de ligar aos efeitos; esta story é só o atributo, salvar e distribuir.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Épico Combate: efeito do Comando nas skills do Comandante

---

## Files

- `Assets/Scripts/Core/Characters/CharacterClass.cs`
- `Assets/Scripts/Core/Characters/Character.cs`
- `Assets/Scripts/Core/Server/FileRepository.cs`
- `Assets/Scripts/Client/UI/Windows.cs`
- `Assets/Tests/EditMode/CommandStatTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Atributo e comando
  - Given: Comandante e Guardião
  - When: `ADD CMD 5`
  - Then: Comandante 30; Guardião `ERR`
  - Edge cases: 32 767
- **AC-2**: Renascimento e save
  - Given: Comandante com Comando 100
  - When: renascer / salvar e carregar
  - Then: 25 / 100
  - Edge cases: save antigo sem o campo carrega 25
- **AC-3**: Janela (manual)
  - Setup: logar com Comandante e com Guardião
  - Verify: janela C
  - Pass condition: Comando só no Comandante

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/CommandStatTests.cs` + screenshot da janela

**Status**: [x] Criado e passando no `dotnet test` (falta o Test Runner do Unity)

---

## Dev Notes

Implementado por Claude em 2026-11-30. `dotnet test`: os 6 testes de `CommandStatTests` passam; 332 no total.
- `StatType.Command` e `Attributes.Command`; o Comandante nasce com 25 (`ClassDefinition.InitialCommand`), as outras classes com 0. Renascer volta para 25 (vem do `BaseStats`).
- `ADD CMD <n>` (ou `ADD COM <n>`): outras classes recebem `ERR só o Comandante tem Comando` e não gastam pontos. Máximo 32 767.
- Save: campo novo `"cmd"`; save antigo sem o campo fica com o inicial da classe (não precisou subir a versão do JSON, o significado dos outros campos não mudou).
- `@ME` ganhou o Comando no **fim** da linha (cliente antigo ignora). Janela Personagem: 5ª linha "Comando" com os botões +1/+10/+100, só visível para o Comandante. `STATS` mostra `COM` para o Comandante.
- Fora desta story (GDD §3.4): o Comando ainda não muda estandartes, requisitos nem o limite da guilda.
- **Para o Alex olhar no Unity:** a janela Personagem com um Comandante (a linha nova) e com outra classe (sem a linha).

---

## Dependencies

- Depends on: None
- Unlocks: None
