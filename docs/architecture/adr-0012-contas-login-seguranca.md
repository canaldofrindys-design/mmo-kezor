# ADR-0012: Contas, login e segurança da conexão

## Status
Accepted

Aceito por Alex Lima em 2026-11-30 (`/architecture-decision accept`).

## Date
2026-11-29

## Last Verified
2026-11-29

## Decision Makers
Alex Lima (DEC-1 e DEC-3 em `docs/architecture/architecture.md`; TLS no próprio servidor com chave fixa, escolhido em 2026-11-29); Claude (redação)

## Summary
Hoje a senha viaja em texto puro no `AUTH`, o hash PBKDF2 (120 000 iterações) roda na thread do jogo, e o bloqueio por tentativas,
os códigos de volta (`RESUME`), os comandos de GM e a regra de "uma sessão por conta" valem só dentro de um processo. Decidido: TLS na
própria conexão do jogo (`SslStream`), com certificado próprio e a impressão digital da chave (pin SPKI) conferida pelo cliente; o
`Realm` passa a ser o dono das contas online, dos códigos de volta, dos bloqueios, dos GMs e dos banimentos; o hash roda num grupo
pequeno de threads fora do `Realm` e dos `World`, com limite por sessão, por IP e no total.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.6 (6000.6.7f1) no cliente; servidor dedicado em .NET 8 |
| **Domain** | Networking / Core |
| **Layer** | Foundation |
| **Knowledge Risk** | MEDIUM — `SslStream` no player da Unity 6.6 passa pelo UnityTLS (Mono e IL2CPP): contar só com TLS 1.2; stripping do IL2CPP nas classes de cripto |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md`, `breaking-changes.md` §6.3 → 6.6, `deprecated-apis.md` §6.3 → 6.6; ADR-0004 (protocolo de texto, "TLS como passo futuro"); revisões em `production/reviews/adr-0012-*.md` |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | (1) `SslStream.AuthenticateAsClientAsync` (TLS 1.2) com `RemoteCertificateValidationCallback` no player Windows da 6.6, Mono **e** IL2CPP, contra o .NET 8 no Linux: o callback é chamado e recebe o certificado. (2) Build IL2CPP com stripping: `SHA256.Create()` e `SslStream` funcionam (senão, `link.xml` para `System.Security.Cryptography` e `System.Net.Security`). (3) `Rfc2898DeriveBytes` com SHA256 no Mono do editor (já usado hoje). (4) O pin calculado pelo leitor DER do cliente é igual ao que o `--gen-cert` imprime. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0010 (Realm dono das contas online; `LoginRequest` com `Address`; `SessionId` único no processo), ADR-0011 (conta lida e gravada pela fila; `Insert` para criar; `Version`), ADR-0004 (protocolo de texto) |
| **Enables** | Abrir o servidor ao público; ADR de guildas compartilhadas (GM e banimento valem em todos os canais) |
| **Blocks** | Stories de login, criação de conta, troca de senha, `RESUME`, comandos de GM e qualquer servidor público |
| **Ordering Note** | Revisa em parte o ADR-0004 (o "passo futuro" do TLS vira obrigatório) e o ADR-0010 (`LoginReply` ganha `ResumeToken`; pedidos novos). Quando aceito, o ADR-0004 recebe a nota `TLS: ver ADR-0012`. |

## Context

### Problem Statement
O que o código faz hoje:
- `TcpServerHost` lê e escreve linhas UTF-8 direto no `NetworkStream`. `AUTH <conta> <senha>`, `REGISTER` e o código `@TOKEN`/`RESUME`
  passam em texto puro (ADR-0004, linhas 67 e 84). Qualquer um no caminho (Wi-Fi público, provedor) lê a senha e o código.
- O `AcceptLoop` registra o cliente e já inicia leitura e escrita; o `Refuse` manda `@BYE` em texto. O `ReadLoop` usa
  `ReadLineAsync`, que lê a linha inteira para a memória antes de conferir os 512 caracteres.
- O `TcpListener` escuta em `IPAddress.Any`, inclusive o do `ServerBootstrap` no editor.
- `PasswordHasher` usa PBKDF2-SHA256, 120 000 iterações, sal de 16 bytes e comparação em tempo constante: o formato está bom. Mas
  `Register` e `Auth` chamam `Hash`/`Verify` **na thread do jogo**: cada login custa dezenas de ms de tick, e uma rajada de logins
  congela o mundo por segundos.
- `LoginBlocked`/`LoginFailed` (`GameServer.Session.cs`): 5 erros em 60 s do mesmo IP → 30 s de espera. Só por IP, só no processo.
  `REGISTER` não tem limite.
- `_tokens` (códigos de `RESUME`, uso único, 10 min após a queda) e a checagem "esta conta já está conectada" vivem em cada `GameServer`.
  Com vários canais num processo (ADR-0010), a mesma conta entraria em dois canais, e o `RESUME` só funciona no canal de origem.
- `AdminBan` grava `BannedUntil` e derruba a sessão só no canal do GM; o código de `RESUME` do banido continua valendo.
  `GmAccounts`/`AllowGm` são opções de cada `GameServer`. Não existe troca de senha.
- `ServerStatusProbe` (lista de servidores) abre TCP puro para ler o status.

### Constraints
- Um desenvolvedor, VPS Linux sem domínio garantido; nada de serviço novo para operar.
- Protocolo de texto por linha continua (ADR-0004); TLS fica por baixo, sem mudar comandos.
- O `Realm` e os `World` não podem esperar CPU pesada nem I/O (ADR-0010, Princípio 3).
- O Core é netstandard2.1 (sem `ExportSubjectPublicKeyInfo`, que é .NET 7+); certificado e chave privada só no `Kezor.Server`.
- Play Mode sem domain reload: nada `static` com thread, tudo para e solta no `Dispose`.

### Requirements
- TR-platform-001: login com hash PBKDF2, bloqueio por tentativas, banimento, lista de servidores e canais.
- Senha e código de volta nunca em texto puro na rede pública (QQ-03 da `architecture.md`).
- Uma conta, uma sessão em todo o Realm (todos os canais e a instância do cerco).

## Decision

1. **TLS na conexão do jogo.** O servidor dedicado envolve cada socket em `SslStream` antes de ler a primeira linha: TLS 1.2 e 1.3,
   sem certificado de cliente, um `SslStreamCertificateContext` reaproveitado. O certificado é próprio (ECDSA P-256; RSA 2048 se
   precisar), gerado uma vez por `Kezor.Server --gen-cert`, guardado fora do repositório (`--cert` ou `KEZOR_CERT`).
2. **Pin SPKI no cliente.** O pin é `base64(SHA-256(SubjectPublicKeyInfo DER))`, o mesmo formato do openssl. O cliente aceita o
   servidor só se o pin do certificado recebido está em `ServerEntry.Pins` da lista **embutida no build** (até dois, para a troca de
   chave). O callback ignora erros de cadeia e de nome (o certificado é próprio), recusa certificado nulo e decide só pelo pin.
   O cliente pede `SslProtocols.Tls12` (o que o UnityTLS garante), sem checar revogação.
3. **Texto puro só em loopback dos dois lados.** O `ServerBootstrap` do editor escuta só em `127.0.0.1` e fala texto; o cliente só
   manda texto para endereço de loopback. Build de release **nunca** manda texto para endereço que não é loopback. O `Kezor.Server`
   é o único servidor público e recusa texto (`--allow-plaintext` só para teste local, com aviso no log de início).
4. **Ordem de aceite no servidor.** aceitar → limites (total e por IP, contando quem ainda está no handshake) → `AuthenticateAsServerAsync`
   na tarefa da conexão, com 5 s de prazo, no máximo 64 handshakes ao mesmo tempo → registrar o cliente → `ReadLoop`/`WriteLoop` no
   mesmo `SslStream`. Acima do limite por IP, fecha sem resposta; "servidor cheio" manda `@BYE` só depois do handshake. O TLS entra no
   `TcpServerHost` como um "embrulho de stream" (`IStreamWrapper`) implementado no `Kezor.Server`, para o Core nunca carregar certificado.
   A leitura de linha passa a ter limite em bytes (para antes de 512 caracteres, sem guardar o resto).
5. **O `Realm` é dono das contas online.** Conjunto de contas com sessão (por nome, sem distinguir maiúsculas), códigos de `RESUME`,
   contadores de tentativas, lista de GMs e banimentos ativos vivem no `Realm`. `AUTH`, `REGISTER`, `RESUME` e `PASS` viram pedidos ao
   `Realm` (`LoginRequest` do ADR-0010 e os novos abaixo), todos respondidos com `LoginReply` ao `World` que pediu. Quando um `World`
   para (exceção, ADR-0010), o `Realm` solta as contas daquele canal.
6. **Hash fora das threads do jogo, com limites.** Um `PasswordWorker` com 2 threads (configurável) calcula `Hash`/`Verify` e manda o
   resultado à fila do `Realm`. O `Realm` confere o bloqueio **antes** de pedir hash. Limites: 1 hash pendente por sessão, 2 por IP,
   32 no total (contando os em andamento); acima disso, `ERR servidor ocupado, tente em alguns segundos`, sem guardar o pedido.
7. **Bloqueio por tentativas.** Por IP: o de hoje (5 erros em 60 s → 30 s), agora no `Realm`, valendo em todos os canais. Por conta:
   5 erros em 15 min → 60 s de espera para aquela conta, contado para qualquer nome, exista ou não. Nunca bloqueia a conta de vez.
   Mensagens: senha errada e conta inexistente dão sempre `ERR conta ou senha incorretas`; o bloqueio dá `ERR muitas tentativas
   erradas, espere N s` (como hoje) antes de qualquer hash. `REGISTER`: no máximo 3 contas novas por IP por hora. Aceito: o
   `REGISTER` revela que um nome já existe (`ERR conta já existe`), como em qualquer cadastro.
8. **GM e banimento no Realm.** O `Realm` confere se a conta da sessão é GM (lista `GmAccounts` do `Realm`) e preenche quem fez; o
   `World` só repassa o comando. A regra "GM não bane outro GM pelo jogo" fica no `Realm`. `BAN`, `UNBAN`, `MUTE`, `UNMUTE` e `KICK`
   valem em qualquer canal. Banir: grava a conta (lote do ADR-0011; conta offline é lida antes por `LoadRequest("acct:…")`), apaga o
   código de `RESUME` e manda `KickNotice` ao `World` da sessão. `Days = 0` é banimento para sempre (como no `AdminBan`). `AllowGm` em
   porta pública só com lista `GmAccounts` não vazia.
9. **Troca de senha.** `PASS <antiga> <nova>` vira `ChangePasswordRequest`: confere a antiga e gera a nova no `PasswordWorker`, grava a
   conta e apaga o código de `RESUME`. No console do servidor, `resetpass <conta>` gera uma senha temporária.
10. **Formato do hash continua** (`pbkdf2-sha256$iter$sal$hash`). Se as iterações configuradas sobem, o hash é refeito no próximo login
    certo e gravado com a conta. Conta inexistente é conferida contra um hash falso fixo, gerado no início com as iterações atuais.

### Architecture Diagram

```
Cliente ──TLS 1.2 (pin SPKI)──▶ Kezor.Server: aceite → limites → handshake (5 s, máx. 64) → TcpServerHost (E/S)
                                                                                    │ linhas decifradas, com Address
                                                                                    ▼
                           World (canal N) ──LoginRequest{conta, senha, Address}──▶ Realm
                                                                                     │ bloqueio por IP/conta? limite de hash? online?
                                                                                     │ LoadRequest(acct:) ──▶ PersistenceWriter
                                                                                     │ TryVerify ──▶ PasswordWorker (2 threads)
                           World ◀──LoginReply{Ok, conta, ResumeToken}──────────────  │ ◀── PasswordResult
                           World ◀──KickNotice (ban, conta em outra conexão)──────── │
```

### Key Interfaces

```csharp
#nullable enable
namespace Kezor.Core.Server.Realm
{
    // Pedidos novos (somam-se aos do ADR-0010). Login, cadastro, volta e troca de senha respondem LoginReply; GM responde GmReply.
    public sealed record RegisterRequest(int Channel, int SessionId, string Account, string Password, string Address) : RealmRequest(Channel, SessionId);
    public sealed record ResumeRequest(int Channel, int SessionId, string Account, string Token, string Address) : RealmRequest(Channel, SessionId);
    public sealed record ChangePasswordRequest(int Channel, int SessionId, string OldPassword, string NewPassword) : RealmRequest(Channel, SessionId);
    public sealed record GmCommandRequest(int Channel, int SessionId, string Command, string[] Args) : RealmRequest(Channel, SessionId);  // BAN, UNBAN, MUTE, UNMUTE, KICK
    public sealed record GmReply(int SessionId, string Line) : RealmReply(SessionId);
    // Aviso do Realm ao World onde a sessão está (SessionId é único no processo, por isso a resposta não leva canal).
    public sealed record KickNotice(int SessionId, string Message, string LogReason) : RealmReply(SessionId);
    // LoginReply (ADR-0010) passa a ser:
    //   LoginReply(int SessionId, bool Ok, string Message, AccountSnapshot? Account, string? ResumeToken)
    public sealed record WorldStopped(int Channel);         // World → Realm quando o canal para: solta as contas dele
}

namespace Kezor.Core.Server.Security
{
    public interface IPasswordWorker : IDisposable          // thread-safe; resultado vai para a fila do Realm
    {
        bool TryVerify(long requestId, string password, string stored, int targetIterations);  // false = cheio; NewHash se iterações subiram
        bool TryHash(long requestId, string password, int iterations);
    }
    public sealed record PasswordResult(long RequestId, bool Ok, string? NewHash);

    public sealed class LoginThrottle                       // só a thread do Realm usa
    {
        public string? Blocked(string address, string account, double nowSeconds);   // ERR de espera ou null
        public void Failed(string address, string account, double nowSeconds);
        public bool CanRegister(string address, double nowSeconds);
    }

    public static class SpkiPin                              // netstandard2.1: lê o SPKI do DER do certificado
    {
        public static string Of(byte[] rawCertData);         // base64(SHA-256(SubjectPublicKeyInfo))
    }
}

namespace Kezor.Core.Server
{
    public interface IStreamWrapper                          // Kezor.Server implementa com SslStream; editor e testes: identidade
    {
        Task<Stream> WrapAsync(NetworkStream raw, CancellationToken timeout);
    }
}

namespace Kezor.Core.Net
{
    public sealed class ServerEntry { /* … campos de hoje … */ public string[] Pins = Array.Empty<string>(); }
}
```

### Implementation Guidelines
- O servidor dedicado **must** recusar texto puro em porta pública; `--allow-plaintext` **must** aparecer no log de início.
- O `ServerBootstrap` **must** escutar só em `127.0.0.1`. Build de release **must never** mandar texto para endereço que não é loopback.
- O cliente **must** validar só pelo pin, com pins vindos só da lista embutida no build; **must never** aceitar certificado porque a CA
  confia nele, nem por clique do jogador. Pin errado = `ERR conexão não segura` e nenhuma linha enviada.
- `ServerStatusProbe` **must** usar o mesmo TLS com pin, com `ReadTimeout`/`WriteTimeout` do stream ajustados antes do handshake, dentro
  dos 1 500 ms da sonda.
- O handshake **must** rodar na tarefa da conexão (nunca no `AcceptLoop`), com 5 s de prazo e no máximo 64 ao mesmo tempo; quem está
  no handshake **must** contar no limite por IP.
- O certificado gerado **must** ir para PFX e ser recarregado (`EphemeralKeySet` no Linux, `MachineKeySet` no Windows), com início de
  validade um dia antes; o `--gen-cert` **must** imprimir o pin (`ExportSubjectPublicKeyInfo` do .NET 8).
- `PasswordHasher.Hash`/`Verify` **must never** rodar na thread de `World` nem do `Realm`; só no `PasswordWorker`.
- A senha **must never** ir para o log, snapshot ou campo do `Realm`; só viaja dentro do pedido até o `PasswordWorker`.
- Conta inexistente **must** chamar `TryVerify` uma vez com o hash falso fixo.
- O `Realm` **must** ser o único a decidir "conta já conectada", a emitir ou aceitar código de `RESUME` e a decidir se a sessão é GM;
  o `World` **must never** guardar token nem lista de GM.
- Código de `RESUME` **must** ser de uso único, 128 bits, comparado em tempo constante, e valer 10 min depois da queda (como hoje).
  `ResumeRequest` **must** conferir `BannedUntil`. Ban e troca de senha **must** apagar o código.
- Criar conta **must** usar `Insert` (ADR-0011) com o nome reservado no `Realm`.
- Banimento **must** derrubar a sessão em qualquer canal no mesmo tick em que o `Realm` processa o pedido.
- O certificado e a chave privada **must never** entrar no repositório nem no Core.
- **Editor e Play Mode sem domain reload:** o `PasswordWorker` **must** pertencer ao host do `Realm`, **must never** ser `static`, usa threads
  de fundo, e o `Dispose` é idempotente (sinaliza e faz `Join`), chamado com o resto no `Stop()` do ADR-0010/0011. Resultado que chega
  depois do `Realm` parar é ignorado. Testes EditMode usam 1 000 iterações (o mínimo do `Verify`) e um `IPasswordWorker` falso.

## Alternatives Considered

### Alternative 1: Proxy TLS na frente (stunnel ou nginx `stream`)
- **Description**: o jogo continua em texto puro atrás de um proxy no VPS que termina o TLS.
- **Pros**: nenhum código de TLS no servidor.
- **Cons**: mais um serviço para instalar e manter; o servidor passa a ver o IP do proxy, então o bloqueio por IP e o limite de conexões
  por endereço precisam do PROXY protocol; o cliente ainda precisa de `SslStream` e do pin.
- **Rejection Reason**: Alex Lima escolheu TLS no próprio servidor (2026-11-29). Tecnicamente, o trabalho no cliente é o mesmo, e no
  servidor `SslStream` é pouco código; fica como plano B (Risks).

### Alternative 2: Certificado de CA pública (Let's Encrypt) validado pela CA
- **Description**: domínio próprio, certificado renovado a cada 90 dias, cliente confia na CA do sistema.
- **Pros**: troca de chave sem novo build.
- **Cons**: exige domínio e renovação automática; o UnityTLS usa o próprio repositório de CAs, que pode não bater com o do Windows.
- **Rejection Reason**: mais operação para o mesmo ganho; dois pins aceitos cobrem a troca de chave.

### Alternative 3: Criptografar só a senha (desafio/resposta) e deixar o resto em texto
- **Description**: o servidor manda um sal; o cliente manda `hash(senha, sal)`.
- **Pros**: sem TLS.
- **Cons**: o código de `RESUME`, o chat e os comandos de GM continuam legíveis e alteráveis no caminho; criptografia caseira.
- **Rejection Reason**: não resolve o sequestro de sessão.

## Consequences

### Positive
- Senha, código de volta, chat e comandos de GM deixam de ser legíveis ou alteráveis na rede.
- Login não pesa mais no tick; uma rajada de logins só atrasa os logins, e poucos IPs não conseguem travar o login de todos.
- Uma conta, uma sessão em todo o Realm; `RESUME` funciona em qualquer canal; banimento e comandos de GM valem em todos.
- O jogador pode trocar a senha, e a troca derruba o código de volta antigo.

### Negative
- Trocar a chave do servidor exige um build novo do cliente (mitigado com dois pins aceitos durante a troca).
- TLS custa CPU nas threads de E/S e ~1 RTT a mais para conectar; o cliente fica em TLS 1.2.
- Login responde alguns ticks depois (fila do Realm + hash + leitura da conta).
- Um leitor DER pequeno no Core para tirar o SPKI do certificado.

## Risks
- **`SslStream` no UnityTLS (Mono/IL2CPP) se comportar diferente.** Mitigação: Verification Required (1)–(2) antes da primeira story;
  plano B é o proxy (Alternativa 1) com o mesmo pin no cliente.
- **Rajada de logins encher o `PasswordWorker`.** Mitigação: limites por sessão, por IP e total; mensagem de ocupado; o cliente tenta de
  novo depois de alguns segundos.
- **Handshakes lentos de propósito (slowloris).** Mitigação: 5 s de prazo, 64 ao mesmo tempo, contagem por IP.
- **Perder a chave privada.** Mitigação: backup do PFX junto com o backup do banco, fora do VPS.
- **Contas presas como "online" depois que um canal cai.** Mitigação: `WorldStopped` faz o `Realm` soltar as contas daquele canal.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| systems-index.md (20) | Contas e canais: login, bloqueio, banimento, lista de servidores | Decisões 5–10; `ServerEntry.Pins` (TR-platform-001) |
| systems-index.md (21) | Persistência | Criar conta, banir e trocar senha gravam pela fila do ADR-0011 (TR-platform-002) |
| systems-index.md (22) | Protocolo e snapshot | TLS por baixo, comandos iguais; leitura de linha com limite em bytes (TR-platform-003) |
| systems-index.md (23) | HUD e login | A tela de login mostra `ERR conexão não segura` e `ERR servidor ocupado` (TR-platform-004) |
| architecture.md | QQ-03: quando entra TLS no `AUTH` | Agora: pré-requisito para abrir ao público |

## Performance Implications
- **CPU**: PBKDF2 120 000 iterações ≈ 30–80 ms por login numa vCPU do .NET 8 (várias vezes mais no Mono do editor), em 2 threads
  dedicadas; TLS nas threads de E/S.
- **Memória**: um `SslStream` por conexão (dezenas de KB); 1 000 conexões cabem.
- **Load Time**: conexão ~1 RTT mais lenta; login alguns ticks mais lento.
- **Network**: cabeçalho TLS por registro; com linhas pequenas, alguns % a mais de banda (entra no ADR de orçamento de banda).

## Migration Plan
1. `--gen-cert` no `Kezor.Server` (ECDSA P-256, PFX, imprime o pin); `ServerEntry.Pins` na lista de servidores embutida; `SpkiPin` no Core
   com teste contra o pin impresso.
2. `IStreamWrapper` no `TcpServerHost`; implementação com `SslStream` no `Kezor.Server`; nova ordem de aceite (Decisão 4); leitor de linha
   com limite em bytes; `--allow-plaintext`; `ServerBootstrap` só em `127.0.0.1`.
3. Cliente: `TcpClientConnection` e `ServerStatusProbe` com `SslStream`, TLS 1.2 e pin; texto só para loopback.
4. `PasswordWorker` e `LoginThrottle` no Core; `Register`, `Auth`, `Resume`, `PASS` e os comandos de GM passam para o `Realm` (junto com o
   ADR-0010); `WorldStopped`.
5. Hash falso fixo; refazer hash quando as iterações sobem; `resetpass` no console.
6. Nota no ADR-0004 (`TLS: ver ADR-0012`) e `LoginReply` com `ResumeToken` no ADR-0010.

## Validation Criteria
- Captura de tráfego (Wireshark) de um login pela internet: nenhuma senha, código ou comando legível.
- Cliente com pin diferente: recusa antes de mandar qualquer linha. Teste: `SpkiPin.Of` do certificado gerado = pin do `--gen-cert`.
- Conexão que abre o socket e não faz handshake é fechada em 5 s; a 65ª ao mesmo tempo espera ou é recusada.
- EditMode, `IPasswordWorker` falso que nunca termina: com 32 pedidos pendentes (contando os em andamento), o próximo recebe
  `ERR servidor ocupado`; a mesma sessão não consegue ter 2 pendentes; o mesmo IP não consegue ter 3.
- EditMode: 100 `LoginRequest` ao mesmo tempo não aumentam o tick do `World` (diferença < 1 ms na média).
- EditMode: conta inexistente chama `TryVerify` uma vez com o hash falso e recebe a mesma mensagem da senha errada.
- EditMode: nenhum campo do `Realm` guarda senha (conferido por reflexão depois de um login).
- EditMode: mesma conta em `AUTH` em dois canais → o segundo recebe `ERR esta conta já está conectada`.
- EditMode: `RESUME` com o código do canal 1 funciona no canal 2; o mesmo código duas vezes falha; depois de `BAN` ou `PASS`, falha.
- EditMode: `GM BAN` no canal 1 derruba a conta que está no canal 2 no mesmo tick do `Realm`; conta que não é GM recebe `ERR`.
- EditMode: `WorldStopped(2)` solta as contas do canal 2, que conseguem entrar de novo.

## Related
- Revisa em parte: ADR-0004 (TLS deixa de ser passo futuro), ADR-0010 (`LoginReply` com `ResumeToken`, pedidos novos)
- Depende de: ADR-0010, ADR-0011, ADR-0004
- `docs/architecture/architecture.md` — TR-platform-001, QQ-03, Required ADR 3
- Revisões: `production/reviews/adr-0012-unity-specialist.md`, `production/reviews/adr-0012-td-review.md`
- Código: `Assets/Scripts/Core/Server/Accounts.cs`, `GameServer.Session.cs`, `GameServer.cs` (`Register`, `Auth`), `GameServer.Admin.cs` (`AdminBan`), `TcpServerHost.cs`, `Assets/Scripts/Core/Net/Connections.cs`, `ServerList.cs`, `Assets/Scripts/Client/ServerBootstrap.cs`
