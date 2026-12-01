# Epic: Login seguro e TLS

> **Layer**: Foundation
> **GDD**: — (técnico, sem GDD por decisão de Alex Lima em 2026-11-29; sistema 20)
> **Architecture Module**: `TcpServerHost` (`IStreamWrapper`), `TcpClientConnection`, `PasswordWorker`, `LoginThrottle`
> **Status**: Ready
> **Engine Risk**: MEDIUM
> **Stories**: 7 criadas em 2026-11-30 (001, 002, 004 In Review; 003 e 005 In Progress)
> **Manifest Version**: 2026-11-30

## Overview

TLS na própria conexão (`SslStream`, pin SPKI), hash PBKDF2 fora da thread do jogo com limites por sessão, IP e total, e bloqueios, códigos de volta, GMs e banimentos no `Realm` (ADR-0012). Mexe no cliente também. **Depois de Realm e canais.** Verificação de engine aberta: callback TLS 1.2 no UnityTLS (Mono e IL2CPP).

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|------------------|-------------|
| ADR-0012 | Contas, login e segurança da conexão | MEDIUM |
| ADR-0010 | Realm e canais: um processo com todos os canais | LOW |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-platform-001 | Login com hash PBKDF2, bloqueio por tentativas, banimento, lista de servidores e canais | ADR-0012 ✅ |
| TR-platform-006 | Cliente PC Windows x64; servidor dedicado Linux x64 em .NET 8 | ADR-0001, ADR-0011, ADR-0012 ✅ |

**Requirements covered by Accepted ADRs**: 2 / 2 · **Untraced**: None

## Stories

| # | Story | Type | Status | TR |
|---|-------|------|--------|----|
| 001 | [Pin SPKI no Core e `--gen-cert` no servidor](story-001-pin-spki-e-gen-cert.md) | Logic | In Review | `TR-platform-001`, `TR-platform-006` |
| 002 | [TLS no servidor dedicado e ordem de aceite](story-002-tls-no-servidor.md) | Integration | In Review | `TR-platform-001` |
| 003 | [Cliente e sonda de status com TLS e pin](story-003-tls-no-cliente.md) | Integration | In Progress | `TR-platform-001`, `TR-platform-006` |
| 004 | [Bloqueio por tentativas por IP, por conta e no cadastro](story-004-login-throttle.md) | Logic | In Review | `TR-platform-001` |
| 005 | [PasswordWorker e login pelo Realm com limites](story-005-password-worker-no-realm.md) | Logic | In Review | `TR-platform-001` |
| 006 | [Código de volta (RESUME) no Realm, válido em qualquer canal](story-006-resume-no-realm.md) | Logic | In Review | `TR-platform-001` |
| 007 | [GM e banimento no Realm; troca de senha](story-007-gm-ban-e-troca-de-senha.md) | Logic | In Review | `TR-platform-001` |

## Definition of Done

- Every story implemented, reviewed and closed with `/story-done`
- Every Validation Criteria item of the governing ADRs verified
- Logic and Integration stories have passing tests in the test root (`Assets/Tests/EditMode`, `Assets/Tests/PlayMode`)
- Visual/Feel and UI stories have retained screenshots in `production/qa/evidence/`; o sign-off de Visual/Feel é do próprio Alex Lima (dev solo; recomendação do PR-EPIC aplicada)

> Escrito em 2026-11-30 por Claude com autorização de Alex Lima para aplicar as recomendações (`/create-epics`, modo autônomo). PR-EPIC: CONCERNS, recomendações aplicadas (Realm separado de TLS, soak em épico próprio por último, cada TR com um dono, Core pode começar antes da Foundation).
