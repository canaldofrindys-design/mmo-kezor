# Story 002: Relatório de tick e banda no servidor durante o soak

> **Epic**: Soak de 100 bots e orçamento por canal
> **Status**: In Review
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S (3–4 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-11-30

## Context

**GDD**: — (técnico; sistema 22)
**Requirement**: `TR-platform-003`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0014: Orçamento do tick e da banda por canal
**ADR Decision Summary**: Laço com prazo fixo de 33,3 ms e orçamento por parte (12 ms jogo, 6 ms snapshot, 4 ms comandos, 11 ms de folga); meta de p99 do tick ≤ 25 ms e ≤ 32 KB/s por cliente com 100 jogadores por canal, num VPS de 2 vCPU com 2 canais.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.6 (6000.6.7f1); servidor .NET 8 | **Risk**: LOW
**Engine Notes**: Bots em .NET 8 no `Build/` (fora do Unity), falando o protocolo de texto pela rede como um cliente de verdade (com TLS quando o servidor tiver certificado).

**Control Manifest Rules (this layer)**:
- Required: o bot fala só o protocolo público (mesmos comandos do cliente); nada de atalho dentro do servidor (ADR-0002)
- Required: medir `@S` e `@EV` separados; p99 do tick total ≤ 25 ms por canal; média ≤ 32 KB/s por cliente (ADR-0014)
- Forbidden: código de bot no `Kezor.Core` ou no cliente Unity
- Guardrail: o soak roda depois do snapshot novo (Protocolo 006–007) e do Realm com 2 canais (Realm e canais 005); antes disso mede o desenho antigo

---

## Acceptance Criteria

- [x] O log de status do `World` (a cada 5 min, ADR-0014 Decisão 2) também mostra bytes enviados por segundo (total e por cliente, média e p99) e linhas `@S`/`@EV` por segundo.
- [x] Comando de console `status` mostra a mesma coisa na hora.
- [x] Conexões derrubadas por fila ("conexão lenta demais") são contadas no relatório.

---

## Implementation Notes

Depende do `TickLoop` (Protocolo 001) para p50/p99 do tick. A contagem de bytes fica no `TcpServerHost` (escrita), sem lock no caminho quente (`Interlocked`).

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 001: os bots

---

## Files

- `Assets/Scripts/Core/Server/TcpServerHost.cs`
- `Build/Headless/Program.cs`
- `Assets/Tests/EditMode/TrafficStatsTests.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Contagem
  - Given: host de teste e um cliente
  - When: 100 linhas conhecidas
  - Then: bytes e linhas batem
  - Edge cases: conexão que cai no meio

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `Assets/Tests/EditMode/TrafficStatsTests.cs` — must exist and pass

**Status**: Pronto: `Assets/Tests/EditMode/TrafficStatsTests.cs` (2 testes: bytes e linhas contados por tipo, janela zerada a cada leitura; conexão derrubada por fila cheia contada). Suite: 411 passando, 5 pulados.

---

## Dev Notes (2026-11-30)

- `TcpServerHost` conta bytes UTF-8 + \n de cada linha que de fato saiu pelo socket (no WriteLoop, depois do envio), por cliente e no total, e separa linhas `@S`, `@EV` e outras.
- `TakeTraffic()` devolve um `TrafficStats` da janela desde a última leitura e zera os contadores. O p99 por cliente é calculado sobre a taxa de cada conexão na janela.
- Log de status a cada 5 min: "Rede (5 min): ...". O comando `status` mostra "Rede: ..." desde a última medição (o comando também zera a janela de 5 min, igual ao tick).
- Conexão derrubada por "conexão lenta demais" soma em `DroppedSlow` e aparece como "N derrubada(s) por fila".
- Teste usa só 10 PINGs: acima de 60 mensagens por segundo o servidor descarta (anti-flood).

---

## Dependencies

- Depends on: production/epics/rede-protocolo-tick/story-001-tickloop.md
- Unlocks: None
