# ADR-0013: Relógio do servidor e agenda de horários fixos

## Status
Accepted

Aceito por Alex Lima em 2026-11-30 (`/architecture-decision accept`).

## Date
2026-11-29

## Last Verified
2026-11-29

## Decision Makers
Alex Lima (horários fixos decididos em `maps-and-events.md` §3.9 e ciclo do cerco em `castle-siege.md` §3.1, 2026-11-29); Claude (redação)

## Summary
Hoje a Invasão e a Fenda rodam por contagem regressiva desde que o servidor ligou (`EventInterval` 900 s, `RiftInterval` 2 400 s), e
banimento e mute leem `DateTime.UtcNow` direto. Os GDDs pedem horários fixos do dia no fuso de Brasília e um ciclo semanal do cerco.
Decidido: dois tempos separados. O **tempo de jogo** (`_time`, segundos desde o início, somado pelo tick) continua para cooldowns,
buffs e prazos curtos. O **relógio de parede** (`IClock`, sempre em UTC) entra só pela agenda: `EventSchedule` (eventos do dia,
calculados por cada `World`) e `SiegeCalendar` (fases da semana, calculadas pelo `Realm`). Tudo testável com relógio falso.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.6 (6000.6.7f1) no cliente e no host do editor; servidor dedicado em .NET 8 |
| **Domain** | Core (tempo e agenda; nenhuma API da Unity) |
| **Layer** | Foundation |
| **Knowledge Risk** | LOW — `TimeZoneInfo` e `DateTimeOffset` são .NET padrão; o único ponto incerto é qual id de fuso o Mono do editor no Windows aceita |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md`, `breaking-changes.md` §6.3 → 6.6, `deprecated-apis.md` §6.3 → 6.6; ADR-0010 (guideline de fuso), `architecture.md` (API Boundaries: `IClock`, `EventSchedule`) |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | (1) No editor 6.6 e no player Windows (Mono **e** IL2CPP, que pode hospedar o servidor local), qual id o `TimeZoneInfo.FindSystemTimeZoneById` aceita (o Mono no Windows lê o registro e deve recusar o id IANA). (2) No .NET 8 Linux do VPS: imagem com `tzdata` e sem `InvariantGlobalization` (com ela, o id Windows também falha, porque a conversão usa ICU). Nos dois casos, o fallback −03:00 entra e o log diz qual zona foi escolhida. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0010 (um `World` por canal, `Realm` ator, `RealmBuilder.WithClock`), ADR-0011 (`realm_state` guarda inscrições e dona do cerco) |
| **Enables** | ADR da instância do cerco (abre e fecha pela fase), ADR de guildas compartilhadas (travas da semana), stories da agenda da Invasão e da Fenda |
| **Blocks** | Story "agenda de horários fixos no lugar de `EventInterval` e `RiftInterval`" (`maps-and-events.md`, Acceptance) e qualquer story do cerco que dependa de dia e hora |
| **Ordering Note** | Revisa a seção API Boundaries da `architecture.md`: o `static readonly Zone = FindSystemTimeZoneById(...)` sai (lança `TypeInitializationException` sem `tzdata` e sobrevive entre sessões de Play), a zona passa a ser injetada por `ServerZone.Resolve`, e TR-siege-001 vai para o `SiegeCalendar`. A `architecture.md` é alinhada no mesmo commit. Detalha a guideline de fuso do ADR-0010. |

## Context

### Problem Statement
O que o código faz hoje:
- `GameServer._time` (double) soma o `dt` de cada tick e serve para tudo: cooldown de ataque e skill, buff, reserva de drop no chão,
  convite de grupo, código de `RESUME`, bloqueio de login, fim da Invasão e da Fenda.
- `TickEvent` e `TickRift` usam contadores (`_eventTimer`, `_riftTimer`) que descem com o `dt` desde que o servidor ligou: a Invasão
  sai 180 s depois de ligar (`EventFirstDelay`) e 900 s depois de cada fim (por tempo ou quando todos os monstros morrem); a Fenda
  900 s depois de ligar e 2 400 s depois de cada fim. Dois canais ligados em horas diferentes têm eventos em horas diferentes.
  `GM EVENT` só põe `_eventTimer = 0.01f`.
- `AdminBan`, `Mute`, `IsBanned`, `IsMuted`, `Account.Created` e `Guild.Created` leem `DateTime.UtcNow` direto: não dá para testar "ban de
  1 dia expira" sem esperar um dia. O `TcpServerHost` usa `DateTime.UtcNow` para o tempo ocioso e o limite por segundo.
- Não existe nada para o ciclo semanal do cerco (inscrição, preparação, travas, batalha) nem para "no sábado às 21:00 a Invasão não sai".

O que os GDDs pedem:
- `maps-and-events.md` §3.9: Invasão em toda hora cheia (24/dia), Fenda nas meias horas ímpares (01:30, 03:30, … 23:30; 12/dia), fuso de
  Brasília, aviso 30 s antes, mesma duração de hoje (300 s e 600 s); se o servidor liga no meio de um horário, aquele não acontece; no
  sábado a Invasão das 21:00 não sai.
- `castle-siege.md` §3.1: inscrição domingo 00:00 a segunda 23:59; Insígnias terça 00:00 a quarta 00:00; anúncio dos atacantes quinta
  12:00; preparação quinta 12:00 a sábado 20:59; batalha sábado 21:00–21:10;
  travas de quinta 12:00 a sábado 21:10; às 21:00 a Fortaleza comum esvazia em todos os canais; vaga guardada até 21:15; servidor que
  reinicia na batalha cancela a batalha e mantém a dona.

### Constraints
- Core netstandard2.1, sem Unity; o mesmo código roda no editor (Play Mode sem domain reload) e no servidor dedicado.
- Cada `World` tem a própria thread (ADR-0010): a agenda não pode depender de estado compartilhado mutável.
- O Brasil não tem horário de verão desde 2019, mas a agenda não pode quebrar se isso mudar (usar o fuso, não um offset no código).

### Requirements
- TR-maps-004: agenda de eventos por horário fixo do dia (fuso de Brasília), testável com relógio falso.
- TR-maps-005: placar de dano da Fenda e prêmio no inventário ou no chão (120/300 s).
- TR-siege-001: ciclo semanal por relógio.

## Decision

1. **Dois tempos, nunca misturados.**
   - **Tempo de jogo** (`double`, segundos, monotônico): o `_time` de cada `World`, somado pelo tick. Serve para cooldown, buff, prazo de
     drop, convite, duração de evento depois de começar, prêmio no chão (120/300 s). Não volta atrás, não pula com acerto de relógio.
   - **Relógio de parede** (`IClock.UtcNow`, sempre UTC): serve para *quando* algo começa pela agenda e para datas que vão para o banco
     (ban, mute, criação de conta). O prazo do código de `RESUME` (10 min) e o bloqueio de login (ADR-0012) usam o tempo de jogo do
     `Realm`, que é o `Stopwatch` do laço dele.
   - **Tempo de rede** (`TcpServerHost`: ocioso, mensagens por segundo): `Stopwatch`, nem relógio nem tempo de jogo.
2. **O fuso só existe dentro da agenda.** `ServerZone.Resolve()` tenta `America/Sao_Paulo`, depois `E. South America Standard Time`
   (pegando `Exception` em cada tentativa), e cai para uma zona fixa −03:00 feita com `TimeZoneInfo.CreateCustomTimeZone`. O log de
   início diz o id escolhido e o `BaseUtcOffset`. A zona resolvida pode ficar em cache estático (é imutável); o `log` nunca. Nenhum outro
   código converte para hora local.
3. **`EventSchedule`: eventos do dia, calculados por cada `World`.** Uma tabela de horários locais por evento (dados, com os valores do
   GDD como padrão) e exceções. A exceção do sábado (Invasão não sai na hora da batalha) **vem do `SiegeCalendar.BattleStart`**, não de
   um 21:00 repetido, e corta também o aviso. A cada tick, o `World` pergunta ao seu `ScheduleCursor` quais horários caíram no intervalo
   `(últimaChecagem, agora]`; cada horário dispara uma vez. Se o horário chega com o evento já ativo (ex.: GM abriu às 13:58), ele é
   pulado com log. Todos os canais calculam o mesmo resultado a partir do mesmo relógio, sem mensagem entre eles.
4. **`SiegeCalendar`: fases da semana, calculadas pelo `Realm`.** A fase é função pura do instante (`PhaseAt(utc)`), com intervalos
   semiabertos `[início, fim)` (o "23:59" e o "20:59" do GDD são o minuto antes do fim exclusivo):

   | Fase | Início (incl.) | Fim (excl.) |
   |---|---|---|
   | `Registration` | domingo 00:00 | terça 00:00 |
   | `Insignias` | terça 00:00 | quarta 00:00 |
   | `Closed` | quarta 00:00 | quinta 12:00 |
   | `Preparation` | quinta 12:00 (anúncio dos atacantes) | sábado 21:00 |
   | `Battle` | sábado 21:00 | sábado 21:10 |
   | `Aftermath` | sábado 21:10 | sábado 21:15 (vagas guardadas) |
   | `Closed` | sábado 21:15 | domingo 00:00 |

   `LocksActive` vale de quinta 12:00 até sábado 21:10. O `Realm` usa `PhaseAt(max(últimoUtc, agora))` (relógio que volta não reabre
   fase), e quando a fase muda manda `SiegePhaseChanged` a todos os `World` (que esvaziam a Fortaleza às 21:00, por exemplo). Ele manda
   a fase atual também ao ligar e quando um `World` se registra.
5. **Ligar no meio, acerto de relógio e ticks atrasados.**
   - Ao ligar, `últimaChecagem = agora`: o horário que já passou não dispara (regra do GDD).
   - Relógio de parede que volta (NTP): `últimaChecagem` nunca diminui; horário já disparado não dispara de novo.
   - Relógio que pula para frente mais de 120 s (ou tick parado, breakpoint, pausa do editor): só disparam ocorrências com instante
     ≥ agora − 120 s, no máximo uma por (evento, aviso/início); o log registra o pulo.
   - Aviso de 30 s: `Occurrence.StartUtc` é sempre o início do evento; o aviso sai em `StartUtc − 30 s`. Se aviso e início caem no
     mesmo `Advance`, só o início sai.
   - **O cerco recupera o que perdeu; os eventos do dia não.** O `Realm` grava `realm:siege:<semana>` (ADR-0011) com `Announced` (bool) e
     `Battle` (`None`, `Running`, `Done`, `Cancelled`). Ao ligar: `Battle = Running` → `SiegeCancelled` (dona antiga continua, log), seja
     qual for a fase agora (cobre cair às 21:05 e voltar às 21:11); fase `Preparation` ou depois com `Announced = false` → anuncia os
     atacantes na hora; fase `Battle` com `Battle = None` → não abre a batalha e marca `Cancelled`.
6. **Duração depois de começar é tempo de jogo.** A Invasão começa pela agenda e termina `EventDuration` segundos de tempo de jogo depois
   (como hoje). A batalha do cerco é a exceção: termina às 21:10 de parede, porque as travas, a vaga até 21:15 e os outros canais usam
   esse horário.
7. **Placar e prêmio da Fenda (TR-maps-005) continuam no `World`** do canal, em tempo de jogo, como no `GameServer.Rift.cs`: placar
   por dano na morte do monstro, 5 premiados online, prêmio no inventário ou no chão (reserva 120 s, some aos 300 s). O prêmio vai no
   save normal do herói (ADR-0011).
8. **Relógio injetado.** `RealmBuilder.WithClock(IClock)` (ADR-0010) entrega o mesmo `IClock` ao `Realm` e a todos os `World`.
   Produção: `SystemClock` (`DateTimeOffset.UtcNow`). Testes: `FakeClock` com `Advance(TimeSpan)` e `Set(DateTimeOffset)`.
9. **O cliente não calcula agenda.** O servidor manda `@EV NEXT <evento>;<segundos até começar>` na entrada no mundo e a cada anúncio; o
   HUD conta para baixo com o tempo local do cliente. Quando mostra horário, mostra "horário de Brasília" com a hora que o servidor mandou.

### Architecture Diagram

```
SystemClock / FakeClock (UTC) ──────────────┬───────────────────────────────┐
                                            ▼                               ▼
                          Realm (thread)                          World canal N (thread)
                          SiegeCalendar.PhaseAt(utc)              EventSchedule.Due(últimaChecagem, utc)
                          fase mudou? ──SiegePhaseChanged──▶ todos     → "invasion 18:00", "rift 17:30" (cada um 1 vez)
                          ligou em Battle? ──SiegeCancelled──▶ todos   → começa evento; fim por tempo de jogo (_time)
                                                                   _time += dt (cooldown, buff, chão, duração)
```

### Key Interfaces

```csharp
#nullable enable
namespace Kezor.Core.Time
{
    public interface IClock { DateTimeOffset UtcNow { get; } }                 // sempre Offset = 0
    public sealed class SystemClock : IClock { public DateTimeOffset UtcNow => DateTimeOffset.UtcNow; }
    public sealed class FakeClock : IClock                                      // testes; guarda long _utcTicks com Interlocked.Read/Add/Exchange
    {
        public FakeClock(DateTimeOffset startUtc);
        public DateTimeOffset UtcNow { get; }
        public void Advance(TimeSpan by);
        public void Set(DateTimeOffset utc);                                    // pode voltar, para testar NTP
    }

    public static class ServerZone
    {
        public static TimeZoneInfo Resolve(Action<string>? log = null);         // IANA → Windows → −03:00 fixo (com aviso)
    }

    // Horário local de um evento: dia da semana opcional (null = todo dia), hora e minuto.
    public readonly struct LocalSlot
    {
        public LocalSlot(DayOfWeek? day, int hour, int minute);
        public readonly DayOfWeek? Day; public readonly int Hour, Minute;
    }

    public sealed record ScheduledEvent(string Id, LocalSlot[] Slots, int WarnSeconds, bool SkipDuringSiegeBattle);

    public sealed record Occurrence(string EventId, DateTimeOffset StartUtc, bool IsWarning);

    public sealed class EventSchedule                                          // imutável; um por World
    {
        public EventSchedule(IReadOnlyList<ScheduledEvent> events, TimeZoneInfo zone, SiegeCalendar siege);
        public static EventSchedule Default(TimeZoneInfo zone, SiegeCalendar siege);   // GDD: invasion toda hora cheia (menos na batalha); rift hh:30 ímpar
        public IReadOnlyList<Occurrence> Due(DateTimeOffset afterUtcExclusive, DateTimeOffset untilUtcInclusive);
        public DateTimeOffset? NextStart(string eventId, DateTimeOffset utcNow);
    }

    public enum SiegePhase { Registration, Insignias, Closed, Preparation, Battle, Aftermath }
    public sealed class SiegeCalendar                                          // imutável; só o Realm usa
    {
        public SiegeCalendar(TimeZoneInfo zone);                               // horários do castle-siege.md §3.1
        public SiegePhase PhaseAt(DateTimeOffset utc);
        public bool LocksActive(DateTimeOffset utc);                           // quinta 12:00 até sábado 21:10
        public DateTimeOffset BattleStart(DateTimeOffset utc);                 // sábado 21:00 da semana de utc
        public DateTimeOffset NextChange(DateTimeOffset utc);
        public string WeekKey(DateTimeOffset utc);                             // "2026-W49": chave do realm_state
    }

    // Estado da checagem de agenda num World (só a thread dele mexe).
    public sealed class ScheduleCursor
    {
        public ScheduleCursor(DateTimeOffset startUtc);                         // ligar no meio: nada do passado dispara
        public IReadOnlyList<Occurrence> Advance(EventSchedule s, DateTimeOffset nowUtc, Action<string>? log = null);  // nunca volta; pulo > 120 s só dispara o último da janela
    }
}

namespace Kezor.Core.Server.Realm
{
    public sealed record SiegePhaseChanged(SiegePhase Phase, bool LocksActive, DateTimeOffset NextChangeUtc) : RealmReply(0);
    public sealed record SiegeCancelled(string Reason) : RealmReply(0);
    // realm_state "realm:siege:<WeekKey>" (ADR-0011): Announced + Battle + LockedGuilds[] + LocksStartUtc
    // (LockedGuilds e LocksStartUtc gravados no mesmo lote do Announced = true, inclusive no anúncio atrasado; ADR-0016 Decisão 12)
    public enum SiegeBattleState { None, Running, Done, Cancelled }
}
```

### Implementation Guidelines
- Código do Core **must never** usar `DateTime.Now`, `DateTime.UtcNow`, `DateTime.Today`, `DateTimeOffset.Now`, `DateTimeOffset.UtcNow`
  ou `TimeZoneInfo.Local`, fora de `SystemClock`. Um teste EditMode lê os `.cs` de `Assets/Scripts/Core` e falha se aparecer.
- Tempo ocioso e limite por segundo da rede **must** usar `Stopwatch`.
- Cooldown, buff, prazo de drop, duração de evento depois de começar e prêmio no chão **must** usar o tempo de jogo do `World`, nunca o
  relógio de parede.
- *Quando* um evento ou fase começa **must** sair só de `EventSchedule`/`SiegeCalendar`; `EventInterval`, `RiftInterval` e `RiftFirstDelay`
  saem do `ServerOptions`.
- `EventSchedule`, `SiegeCalendar` e `TimeZoneInfo` **must** ser imutáveis e podem ser compartilhados entre threads; `ScheduleCursor`
  **must** ter um por `World`, usado só pela thread dele.
- Converter horário local para UTC: montar o `DateTime` local com `Kind = Unspecified`; se `IsInvalidTime` (pulo de horário de verão),
  **must** pular o horário antes de converter (o `ConvertTimeToUtc` lança exceção); se `IsAmbiguousTime`, **must** usar o maior offset
  de `GetAmbiguousTimeOffsets` (a primeira ocorrência; o `ConvertTimeToUtc` sozinho pega a segunda); senão, `ConvertTimeToUtc`.
- `GM EVENT` **must** chamar `StartInvasionNow()` e `GM RIFT` `StartRift()`, sem mexer na agenda.
- Datas que vão para o banco (`BannedUntil`, `MutedUntil`, `Created`) **must** vir de `IClock.UtcNow` e ser gravadas em UTC.
- No editor, relógio e cursores **must never** ser `static`; cada `RealmBuilder.Build()` cria cursores novos começando em "agora", para
  horários que passaram fora do Play não dispararem (Play Mode sem domain reload).
- O HUD **must** mostrar contagem regressiva pelos segundos que o servidor mandou, nunca pelo relógio local do PC do jogador.

## Alternatives Considered

### Alternative 1: Manter o relógio relativo (contagem desde ligar)
- **Description**: o que o código faz hoje.
- **Pros**: nada a mudar; nenhum fuso.
- **Cons**: canais com eventos em horas diferentes; jogador não sabe quando é o evento; impossível fazer o cerco de sábado.
- **Rejection Reason**: o GDD decidiu horários fixos (`maps-and-events.md`, Open Questions 1).

### Alternative 2: O `Realm` é o único que olha a agenda e manda "comece a Invasão" a cada `World`
- **Description**: uma agenda central; os `World` só obedecem mensagens.
- **Pros**: um lugar só decide.
- **Cons**: uma mensagem a mais por evento por canal; se a fila do `Realm` atrasa, o evento atrasa em todos; o `World` de teste precisa de
  um `Realm` para ter evento.
- **Rejection Reason**: a agenda é função pura do relógio, então cada `World` chega ao mesmo resultado sozinho. O `Realm` fica só com o que
  cruza canais (fases do cerco).

### Alternative 3: Offset fixo −03:00 no código, sem `TimeZoneInfo`
- **Description**: `utc.AddHours(-3)` para achar a hora de Brasília.
- **Pros**: nenhuma dependência de base de fusos; igual em todo lugar.
- **Cons**: se o Brasil voltar a ter horário de verão, todos os eventos saem uma hora errada até um build novo.
- **Rejection Reason**: fica só como fallback quando o fuso não é encontrado.

## Consequences

### Positive
- Todos os canais têm a Invasão e a Fenda na mesma hora, que o jogador conhece.
- O ciclo do cerco tem uma fonte só (`SiegeCalendar`), usada pelas travas de guilda, pela Fortaleza e pela instância.
- Agenda, fases, ban e mute ficam testáveis em milissegundos com `FakeClock`.
- Acerto de relógio do sistema não repete nem dispara em rajada.

### Negative
- Dois conceitos de tempo para quem escreve código; a regra "duração em tempo de jogo, início em relógio" precisa estar no review.
- A batalha do cerco termina por relógio de parede, diferente dos outros eventos.
- Um evento atrasa até um tick (≤ 33 ms) em relação à hora exata: aceitável.

## Risks
- **Fuso não encontrado no VPS (imagem sem `tzdata`) ou no Mono do editor.** Mitigação: fallback −03:00 com aviso no log de início;
  Verification Required (1)–(2).
- **Relógio do VPS errado.** Mitigação: `chrony`/NTP no guia de deploy; o log de status mostra a hora UTC e a local da agenda.
- **Tick parado (servidor travou, breakpoint no editor) passar de um horário.** Mitigação: janela de 120 s; depois disso o horário é
  perdido, com log. O cerco não perde: recupera pelo `realm_state`.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| maps-and-events.md | §3.9: Invasão toda hora cheia, Fenda nas meias horas ímpares, fuso de Brasília, aviso 30 s, ligar no meio pula o horário | `EventSchedule.Default`, `ScheduleCursor` (TR-maps-004) |
| maps-and-events.md | §3.9: sábado 21:00 sem Invasão | `SkipDuringSiegeBattle` com `SiegeCalendar.BattleStart` (TR-maps-004) |
| maps-and-events.md | §3.8 e Edge Cases: placar da Fenda, 5 premiados online, prêmio no chão 120/300 s | Decisão 7, tempo de jogo no `World` (TR-maps-005) |
| castle-siege.md | §3.1: inscrição, Insígnias, anúncio, preparação, batalha, travas | `SiegeCalendar.PhaseAt`, `LocksActive`, `Announced` recuperado ao ligar (TR-siege-001) |
| castle-siege.md | §3.4 e Edge Cases: Fortaleza esvazia às 21:00; vaga até 21:15; reinício na batalha cancela | `SiegePhaseChanged`, fase `Aftermath`, `SiegeCancelled` (TR-siege-001) |
| guilds-and-war.md | §3.5: travas da semana do cerco | `LocksActive` lido pelo `Realm` nos comandos de guilda (TR-guilds-004) |

## Performance Implications
- **CPU**: `Due` por tick é uma comparação com o próximo horário guardado (O(eventos)); conversão de fuso só ao calcular o próximo horário.
- **Memória**: desprezível.
- **Load Time**: nenhum.
- **Network**: um `@EV NEXT` por evento por anúncio e na entrada no mundo.

## Migration Plan
1. `Kezor.Core.Time`: `IClock`, `SystemClock`, `FakeClock`, `ServerZone`, `EventSchedule`, `ScheduleCursor`, `SiegeCalendar`, com testes EditMode.
2. `GameServer`: `TickEvent` e `TickRift` passam a disparar por `ScheduleCursor.Advance`; tirar `EventFirstDelay`, `EventInterval`,
   `RiftInterval` e `RiftFirstDelay` do `ServerOptions` (manter `EventDuration` e `RiftDuration`); `GM EVENT` chama `StartInvasionNow()`.
3. Trocar `DateTime.UtcNow` por `IClock.UtcNow` em `GameServer.Admin.cs`, `GameServer.cs`, `GameServer.Session.cs`, `Accounts.cs` e
   `Guilds.cs` (`Created` passa a ser preenchido por quem cria; `IsBanned`/`IsMuted` recebem `clock.UtcNow.UtcDateTime`); `TcpServerHost`
   passa a `Stopwatch`; `created` lido com `ToUniversalTime()` em `FileRepository.cs` e `Guilds.cs`.
4. `@EV NEXT` no protocolo e contagem no HUD. Feito em 2026-12-03 (`GameServer.NextEventLine`, `ClientState.NextEventCountdown`, `HudView.TickNextEvent`).
5. `SiegeCalendar` no `Realm`, `realm:siege:<semana>` e `SiegePhaseChanged`/`SiegeCancelled` junto com o ADR da instância do cerco.
6. Alinhar a seção API Boundaries da `architecture.md` (zona injetada, `SiegeCalendar`).
7. Atualizar `maps-and-events.md` (Acceptance: "agenda de horários fixos" vira testável por estes critérios).

## Validation Criteria
- EditMode, `FakeClock` em 2026-12-01 17:59:29 (Brasília): avançar 1 s dispara o aviso da Invasão das 18:00; avançar até 18:00:00 dispara
  a Invasão uma vez; avançar mais 10 s não dispara de novo.
- EditMode: `ScheduleCursor` criado às 18:00:05 não dispara a Invasão das 18:00.
- EditMode: sábado 2026-12-05 21:00 não dispara a Invasão nem o aviso das 20:59:30; 20:00 e 22:00 disparam.
- EditMode: Invasão aberta por `GM EVENT` às 13:58 → o horário das 14:00 é pulado, com log.
- EditMode: Fenda dispara às 01:30 e 03:30, não às 02:30.
- EditMode: `FakeClock.Set` 5 min para trás depois das 18:00 não dispara a Invasão das 18:00 de novo.
- EditMode: pular de 14:10 para 17:01 dispara a Invasão das 17:00 uma vez e mais nada; pular de 14:10 para 17:05 não dispara nada;
  nos dois casos o log registra o pulo.
- EditMode: `SiegeCalendar.PhaseAt` dá `Registration` no domingo 00:00 e na segunda 23:59:59, `Insignias` na terça 00:00, `Closed` na
  quarta 00:00, `Preparation` na quinta 12:00 e no sábado 20:59:59, `Battle` no sábado 21:00 e 21:09:59, `Aftermath` às 21:10, `Closed`
  às 21:15; `LocksActive` vira falso às 21:10. Um teste percorre a semana minuto a minuto: cada instante tem uma fase só, sem buraco.
- EditMode: `Realm` montado com `FakeClock` no sábado 21:05 e `Battle = None` não abre a batalha e marca `Cancelled`.
- EditMode: `realm_state` com `Battle = Running` e `Realm` ligado às 21:11 → `SiegeCancelled`, dona antiga continua.
- EditMode: `Realm` ligado na sexta com `Announced = false` → anuncia os atacantes na hora.
- EditMode: `FakeClock.Set` de 21:11 para 21:08 no `Realm` não manda `SiegePhaseChanged(Battle)` de novo.
- EditMode: `ServerZone.Resolve` com fuso inexistente devolve −03:00 e escreve o aviso.
- EditMode: `GM BAN 1 dia` com `FakeClock`; avançar 24 h + 1 s libera o login.
- EditMode de varredura: nenhum `DateTime.Now`/`UtcNow`/`Today`, `DateTimeOffset.Now`/`UtcNow` ou `TimeZoneInfo.Local` em `Assets/Scripts/Core` fora de `SystemClock`.

## Related
- Depende de: ADR-0010, ADR-0011
- Habilita: ADR da instância do cerco, ADR de guildas compartilhadas
- `docs/architecture/architecture.md` — TR-maps-004, TR-maps-005, TR-siege-001, API Boundaries (`IClock`, `EventSchedule`), Required ADR 4
- Revisões: `production/reviews/adr-0013-unity-specialist.md`, `production/reviews/adr-0013-td-review.md`
- GDDs: `maps-and-events.md` §3.8–3.9, `castle-siege.md` §3.1 e Edge Cases, `guilds-and-war.md` §3.5
- Código: `Assets/Scripts/Core/Server/GameServer.cs` (`ServerOptions`, `_time`), `GameServer.Commands.cs` (`TickEvent`), `GameServer.Rift.cs` (`TickRift`), `GameServer.Admin.cs`, `GameServer.Session.cs`, `Accounts.cs`
