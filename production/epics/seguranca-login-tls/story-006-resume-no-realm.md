# Story 006: Código de volta (RESUME) no Realm, válido em qualquer canal

> **Epic**: Login seguro e TLS
> **Status**: In Review
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M (4–6 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-01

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

- [x] O `Realm` emite o código de `RESUME` no `LoginReply` (128 bits, uso único, comparado em tempo constante, vale 10 min depois da queda); o `World` não guarda token.
- [x] `RESUME` com o código do canal 1 funciona no canal 2; o mesmo código duas vezes falha.
- [x] `ResumeRequest` confere `BannedUntil`; depois de `BAN` ou `PASS` o código falha.
- [x] `WorldStopped(N)` solta as contas do canal N, que conseguem entrar de novo.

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

**Status**: [x] `Assets/Tests/EditMode/RealmLoginTests.cs` (testes de RESUME), passando no `dotnet test`

---

## Dev Notes (2026-12-01)

- Com Realm, o código de volta é dele: todo login aceito (AUTH, REGISTER, RESUME, `LoginRequest`) ganha um código novo de 128 bits no `LoginReply.ResumeToken`, que o World manda como `@TOKEN`. O World não guarda token (o `_tokens` do `GameServer` só vale sem Realm, nos testes antigos e no "Servidor deste PC").
- `RESUME` vira `ResumeRequest`; o Realm compara em tempo constante, consome o código e emite outro. O prazo de 10 min começa quando a sessão dona sai (`LogoutNotice`) ou o canal para (`WorldStopped`), pelo relógio do Realm (`RealmBuilder.WithClock`).
- Conexão antiga ainda dona (cabo puxado): o Realm manda `KickNotice` ao canal dela e passa a conta para a sessão nova, em qualquer canal.
- `GM BAN`/`banir` manda `RevokeResume`; banida, a conta também é recusada na resposta do login (o World relê a conta e confere `BannedUntil`). `PASS` (troca de senha) é da story 007, que só precisa mandar o mesmo `RevokeResume`.
- Testes em `RealmLoginTests.cs`: código do canal 1 no canal 2 e uso único, prazo de 10 min + 1 s, KickNotice para a conexão antiga em outro canal, ban revoga o código, `WorldStopped` solta as contas.
- **Desvio**: o arquivo de teste é `RealmLoginTests.cs` (junto com os do 005), não `ResumeRealmTests.cs`.
- **Revisão (2026-12-01)**: na primeira versão o Realm passava a conta para a sessão nova logo depois do `KickNotice`. Em outro canal, o canal novo podia carregar o herói antes de o antigo salvar (save velho; ao salvar depois, um desfazia o outro). Agora o RESUME que toma a conta espera o `LogoutNotice` do dono antigo (que sai depois do save) ou o `WorldStopped` dele. Testes `ResumeOnOtherChannel_WaitsForTheOldChannelToSaveBeforeAnswering` (visto falhando antes da correção) e `ResumeWaitingForAChannelThatStops_IsAnsweredWhenTheChannelStops`. Se o canal antigo travar sem cair, o RESUME fica esperando; o cliente cai no prazo dele e entra com senha.

---

## Dependencies

- Depends on: production/epics/seguranca-login-tls/story-005-password-worker-no-realm.md
- Unlocks: None
