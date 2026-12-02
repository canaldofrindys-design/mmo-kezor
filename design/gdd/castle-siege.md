# Cerco ao castelo — Design Document

> **Implementado** (épico `cerco-ao-castelo`, stories 001 a 011, 2026-11-30 a 2026-12-02). Regras adaptadas do Castle Siege do MU Online, conforme o guia oficial da Webzen,
> por decisão de Alex Lima em 2026-11-29 ("crie a mesma mecânica do castelo do MU", com batalha de 10 minutos).
> Nomes, mapa e itens são originais do Kezor. Os números do MU servem de partida e estão marcados como `MU` em Tuning Knobs.

---
**Status**: Designed (aguardando revisão do autor)
**Author**: Claude, com as decisões de Alex Lima
**Date**: 2026-11-29
**Implementation Status**: Not Started
**Systems**: sistema 29 (Cerco ao castelo) do `systems-index.md`; a guerra por abates de `guilds-and-war.md` §3.3 continua como modo separado
**Fontes**: [Castle Siege Basics, Webzen](https://muonline.webzen.com/en/gameinfo/guide/detail/118) (regras oficiais).
Um guia de servidor privado ([Conclave MU](https://conclave-mu-season-6-episode-20.gitbook.io/conclave-mu-season-6-episode-20/castle-siege/cs-event-mechanics)) foi lido e descartado porque muda quase todas as regras.
---

## Summary

Uma vez por semana, as guildas disputam a **Fortaleza de Cinzarrubra**, um castelo num mapa próprio. A guilda dona do
castelo e as aliadas dela defendem, e até 3 guildas candidatas e suas aliadas atacam. Para vencer, o líder atacante
precisa chegar ao topo da Torre do Selo e segurar o selo por 30 s, com dois aliados nos pedestais. Se conseguir, os
lados se invertem e a batalha continua. Quem estiver com o selo no fim dos 10 minutos fica com o castelo e cobra imposto
na loja e na forja da vila até o próximo cerco.

> **Quick reference** — Layer: `Meta` · Priority: `Full Vision` · Key deps: `Guildas e guerra`, `Grupo e PK`, `Mapas e eventos`, `Economia social`

## Overview

O cerco é o ápice do PvP organizado e o único lugar onde uma guilda ganha poder sobre o servidor inteiro, com o imposto
e o título de Senhor da Fortaleza. Ele segue o ciclo semanal do MU: inscrição, entrega de insígnias, anúncio dos
atacantes, preparação e batalha. O mapa tem três camadas de defesa: os portões, as quatro estátuas guardiãs e a Torre
do Selo. Os atacantes precisam furar uma de cada vez.

## Player Fantasy

"Nossa guilda é dona do castelo, e cada compra na vila paga imposto para nós." O pilar "O equipamento é o placar" se
estende à guilda: o castelo é o placar coletivo. Defender pede organização e ouro, com melhorias de portões e estátuas.
Atacar pede coordenação: quem quebra o portão, quem protege o líder e quem segura os pedestais.

## Detailed Design

### 3.1 Ciclo semanal (horário de Brasília, fixo como os eventos)

| Fase | Quando | O que acontece |
|---|---|---|
| Inscrição | domingo 00:00 até segunda 23:59 | o líder da aliança se inscreve com o Capitão da Fortaleza (NPC novo, na vila) |
| Insígnias | terça 00:00 até quarta 00:00 | os membros entregam Insígnias da Fortaleza no mesmo NPC |
| Anúncio | quinta 12:00 | o servidor anuncia as 3 guildas atacantes |
| Preparação | quinta 12:00 até sábado 20:59 | o dono melhora portões e estátuas; atacantes fazem Pedras da Vida |
| Batalha | sábado 21:00 até 21:10 | 10 minutos de cerco (decisão do autor; no MU são 2 h) |

Fora da batalha, o mapa da Fortaleza fica aberto só para a guilda dona e as aliadas.

**Travas da semana do cerco (decidido por Alex Lima em 2026-11-29, 2ª revisão cruzada):** de quinta 12:00 até sábado 21:10, as guildas da dona e das alianças atacantes
não podem sair da guilda (`LEAVE`), expulsar (`KICK`), dissolver (`DISBAND`) nem entrar, sair ou expulsar da aliança.
O servidor recusa com "bloqueado na semana do cerco". Convidar membros novos continua livre, mas eles não entram na lista de 25.

### 3.2 Inscrição

- **Requisitos para inscrever:** líder com nível 200 ou mais, guilda com pelo menos 20 membros e pelo menos uma guilda aliada (MU).
- **Aliança:** definida em `guilds-and-war.md` §3.6 (até 3 guildas).
- **Quem pode:** só o líder da guilda principal da aliança pode se inscrever. Não dá para se inscrever nem sair durante a batalha.
- **Insígnia da Fortaleza:** item novo, empilhável e trocável. A chance de drop fica em `monsters-and-drops.md` §3.1 (drops do cerco).
- **Classificação:** `pontos = insígnias × 5 + membros da guilda + nível do líder ÷ 4`. As 3 maiores viram atacantes, junto com as aliadas delas.
- **Dona do castelo:** ela não se inscreve. Ela e as aliadas são sempre as defensoras.
- **Castelo sem dono:** no primeiro cerco, todas as atacantes lutam entre si. Quem selar fica com o castelo.
- **Fim da dona:** uma guilda que se dissolve perde o castelo.
- **Lotação (decidido em 2026-11-29):** cada aliança no cerco leva no máximo **25 heróis**. Com a defensora e 3 atacantes,
  são no máximo 100. Só eles entram na Fortaleza durante a batalha. Fora da lista, o herói não entra, mesmo sendo da aliança.
- **Listas de 25 (3ª revisão cruzada, 2026-11-29):** o líder da guilda principal de cada aliança, atacante ou dona, marca e muda os 25 com o
  Capitão da Fortaleza de quinta 12:00 até sábado 20:59, já com as travas ligadas. Um herói só pode estar numa lista;
  o servidor recusa o segundo. Sem lista marcada, entram os 25 membros online de maior nível da aliança às 21:00.
  A lista fica travada a partir das 21:00.
- **Quem sela (3ª revisão cruzada, 2026-11-29):** na lista, o líder marca até 2 seladores, ele e um oficial da guilda principal. Se o líder
  não estiver na instância, o oficial marcado pode selar. Sem nenhum dos dois, a aliança luta mas não sela.
- **Duas formas do mapa 5 (3ª revisão cruzada, 2026-11-29):**
  - **Fora da batalha:** a Fortaleza é um mapa comum, que existe em cada canal, como os outros mapas. Só a dona e as
    aliadas entram, pelo portal do Vale do canal em que estão. As estruturas ficam paradas e não podem ser atacadas.
  - **Na batalha (sábado 21:00 a 21:10):** a batalha acontece numa instância única, separada dos canais, com vaga só para
    os até 100 das listas. Ela tem limite próprio de 100; o herói mantém a vaga guardada no canal de origem
    (`maps-and-events.md` §3.4). O portal do Vale de qualquer canal leva à instância.
  - As regras de entrada, saída, volta e login ficam em `maps-and-events.md` §3.4 (dono das regras de viagem).

### 3.3 Mapa: Fortaleza de Cinzarrubra

Mapa novo (id 5, sugestão 200 × 200 m), com o acesso por um portal no Vale que só abre para os participantes na hora da
batalha e para a dona e as aliadas fora dela.

| Estrutura | Quantidade | Função |
|---|---|---|
| Portões | 3 (externo, do meio e interno), em sequência | quebrar um abre a passagem para a camada seguinte |
| Estátuas guardiãs | 4, no pátio | enquanto houver estátua em pé, o escudo da Torre do Selo fica ligado |
| Torres de guarda | 4, nas muralhas | atacam invasores por perto; podem ser destruídas |
| Torre do Selo | 1, no centro | no topo fica o pedestal do selo e dois pedestais laterais |
| Armas de cerco | 2 do lado defensor e 2 por aliança atacante, fixas | o jogador escolhe um ponto e dispara; dano em área |
| Pontos de renascer | 1 do lado defensor dentro da muralha; 1 por aliança atacante fora, em pontos separados | ver §3.6 |

Valores das estruturas (MU, ajustar após playtest):

| Estrutura | Base | Melhoria 1 | Melhoria 2 | Melhoria 3 |
|---|---|---|---|---|
| Portão: vida / defesa | 500 000 / 100 | 800 000 / 180 | 1 500 000 / 300 | 3 000 000 / 520 |
| Estátua: vida / defesa | 400 000 / 80 | 750 000 / 180 | 1 300 000 / 340 | 2 500 000 / 550 |
| Estátua: recuperação de vida | 0% | 1% | 2% | 3% |

- **Combate contra estruturas:** portões, estátuas e torres são alvos sem esquiva. A taxa de defesa é igual à defesa da
  tabela, e as regras de PvM de `combat-and-skills.md` §3.1 valem. A recuperação da estátua é % da vida máxima por segundo.
- **Recuperação da estátua (3ª revisão cruzada, 2026-11-29):** a estátua recupera vida enquanto não houver nenhum herói de lado atacante a até
  15 m dela, contando ataque à distância. Assim os defensores precisam limpar o pátio para ela se curar, e um golpe
  de longe não basta para travar a cura. **Estátua destruída não se cura nem volta** até a inversão ou o fim da
  batalha (4ª revisão cruzada, 2026-11-29). Atacante morto não conta para o raio.
- **Meta do playtest (3ª revisão cruzada, 2026-11-29; a vida é ajustada no playtest):** sem defensores, 25 atacantes bem equipados levam cerca de
  **5 minutos** contra o castelo na **melhoria 3**: cerca de 1 minuto por portão (3 portões em sequência) e cerca de
  1 minuto e meio para as 4 estátuas, mais os 30 s do selo. Sobram uns 5 minutos para a luta contra a defesa.
  O alvo de dano é o mesmo grupo nas duas metas: a vida de portões e estátuas é ajustada até as duas baterem.
- **Torres de guarda e armas de cerco:** vida, defesa e dano ficam para o playtest, na mesma meta. Até lá, as torres
  usam a vida e a defesa da estátua base.

- **Melhorias:** só o dono, só na preparação, com o Capitão da Fortaleza. Custam a joia nova Runa da Muralha e ouro:
  - vida do portão: 2/3/4 runas + 1 000 000;
  - defesa do portão: 2/3/4 runas + 3 000 000;
  - estátua: 3/5/7 runas + 1 000 000 (vida) ou + 3 000 000 (defesa).
- **Durante a batalha:** não há melhoria nem conserto.
- **Depois da batalha:** as estruturas voltam ao nível comprado, com vida cheia.

### 3.4 Lados e marcação

- **Ícones (3ª revisão cruzada, 2026-11-29):** o lado defensor leva o escudo azul. Cada aliança atacante leva a espada numa cor própria
  (vermelha, âmbar e violeta, na ordem da classificação). Os líderes levam a coroa na cor do lado. As cores seguem a
  paleta da art bible e não usam as cores do refino.
- **Lado = aliança (decidido por Alex Lima em 2026-11-29, 2ª revisão cruzada):** cada aliança é um lado. A dona e as aliadas dela formam o lado defensor. Cada aliança
  atacante é um lado atacante separado. Com 3 alianças atacantes, há 4 lados, e os atacantes também podem se atacar.
  No primeiro cerco, sem dono, cada aliança inscrita é um lado.
- **Alianças:** as aliadas entram no lado da guilda principal automaticamente.
- **Atacar:** durante a batalha, no mapa da Fortaleza, ataca-se qualquer outro lado sem tecla extra.
- **Próprio lado (decidido em 2026-11-29):** ninguém ataca o próprio lado, nem com Ctrl. A mesma guilda e as guildas
  aliadas ficam protegidas em qualquer mapa, inclusive no cerco. A regra única de permissão de ataque está em
  `party-and-pk.md` §3.4.
- **Dano em área:** a skill em área só atinge quem passa na checagem de ataque, alvo por alvo (`combat-and-skills.md`).
  Contra outro lado, o dano em área é reduzido em 60% (MU). O próprio lado nunca leva dano.
- **Neutros:** como a Fortaleza só aceita os 25 inscritos de cada aliança durante a batalha, não há neutros lá dentro.

### 3.5 Selo e vitória

1. As 4 estátuas caem, e o escudo da Torre do Selo desliga. Enquanto o escudo está ligado, só defensores passam.
2. **O selo só começa com o escudo desligado** (3ª revisão cruzada, 2026-11-29). O líder da **guilda principal** de uma aliança atacante sobe ao
   topo e começa o selo no pedestal central. Líderes
   das guildas aliadas não selam (decidido por Alex Lima em 2026-11-29, 2ª revisão cruzada).
3. **Um selo por vez** (4ª revisão cruzada, 2026-11-29): quem começa ocupa o pedestal central, e ninguém mais pode começar outro selo até ele
   concluir ou falhar. Os pedestais laterais só contam para o lado de quem está selando.
   O selo leva 30 s. Durante todo esse tempo, dois membros do mesmo lado precisam estar nos dois pedestais laterais.
4. O selo falha se o **selador** (o líder ou o oficial marcado) morrer, desconectar, se mexer, for teleportado ou usar
   qualquer viagem, ou se um pedestal lateral ficar vazio. A falha libera o pedestal central na hora, e o selo recomeça
   do zero. Dois pedidos de selo no mesmo tick: vale o primeiro que o servidor processa (5ª revisão cruzada).
5. **Selo concluído:** a guilda do líder vira a dona provisória. Os lados se **invertem**: ela e as aliadas viram o lado
   defensor, e a aliança da dona anterior vira um lado atacante. As outras alianças atacantes continuam atacantes. As estátuas voltam com vida cheia e o escudo religa. A batalha continua.
   Na inversão:
   - os pontos de renascer trocam de dono;
   - quem não é do novo lado defensor e está dentro da área do escudo vai para o ponto de renascer do próprio lado (3ª revisão cruzada, 2026-11-29);
   - o selo da nova dona só pode ser desfeito por outro selo, que de novo exige as 4 estátuas no chão;
   - os portões ficam como estão (quebrado continua quebrado);
   - a Pedra da Vida da nova defensora some, e as Pedras das atacantes continuam;
   - as melhorias não mudam até o fim da batalha. O cofre nunca muda de mãos.
6. **Fim:** às 21:10, a guilda com o selo é a Senhora da Fortaleza até o próximo cerco. Se ninguém selou, a dona antiga continua.
   No mesmo tick, o servidor processa primeiro o selo e depois o fim do tempo. Um selo que conclui no tick das 21:10:00 vale.
   A nova dona recebe os níveis de melhoria do castelo. **O cofre é da guilda** (decidido por Alex Lima em 2026-11-29, 2ª revisão cruzada): cada guilda fica com o seu,
   e a dona anterior não perde o ouro que juntou.
7. **Anúncio:** sai para o servidor inteiro a cada selo e no fim.

### 3.6 Morte, renascer e PK

- **Renascer:** quem morre na batalha renasce no ponto do seu lado (cada aliança atacante tem o seu), não na vila.
- **Pedra da Vida:** item de forja feito com 5 Runas da Aurora, 5 Runas do Eclipse, 1 Runa da Muralha, 1 Cristal do Vórtice e 5 000 000 de ouro.
  - Só o líder atacante ou um oficial da guilda dele coloca a pedra (o "vice" do MU é o oficial). Ela leva 60 s para firmar.
  - A receita fica em `items-and-forge.md` §3.4.
  - Firmada, vira ponto de renascer do lado dele e recupera vida, mana e vigor de quem está a até 3 m em intervalos fixos.
  - Qualquer outro lado pode destruir a pedra.
- **PK:** matar alguém de outro lado (qualquer outra aliança no cerco) não dá PK, e o PK não perde item na Fortaleza
  durante a batalha (`party-and-pk.md` §3.5).
- **Guerra por abates:** abates na Fortaleza durante o cerco não contam pontos numa guerra por abates entre as mesmas guildas.
- **Viagem:** `/warp` não funciona para a Fortaleza durante a batalha. Fora dela, a dona e as aliadas entram pelo portal
  do Vale. As regras de viagem ficam em `maps-and-events.md` §3.4.
- **Virada das 21:00 e das 21:10 (4ª revisão cruzada, 2026-11-29):** às 21:00, a Fortaleza comum se esvazia em todos os canais: todos vão para a
  Fonte de Brasas do mesmo canal, inscritos ou não, e ela fica fechada até 21:10. Os inscritos entram na batalha só
  pelo portal do Vale.
  Às 21:10, todos os participantes saem da instância. A nova dona e as aliadas vão para a Fortaleza comum do canal de
  origem; os outros vão para a vila do canal de origem. Para qual canal cada um volta está em `maps-and-events.md` §3.4 (3ª revisão cruzada, 2026-11-29).

### 3.7 Prêmio do Senhor da Fortaleza

- **Imposto:** o Senhor escolhe o imposto da loja da Tália e da forja do Bram, de 0% a 10% (sugestão Kezor; o MU não fixa o teto no guia).
  - O imposto cai no cofre da guilda (`guilds-and-war.md` §3.7).
  - Quem paga é gravado antes de o imposto chegar ao cofre. Se o servidor cair entre as duas gravações, o imposto some (dreno);
    ele nunca volta ao herói ficando também no cofre.
  - Ele só pode ser mudado de 2 h depois do cerco até o próximo.
  - Durante a batalha, não há imposto.
  - Quando o castelo troca de dona, o imposto da nova dona começa em **0%**; ela não herda a taxa da anterior (decidido por Alex Lima em 2026-11-29).
- **Saque:** só o líder saca do cofre, até 50 000 000 por saque (MU). As melhorias de portões e estátuas saem do cofre.
- **Isentos de imposto:** baú (Ilsa), guilda (Hadrik) e o Capitão da Fortaleza.
- **Visual:** título "Senhor da Fortaleza" no nome do líder e um estandarte da guilda na praça da vila (pilar 3 da art bible).

### 3.8 Relação com a guerra de guildas atual

A guerra por abates de 10 minutos (`guilds-and-war.md` §3.3) continua como um modo separado, como no MU, que tem a guerra
de guildas por pontos e o Cerco. Decidido por Alex Lima em 2026-11-29.

### 3.9 Aliança de guildas

Movida para `guilds-and-war.md` §3.6.

## Formulas

| Fórmula | Expressão |
|---|---|
| Classificação da inscrição | `insígnias × 5 + membros + nível do líder ÷ 4` |
| Selo | 30 s contínuos com o selador vivo, parado no pedestal, e 2 membros do lado dele nos pedestais laterais; um selo por vez |
| Dano em área em outro lado | `dano × 0,4` (o próprio lado nunca é atingido) |
| Imposto | `preço × (1 + taxa)`, com `taxa` entre 0 e 0,10; a diferença vai para o cofre |
| Recuperação da estátua | `% da vida máxima` por segundo (0–3%), só sem atacante a até 15 m |

## Edge Cases

- **Troca, loja e item largado na batalha:** recusados (sugestão Kezor, 2026-12-02). Na batalha o herói é convidado do World 0 e só grava ao sair, na Fonte de Brasas; um item passado a outro herói ficaria gravado com quem saiu antes, e uma queda do World 0 devolveria o primeiro com ele também. Pegar o que os monstros deixam continua valendo. Teste: `SiegeTransitTests.HeroInTheBattle_CannotDropTradeOrSell_BecauseGuestsAreOnlySavedWhenTheyLeave`.
- **Selador desconecta no selo:** conta como morte, o selo falha e o pedestal central é liberado.
- **Líder sai ou guilda se dissolve na semana do cerco:** não acontece. As travas de §3.1 bloqueiam sair, expulsar,
  dissolver e mudar de aliança de quinta 12:00 até sábado 21:10.
- **Líder da guilda principal offline na batalha:** o oficial marcado como selador pode selar (§3.2). Sem nenhum dos
  dois, a aliança luta, mas não sela.
- **Fora da semana do cerco:** se o líder da dona sai, a guilda continua com o castelo e um oficial assume
  (`guilds-and-war.md` §3.2). Se a dona se dissolve, o castelo fica sem dono até o próximo cerco.
- **Só uma guilda inscrita:** ela ataca sozinha a dona. Sem inscritas e sem dono, o cerco não acontece.
- **Servidor reinicia na batalha:** a batalha é cancelada, e o dono antigo continua. Fica registrado no log.
- **Herói em dois lados:** impossível. As listas só são marcadas com as travas ligadas, e um herói só pode estar numa lista.
- **Grupo com heróis de lados diferentes:** dentro da Fortaleza, durante a batalha, o grupo não protege. A checagem
  de grupo de `party-and-pk.md` §3.4 é ignorada lá, e só a de guilda e aliança vale. O grupo também não divide experiência lá.
  Buffs de grupo só atingem membros do mesmo lado (3ª revisão cruzada, 2026-11-29).
- **Selo nos últimos segundos:** o selo só conta concluído. Um selo a 29 s quando o tempo acaba não vale.
- **Lotação:** 25 por aliança, no máximo 100, na instância da batalha, com limite próprio; a vaga no canal de origem fica guardada.
- **Invasão no mesmo horário:** a Invasão das 21:00 de sábado não acontece (`maps-and-events.md` §3.9).
- **Pedestal com aliado de outra guilda:** vale, desde que seja do mesmo lado (aliança).

## Dependencies

| Sistema | Direção | Interface |
|---|---|---|
| Guildas e guerra (18) | este depende | guilda, cargos, aliança (`guilds-and-war.md` §3.6), cofre (§3.7), travas da semana |
| Grupo e PK (15, 16) | este depende | regra de PK suspensa entre lados |
| Mapas e eventos (13, 14) | este depende | mapa 5 por canal e instância da batalha, regras de viagem (§3.4), horários fixos, portal com acesso controlado |
| Monstros e drops (11, 12) | este depende | drop da Insígnia e da Runa da Muralha |
| Runas e Forja (6) | este depende | receita da Pedra da Vida |
| Combate e skills (2) | este depende | dano em estruturas, dano em área por alvo |
| Aliança e cofre (30) | este depende | lado = aliança; cofre da guilda (`guilds-and-war.md` §3.6–3.7) |
| Contas, servidores e canais (20) | este depende | instância da batalha e canal de origem (ADR na Technical Setup) |
| Protocolo e snapshot (22) | este depende | snapshot da instância, ícones e cores de lado (ADR) |
| Economia social (17) | este fornece | imposto na loja e na forja |
| HUD (23) | depende deste | ícones de lado, barra do selo, placar e tempo |
| Persistência (21) | depende deste | dono, níveis das estruturas, cofre e imposto salvos |

## Tuning Knobs

| Parâmetro | Valor | Origem |
|---|---|---|
| Duração da batalha | 10 min | Alex Lima (MU: 2 h) |
| Heróis por aliança no cerco | 25 | Kezor (decidido: até 100 na instância da batalha) |
| Horário da batalha | sábado 21:00 | MU (horário do servidor) |
| Nível do líder para inscrever | 200 | MU |
| Membros mínimos | 20 | MU |
| Guildas atacantes | 3 + aliadas | MU |
| Tempo do selo | 30 s | MU |
| Pedestais laterais | 2 | MU |
| Vida e defesa de portões e estátuas | tabela §3.3, ajustar no playtest para caber em 10 min | MU (decidido) |
| Firmar a Pedra da Vida | 60 s | MU |
| Raio de cura da Pedra | 3 m | MU (3 casas) |
| Teto do imposto | 10% | Kezor (proposta) |
| Saque máximo | 50 000 000 | MU |
| Drop da Insígnia | 3‰, monstros 80+ (dono: `monsters-and-drops.md` §3.1) | Kezor (proposta) |

## Acceptance Criteria

- [x] Só uma aliança com líder 200+, 20 membros e uma aliada consegue se inscrever, e só na janela de inscrição. (`SiegeRegistrationTests.Register_OnlyTheAllianceLeaderWithLevelAndMembers_DuringRegistration`)
- [x] As 3 maiores pela fórmula viram atacantes, e o anúncio sai na quinta às 12:00. (`Announcement_OnThursdayNoon_PicksTheTopThree_SavesTheWeek_AndTellsBothChannels`)
- [x] Na batalha, o escudo da Torre só desliga com as 4 estátuas destruídas. (`SiegeBattleTests.Seal_NeedsShieldDownAndBothSidePedestals_ThenInvertsTheSides`)
- [x] O selo conclui em 30 s com dois pedestais ocupados e falha se o líder morrer ou um pedestal esvaziar. (`SiegeBattleTests.Seal_FailsWhenTheSealerMoves_APedestalEmpties_OrTheSealerFalls, TimeUp_SealOfTheLastTickCounts_TwentyNineSecondsDoesNot`)
- [x] O selo concluído inverte os lados e restaura as estátuas. (`SiegeBattleTests.Seal_NeedsShieldDownAndBothSidePedestals_ThenInvertsTheSides`)
- [x] Às 21:10, a guilda com o selo vira dona e o servidor anuncia. (`Result_GivesTheCastleToTheSealer_WithTaxZero_AndKeepsTheLevels`)
- [x] Matar alguém de outro lado na Fortaleza durante a batalha não dá PK; o mesmo abate fora da Fortaleza dá. (`SiegeBattleTests.Sides_AreAlliances_NoFriendlyFire_AreaScaled_NoPkNoWar`)
- [x] Ninguém atinge o próprio lado, nem com skill em área. (`SiegeBattleTests.Sides_AreAlliances_NoFriendlyFire_AreaScaled_NoPkNoWar`)
- [x] Sair, expulsar, dissolver e mudar de aliança são recusados de quinta 12:00 até sábado 21:10. (`GuildSiegeLockTests`)
- [x] A estátua não recupera vida com herói atacante a até 15 m, e estátua destruída não volta até a inversão. (`Statue_RegensWithoutAttackerIn15m_AndStaysDownWhenDestroyed`)
- [x] Com um selo em andamento, nenhum outro selo começa. (`SiegeBattleTests ("um selo por vez")`)
- [x] Às 21:00, a Fortaleza comum de todos os canais fica vazia e fechada até 21:10. (`At2100_TheCommonFortressIsEvacuatedToTheEmberFont`)
- [x] O selo não começa com o escudo ligado; na inversão, atacantes dentro do escudo vão para o próprio ponto de renascer. (`SiegeBattleTests.Seal_NeedsShieldDownAndBothSidePedestals_ThenInvertsTheSides`)
- [x] Às 21:10, cada herói volta para a vaga guardada no canal de origem; quem volta depois das 21:15 com o canal cheio vai para o canal com mais vagas. Testes: `SiegeTransitTests.HeroInTheBattle_KeepsHisSlotOnTheOriginChannel_AndANewLoginGoesToTheChannelWithMostRoom`, `DroppedFromTheBattle_SlotIsHeldUntil2115_AndHeComesBackToHisChannel`, `DroppedFromTheBattle_ComingBackAfter2115_WithTheChannelFull_GoesToTheChannelWithMostRoom` e `ChannelBoardTests` (2026-12-02).
- [x] O imposto aparece no preço da loja e da forja e vai para o cofre do dono. (`ShopPurchase_PaysTheTaxOnTop_AndItGoesToTheOwnerVault, Forge_PaysTheTaxOnTheRecipeCost`)
- [x] O estado do castelo sobrevive ao reinício do servidor. (`SiegeStateTests.Attach_LoadsTheCastleAndEveryChannelGetsPhaseAndCastle`)
- [ ] O cerco cabe no orçamento com 100 jogadores no mapa (teste de carga): no cliente, 16,6 ms por quadro no PC de referência (ADR-0007, Decisão 8); no servidor, o tick de 33 ms do `World` 0 (ADR-0014, Decisão 2). Parte do servidor coberta por `SiegeLoadTests.SiegeWith100Heroes_TickAndBandwidthStayInBudget` (p99 do tick e banda); falta a medição do cliente no Unity.

## Open Questions and Follow-Up Work

Respondidas por Alex Lima em 2026-11-29:
1. ~~10 minutos cabem?~~ A batalha fica em 10 minutos. A vida de portões e estátuas é ajustada no playtest até a batalha caber.
2. ~~Guerra por abates continua?~~ Sim. O MU tem a guerra de guildas por pontos separada do Cerco, então os dois modos ficam.
3. ~~Aliança de guildas?~~ Aprovada (§3.9).
4. **Mapa e arte:** ~~concepção na art bible~~ feita em 2026-12-02 (art bible §4 e §6, grupo `fortaleza_cinzarrubra` e ambiente `fortaleza` na paleta; cena e estruturas vestidas). Falta só aprovar o layout no editor com Alex (`/team-level`) e a captura.
5. **Ordem de implementação sugerida:** aliança → mapa e estruturas → selo e inversão → ciclo semanal → imposto e cofre.

## Version History

| Date | Author | Changes |
|------|--------|---------|
| 2026-11-29 | Claude | Primeira versão, adaptada do guia oficial do Castle Siege |
| 2026-11-29 | Claude | Decisões: vida ajustada no playtest, alianças aprovadas, guerra por abates continua |
| 2026-11-29 | Claude | Revisão cruzada: sem ataque ao próprio lado, 25 por aliança, inversão e fim definidos, vice = oficial |
| 2026-11-29 | Claude | 2ª revisão: lado = aliança, sem dano 0,2, cofre da guilda, instância própria e listas, estátua só se cura fora de combate, travas da semana |
| 2026-11-29 | Claude | 3ª revisão: mapa 5 comum por canal e instância só na batalha, selo exige escudo desligado, meta de 5 min, cura sem atacante a 15 m, listas com travas, seladores, cores por lado |
| 2026-11-29 | Claude | 4ª revisão: um selo por vez, Fortaleza comum esvazia e fecha às 21:00, estátua destruída não se cura, vaga guardada |
