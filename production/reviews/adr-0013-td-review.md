# TD-ADR: ADR-0013 Relógio e agenda

**Revisor:** technical-director · **Data:** 2026-11-29 · **Veredito: CONCERNS**

A divisão está certa: a agenda do dia é função pura do relógio e roda em cada `World`, e o cerco cruza canais e fica no `Realm`. Não há excesso de engenharia. O que bloqueia é o ciclo do cerco.

## Findings

1. **[blocking] Decisão 4 e Validation: falta a fase Insígnias.** O `castle-siege.md` §3.1 põe a entrega de terça 00:00 a quarta 00:00, mas o ADR testa "`Closed` na terça". Correção, em intervalos semiabertos:
   - `Registration` [dom 00:00, ter 00:00)
   - `Insignias` [ter 00:00, qua 00:00)
   - `Closed` [qua 00:00, qui 12:00)
   - `Preparation` [qui 12:00, sáb 21:00)
   - `Battle` [21:00, 21:10)
   - `Aftermath` [21:10, 21:15)
   - `Closed` [21:15, dom 00:00)

   "23:59" e "20:59" do GDD são fim exclusivo. Testes: seg 23:59:59 dá `Registration`, ter 00:00 dá `Insignias`, sáb 20:59:59 dá `Preparation`, sáb 21:15 dá `Closed`. Outro teste anda a semana minuto a minuto: cada instante tem uma fase só.

2. **[blocking] Decisão 5: reinício na batalha.** Queda às 21:05 com volta às 21:11 cai em `Aftermath`: a batalha nem termina nem é cancelada. Servidor desligado na quinta às 12:00 perde o anúncio. Correção: gravar `siege:{semana}` em `realm_state` com `announced` e `battle` (none/running/done/cancelled). Ao ligar, `running` dá `SiegeCancelled`, e fase ≥ `Preparation` sem anúncio anuncia na hora. Testes: ligar às 21:11 e na quinta às 13:00.

3. **[should-fix] Decisão 5: relógio que volta no `Realm`.** Um NTP para trás às 21:10 reabre `Battle`. Correção: usar `PhaseAt(max(últimoUtc, now))`, com teste.

4. **[should-fix] Decisão 3: exceção de sábado duplicada.** O 21:00 deve vir de `SiegeCalendar.BattleStart`, que é Tuning Knob. O `Except` também corta o aviso das 20:59:30. Testar os dois.

5. **[should-fix] Decisão 3: horário com evento ativo.** Se o GM abriu às 13:58, o horário das 14:00 é pulado, com log. Hoje `GM EVENT` faz `_eventTimer = 0.01f`; deve chamar `StartInvasionNow`.

6. **[should-fix] Ordering Note: "nada é revisado" está errado.** A `architecture.md` tem `static readonly Zone = FindSystemTimeZoneById(...)`. Sem `tzdata` isso lança `TypeInitializationException`, o campo sobrevive entre Plays e TR-siege-001 aponta para `EventSchedule`. Correção: "Revisa API Boundaries: zona injetada por `ServerZone.Resolve`; TR-siege-001 → `SiegeCalendar`." Alinhar a `architecture.md` na mesma revisão.

7. **[should-fix] Migration Plan e varredura incompletos.**
   - Faltam `EventFirstDelay` (`GameServer.cs:24,141`) e `Guilds.cs:18` (`Created`).
   - O `TcpServerHost.cs` (92–245) usa `DateTime.UtcNow` em idle e limite por segundo. Ali vale `Stopwatch`, não `IClock`.
   - A varredura também procura `DateTimeOffset.UtcNow`, `DateTime.Today` e `TimeZoneInfo.Local`, com exceção só para `SystemClock`. Um mecanismo só: teste EditMode.

8. **[should-fix] Validation: teste do pulo vago.** "No máximo um" não é testável. Correção: 14:10→17:01 dispara a Invasão das 17:00 uma vez e mais nada; 14:10→17:05 não dispara nada; os dois casos vão para o log.

9. **[nit] Decisão 1:** definir o tempo de jogo do `Realm` (`RESUME`, bloqueio do ADR-0012) como `Stopwatch` do laço.

10. **[nit] `FakeClock`:** `Interlocked` não serve para `DateTimeOffset`; guardar `long UtcTicks`.

11. **[nit] Decisão 4:** mandar a fase atual também quando um `World` se registra.

## Regras do GDD conferidas

Certas: horários, aviso de 30 s, pulo ao ligar, travas até 21:10, vaga até 21:15, Fortaleza esvazia às 21:00, duração em tempo de jogo, prêmio 120/300 s.

Faltam: Insígnias e as lacunas qua–qui 12:00 e sáb 21:15–dom (1), reinício (2), aviso de sábado (4).

Nomes consistentes com ADR-0010/0011/0012.

**Para aceitar:** corrigir 1 e 2.
