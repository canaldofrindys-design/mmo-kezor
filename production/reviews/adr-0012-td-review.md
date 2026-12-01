# Revisão TD — ADR-0012 Contas, login e segurança da conexão

**Data:** 2026-11-29 · **Revisor:** technical-director (gate TD-ADR) · **Veredito: CONCERNS**

O modelo está certo no essencial: TLS com pin SPKI, `Realm` dono de sessões/tokens/bloqueios, hash fora das threads do jogo, hash falso para conta inexistente. **A opção recomendada (`SslStream` no servidor) é sólida**: mantém o IP real para o bloqueio (sem PROXY protocol), um serviço a menos no VPS, e o proxy continua como plano B. Faltam regras de DoS e de autoridade de GM.

## Achados

**1. [blocking] Decisão 1 / Guidelines — handshake TLS sem prazo nem limite.** Handshake lento segura vaga até 60 s; no `AcceptLoop` travaria todos.
Fix: "`AuthenticateAsServerAsync` **must** rodar na tarefa da conexão, nunca no `AcceptLoop`, com prazo de 10 s; handshakes pendentes **must** contar no `MaxConnectionsPerAddress` e num teto global (64). Certificado ECDSA P-256."

**2. [blocking] Decisão 4 — fila de 32 sem justiça vira negação de login.** Quatro IPs enchem a fila. `REGISTER` não tem limite (custa hash e cria contas).
Fix: "No máximo 1 pedido de hash por sessão e 2 por IP na fila; o `LoginThrottle` **must** ser consultado antes de enfileirar. `REGISTER`: até 3 contas por IP por hora, contando no mesmo `LoginThrottle`."

**3. [should-fix] Decisão 6 — autoridade de GM.** `BanRequest.By` vem do `World`; `GmAccounts`/`AllowGm` são opção de cada `GameServer`.
Fix: "O `Realm` **must** conferir que a `SessionId` é de conta GM e preencher `By` ele mesmo; a regra 'GM não bane GM pelo jogo' passa para o `Realm`. `AllowGm` **must** ser recusado em porta pública. `UNBAN`/`MUTE`/`KICK` entre canais idem."

**4. [should-fix] Decisões 3/6 — revogação do código de `RESUME` e troca de senha.** Banir não apaga o token; não há troca de senha.
Fix: "`BanRequest` **must** apagar o código da conta; `ResumeRequest` **must** conferir `BannedUntil`. Troca de senha: `PASS <antiga> <nova>` → `ChangePasswordRequest` pelo `PasswordWorker`, apagando o token; reset pelo console."

**5. [should-fix] Decisão 5 — mensagens e enumeração.** "Resposta sempre a mesma" contradiz o `espere N s` de hoje.
Fix: "Bloqueio responde `ERR muitas tentativas, espere N s` antes de qualquer hash; o contador por conta **must** existir para qualquer nome, existindo a conta ou não. Recusar, não segurar." Aceitar por escrito que `REGISTER` revela nome existente.

**6. [should-fix] Risks — risco trocado.** Reiniciar zera o conjunto online; o risco real é um `World` cair (ADR-0010) e prender contas.
Fix: "Ao parar um `World`, o `Realm` **must** liberar as contas daquele canal."

**7. [should-fix] Key Interfaces — consistência com ADR-0010/0011.**
- `LoginReply` ganha `ResumeToken`: registrar no Ordering Note "Revisa em parte o ADR-0010".
- `KickRequest : RealmReply` quebra a convenção: renomear `KickReply`; declarar que `SessionId` é único no processo (o reply não leva `Channel`).
- Decisão 1 diz `ServerEntry.Pin`, interface diz `Pins`: usar `Pins`.
- `BanRequest.Days`: `0 = para sempre`, como o `AdminBan`. Conta offline: `LoadRequest("acct:…")` e depois `Upsert` com `Version`.
- Dizer qual reply respondem `RegisterRequest`/`ResumeRequest` (o `LoginReply`).

**8. [should-fix] Guidelines — validação do pin.**
Fix: "O callback **must** aceitar só se o SPKI bate, sem olhar os `SslPolicyErrors` de cadeia e nome; os pins **must** vir da lista embutida no build, nunca de lista baixada; build release **must never** mandar texto puro para endereço que não é loopback."

**9. [should-fix] Validation Criteria — testabilidade.** "Diferença de tempo < 10 %" e "o 33º recebe ocupado" são instáveis em EditMode.
Fix: `IPasswordWorker` falso que não esvazia a fila; teste de que conta inexistente chama `TryVerify` uma vez com o hash falso. "Soltar a referência à senha" não dá para testar: trocar por "nenhum campo do `Realm` guarda a senha" (reflexão).

**10. [should-fix] Decisão 1 — linha sem limite antes do login.** `ReadLineAsync` junta a linha inteira antes de conferir os 512 caracteres.
Fix: leitor com limite de bytes por linha.

**11. [nit] GDD Requirements.** Sistema 22 é "Protocolo e snapshot". QQ-03 é da `architecture.md`, não do `game-concept.md`. Somar o 21 (ban/criação pela fila) e o 23 (tela de login mostra `ERR conexão não segura`).

**12. [nit] `IPasswordWorker`.** `TryVerify` precisa das iterações-alvo para gerar `NewHash`. O hash falso **must** usar as iterações atuais.

**13. [nit] Excesso de engenharia.** Nada grave. O backoff 2^(n−5) pode virar "5 erros em 15 min → 60 s por conta". TLS 1.2 é o piso (UnityTLS não negocia 1.3).

## Para aprovar
Resolver 1 e 2; incorporar 3–10.
