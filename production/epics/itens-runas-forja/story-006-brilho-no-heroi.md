# Story 006: Brilho do refino visível no herói e para outros

> **Epic**: Itens, runas e Forja Arcana
> **Status**: Cancelada (2026-12-10: o equipamento não aparece mais no corpo do herói; o teste RefineGlowVisibilityTests saiu)
> **Layer**: Core
> **Type**: Visual/Feel
> **Estimate**: S (1–2 h)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-01

## Context

**GDD**: `design/gdd/items-and-forge.md`
**Requirement**: `TR-items-006`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0007: Render URP com shader único de cor por vértice e modelos via Resources
**ADR Decision Summary**: O cliente desenha o brilho de refino e a aura de Ascendente a partir dos campos do item que chegam no snapshot; o servidor não manda cor.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.6 (6000.6.7f1); servidor .NET 8 | **Risk**: HIGH
**Engine Notes**: URP 17.6 sem Compatibility Mode (passes só com Render Graph); SRP Batcher ligado; Play sem domain reload: estado `static` com objeto da Unity zerado.

**Control Manifest Rules (this layer)**:
- Required: brilho calculado no cliente pelos campos do item (`Gear.RuneTier`) (ADR-0007)
- Forbidden: render pass fora do Render Graph (ADR-0007)
- Guardrail: brilho sem material novo por item (SRP Batcher) (ADR-0007)

---

## Acceptance Criteria

- [ ] Arma +7, +9, +11, +13 e +15 mostram as cores de `Gear.RuneTier` (`#bfe3ff`, `#ffd36a`, `#ff8a2a`, `#a77bff`, `#7af0ff`) no herói, na tela de jogo.
- [ ] Um 2º cliente conectado vê o mesmo brilho no herói do 1º.
- [ ] Alex Lima assina que o brilho de +7 é visível no meio do combate no Vale (pergunta aberta da Vertical Slice).

---

## Implementation Notes

Liga a pendência da Vertical Slice ("confirmar o brilho no herói; 2º cliente vê"). Usar o servidor fatia (`Tools/Iniciar-Servidor-Fatia.bat`) e o comando de admin de nível de item, se houver, para pular para +9/+11/+13/+15. Se o brilho não aparecer, abrir story de correção.

---

## Out of Scope

*Handled by neighbouring stories — do not implement here:*

- Story 007: o arrastar da runa

---

## Files

- `production/qa/evidence/brilho-no-heroi-evidence.md`

---

## QA Test Cases

*Escritos pelo qa-lead (QL-STORY-READY, review_mode full) na criação da story. Implementar contra estes casos.*

- **AC-1**: Cores por faixa
  - Setup: servidor fatia; arma em +7, +9, +11, +13, +15
  - Verify: screenshot de cada uma no herói
  - Pass condition: cada faixa tem a cor da tabela; +6 sem brilho
- **AC-2**: 2º cliente vê
  - Setup: dois clientes no mesmo mapa
  - Verify: o 2º olha o herói do 1º com arma +9
  - Pass condition: brilho dourado visível no 2º cliente
- **AC-3**: Assinatura de Alex
  - Setup: caçar no Vale com arma +7
  - Verify: o brilho continua legível no meio dos efeitos
  - Pass condition: Alex escreve "aprovado" no arquivo de evidência

---

## Test Evidence

**Story Type**: Visual/Feel
**Required evidence**: Visual/Feel: screenshots em `production/qa/evidence/` + sign-off de Alex em `production/qa/evidence/brilho-no-heroi-evidence.md`

**Status**: [x] Arquivo criado com o passo a passo; capturas pendentes. Teste de dados: `Assets/Tests/EditMode/RefineGlowVisibilityTests.cs` (3 testes)

---

## Dependencies

- Depends on: None
- Unlocks: None
