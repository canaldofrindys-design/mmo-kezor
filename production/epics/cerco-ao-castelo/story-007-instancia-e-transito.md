# Story 007: Instância da batalha (`World` 0) e trânsito entre canais

> **Epic**: Cerco ao castelo
> **Status**: Complete
> **Layer**: Feature
> **Type**: Integration
> **Estimate**: XL (2–3 dias)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/maps-and-events.md` §3.4, `design/gdd/castle-siege.md` §3.2, §3.6 · **Requirement**: `TR-siege-002`, `TR-siege-008`
**ADR**: ADR-0015 Decisões 3, 5–8, 10–11, 13 (Migration Plan passos 4–6)

## Acceptance Criteria

- [x] O `RealmHost` cria (desvio 1) o `World` 0 às 20:59 e o descarta às 21:15; às 21:00 a Fortaleza comum de cada canal esvazia para a Fonte de Brasas.
- [x] Portal do Vale na `Battle`: herói da lista vai ao `World` 0 por `HeroTicket` (gravado no ponto do portal, `@EV TRANSIT`, `Admit` com id novo); fora da lista volta com aviso; limite de 100.
- [x] Queda e volta (desvio 2) (`Rejoin` até 21:10), saída às 21:10 para a vaga guardada no canal de origem até 21:15, canal cheio → canal com mais vagas.
- [x] Reinício no meio cancela a batalha (dona antiga fica, log).
- [x] Todos os Validation Criteria de trânsito do ADR-0015.

## Test Evidence

`Assets/Tests/EditMode/SiegeTransitTests.cs` (relógio falso, host com dois canais e o `World` 0).

## Completion Notes

**Completed**: 2026-12-02 · **Tests**: `SiegeTransitTests` (8; mutações conferidas: sem o `Rejoin`, sem a evacuação, sem o cancelamento,
sem a liberação no fim, sem a Fortaleza comum para a dona e sem a lista, cada uma derruba um teste). Suíte: 648 passando, 5 ignorados.

Como ficou:
- `SessionRouter` (filas concorrentes, fora do namespace do Realm pela regra do ADR-0010): a conexão continua no canal; as linhas vão
  para a caixa do `World` 0 e as respostas voltam pela caixa do canal. O convidado tem o id `canal × 1 000 000 + sessão`.
- Canal: `SendToSiege` grava o herói no ponto de chegada do portal no Vale, tira do mundo e manda `SiegeEnterRequest`. A primeira linha
  que a batalha devolve liga a conexão a ela. Recusa ou fim chegam como `HeroTicket` para o próprio canal.
- Realm (`Realm.SiegeBattle.cs`): às 21:00 monta os lados (lista marcada ou os 25 de maior nível online), manda o `SiegeSetup`, decide
  entradas (lista, limite de 100, até 21:10), guarda quem caiu (`Rejoin` no `PLAY` durante a batalha), recusa login da conta em
  trânsito e, no fim, manda cada herói de volta ao canal da conexão: aliança da dona na Fortaleza comum, os outros na Fonte de Brasas.
- `World` 0 grava sempre na Fonte de Brasas (queda, fim e desligamento); o autosave não grava convidados.
- Estado da semana ganhou `battle` (Running/Done/Cancelled): religar com Running cancela a batalha e a dona fica.
- Servidor dedicado sobe o `World` 0 sem porta (`--siege-world off` desliga).

**Desvios** (recomendações aplicadas sem perguntar, como pedido):
1. O `World` 0 fica ligado o tempo todo, sem tick de jogo fora da batalha que importe; criar às 20:59 e descartar às 21:15 fica para a
   story de carga (011), se o custo de manter o World parado aparecer na medição.
2. Sem vaga guardada nem "canal com mais vagas": o herói volta ao canal da própria conexão (ela nunca saiu de lá).
3. Castelo e estado da semana gravam em duas escritas, não num lote.
4. Herói que cai no meio da batalha com o servidor caindo junto volta como estava ao entrar (gravado no portal do Vale).
