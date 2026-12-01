# ADR-0012 review (unity-specialist)

**Verdict: CONCERNS.** The design is right. Two blocking fixes: what the pin hashes, and where the handshake runs.

1. **Blocking — Decision §1 / Key Interfaces (pin).** `X509Certificate.GetPublicKey()` returns only the key bits (RSA modulus+exponent or EC point). It does not return the SubjectPublicKeyInfo, so its SHA-256 does not match `openssl … pkey -pubin -outform der | sha256`. netstandard2.1 has no `PublicKey.ExportSubjectPublicKeyInfo` (that is .NET 7+), and Mono's `Export*` support varies. Replace with: "Pin = base64(SHA-256(DER do SubjectPublicKeyInfo)). O cliente extrai o SPKI de `GetRawCertData()` com um leitor DER mínimo no Core (`SpkiPin.Compute`). O `--gen-cert` imprime o pin com `cert.PublicKey.ExportSubjectPublicKeyInfo()` (.NET 8), e um teste confere que os dois dão o mesmo valor." Also fix "`ServerEntry.Pin`" to `Pins` in the Decision text.

2. **Blocking — Migration §2 / Guidelines (server).** Today `AcceptLoop` registers the client, enqueues `_connects` (which writes `@EV SYS;Conectado`) and starts both loops right away. `Refuse` writes `@BYE` in plaintext. Replace with: "Ordem: accept → limites (o contador por IP inclui conexões em handshake) → `AuthenticateAsServerAsync(options, ct)` com `CancelAfter(5 s)` e no máximo 64 handshakes ao mesmo tempo → registrar o cliente, `_connects`, e `ReadLoop`/`WriteLoop` sobre o **mesmo** `SslStream`. Limite por IP: fechar sem resposta. Servidor cheio: `@BYE` só depois do handshake. O TLS entra por `Func<Stream, CancellationToken, Task<Stream>>` injetado no `TcpServerHost`; a implementação fica no `Kezor.Server` (net8), e o Core não carrega certificado." Options: `Tls12|Tls13`, no client cert, a reused `ServerCertificateContext`.

3. **Should-fix — Decision §1 (TLS version), Knowledge Risk.** The Unity player (Mono and IL2CPP) uses the same BCL over UnityTLS. Expect TLS 1.2 only, so treat 1.3 as unavailable on the client. Text: "Cliente: `AuthenticateAsClient(host, null, SslProtocols.Tls12, checkCertificateRevocation: false)`. O callback **must** ignorar `RemoteCertificateChainErrors`/`NameMismatch` (certificado próprio), recusar `certificate == null`, e decidir só pelo pin. Não usar o `X509Chain`: o UnityTLS entrega uma cadeia incompleta." Add to Verification (1): IL2CPP with Managed Stripping ≥ Medium, plus a `link.xml` for `System.Security.Cryptography` if `SHA256.Create()` gets stripped.

4. **Should-fix — Migration §1 (cert).** On Windows, a certificate from `CertificateRequest.CreateSelfSigned` has an ephemeral key and the server fails. Linux is fine. Text: "Exportar para PFX e recarregar com `X509KeyStorageFlags.EphemeralKeySet` (Linux) ou `MachineKeySet` (Windows); `notBefore = agora − 1 dia`. ECDSA P-256 é o padrão, RSA 2048 o reserva se a Verification (1) falhar."

5. **Should-fix — Decision §2.** `LoopbackConnection` is used only by tests. The editor connects with `TcpClientConnection` to `ServerBootstrap`, which listens on `IPAddress.Any`. Text: "Texto puro só se o host do cliente é loopback **e** o servidor escuta em `IPAddress.Loopback`. `ServerBootstrap` (Mono) escuta só em loopback; servidor público é só o `Kezor.Server`."

6. **Should-fix — `ServerStatusProbe`, Guidelines.** `AuthenticateAsClient` has no timeout. Set `stream.ReadTimeout`/`WriteTimeout` before the handshake, inside the probe's 1500 ms.

7. **Should-fix — Decision §4, editor (item 3).** `PasswordWorker` and `LoginThrottle` work in Core: the only API they need is `Rfc2898DeriveBytes(…, HashAlgorithmName)`. Text: "O worker pertence ao `RealmHost` (nunca `static`), usa threads `IsBackground`, e tem um `Dispose` idempotente (sinaliza, depois `Join`) chamado em `OnDisable`/`OnApplicationQuit`. Resultados que chegam a um Realm já descartado são ignorados. O tempo vem do relógio do Realm." Mono's PBKDF2 is managed and several times slower. EditMode tests **must** inject iterations (≥1000, the floor in `Verify`) and a fake `IPasswordWorker`.

8. **Should-fix — Key Interfaces vs ADR-0010.** The ADR changes `LoginReply` (it adds `ResumeToken`) but lists only ADR-0004 under "Revisa em parte". Add ADR-0010 there and in the Ordering Note.

9. **Nit — Validation.** "From the 33rd request" is ambiguous with 2 running plus 32 queued. Write "32 incluindo os em andamento". The timing test "< 10 %" will be flaky; run it with the fake worker.

10. **Nit — Key Interfaces.** `KickRequest : RealmReply` is a notice from the Realm, not a request. Rename it `KickNotice`.
