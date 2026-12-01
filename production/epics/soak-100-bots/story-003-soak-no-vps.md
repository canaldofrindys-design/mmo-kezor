# Story 003: Soak de 2 canais × 100 bots no VPS de referência

> **Epic**: Soak de 100 bots e orçamento por canal
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M (1 dia, com espera)
> **Manifest Version**: 2026-11-30
> **Last Updated**: —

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

- [ ] No VPS de referência (2 vCPU), 2 canais ao mesmo tempo, 100 bots cada, 10 min: (a) praça; (b) combate num ponto só.
- [ ] p99 do tick total ≤ 25 ms em cada canal; média ≤ 32 KB/s por cliente; nenhuma conexão derrubada por fila.
- [ ] Tick em 30 ± 1 Hz no Linux e no Windows.
- [ ] Resultado com números e a linha de comando em `production/qa/evidence/soak-2x100.md`; se falhar, uma story nova por gargalo achado.

---

## Implementation Notes

Validation Criteria de soak do ADR-0014 e do ADR-0010. Os bots rodam de outra máquina (ou do PC do Alex) para não roubar CPU do VPS. Rodar com TLS ligado se a story 003 de Login já estiver ativa no VPS.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- —

---

## Files

- `production/qa/evidence/soak-2x100.md`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Praça
  - Setup: VPS com 2 canais; 200 bots de fora
  - Verify: 10 min no cenário praça
  - Pass condition: p99 ≤ 25 ms, ≤ 32 KB/s, 0 derrubados
- **AC-2**: Combate
  - Setup: idem
  - Verify: 10 min no cenário combate
  - Pass condition: idem
- **AC-3**: Ritmo
  - Setup: Linux e Windows
  - Verify: ticks por segundo
  - Pass condition: 30 ± 1

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: `production/qa/evidence/soak-2x100.md`

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: production/epics/soak-100-bots/story-001-bot-de-carga.md, production/epics/soak-100-bots/story-002-relatorio-do-servidor.md, production/epics/rede-protocolo-tick/story-007-snapshot-delta-cliente.md, production/epics/realm-e-canais/story-005-segundo-canal.md
- Unlocks: None

## Dev Notes (2026-12-01, Claude, bloco autônomo)

- Para o Alex rodar com um passo: `Tools/Soak-2x100.bat` (Windows, pergunta endereço, cenário, portas e pin) ou
  `Tools/soak-2x100.sh <host> [praca|combate] [porta1,porta2] [pin]` (Linux/macOS). Sobem 100 bots por canal ao mesmo tempo por
  10 min e guardam os logs em `production/qa/evidence/soak-2x100/`. O `.sh` foi testado no container contra um servidor local de 2
  canais (10 bots por canal, 0 caídos); o `.ps1` não foi executado (não há PowerShell no container).
- Linha de base no container (não é o VPS): 2 canais com 200 bots, p99 do tick ≤ 11 ms e 1 795 ticks por minuto (29,9 Hz), ver
  `production/qa/evidence/soak-baseline.md`.

