# Epic: Guildas, aliança, cofre e ranking compartilhados entre canais

> **Layer**: Feature
> **GDD**: `design/gdd/guilds-and-war.md`, `design/gdd/social-economy.md` (ranking), `design/gdd/castle-siege.md` §3.1–3.2 (travas)
> **Architecture Module**: `Realm` (dono das guildas), `GuildService` (regras), `GuildDirectory` (cópias no World)
> **Status**: In Progress
> **Engine Risk**: LOW
> **Stories**: 6 criadas em 2026-12-02
> **Manifest Version**: 2026-11-30

## Overview

Com mais de um canal, cada `GameServer` tinha a sua cópia mutável das guildas, das guerras e do ranking: a mesma guilda virava duas e o
ranking mostrava só quem estava no canal. O ADR-0016 decide que o `Realm` é o único dono de guildas, convites, guerras por abates, aliança,
cofre e ranking; os canais mandam pedidos e recebem cópias de leitura. Este épico segue o Migration Plan do ADR-0016 e **destrava abrir o
2º canal** (o `--channels` deixa de ser experimental quando as stories 001 e 002 fecharem).

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|------------------|-------------|
| ADR-0016 | Guildas, alianças, cofre e ranking compartilhados entre canais, com o Realm como dono | LOW |
| ADR-0010 | Realm e canais: só records imutáveis entre threads | LOW |
| ADR-0011 | Gravação por lotes (`GuildItem`, `RankingItem`) | LOW |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-guilds-001 | Cargos, limite de membros pelo nível do líder, guerra de 600 s com placar | ADR-0016 ✅ |
| TR-guilds-002 | Guildas iguais em todos os canais | ADR-0016 ✅ |
| TR-guilds-003 | Aliança de até 3 e cofre da guilda | ADR-0016 ✅ |
| TR-guilds-004 | Guildas persistem; travas da semana do cerco | ADR-0016 ✅ |
| TR-guilds-005 | Chat de guilda e aliança em qualquer canal | ADR-0016 ✅ |
| TR-guilds-006 | Guerra só em memória; abates no cerco não contam | ADR-0016 ✅ |
| TR-guilds-008 | Líder não pode ser apagado | ADR-0016 ✅ |
| TR-economy-004 | Ranking único, persistido e recalculado | ADR-0016 ✅ |

## Stories

| # | Story | Type | Status | TR |
|---|-------|------|--------|----|
| 001 | [Guildas, convites, chat e guerra no Realm](story-001-guildas-no-realm.md) | Integration | In Review | `TR-guilds-001`, `-002`, `-005`, `-006`, `-008` |
| 002 | [Ranking único no Realm](story-002-ranking-no-realm.md) | Integration | In Review | `TR-economy-004` |
| 003 | [Entrada de cada membro, herdeiro e limite pelo nível do líder](story-003-entrada-herdeiro-limite.md) | Logic | In Review | `TR-guilds-001`, `TR-guilds-004` |
| 004 | [Cofre da guilda: depositar e sacar sem perder ouro](story-004-cofre-da-guilda.md) | Integration | In Review | `TR-guilds-003` |
| 005 | [Aliança de até 3 guildas e chat de aliança](story-005-alianca.md) | Integration | In Review | `TR-guilds-003`, `TR-guilds-005` |
| 006 | [Travas da semana do cerco](story-006-travas-do-cerco.md) | Logic | Blocked (cerco, ADR-0015) | `TR-guilds-004` |

## Definition of Done

- Every story implemented, reviewed and closed with `/story-done`
- Every Validation Criteria item of ADR-0016 verified
- Logic and Integration stories have passing tests in `Assets/Tests/EditMode`

> Escrito em 2026-12-02 por Claude (bloco autônomo de 10 h, autorizado por Alex Lima a aplicar as recomendações sem perguntar).
