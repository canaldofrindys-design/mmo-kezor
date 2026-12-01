# ADR-0015: Instância do cerco (canal 0)

## Status
Accepted

Aceito por Alex Lima em 2026-11-30 (`/architecture-decision accept`).

## Date
2026-11-29

## Last Verified
2026-11-30

## Decision Makers
Alex Lima (regras do cerco em `castle-siege.md` e viagem em `maps-and-events.md` §3.4, revisões cruzadas de 2026-11-29; DEC-1 e DEC-3 da `architecture.md`); Claude (redação)

## Summary
A batalha do cerco (sábado 21:00–21:10) junta até 100 heróis de qualquer canal numa instância única, com vaga guardada no canal de
origem até 21:15. Decidido: a instância é um `World` (canal 0) montado só com o mapa de batalha (id 105) e com regras de combate
trocáveis (`IPvpRules`), implementadas por `SiegeBattle`. O `RealmHost` cria o `World` 0 às 20:59 e o descarta às 21:15. Toda entrada
e saída passa pelo `Realm`, que trava as listas às 21:00, guarda vagas, decide o destino da volta e grava o estado da batalha. O herói
tem um dono só o tempo todo, inclusive em trânsito.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.6 (6000.6.7f1) no cliente e no "Servidor deste PC"; servidor dedicado em .NET 8 |
| **Domain** | Core / Networking |
| **Layer** | Feature |
| **Knowledge Risk** | LOW — só Core (.NET padrão); o cliente ganha um tipo de entidade, um mapa e o aviso de trânsito |
| **References Consulted** | ADR-0010, ADR-0011, ADR-0013, ADR-0014; `architecture.md` ("Contrato da passagem para o cerco"); código: `GameServer.cs` (`CanAttackPlayer`, `DoAttack`, `OnPlayerKilled`, `CheckPortals`, construtor), `ClientState.cs` (`@WELCOME`, `ParseMe`, `ParseSnapshot`); revisões em `production/reviews/adr-0015-*.md` |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | Confirmar no código do cliente que ainda não estava no upload (`MapDefinition`, `Pathfinder`, reconstrução de cena no `KezorGame`) que o mapa 105 com `ArtMapId = 5` reconstrói a cena ao entrar e ao sair. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0010 (`World`, `Realm`, `HeroTicket`, `Admit`, `Route`), ADR-0011 (`realm_state`, versões, leitura do pendente), ADR-0013 (`SiegeCalendar`, `SiegeBattleState`, `realm:siege:<semana>`), ADR-0014 (`!`, um escritor, ids por `World`, orçamento) |
| **Enables** | Stories do sistema 29 (cerco); ADR de guildas compartilhadas (listas e alianças) |
| **Blocks** | Toda story do cerco que acontece na batalha |
| **Ordering Note** | Detalha e corrige o "Contrato da passagem para o cerco" da `architecture.md` (a entrada é pelo portal do Vale, não "às 21:00 para todos"). Revisa em parte o ADR-0010: `HeroTicket` ganha `Spawn` e `Notice`, e o `World` 0 que falha não desconecta ninguém (Decisão 10). |

## Context

### Problem Statement
- O código não tem instância, lados, estruturas nem selo. E os pontos de encaixe ainda não existem:
  - `CanAttackPlayer` (`GameServer.cs`) proíbe o próprio grupo e nível < 6; o dano em área do `DoAttack` só percorre monstros;
    `OnPlayerKilled` conta PK e sempre renasce no Vale; `TryGetTarget`/`HitOne` só conhecem `Monster` e `Character`; `CheckPortals` só
    confere nível mínimo.
  - O construtor do `GameServer` carrega todos os mapas (`MapDefinition.CreateAll()`), ranking e guildas, e liga o evento.
  - `MapDefinition.Get(id)` é estático e guarda um layout por id; o cliente só reconstrói a cena quando o `MapId` muda.
  - O cliente só aprende o próprio id no `@WELCOME`; o `@ME` não muda `MyId`.
  - Buffs e recargas guardam horário absoluto do relógio de jogo do `World`; trocar de `World` perde ou distorce.
- O GDD exige: até 25 por aliança, até 4 lados, no máximo 100; vaga no canal de origem até 21:15; quem cai e volta antes das 21:10 entra
  de novo; volta às 21:10 (nova dona e aliadas na Fortaleza comum, o resto na Fonte de Brasas); reinício cancela; sem imposto na batalha.

### Constraints
- Um processo, uma thread por `World`, `Realm` como ator (ADR-0010); um dono por herói; um escritor por conexão (ADR-0014).
- Ids e tempo de jogo são por `World` (ADR-0014, ADR-0013).
- O cerco cabe no orçamento do tick com 100 heróis (ADR-0014, soak b).

### Requirements
- TR-siege-002: instância única com limite de 100, heróis de todos os canais, vaga guardada até 21:15.
- TR-siege-003: estruturas com vida, cura condicional e níveis de melhoria.
- TR-siege-004: um selo por vez, selador, inversão de lados, teleporte para o renascer do lado.

## Decision

1. **`World` montado por opções.** O `GameServer` passa a receber `WorldOptions` (lista de mapas, e liga/desliga eventos, ranking e
   guildas locais). Os canais montam os mapas 1–5; o `World` 0 monta só o **mapa 105** (Fortaleza de batalha, `ArtMapId = 5`), sem
   eventos. O mapa 5 continua sendo a Fortaleza comum de cada canal. Estado de estrutura e o `Pathfinder` do 105 são da instância (o
   `Pathfinder` é refeito quando um portão cai), nunca do `MapDefinition` compartilhado.
   - **Portões e bloqueio (revisão de 2026-11-30, TR-siege-003).** A instância guarda um conjunto de casas bloqueadas pelos portões vivos.
     `IsBlocked`, `LineClear` e o A* do mapa 105 consultam o `MapDefinition` **e** esse conjunto. Portão caiu: as casas dele saem do
     conjunto e o `Pathfinder` é refeito no mesmo tick. Portão volta (inversão, fim da batalha): as casas entram de novo, o `Pathfinder` é
     refeito e quem estiver em cima vai para o ponto livre mais próximo (a mesma regra da posição dentro de parede, TR-maps-006). O
     cliente recebe o estado pela ficha da estrutura (`+;S;…`) e tira ou põe o portão na tela.
2. **Regras de combate trocáveis (`IPvpRules`).** O combate passa a perguntar a um `IPvpRules` do `World`: pode atacar, quem a área atinge,
   conta PK, onde renasce, o que o portal faz. `DefaultPvpRules` = regras de hoje (área não atinge heróis). `SiegeBattle` implementa
   `IPvpRules` para o `World` 0: ataca qualquer outro lado, nunca o próprio; área × 0,4 contra outro lado; sem PK; grupo ignorado e buff
   de grupo só no mesmo lado; renasce no ponto do lado ou na Pedra da Vida firmada. Estruturas e Pedra da Vida são alvos por um
   `ICombatant` comum (como herói e monstro).
3. **Vida do `World` 0.**
   - **20:59:** o `RealmHost` cria o `World` 0 e ele carrega o mapa 105 e as estruturas (sem `SiegeSetup` ainda). Sem inscritas e sem dona,
     não é criado.
   - **21:00 (`Battle`):** o `Realm` trava as listas, calcula a lista padrão de quem não marcou (os 25 de maior nível da aliança online
     agora, com `JoinedUtc < LocksStartUtc`, ADR-0016; a lista marcada recusa o mesmo herói), lê os níveis de melhoria e manda `SiegeSetup` ao `World` 0; grava
     `realm:siege:<semana>` com `Battle = Running`. O `World` 0 processa o `Post` antes de qualquer `Admit` do mesmo tick.
   - **21:10:** o `World` 0 faz selo e depois fim do tempo, no mesmo tick, e manda `SiegeResult`. Depois devolve todos (Decisão 7).
   - **21:15:** o `RealmHost` para e descarta o `World` 0 (que já está vazio). Ele faz parte do laço e do `Stop()` do `RealmHost` como os
     outros (editor: `OnDisable`, `OnApplicationQuit`, `beforeAssemblyReload`); `RealmBuilder.Build()` zera qualquer estado estático do cerco.
4. **O `Realm` é o dono do cerco fora do tick da batalha.** Guarda a fase (ADR-0013), as listas e seladores (sem lista marcada, só o líder
   sela), o limite de 100, as vagas guardadas por canal, quem caiu da batalha, quem está em trânsito e o resultado. O nível do herói chega
   por `PresenceUpdate` (guilda e online o `Realm` já sabe).
5. **Entrada (portal do Vale, fase `Battle`, até 21:10).**
   1. O `World` N vê o herói entrar no portal e fecha troca, baú, loja e grupo (`@TRADE CLOSE`, `@VAULT CLOSE`, `@EV PARTY;0;`), manda
      `@EV TRANSIT;cerco`, grava o herói **com a posição do ponto de chegada do portal no Vale** (lote com versão), tira o herói do mapa,
      para de escrever na sessão e descarta linhas que ainda chegarem dela. Manda `SiegeEnterRequest(…, Hero, Kind = Enter)`.
      O snapshot de transferência leva buffs e recargas como **segundos restantes**.
   2. O `Realm` marca a sessão e a conta como **em trânsito** (login dessa conta é recusado até o fim), confere lista, limite e fase.
      Aceito: guarda a vaga no canal N até `BattleStart + 15 min`, faz `Route(session, 0)` (que liga a saída da conexão ao `World` 0) e
      manda `HeroTicket(…, Spawn = SideRespawn)`. Recusado: `HeroTicket` de volta ao `World` N com `Spawn = PortalArrival` e `Notice` com
      o motivo. Depois das 21:10, todo pedido é recusado.
   3. O `World` 0 faz `Admit`: se a sessão já fechou, trata como `Disconnect` (Decisão 6). Senão: id novo, lado, buffs e recargas
      convertidos para o relógio dele, e manda `@WELCOME <id> <mapa>`, `@ME` e `@S !`. O `Realm` tira a marca de trânsito.
6. **Queda e volta.** Quem cai na instância é gravado pelo `World` 0 **com a posição da Fonte de Brasas** e entra em `DroppedFromBattle`.
   No login antes das 21:10, ainda na lista, o `World` do canal manda `SiegeEnterRequest(Kind = Rejoin)` logo no `PLAY`, mantendo o
   `OriginChannel` da primeira entrada. Depois das 21:10, ou fora da lista, o login é o normal (o herói está salvo na Fonte de Brasas).
   Quem entra salvo no mapa 5 entre 21:00 e 21:10 sem estar em `DroppedFromBattle` aparece na Fonte de Brasas (5ª revisão cruzada).
7. **Fim e volta às 21:10.** Depois do `SiegeResult`, o `World` 0 manda `SiegeLeaveRequest(Reason = BattleEnd)` para cada herói; o `Realm`
   escolhe o destino e manda `HeroTicket`: nova dona e aliadas → `Spawn = FortressCommon` no canal de origem; os outros → `EmberFont`.
   Até 21:15 a vaga guardada vale (também para quem faz login entre 21:10 e 21:15); depois, canal de origem cheio → canal com mais vagas;
   todos cheios → canal de origem mesmo assim (passa do limite por pouco tempo). Às 21:15 o `Realm` solta as vagas que sobraram.
8. **Às 21:00 nos canais.** Com `SiegePhaseChanged(Battle)`, cada `World` manda quem está no mapa 5 para a Fonte de Brasas e fecha a
   Fortaleza comum até 21:10; das 21:00 às 21:10 o portal do Vale leva à instância (Decisão 5). O `Realm` manda `CastleTaxUpdate(dona, 0)`
   a todos os `World`; um `TaxCreditRequest` que chega na fase `Battle` (cobrado antes da taxa 0 chegar) é aceito como dreno, com log,
   sem devolver (ADR-0016 Decisão 6).
9. **Gravação do resultado.** No `SiegeResult`, o `Realm` grava num lote `realm:cerco` (dona, níveis) e `realm:siege:<semana>` com
   `Battle = Done`, anuncia e manda `CastleTaxUpdate` com a dona nova aos `World` (título e estandarte da dona; ADR-0016). O cofre não muda de mãos.
10. **Falha do `World` 0.** Como manda o ADR-0010, o laço pega a exceção e grava todos os heróis (posição Fonte de Brasas). **Diferente
    do ADR-0010**, não desconecta: avisa o `Realm` (`WorldStopped(0)`), que grava `Battle = Cancelled`, manda `SiegeCancelled`, lê cada
    herói por `LoadRequest` (que devolve o pendente, ADR-0011 Decisão 8) e devolve todos com `HeroTicket(Spawn = EmberFont)` ao canal de
    origem. A versão continua subindo; nada duplica.
11. **Desligamento ou reinício no meio.** `DrainAndStop` grava os heróis do `World` 0 na Fonte de Brasas; ao ligar, o ADR-0013 vê
    `Battle = Running` e cancela.
12. **Pedra da Vida.** `TryPlaceStone` tira a pedra do inventário quando começa a firmar (60 s) e ela entra no próximo save; se for
    destruída ou a batalha acabar, ela some. Selador que sai (`OnHeroLeft`) faz o selo falhar na hora.
13. **Cliente.** `@EV TRANSIT` mostra a tela de carregamento e bloqueia comandos até `@S !`. No `!`, o cliente destrói todas as
    `EntityView` e zera a interpolação (relógio e ids são do `World` novo). Estrutura chega como `+;S;id;tipo;lado;nível` (vida no `~`);
    o lado vai no fim da ficha `P`; as cores dos lados chegam uma vez em `@SIEGE SIDES`. O cliente ignora tipo de entidade que não conhece.

### Architecture Diagram

```
Realm: fase · listas (travadas às 21:00) · limite 100 · vagas · em trânsito · DroppedFromBattle · resultado · realm:siege:<semana>
   ▲ SiegeEnterRequest(Enter|Rejoin)         │ Route(s,0) + HeroTicket(SideRespawn)          ▲ SiegeLeaveRequest · SiegeResult · WorldStopped(0)
   │ (herói gravado no portal; sem escrever)  ▼                                               │
World N ──portal do Vale──┘        World 0 (mapa 105; 20:59 carrega · 21:00 SiegeSetup · 21:10 resultado · 21:15 descarta)
   ▲                                 IPvpRules = SiegeBattle: lados, estruturas (ICombatant), selo, Pedra da Vida
   └── HeroTicket(PortalArrival | FortressCommon | EmberFont, Notice) ◀── Realm (vaga até 21:15; senão canal com mais vagas)
```

### Key Interfaces

```csharp
#nullable enable
namespace Kezor.Core.Server.Realm
{
    // Revisão do ADR-0010: o HeroTicket diz onde o herói aparece e leva o aviso; o Realm nunca edita o JSON do herói.
    public enum SiegeSpawn { Keep, PortalArrival, SideRespawn, FortressCommon, EmberFont }
    // HeroTicket(int SessionId, CharacterSnapshot Hero, int OriginChannel, DateTimeOffset SlotHeldUntilUtc, SiegeSpawn Spawn, string? Notice)

    public sealed record SiegeSetup(string? OwnerGuild, SiegeSide[] Sides, StructureLevels Levels, DateTimeOffset BattleEndUtc);
    public sealed record SiegeSide(int SideId, string MainGuild, string[] Guilds, int Color, string[] Roster25, string[] Sealers);  // 0 = defensor
    public sealed record StructureLevels(int GateHp, int GateDefense, int StatueHp, int StatueDefense);   // 0..3

    public sealed record PresenceUpdate(int Channel, int SessionId, string Hero, int Level) : RealmRequest(Channel, SessionId);
    public enum SiegeEnterKind { Enter, Rejoin }
    // SiegeEnterRequest (ADR-0010) ganha: SiegeEnterKind Kind
    public sealed record SiegeLeaveRequest(int Channel, int SessionId, CharacterSnapshot Hero, SiegeLeaveReason Reason) : RealmRequest(Channel, SessionId);
    public enum SiegeLeaveReason { Disconnect, BattleEnd }
    public sealed record SiegeSealed(string Guild, string Leader) : RealmRequest(0, 0);
    public sealed record SiegeResult(string? Owner, string? SealedBy, string Log) : RealmRequest(0, 0);
}

namespace Kezor.Core.Server
{
    public sealed record WorldOptions(int Channel, int[] MapIds, bool Events, bool LocalRankingAndGuilds, Func<IPvpRules> Rules);  // LocalRankingAndGuilds: só até o passo 4 do ADR-0016

    public interface ICombatant { int Id { get; } int MapId { get; } float X { get; } float Z { get; } int Hp { get; } bool IsDead { get; } int Side { get; } }

    public interface IPvpRules
    {
        bool CanAttack(Character attacker, ICombatant target);
        IEnumerable<ICombatant> AreaTargets(Character attacker, float x, float z, float radius);
        float AreaDamageScale(Character attacker, ICombatant target);
        bool CountsAsPk(Character killer, Character victim);
        (int map, float x, float z) RespawnPoint(Character dead);
        PortalResult OnPortal(Character c, Portal p);          // Pass, Block(msg), SiegeEntry
    }
}

namespace Kezor.Core.Server.Siege
{
    public interface ISiegeBattle : IPvpRules
    {
        void Setup(SiegeSetup setup);
        void Tick(double gameTime, DateTimeOffset utcNow);       // cura da estátua, selo, Pedra da Vida
        bool TryStartSeal(Character c, out string error);       // um selo por vez; escudo desligado; só seladores
        bool TryPlaceStone(Character c, out string error);      // tira a pedra do inventário; firma em 60 s
        void OnHeroLeft(Character c);                           // selador saiu → selo falha
        SiegeOutcome? Resolve(DateTimeOffset utcNow);           // no tick das 21:10: selo, depois fim
    }
    public sealed record SiegeOutcome(string? Owner, string? SealedBy, string Log);
}
```

### Implementation Guidelines
- O `World` de origem **must** gravar o herói (posição do portal) **antes** de mandar `SiegeEnterRequest`, e **must never** escrever na
  sessão nem aceitar linhas dela depois de mandar.
- Toda entrada e saída **must** passar pelo `Realm`; um `World` **must never** mandar herói direto a outro, nem o `World` 0 mandar `HeroTicket`.
- O `Realm` **must** recusar login de conta em trânsito, e **must never** editar o JSON do herói (destino vai em `Spawn`).
- O `World` 0 **must** gravar heróis sempre com a posição da Fonte de Brasas (queda, falha, desligamento).
- O `SiegeSetup` **must** sair às 21:00 com as listas travadas, nunca antes.
- `realm:siege:<semana>` **must** ir a `Running` às 21:00 e a `Done` ou `Cancelled` no fim, no mesmo lote do resultado.
- Regras de ataque, área, PK, renascer e portal **must** passar por `IPvpRules`; nenhum `if (cerco)` no combate.
- Estado de estrutura e `Pathfinder` do mapa 105 **must** ser da instância, nunca do `MapDefinition` estático.
- Buffs e recargas **must** viajar como segundos restantes no snapshot de transferência.
- O `World` 0 **must** fazer selo antes do fim do tempo no tick das 21:10.

## Alternatives Considered

### Alternative 1: Batalha dentro de um canal (o de menor número)
- **Description**: sem `World` novo; o canal 1 recebe os heróis de fora no mapa 5.
- **Pros**: nenhum `World` a criar e destruir.
- **Cons**: o canal 1 passa do limite com os jogadores dele; mapa comum e batalha se misturam; o tick do canal 1 paga o cerco.
- **Rejection Reason**: o GDD pede instância separada com limite próprio.

### Alternative 2: Processo separado para o cerco
- **Description**: outro executável, transferência por rede ou banco.
- **Pros**: isola falha e CPU.
- **Cons**: dois donos do herói e transferência por banco, o que a DEC-1 resolveu; mais operação.
- **Rejection Reason**: contradiz a DEC-1.

### Alternative 3: Passagem direta entre `World`
- **Description**: o `World` N manda o herói ao `World` 0.
- **Pros**: uma mensagem a menos.
- **Cons**: lista, limite, vaga e roteamento espalhados.
- **Rejection Reason**: só o `Realm` vê todos os canais.

### Alternative 4: Regras do cerco como `if` dentro do combate atual
- **Description**: sem `IPvpRules`; checar "estou no cerco" em cada ponto.
- **Pros**: menos refatoração agora.
- **Cons**: o combate fica cheio de exceções; cada regra nova do cerco mexe em vários lugares; difícil testar.
- **Rejection Reason**: o `IPvpRules` também serve à arena e a eventos PvP futuros.

## Consequences

### Positive
- O cerco reaproveita combate, snapshot, persistência e orçamento; o que é só dele fica em `SiegeBattle`.
- Cada falha tem dono e destino: recusa, queda, trânsito, falha do `World` 0, desligamento, canal cheio.
- Nenhum herói em dois lugares nem item duplicado: gravado antes de sair, um dono por vez, versão contínua.

### Negative
- Refatoração antes da primeira story do cerco: `WorldOptions`, `IPvpRules`, `ICombatant`, mapa 105, `@WELCOME` no `Admit`.
- Uma thread a mais por 16 min no sábado (o soak precisa de 2 canais + cerco).
- A entrada leva 1–3 ticks, com tela de carregamento curta.

## Risks
- **Processo cai em trânsito.** O herói foi gravado no ponto do portal; no login ele aparece no Vale. Nada se perde.
- **`World` 0 lento com 100 heróis e 4 lados.** Mitigação: orçamento do ADR-0014 e soak (b) com o módulo ligado.
- **Refatoração do combate quebrar o PvP de hoje.** Mitigação: `DefaultPvpRules` com os testes atuais de PvP antes de qualquer regra nova.

## Open Questions
- ~~**Imposto da nova dona:** começa em 0% ou herda a taxa da anterior?~~ Decidido por Alex Lima em 2026-11-29: começa em **0%** (`castle-siege.md` §3.7); o primeiro `CastleTaxUpdate` da nova dona leva 0.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| castle-siege.md | §3.2: listas de 25 travadas às 21:00, lista padrão sem quem entrou depois de quinta 12:00, seladores, limite de 100 | Decisões 3–5, `SiegeSetup` (TR-siege-002) |
| castle-siege.md | §3.3: estruturas, cura da estátua, níveis de melhoria | `SiegeBattle`, `ICombatant`, `StructureLevels` (TR-siege-003) |
| castle-siege.md | §3.4–3.6: lados, selo, inversão, renascer, Pedra da Vida, sem PK | `ISiegeBattle : IPvpRules` (TR-siege-004) |
| castle-siege.md | §3.7: sem imposto na batalha | Decisão 8 |
| castle-siege.md | Edge Cases: selador desconecta, reinício cancela | Decisões 11–12, ADR-0013 |
| maps-and-events.md | §3.4: portal, vaga até 21:15, volta, login no mapa 5, reinício | Decisões 5–8, 11 |
| party-and-pk.md | §3.4–3.5: sem PK entre lados, próprio lado nunca atingido | `IPvpRules` |

## Performance Implications
- **CPU**: um `World` a mais de 20:59 a 21:15; estruturas e selo O(estruturas + heróis perto) por tick.
- **Memória**: um `World` só com o mapa 105 e até 100 heróis.
- **Load Time**: mapa e estruturas carregados às 20:59, antes da entrada.
- **Network**: cenário (b) do soak do ADR-0014.

## Migration Plan
1. `WorldOptions` no `GameServer` (mapas, eventos, ranking/guildas locais).
2. `IPvpRules` + `DefaultPvpRules` com os testes de PvP de hoje; `ICombatant`; portal por regra.
3. Mapa 105 (`ArtMapId = 5`) e confirmação da reconstrução de cena no cliente.
4. `HeroTicket` com `Spawn`/`Notice` e snapshot de transferência com tempos restantes (revisão do ADR-0010); `@WELCOME` no `Admit`;
   `@EV TRANSIT` e tela de carregamento.
5. `Realm`: `PresenceUpdate`, listas, trânsito, vagas, `realm:siege:<semana>`, imposto 0 na batalha.
6. `World` 0 no `RealmHost`; `SiegeBattle` (lados, estruturas, selo, Pedra da Vida, resultado); entidade `S` e `@SIEGE SIDES`.
7. Testes e soak.

## Validation Criteria
- EditMode, sábado 21:00:05: herói da lista no canal 2 entra no portal → gravado no ponto do portal, `SiegeEnterRequest`, `Admit` com id
  novo; o canal 2 não manda mais nenhuma linha; o cliente recebe `@WELCOME`, `@ME` e `@S !`, e o `MyId` muda.
- EditMode: herói fora da lista → volta ao ponto do portal no canal de origem com o `Notice`.
- EditMode: 26º herói da mesma aliança → recusado.
- EditMode: conexão cai entre `SiegeEnterRequest` e `Admit` → tratado como queda; login da conta durante o trânsito → recusado.
- EditMode: herói cai às 21:04, login às 21:06 → `Rejoin` e entra no `World` 0 com o `OriginChannel` original; login às 21:12 → canal de
  origem, vaga guardada.
- EditMode: herói salvo no mapa 5 que não caiu da batalha faz login às 21:05 → Fonte de Brasas.
- EditMode: lista mudada às 20:59:30 vale no `SiegeSetup` das 21:00.
- EditMode: `realm:siege:<semana>` = `Running` às 21:00; = `Done` com a dona no mesmo lote às 21:10.
- EditMode: selo que conclui no tick das 21:10:00 vale; selo a 29 s às 21:10 não vale.
- EditMode: às 21:10, nova dona e aliadas na Fortaleza comum do canal de origem; os outros na Fonte de Brasas; volta às 21:16 com o canal
  cheio → canal com mais vagas.
- EditMode: imposto 0 em todos os canais entre 21:00 e 21:10.
- EditMode: exceção no `World` 0 às 21:05 → `Cancelled`, dona antiga continua, todos voltam à Fonte de Brasas sem desconectar.
- EditMode: desligamento às 21:05 → no próximo login, todos na Fonte de Brasas e batalha cancelada.
- EditMode: buff de 60 s com 20 s restantes no canal → 20 s restantes no `World` 0.
- EditMode: 1 000 entradas e saídas aleatórias com falhas injetadas: nenhum herói com dois donos, soma de itens e ouro conservada.
- EditMode: `DefaultPvpRules` passa todos os testes de PvP de hoje.
- Soak (b) do ADR-0014 com o módulo ligado e 4 lados: p99 do tick do `World` 0 ≤ 25 ms.

## Related
- Depende de: ADR-0010, ADR-0011, ADR-0013, ADR-0014
- Revisa em parte: ADR-0010 (`HeroTicket` com `Spawn` e `Notice`; falha do `World` 0 sem desconectar)
- `docs/architecture/architecture.md` — TR-siege-002, -003, -004, "Contrato da passagem para o cerco", Required ADR 6
- Revisões: `production/reviews/adr-0015-unity-specialist.md`, `production/reviews/adr-0015-td-review.md`
- GDDs: `castle-siege.md` §3.2–3.7 e Edge Cases, `maps-and-events.md` §3.4, `party-and-pk.md` §3.4–3.5
- Código: `Assets/Scripts/Core/Server/GameServer.cs`, `Assets/Scripts/Core/Net/ClientState.cs`
