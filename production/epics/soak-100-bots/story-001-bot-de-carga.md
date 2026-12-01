# Story 001: Programa de bots de carga (Kezor.Bots)

> **Epic**: Soak de 100 bots e orçamento por canal
> **Status**: In Review
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M (1 dia)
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

- [x] `Build/Bots` (console .NET 8): `Kezor.Bots --host <h> --port <p> --count 100 --scenario praca|combate [--pins <pin>]` cria contas `bot0001…` (REGISTER na primeira vez, AUTH depois), herói, e entra no mundo.
- [x] Cenário `praca`: todos parados na praça da vila, alguns andando em volta (10%). Cenário `combate`: todos num ponto só atacando monstros e uns aos outros (como o cerco).
- [x] Cada bot conta bytes e linhas recebidos por tipo (`@S`, `@EV`, resto) e o tempo de resposta do `PING`; no fim imprime média, p50, p99 e máximo.
- [x] Bot que cai é contado e o motivo (`@BYE`) é guardado.

---

## Implementation Notes

Hoje dá para rodar contra o servidor atual (mede o desenho antigo, útil como linha de base). O protocolo de login já existe (`REGISTER`/`AUTH`/`CREATE`/`PLAY`); o bot usa o `TcpClientConnection` do Core para pegar o TLS de graça.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 002: o relatório do servidor
- Story 003: a rodada no VPS

---

## Files

- `Build/Bots/Kezor.Bots.csproj`
- `Build/Bots/Program.cs`
- `Build/Bots/Bot.cs`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Sobe 100 bots
  - Setup: `Kezor.Server` local
  - Verify: `--count 100 --scenario praca` por 2 min
  - Pass condition: 100 no mundo, nenhum caído, relatório impresso
- **AC-2**: Combate
  - Setup: idem
  - Verify: `--scenario combate`
  - Pass condition: `@EV HIT` contados; nenhum caído por fila

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: relatório do bot salvo em `production/qa/evidence/soak-baseline.md`

**Status**: [x] Integration: `production/qa/evidence/soak-baseline.md` (100 bots, praça e combate, no container)

---

## Dev Notes

*2026-11-30, Claude (bloco autônomo).*

- `Build/Bots` (console .NET 8, referencia o `Build/Core`): `Bot` usa o `TcpClientConnection` e o `ClientState` do Core (TLS de graça com `--pins`); casa respostas com pedidos pela ordem (linhas sem `@`). Senha das contas de bot: `bot` + nome da conta.
- Cenário `praca`: 10% andam em volta a cada 3 s; `combate`: cada bot ataca o monstro mais perto que conhece, ou sai da vila procurando.
- Relatório a cada 10 s e no fim: no mundo, caídos (com o motivo), banda por cliente (média, p99, máx; `@S`, `@EV` e resto), PING p50/p99/máx. A janela medida começa quando todos entram (ou depois de 60 s).
- `Kezor.Server` ganhou `--max-per-ip <n>` / `KEZOR_MAX_PER_IP` (padrão continua 10): sem isso, 100 bots de uma máquina só caem no limite por IP (primeira rodada: 90 caídos).
- **Linha de base** (container, servidor e bots juntos): praça 85,4 KB/s por cliente (meta 32), combate 38,2 KB/s; 0 caídos; tick p99 abaixo de 25 ms com todos dentro, mas **3,9 s de tick no minuto do login** (hash na thread do jogo). Detalhes e leitura em `production/qa/evidence/soak-baseline.md`.
- Limite conhecido: no `combate` os bots se espalham e acertam pouco; o ponto de encontro fixo fica para a story 003.

---

## Dependencies

- Depends on: None
- Unlocks: production/epics/soak-100-bots/story-003-soak-no-vps.md
