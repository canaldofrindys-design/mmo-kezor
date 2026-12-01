# Story 007: GM e banimento no Realm; troca de senha

> **Epic**: Login seguro e TLS
> **Status**: In Review
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M (1 dia)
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

- [x] `BAN`, `UNBAN`, `MUTE`, `UNMUTE` e `KICK` viram `GmCommandRequest`; o `Realm` confere se a sessão é GM (lista `GmAccounts` do `Realm`) e responde `GmReply`. Conta que não é GM recebe `ERR`; GM não bane outro GM pelo jogo.
- [x] `GM BAN` no canal 1 derruba a conta que está no canal 2 no mesmo tick do `Realm` (`KickNotice`), grava a conta (lote do ADR-0011; conta offline é lida antes) e apaga o código de `RESUME`. `Days = 0` é para sempre.
- [x] `PASS <antiga> <nova>` confere a antiga e gera a nova no `PasswordWorker`, grava a conta e apaga o código de `RESUME`; `resetpass <conta>` no console gera senha temporária.
- [x] `AllowGm` em porta pública só liga com `GmAccounts` não vazia.

---

## Implementation Notes

Migration Plan passos 4 e 5. Hoje `AdminBan` (`GameServer.Admin.cs`) só derruba no canal do GM. Cliente: a tela de opções pode ganhar "Trocar senha" depois (fora desta story; o comando funciona pelo chat).

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- UI de troca de senha no cliente

---

## Files

- `Assets/Scripts/Core/Server/Realm/Realm.cs`
- `Assets/Scripts/Core/Server/GameServer.Admin.cs`
- `Build/Headless/Program.cs (resetpass)`
- `Assets/Tests/EditMode/GmRealmTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Ban entre canais
  - Given: GM no canal 1, `bob` no canal 2
  - When: `GM BAN bob 3`
  - Then: `bob` cai no mesmo tick do `Realm`; `BannedUntil` gravado; `RESUME` dele falha
  - Edge cases: `bob` offline; `Days 0`
- **AC-2**: Permissão
  - Given: conta comum
  - When: `GM BAN x`
  - Then: `ERR`
  - Edge cases: GM banindo GM → `ERR`
- **AC-3**: Troca de senha
  - Given: `alex` logado
  - When: `PASS velha nova`
  - Then: login com `nova` passa e com `velha` falha
  - Edge cases: senha antiga errada → `ERR` e conta no throttle

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/GmRealmTests.cs` — must exist and pass

**Status**: [x] `Assets/Tests/EditMode/RealmLoginTests.cs` (seção Login seguro 007), passando no `dotnet test`

---

## Dev Notes (2026-12-01)

- Com Realm, `BAN`, `UNBAN`, `MUTE`, `UNMUTE` e `KICK` (pelo jogo e pelo console) viram `GmCommandRequest`. O Realm confere a lista de GMs dele (`RealmBuilder.WithGm`; o `RealmHost` copia a do canal 1) e recusa mexer em outro GM pelo jogo (o console pode).
- **Quem aplica**: se a conta está online, o canal dono recebe `GmApply` e aplica no objeto da conta que ele tem em memória (assim a gravação do herói ao sair não desfaz o banimento); KICK, BAN e senha nova derrubam e salvam o herói na hora, e só então a conta fica livre no Realm. Offline: o canal que pediu aplica no banco (`GmReply.ApplyHere`).
- BAN e senha nova apagam o código de RESUME no Realm. `Days = 0` (ou `perm`) é para sempre, como antes.
- `PASS <atual> <nova>`: o Realm confere a atual e faz o hash da nova no `PasswordWorker` (dois passos); o World grava com a conta. Senha atual errada conta no bloqueio por IP.
- Console: `resetpass <conta>` gera uma senha temporária de 12 caracteres; ela aparece só na tela do console, nunca no arquivo de registro.
- `--gm` sem nenhuma `--gm-account` é ignorado no servidor dedicado (porta pública), com aviso no log.
- No jogo, o comando GM continua pedindo herói no mundo (como antes); o resultado sai na ordem das respostas da sessão.
- Testes em `RealmLoginTests.cs` (seção Login seguro 007): BAN no canal 1 derruba e grava a conta no canal 2 e apaga o RESUME; BAN de conta offline; conta fora da lista do Realm recusada; GM não bane GM pelo jogo, o console pode; MUTE chega ao herói no outro canal; PASS; `resetpass`. Vistos falhando sem o roteamento pelo Realm.
- **Desvio**: a story fala em "lote do ADR-0011" ao gravar a conta; enquanto o GameServer não usa o gravador (Persistência 007), grava pelo repositório atual.
- **Revisão (2026-12-01)**: conta offline: entre o Realm responder `ApplyHere` e o canal do GM gravar, um login em outro canal carregava a conta sem o BAN e, ao salvar, desfazia o banimento. Agora o Realm trava a conta (`Realm.GmLockSession`) até o canal do GM gravar e mandar o `LogoutNotice` (sempre, mesmo se a gravação falhar; `WorldStopped` também solta). Quem tenta entrar nesse intervalo de milissegundos recebe "esta conta já está conectada". Teste `GmBanOfOfflineAccount_LoginOnOtherChannelWaitsUntilTheBanIsSaved`, visto falhando antes da correção.

---

## Dependencies

- Depends on: production/epics/seguranca-login-tls/story-005-password-worker-no-realm.md
- Unlocks: None
