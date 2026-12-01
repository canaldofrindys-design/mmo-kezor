# Story 006: Código de volta (RESUME) no Realm, válido em qualquer canal

> **Epic**: Login seguro e TLS
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M (4–6 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: —

## Context

**GDD**: — (técnico, sem GDD; sistema 20)
**Requirement**: `TR-platform-001`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0012: Contas, login e segurança da conexão
**ADR Decision Summary**: TLS na própria conexão (`SslStream`, pin SPKI conferido pelo cliente, texto puro só em loopback); o `Realm` é dono das contas online, códigos de volta, bloqueios, GMs e banimentos; o hash PBKDF2 roda num `PasswordWorker` fora das threads do jogo, com limites por sessão, IP e total.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.6 (6000.6.7f1); servidor .NET 8 | **Risk**: LOW
**Engine Notes**: Core em netstandard2.1 / C# 9, sem `UnityEngine`; certificado e chave privada só no `Kezor.Server` (.NET 8). Testes EditMode rodam também no `dotnet test` do `Build/Tests`.

**Control Manifest Rules (this layer)**:
- Required: senha e código de `RESUME` nunca em texto puro fora de loopback; o cliente valida só pelo pin da lista embutida (ADR-0012)
- Required: `PasswordHasher.Hash`/`Verify` só no `PasswordWorker`, nunca na thread de `World` nem do `Realm` (ADR-0012)
- Forbidden: certificado ou chave privada no repositório ou no Core; senha em log, snapshot ou campo do `Realm` (ADR-0012)
- Forbidden: `UnityEngine` e API .NET 5+ no Core (ADR-0001); `static` com thread no Core (Play sem domain reload)

---

## Acceptance Criteria

- [ ] O `Realm` emite o código de `RESUME` no `LoginReply` (128 bits, uso único, comparado em tempo constante, vale 10 min depois da queda); o `World` não guarda token.
- [ ] `RESUME` com o código do canal 1 funciona no canal 2; o mesmo código duas vezes falha.
- [ ] `ResumeRequest` confere `BannedUntil`; depois de `BAN` ou `PASS` o código falha.
- [ ] `WorldStopped(N)` solta as contas do canal N, que conseguem entrar de novo.

---

## Implementation Notes

Migration Plan passo 4. Hoje `_tokens` vive em cada `GameServer` (`GameServer.Session.cs`); passa para o `Realm`. O `LoginReply` ganha `ResumeToken` (nota no ADR-0010). Se a story 006 do épico Realm já tratou `WorldStopped`, aqui só se confere o teste.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 007: BAN e PASS (aqui só o efeito no código)

---

## Files

- `Assets/Scripts/Core/Server/Realm/Realm.cs`
- `Assets/Scripts/Core/Server/GameServer.Session.cs`
- `Assets/Tests/EditMode/ResumeRealmTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Entre canais
  - Given: `alex` logado no canal 1, cai
  - When: `RESUME alex <código>` no canal 2
  - Then: entra; o mesmo código de novo falha
  - Edge cases: 10 min + 1 s depois falha
- **AC-2**: Ban e troca
  - Given: código válido
  - When: `BAN` ou `PASS` e depois `RESUME`
  - Then: falha
  - Edge cases: —
- **AC-3**: Canal caído
  - Given: contas no canal 2
  - When: `WorldStopped(2)`
  - Then: as contas entram no canal 1
  - Edge cases: —

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/ResumeRealmTests.cs` — must exist and pass

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: production/epics/seguranca-login-tls/story-005-password-worker-no-realm.md
- Unlocks: None
