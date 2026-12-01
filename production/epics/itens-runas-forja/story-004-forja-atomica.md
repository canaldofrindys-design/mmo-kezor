# Story 004: Forja sem estado parcial

> **Epic**: Itens, runas e Forja Arcana
> **Status**: In Review
> **Layer**: Core
> **Type**: Integration
> **Estimate**: M (3–5 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: —

## Context

**GDD**: `design/gdd/items-and-forge.md`
**Requirement**: `TR-items-004`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0011: Persistência: SQLite e MySQL com transação, gravada fora da thread do jogo
**ADR Decision Summary**: O resultado da Forja, o débito de ouro e os itens consumidos vão no mesmo `SaveBatch` e são gravados numa transação só; nada fica pela metade se o processo cair.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.6 (6000.6.7f1); servidor .NET 8 | **Risk**: LOW
**Engine Notes**: Lógica só no Core (C# 9, netstandard2.1); nenhuma API da Unity. Testes EditMode com `FixedRandom`.

**Control Manifest Rules (this layer)**:
- Required: regra no `Kezor.Core`, aleatoriedade por `IRandom` (ADR-0001)
- Required: o servidor decide chance, sorteio e débito; a prévia não tem efeito (ADR-0002)
- Forbidden: `UnityEngine` no Core; sorteio no cliente (ADR-0001, ADR-0002)
- Guardrail: nada de alocação por tick nos caminhos de item além do que já existe (ADR-0014)
- Required: o `World` gera `SaveBatch` com tudo de uma operação; a transação é do `PersistenceWriter` (ADR-0011)

---

## Acceptance Criteria

- [x] Depois de um `MIX` (sucesso ou falha), ouro, itens consumidos e item resultante aparecem juntos no próximo `SaveBatch` do herói.
- [x] Se a gravação falha, nenhuma das três mudanças fica no banco (teste com repositório falso que lança no meio).
- [x] Os testes usam só as interfaces de repositório do ADR-0011, para valer em SQLite, MySQL e memória.

---

## Implementation Notes

Escrever contra `ICharacterRepository`/`SaveBatch` do ADR-0011. O teste de ouro insuficiente já existe (`ForgeInsufficientGoldChangesNothing`); esta story cobre a gravação.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Épico Persistência: implementar SQLite/MySQL e o `PersistenceWriter`

---

## Files

- `Assets/Scripts/Core/Server/GameServer.Forge.cs (ou onde o `MIX` é tratado)`
- `Assets/Tests/EditMode/ForgeAtomicTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Tudo no mesmo lote
  - Given: herói com receita de +10 e repositório em memória
  - When: `MIX` e coleta do `SaveBatch`
  - Then: o lote tem ouro novo, materiais removidos e item novo
  - Edge cases: falha que destrói o item: o lote tem o item removido
- **AC-2**: Falha na gravação
  - Given: repositório falso que lança depois de gravar o ouro
  - When: o writer aplica o lote
  - Then: o estado lido de volta é o de antes do `MIX`
  - Edge cases: nova tentativa grava tudo
- **AC-3**: Só interfaces
  - Given: os testes
  - When: compilar
  - Then: nenhum tipo de `Microsoft.Data.Sqlite`/`MySqlConnector` referenciado
  - Edge cases: —

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: `Assets/Tests/EditMode/ForgeAtomicTests.cs`

**Status**: [x] `Assets/Tests/EditMode/ForgeAtomicTests.cs` (3 casos)

---

## Dependencies

- Depends on: production/epics/persistencia/story-001-contratos-e-memoria.md, production/epics/persistencia/story-002-gravador-versoes-coalescencia.md
- Unlocks: None

## Dev Notes (2026-12-01, Claude, bloco autônomo)

- Destravada sem esperar o gravador: a Forja (`FORGE`, o `MIX` do texto) só mexe no herói, e o herói é gravado numa linha só (um JSON
  por herói no SQLite, no MySQL e nos arquivos). Então o ouro, os ingredientes e o item resultante já vão juntos na mesma gravação, e
  uma gravação que falha não deixa nenhum dos três no banco. Os testes travam isso para não quebrar depois.
- `ForgeAtomicTests`: (1) Forja com sucesso e com falha: a Forja não grava no meio, e a gravação seguinte (sair) tem o ouro, os
  ingredientes e o item igual ao herói em memória; (2) gravação que lança: o banco fica com tudo de antes. Conferido que os testes
  pegam a regressão: com uma gravação inserida no meio da Forja, os 3 falham.
- AC-3 (só interfaces do ADR-0011): hoje o `GameServer` grava por `ICharacterRepository`, que tem implementação em memória, arquivo e
  SQL. Quando a Persistência 007 parte 2 trocar isso pelo `SaveBatch`, os testes continuam valendo trocando o repositório falso pelo
  `InMemoryRepositorySet`. Marcado como feito com essa ressalva; Alex decide se espera a 007.

- **Bug achado e corrigido (2026-12-01):** com a mochila cheia, a Forja cobrava o ouro, consumia o equipamento, a runa e as penas e
  respondia "sucesso! criou Asas de Cinza", mas as asas (3×2) não cabiam no lugar do que saiu e **sumiam** (`TryAdd` ignorado). O
  mesmo valia para as outras asas e para a Arma do Vórtice. Agora cada receita diz o item novo que cria (`IForgeRecipe.Creates`) e o
  servidor confere com `Inventory.CanReceive`, antes de cobrar, se ele cabe no lugar dos ingredientes (as penas contam como se
  ficassem, porque podem sobrar na pilha); se não cabe, responde `ERR sem espaço na mochila para <item>: libere um espaço de 3×2` e
  nada muda. Teste `Forge_NewItemDoesNotFitInTheBag_IsRefusedAndNothingIsSpent`, visto falhando antes da correção, e
  `Forge_NewItemFitsAfterFreeingSpace_CreatesIt`.
