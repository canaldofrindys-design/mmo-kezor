# Story 002: Baú da conta com um dono por vez no Realm

> **Epic**: Inventário em grade e baú da conta
> **Status**: Ready
> **Layer**: Core
> **Type**: Logic
> **Estimate**: L (1–1,5 dia)
> **Manifest Version**: 2026-11-30
> **Last Updated**: —

## Context

**GDD**: `design/gdd/inventory-and-vault.md`
**Requirement**: `TR-inventory-002`, `TR-inventory-008`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0010: Realm e canais: um processo com todos os canais
**ADR Decision Summary**: O baú é da conta e tem um dono por vez: o `Realm` dá um lease à sessão que abriu; o lease vence em 120 s sem uso, ao fechar, sair dos 6,5 m, deslogar ou trocar de World.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.6 (6000.6.7f1); servidor .NET 8 | **Risk**: LOW
**Engine Notes**: Sem UnityEngine; mensagens por fila (records).

**Control Manifest Rules (this layer)**:
- Required: o servidor confere espaço, distância e limites; o cliente só envia o comando (ADR-0002)
- Required: baú com um dono por vez (`Lease`) no `Realm` (ADR-0010)
- Forbidden: o cliente mudar a grade antes do `OK` (ADR-0002)
- Guardrail: a conferência de distância do baú roda no tick sem alocar (ADR-0014)

---

## Acceptance Criteria

- [ ] Dois `VaultOpen` da mesma conta (sessões diferentes, simuladas) — só um recebe lease; `VaultCommit` com lease errado é recusado.
- [ ] O lease vence em 120 s sem `VPUT`/`VTAKE`/`VMOVE`/`VGOLD*`, ao fechar, ao sair dos 6,5 m, ao deslogar ou trocar de World.
- [ ] `VAULT`, `VPUT`, `VTAKE`, `VMOVE`, `VGOLDIN`/`VGOLDOUT` continuam iguais para o cliente.

---

## Implementation Notes

Migration Plan passo 3 do ADR-0010. O `Realm` só atende sessão que é dona da conta (regra do manifesto). O commit do baú gera `SaveBatch {conta, herói}` quando a Persistência existir; até lá, grava como hoje.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 003: dois clientes em dois canais

---

## Files

- `Assets/Scripts/Core/Server/Realm/Realm.cs`
- `Assets/Scripts/Core/Server/GameServer.cs (baú)`
- `Assets/Tests/EditMode/VaultLeaseTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Um lease por vez
  - Given: Realm com a conta `alex` aberta por S1
  - When: S2 pede `VaultOpen`
  - Then: recusado; S1 continua com o lease
  - Edge cases: S2 de outra conta abre o próprio baú
- **AC-2**: Lease vence
  - Given: lease de S1
  - When: 120 s sem operação / fechar / 6,6 m / logout / troca de World
  - Then: o lease cai e S2 consegue
  - Edge cases: operação aos 119 s renova
- **AC-3**: Protocolo igual
  - Given: os `VaultTests` atuais
  - When: rodar
  - Then: passam sem mudar
  - Edge cases: —

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/VaultLeaseTests.cs`

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: production/epics/realm-e-canais/story-002-gameserver-iworld-realmhost.md
- Unlocks: production/epics/inventario-e-bau/story-003-bau-em-dois-canais.md
