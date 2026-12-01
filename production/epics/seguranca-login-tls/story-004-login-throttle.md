# Story 004: Bloqueio por tentativas por IP, por conta e no cadastro

> **Epic**: Login seguro e TLS
> **Status**: In Review
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S (3–4 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-11-30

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

- [x] `LoginThrottle.Blocked(address, account, now)`: 5 erros em 60 s do mesmo IP → 30 s; 5 erros em 15 min da mesma conta (exista ou não, sem distinguir maiúsculas) → 60 s. Devolve `ERR muitas tentativas erradas, espere N s` ou `null`.
- [x] `CanRegister(address, now)`: no máximo 3 contas novas por IP por hora.
- [x] Nunca bloqueia uma conta de vez; os contadores esquecem entradas velhas (memória não cresce sem limite).

---

## Implementation Notes

Classe pura, só usada pela thread do `Realm` (ADR-0012 Decisão 7). Não depende do Realm para ser escrita e testada; a story 005 a liga. O comportamento atual (`LoginBlocked`/`LoginFailed` em `GameServer.Session.cs`) é o ponto de partida.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 005: ligar no Realm

---

## Files

- `Assets/Scripts/Core/Server/Security/LoginThrottle.cs`
- `Assets/Tests/EditMode/LoginThrottleTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Por IP
  - Given: throttle novo
  - When: 5 `Failed` do IP A em 59 s
  - Then: `Blocked(A, x)` com espera ≤ 30 s; IP B livre
  - Edge cases: 61 s depois o primeiro erro não conta
- **AC-2**: Por conta
  - Given: 5 erros da conta `Alex` vindos de 5 IPs em 14 min
  - When: `Blocked(F, "alex")`
  - Then: espera ≤ 60 s
  - Edge cases: conta inexistente bloqueia igual
- **AC-3**: Cadastro
  - Given: 3 cadastros do IP A
  - When: 4º na mesma hora / depois de 1 h
  - Then: `false` / `true`
  - Edge cases: —
- **AC-4**: Memória
  - Given: 100 000 IPs diferentes com 1 erro
  - When: avançar 2 h e chamar `Failed` de novo
  - Then: entradas velhas removidas
  - Edge cases: —

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/LoginThrottleTests.cs` — must exist and pass

**Status**: [x] Logic: `Assets/Tests/EditMode/LoginThrottleTests.cs` (7 testes) — passando no `dotnet test`

---

## Dev Notes

*2026-11-30, Claude (bloco autônomo).*

- `Assets/Scripts/Core/Server/Security/LoginThrottle.cs`: três dicionários (IP, conta sem distinguir maiúsculas, cadastro por IP) com listas de horários; a cada 60 s (`SweepEvery`) apaga chaves cujo último registro saiu da janela + espera. Números públicos e ajustáveis (`MaxFailures`, `IpWindow`, `IpLock`, `AccountWindow`, `AccountLock`, `MaxRegistersPerHour`).
- `CanRegister` já conta o cadastro quando devolve `true` (a story 005 chama só uma vez por `REGISTER`).
- A mensagem é a mesma de hoje (`ERR muitas tentativas erradas, espere N s`), com a maior espera entre IP e conta.
- Ainda **não ligado**: o `GameServer` continua com `LoginBlocked`/`LoginFailed` próprios até a story 005 mover o login para o `Realm`.

---

## Dependencies

- Depends on: None
- Unlocks: production/epics/seguranca-login-tls/story-005-password-worker-no-realm.md
