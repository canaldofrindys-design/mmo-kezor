# Story 003: Cliente e sonda de status com TLS e pin

> **Epic**: Login seguro e TLS
> **Status**: In Progress
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M (1 dia)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-11-30

## Context

**GDD**: — (técnico, sem GDD; sistema 20)
**Requirement**: `TR-platform-001`, `TR-platform-006`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0012: Contas, login e segurança da conexão
**ADR Decision Summary**: TLS na própria conexão (`SslStream`, pin SPKI conferido pelo cliente, texto puro só em loopback); o `Realm` é dono das contas online, códigos de volta, bloqueios, GMs e banimentos; o hash PBKDF2 roda num `PasswordWorker` fora das threads do jogo, com limites por sessão, IP e total.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.6 (6000.6.7f1); servidor .NET 8 | **Risk**: MEDIUM
**Engine Notes**: `SslStream` no player da Unity 6.6 passa pelo UnityTLS (Mono e IL2CPP): contar só com TLS 1.2; o stripping do IL2CPP pode remover cripto (`link.xml` para `System.Security.Cryptography` e `System.Net.Security`). Verification Required (1), (2) e (4) do ADR-0012 antes de fechar.

**Control Manifest Rules (this layer)**:
- Required: senha e código de `RESUME` nunca em texto puro fora de loopback; o cliente valida só pelo pin da lista embutida (ADR-0012)
- Required: `PasswordHasher.Hash`/`Verify` só no `PasswordWorker`, nunca na thread de `World` nem do `Realm` (ADR-0012)
- Forbidden: certificado ou chave privada no repositório ou no Core; senha em log, snapshot ou campo do `Realm` (ADR-0012)
- Forbidden: `UnityEngine` e API .NET 5+ no Core (ADR-0001); `static` com thread no Core (Play sem domain reload)
- Required: pin errado = `ERR conexão não segura` e nenhuma linha enviada; nunca aceitar certificado pela CA nem por clique do jogador (ADR-0012)

---

## Acceptance Criteria

- [x] `TcpClientConnection` envolve o socket em `SslStream` com `SslProtocols.Tls12`; o callback ignora erro de cadeia e de nome, recusa certificado nulo e aceita só se `SpkiPin.Of` está em `ServerEntry.Pins`.
- [x] Pin errado: o cliente mostra `ERR conexão não segura` e nenhuma linha sai.
- [ ] Texto puro só para endereço de loopback; build de release nunca manda texto para outro endereço. *(Código pronto em `ClientTls`; a regra liga com `ClientTls.RequireTlsForRemote = true` depois que o VPS tiver certificado — ver Dev Notes.)*
- [x] `ServerStatusProbe` usa o mesmo TLS com pin, com `ReadTimeout`/`WriteTimeout` ajustados antes do handshake, dentro dos 1 500 ms.
- [ ] Verification Required do ADR-0012: callback chamado no player Windows Mono **e** IL2CPP contra o servidor .NET 8; `SslStream` e `SHA256` funcionam com stripping (registrar resultado em `production/qa/evidence/`).

---

## Implementation Notes

Migration Plan passo 3. Se o UnityTLS não chamar o callback, parar e aplicar o plano B do ADR (proxy) — decisão do Alex. A tela de login já mostra mensagens `ERR`; conferir que `ERR servidor ocupado` também aparece.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 002: servidor
- Épico Rede: orçamento de banda com o TLS

---

## Files

- `Assets/Scripts/Core/Net/Connections.cs`
- `Assets/Scripts/Core/Net/ServerList.cs`
- `Assets/Link.xml`
- `Build/Tests/ServerData/TlsClientTests.cs`
- `production/qa/evidence/tls-unity-player.md`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Pin certo e errado
  - Given: servidor TLS de teste
  - When: `TcpClientConnection` com o pin certo / com outro pin
  - Then: conecta / `ERR conexão não segura` sem linha enviada
  - Edge cases: lista com dois pins, o segundo certo
- **AC-2**: Loopback
  - Given: entrada sem pins
  - When: host `127.0.0.1` / host público
  - Then: texto puro / recusa
  - Edge cases: `localhost` e `::1`
- **AC-3**: Sonda
  - Given: servidor TLS
  - When: `ServerStatusProbe.Probe`
  - Then: status lido em ≤ 1 500 ms
  - Edge cases: servidor que não responde → offline no prazo
- **AC-4**: Player (manual)
  - Setup: build Windows Mono e IL2CPP; servidor no VPS ou na VM Linux
  - Verify: login
  - Pass condition: entra; Wireshark não mostra `AUTH` legível

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: `Build/Tests/ServerData/TlsClientTests.cs` + `production/qa/evidence/tls-unity-player.md`

**Status**: [~] Integration: `Build/Tests/ServerData/TlsClientTests.cs` (5 testes) + Logic: `Assets/Tests/EditMode/ClientTlsTests.cs` (11 casos) passando; **falta** `production/qa/evidence/tls-unity-player.md` (teste no player Mono e IL2CPP, do Alex)

---

## Dev Notes

*2026-11-30, Claude (bloco autônomo; recomendações aplicadas, Alex confirma). Status In Progress: falta só a verificação no player.*

- `Assets/Scripts/Core/Net/ClientTls.cs`: `Open(raw, host, pins)` — com pins faz `SslStream.AuthenticateAsClient(host, null, Tls12, false)` e o callback aceita só se `SpkiPin.Of(cert)` está na lista (ignora cadeia e nome; certificado nulo recusa). Falha vira `AuthenticationException("conexão não segura")`.
- `TcpClientConnection(host, port, pins = null)`: pin errado → `Error = "conexão não segura"`, `Connected = false`, nenhuma linha enviada (o servidor nunca registra a conexão; testado).
- `ServerStatusProbe.Probe(host, port, timeoutMs, pins = null)`: `ReadTimeout`/`WriteTimeout` ajustados antes do handshake; servidor que aceita e não fala é largado dentro do prazo (testado < 2,5 s com 1 500 ms).
- Cliente: `KezorGame._pins` vem de `ServerEntry.Pins` na tela de login (só servidores da lista, `ServerKind.Remote`); o servidor deste PC e o modo dev usam lista vazia (texto em loopback).
- **Recomendação aplicada:** `ClientTls.RequireTlsForRemote = false` (const) e `RefusePlaintext = false` no `Program.cs` até o servidor do VPS ter certificado e o `servers.json` embutido ter o pin. Ligar antes deixaria o jogo e os amigos sem conseguir entrar no servidor atual. Ordem para ligar: (1) `--gen-cert` no VPS e `KEZOR_CERT` no `kezor.env`; (2) pin no `servers.json`; (3) novo build do cliente; (4) trocar as duas constantes para `true`.
- IL2CPP: não foi criado `link.xml` (nome de assembly errado quebra o build). Se o teste IL2CPP falhar por stripping, criar `Assets/link.xml` com `<assembly fullname="System"><namespace fullname="System.Net.Security" preserve="all"/></assembly>` e `<assembly fullname="mscorlib"><namespace fullname="System.Security.Cryptography" preserve="all"/></assembly>`.
- **Falta (Alex):** build Windows Mono e IL2CPP, servidor com `--cert`, `servers.json` com o pin; logar e anotar o resultado em `production/qa/evidence/tls-unity-player.md` (Verification Required (1) e (2) do ADR-0012). Se o UnityTLS não chamar o callback, plano B do ADR (proxy) — decisão do Alex.

---

## Dependencies

- Depends on: production/epics/seguranca-login-tls/story-002-tls-no-servidor.md
- Unlocks: None
- 2026-12-01: conferido no código o pedido das Implementation Notes: a tela de login mostra qualquer resposta `ERR` do AUTH/REGISTER
  (`KezorGame.Login.cs`, `_loginError = r.Substring(4)`), então o `ERR servidor ocupado, tente em alguns segundos` do worker de
  senha aparece como "servidor ocupado, tente em alguns segundos". Ver na tela fica junto do teste no player.
