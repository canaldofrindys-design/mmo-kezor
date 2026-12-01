# Story 002: TLS no servidor dedicado e ordem de aceite

> **Epic**: Login seguro e TLS
> **Status**: In Review
> **Layer**: Foundation
> **Type**: Integration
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

**Engine**: Unity 6.6 (6000.6.7f1); servidor .NET 8 | **Risk**: MEDIUM
**Engine Notes**: Core em netstandard2.1 / C# 9, sem `UnityEngine`; certificado e chave privada só no `Kezor.Server` (.NET 8). Testes EditMode rodam também no `dotnet test` do `Build/Tests`.

**Control Manifest Rules (this layer)**:
- Required: senha e código de `RESUME` nunca em texto puro fora de loopback; o cliente valida só pelo pin da lista embutida (ADR-0012)
- Required: `PasswordHasher.Hash`/`Verify` só no `PasswordWorker`, nunca na thread de `World` nem do `Realm` (ADR-0012)
- Forbidden: certificado ou chave privada no repositório ou no Core; senha em log, snapshot ou campo do `Realm` (ADR-0012)
- Forbidden: `UnityEngine` e API .NET 5+ no Core (ADR-0001); `static` com thread no Core (Play sem domain reload)
- Guardrail: handshake na tarefa da conexão, nunca no `AcceptLoop`; 5 s de prazo, no máximo 64 ao mesmo tempo (ADR-0012)

---

## Acceptance Criteria

- [x] `TcpServerHost` recebe um `IStreamWrapper`; o `Kezor.Server` implementa com `SslStream` (TLS 1.2 e 1.3, `SslStreamCertificateContext` reaproveitado); editor e testes usam identidade.
- [x] Ordem de aceite: limites (total e por IP, contando quem está no handshake) → handshake com 5 s de prazo e no máximo 64 ao mesmo tempo → registrar → `ReadLoop`/`WriteLoop`. Acima do limite por IP fecha sem resposta; "servidor cheio" manda `@BYE` só depois do handshake.
- [x] A leitura de linha tem limite em bytes: para antes de 512 caracteres sem guardar o resto da linha na memória.
- [ ] O `Kezor.Server` recusa texto puro; `--allow-plaintext` liga texto e escreve um aviso no log de início. O `ServerBootstrap` do editor escuta só em `127.0.0.1`. *(Parcial: `--allow-plaintext`, o aviso e o `127.0.0.1` estão feitos; a recusa liga junto com a story 003 — ver Dev Notes.)*
- [x] Socket que conecta e não faz handshake é fechado em 5 s (teste com cliente que só abre o TCP).

---

## Implementation Notes

Migration Plan passo 2. O `IStreamWrapper` mora no Core (`Task<Stream> WrapAsync(NetworkStream raw, CancellationToken timeout)`); o `SslStream` e o PFX ficam só no `Build/Headless`. Teste de integração no `Build/Tests` com o certificado gerado pela story 001 (em memória) e um `SslStream` cliente que aceita pelo pin. **Mexer em `TcpServerHost.cs` com edições pontuais.**

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 003: cliente
- Story 004–007: o que acontece depois que a linha chega

---

## Files

- `Assets/Scripts/Core/Server/TcpServerHost.cs`
- `Assets/Scripts/Core/Server/IStreamWrapper.cs`
- `Assets/Scripts/Client/ServerBootstrap.cs`
- `Build/Headless/TlsStreamWrapper.cs`
- `Build/Headless/Program.cs`
- `Build/Tests/ServerData/TlsHostTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Login por TLS
  - Given: `TcpServerHost` com `TlsStreamWrapper` e certificado de teste
  - When: cliente `SslStream` com o pin certo manda `HELLO`
  - Then: recebe a resposta de sempre
  - Edge cases: cliente em texto puro → conexão fechada sem resposta legível
- **AC-2**: Prazo e limite de handshake
  - Given: servidor com TLS
  - When: 3 sockets abrem e não falam; 65 handshakes simultâneos
  - Then: fechados em ≤ 5 s; o 65º espera ou é recusado
  - Edge cases: os que estão no handshake contam no limite por IP
- **AC-3**: Linha longa
  - Given: conexão aberta
  - When: linha de 100 000 bytes sem `\n`
  - Then: a conexão cai sem alocar a linha inteira
  - Edge cases: 511 caracteres passam; UTF-8 de 2 bytes
- **AC-4**: Texto puro
  - Given: `Kezor.Server` sem `--cert`
  - When: inicia sem `--allow-plaintext`
  - Then: sai com erro claro; com a flag, inicia e loga o aviso
  - Edge cases: `ServerBootstrap` só aceita em 127.0.0.1

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: `Build/Tests/ServerData/TlsHostTests.cs` — must exist and pass

**Status**: [x] Integration: `Build/Tests/ServerData/TlsHostTests.cs` (6 testes) + Logic: `Assets/Tests/EditMode/TcpLineLimitTests.cs` (2 testes) — passando no `dotnet test` (373 no total)

---

## Dev Notes

*2026-11-30, Claude (bloco autônomo; recomendações aplicadas, Alex confirma).*

- `Assets/Scripts/Core/Server/IStreamWrapper.cs`: `IStreamWrapper { bool Secure; Task<Stream> WrapAsync(NetworkStream, CancellationToken) }` e `PlainStreamWrapper` (identidade).
- `TcpServerHost(game, port, wrapper = null, bind = null)`: chamadas antigas continuam iguais. Novo `Admit` por conexão: vaga num `SemaphoreSlim(64)` e handshake dentro do mesmo prazo (`HandshakeTimeoutSeconds = 5`); o prazo também fecha o socket, mesmo se o wrapper ignorar o token. `HandshakingCount` conta quem está no handshake, e o limite por IP soma esses. "Servidor cheio" responde `@BYE` depois do handshake, já pelo stream cifrado.
- **Recomendação aplicada:** acima do limite por IP, com TLS fecha sem resposta (ADR); em texto puro (editor) continua mandando `@BYE muitas conexões deste endereço`, como antes, para não mudar o que o jogador vê no teste local (`MultiplayerTests.ConnectionLimitsAndGoodbyeReasons` continua valendo).
- `LineReader` interno: buffer de 4 KB, guarda no máximo `MaxLineBytes = 2 048` bytes (512 caracteres × 4 do UTF-8) da linha; passou sem `\n`, a conexão cai. O `@BYE mensagem grande demais` agora tem até 2 s para sair antes de soltar a conexão (antes o socket fechava antes do aviso).
- `Build/Headless/Security/TlsStreamWrapper.cs`: `SslStream`, TLS 1.2 e 1.3, `SslStreamCertificateContext.Create(cert, null, offline: true)`, sem certificado de cliente.
- `Program.cs`: `--cert <pfx>` ou `KEZOR_CERT` liga o TLS e loga o pin. **Recomendação aplicada:** a recusa do texto puro (`RefusePlaintext`) fica **desligada** até a story 003 (cliente com TLS); sem certificado o servidor sobe em texto puro com `AVISO` no log. Ligar agora deixaria o jogo sem conseguir entrar no servidor do VPS. A story 003 troca `RefusePlaintext` para `true`.
- `ServerBootstrap` escuta só em `127.0.0.1`. O servidor "deste PC" do modo antigo (`KezorGame.Host`) não mudou.
- Testado no container de ponta a ponta: `Kezor.Server --gen-cert` + `--cert`, e `openssl s_client -tls1_2` recebeu `Conectado` e `OK pong`.
- `docs/SERVIDOR-ONLINE.md` ganhou a seção "Conexão segura (TLS) — em preparação" (não ligar no VPS antes da story 003).

---

## Dependencies

- Depends on: production/epics/seguranca-login-tls/story-001-pin-spki-e-gen-cert.md
- Unlocks: None
