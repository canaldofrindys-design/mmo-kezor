# Epic: Cerco ao castelo (Fortaleza de Cinzarrubra)

> **Layer**: Feature
> **GDD**: `design/gdd/castle-siege.md`, `design/gdd/maps-and-events.md` §3.4 (viagem), `design/gdd/party-and-pk.md` §3.4–3.5 (lados)
> **Architecture Module**: `Realm` (dono do cerco fora da batalha), `SiegeCalendar` (fases), `World` 0 + `SiegeBattle` (batalha), `IPvpRules`
> **Status**: In Progress
> **Engine Risk**: LOW (Core); MEDIUM no cliente (troca de mapa sem trocar de conexão, ADR-0015 Decisão 13)
> **Stories**: 11 criadas em 2026-12-02
> **Manifest Version**: 2026-11-30

## Overview

O cerco é o sistema 29: uma semana de inscrição, Insígnias, anúncio e preparação, e uma batalha de 10 minutos no sábado às 21:00 numa
instância única com até 100 heróis de qualquer canal. A ordem segue a sugestão do GDD (§Open Questions 5: aliança → mapa e estruturas →
selo e inversão → ciclo semanal → imposto e cofre) adaptada ao Migration Plan do ADR-0015: primeiro o que é só `Realm` e regra (estado do
castelo, ciclo, inscrição, listas, travas), depois o combate trocável (`IPvpRules`), o mapa, a instância e a batalha, e por último o
cliente e a carga. A aliança e o cofre já estão prontos (épico Guildas compartilhadas, stories 004 e 005).

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|------------------|-------------|
| ADR-0015 | Instância do cerco (canal 0), `IPvpRules`, `WorldOptions`, trânsito por `HeroTicket` | LOW |
| ADR-0013 | `SiegeCalendar` (fases da semana pelo relógio de Brasília), `realm:siege:<semana>` | LOW |
| ADR-0016 | Travas da semana, aliança como lado, imposto no cofre | LOW |
| ADR-0011 | `RealmStateItem` (`realm:cerco`, `realm:siege:<semana>`) no gravador | LOW |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-siege-001 | Ciclo semanal por relógio de Brasília | ADR-0013 ✅ |
| TR-siege-002 | Instância única, limite de 100, vaga guardada até 21:15 | ADR-0015 ✅ |
| TR-siege-003 | Estruturas com vida e defesa, cura da estátua, melhorias na preparação | ADR-0015 ✅ |
| TR-siege-004 | Selo, inversão de lados | ADR-0015 ✅ |
| TR-siege-005 | Dona, níveis e imposto persistem; imposto 0% para a nova dona | ADR-0015/0016 ✅ |
| TR-siege-006 | Lado = aliança; área × 0,4 contra outro lado; sem PK | ADR-0015 ✅ |
| TR-siege-007 | Listas de 25 com até 2 seladores | ADR-0015 ✅ |
| TR-siege-008 | A batalha não persiste: reinício cancela | ADR-0013/0015 ✅ |
| TR-siege-009 | Snapshot com lados, estruturas, selo e tempo; Pedra da Vida | ADR-0015 ✅ |
| TR-siege-010 | 100 jogadores no mapa dentro do orçamento | ADR-0014 ✅ |

## Stories

| # | Story | Type | Status | TR |
|---|-------|------|--------|----|
| 001 | [Estado do castelo e fases da semana no Realm](story-001-estado-do-castelo-e-fases.md) | Logic | Ready | `TR-siege-001`, `TR-siege-005`, `TR-siege-008` |
| 002 | [Capitão da Fortaleza: inscrição, Insígnias e anúncio dos atacantes](story-002-inscricao-insignias-anuncio.md) | Integration | Ready | `TR-siege-001` |
| 003 | [Listas de 25 e seladores](story-003-listas-de-25.md) | Logic | Ready | `TR-siege-007` |
| 004 | [`WorldOptions` e `IPvpRules` com o PvP de hoje](story-004-worldoptions-ipvprules.md) | Logic | Ready | `TR-siege-006` |
| 005 | [Mapa 5/105 e estruturas (portões, estátuas, torres, Torre do Selo)](story-005-mapa-e-estruturas.md) | Integration | Ready | `TR-siege-003` |
| 006 | [Melhorias das estruturas com a Runa da Muralha](story-006-melhorias.md) | Logic | Ready | `TR-siege-003`, `TR-siege-005` |
| 007 | [Instância da batalha (`World` 0) e trânsito entre canais](story-007-instancia-e-transito.md) | Integration | Ready | `TR-siege-002`, `TR-siege-008` |
| 008 | [Batalha: lados, selo, inversão, renascer e Pedra da Vida](story-008-batalha-selo-inversao.md) | Logic | Ready | `TR-siege-004`, `TR-siege-006`, `TR-siege-009` |
| 009 | [Imposto da loja e da forja no cofre da dona](story-009-imposto.md) | Integration | Ready | `TR-siege-005` |
| 010 | [Cliente: Capitão, janela do cerco, cores dos lados e tela de trânsito](story-010-cliente.md) | UI | Ready | `TR-siege-009` |
| 011 | [Carga: cerco com 100 heróis no orçamento](story-011-carga.md) | Integration | Ready | `TR-siege-010` |

As travas da semana (`guilds-and-war.md` §3.6) estão na story 006 do épico Guildas compartilhadas e dependem da 002 deste épico.

## Definition of Done

Todas as stories fechadas, a batalha jogada em playtest com pelo menos 2 alianças, e o teste de carga da 011 dentro do orçamento.
