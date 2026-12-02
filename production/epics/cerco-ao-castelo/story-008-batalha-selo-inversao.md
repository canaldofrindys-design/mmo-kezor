# Story 008: Batalha: lados, selo, inversão, renascer e Pedra da Vida

> **Epic**: Cerco ao castelo
> **Status**: Complete
> **Layer**: Feature
> **Type**: Logic
> **Estimate**: XL (2 dias)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/castle-siege.md` §3.4–3.6 · **Requirement**: `TR-siege-004`, `TR-siege-006`, `TR-siege-009`
**ADR**: ADR-0015 (`SiegeBattle : IPvpRules`)

## Acceptance Criteria

- [x] Lado = aliança (até 4); ninguém atinge o próprio lado; área contra outro lado × 0,4; sem PK nem perda de item; abates não contam na guerra por abates.
- [x] Selo: só com o escudo desligado, um por vez, 30 s com os dois pedestais do mesmo lado; falha se o selador morre, sai, se mexe ou um pedestal esvazia; o pedido que o servidor processa primeiro vale.
- [x] Selo concluído inverte os lados, restaura as estátuas, religa o escudo e manda quem está no escudo ao próprio ponto; anúncio a cada selo e no fim; às 21:10 a guilda do selo vira dona (o selo do tick das 21:10:00 vale).
- [x] Renascer no ponto do lado; Pedra da Vida (forja, 60 s para firmar, destrutível, cura a 3 m).
- [x] Snapshot com lado e cor de cada herói, estruturas, selo, placar e tempo (`@SIEGE`).

## Test Evidence

`Assets/Tests/EditMode/SiegeBattleTests.cs`.

## Completion Notes

**Completed**: 2026-12-02 · **Tests**: `SiegeBattleTests` (10); `SiegeStructureTests` passa a usar as regras padrão explicitamente.
**Feita antes da 007**: as regras da batalha não dependem do trânsito; nos testes os heróis são postos direto no mapa 105 e a batalha
começa com `GameServer.StartSiegeBattle(SiegeSetup)`. Na 007 o mesmo `SiegeSetup` chega pelo Realm às 21:00 (o canal já trata a resposta).
**Como ficou**:
- `SiegeBattle : IPvpRules` (`Core/Server/Siege/SiegeBattle.cs`) é a regra de qualquer `World` que monta o mapa 105 sem regras próprias.
  Lado = aliança (`SiegeSide.Guilds`); o próprio lado nunca é atacado (grupo não conta), área × 0,4 em outro lado, sem PK
  (`CountsAsPk` falso) e sem ponto de guerra (`IPvpRules.CountsForWar`, novo, falso na batalha). Herói fora dos lados não ataca.
- Estruturas do castelo: só os lados atacantes batem; Pedra da Vida: só os outros lados. Só atacante trava a cura da estátua.
- Escudo: com estátua de pé, quem não é do lado defensor é empurrado para fora do raio da Torre do Selo a cada tick.
- Selo (`SIEGE SEAL`): selador = os da lista (`SiegeSide.Sealers`) ou, sem lista, o líder da principal; escudo desligado; um por vez;
  pedestal central a 1,2 m e os dois laterais com alguém vivo do mesmo lado. Falha se o selador cai, sai, anda mais de 0,3 m ou um
  lateral esvazia. 30 s pelo relógio do servidor. Concluído: o lado vira defensor, estátuas voltam, escudo religa, quem não é defensor e
  está na torre vai ao ponto do próprio lado, a Pedra da Vida da nova defensora some, os portões ficam como estão. Anúncio ao servidor.
- Fim às 21:10: no mesmo tick o selo é conferido antes do fim (selo de 30 s que fecha às 21:10:00 vale; a 29 s não vale e falha).
  `SiegeOutcome(dona, selo, registro)`; o `World` manda `SiegeResult` ao Realm, que passa o castelo à guilda do selo (níveis mantidos,
  imposto 0, cofre não muda) e grava.
- Renascer: ponto do lado (defensor dentro da muralha interna; atacantes fora, um por lado na ordem) ou a Pedra da Vida firmada.
- Pedra da Vida: receita nova na Forja Arcana (`LifeStoneRecipe`: 5 Aurora + 5 Eclipse + 1 Runa da Muralha + 1 Cristal do Vórtice,
  5 000 000, 100%, pilhas maiores gastam só o necessário; item 1013 vinculado). `SIEGE STONE` pelo líder ou oficial da principal de um
  lado atacante, uma por lado, fora da torre; firma em 60 s; cura 10% de vida, mana e vigor a cada 3 s a quem é do lado e está a 3 m;
  vida 100 000 e defesa 80 (ajustar no playtest).
- Snapshot: o lado vai no fim da ficha `P`; estruturas `+;S;id;tipo;lado;nível` (tipo 3 = Pedra da Vida); `@SIEGE SIDES` ao começar e
  `@SIEGE STATE` a cada segundo (defensor, escudo, selo, tempo, placar de abates por lado). O `ClientState` lê tudo; a tela é da story 010.
- **Fica para depois**: torres de guarda atacando e armas de cerco (playtest); buffs de grupo só no mesmo lado; a perda de item do PK
  não existe no jogo hoje, então não há o que desligar na Fortaleza.

