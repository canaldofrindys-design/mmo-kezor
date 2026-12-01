# ADR-0014: Orçamento do tick e da banda por canal

## Status
Accepted

Aceito por Alex Lima em 2026-11-30 (`/architecture-decision accept`).

## Date
2026-11-29

## Last Verified
2026-11-30

## Decision Makers
Alex Lima ("Separar ficha e movimento", escolhido em 2026-11-29); Claude (redação)

## Summary
Hoje o servidor faz o tick e depois dorme 33 ms (o tick real é 33 ms + o trabalho), o snapshot sai na prática a cada 4 ticks, e o `@S`
reenvia a ficha inteira de cada entidade à vista: com 100 heróis na vila, ~17 KB por snapshot, ~1,4 Mbit/s por jogador. Decidido: laço
de cada `World` com prazo fixo de 33,3 ms e snapshot a cada 3º tick; orçamento medido por tick; e snapshot separado em **ficha** (o que
quase não muda, mandada quando a entidade aparece ou a ficha muda) e **movimento** (id, posição, vida e direção, só do que mudou). Quem
sai da vista é calculado por diferença de conjuntos. Ids de entidade passam a ser únicos por `World` e nunca reusados.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.6 (6000.6.7f1) no cliente e no "Servidor deste PC"; servidor dedicado em .NET 8 |
| **Domain** | Networking / Core |
| **Layer** | Foundation |
| **Knowledge Risk** | LOW — .NET padrão (`Stopwatch`, `Thread.Sleep`, `SpinWait`); P/Invoke `winmm` só no `Kezor.Server` |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md`, `breaking-changes.md` §6.3 → 6.6; ADR-0004 ("priorizar delta de snapshot"); revisões em `production/reviews/adr-0014-*.md` |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | (1) No Windows 11, se `timeBeginPeriod(1)` é respeitado pelo `Kezor.Server` em segundo plano; senão, o `SpinWait` do fim do prazo segura o ritmo. (2) GC do Mono do editor e do player (Boehm, sem gerações) com o snapshot novo: alocação por tick no Profiler. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0010 (uma thread por `World`, `RealmHost`, `HeroTicket`, `Admit`), ADR-0004 (texto por linha), ADR-0011 (autosave espalhado), ADR-0012 (TLS), ADR-0013 (tempo de jogo) |
| **Enables** | Meta de 100 jogadores por canal (TR-platform-003); ADR da instância do cerco (100 heróis juntos) |
| **Blocks** | Abrir o servidor ao público com muitos jogadores juntos; story do soak de 100 bots |
| **Ordering Note** | Revisa em parte o ADR-0004 (o `@S` deixa de ser completo) e o ADR-0003 (o laço com `Sleep(33)` fixo sai). O `GameVersion` sobe, e cliente velho é recusado no `HELLO`. |

## Context

### Problem Statement
O que o código faz hoje:
- **Laço.** `Program.cs` chama `game.Tick(dt)`, `host.Pump()` e `Thread.Sleep(33)`: com 10 ms de trabalho o tick fica em ~43 ms (23 Hz);
  no Windows o `Sleep(33)` vira ~47 ms. `dt` vai até 0,5 s. No cliente, `KezorGame.PumpHost` ("Servidor deste PC", também no build do
  jogador) e `ServerBootstrap.Update` rodam um tick por frame, no `Update`, com o `deltaTime` da Unity.
- **Ritmo do snapshot.** `_snapshotAcc` soma `dt` e zera ao passar de 0,1 s; como 3 × 33,3 ms < 0,1 s, o snapshot sai no 4º tick (7,5 Hz).
- **Ids.** `_nextCharId` começa em 1 e sobe a cada `PLAY`; `_nextEntityId` (monstro, drop, estandarte, pet) começa em 10 000. Depois de
  ~10 000 `PLAY`, um herói pode ter o id de um monstro. Monstro que renasce mantém o id.
- **Snapshot.** A cada snapshot, uma linha por entidade (`P;` com 16 campos, inclusive aparência, guilda e loja; `M;`, `B;`, `D;`) vai
  para cada jogador a até 60 m. O cliente apaga quem não veio. `@ME` (com X e Z) vai quando muda, ou seja, a cada snapshot enquanto anda.
  Troca de mapa no `@ME`/`@WELCOME` faz o cliente apagar todas as entidades.
- **Conta com 100 heróis na praça e 50 monstros:** ~17,5 KB por `@S`, ~175 KB/s por cliente, ~140 Mbit/s de saída no servidor.
  CPU: uma string de ~17 KB por jogador por snapshot, e `_sessions.Values.ToList()` a cada tick.

### Constraints
- Texto por linha continua (ADR-0004); TCP com TLS (ADR-0012) garante ordem e entrega.
- Uma thread por `World` (ADR-0010). VPS de referência: **2 vCPU**, com 2 canais cheios, `Realm`, `PersistenceWriter`, E/S e TLS.
- Um desenvolvedor: nada de binário nem biblioteca de rede nova.

### Requirements
- TR-platform-003: texto por linha, respostas na ordem, snapshot a 10 Hz, tick ~30 Hz, meta de 100 jogadores por canal.
- TR-maps-003: AOI de 60 m.
- TR-siege-002 (parte de banda): instância do cerco com até 100 heróis.

## Decision

1. **Laço com prazo fixo.** O laço de cada `World` fica no `RealmHost` (ADR-0010), não no `Program.cs`: `tick → pump → snapshot (a cada
   3º tick) → enfileirar` e dorme até o próximo prazo (`próximo += 33,3 ms`, por `Stopwatch`): `Sleep(restante − 2 ms)` e `SpinWait` no
   fim. Atrasou: o próximo começa na hora, sem rodar ticks colados; atrasou mais de 100 ms: o prazo recomeça a partir de agora. `dt` =
   tempo real desde o tick anterior, com teto de 0,1 s (o teto de 0,5 s dentro do `Tick` cai para 0,1 s). Com o teto, o tempo de jogo
   fica para trás do relógio depois de um tick lento; é intencional (ADR-0013: duração em tempo de jogo).
   - **Windows, `Kezor.Server`:** `timeBeginPeriod(1)` ao ligar e `timeEndPeriod(1)` ao parar, por P/Invoke, atrás de
     `OperatingSystem.IsWindows()`. Nunca no Core.
   - **Host dentro da Unity:** enquanto o host roda no `Update`, o `TickLoop` funciona por consulta (`NextDelayMs() == 0` → tick), no
     máximo 1 tick por frame. Quando passar para a thread do ADR-0010, dorme como no servidor e para no `Stop()` (`OnDisable`,
     `OnApplicationQuit`, `beforeAssemblyReload`).
2. **Orçamento por tick, 100 jogadores num canal, no VPS de referência:**

   | Parte | Orçamento (p99) |
   |---|---|
   | `Tick` do jogo (heróis, monstros, eventos) | 12 ms |
   | Snapshot (montar e enfileirar), no tick em que sai | 6 ms |
   | `Pump` (comandos) | 4 ms |
   | Folga | 11 ms |
   | **Total** | **33 ms** |

   O `World` mede as partes e o total e escreve no log de status (a cada 5 min) p50, p99 e máximo da janela do último minuto. p99 total
   acima de 25 ms por 1 min → aviso.
3. **Ids únicos por `World`.** Um só contador por `World` para heróis, monstros, drops, estandartes e pets, que nunca volta nem reusa.
   O `World` que admite um herói (inclusive por `HeroTicket`) dá a ele um id novo (ADR-0011 já tira o id do repositório).
4. **Snapshot com ficha e movimento.** Formato: `@S <tempo>[|!]|item|item…`, com itens:
   - `+;<ficha>`: a linha de hoje (`P;…`, `M;…`, `B;…`, `D;…`), sem os campos que foram para o movimento.
   - `~;<id>;<x>;<z>;<hp>;<maxhp>;<dir>`: posição com 1 casa decimal, direção em graus inteiros.
   - `-;<id>;<motivo>`: 0 = saiu da vista, 1 = morreu, 2 = mudou de mapa ou de canal.
   - `!` logo depois do tempo: o cliente limpa todas as entidades antes de aplicar o resto.
5. **Ficha e movimento por assinatura, calculadas no snapshot.** A cada snapshot, cada entidade calcula `InfoSig` (hash dos campos de
   ficha, inclusive os derivados: guilda por `GuildOf`, loja por `ShopTitle`, grupo por `_partyOf`, arma e aparência pelo equipamento,
   lado e cor no cerco, `B.Value`) e `MoveSig` (x e z em décimos, hp, maxhp, direção). A linha `+` fica guardada na entidade e só é
   remontada quando `InfoSig` muda; a `~` é montada uma vez por snapshot. Monstro que renasce muda `InfoSig` (renascimento conta como
   campo de ficha).
6. **Diferença de conjuntos por jogador.** Cada sessão guarda `Known: id → (InfoSig, MoveSig)`. A cada snapshot, com `V` = entidades
   visíveis (mesmo mapa, 60 m):
   - `-` para todo id em `Known` que não está em `V` (cobre logout, drop pego ou vencido, estandarte que acabou, invocação temporária,
     teleporte, saída para o cerco); o motivo vem do estado da entidade.
   - `+` para todo id de `V` que não está em `Known` ou cujo `InfoSig` mudou; o `+` grava as duas assinaturas.
   - `~` para todo id de `V` com `MoveSig` diferente do guardado.
   Entidade parada e sem mudança não aparece.
7. **Recomeço (`!`).** O servidor limpa o `Known` da sessão e manda `!` no `PLAY`, na troca de mapa, no `RESUME` e no `Admit` de um
   `HeroTicket` (canal ou cerco). No recomeço, `@ME` sai **antes** do `@S !`. O cliente limpa entidades **só** no `!`: `@ME` e `@WELCOME`
   com mapa novo só sobem `MapVersion`.
8. **Uma conexão, um escritor.** Cada `World` põe as linhas direto na fila da conexão (`IClientSink` do ADR-0010). Depois de mandar o
   `SiegeEnterRequest` (ou um `HeroTicket`), o `World` de origem **não escreve mais nada** naquela sessão; o destino escreve a partir do
   `Admit`. Assim as linhas não trocam de ordem.
9. **Cliente fora de sincronia.** `~` ou `-` com id que o cliente não conhece: ignora, escreve no log e manda `REFRESH` (no máximo 1 a
   cada 10 s); o servidor responde com `!`. O cliente **never** cria entidade a partir de `~`.
10. **`@ME` sem X e Z.** A posição do próprio herói vem do `~` dele, como a dos outros; o `@ME` volta a mudar só quando muda algo da ficha
    do jogador (atributos, ouro, buffs).
11. **Sem teto de banda por cliente.** Com o delta, a fila de 4 000 linhas por conexão continua como única proteção (derruba quem não
    consegue receber). Um teto que cortasse `~` deixaria posições velhas; fica fora até o soak mostrar necessidade.
12. **Eventos saem no tick, não no snapshot (revisão de 2026-11-30, TR-combat-007).** As linhas `@EV` (`HIT`, `DIE`, `GOLD`, `EXP`,
    avisos) entram na fila da sessão no tick em que acontecem e vão para a rede no `Flush` do fim do mesmo tick (~30 Hz), como o código
    já faz (`BroadcastNear` → `Outbox`, `TcpServerHost.Flush`). O golpe aparece no cliente até 33 ms depois, não preso aos 100 ms do
    `@S`. Elas contam no orçamento de banda e na fila de 4 000 linhas; o soak test mede `@EV` e `@S` separados.

### Architecture Diagram

```
RealmHost: thread do World N ── prazo 33,3 ms (Stopwatch; Sleep(restante−2) + SpinWait) ──────────────────
  Tick(dt ≤ 0,1) → Pump (≤ 2 000 cmds) → tick % 3 == 0: Snapshot → fila de cada conexão (IClientSink)
                                              │
     por entidade, 1 vez: InfoSig → "+;P;…" (guardada, refeita se mudou) · MoveSig → "~;id;x;z;hp;maxhp;dir"
                                              │
     por jogador: V (60 m) vs Known → "-" (Known − V) · "+" (V − Known, ou InfoSig mudou) · "~" (MoveSig mudou)
                                              ▼
                         "@S 123.4|+;P;…|~;77;10.2;5.0;880;900;90|-;81;0"     recomeço: "@ME …" depois "@S 0.0|!|+;…"
```

### Key Interfaces

```csharp
#nullable enable
namespace Kezor.Core.Server
{
    // Laço de um World: prazo fixo, medição por parte. Relógio injetável para teste.
    public sealed class TickLoop
    {
        public TickLoop(Func<long> nowTicks, double hz = 30.0, double maxDt = 0.1);   // produção: Stopwatch.GetTimestamp
        public double NextDelayMs();                       // quanto falta até o prazo (0 = hora do tick)
        public float BeginTick();                          // devolve dt; recomeça o prazo se atrasou > 100 ms
        public bool IsSnapshotTick { get; }                // a cada 3º tick
        public void Mark(TickPart part);
        public TickStats TakeStats();                      // janela do último minuto
    }
    public enum TickPart { Game, Snapshot, Pump, Total }
    public sealed record TickStats(double[] P50Ms, double[] P99Ms, double[] MaxMs, int Ticks, int Late);

    internal sealed class EntityIds { public int Next(); }   // um por World, nunca reusa

    internal sealed class ClientView                        // só a thread do World mexe
    {
        public readonly Dictionary<int, (long info, long move)> Known = new Dictionary<int, (long, long)>();
        public bool ResetPending = true;
    }
}
// Cliente (Kezor.Core.Net.ClientState): "!" limpa; "+" cria/atualiza; "~" só mexe em quem existe; "-" apaga (motivo 1 → animação de morte).
// ParseMe/@WELCOME não apagam mais entidades. Comando novo: REFRESH.
```

### Implementation Guidelines
- O laço **must** dormir até o prazo, nunca um valor fixo depois do trabalho; `dt` **must** ter teto de 0,1 s; o `World` **must never** rodar
  ticks colados para compensar.
- `timeBeginPeriod` **must** ficar só no `Kezor.Server`, atrás de `OperatingSystem.IsWindows()`, com `timeEndPeriod` ao parar.
- O snapshot **must** sair por contador de tick (`tick % 3 == 0`), não por acumulador de `dt`.
- Ids **must** vir do `EntityIds` do `World`; nenhum outro contador de id.
- `-` **must** ser calculado por `Known − V`, nunca por lista de causas.
- Linhas `+` e `~` **must** ser montadas no máximo uma vez por entidade por snapshot.
- O cliente **must** apagar entidade só com `-` ou `!`, e **must never** criar entidade a partir de `~`.
- Depois de mandar `SiegeEnterRequest`/`HeroTicket`, o `World` de origem **must never** escrever na sessão.
- `ClientView` **must** ser descartado quando a sessão sai do `World`.
- `GameVersion` **must** subir com o formato novo.
- Snapshot e tick **must** reaproveitar listas e `StringBuilder` (nada de `.ToList()` por tick).
- Um teste EditMode **must** mudar cada campo de `P`, `M`, `B` e `D` (um por vez) e conferir que muda `InfoSig` ou `MoveSig`. Campo novo
  no snapshot sem passar nesse teste não entra.

## Alternatives Considered

### Alternative 1: Manter o snapshot inteiro com teto de entidades
- **Description**: formato igual; cada jogador recebe só as 40 entidades mais perto.
- **Pros**: quase nada a mudar no cliente.
- **Cons**: numa vila cheia ou no cerco, heróis somem da tela; a banda continua alta (40 fichas completas a 10 Hz).
- **Rejection Reason**: Alex Lima escolheu separar ficha e movimento (2026-11-29). Tecnicamente, o teto esconde o problema, e o cerco junta
  100 heróis num lugar só.

### Alternative 2: Protocolo binário com delta (o que o ADR-0004 adiou)
- **Description**: opcodes e campos em bytes, com delta.
- **Pros**: ainda menos banda (talvez 3× menos que o delta em texto).
- **Cons**: reescrever o protocolo dos dois lados; perde a leitura fácil no log e no console.
- **Rejection Reason**: o delta em texto já chega à meta; binário fica para quando a meta subir.

### Alternative 3: Baixar a taxa do snapshot (5 Hz)
- **Description**: metade dos snapshots.
- **Pros**: metade da banda sem mudar formato.
- **Cons**: movimento e combate visivelmente atrasados (200 ms entre posições); ainda ~0,7 Mbit/s por jogador na vila cheia.
- **Rejection Reason**: piora a sensação de combate, que é o centro do jogo.

## Consequences

### Positive
- Banda por cliente (estimativa revista com as linhas reais: `~` ≈ 29 B; 50 heróis e 30 monstros se mexendo; regen de vida conta como
  mudança): ~2,5–3 KB por `@S`, **~25–30 KB/s** por cliente na vila cheia e no cerco, contra ~175 KB/s hoje; ~25 Mbit/s no servidor com
  100 clientes, contra ~140 Mbit/s.
- Tick a 30 Hz e snapshot a 10 Hz de verdade; o log mostra onde vai o tempo.
- Ids sem ambiguidade; o delta não corrompe quando um id troca de dono.

### Negative
- Protocolo com estado: um erro deixa um fantasma até o próximo `!` (mitigado pelo `REFRESH` automático).
- Mais memória por sessão (`Known`, ~100–300 entradas).
- Cliente e servidor precisam subir juntos (`GameVersion`).
- Entrar num mapa cheio manda ~17 KB de fichas de uma vez.

## Risks
- **Estimativa de banda errada.** Mitigação: o soak é critério de aceite; os números são revistos com o resultado; se passar da meta,
  primeiro mandar `~` de quem está a mais de 30 m a cada 2 snapshots (sem cortar, só espaçar, sempre atualizando `Known`).
- **Fantasmas.** Mitigação: teste de consistência `ClientState` × `Known`; `REFRESH` automático.
- **Windows ignorar `timeBeginPeriod`.** Mitigação: `SpinWait` no fim do prazo; mesmo sem ele, a média fica em 30 Hz (ticks de 31 e 47 ms).
- **Duas threads escrevendo na mesma conexão durante a passagem para o cerco.** Mitigação: regra de um escritor (Decisão 8) e teste.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| systems-index.md (22) | Protocolo e snapshot: 10 Hz, tick ~30 Hz, 100 jogadores por canal | Decisões 1–11 (TR-platform-003) |
| maps-and-events.md | AOI de 60 m | Conjunto visível `V` de 60 m, com `-` ao sair (TR-maps-003) |
| castle-siege.md | Instância com até 100 heróis lutando | Meta de banda vale para o cerco; regra de um escritor na passagem (parte de banda do TR-siege-002; o resto no ADR da instância) |

## Performance Implications
- **CPU**: O(entidades) strings por snapshot + O(jogadores × entidades) comparações de `long`; sem `.ToList()` por tick.
- **Memória**: `Known` por sessão (alguns KB); linha `+` guardada por entidade.
- **Load Time**: entrada no mapa manda as fichas de uma vez.
- **Network**: meta ≤ 32 KB/s médio por cliente com 100 heróis à vista, parados ou em combate.

## Migration Plan
1. `TickLoop` no Core; laço do `World` no `RealmHost`; `Program.cs` só monta e espera; `timeBeginPeriod` no `Kezor.Server`; host da Unity
   por consulta enquanto roda no `Update`.
2. `EntityIds` único por `World`; `CharacterFromJson` recebe o id do `World` (ADR-0011).
3. Snapshot por contador de tick; teto de `dt` 0,1 s; medição por parte e linha no log de status.
4. `InfoSig`, `MoveSig`, linha `+` guardada, `ClientView`, diferença de conjuntos, `!` nos recomeços, `@ME` antes do `@S !`, `@ME` sem X/Z.
5. Cliente: `ParseSnapshot` novo, `ParseMe`/`@WELCOME` sem `Entities.Clear()`, `REFRESH`, motivo do `-` para a animação de morte.
6. `GameVersion` 0.19; nota no ADR-0004 (`@S com ficha e movimento: ver ADR-0014`).

## Validation Criteria
- EditMode: herói entra na vista → `+` uma vez; parado → nada; anda → `~` só dele; sai da vista, faz logout ou vai para o cerco → `-`.
- EditMode: mudar a guilda, o grupo ou o equipamento de um herói → `+` dele para quem o vê, no próximo snapshot.
- EditMode: monstro morre (`-;id;1`) e renasce com o mesmo id → `+` novo.
- EditMode: troca de mapa → `@ME` e depois `@S` com `!`; o cliente termina com as fichas do mapa novo (nenhuma apagada pelo `@ME`).
- EditMode: `~` com id desconhecido não cria entidade e gera `REFRESH`.
- EditMode: depois de 200 snapshots com bots andando, entrando e saindo, o conjunto do `ClientState` é igual ao `Known` de cada cliente.
- EditMode: teste de campos (um por vez em `P`, `M`, `B`, `D`) muda `InfoSig` ou `MoveSig`.
- EditMode: `TickLoop` com relógio falso: tick de 50 ms seguido de ticks curtos não roda dois colados; atraso de 200 ms recomeça o prazo;
  snapshot sai em exatamente 1 de cada 3 ticks.
- EditMode: depois de 20 000 entradas no mundo, nenhum id repetido entre heróis, monstros e drops vivos.
- Soak no VPS de referência (2 vCPU), 2 canais ao mesmo tempo, 100 bots cada, 10 min: (a) todos parados na praça; (b) todos em combate num
  ponto só (como o cerco). p99 do tick total ≤ 25 ms em cada canal; média ≤ 32 KB/s por cliente; nenhuma conexão derrubada por fila.
- Soak: tick em 30 ± 1 Hz no Linux e no Windows.

## Related
- Revisa em parte: ADR-0004 (`@S` com ficha e movimento), ADR-0003 (laço com `Sleep(33)` fixo)
- Depende de: ADR-0010, ADR-0004, ADR-0011, ADR-0012, ADR-0013
- `docs/architecture/architecture.md` — TR-platform-003, TR-maps-003, Required ADR 5
- Revisões: `production/reviews/adr-0014-unity-specialist.md`, `production/reviews/adr-0014-td-review.md`
- Código: `Build/Headless/Program.cs`, `Assets/Scripts/Core/Server/GameServer.cs` (`Tick`, `SendSnapshots`, `_nextCharId`, `_nextEntityId`), `TcpServerHost.cs`, `Assets/Scripts/Core/Net/ClientState.cs` (`ParseSnapshot`, `ParseMe`), `Protocol.cs`, `Assets/Scripts/Client/KezorGame.Host.cs`, `ServerBootstrap.cs`
