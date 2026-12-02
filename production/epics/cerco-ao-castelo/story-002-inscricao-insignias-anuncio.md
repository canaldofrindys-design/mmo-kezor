# Story 002: Capitão da Fortaleza: inscrição, Insígnias e anúncio dos atacantes

> **Epic**: Cerco ao castelo
> **Status**: Complete
> **Layer**: Feature
> **Type**: Integration
> **Estimate**: L (1 dia)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/castle-siege.md` §3.1–3.2, `design/gdd/monsters-and-drops.md` §3.1 (drop da Insígnia) · **Requirement**: `TR-siege-001`
**ADR**: ADR-0013 Decisão 4, ADR-0015 Decisão 4

## Acceptance Criteria

- [x] NPC novo na vila, o Capitão da Fortaleza (`Role = "siege"`), perto de quem os comandos `SIEGE` valem.
- [x] `SIEGE REGISTER` só na fase `Registration`, só pelo líder da guilda principal de uma aliança, com líder nível 200+, guilda com 20+ membros e pelo menos uma aliada; a dona não se inscreve.
- [x] Item novo Insígnia da Fortaleza (empilhável, trocável), drop 3‰ em monstros nível 80+; `SIEGE INSIGNIA <n>` na fase `Insignias` entrega do inventário para a inscrição da guilda (qualquer membro de guilda inscrita).
- [x] Na virada para `Preparation` (quinta 12:00), o `Realm` classifica `insígnias × 5 + membros + nível do líder ÷ 4`, escolhe as 3 maiores, grava `realm:siege:<semana>` e anuncia a todos os canais.
- [x] Ligar depois de quinta 12:00 sem o anúncio gravado faz o anúncio atrasado (ADR-0013).

## Test Evidence

`Assets/Tests/EditMode/SiegeRegistrationTests.cs` (relógio falso, dois canais).

## Completion Notes

**Completed**: 2026-12-02 · **Tests**: `SiegeRegistrationTests` (7). Mutações: sem devolver as Insígnias na recusa, sem o anúncio atrasado ao ligar e sem o filtro da semana quebram um teste cada.
**Decisões**:
- O Capitão é o **Capitão Varek, da Fortaleza**, ao lado do Hadrik no Salão das Guildas (`Role = "siege"`, 6,5 m). O modelo usa o da sentinela até ter um próprio.
- A inscrição e as Insígnias ficam na própria guilda (`siegeWeek`, `insignias` no JSON dela). A entrega usa o caminho do depósito no cofre (`GoldKind.Insignia`): operação com número, guilda e herói no mesmo lote e resgate se o canal parar. `realm:siege:<semana>` guarda o anúncio (atacantes e pontos).
- Empate na classificação: mais Insígnias, depois o nome.
- Sem Realm ("Servidor deste PC"), o canal faz a inscrição e o anúncio, mas o anúncio não é gravado.
