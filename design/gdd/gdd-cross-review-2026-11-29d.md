## Cross-GDD Review Report — 4ª rodada

Data: 2026-11-29 (depois das correções da 3ª rodada; base: `gdd-cross-review-2026-11-29c.md`)
GDDs revisados: 10 de 10 presentes
Não lidos: nenhum
Foco: completo (consistência, design como um todo e cenários)
Registro de entidades: não existe. Rodar `/consistency-check` depois para criar.

---

### Verdict: FAIL

Consistência: 0 bloqueios. Design: 0 bloqueios. Cenários: 2 bloqueios, os dois pequenos e no cerco.
Os bloqueios da 3ª rodada: N2 (selo em ping-pong) resolvido; N1 (topologia da instância) parcial, e o resto dele virou o S4-B2.

### Bloqueios

| # | Bloqueio | GDDs | Recomendação |
|---|---|---|---|
| S4-B1 | Dois selos ao mesmo tempo: os pedestais não são exclusivos, e dois selos que concluem no mesmo tick dão duas donas provisórias | castle-siege | Um selo por vez: o pedestal central fica ocupado por quem começou; os laterais contam só para o lado de quem está selando |
| S4-B2 | Virada das 21:00 indefinida para quem está na lista e já espera na Fortaleza comum de um canal; não diz se o mapa comum fecha na batalha | castle-siege, maps-and-events | Às 21:00, o mapa comum se esvazia em todos os canais (todos para a Fonte do mesmo canal) e fica fechado até 21:10; a entrada na batalha é só pelo portal |

### Avisos principais

- **S4-W1 (alta):** lida ao pé da letra, a estátua destruída também se cura e religa o escudo no meio do selo. Uma frase resolve: estátua destruída não se cura.
- **D4-W1 (alta):** com o escudo exigido e as estátuas voltando cheias na inversão, um selo depois de ~21:07:30 é final. Esperar e selar tarde é a melhor jogada. Medir no playtest e criar um botão para a vida das estátuas depois da inversão.
- **D4-W2:** cura de 3%/s enche a estátua em ~33 s; raio e taxa fora dos Tuning Knobs; não diz se atacante morto conta.
- **C4-W2, S4-W3:** "não ocupa vaga de canal" e "guarda uma vaga até 21:15" se contradizem; com a vaga guardada, o caminho "canal com mais vagas" não acontece.
- **C4-W3, S4-W4:** seladores só na §3.2; §3.5, fórmula, Summary e critérios ainda dizem "líder"; o oficial só sela se o líder "não estiver na instância", o que incentiva o líder a sair.
- **D4-W3:** a lista automática por "maior nível online" ignora renascimentos. Recomendado: usar a pontuação do ranking.
- **C4-W5:** as cores dos lados (violeta, âmbar, vermelho, azul) colidem com cores já usadas na art bible (refino +13, interface, PK, grupo).
- **C4-W4:** "membros novos não entram na lista" precisa da data de entrada na guilda, que não é guardada.
- **C4-W6:** o sistema 20 (canais) não tem GDD e não está nas dependências do cerco e dos mapas.
- Pendências antigas seguem abertas: inflação de ouro, carga de atenção, Ascensão quase inalcançável, tabelas de dependência, chances de drop repetidas, game-concept sem o cerco.

### GDDs marcados para revisão

| GDD | Motivo | Tipo | Prioridade |
|---|---|---|---|
| castle-siege.md | S4-B1, S4-B2, cura da estátua, seladores, cores | Cenário e consistência | Bloqueio |
| maps-and-events.md | S4-B2 (virada das 21:00), vaga guardada | Consistência | Bloqueio |
| systems-index.md | Dependências do cerco (20, 22) | Consistência | Aviso |
| game-concept.md | Não registra o cerco | Design | Aviso |
| social-economy.md, progression.md, items-and-forge.md, combat-and-skills.md, monsters-and-drops.md, guilds-and-war.md | Pendências antigas | Design e consistência | Aviso |

---

Detalhes completos: Parte A (consistência) e Parte B (design e cenários).

---

# Parte A


Data: 2026-11-29
Base: o texto atual dos 10 GDDs de sistema, `game-concept.md`, `systems-index.md` e, para as cores, `design/art/art-bible.md`.
Linha de base: `gdd-cross-review-2026-11-29c.md` (3ª rodada): N1, N2 e Parte A (C3-*).
Não existe registro de entidades. Nenhum arquivo foi editado. Os números de linha são os do `Read` (`cat -n`).

Pelas datas dos arquivos, só `castle-siege.md`, `maps-and-events.md` e `party-and-pk.md` mudaram depois da 3ª rodada
(17:52). `classes-and-attributes`, `combat-and-skills`, `items-and-forge`, `monsters-and-drops`, `social-economy`,
`progression`, `guilds-and-war`, `game-concept` e `systems-index` não mudaram. Por isso, todo achado anterior que só
dependia deles continua com o mesmo status.

**Resumo:** 0 bloqueios, 6 avisos novos e 8 infos novas.
- N1 e N2: **RESOLVIDOS**. Restam avisos de borda: a virada das 21:00 no mapa comum, a vaga reservada que contradiz
  "não ocupa vaga", e o sistema 20 sem GDD.
- Parte A da 3ª rodada (C3-B1, C3-W1 a W6): 4 RESOLVIDOS (C3-B1, C3-W2 no papel, C3-W4, C3-W5), 2 PARCIAIS (C3-W1, C3-W3) e 1 AINDA ABERTO (C3-W6).
  C3-W2 está resolvido no "quantos lados", mas abriu um aviso novo nas cores (C4-W5).
- Infos C3-I1 a C3-I8: todas AINDA ABERTAS. A C3-I1 piorou, porque agora a justificativa contradiz a regra de vaga.
- O que mais aparece de novo: os **seladores** não chegaram ao resto do texto do selo, e a reserva automática da lista
  não marca selador nenhum (C4-W3).

---

## Status dos achados anteriores

### Bloqueios da 3ª rodada

| # | Tema | Status | Evidência agora |
|---|---|---|---|
| N1 / C3-B1 | Topologia da instância da Fortaleza | **RESOLVIDO** (com os avisos C4-W1, C4-W2 e C4-W6) | `castle-siege.md` §3.2 (l. 76–81): "**Duas formas do mapa 5** [...] **Fora da batalha:** a Fortaleza é um mapa comum, que existe em cada canal [...] **Na batalha (sábado 21:00 a 21:10):** a batalha acontece numa instância única, separada dos canais, com vaga só para os até 100 das listas [...] As regras de entrada, saída, volta e login ficam em `maps-and-events.md` §3.4". O dono das regras tem o bloco: `maps-and-events.md` §3.4 (l. 103–115), com o canal de origem ("guarda o canal de origem e uma vaga nele até 21:15"), a saída às 21:10, o login ("quem entra no jogo salvo no mapa 5 sem acesso naquela hora [...] aparece na Fonte de Brasas") e o reinício ("a instância some, a batalha é cancelada"). A §3.6 do cerco (l. 177–179) e a §3.9 de mapas (l. 205–208) batem com isso. Os 3 pontos do C3-B1 (capacidade e ciclo de vida, troca de canal, reinício) têm regra. Sobram a virada das 21:00 dentro do mapa comum (C4-W1), a frase "não ocupa vaga" contra a vaga guardada (C4-W2) e a falta do sistema 20 nas dependências (C4-W6). |
| N2 | Selo em ping-pong | **RESOLVIDO** | `castle-siege.md` §3.5 item 2 (l. 144): "**O selo só começa com o escudo desligado**". Item 5 (l. 153): "quem não é do novo lado defensor e está dentro da área do escudo vai para o ponto de renascer do próprio lado". Acceptance (l. 274): "O selo não começa com o escudo ligado; na inversão, atacantes dentro do escudo vão para o próprio ponto de renascer". A dona anterior, que vira atacante na inversão, sai do topo e precisa quebrar as 4 estátuas de novo (l. 154: "o selo da nova dona só pode ser desfeito por outro selo, que de novo exige as 4 estátuas no chão"). A "área do escudo" não tem tamanho escrito (C4-I6). |

### Avisos da 3ª rodada

| # | Tema | Status | Evidência agora |
|---|---|---|---|
| C3-W1 | Grupo na Fortaleza e buffs de grupo entre lados | **PARCIAL** (resta só texto, ver C4-I3) | Corrigido no dono da regra: `party-and-pk.md` §3.4 passo 5 (l. 94–95): "Além da exceção de grupo do passo 3, o cerco só tira o PK do abate (§3.5). Dentro da Fortaleza durante a batalha, buffs de grupo só atingem membros do mesmo lado." A frase "O cerco não abre exceção nenhuma" sumiu. O espelho está em `castle-siege.md` Edge Cases (l. 222–224): "Buffs de grupo só atingem membros do mesmo lado". Resta: a tabela da §3.2 de `party-and-pk.md` (l. 58–59) continua sem exceção ("Buffs de grupo \| [...] membros vivos no mesmo mapa"; "Proteção \| membros não podem atacar uns aos outros"). A regra "o grupo também não divide experiência lá" (`castle-siege.md` l. 223) continua só no cerco, e não na §3.3 de grupo. |
| C3-W2 | Marcação visual e armas que supõem dois lados | **RESOLVIDO** no número de lados (abre o C4-W5) | `castle-siege.md` §3.4 (l. 126–128): "o lado defensor leva o escudo azul. Cada aliança atacante leva a espada numa cor própria (vermelha, âmbar e violeta, na ordem da classificação)". §3.3 (l. 94): "Armas de cerco \| 2 do lado defensor e 2 por aliança atacante, fixas". As cores escolhidas batem com cores que a art bible já reserva (C4-W5). Na inversão, o texto não diz que cor e que armas a dona anterior recebe (C4-I6). |
| C3-W3 | Listas de 25 sem trava de segunda a quinta | **PARCIAL** | Resolvidos os casos 1, 2 e 4: `castle-siege.md` §3.2 (l. 70–73): "marca e muda os 25 com o Capitão da Fortaleza de quinta 12:00 até sábado 20:59, já com as travas ligadas. Um herói só pode estar numa lista; o servidor recusa o segundo". Edge Cases (l. 221): "As listas só são marcadas com as travas ligadas, e um herói só pode estar numa lista". Ainda aberto, o caso 3: uma guilda aliada ainda pode sair da aliança inscrita entre segunda e quinta 12:00 (as travas começam na quinta, l. 54), e o texto não diz se o requisito "pelo menos uma guilda aliada" (l. 60) e os "membros" da classificação (l. 64) são conferidos de novo no anúncio. O novo texto das listas também abre o C4-W4. |
| C3-W4 | Reserva da lista por "ordem de entrada na guilda" | **RESOLVIDO** (com o aviso novo C4-W4) | `castle-siege.md` §3.2 (l. 72): "Sem lista marcada, entram os 25 membros online de maior nível da aliança às 21:00". A "ordem de entrada" sumiu do cerco. Porém a l. 56 ("Convidar membros novos continua livre, mas eles não entram na lista de 25") pede de novo um dado de entrada que `guilds-and-war.md` não guarda (C4-W4). |
| C3-W5 | Meta do playtest inconsistente | **RESOLVIDO** no texto (resíduo na C4-I2) | `castle-siege.md` §3.3 (l. 110–113): "cerca de **5 minutos** [...] cerca de 1 minuto por portão (3 portões em sequência) e cerca de 1 minuto e meio para as 4 estátuas, mais os 30 s do selo. Sobram uns 5 minutos para a luta contra a defesa. O alvo de dano é o mesmo grupo nas duas metas: a vida de portões e estátuas é ajustada até as duas baterem." A soma fecha (3 + 1,5 + 0,5 = 5 min) e há folga para a defesa. A tabela da l. 101–102 ainda não satisfaz a meta, mas o texto agora manda ajustar a vida (C4-I2). |
| C3-W6 | Saque e persistência do cofre repetidos no cerco | **AINDA ABERTO** | `castle-siege.md` §3.7 (l. 187): "Saque: só o líder saca do cofre, até 50 000 000 por saque (MU)"; Tuning (l. 259): "Saque máximo \| 50 000 000 \| MU"; Dependencies (l. 241): "Persistência (21) \| depende deste \| dono, níveis das estruturas, cofre e imposto salvos". Do outro lado: `guilds-and-war.md` §3.7 (l. 134) e Tuning (l. 182). Nada mudou. |

### Infos da 3ª rodada

| # | Status | Evidência agora |
|---|---|---|
| C3-I1 | **AINDA ABERTO** (piorou, ver C4-W2) | `castle-siege.md` Tuning (l. 248): "Heróis por aliança no cerco \| 25 \| Kezor (decidido: cabe no canal de 100)". Contradiz a l. 80 ("Ela não ocupa vaga de nenhum canal") e a l. 226 ("na instância da batalha, que não ocupa vagas dos canais"). |
| C3-I2 | **AINDA ABERTO** | `guilds-and-war.md` §3.2 (l. 59): "`DISBAND` [...] apaga a guilda e o arquivo dela". O texto ainda não diz o que acontece com o ouro do cofre. |
| C3-I3 | **AINDA ABERTO** | `castle-siege.md` §3.1 (l. 54–55) e `guilds-and-war.md` §3.6 (l. 125–126) não mudaram. Uma guilda de fora entrar como 3ª guilda numa aliança travada continua sem regra. |
| C3-I4 | **AINDA ABERTO** | `guilds-and-war.md` §3.2 (l. 64): só o líder é impedido de apagar o personagem. Um membro numa lista de 25 pode apagar o personagem na semana do cerco. |
| C3-I5 | **AINDA ABERTO** (agora pesa mais, ver C4-W3) | `castle-siege.md` §3.6 (l. 168): "Só o líder atacante ou um oficial da guilda dele coloca a pedra". |
| C3-I6 | **AINDA ABERTO** | `castle-siege.md` Open Questions item 3 (l. 286): "Aprovada (§3.9)", e a §3.9 (l. 198) diz só "Movida para `guilds-and-war.md` §3.6". |
| C3-I7 | **AINDA ABERTO** | `systems-index.md` l. 39: "Mapas e portais (Vale, Pântano, Cripta, Escarpa)". `game-concept.md` l. 30: "todos do canal dividem o mundo". Nenhum dos dois cita a Fortaleza nem a instância. |
| C3-I8 | **AINDA ABERTO** | `castle-siege.md` (l. 298), `maps-and-events.md` (l. 323) e `party-and-pk.md` (l. 261) registram a 3ª revisão. Os outros GDDs não mudaram, e os achados antigos deles seguem como estavam (tabela abaixo). |

### Achados mais antigos que a 3ª rodada carregou

| # | Status | Evidência agora |
|---|---|---|
| C-W3 (referência §3.5 → §3.7) | **AINDA ABERTO** | `castle-siege.md` §3.6 (l. 172–173): "o PK não perde item na Fortaleza durante a batalha (`party-and-pk.md` §3.5)". A queda de item está em `party-and-pk.md` §3.7 (l. 158). |
| C-W6 (mapa 5 nas tabelas de viagem) | **PARCIAL** | Feito: a saída das 21:10, o login e a instância estão em `maps-and-events.md` §3.4 (l. 103–115). Ainda faltam: a linha Vale → Fortaleza na tabela de portais §3.3 (l. 77–84); o Capitão da Fortaleza na lista de NPCs (l. 62: "NPCs (só no Vale): Mercadora Tália [...] Hadrik"); e a virada das 21:00 (C4-W1). |
| C-W9 (estruturas sem dados) | **PARCIAL** | `castle-siege.md` §3.3 (l. 114–115): "Torres de guarda e armas de cerco: vida, defesa e dano ficam para o playtest". Continuam faltando: se a torre é monstro ou entidade nova, o custo da "recuperação de vida" (l. 103, 0/1/2/3%, sem compra na lista das l. 117–120) e de quem são as torres e as armas na inversão. |
| C-W10, C-W11, C-W15, C-W16 | **AINDA ABERTOS** | Os arquivos dos dois lados não mudaram (ver o cabeçalho). |
| C-W12 (dependências) | **AINDA ABERTO** | `systems-index.md` l. 55, linha 29: "13, 16, 18, 30", sem 15, 20 e 22, que agora pesam por causa da exceção de grupo e da instância (C4-W6). `castle-siege.md` Dependencies (l. 232–241) continua sem as linhas 20 e 22. |
| I-1, I-2, I-5 a I-10 | **AINDA ABERTOS** | Sem mudança de texto. |
| I-3 (16,6 ms contra servidor de 10 Hz) | **AINDA ABERTO** | `castle-siege.md` Acceptance (l. 279): "O cerco cabe no orçamento de 16,6 ms por quadro com 100 jogadores no mapa". Agora existe um processo próprio (a instância), e o critério ainda não diz qual processo é medido. |

---

## Bloqueios

Nenhum. A topologia (N1) e o selo (N2) têm regra escrita e com dono. Os pontos abaixo mudam regras de borda, mas não
mudam a arquitetura: a instância única de vida curta, o mapa comum por canal e a volta ao canal de origem já estão decididos.

---

## Avisos

### C4-W1. A virada das 21:00 não diz o que acontece com quem está na lista e já está na Fortaleza comum (2b, 2c)

- `castle-siege.md` §3.6 (l. 177): "às 21:00, quem está na Fortaleza e não está numa lista de 25 vai para a vila."
  Acceptance (l. 276): "Às 21:00, quem não está numa lista de 25 é levado da Fortaleza para a vila."
- `castle-siege.md` §3.2 (l. 77–80): fora da batalha, a Fortaleza é "um mapa comum, que existe em cada canal". Na
  batalha, a luta é "numa instância única, separada dos canais". "O portal do Vale de qualquer canal leva à instância."
- `maps-and-events.md` §3.4 (l. 102): "**Este GDD é o dono das regras de viagem.**" O bloco da Fortaleza (l. 103–115) tem
  a saída das 21:10, o login e o reinício, mas não tem a virada das 21:00.

**Problema:**
1. Com duas formas do mapa, "quem está na Fortaleza" às 21:00 está na Fortaleza **comum** de algum canal. A regra só
   tira quem está fora da lista. Um defensor da lista que já espera na Fortaleza comum fica num mapa com as estruturas
   "paradas", enquanto a batalha acontece em outro lugar. O texto não diz se ele é levado para a instância.
2. Se ele ficar lá, às 21:10 o castelo pode ter mudado de dona, e ele continua na Fortaleza comum sem acesso. A regra de
   login (l. 111–113) só cobre quem entra no jogo, não quem já está no mapa.
3. Não está escrito se a Fortaleza comum fica vazia e fechada de 21:00 a 21:10, nem para qual "vila" vai quem é tirado
   (a do mesmo canal, por coerência com a l. 179).
4. A regra que mexe com viagem forçada está só no cerco. Pela l. 102 de mapas, ela deveria estar no dono.

**Opções:**
- (a) Às 21:00, todos saem da Fortaleza comum de todos os canais. Quem está na lista vai direto para a instância (com
  o canal de origem guardado). Os outros vão para a Fonte de Brasas do mesmo canal. A Fortaleza comum fica fechada até
  21:10. Às 21:10, quem está numa Fortaleza comum sem acesso vai para a Fonte.
- (b) Às 20:59, todos saem da Fortaleza comum para a Fonte do mesmo canal. Quem está na lista entra pelo portal do Vale às 21:00.
- Em qualquer opção: escrever a regra em `maps-and-events.md` §3.4 e deixar no cerco só a referência.

**Recomendação:** (a). Ela não obriga o defensor a andar até o Vale e voltar, e fecha o caso da troca de dona.

### C4-W2. "Não ocupa vaga de canal" contradiz "guarda uma vaga nele até 21:15" (2b, 2f)

- `castle-siege.md` §3.2 (l. 80): "Ela não ocupa vaga de nenhum canal." Edge Cases (l. 226): "na instância da batalha,
  que não ocupa vagas dos canais."
- `maps-and-events.md` §3.4 (l. 106): "A instância não ocupa vaga de canal." No mesmo bloco (l. 107–108): "ao entrar
  na instância, o servidor guarda o canal de origem **e uma vaga nele até 21:15**. Ao sair, o herói volta ao canal de
  origem. Se não houver vaga, vai para o canal com mais vagas."
- `castle-siege.md` Acceptance (l. 275): "Às 21:10, cada herói volta ao canal de origem, ou ao canal com mais vagas se o
  de origem estiver cheio."
- `castle-siege.md` Tuning (l. 248): "25 \| Kezor (decidido: cabe no canal de 100)" (C3-I1).

**Problema:**
1. Se a vaga fica guardada, cada participante continua ocupando uma vaga do canal de origem durante a batalha. O canal 1
   com 25 heróis na instância só aceita 75 recém-chegados. A frase "não ocupa vaga" diz o contrário. A diferença muda a
   conta de capacidade do sistema 20.
2. Com a vaga guardada até 21:15 e a saída de todos às 21:10, o ramo "se não houver vaga, vai para o canal com mais
   vagas" não acontece na saída normal. O critério de aceite da l. 275 testa um caminho que a reserva impede. Ele só vale
   para quem sai antes (por `/warp VALE`, que a §3.4 não proíbe a partir da Fortaleza) ou para quem reconecta depois das 21:15.
3. O texto não diz para que servem os 5 minutos depois das 21:10 (reconexão?).

**Opções:**
- (a) Trocar as frases por "a instância não cria vaga nova: cada herói mantém a vaga do canal de origem até 21:15" e
  ajustar o critério de aceite para "volta ao canal de origem (vaga guardada); depois de 21:15, ao canal com mais vagas".
  Corrigir a Tuning para "cabe na instância de 100".
- (b) Não guardar a vaga (a instância realmente não ocupa vaga) e manter o ramo "canal com mais vagas" como o caminho comum.

**Recomendação:** (a). Ela é a regra que o texto de mapas já descreve, e o jogador volta para onde estava o grupo dele.

### C4-W3. Os seladores não chegaram ao resto do selo, e a lista automática não tem selador (2b, 2f)

- `castle-siege.md` §3.2 (l. 74–75): "na lista, o líder marca até 2 seladores, ele e um oficial da guilda principal. Se
  o líder não estiver na instância, o oficial marcado pode selar. Sem nenhum dos dois, a aliança luta mas não sela."
- O mesmo arquivo, §3.2 (l. 72): "Sem lista marcada, entram os 25 membros online de maior nível da aliança às 21:00."
- §3.5 item 2 (l. 144–145): "O líder da **guilda principal** de uma aliança atacante sobe ao topo e começa o selo". Item 4
  (l. 148): "O selo falha se o líder morrer". Formulas (l. 205): "30 s contínuos com o líder vivo". Summary (l. 20–21): "o
  líder atacante precisa chegar ao topo". Acceptance (l. 267): "falha se o líder morrer". Nenhum deles cita o oficial.
- Edge Cases (l. 215): "**Líder da guilda principal offline na batalha:** o oficial marcado como selador pode selar".
- §3.6 (l. 168): "Só o líder atacante ou um oficial da guilda dele coloca a pedra" (C3-I5).

**Problema:**
1. A §3.5, a fórmula e os critérios de aceite só falam do líder. Quem implementar pela §3.5 não deixa o oficial selar.
2. A condição muda de um lugar para outro. A §3.2 diz "não estiver na instância", e o Edge Case diz "offline". Um líder
   online em outro canal, ou que ainda não entrou na instância, cai num caso e não no outro.
3. A §3.2 diz "até 2 seladores, ele e um oficial", o que sugere que os dois selam. A frase seguinte só deixa o oficial
   selar sem o líder na instância. Não está claro se o oficial pode selar com o líder vivo dentro da instância.
4. Com a lista automática, ninguém foi marcado como selador. Pela l. 75, "sem nenhum dos dois, a aliança luta mas não
   sela". Uma aliança que esqueceu de marcar a lista não consegue vencer. Isso vale também para a dona: depois da
   inversão, ela vira atacante e precisa selar. A lista automática "por maior nível" pode até deixar o líder de fora.
5. A Pedra da Vida usa "líder atacante ou um oficial da guilda dele", e o selo agora usa "líder da guilda principal" e
   "oficial da guilda principal". O "líder atacante" continua ambíguo.

**Opções:**
- (a) O líder da guilda principal é sempre selador, sem precisar marcar, e entra sempre na lista (também na automática).
  O oficial marcado sela só quando o líder não está na instância. Levar essa frase para a §3.5 item 2 e 4, a fórmula e o Acceptance, e trocar "offline" por "fora da instância" no Edge Case.
- (b) Os dois seladores marcados selam a qualquer hora. Na lista automática, o líder e o oficial de maior nível são os seladores.
- Em qualquer opção: na Pedra, trocar por "o líder da guilda principal ou um oficial da guilda principal", se for essa a intenção.

**Recomendação:** (a). Ela mantém a regra do MU (o líder sela) e não deixa uma aliança sem selo por esquecer a lista.

### C4-W4. "Membros novos não entram na lista" depende de um dado que a guilda não guarda (2c)

- `castle-siege.md` §3.1 (l. 56): "Convidar membros novos continua livre, mas eles não entram na lista de 25."
- `castle-siege.md` §3.2 (l. 72): "Sem lista marcada, entram os 25 membros online de maior nível da aliança às 21:00."
- `guilds-and-war.md` Edge Cases (l. 151): "a ordem do 'primeiro oficial' é a ordem interna do dicionário, não a
  antiguidade real". A tabela da §3.2 (l. 52–61) e o estado da guilda não têm data de entrada.

**Problema:**
1. Para recusar um "membro novo" na lista, o servidor precisa saber quando ele entrou (depois de quinta 12:00). Esse
   dado não existe no dono da guilda. O C3-W4 saiu do cerco por esse mesmo motivo e voltou por outro caminho.
2. A lista automática ("25 membros online de maior nível") não diz que exclui os membros novos. Um membro de nível alto
   convidado no sábado entra pela reserva, o que contradiz a l. 56.

**Opções:**
- (a) Guardar a data de entrada do membro em `guilds-and-war.md` §3.2 e escrever "entrou antes de quinta 12:00" como
  condição da lista, também na automática.
- (b) Guardar só uma marca "entrou durante a trava", apagada no fim da semana do cerco.
- (c) Tirar a frase da l. 56 e deixar o membro novo entrar na lista.

**Recomendação:** (a). A mesma data resolve o herdeiro do líder (l. 151 de guildas).

### C4-W5. As cores dos lados batem com cores que a art bible reserva (2b, 2c)

- `castle-siege.md` §3.4 (l. 126–128): "o lado defensor leva o escudo azul. Cada aliança atacante leva a espada numa cor
  própria (vermelha, âmbar e violeta, na ordem da classificação). Os líderes levam a coroa na cor do lado. **As cores
  seguem a paleta da art bible e não usam as cores do refino.**"
- `art-bible.md` Princípio 2 (l. 37–39): o brilho de refino usa "`#bfe3ff`, `#ffd36a`, `#ff8a2a`, `#a77bff`, `#7af0ff`".
  "Nenhum item comum, skill ou cenário pode usar esses anéis ou essas cores no corpo do herói."
- `art-bible.md` §4 (l. 110): "Interface: carvão, ferro e bronze com um único acento (brasa/âmbar = foco e ação)".
  l. 112: "grupo `#8fd0ff` [...] PK `#ff6a5a` com caveira; PK alto `#c8261c` com caveira dupla."
  A paleta do mundo (l. 96–104) não tem azul, vermelho, âmbar nem violeta para lados.
- `party-and-pk.md` §3.1 (l. 50): o nome do grupo em `#8fd0ff`; §3.5 (l. 108–110): PK em `#ff6a5a` e `#c8261c`.

**Problema:**
1. "Violeta" é a cor do refino +13 (`#a77bff`). "Âmbar" fica entre o +9 (`#ffd36a`) e o +11 (`#ff8a2a`) e é o único
   acento da interface. A frase "não usam as cores do refino" não pode valer para esses nomes sem um hex novo, e a art
   bible não tem hex de lado.
2. "Vermelha" é a cor do PK. "Azul" é a cor do grupo (`#8fd0ff`) e fica perto do +7 (`#bfe3ff`). Na Fortaleza, os grupos
   juntam lados diferentes (Edge Cases, l. 222), e o PK fica sem efeito lá dentro (l. 172). Dois sinais com a mesma cor
   e sentido oposto na mesma tela vão contra o Princípio 3 ("Cem heróis, uma leitura").
3. A referência aponta para uma paleta que não existe na art bible. O Open Questions item 4 (l. 287) já diz que as
   seções 5–9 da art bible estão vazias para a Fortaleza.

**Opções:**
- (a) Criar na art bible (§4, "Social") uma linha "Lados do cerco", com hexes que não batam com refino, PK, grupo e
  acento da interface, e com forma ou ícone de reforço para daltonismo (por exemplo um número ou um brasão no ícone).
- (b) Distinguir as alianças atacantes pela forma (espada, machado, lança) ou pelo brasão da guilda principal, e deixar a cor só para "defensor" e "atacante".
- Em qualquer opção: na Fortaleza durante a batalha, esconder a cor do grupo ou do PK no nome, ou dizer qual vence.

**Recomendação:** (a) com o brasão como reforço. A art bible já pede o brasão ao lado do nome (l. 112).

### C4-W6. A regra de canal de origem não tem o sistema 20 nas dependências (2a, 2c)

- `maps-and-events.md` §3.4 (l. 107–108): "guarda o canal de origem e uma vaga nele até 21:15 [...] Se não houver vaga,
  vai para o canal com mais vagas."
- `maps-and-events.md` Dependencies (l. 243–253): não há linha para Contas, servidores e canais (20) nem para Protocolo
  (22). A linha do cerco (l. 250) diz só "mapa 5, horário fixo, portal com acesso controlado, renascer próprio", sem a instância.
- `castle-siege.md` Dependencies (l. 236): "Mapas e eventos (13, 14) \| este depende \| mapa 5 por canal e instância da
  batalha, regras de viagem (§3.4)". Sem linha para 20 e 22.
- `systems-index.md` l. 46: "Contas, servidores e canais [...] \| — (`docs/SERVIDOR-*.md`)", sem GDD. l. 55: linha 29
  "13, 16, 18, 30".

**Problema:** a regra existe e tem dono (mapas §3.4), mas ela pede ao sistema 20 três coisas novas: uma sala fora dos
canais, a reserva de vaga por herói e a troca de canal forçada. O alvo só existe no `systems-index.md` (Warning pela
regra 2c). Nenhum dos três documentos registra essa dependência. A recomendação do C3-B1 ("em qualquer opção [...]
acrescentar as linhas 20 e 22") não foi feita.

**Opções:** acrescentar "Contas, servidores e canais (20) \| este depende \| instância fora dos canais, vaga guardada,
troca de canal" e "Protocolo (22) \| este depende \| troca de sala sem novo login" em mapas e no cerco. No
`systems-index.md`, pôr 15, 20 e 22 na linha 29 e 20 na linha 13. Abrir um GDD curto do sistema 20, ou um
anexo em `docs/SERVIDOR-*.md`.

**Recomendação:** as linhas de dependência agora. O GDD do sistema 20 pode esperar a hora de implementar a instância.

---

## Info

- **C4-I1 (cura da estátua):** `castle-siege.md` §3.3 (l. 107–109): "a estátua recupera vida enquanto não houver nenhum
  herói de lado atacante a até 15 m dela, **contando ataque à distância**. [...] um golpe de longe não basta para travar
  a cura." A primeira frase dá a entender que o ataque à distância conta, e a segunda diz que não conta. A intenção parece
  ser "só a presença a até 15 m trava a cura, de qualquer classe". Vale também dizer se um herói caído (morto) a até 15 m
  trava a cura. A fórmula (l. 208) e o Acceptance (l. 273) batem com a intenção.
- **C4-I2 (meta de 5 min contra a tabela, 2e):** com a tabela atual, 1 min por portão na melhoria 3 é
  `3 000 000 / 60 ≈ 50 000` de dano por segundo, e 1,5 min para as 4 estátuas é `4 × 2 500 000 / 90 ≈ 111 000`. Com
  defesas parecidas (520 e 550), a diferença é de 2,2 vezes. O texto já manda ajustar a vida (l. 113), então isso é só um
  aviso para o playtest. A Tuning (l. 255) ainda diz "ajustar no playtest para caber em 10 min", e a §3.3 diz 5 min sem
  defesa. Vale alinhar a Tuning com "5 min sem defesa".
- **C4-I3 (texto do grupo):** `party-and-pk.md` §3.2 (l. 58–59) não tem a exceção da Fortaleza nos buffs nem na proteção, e a §3.3 não tem o "não divide experiência lá" do cerco (`castle-siege.md` l. 223). O passo 5 da §3.4 (l. 94) diz "o cerco só tira o PK do abate", mas o cerco também tira a queda de item do PK (§3.7, l. 158). Basta uma nota "ver §3.4" na tabela e trocar o "só" por "também".
- **C4-I4 (reinício):** `maps-and-events.md` §3.4 (l. 114–115) e `castle-siege.md` Edge Cases (l. 220) dizem "servidor
  reinicia". Com uma instância fora dos canais, não está escrito se a queda só de um canal (ou só da instância) também
  cancela a batalha.
- **C4-I5 (reconexão):** `maps-and-events.md` §3.4 (l. 112–113): "Quem cai durante a batalha e volta antes das 21:10 entra
  de novo na instância". O texto não diz se o canal de origem guardado continua o primeiro ou passa a ser o canal do novo
  login, nem se a vaga guardada (até 21:15) serve para quem reconecta entre 21:10 e 21:15.
- **C4-I6 (inversão com 4 lados):** `castle-siege.md` §3.5 (l. 151–157) troca os pontos de renascer, mas não diz de quem
  ficam as "2 armas do lado defensor e 2 por aliança atacante" (l. 94), nem a cor da espada da dona anterior, que não tem
  posição na classificação (l. 127). A "área do escudo" (l. 153) não tem tamanho nem forma escritos.
- **C4-I7 (lista automática):** `castle-siege.md` §3.2 (l. 72): "maior nível" não diz se conta os renascimentos (o ranking
  usa `400 × R + nível`, `progression.md` §4). O texto também não diz se a lista automática é calculada antes da expulsão
  das 21:00 (l. 177), nem o que acontece com uma lista marcada pela metade (por exemplo 10 de 25).
- **C4-I8 (mapa 5 no dono das viagens):** `maps-and-events.md` §3.1 (l. 50), "Chegada / renascer: um ponto por lado",
  descreve só a batalha. O ponto de chegada da Fortaleza comum, fora da batalha, não está escrito. `game-concept.md` l. 30
  ("todos do canal dividem o mundo") e `guilds-and-war.md` l. 28 ("até 100 pessoas por canal") seguem sem citar a instância (C3-I7).

---

# Parte B


Data: 2026-11-29
Base: o texto atual dos 10 GDDs de sistema, `game-concept.md` e `systems-index.md`, em `design/gdd/`.
Linha de base: `gdd-cross-review-2026-11-29c.md` (3ª rodada): N1, N2 e Parte B (D3-*, S3-*).
Nenhum arquivo foi editado. Os números de linha são os do `Read` (`cat -n`) de cada arquivo.
Os tempos e o dano são estimativas feitas com as fórmulas e as metas dos GDDs. Nada aqui foi medido.
Regra do autor respeitada: punir como o MU é intencional e só conta como defeito quando quebra algo.

IDs novos desta rodada: D4-B.., D4-W.., S4-B.., S4-W.., S4-I..

**Resumo:** 0 bloqueios de design, 2 bloqueios de cenário, 4 avisos de design, 5 avisos de cenário e 7 infos.
- N2 (selo em ping-pong): **RESOLVIDO**.
- N1 (topologia da instância): **PARCIAL**. A volta às 21:10, o login e o reinício estão escritos. Falta a passagem das 21:00 para quem está na lista e já está dentro da Fortaleza comum (S4-B2), e faltam as linhas dos sistemas 20 e 22 nas dependências.
- As correções da 3ª rodada não reabriram o ping-pong. Elas abriram dois pontos: dois selos ao mesmo tempo no mesmo pedestal (S4-B1) e uma estátua derrubada que pode voltar a se curar (S4-W1). Também deixaram o último selo da batalha quase impossível de desfazer (D4-W1).

---

## Status dos achados anteriores

### Bloqueios novos da 3ª rodada

| # | Tema | Status | Evidência agora | O que sobra |
|---|---|---|---|---|
| N1 | Topologia da instância da Fortaleza | **PARCIAL** | `castle-siege.md` §3.2 (l. 76–81): "**Fora da batalha:** a Fortaleza é um mapa comum, que existe em cada canal [...] **Na batalha (sábado 21:00 a 21:10):** a batalha acontece numa instância única, separada dos canais, com vaga só para os até 100 das listas [...] O portal do Vale de qualquer canal leva à instância." `maps-and-events.md` §3.4 (l. 103–115): canal de origem com "uma vaga nele até 21:15"; "Se não houver vaga, vai para o canal com mais vagas"; saída às 21:10; login; reinício. Edge Cases do cerco (l. 220) e Acceptance (l. 275) acompanham. | (1) A passagem das 21:00 não fala de quem está na lista e já está na Fortaleza comum de um canal (S4-B2). (2) `castle-siege.md` §3.6 (l. 177) ainda manda "para a vila" sem dizer o canal. `maps-and-events.md` §3.4 não cobre as 21:00. (3) `castle-siege.md` Dependencies (l. 230–241) ainda não tem linha para Contas, servidores e canais (20) nem para Protocolo (22), e `systems-index.md` l. 55 continua "13, 16, 18, 30". (4) Quando vale o "se não houver vaga", já que a vaga fica guardada (S4-W3). |
| N2 | Selo em ping-pong | **RESOLVIDO** | `castle-siege.md` §3.5 item 2 (l. 144): "**O selo só começa com o escudo desligado**". Item 5 (l. 153): "quem não é do novo lado defensor e está dentro da área do escudo vai para o ponto de renascer do próprio lado". l. 154: "o selo da nova dona só pode ser desfeito por outro selo, que de novo exige as 4 estátuas no chão". Acceptance (l. 274) acompanha. | Os efeitos colaterais estão nos itens novos: D4-W1 (último selo quase inquebrável), S4-B1 (dois selos ao mesmo tempo) e S4-W1 (estátua derrubada que volta a se curar). |

### Design da 3ª rodada (D3-*)

| ID | Achado | Status | Evidência |
|---|---|---|---|
| D3-W1 | Meta do playtest não fecha em 10 min | **RESOLVIDO** (sobra tuning) | `castle-siege.md` §3.3 (l. 110–113): "25 atacantes bem equipados levam cerca de **5 minutos** contra o castelo na **melhoria 3**: cerca de 1 minuto por portão [...] e cerca de 1 minuto e meio para as 4 estátuas, mais os 30 s do selo [...] O alvo de dano é o mesmo grupo nas duas metas: a vida de portões e estátuas é ajustada até as duas baterem." A meta virou o caminho inteiro, com uma referência única. Sobra: a tabela atual (l. 101–102) ainda pede DPS diferentes do mesmo grupo: portão `3 000 000 / 60 s = 50 000/s` (defesa 520) e estátuas `4 × 2 500 000 / 90 s ≈ 111 000/s` (defesa 550). O próprio texto manda ajustar, então isso fica para o playtest. A meta também não conta a caminhada nem a cura da estátua (D4-W2). |
| D3-W2 | Quatro lados favorecem quem espera | **AINDA ABERTO** (agravado) | Não há métrica no Tuning (l. 243–260). Com "o selo só começa com o escudo desligado" e "as estátuas voltam com vida cheia" (l. 144, 150), quem derruba as estátuas abre o caminho para todos, e quem sela por último fica com o castelo. Ver D4-W1. |
| D3-W3 | Aliança-fantoche com Insígnias compradas | **AINDA ABERTO** | §3.2 (l. 63–64), sem mudança: "Insígnia da Fortaleza: item novo, empilhável e trocável"; "`pontos = insígnias × 5 + membros da guilda + nível do líder ÷ 4`". Sem teto e sem dizer se a Insígnia é consumida. `items-and-forge.md` l. 135: "empilhável, trocável". |
| D3-W4 | Quatro lados com dois ícones | **RESOLVIDO** (sobra info) | §3.4 (l. 126–128): "o lado defensor leva o escudo azul. Cada aliança atacante leva a espada numa cor própria (vermelha, âmbar e violeta [...]). Os líderes levam a coroa na cor do lado." Sobram a espada vermelha perto do vermelho do PK (S4-I6) e o GDD de HUD, que ainda não existe (D3-W8). |
| D3-W5 | Invasão de sábado 21:00 cancelada sem motivo | **AINDA ABERTO** | `maps-and-events.md` §3.9 (l. 184): "no sábado, a Invasão das 21:00 não acontece, porque é a hora da batalha do cerco". `castle-siege.md` Edge Cases (l. 227) é igual. Com a instância, só os 100 inscritos ficam ocupados. |
| D3-W6 | Ouro do imposto preso nos cofres | **AINDA ABERTO** | `social-economy.md` §3.5 (l. 115): "imposto do castelo (planejado, vai para o dono, não sai do jogo)". `castle-siege.md` §3.7 (l. 184), sem nenhuma saída de ouro nova. |
| D3-W7 | A cura da estátua virou enfeite | **PARCIAL** | §3.3 (l. 107–109): "a estátua recupera vida enquanto não houver nenhum herói de lado atacante a até 15 m dela, contando ataque à distância". Formulas (l. 208) acompanham. Agora a cura pesa, mas abriu S4-W1 (estátua derrubada) e D4-W2 (força e ambiguidade). A recuperação continua sem custo próprio: a lista de melhorias (l. 117–120) só tem "estátua: 3/5/7 runas + 1 000 000 (vida) ou + 3 000 000 (defesa)", e a coluna "recuperação 1/2/3%" (l. 103) não diz de qual melhoria vem. |
| D3-W8 | Carga de atenção no cerco | **AINDA ABERTO** | `systems-index.md` l. 49: "HUD, janelas e login [...] — (`docs/UI_GUIDE.md`)". Ainda não há GDD de HUD. `castle-siege.md` Dependencies (l. 240): "HUD (23) \| depende deste \| ícones de lado, barra do selo, placar e tempo". |

### Cenários da 3ª rodada (S3-*)

| ID | Achado | Status | Evidência |
|---|---|---|---|
| S3-B1 | Escudo religa com atacantes dentro; selo sem pré-condição | **RESOLVIDO** | Ver N2. O item 3 do S3-B1 ("pedestal central ocupado") não foi respondido e virou S4-B1. |
| S3-B2 | Volta da instância para os canais | **PARCIAL** | `maps-and-events.md` §3.4 (l. 107–115) resolve a volta às 21:10, o canal cheio, o login e o reinício. A falha 4 do S3-B2 ("Mesmo problema às 21:00") continua: `castle-siege.md` §3.6 (l. 177), "às 21:00, quem está na Fortaleza e não está numa lista de 25 vai para a vila", sem canal e sem dizer o que acontece com quem está na lista. Ver S4-B2. |
| S3-W1 | Texto de dois lados: armas, torres, Pedra, buffs | **PARCIAL** | Resolvidos: armas "2 do lado defensor e 2 por aliança atacante, fixas" (l. 94); "Qualquer outro lado pode destruir a pedra" (l. 171); "Buffs de grupo só atingem membros do mesmo lado" (l. 224; `party-and-pk.md` l. 94–95). Continuam sem resposta: de quem são as torres e as armas de cerco depois da inversão (l. 92, 94, 150–157); a Pedra ainda "recupera vida, mana e vigor de quem está a até 3 m" (l. 170), de qualquer lado; e não está escrito se um lado pode bater nas próprias estruturas. Ver S4-W5. |
| S3-W2 | Líder da principal é ponto único de falha | **PARCIAL** | §3.2 (l. 74–75): "o líder marca até 2 seladores, ele e um oficial da guilda principal. Se o líder não estiver na instância, o oficial marcado pode selar." Edge Cases (l. 215–216) acompanham. Continuam abertos: `guilds-and-war.md` §3.2 (l. 58), "Não existe passar a liderança por comando"; o líder não entra na lista sozinho; e um líder que some antes de marcar a lista deixa a aliança sem seladores (a reserva da l. 72 não marca seladores). Efeito novo: S4-W4. |
| S3-W3 | Listas velhas de segunda a quinta | **RESOLVIDO** (sobra info) | §3.2 (l. 70–72): as listas são marcadas "de quinta 12:00 até sábado 20:59, já com as travas ligadas. Um herói só pode estar numa lista; o servidor recusa o segundo." Edge Cases (l. 221): "As listas só são marcadas com as travas ligadas". Sobra: o texto não diz quando os "membros da guilda" da classificação são contados, nem se a aliança que perde a guilda aliada entre segunda e quinta continua cumprindo o requisito (l. 60). |
| S3-W4 | Reserva por "ordem de entrada" | **RESOLVIDO** → aviso novo D4-W3 | §3.2 (l. 72): "Sem lista marcada, entram os 25 membros online de maior nível da aliança às 21:00." O dado inexistente sumiu. O critério novo ignora os renascimentos (D4-W3). |
| S3-W5 | Fortaleza fora da batalha: quantos cabem, para quê | **RESOLVIDO** (sobra info) | §3.2 (l. 77–78): "um mapa comum, que existe em cada canal, como os outros mapas [...] As estruturas ficam paradas e não podem ser atacadas." O limite passa a ser o do canal. Continua sem dizer para que o mapa serve fora do sábado (S4-I2). |
| S3-W6 | PK no evento: prêmio da Fenda "aos pés" do morto | **AINDA ABERTO** | `maps-and-events.md` §3.8 (l. 164–165), sem mudança: "Com o inventário cheio, o prêmio fica no chão aos pés do herói, reservado por 120 s, e some aos 300 s." Ver o cenário 3. |
| S3-W7 | Imposto entre prévia e execução, na falha e na troca de dono | **AINDA ABERTO** | `castle-siege.md` §3.7 (l. 183–186), sem mudança: "de 0% a 10%"; "só pode ser mudado de 2 h depois do cerco até o próximo"; "Durante a batalha, não há imposto." Isentos (l. 188): "baú (Ilsa), guilda (Hadrik) e o Capitão da Fortaleza". O `REPAIR` não aparece em nenhuma das duas listas. |
| S3-I1 | party-and-pk §3.4 contradiz a si mesmo | **RESOLVIDO** | `party-and-pk.md` §3.4 passo 5 (l. 94–95): "Além da exceção de grupo do passo 3, o cerco só tira o PK do abate (§3.5). Dentro da Fortaleza durante a batalha, buffs de grupo só atingem membros do mesmo lado." Sobram o Summary (l. 20, "por outro que não seja do seu grupo") e a tabela §3.2 (l. 58–59), que não citam a exceção. É só texto (R2 I-6). |
| S3-I2 | PK no cerco | **Coerente** | Sem mudança. Nota nova: o PK não usa `/warp`, e a instância não tem portal de saída. Ele só sai às 21:10 (S4-I2). |
| S3-I3 | Atacante paga imposto para forjar a Pedra | **ABERTO** (info) | `items-and-forge.md` l. 137: "Forja: [...] 5 000 000 de ouro". `castle-siege.md` §3.7 (l. 183): o imposto vale na "forja do Bram". |
| S3-I4 | Fantasia "cada compra na vila paga imposto" | **ABERTO** (info) | `castle-siege.md` Player Fantasy (l. 36), sem mudança. `social-economy.md` l. 158: "a loja pessoal fica livre de imposto". |
| S3-I5 | Tuning justifica o 25 pelo canal | **ABERTO** (info) | `castle-siege.md` Tuning (l. 248): "Kezor (decidido: cabe no canal de 100)". |
| S3-I6 | Mensagem das travas sem prazo | **ABERTO** (info) | §3.1 (l. 56): "bloqueado na semana do cerco", sem "até sábado 21:10". |

**Pendências antigas fora do cerco, sem mudança:** D-W1 (Ascensão só no R = 50, `progression.md` l. 77); D-W2
(poder de R 0 contra R 50; Invasão 20+ sem teto, `maps-and-events.md` l. 186); D-W3 (inflação de ouro, `social-economy.md`
l. 115; ver D3-W6); D-W6 (carga de atenção na caça, sem GDD de HUD); D-W7 (prêmios positivos demais,
`maps-and-events.md` l. 147–148); D-W8 (o concept não registra o cerco: `game-concept.md` l. 97 e l. 104; ver D4-W4).
As cinco Player Fantasy `[inferred — confirm]` da 1ª rodada (R1 D-W7) também continuam.

---

## Design — Bloqueios

Nenhum. As decisões da 3ª rodada fecharam as contradições de regra que travavam a arquitetura do cerco (o ping-pong e
a volta das 21:10). O que sobra no design é incentivo e tuning. Os dois bloqueios novos são de estado e estão nos cenários.

---

## Design — Avisos

### D4-W1. O último selo fica quase inquebrável, e esperar ficou ainda mais forte (3c; agrava D3-W2). Prioridade alta.
- **Texto:**
  - `castle-siege.md` §3.5 item 2 (l. 144): "O selo só começa com o escudo desligado".
  - Item 5 (l. 150): "As estátuas voltam com vida cheia e o escudo religa." l. 154: "o selo da nova dona só pode ser desfeito por outro selo, que de novo exige as 4 estátuas no chão".
  - Item 6 (l. 158): "às 21:10, a guilda com o selo é a Senhora da Fortaleza".
  - Meta (l. 110–112): sem defensores, "cerca de 1 minuto e meio para as 4 estátuas, mais os 30 s do selo".
- **Conta (estimativa):**
  - Depois de cada selo, um novo selo exige pelo menos 90 s (estátuas) + 30 s (selo) = **2 min sem nenhuma oposição**.
  - Somando a volta do ponto de renascer e a nova dona defendendo, o mínimo real fica em 2,5 a 3,5 min.
  - Na prática, um selo concluído depois de ~21:07:30 é definitivo. Um selo às 21:05 deixa uns 5 min, quase o mesmo orçamento do começo (os portões já estão quebrados, l. 155).
- **Estratégias dominantes que o texto cria:**
  1. **Selar tarde.** Quem derruba as estátuas às 21:04 não tem motivo para selar logo. A melhor jogada é segurar o topo e selar o mais perto possível das 21:09:30.
  2. **Terceiro que espera** (D3-W2). B e C deixam A quebrar portões e estátuas, sobem com o escudo desligado e matam os pedestais de A. Ganha quem conclui por último, não quem abriu o caminho.
  3. É o "último selo vence" do MU. Lá ele se dilui em 2 h. Em 10 min, ele vira um jogo de relógio.
- **Por que não é bloqueio:** o estado está definido e não quebra nada. É incentivo.
- **Opções:**
  - (a) Na inversão, as estátuas voltam com uma parte da vida (por exemplo 50%), ou só 2 das 4 voltam. Isso encurta o contra-ataque para ~1 min.
  - (b) O selo dá um "tempo de posse": quem segura o castelo por mais tempo somado vence no fim. Isso tira o prêmio de selar tarde, mas muda a regra do MU.
  - (c) Aceitar como emergente e medir no playtest a hora do último selo e a taxa de cercos com mais de um selo.
- **Recomendação:** (c) mais um botão novo no Tuning, "vida das estátuas na inversão (%)", começando em 100% (MU). Se o playtest mostrar que o último selo cai sempre depois das 21:07, baixar para 50%. Isso não muda nenhuma decisão agora.

### D4-W2. A cura da estátua por proximidade é forte, binária e mal medida (3c/3e; resto de D3-W7)
- **Texto:**
  - `castle-siege.md` §3.3 (l. 103): "Estátua: recuperação de vida \| 0% \| 1% \| 2% \| 3%"; l. 106: "A recuperação da estátua é % da vida máxima por segundo".
  - l. 107–109: "enquanto não houver nenhum herói de lado atacante a até 15 m dela, contando ataque à distância. [...] um golpe de longe não basta para travar a cura".
  - Meta (l. 110): "sem defensores".
- **Problemas:**
  1. **Força:** na melhoria 3, 3% de 2 500 000 = 75 000 de vida por segundo. A estátua enche de zero em ~33 s. Dez segundos de pátio limpo devolvem 30% da vida. A meta de 5 min é medida "sem defensores", então não mede o efeito que mais pesa na defesa.
  2. **Ambiguidade:** "contando ataque à distância" pode ser lido ao contrário ("um ataque à distância conta como presença"). A frase seguinte desfaz a dúvida, mas a Formulas (l. 208) e o critério de aceite (l. 273) não repetem a explicação.
  3. **Casos sem regra:** um herói atacante **morto** a 15 m trava a cura? Um herói de **outra** aliança atacante, que nem está batendo na estátua, trava? Pelo texto, sim, e isso dá aos atacantes um jeito barato de travar a cura: um herói escondido perto de cada estátua.
  4. **Botões fora do Tuning:** os 15 m e a taxa de cura não estão em Tuning Knobs (l. 243–260). A melhoria que dá a recuperação continua sem custo (D3-W7).
- **Opções:** (a) escrever "herói **vivo** de qualquer lado que não seja o defensor"; (b) pôr no Tuning o raio (15 m) e a taxa (0–3%/s), com faixa segura; (c) dizer que a recuperação vem junto com a melhoria de vida; (d) acrescentar à meta uma segunda linha "contra 25 defensores, primeiro selo possível em ≤ 8 min".
- **Recomendação:** (a) + (b) + (c). A (d) fica como alvo do playtest, junto com a métrica de D4-W1.

### D4-W3. A lista de reserva "de maior nível" ignora os renascimentos (3e/3f)
- **Texto:**
  - `castle-siege.md` §3.2 (l. 72): "Sem lista marcada, entram os 25 membros online de maior nível da aliança às 21:00."
  - `progression.md` Summary (l. 19): 50 renascimentos, e cada um volta o herói ao nível 1.
  - `social-economy.md` §3.4 (l. 94): "Pontuação individual: [...] `400 × renascimentos + nível`". Este GDD é o dono da fórmula.
- **Problemas:**
  1. Um herói R 30 de nível 40 perde a vaga para um R 0 de nível 300. O critério de força do jogo é o ranking, não o nível cru. Isso vai contra o pilar 1 e o pilar visual "O equipamento é o placar".
  2. **Instantâneo das 21:00:** quem loga às 21:00:05 fica de fora, mesmo com vagas sobrando se só 12 estavam online. Pela l. 73, "A lista fica travada a partir das 21:00".
  3. **Lista parcial:** uma lista com 10 marcados não diz se a reserva completa as outras 15 vagas.
  4. Não há desempate.
  5. A reserva não marca seladores (l. 74–75), então uma aliança na reserva nunca sela. Isso pode ser de propósito, mas o texto não diz.
- **Opções:** usar a pontuação do ranking (`social-economy.md` §3.4) no lugar do nível; a reserva completa a lista parcial; as vagas vazias aceitam membros da aliança que entram até 21:05; na reserva, o líder (se estiver online) é selador.
- **Recomendação:** pontuação do ranking + completar a lista parcial + o líder como selador na reserva. A janela até 21:05 é opcional.

### D4-W4. O concept não registra o cerco, a instância entre canais nem os desvios do MU (3f; D-W8, I-10, C3-I7)
- **Texto:**
  - `game-concept.md` l. 30: "MMO: todos do canal dividem o mundo".
  - l. 33: "4 mapas jogáveis, 5 mapas no roteiro".
  - l. 97 (Session-Level): só Invasão e Fenda. l. 104 (Retention Hooks): "guilda e guerra".
  - l. 117–119 (pilar 3): "Todo o mundo é compartilhado".
  - l. 125: "Não é um MU 'facilitado'".
- **Problema:**
  - O cerco agora junta heróis de vários canais numa instância de 100. Isso é uma exceção ao "todos do canal dividem o mundo".
  - A batalha de 10 min (no MU são 2 h) e a morte sem custo são desvios do MU. A batalha é decisão do autor, e a morte sem custo foi decidida em `party-and-pk.md` §3.7.
  - O anti-pilar "não é facilitado" não registra nenhuma das duas exceções. Um revisor novo vai marcar as duas como violação.
- **Recomendação:** acrescentar ao concept uma linha "Exceções decididas" (cerco de 10 min em instância entre canais; morte comum sem custo) e o cerco nos loops semanal e de retenção. É só texto, e não precisa de decisão.

---

## Cenários (lista)

1. **Sábado 21:00–21:10 com 4 lados (D dona; A, B e C atacantes):** a passagem das 21:00, os portões, as estátuas, o selo de A, a inversão e a 2ª tentativa de selo de D e de B. Cobre cerco, PK, combate, grupo e canais. Bloqueios S4-B1 e S4-B2. Avisos S4-W1, S4-W4 e S4-W5. Infos S4-I3, S4-I4 e S4-I6.
2. **Desconectar, reconectar e voltar ao canal:** um herói de D cai às 21:05 dentro da Torre e volta às 21:07, depois da inversão. Outro cai às 21:09 e volta às 21:13. O canal 2 está cheio. Bloqueio S4-B2. Avisos S4-W2 e S4-W3. Infos S4-I1 e S4-I5.
3. **Morte de PK durante um evento:** um PK de grau 2 morre na Invasão das 20:00, entra no cerco às 21:00 e depois disputa a Fenda das 21:30. Cobre PK, eventos, drops e cerco. S3-W6 (ainda aberto) e S4-I2.
4. **Venda de item alto:** um +13 Ascendente na loja pessoal com preço em runas, Insígnias vendidas na loja, a forja no Bram com imposto às 21:12 e a Pedra da Vida. Cobre loja, troca, forja, cerco e cofre. S3-W7 e S3-I3 (ainda abertos) e S4-I7.
5. **Aliança sem lista e líder ausente:** a reserva de maior nível e o oficial selador. D4-W3 e S4-W4.

### Passo a passo do cenário 1 (resumo)

| Hora | Evento | Regra aplicada | Resultado |
|---|---|---|---|
| 20:59 | 18 dos 25 de D estão na Fortaleza comum dos canais 1, 2 e 3. Outros 6 de D, fora da lista, também estão lá. | §3.6 (l. 177) e `maps-and-events.md` §3.4 | Os 6 fora da lista vão "para a vila" (de qual canal?). Os 18 da lista ficam num mapa comum onde não há batalha. **S4-B2** |
| 21:00–21:03 | A quebra os 3 portões. | l. 90, 111 | Os portões quebrados servem para todos. B e C entram sem gastar tempo. D3-W2 |
| 21:03–21:05 | A derruba as estátuas, uma por uma. D limpa o pátio por 10 s. | l. 107–109 | A estátua ferida recupera ~30%. As estátuas derrubadas recuperam? **S4-W1** |
| 21:05:00 | Escudo desligado. O líder de A começa o selo. B sobe e põe o líder dela no pedestal central e 2 membros em cada pedestal lateral. | l. 144–148 | Os dois selos correm ao mesmo tempo? **S4-B1** |
| 21:05:30 | A conclui o selo. | l. 149–157 | A vira defensora. Os de B e os de D dentro do escudo vão para o próprio ponto de renascer. Os de D no pátio ficam ao lado das estátuas restauradas (S4-I3). As torres e as armas de cerco: de quem? **S4-W5** |
| 21:06–21:08 | D derruba as estátuas de novo (portões já quebrados) e tenta selar. | l. 154–155 | Possível: ~2,5 min. Um selo às 21:08 de D seria definitivo. **D4-W1** |
| 21:10:00 | Fim. | l. 158–159, `maps-and-events.md` l. 109–110 | Quem selou por último fica com o castelo. Cada herói volta ao canal de origem. |

---

## Cenários — Bloqueios

### S4-B1. Dois selos ao mesmo tempo: o pedestal não é exclusivo (cenário 1)

**Gatilho:** 21:05:00. As 4 estátuas caíram, e o escudo está desligado. O líder de A está no pedestal central e
começa o selo, com 2 membros de A nos pedestais laterais. O líder de B chega e para no mesmo pedestal central, e 2
membros de B sobem nos mesmos pedestais laterais. Ninguém morre por 30 s.

**Texto:**
- `castle-siege.md` §3.5 item 2 (l. 144–145): "O líder da guilda principal de uma aliança atacante sobe ao topo e começa o selo no pedestal central."
- Item 3 (l. 147): "Durante todo esse tempo, dois membros do mesmo lado precisam estar nos dois pedestais laterais."
- Item 4 (l. 148): "O selo falha se o líder morrer, se mexer, ou se um pedestal ficar vazio."
- Item 5 (l. 149): "**Selo concluído:** a guilda do líder vira a dona provisória."
- Item 6 (l. 159): "No mesmo tick, o servidor processa primeiro o selo e depois o fim do tempo." Isso ordena selo e fim do tempo, não dois selos.
- Formulas (l. 205): "30 s contínuos com o líder vivo, parado no pedestal, e 2 membros do lado dele nos pedestais laterais".
- O item 3 do S3-B1 da 3ª rodada já perguntava: "O texto não diz se o pedestal 'pertence' a alguém depois do selo, nem se um atacante pode começar o selo com um defensor em cima." A correção não respondeu.

**Falhas:**
1. **Dois selos válidos:** nada no texto impede A e B de selar juntos. O pedestal "vazio" é a única condição de falha, e com os dois lados em cima ele não está vazio para nenhum dos dois.
2. **Mesmo tick:** se os dois concluem no mesmo tick, há duas "donas provisórias". A inversão (item 5) supõe uma só.
3. **Tick diferente:** se A conclui 1 s antes, a inversão leva B para fora (l. 153), e o selo de B some. Esse resultado está definido, mas depende de uma regra que o texto não escreveu.
4. **Com 4 lados, isso é o caso comum:** todos os atacantes sobem com o escudo desligado (l. 143) e disputam o mesmo ponto.

**Por que bloqueia:** o servidor autoritativo precisa de um único dono de selo por vez. A estrutura de estado (um selo
global ou um por lado) e a regra de conclusão dependem disso, e o resultado é visível para o servidor inteiro (anúncio, l. 162).

**Opções:**
- (a) **Um selo por vez:** o pedestal central é exclusivo. Quem começa primeiro tem o selo. Outro selador só começa quando o pedestal fica livre (o selador sai, morre ou o selo falha). Os pedestais laterais só contam se não houver herói de outro lado em cima.
- (b) **Selos paralelos com desempate:** vários lados podem selar. Ganha quem conclui primeiro; no mesmo tick, ganha quem começou antes.
- (c) **Selo contestado:** qualquer herói de outro lado num pedestal lateral (ou a 2 m do central) pausa o selo.

**Recomendação:** (a). Ela tem um único estado de selo e deixa a disputa nas mortes, que é o MU. Entra em §3.5 itens 2 a 4, na Formulas e num critério de aceite ("só um selo por vez").

### S4-B2. 21:00: quem está na lista e já está dentro da Fortaleza comum (cenários 1 e 2)

**Gatilho:** sábado 20:59:50. Dezoito defensores de D, todos na lista, esperam dentro da Fortaleza comum, espalhados
pelos canais 1, 2 e 3. É o lugar natural para quem defende. Seis membros de D, fora da lista, também estão lá.
Um membro de D, na lista, saiu do jogo na sexta dentro da Fortaleza e loga às 21:04.

**Texto:**
- `castle-siege.md` §3.2 (l. 77–80): "**Fora da batalha:** a Fortaleza é um mapa comum, que existe em cada canal [...] **Na batalha (sábado 21:00 a 21:10):** a batalha acontece numa instância única, separada dos canais".
- `castle-siege.md` §3.6 (l. 177): "às 21:00, quem está na Fortaleza e não está numa lista de 25 vai para a vila."
- `maps-and-events.md` §3.4 (l. 105–106): "Na batalha [...], o portal do Vale de qualquer canal leva à instância". Ele trata a saída às 21:10 (l. 109–110) e o login (l. 111–113), mas não fala das 21:00.
- `maps-and-events.md` §3.4 (l. 111–113): "**Login:** quem entra no jogo salvo no mapa 5 sem acesso naquela hora [...] aparece na Fonte de Brasas. Quem cai durante a batalha e volta antes das 21:10 entra de novo na instância". Não diz o que acontece com quem **tem** acesso e não caiu durante a batalha.
- `castle-siege.md` Dependencies (l. 230–241): continua sem linha para Canais (20) e Protocolo (22).

**Falhas:**
1. **Quem está na lista e na Fortaleza comum:** pela l. 177, ele "fica". Mas fica na cópia comum do canal dele, onde "as estruturas ficam paradas", e não na instância. Ou o servidor o leva para a instância às 21:00, ou ele precisa sair (`/warp VALE`) e voltar pelo portal. Os dois caminhos são possíveis, e nenhum está escrito. O primeiro exige uma transferência em massa de vários canais para a instância no mesmo tick.
2. **Quem está fora da lista** vai "para a vila", sem dizer o canal. A regra do canal de origem (l. 107–108) só vale para quem entrou na instância.
3. **Fortaleza comum durante a batalha:** o texto não diz se ela fecha das 21:00 às 21:10 (o portal leva à instância, mas quem já está dentro pode ficar). Se não fechar, há duas Fortalezas com a mesma dona ao mesmo tempo, uma delas sem batalha.
4. **Login às 21:04 salvo no mapa 5, na lista, sem ter caído na batalha:** ele tem acesso, mas o texto só fala de quem "cai durante a batalha". Ele entra na Fortaleza comum ou na instância?

**Por que bloqueia:** é o mesmo ponto de topologia do N1. Ele decide se a virada das 21:00 é uma transferência entre
processos (canal para instância) feita pelo servidor, ou só uma limpeza local de cada canal. Isso muda o fluxo de
`Transfer` (`maps-and-events.md` §3.5) e o protocolo de troca de canal.

**Opções:**
- (a) **Limpeza local (recomendação da 3ª rodada):** às 21:00, a Fortaleza comum de todos os canais se esvazia. Todos vão para a Fonte do mesmo canal, na lista ou não. Quem está na lista entra pelo portal. A Fortaleza comum fica fechada até 21:10. No login, durante a batalha, quem está na lista e salvo no mapa 5 entra na instância. Os outros vão para a Fonte.
- (b) **Transferência automática:** às 21:00, quem está na lista e na Fortaleza comum vai direto para o ponto do seu lado na instância, com a vaga de origem guardada. Os outros vão para a Fonte do mesmo canal.
- Em qualquer opção: escrever em `maps-and-events.md` §3.4 (dono da viagem), trocar "vai para a vila" por "vai para a Fonte de Brasas do mesmo canal" em `castle-siege.md` §3.6, e acrescentar as linhas 20 e 22 nas Dependencies do cerco e no `systems-index.md`.

**Recomendação:** (a). Ela usa só o portal, que já existe, e só transferências locais. A única transferência entre processos continua sendo a do portal, que já está definida. Os defensores perdem uns 20 s de caminhada, o mesmo que os atacantes.

---

## Cenários — Avisos

### S4-W1. A estátua derrubada pode voltar a se curar e religar o escudo no meio do selo (cenário 1). Prioridade alta.
- **Gatilho:** 21:05. As 4 estátuas estão no chão. Os 25 de A sobem a Torre para o selo e para os pedestais. Nenhum herói atacante fica a 15 m das estátuas no pátio.
- **Texto:**
  - §3.3 (l. 91): "enquanto houver estátua em pé, o escudo da Torre do Selo fica ligado".
  - l. 107: "a estátua recupera vida enquanto não houver nenhum herói de lado atacante a até 15 m dela". A regra não exclui a estátua derrubada.
  - §3.5 item 2 (l. 144): o escudo desligado só é exigido para **começar** o selo.
  - Item 5 (l. 150): as estátuas só "voltam com vida cheia" na inversão. Isso sugere que a estátua derrubada fica no chão até lá, mas o texto não diz.
- **Falha:** pela leitura literal, a estátua com 0 de vida e sem atacante perto se cura, fica "em pé" e religa o escudo com o líder de A no meio do selo, dentro do escudo. O selo começou valendo, e o texto não diz se ele continua, nem o que acontece com quem está dentro. É o S3-B1 de volta, por outro caminho.
- **Por que é aviso e não bloqueio:** a l. 150 e o critério de aceite (l. 266: "o escudo da Torre só desliga com as 4 estátuas destruídas") apontam para "a estátua derrubada fica no chão". Uma frase resolve.
- **Recomendação:** "Uma estátua destruída não se recupera. Ela só volta na inversão ou no fim da batalha." Pôr isso também na Formulas (l. 208) e num critério de aceite.

### S4-W2. Reconexão durante a batalha: em que ponto e por qual canal o herói volta (cenário 2)
- **Gatilho:** 21:05. Um defensor de D cai dentro da Torre. Às 21:05:30, A sela, e os lados se invertem. Às 21:07, ele loga de novo.
- **Texto:**
  - `maps-and-events.md` §3.4 (l. 112–113): "Quem cai durante a batalha e volta antes das 21:10 entra de novo na instância, se ainda estiver na lista."
  - `castle-siege.md` §3.5 item 5 (l. 153): a inversão só leva quem "está dentro da área do escudo" naquela hora.
  - `castle-siege.md` Edge Cases (l. 212): "Líder desconecta no selo: conta como morte".
- **Falhas:**
  1. **Posição:** o herói volta na posição salva, que agora fica dentro do escudo da nova dona. Ele vira um atacante dentro do escudo, o estado que a inversão quis impedir.
  2. **Canal:** no login, o jogador escolhe o canal. O texto não diz se a vaga guardada no canal de origem (l. 107) é usada, se ele pode logar por um canal cheio, nem se o canal de login vira o novo "canal de origem".
  3. **Corpo no mundo:** não está escrito se o herói que caiu continua no mapa por alguns segundos (alvo para os inimigos) ou some na hora. Só o caso do líder no selo está definido.
- **Recomendação:** quem volta para a instância sempre aparece no ponto de renascer do **seu lado atual**. O login durante a batalha aceita o canal de origem guardado mesmo cheio, e o canal de origem não muda. O herói sai do mapa na hora em que cai (ou a regra do MU, se for outra, escrita).

### S4-W3. "Vaga guardada até 21:15" e "se não houver vaga" não combinam (cenário 2)
- **Texto:**
  - `maps-and-events.md` §3.4 (l. 107–108): "ao entrar na instância, o servidor guarda o canal de origem e uma vaga nele até 21:15. Ao sair, o herói volta ao canal de origem. Se não houver vaga, vai para o canal com mais vagas."
  - `castle-siege.md` Acceptance (l. 275): "Às 21:10, cada herói volta ao canal de origem, ou ao canal com mais vagas se o de origem estiver cheio."
- **Problemas:**
  1. Com a vaga guardada, o canal de origem nunca está "cheio" para esse herói, então o critério de aceite testa um caso que a regra impede. O texto não diz quando a segunda frase vale: depois das 21:15, num canal que reiniciou sozinho, ou quando o canal saiu da lista do servidor.
  2. O texto não diz para que servem os 5 min além das 21:10, se a instância fecha às 21:10. Talvez sejam para quem cai às 21:09, mas isso não está escrito.
  3. **Reinício parcial:** o texto só trata o reinício do "servidor" (l. 114–115). Se só o processo de um canal reinicia, a vaga guardada some. Se só a instância cai, o texto não diz se a batalha é cancelada.
- **Recomendação:** escrever os três casos em `maps-and-events.md` §3.4: (1) o caso normal usa a vaga guardada; (2) o canal de mais vagas vale só se o canal de origem não existe mais (reiniciou ou saiu da lista); (3) a queda só da instância cancela a batalha, como o reinício completo. Trocar o critério de aceite para testar o caso (2).

### S4-W4. O oficial selador só sela "se o líder não estiver na instância" (cenários 1 e 5)
- **Texto:**
  - `castle-siege.md` §3.2 (l. 74–75): "o líder marca até 2 seladores, ele e um oficial da guilda principal. Se o líder não estiver na instância, o oficial marcado pode selar."
  - §3.5 item 2 (l. 144–145): "O líder da **guilda principal** [...] começa o selo". Item 4 (l. 148): "O selo falha se o líder morrer". Formulas (l. 205): "com o líder vivo". Summary (l. 20–21): "o líder atacante precisa chegar ao topo".
- **Problemas:**
  1. **Saída de propósito:** o líder morto ou preso longe da Torre não deixa o oficial selar, mas o líder que usa `/warp VALE` deixa. Isso cria um "passe o selo" por saída e volta. Se o líder voltar com o oficial no meio do selo, o texto não diz se o selo do oficial continua.
  2. **Texto desatualizado:** §3.5, a Formulas e o Summary ainda dizem "líder". Quem implementa a regra pode ler que o oficial não sela.
  3. **Reserva sem seladores:** a lista de reserva (l. 72) não marca seladores, então a aliança sem lista nunca sela (D4-W3).
- **Opções:** (a) os 2 seladores podem selar a qualquer hora, um por vez (S4-B1); (b) manter a regra e escrever que o selo do oficial continua se o líder voltar; (c) o oficial também sela quando o líder está morto.
- **Recomendação:** (a). É mais simples, tira o incentivo de sair da instância e mantém o limite de 2. Trocar "líder" por "selador" em §3.5, na Formulas e no Summary.

### S4-W5. Estruturas, armas de cerco e Pedra depois da inversão (resto de S3-W1) (cenário 1)
- **Texto:**
  - §3.3 (l. 92): "Torres de guarda \| 4, nas muralhas \| atacam invasores por perto". l. 94: "Armas de cerco \| 2 do lado defensor e 2 por aliança atacante, fixas".
  - §3.5 item 5 (l. 152–157): a inversão troca os pontos de renascer e tira a Pedra da nova defensora. Não fala de torres nem de armas.
  - §3.6 (l. 170): a Pedra "recupera vida, mana e vigor de quem está a até 3 m", sem limitar ao lado.
- **Problemas (cenário 1, 21:05:30):**
  1. As 4 torres continuam atacando "invasores", mas não está escrito se agora os invasores são D, B e C, ou se continuam sendo A.
  2. Depois da inversão, A tem "2 do lado defensor" e as próprias "2 por aliança atacante". D não tem armas.
  3. Um herói de B que encosta na Pedra de C se cura.
  4. Ninguém diz se um lado pode bater nas próprias estruturas. A regra de ataque (`party-and-pk.md` §3.4) é só entre heróis. Uma defensora poderia derrubar a própria estátua para religar ou desligar o escudo de propósito.
- **Recomendação:** uma regra geral na §3.5: "As torres e as 2 armas de defesa são do lado defensor atual e trocam na inversão. As armas de ataque são de cada aliança atacante; a da nova dona fica inativa enquanto ela defende, e a dona anterior recebe as dela. Ninguém causa dano às estruturas do próprio lado. A Pedra cura só o lado dono."

---

## Cenários — Info

### S4-I1. "Nova dona" às 21:10 quando ninguém selou (cenário 2)
`castle-siege.md` §3.6 (l. 178) e `maps-and-events.md` §3.4 (l. 109): "A nova dona e as aliadas vão para a Fortaleza comum". Se ninguém selou, a dona é a mesma (l. 158). O texto deveria dizer "a dona no fim da batalha". Se não disser, alguém pode entender que a dona que manteve o castelo vai para a Fonte.

### S4-I2. Fortaleza: portal sem linha na tabela, Capitão fora da lista de NPCs, sem saída da instância (cenários 1 e 3)
- `maps-and-events.md` §3.3 (l. 77–84) ainda não tem as linhas "Vale → Fortaleza" e "Fortaleza → Vale". §3.1 (l. 62–63): "NPCs (só no Vale): Mercadora Tália [...] Hadrik", sem o Capitão da Fortaleza (C-W6 da 2ª rodada).
- A instância não tem portal de saída. Quem quer sair usa `/warp VALE`. Um PK não usa `/warp` (`maps-and-events.md` l. 99) e fica preso até 21:10. É aceitável, porque o PK foi ao cerco de propósito, mas vale uma linha.
- A Fortaleza comum não tem monstros nem serviços (`maps-and-events.md` l. 50). Fora do sábado, ela é só prestígio. Vale dizer isso no Player Fantasy, ou dar a ela um uso (por exemplo, o Capitão da Fortaleza lá dentro, para as melhorias).

### S4-I3. A inversão dá vantagem de posição à dona anterior (cenário 1)
Só quem está "dentro da área do escudo" é levado para o próprio ponto (l. 153). Os defensores de D que estavam no pátio
continuam ao lado das estátuas, que acabaram de voltar, enquanto B e C estão do lado de fora. Por isso a retomada de D
é mais provável que a de B ou C. É coerente com o MU e equilibra um pouco o D4-W1. Vale registrar como comportamento esperado.
O texto também não define o tamanho da "área do escudo".

### S4-I4. Pedra da Vida: quantas por aliança e a perda na inversão (cenários 1 e 4)
- `castle-siege.md` §3.6 (l. 167–171) não limita o número de Pedras firmadas por aliança.
- Na inversão, "a Pedra da Vida da nova defensora some" (l. 156). Isso queima 5 Aurora, 5 Eclipse, 1 Runa da Muralha, 1 Cristal e 5 M de quem selou. É uma punição do MU, mas o texto não diz se a Pedra volta para a mochila ou é perdida.
- A frase "Só o líder atacante ou um oficial da guilda dele" (l. 168) continua ambígua (C3-I5). A Pedra é vinculada (`items-and-forge.md` l. 137), então quem forja é quem coloca.

### S4-I5. O reinício favorece a dona
"Servidor reinicia na batalha: a batalha é cancelada, e o dono antigo continua" (l. 220). Um selo concluído antes da queda
se perde. É uma escolha segura, mas o log (l. 220) deveria registrar os selos já concluídos, para o GM poder decidir uma
compensação. Não precisa de regra nova.

### S4-I6. Espada vermelha do atacante e o vermelho do PK
`castle-siege.md` §3.4 (l. 126–128): a primeira aliança atacante leva a espada "vermelha". `party-and-pk.md` §3.5 (l. 108–110):
o PK usa `#ff6a5a` e `#c8261c` no nome. No cerco, um PK de outra aliança pode ser lido como "atacante vermelho". O texto
diz que "as cores seguem a paleta da art bible e não usam as cores do refino", mas não exclui as cores do PK. Basta pôr
as cores do PK na mesma exclusão.

### S4-I7. A Insígnia circula pela loja pessoal sem imposto (cenário 4)
A Insígnia é trocável (`items-and-forge.md` l. 135) e pode ser vendida na loja pessoal, onde não há imposto
(`social-economy.md` l. 158). A dona pode usar o cofre para comprar Insígnias para uma aliança-fantoche sem passar por
nenhum ponto de controle (D3-W3). Não é falha nova. É mais um motivo para o teto e o consumo da Insígnia.

### Cenário 3 (PK num evento): o que funciona e o que continua aberto
- **20:00, Invasão:** o PK de grau 2 morre a 10 m da área segura e tem 25% de chance de deixar cair um item
  (`party-and-pk.md` §3.7, l. 154). O item cai no ponto da morte, sem reserva, e some aos 90 s (l. 157, 160). Isso está definido e é o MU.
- **21:00, cerco:** ele entra a pé pelo portal (não usa `/warp`). Morre sem perder item (l. 158) e sem subir de grau (§3.5, l. 114–115). Às 21:10, volta para a Fonte do canal de origem. Coerente.
- **21:30, Fenda:** se ele estiver morto na hora em que o Colosso morre, "aos pés do herói" (`maps-and-events.md` l. 165) continua sem dizer se é a Fonte ou o ponto da morte. Um prêmio que cabe só em parte continua sem regra. **S3-W6 continua aberto.**

### Cenário 4 (venda de item alto): o que funciona e o que continua aberto
- A loja pessoal com preço em runas (`social-economy.md` §3.6, l. 130–134) é atômica e confere o item anunciado (l. 154). A Runa da Muralha não entra como preço (`items-and-forge.md` l. 139). Sem falha nova.
- Às 21:12, um refino +13 no Bram paga a taxa escolhida pela dona **anterior**, e o dinheiro vai para o cofre da **nova** dona. A taxa pode mudar entre a prévia e a execução, e a falha da forja e o `REPAIR` continuam sem regra. **S3-W7 continua aberto.**
- A Pedra da Vida do atacante paga imposto à dona (S3-I3, aberto).
