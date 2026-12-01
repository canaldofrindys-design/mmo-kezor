# Story 003: Dois clientes tentando abrir o mesmo baú em canais diferentes

> **Epic**: Inventário em grade e baú da conta
> **Status**: In Review
> **Layer**: Core
> **Type**: Integration
> **Estimate**: S (2–3 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-01

## Context

**GDD**: `design/gdd/inventory-and-vault.md`
**Requirement**: `TR-inventory-002`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0010: Realm e canais: um processo com todos os canais
**ADR Decision Summary**: O baú é da conta e tem um dono por vez: o `Realm` dá um lease à sessão que abriu; o lease vence em 120 s sem uso, ao fechar, sair dos 6,5 m, deslogar ou trocar de World.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.6 (6000.6.7f1); servidor .NET 8 | **Risk**: LOW
**Engine Notes**: Teste com dois clientes reais no host dedicado.

**Control Manifest Rules (this layer)**:
- Required: o servidor confere espaço, distância e limites; o cliente só envia o comando (ADR-0002)
- Required: baú com um dono por vez (`Lease`) no `Realm` (ADR-0010)
- Forbidden: o cliente mudar a grade antes do `OK` (ADR-0002)
- Guardrail: a conferência de distância do baú roda no tick sem alocar (ADR-0014)

---

## Acceptance Criteria

- [x] Com dois canais e duas contas diferentes, cada uma abre o próprio baú normalmente.
- [x] A mesma conta não consegue estar nos dois canais (sessão única), então não há dois baús abertos da mesma conta; o teste confirma pelos dois clientes.

---

## Implementation Notes

Migration Plan passo 5 do ADR-0010 (a parte do baú).

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Épico Soak

---

## Files

- `Assets/Tests/EditMode/VaultTwoChannelTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Duas contas
  - Given: host com 55901 e 55902
  - When: conta A no 1 e B no 2 abrem o baú
  - Then: os dois abrem
  - Edge cases: —
- **AC-2**: Mesma conta
  - Given: A no 1 com o baú aberto
  - When: A tenta logar no 2
  - Then: `ERR esta conta já está conectada`
  - Edge cases: depois de sair do 1, o 2 abre o baú com os mesmos itens

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: `Assets/Tests/EditMode/VaultTwoChannelTests.cs`

**Status**: [x] Criado — `Assets/Tests/EditMode/VaultTwoChannelTests.cs` (2 testes)

---

## Dev Notes (2026-12-01, Claude)

- `VaultTwoChannelTests` sobe o `RealmHost` de verdade com dois canais (threads e TCP em portas livres) e saves em JSON numa pasta temporária, com um lock em volta do repositório (no servidor dedicado é o `SynchronizedRepository`). Os clientes só mandam comandos; para pôr o herói ao lado da guardiã o teste roda uma ação na thread do canal (`RealmChannel.OnTick`), sem mexer no World de fora.
- AC-1: alex no canal 1 e bia no canal 2 abrem o baú e guardam ouro. AC-2: alex com o baú aberto no 1 recebe `ERR esta conta já está conectada` no 2; depois de sair do 1, entra no 2 e o baú tem os mesmos 100 de ouro (e só eles). Rodado 4 vezes seguidas sem falhar.

---

## Dependencies

- Depends on: production/epics/inventario-e-bau/story-002-bau-com-lease-no-realm.md, production/epics/realm-e-canais/story-005-segundo-canal.md
- Unlocks: None
