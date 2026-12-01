# Story 002: Baú da conta com um dono por vez no Realm

> **Epic**: Inventário em grade e baú da conta
> **Status**: In Review
> **Layer**: Core
> **Type**: Logic
> **Estimate**: L (1–1,5 dia)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-01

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

- [x] Dois `VaultOpen` da mesma conta (sessões diferentes, simuladas) — só um recebe lease; `VaultCommit` com lease errado é recusado.
- [x] O lease vence em 120 s sem `VPUT`/`VTAKE`/`VMOVE`/`VGOLD*`, ao fechar, ao sair dos 6,5 m, ao deslogar ou trocar de World.
- [x] `VAULT`, `VPUT`, `VTAKE`, `VMOVE`, `VGOLDIN`/`VGOLDOUT` continuam iguais para o cliente.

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

**Status**: [x] Criado — `Assets/Tests/EditMode/VaultLeaseTests.cs` (9 testes); os 5 `VaultTests` antigos passam sem mudar

---

## Dev Notes (2026-12-01, Claude)

- Mensagens novas: `VaultLeaseRequest`, `VaultLeaseRelease` (com o número do lease) e `VaultLeaseReply`. O Realm só dá o lease à sessão dona da conta e só se ninguém o tiver; o mesmo pedido da mesma sessão recebe o mesmo número.
- No World (`GameServer.VaultLease.cs`): o primeiro comando de baú perto da guardiã pede o lease e a sessão espera com as linhas seguintes guardadas (mesmo mecanismo do login); o comando roda quando o lease chega, então o cliente recebe as mesmas respostas, na mesma ordem. Longe da guardiã, o comando responde o erro de distância sem pedir nada ao Realm.
- O lease cai em `VCLOSE`, ao sair dos 6,5 m (conferido no envio do snapshot e uma vez por segundo, sem alocar), com 120 s sem `VAULT`/`VPUT`/`VTAKE`/`VMOVE`/`VGOLD*` (relógio de parede do servidor, `IClock`), ao voltar para a seleção ou sair (depois de salvar o herói). O Realm também solta quando a conta sai e quando o canal para (`WorldStopped`). Lease que cai com a janela aberta manda `@VAULT CLOSE` (o cliente já trata).
- **Desvio**: o `VaultCommit` ainda não existe (a gravação do baú passa pelo `PersistenceWriter` só na Persistência 007 parte 2). A conferência do lease na gravação está pronta como `Realm.HoldsVaultLease(conta, canal, sessão, número)` e o teste confirma que número velho ou outra sessão são recusados. Até lá o baú grava como hoje, como a própria story manda.
- Sem Realm (testes antigos, "Servidor deste PC") o baú funciona como antes.
- Vistos falhando: com o pedido de lease desligado (7 dos 9) e com a expiração por tempo desligada (o teste dos 120 s).

---

## Dependencies

- Depends on: production/epics/realm-e-canais/story-002-gameserver-iworld-realmhost.md
- Unlocks: production/epics/inventario-e-bau/story-003-bau-em-dois-canais.md
