# Story 005: PasswordWorker e login pelo Realm com limites

> **Epic**: Login seguro e TLS
> **Status**: In Progress
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: L (1–1,5 dia)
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
- Required: o `Realm` confere o bloqueio antes de pedir hash; o `PasswordWorker` pertence ao host do `Realm`, não é `static` e tem `Dispose` idempotente com `Join` (ADR-0012)

---

## Acceptance Criteria

- [x] `PasswordWorker` (2 threads, configurável) faz `TryVerify`/`TryHash` e põe `PasswordResult` na fila do `Realm`; resultado que chega depois do `Realm` parar é ignorado.
- [ ] `AUTH` e `REGISTER` viram `LoginRequest`/`RegisterRequest` ao `Realm`. Limites: 1 hash pendente por sessão, 2 por IP, 32 no total (contando os em andamento); acima disso `ERR servidor ocupado, tente em alguns segundos`.
- [x] Conta inexistente chama `TryVerify` uma vez com um hash falso fixo e recebe `ERR conta ou senha incorretas`, igual à senha errada. *(worker feito e testado; a resposta `ERR` sai do Realm na parte 2)*
- [x] Se as iterações configuradas subiram, o hash é refeito no próximo login certo e gravado com a conta. *(worker devolve `NewHash`; gravar com a conta é do Realm na parte 2)*
- [ ] 100 `LoginRequest` ao mesmo tempo não aumentam o tick do `World` (diferença < 1 ms na média); nenhum campo do `Realm` guarda a senha (reflexão depois de um login).

---

## Implementation Notes

Migration Plan passos 4 e 5. Depende de o `Realm` existir e o `GameServer` falar com ele (Realm e canais 001–002). Testes com 1 000 iterações e um `IPasswordWorker` falso que só termina quando o teste manda. `REGISTER` usa `Insert` (ADR-0011) com o nome reservado no `Realm` enquanto o hash roda.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 006: RESUME
- Story 007: GM, ban e troca de senha

---

## Files

- `Assets/Scripts/Core/Server/Security/PasswordWorker.cs`
- `Assets/Scripts/Core/Server/Realm/Realm.cs`
- `Assets/Scripts/Core/Server/Realm/RealmMessages.cs`
- `Assets/Scripts/Core/Server/GameServer.cs (Auth, Register)`
- `Assets/Tests/EditMode/PasswordWorkerTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Limites
  - Given: `IPasswordWorker` falso que nunca termina
  - When: 32 pedidos de IPs diferentes, depois o 33º; 2 da mesma sessão; 3 do mesmo IP
  - Then: `ERR servidor ocupado` no 33º, no 2º da sessão e no 3º do IP
  - Edge cases: quando um termina, abre vaga
- **AC-2**: Conta inexistente
  - Given: worker falso que conta chamadas
  - When: `AUTH fantasma x`
  - Then: 1 `TryVerify` com o hash falso; mensagem igual à da senha errada
  - Edge cases: bloqueio responde antes de qualquer hash
- **AC-3**: Tick do World
  - Given: `World` com 50 heróis
  - When: 100 `AUTH` no mesmo tick
  - Then: média de tick com diferença < 1 ms
  - Edge cases: —
- **AC-4**: Sem senha guardada
  - Given: login completo
  - When: reflexão nos campos do `Realm`
  - Then: nenhum `string` igual à senha
  - Edge cases: —

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/PasswordWorkerTests.cs` — must exist and pass

**Status**: [~] Parte 1: `Assets/Tests/EditMode/PasswordWorkerTests.cs` (5 testes: senha certa, errada e conta inexistente; hash novo; refaz o hash quando as iterações subiram; limites por sessão, IP e total contando os que rodam; Dispose idempotente que descarta resultado atrasado). **Falta** a parte 2, que depende do Realm (R-002): AUTH/REGISTER virando LoginRequest/RegisterRequest e a medida de tick com 100 logins.

---

## Dev Notes (2026-11-30, parte 1)

- `Core/Server/Security/PasswordWorker.cs`: `IPasswordWorker` (`TryVerify`, `TryHash`, `TryTake`) e `PasswordWorker` com 2 threads, limites 1 por sessão, 2 por IP e 32 no total (contando os que estão rodando) e `BusyMessage` = `ERR servidor ocupado, tente em alguns segundos`.
- Conta inexistente: `storedHash` null confere contra um hash falso fixo com as mesmas iterações e devolve `Ok = false`, igual à senha errada.
- Senha certa com menos iterações que as configuradas devolve `NewHash` (o dono grava com a conta).
- `Dispose` idempotente (Interlocked), `CompleteAdding` e `Join`; resultado que termina depois de parar é descartado. A senha só fica no item da fila e é apagada depois do uso.
- Ainda **não está ligado** ao jogo: o `GameServer` continua fazendo o hash na thread do jogo até o Realm existir (R-002). O que falta está nos ACs sem marca.

---

## Dependencies

- Depends on: production/epics/realm-e-canais/story-002-gameserver-iworld-realmhost.md, production/epics/seguranca-login-tls/story-004-login-throttle.md
- Unlocks: production/epics/seguranca-login-tls/story-006-resume-no-realm.md
