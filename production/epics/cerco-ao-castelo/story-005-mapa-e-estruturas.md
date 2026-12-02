# Story 005: Mapa 5/105 e estruturas

> **Epic**: Cerco ao castelo
> **Status**: Complete (greybox; aprovação do layout e captura no Unity pendentes com Alex)
> **Layer**: Feature
> **Type**: Integration
> **Estimate**: L (1–2 dias, sem a arte final)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/castle-siege.md` §3.3 · **Requirement**: `TR-siege-003`
**ADR**: ADR-0015 Migration Plan passo 3

## Acceptance Criteria

- [x] Mapa 5 (Fortaleza comum, só dona e aliadas fora da batalha) e mapa 105 (batalha, `ArtMapId = 5`) com portal no Vale.
- [x] Estruturas como combatentes sem esquiva: 3 portões em sequência, 4 estátuas (escudo da Torre do Selo), 4 torres de guarda, Torre do Selo com 3 pedestais, pontos de renascer por lado.
- [x] Estátua recupera % da vida por segundo sem herói atacante vivo a 15 m; destruída não volta até a inversão.
- [ ] Layout em cinza (greybox) aprovado; a arte segue a art bible §6 (Fortaleza de Cinzarrubra, 2026-12-02). **Cena vestida pronta; falta a aprovação do Alex e a captura.**

## Test Evidence

`Assets/Tests/EditMode/SiegeStructureTests.cs`; captura do greybox em `production/qa/evidence/`.

## Completion Notes

**Completed**: 2026-12-02 · **Tests**: `SiegeStructureTests` (7); `PvpRulesTests` ajustado às regras novas de estrutura.
**Como ficou**:
- **Planta** em `Core/World/FortressLayout.cs` (servidor e cliente leem os mesmos números): mapa 200 × 200, três muralhas quadradas (meia largura 64, 46 e 28 m) com o vão do portão no sul de cada uma, 4 estátuas no pátio interno (a 13 m do centro na diagonal, fora do escudo), 4 torres de guarda do lado de fora dos dois primeiros portões, Torre do Selo no centro (escudo de 8 m) com o pedestal do selo e os dois laterais, renascer do defensor dentro da muralha interna e um por aliança atacante fora da muralha externa, separados 50 m.
- **Mapas**: `MapDefinition.Fortress(5)` (comum, portões abertos, portal de volta ao Vale) e `Fortress(105)` (batalha, `ArtMapId = 5`, sem portal). Nenhum dos dois tem `/warp` (`WARP 5` e `WARP 105` são recusados; a lista não mostra). Os canais montam 1–5; o 105 só entra num `World` cujo `WorldOptions.MapIds` o peça (o `World` 0 da story 007).
- **Portal do Vale** (oeste, fora da muralha da vila): `FortressAccess.Check` deixa passar a guilda dona e as guildas da mesma aliança; sem dona, ninguém; na fase `Battle` a comum fecha (a entrada na instância é da story 007).
- **Estruturas** (`Core/Server/Siege/SiegeStructures.cs`, `SiegeField`): corpos `Monster` com `MonsterDefinition.Structure = true`, taxa de defesa 0 (acerto garantido), vida e defesa da tabela de melhorias; torres com a estátua base até o playtest. Sem IA, sem experiência, ouro, drop ou renascer. A recuperação da estátua é `vida máx × % × s`, uma vez por segundo, travada por atacante vivo a até 15 m; destruída fica no chão (`RestoreStatues` é para a inversão, story 008). `ShieldUp` = alguma estátua de pé.
- **Portões e bloqueio** (TR-siege-003): o `SiegeField` é da instância e o mapa 105 do `World` o consulta por `MapDefinition.ExtraBlocked`; portão de pé fecha o vão, portão caído abre e o `Pathfinder` do 105 é refeito.
- **Regras**: `IPvpRules` ganhou `CanAttackStructure` e `IsSiegeAttacker`. As regras padrão deixam qualquer herói bater e não marcam ninguém como atacante; a `SiegeBattle` da story 008 põe os lados (o defensor não bate nas próprias estruturas, só atacante trava a cura e é alvo das torres).
- **Protocolo**: estrutura vai no snapshot como `+;S;id;tipo;lado;nível` (tipo 0 portão, 1 estátua, 2 torre; vida no `~`). Caída sai do snapshot.
- **Cliente (greybox)**: `EntityKind.Structure`, `Models.Structure` (caixas e cilindros cinza) e `WorldBuilder.BuildFortress` (chão, muralhas, Torre do Selo, pedestais, marcas de renascer); a cena é escolhida por `MapDefinition.ArtId`, então o 105 monta a arte do 5 e entrar ou sair reconstrói a cena (o mapa muda de id).
- **Evidência**: `production/qa/evidence/cerco-005-fortaleza-planta.png` é a planta gerada dos dados do Core. A captura dentro do Unity e a aprovação do layout ficam com o Alex (este ambiente não roda o editor).
- **Fica para depois**: torres atacando invasores e armas de cerco (story 008, com os lados; vida, defesa e dano no playtest), escudo barrando quem não é defensor (008), modelos próprios das estruturas no Blender (hoje são malhas de código na paleta `fortaleza_cinzarrubra`).
- **Arte (2026-12-02)**: `WorldBuilder.BuildFortress` ganhou ameias, torreões, braseiros e estandartes nos portões, manchas de cinza, caminho dos portões e entulho do lado de fora; `Models.Structure` usa a paleta da Fortaleza (a Pedra da Vida trocou o verde, perto do Ascendente, pela brasa que o próprio comentário pedia); ambiente `fortaleza` e cor de portal próprios.
