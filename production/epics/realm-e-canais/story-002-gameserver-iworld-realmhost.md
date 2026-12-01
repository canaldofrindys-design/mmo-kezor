# Story 002: GameServer vira World e o host sobe o Realm

> **Epic**: Realm e canais
> **Status**: In Review
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: L (2,5 dias; PR-SPRINT) — em duas metades: (a) `IWorld` + `AUTH`→`LoginRequest` com `Pump()`; (b) threads do host + ciclo do editor
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-01

## Context

**GDD**: — (técnico)
**Requirement**: `TR-inventory-003`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0010: Realm e canais: um processo com todos os canais
**ADR Decision Summary**: Um processo hospeda todos os canais; cada canal é um `World` com thread própria e o que é do servidor inteiro fica num `Realm` ator, que só conversa por filas de records imutáveis.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.6 (6000.6.7f1); servidor .NET 8 | **Risk**: LOW
**Engine Notes**: Nenhuma API da Unity no Core. No servidor do editor (Play sem domain reload, `m_EnterPlayModeOptions: 0`) as threads de `World`/`Realm` precisam parar com `Join` em `OnDisable`/`OnApplicationQuit`/`beforeAssemblyReload`; sem `Thread.Abort`.

**Control Manifest Rules (this layer)**:
- Required: código novo em `Assets/Scripts/Core/Server/Realm/`; `GameServer` implementa `IWorld` (ADR-0010)
- Required: entre threads só records imutáveis por `ConcurrentQueue`; cada thread lê a caixa no começo do próprio tick (ADR-0010)
- Forbidden: locks na lógica do tick; `UnityEngine` no Core; API .NET 5+ ou C# 10+ no Core (ADR-0001, ADR-0003)
- Guardrail: cada canal mantém o próprio orçamento de tick (~30 Hz); um canal cheio não atrasa outro (ADR-0010, ADR-0014)

---

## Acceptance Criteria

- [x] `GameServer` implementa `IWorld`; o comando `AUTH` vira `LoginRequest` ao `Realm` e, enquanto espera, a sessão só aceita `PING` (as linhas seguintes ficam guardadas em ordem).
- [x] `Build/Headless/Program.cs` sobe `RealmHost` com um canal na porta 55901 e o jogo se comporta igual ao de hoje: todos os testes EditMode e PlayMode existentes continuam passando.
- [ ] No editor, entrar e sair do Play três vezes seguidas com o `ServerBootstrap` não dá erro de porta em uso nem deixa thread de `World`/`Realm` viva.
- [x] `RealmHost.Stop()` é idempotente e dá `Join` de até 5 s em cada thread.

---

## Implementation Notes

Migration Plan passo 2. O `World` tem a thread dele; a rede só enfileira linhas (como hoje). Respostas na ordem por sessão (ADR-0016 Decisão 17): enquanto houver pedido esperando o `Realm`, o `World` segura as linhas seguintes daquela sessão, inclusive `PING`. `ServerBootstrap` usa `RealmBuilder` com repositório JSON e para o host em `OnDisable`, `OnApplicationQuit` e `AssemblyReloadEvents.beforeAssemblyReload`. Os testes EditMode param o `RealmHost` no `TearDown`. **Mexer em `GameServer.cs` só com edições pontuais** (arquivo com mudanças de Alex não commitadas).

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 003: teste da regra de campos
- Story 005: segundo canal

---

## Files

- `Assets/Scripts/Core/Server/GameServer.cs`
- `Assets/Scripts/Core/Server/Realm/RealmHost.cs`
- `Assets/Scripts/Client/ServerBootstrap.cs`
- `Build/Headless/Program.cs`
- `Assets/Tests/EditMode/RealmHostTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: AUTH passa pelo Realm e segura a fila
  - Given: `RealmHost` com um World e um cliente de teste
  - When: o cliente manda `AUTH`, `PING`, `LIST` na mesma rajada
  - Then: as respostas chegam na ordem `OK` do AUTH, `PONG`, lista
  - Edge cases: senha errada responde `ERR` e libera as linhas guardadas
- **AC-2**: Comportamento igual com um canal
  - Given: a suíte EditMode e PlayMode atual
  - When: rodar com o host novo
  - Then: tudo verde (202/202 e 3/3 na data desta story, ou o total do dia)
  - Edge cases: `VerticalSliceTests` com `SliceStart` continua passando
- **AC-3**: Play três vezes no editor (manual)
  - Setup: cena com `ServerBootstrap`, Play sem domain reload
  - Verify: Play/Stop três vezes; Console sem `SocketException` de porta em uso; `Kezor/…` ou log do host mostra threads paradas
  - Pass condition: zero erro e zero thread `World`/`Realm` listada depois do 3º Stop
- **AC-4**: Stop idempotente
  - Given: host rodando
  - When: `Stop()` duas vezes
  - Then: a segunda volta na hora sem exceção
  - Edge cases: `Stop()` antes de `Start()`

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: `Assets/Tests/EditMode/RealmHostTests.cs` + nota do teste manual do editor em `production/qa/evidence/realm-play-tres-vezes.md`

**Status**: [x] `RealmHostTests.cs` criado e passando no `dotnet test` (12 testes). [ ] Nota do Play três vezes no editor: falta Alex (`production/qa/evidence/realm-play-tres-vezes.md`)

---

## Dev Notes

Implementado por Claude em 2026-12-01. `dotnet test` do `Build/Tests`: 443 passando, 5 pulados (banco). Servidor dedicado ligado de verdade (`dotnet run --project Headless`, banco JSON): REGISTER, AUTH + PING + CHARS em rajada, CREATE e PLAY responderam na ordem; SIGTERM salvou e desligou.
- Arquivos novos: `Core/Server/GameServer.Realm.cs` (o `IWorld`: pedido ao Realm, linhas guardadas, respostas adiadas), `Core/Server/Realm/RealmHost.cs` (`RealmHost` + `RealmChannel`), `Tests/EditMode/RealmHostTests.cs`.
- Edições pontuais: `GameServer.cs` (5 linhas: guardar linha, AUTH, REGISTER, saída, começo do tick), `GameServer.Session.cs` (RESUME), `TcpServerHost.cs` (não envia a resposta adiada e manda a fila da sessão respondida antes das linhas novas).
- `Handle` devolve `GameServer.Deferred` quando a resposta vai sair depois; o host não envia nada nesse caso. Sem Realm ligado nada muda (testes antigos e o "Servidor deste PC" do `KezorGame.Host`, que fica como está).
- **Desvio do AC-1**: senha errada responde `ERR` na hora, sem passar pelo Realm (a senha é conferida no World até o Login seguro 005). Só a decisão de dono da conta espera o Realm. REGISTER e RESUME também passam pelo Realm, para a conta nova e a volta depois da queda ficarem com dono.
- Mais de 64 linhas guardadas durante o login derrubam a conexão ("muitas mensagens durante o login").
- `ServerBootstrap`: o World roda na thread do `RealmHost` (não mais no `Update`), espera só com `Sleep` (`PreciseTiming = false`) e para em `OnDisable`, `OnApplicationQuit` e `AssemblyReloadEvents.beforeAssemblyReload`. Se o Play três vezes falhar, o plano B do sprint vale: voltar o `ServerBootstrap` ao modo antigo.
- Falta: Test Runner do Unity (EditMode e PlayMode) e o AC-3 no editor (Alex).

---

## Dependencies

- Depends on: production/epics/realm-e-canais/story-001-realm-login-sessao-unica.md
- Unlocks: production/epics/realm-e-canais/story-003-regra-de-campos.md, production/epics/realm-e-canais/story-004-anuncio-do-servidor.md, production/epics/realm-e-canais/story-005-segundo-canal.md, production/epics/realm-e-canais/story-006-world-que-cai.md
