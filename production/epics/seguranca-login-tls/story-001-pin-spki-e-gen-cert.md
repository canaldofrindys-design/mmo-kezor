# Story 001: Pin SPKI no Core e `--gen-cert` no servidor

> **Epic**: Login seguro e TLS
> **Status**: In Review
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M (4–6 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-11-30

## Context

**GDD**: — (técnico, sem GDD; sistema 20)
**Requirement**: `TR-platform-001`, `TR-platform-006`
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

- [x] `SpkiPin.Of(byte[] rawCertData)` no Core lê o DER do certificado e devolve `base64(SHA-256(SubjectPublicKeyInfo))`, sem API .NET 5+.
- [x] `Kezor.Server --gen-cert <arquivo.pfx>` gera ECDSA P-256 com validade começando um dia antes, grava o PFX fora do repositório e imprime o pin (`ExportSubjectPublicKeyInfo`).
- [x] Teste: para um certificado ECDSA e um RSA 2048 gerados no teste, `SpkiPin.Of` é igual ao pin calculado pelo .NET 8.
- [x] `ServerEntry.Pins` (até dois) é lido do `servers.json`; entrada sem pins continua válida (servidor local).

---

## Implementation Notes

Migration Plan passo 1 do ADR-0012. Não depende do Realm: pode começar já. O leitor DER só precisa andar a estrutura `Certificate → TBSCertificate → subjectPublicKeyInfo` (7º campo, contando o `[0] version` opcional) e devolver os bytes TLV do SPKI inteiro. Comprimento DER longo (0x81, 0x82) precisa ser tratado. Certificado inválido lança `FormatException`.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 002: TLS no servidor
- Story 003: TLS no cliente

---

## Files

- `Assets/Scripts/Core/Server/Security/SpkiPin.cs`
- `Assets/Scripts/Core/Net/ServerList.cs`
- `Build/Headless/Program.cs`
- `Build/Headless/CertTool.cs`
- `Assets/Tests/EditMode/SpkiPinTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: SpkiPin igual ao do .NET
  - Given: certificados autoassinados ECDSA P-256 e RSA 2048 criados no teste
  - When: `SpkiPin.Of(cert.RawData)`
  - Then: igual a `base64(SHA256(key.ExportSubjectPublicKeyInfo()))`
  - Edge cases: DER truncado ou lixo lança `FormatException`
- **AC-2**: --gen-cert
  - Given: pasta temporária
  - When: `--gen-cert x.pfx`
  - Then: arquivo criado, pin impresso, `NotBefore` um dia antes
  - Edge cases: arquivo já existe → não sobrescreve sem `--force`
- **AC-3**: Pins no servers.json
  - Given: JSON com `pins: [a, b]` e outro sem
  - When: `ServerList.Parse`
  - Then: `Pins` com 2 e com 0
  - Edge cases: mais de dois pins → `error`

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/SpkiPinTests.cs` — must exist and pass

**Status**: [x] Logic: `Assets/Tests/EditMode/SpkiPinTests.cs` (5 testes) + `Build/Tests/ServerData/CertToolTests.cs` (3 testes) — passando no `dotnet test`

---

## Dev Notes

*2026-11-30, Claude (bloco autônomo, recomendação aplicada; Alex confirma).*

- `Assets/Scripts/Core/Server/Security/SpkiPin.cs`: leitor DER mínimo (Certificate → TBSCertificate → 7º campo, pulando o `[0] version`), tamanhos longos até 3 bytes; `SpkiPin.Of` usa `SHA256.Create()` (netstandard2.1). `IsValid(pin)` aceita só base64 de 32 bytes.
- `ServerEntry.Pins` lido de `"pins": [...]` no `servers.json`; pins inválidos são ignorados; mais de 2 → `error` e ficam os 2 primeiros (`ServerList.MaxPins`).
- `Build/Headless/Security/CertTool.cs`: `Create` (ECDSA P-256 ou RSA 2048, `NotBefore` = agora − 1 dia, 10 anos), `PinOf` (.NET 8 `ExportSubjectPublicKeyInfo`), `Generate` (não sobrescreve sem `--force`), `Load` (`EphemeralKeySet` no Linux, `MachineKeySet` no Windows). Senha do PFX opcional em `KEZOR_CERT_PASSWORD`.
- `Program.cs`: `--gen-cert <arquivo.pfx> [--force]` imprime o pin e sai (código 0; 1 se já existe; 2 se faltou o caminho). Testado no container: o segundo `--gen-cert` no mesmo arquivo recusa.
- O `Build/Tests/Kezor.Tests.csproj` passou a compilar `../Headless/Security/**`.
- Teste EditMode usa dois certificados públicos fixos (sem chave privada) com o pin conferido pelo openssl; o teste fora do Unity confere `SpkiPin.Of` = pin do .NET 8 para certificados gerados na hora (Verification Required (4) do ADR-0012).
- Pendente para a story 003: o player Unity ler o pin pelo mesmo `SpkiPin` (é Core, então já compila no cliente).

---

## Dependencies

- Depends on: None (primeira story do épico)
- Unlocks: production/epics/seguranca-login-tls/story-002-tls-no-servidor.md, production/epics/seguranca-login-tls/story-003-tls-no-cliente.md
