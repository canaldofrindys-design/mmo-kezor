## Cross-GDD Review Report — 5ª rodada (desde a última revisão)

Data: 2026-11-29 (base: `gdd-cross-review-2026-11-29d.md`)
Escopo: `since-last-review`. Mudaram só `castle-siege.md` e `maps-and-events.md`; foram relidos com os GDDs que eles
tocam (`party-and-pk.md`, `guilds-and-war.md`, `combat-and-skills.md`, `systems-index.md`, `game-concept.md`).
Os outros 8 GDDs não mudaram desde a 4ª rodada, que os revisou por inteiro sem bloqueio.
Registro de entidades: não existe. Rodar `/consistency-check` depois para criar.

---

### Verdict: CONCERNS

Nenhum bloqueio. Os 2 bloqueios da 4ª rodada (dois selos ao mesmo tempo; virada das 21:00) estão resolvidos, e a
estátua destruída não se cura mais. Restam avisos.

### Corrigidos logo depois desta rodada (edições de texto, sem decisão nova)

- S5-W1: as regras de falha do selo agora falam do **selador** (líder ou oficial marcado), incluem desconectar e
  qualquer viagem, e liberam o pedestal central na hora; dois pedidos no mesmo tick: vale o primeiro processado (S5-I5).
- S5-W2: das 21:00 às 21:10, quem entra salvo no mapa 5 e não caiu da batalha aparece na Fonte e entra pelo portal.
- S5-W3: as frases velhas "não ocupa vaga de canal" (mapas §3.9) e "cabe no canal de 100" (Tuning do cerco) foram trocadas.
- S5-W4: o critério de aceite velho da virada das 21:00 saiu.

### Avisos que seguem abertos

- S5-W5: às 21:00 os defensores saem da Fonte e chegam ao portal uns 35–45 s depois dos atacantes. Medir no playtest.
- S5-I1 a S5-I4: ordem do tick das 21:10 (reabrir a Fortaleza comum antes de mandar a nova dona para lá), canal
  escolhido no login contra o canal de origem, ponto de chegada da Fortaleza comum, linha de Fórmulas da estátua.
- Da 4ª rodada, sem mudança: selo tardio (D4-W1), cura forte da estátua (D4-W2), lista automática por nível (D4-W3),
  cores dos lados contra a art bible (C4-W5), data de entrada na guilda (C4-W4), sistema 20 sem GDD (C4-W6),
  game-concept sem o cerco (D4-W4), reinício parcial (só um canal ou só a instância).
- Pendências antigas fora do cerco: inflação de ouro, carga de atenção, Ascensão quase inalcançável, tabelas de
  dependência, chances de drop repetidas nos Tuning Knobs.

### GDDs marcados para revisão

Nenhum com bloqueio. Avisos: castle-siege.md, maps-and-events.md, systems-index.md, game-concept.md e os GDDs das
pendências antigas.

---

Detalhes da 5ª rodada:

---


Data: 2026-11-29
Base: `gdd-cross-review-2026-11-29d.md` (4ª rodada).
Escopo: só o texto que mudou em `castle-siege.md` e `maps-and-events.md`, e os trechos de `party-and-pk.md`,
`guilds-and-war.md`, `combat-and-skills.md`, `systems-index.md` e `game-concept.md` que esse texto toca.
Tipo: consistência + cenário. Nenhum GDD foi editado. Os números de linha são os do `Read` (`cat -n`).

**Resumo:** 0 bloqueios, 5 avisos novos, 5 infos novas.
- S4-B1 (dois selos): **RESOLVIDO**.
- S4-B2 (virada das 21:00): **RESOLVIDO** no ponto que bloqueava a arquitetura (limpeza local, sem transferência em massa).
  Sobra a falha 4 dele (login de quem está na lista e ficou salvo na Fortaleza comum), que agora é aviso (S5-W2).
- S4-W1 (cura da estátua destruída): **RESOLVIDO** (falta só a linha da Formulas).
- C4-W2 / S4-W3 (texto da vaga): **PARCIAL**. A regra nova está certa no cerco e em mapas §3.4, mas a frase antiga
  "não ocupa vaga de canal" continua em `maps-and-events.md` §3.9 e a justificativa "cabe no canal de 100" continua na Tuning do cerco.

---

## Status dos achados da 4ª rodada

| # | Tema | Status | Evidência |
|---|---|---|---|
| S4-B1 | Dois selos ao mesmo tempo | **RESOLVIDO** | `castle-siege.md` §3.5 item 3 (l. 149–150): "**Um selo por vez** [...]: quem começa ocupa o pedestal central, e ninguém mais pode começar outro selo até ele concluir ou falhar. Os pedestais laterais só contam para o lado de quem está selando." Acceptance (l. 280): "Com um selo em andamento, nenhum outro selo começa." Há um só estado de selo, e o mesmo tick com duas donas não existe mais. Sobra: as condições de falha (que liberam a trava) só falam do líder (S5-W1). |
| S4-B2 | 21:00 para quem está na lista e já está na Fortaleza comum | **RESOLVIDO** (o bloqueio); resto vira S5-W2 | `castle-siege.md` §3.6 (l. 181–183): "às 21:00, a Fortaleza comum se esvazia em todos os canais: todos vão para a Fonte de Brasas do mesmo canal, inscritos ou não, e ela fica fechada até 21:10. Os inscritos entram na batalha só pelo portal do Vale." O dono das viagens tem a mesma regra: `maps-and-events.md` §3.4 (l. 107–108): "a Fortaleza comum se esvazia em todos os canais. Quem está lá vai para a Fonte de Brasas do mesmo canal, e o mapa comum fica fechado até 21:10." Acceptance (l. 281). As falhas 1, 2 e 3 do S4-B2 estão fechadas, e a única transferência entre processos continua sendo a do portal. A falha 4 (login às 21:04 de quem está na lista, salvo no mapa 5, sem ter caído na batalha) não foi respondida: a regra de login (l. 114–116) não cobre esse caso. Ver S5-W2. |
| S4-W1 | Estátua destruída volta a se curar | **RESOLVIDO** | `castle-siege.md` §3.3 (l. 110–111): "**Estátua destruída não se cura nem volta** até a inversão ou o fim da batalha [...]. Atacante morto não conta para o raio." Acceptance (l. 279): "estátua destruída não volta até a inversão". O escudo não religa no meio do selo. Resíduo de texto: a Formulas (l. 214) ainda diz só "só sem atacante a até 15 m", sem "vivo" e sem a estátua destruída (S5-I4). |
| C4-W2 / S4-W3 | "Não ocupa vaga" contra "vaga guardada até 21:15" | **PARCIAL** | Corrigido: `castle-siege.md` §3.2 (l. 80–81): "Ela tem limite próprio de 100; o herói mantém a vaga guardada no canal de origem". Edge Cases (l. 232): "com limite próprio; a vaga no canal de origem fica guardada". `maps-and-events.md` §3.4 (l. 106; 109–111): "A instância tem limite próprio de 100"; "Só quem volta depois das 21:15 (por exemplo, reconectando) e acha o canal cheio vai para o canal com mais vagas". Acceptance (l. 283) agora testa o caminho certo. **Ainda aberto:** `maps-and-events.md` §3.9 (l. 210–211): "na batalha, uma instância única que não ocupa vaga de canal (3ª revisão cruzada...)" contradiz a §3.4 do mesmo arquivo. `castle-siege.md` Tuning (l. 254): "Heróis por aliança no cerco \| 25 \| Kezor (decidido: cabe no canal de 100)" (C3-I1). O item 3 do S4-W3 (reinício só de um canal ou só da instância) continua sem regra. Ver S5-W3. |

**Ainda abertos (sem mudança):** D4-W1 (último selo quase inquebrável, selar tarde), D4-W2 (força da cura e raio fora da Tuning; o "morto não conta" foi feito), D4-W3 (lista automática por nível, sem renascimentos), D4-W4 (game-concept sem o cerco), C4-W3 / S4-W4 (seladores fora da §3.5, Formulas, Summary e Acceptance; agora pesa mais, ver S5-W1), C4-W4 (data de entrada do membro), C4-W5 / S4-I6 (cores dos lados), C4-W6 (sistema 20 e 22 sem linha de dependência; `systems-index.md` l. 55 continua "13, 16, 18, 30"), S4-W2 (posição e canal na reconexão durante a batalha), S4-W5 (torres, armas e Pedra depois da inversão), C4-I1 ("contando ataque à distância", l. 109–110), C4-I2 a C4-I8, S4-I1 ("nova dona" quando ninguém selou, `castle-siege.md` l. 184 e `maps-and-events.md` l. 112), S4-I2 a S4-I7, C3-I1 a C3-I8, C3-W3, C3-W6, C-W3, C-W6, C-W9 a C-W16, D3-W2, D3-W3, D3-W5 a D3-W8, S3-W1, S3-W2, S3-W6, S3-W7, S3-I3 a S3-I6 e as pendências antigas fora do cerco (D-W1, D-W2, D-W3, D-W6, D-W7, D-W8, I-1 a I-10).

---

## Bloqueios

Nenhum. As duas correções fecham os dois pontos de estado da 4ª rodada: há um único selo por vez, e a virada das 21:00 é
uma limpeza local de cada canal. Nada abaixo muda a estrutura de estado nem a topologia de processos (canal ×
instância). Os avisos são regras de borda que cabem em uma frase cada.

---

## Avisos

### S5-W1. A trava do selo só é liberada por condições escritas para o líder (efeito da correção do S4-B1). Prioridade alta.

- `castle-siege.md` §3.5 item 3 (l. 149–150): "ninguém mais pode começar outro selo até ele **concluir ou falhar**".
- Item 4 (l. 152): "O selo falha se **o líder** morrer, se mexer, ou se um pedestal ficar vazio."
- Edge Cases (l. 218): "**Líder** desconecta no selo: conta como morte, e o selo falha."
- §3.2 (l. 74–75): o oficial marcado também pode selar. Formulas (l. 211): "com **o líder** vivo". Acceptance (l. 273): "falha se **o líder** morrer".

**Problema:**
1. Antes, um selo "preso" só atrapalhava o lado que selava. Agora ele tranca o pedestal central para todos os lados. Se o
   oficial selador cai (desconecta, morre ou é levado pela inversão), o texto não diz que o selo falha. Lido ao pé da
   letra, o selo do oficial nunca falha por morte ou queda, e a trava fica presa até o fim da batalha: um estado travado.
2. "Se mexer" não diz se conta movimento forçado (teleporte da inversão, saída por `/warp VALE`, que não é proibido a
   partir da Fortaleza). O `/warp` é a forma mais barata de sair do pedestal sem "morrer".
3. Não diz se o selador pode usar skill ou trocar de equipamento sem falhar.

**Por que não é bloqueio:** a estrutura (um estado global de selo) está certa. Falta escrever as condições de liberação
de forma genérica.

**Recomendação:** trocar "o líder" por "o selador" nos itens 2 e 4, na Formulas, no Edge Case e no Acceptance, e escrever
"o selo falha, e o pedestal central fica livre, se o selador morrer, desconectar, sair do mapa ou sair do pedestal por
qualquer motivo, ou se um pedestal lateral ficar sem herói do lado dele". Isso também fecha a parte de texto do C4-W3.

### S5-W2. Login durante a batalha de quem está na lista e ficou salvo na Fortaleza comum (resto do S4-B2, falha 4)

- `maps-and-events.md` §3.4 (l. 114–116): "quem entra no jogo salvo no mapa 5 **sem acesso naquela hora** (fora da lista
  na batalha, ou não sendo da dona fora dela) aparece na Fonte de Brasas. Quem **cai durante a batalha** e volta antes das
  21:10 entra de novo na instância, se ainda estiver na lista."
- l. 107–108: a limpeza das 21:00 tira "quem está lá", ou seja, quem está online.

**Problema:** um defensor da lista sai do jogo dentro da Fortaleza comum às 20:50 (ou na sexta). Ele não é tirado às
21:00, porque está offline. Às 21:04 ele loga. Ele **tem** acesso (está na lista) e **não** caiu durante a batalha. A
regra não cobre o caso, e as duas leituras dão estados ruins: entrar na Fortaleza comum, que está fechada, ou entrar na
instância sem passar pelo portal (o que §3.6, l. 182–183, proíbe: "só pelo portal do Vale"). O mesmo vale para quem
estava online às 21:00 e logou fora antes de ser movido.

**Recomendação:** uma frase em mapas §3.4: "Das 21:00 às 21:10, quem entra no jogo salvo no mapa 5 sem ter caído na
batalha aparece na Fonte de Brasas do canal em que entrou, esteja ou não na lista." É a mesma regra da limpeza das 21:00.

### S5-W3. Restos da frase "não ocupa vaga de canal" (C4-W2 parcial)

- `maps-and-events.md` §3.9 (l. 210–211): "uma instância única que não ocupa vaga de canal".
- O mesmo arquivo, §3.4 (l. 109–111): a vaga fica guardada no canal de origem até 21:15.
- `castle-siege.md` Tuning (l. 254): "(decidido: cabe no canal de 100)".

**Problema:** o mesmo arquivo diz as duas coisas. Quem dimensiona o sistema 20 pelo §3.9 conta 100 vagas livres a mais
por canal durante a batalha. A justificativa da Tuning fala de "canal" quando o limite é da instância.

**Recomendação:** no §3.9 de mapas, trocar por "uma instância única com limite próprio de 100; cada herói mantém a vaga
do canal de origem até 21:15 (§3.4)". Na Tuning do cerco, "cabe na instância de 100". Aproveitar e escrever o item 3 do
S4-W3 (reinício só de um canal ou só da instância).

### S5-W4. A Acceptance ainda tem o critério antigo das 21:00

- `castle-siege.md` Acceptance (l. 284): "Às 21:00, quem não está numa lista de 25 é levado da Fortaleza para a vila."
- Acceptance (l. 281) e §3.6 (l. 181–182): todos saem, "inscritos ou não", para a Fonte do mesmo canal.

**Problema:** os dois critérios passam juntos (a Fonte fica na vila), então não é contradição. Mas o da l. 284 descreve a
regra antiga, não diz o canal e sugere que quem está na lista fica. Um teste escrito por ele não pega um defensor da lista
que continua na Fortaleza comum.

**Recomendação:** apagar a l. 284, ou fundir com a l. 281: "Às 21:00, todos saem da Fortaleza comum de todos os canais
para a Fonte de Brasas do mesmo canal, na lista ou não, e o mapa fica fechado até 21:10."

### S5-W5. A limpeza das 21:00 atrasa os defensores em ~35–45 s (design, para o playtest)

- `castle-siege.md` §3.6 (l. 181–183): todos vão para a Fonte; "os inscritos entram na batalha só pelo portal do Vale".
- `maps-and-events.md` §3.5 (l. 122–123): a troca de mapa "desmonta". §3.2 (l. 71): a pé, dentro da área segura, "no
  máximo 2,2 m/s". §3.1 (l. 46): Fonte em (170, 163); área segura de raio 73,84 m. §3.9 (l. 208–209): o portal fica "ao
  lado dos outros dois portais do portão leste" (os outros estão em (262, 158) e (262, 182), fora da área segura).

**Conta (estimativa):** da Fonte ao portal são ~92 m. Desmontado, ~67 m dentro da área segura a 2,2 m/s dão ~30 s, mais
uns 5 s fora dela. Sem montar de novo, o defensor entra por volta das 21:00:35–21:00:45. Os atacantes podem esperar ao
lado do portal, fora da área segura, e entram às 21:00:00. A recomendação do S4-B2 supunha "uns 20 s, o mesmo que os
atacantes", e isso não vale.

**Por que é aviso:** com ~1 min por portão na melhoria 3 (l. 112–114) e o ponto de renascer dos defensores dentro da
muralha, a defesa chega antes do primeiro portão cair. Não quebra nada, mas é uma vantagem fixa do atacante que o texto
não registra.

**Opções:** (a) aceitar e medir no playtest; (b) a limpeza das 21:00 manda para a Fonte, mas o portal fica a menos de
1 min a pé (já é o caso), e registrar a diferença como esperada; (c) mandar os inscritos do lado defensor para o lado
de fora do portão leste do mesmo canal, não para a Fonte. **Recomendação:** (a), com a medida "hora de entrada do
primeiro defensor" junto da métrica do D4-W1.

---

## Cenário percorrido

**Montagem:** sábado. D é a dona; A e B são atacantes. O herói **H** é de D, está na lista de 25 de D, não é selador e
espera na Fortaleza comum do **canal 2**. O líder de A sela primeiro. Depois da inversão, D tenta selar de novo, e B
também tenta. H cai às 21:09 e volta às 21:20.

| Hora | Evento | Regra aplicada | Resultado |
|---|---|---|---|
| 20:58 | H está na Fortaleza comum do canal 2. O líder de D ainda pode mudar a lista. | `castle-siege.md` §3.2 (l. 70–73): listas até 20:59, travadas a partir das 21:00. §3.1 (l. 54): travas ligadas. | Definido. As estruturas estão paradas (l. 78). |
| 20:59:59 | Um membro de D fora da lista entra pelo portal na Fortaleza comum. | `maps-and-events.md` §3.4 (l. 104): fora da batalha, o portal deixa a dona passar. | Definido. Ele sai no tick seguinte. |
| 21:00:00 | Virada. | `castle-siege.md` §3.6 (l. 181–183); `maps-and-events.md` §3.4 (l. 107–108). | H e o outro membro vão para a Fonte de Brasas do **canal 2**. A Fortaleza comum fecha em todos os canais. A Invasão das 21:00 não acontece (`maps-and-events.md` l. 187). Definido. Um membro da lista que estava offline na Fortaleza comum não é movido; o login dele durante a batalha não tem regra (**S5-W2**). |
| 21:00:00–21:00:40 | H anda da Fonte ao portal, desmontado. A e B já esperavam ao lado do portal e entram na hora. | `maps-and-events.md` §3.5 (desmonta), §3.2 (2,2 m/s). | H entra por volta das 21:00:40 (**S5-W5**). Ao entrar, o servidor guarda o canal 2 e uma vaga nele até 21:15 (l. 109–110). Ele aparece no ponto de D (l. 50). |
| 21:01–21:05 | A quebra os portões e as 4 estátuas. Uma estátua cai às 21:04; D limpa o pátio. | `castle-siege.md` §3.3 (l. 108–111). | A estátua caída não se cura. As feridas se curam só sem atacante **vivo** a até 15 m. O escudo desliga quando a 4ª cai. Definido (S4-W1 fechado). |
| 21:05:00 | O líder de A começa o selo, com 2 de A nos pedestais laterais. | §3.5 itens 2–3 (l. 146–151). | Selo de A em andamento; o pedestal central fica de A. |
| 21:05:10 | O líder de B chega ao topo e tenta começar o selo. Dois de B sobem nos pedestais laterais. | §3.5 item 3 (l. 149–150). | Recusado: "um selo por vez". Os de B nos laterais não contam para A nem impedem A. B só pode matar o selador ou os de A nos laterais. Definido (S4-B1 fechado). |
| 21:05:30 | A conclui. Inversão. | §3.5 item 5 (l. 153–161). | A vira a dona provisória e defensora; D vira atacante; B continua atacante. As 4 estátuas voltam cheias, no nível de melhoria de D (l. 161). H, que estava dentro da área do escudo, vai para o ponto de renascer de D, que agora é um ponto de atacante (l. 156–157). Os portões ficam quebrados. Anúncio (l. 166). Continuam sem regra as torres e as armas (S4-W5) e o tamanho da área do escudo (C4-I6). |
| 21:05:30–21:08:15 | D derruba as 4 estátuas de novo. A defende. | §3.3 (l. 108–111); §3.5 (l. 158). | Possível em ~2,5 min, como na conta do D4-W1. A cura das estátuas restauradas volta a valer contra D e B. Definido. |
| 21:08:20 | O líder de D começa o 2º selo, com H e outro de D nos laterais. | §3.5 itens 2–3. | Selo de D em andamento. |
| 21:08:30 | O líder de B tenta começar outro selo. | §3.5 item 3. | Recusado. Definido. |
| 21:09:00 | **H desconecta** no pedestal lateral. | §3.5 item 4 (l. 152): "se um pedestal ficar vazio". `maps-and-events.md` §3.4 (l. 115–116). | Se H sai do mapa na hora, o pedestal fica vazio e o selo de D falha, e o pedestal central fica livre. O texto não diz se o corpo de H fica alguns segundos no mapa (S4-W2, falha 3). Se o selador fosse o **oficial** e ele caísse, o texto não diz que o selo falha, e a trava ficaria presa (**S5-W1**). |
| 21:09:02 | O líder de B começa o selo. | §3.5 item 3. | Permitido: o selo anterior falhou. Conclui às 21:09:32, antes das 21:10. Se A matar um dos laterais de B, falha. Suponha que **A mata o selador de B** às 21:09:20: o selo de B falha. |
| 21:10:00 | Fim. A tem o selo. | §3.5 item 6 (l. 162–163); §3.6 (l. 184–185); `maps-and-events.md` §3.4 (l. 112–113). | A é a Senhora da Fortaleza. Anúncio. A e aliadas vão para a Fortaleza comum do canal de origem; D e B vão para a Fonte do canal de origem. A Fortaleza comum está "fechada até 21:10": a ordem "reabre e depois recebe a nova dona" no mesmo tick não está escrita (**S5-I1**). H está offline e não é movido. A vaga de H no canal 2 continua guardada até 21:15. As travas da semana acabam (l. 54). |
| 21:15:00 | A vaga guardada de H expira. | `maps-and-events.md` §3.4 (l. 109–111). | Definido. |
| 21:16 | Pós-batalha. | `castle-siege.md` §3.3 (l. 124): estruturas voltam ao nível comprado, com vida cheia. §3.7 (l. 191): imposto só muda 2 h depois. | Definido. O imposto entre 21:10 e 23:10 é o que D escolheu e vai para o cofre de A (S3-W7, aberto). |
| 21:20 | **H reconecta.** Salvo no mapa 5 (posição da instância). | `maps-and-events.md` §3.4 (l. 110–111; 114–115). | H é de D, que não é mais dona: "sem acesso [...] não sendo da dona fora dela" → aparece na Fonte de Brasas. Canal: o canal 2, se tiver vaga; se o canal 2 estiver cheio, o canal com mais vagas (l. 110–111). O texto não diz o que acontece se H escolher outro canal na tela de login (**S5-I2**). Se D tivesse selado por último, H teria acesso e entraria na Fortaleza comum do canal 2 na posição salva da instância; o ponto de chegada da Fortaleza comum não está escrito (C4-I8, S5-I3). |

**Conclusão do cenário:** o caminho todo tem regra para os dois selos, a inversão, a segunda tentativa, a falha por
pedestal vazio e a volta depois das 21:15. Os buracos estão nas bordas: o oficial selador que cai (S5-W1), o login de
quem ficou offline na Fortaleza comum (S5-W2), a ordem de reabertura às 21:10 (S5-I1) e a escolha de canal no login (S5-I2).

---

## Info

- **S5-I1 (ordem do tick das 21:10):** `castle-siege.md` §3.6 (l. 182) e `maps-and-events.md` §3.4 (l. 108): a Fortaleza
  comum fica "fechada até 21:10". No mesmo tick (l. 112–113), a nova dona é mandada para ela. O §3.5 item 6 (l. 163) já
  ordena "primeiro o selo, depois o fim do tempo". Basta acrescentar: "no tick das 21:10:00, o servidor processa o selo, o
  fim da batalha, a reabertura da Fortaleza comum e, por último, a saída da instância". Não é contradição, porque
  "até 21:10" pode ser lido como exclusivo, mas o servidor precisa de uma ordem.
- **S5-I2 (canal escolhido no login):** `maps-and-events.md` §3.4 (l. 110–111) manda quem volta depois das 21:15 para o
  canal de origem ou o de mais vagas. O texto não diz se o canal escolhido na tela de login vale mais que o canal de
  origem, nem se a regra só se aplica a quem estava salvo na instância. É coisa do sistema 20, que não tem GDD (C4-W6).
- **S5-I3 (posição salva da instância):** quem volta depois da batalha com acesso à Fortaleza comum (dona) entra nela na
  posição salva da instância, que pode ser o topo da Torre. Fora da batalha isso não quebra nada (estruturas paradas, l. 78),
  mas vale dizer que a volta usa o ponto de chegada da Fortaleza comum, que ainda não está escrito (C4-I8).
- **S5-I4 (Formulas da estátua):** `castle-siege.md` Formulas (l. 214): "só sem atacante a até 15 m". Falta "vivo" e
  "estátua destruída não se cura". A regra está na §3.3 e na Acceptance, então é só texto.
- **S5-I5 (dois pedidos de selo no mesmo tick):** com a trava, dois líderes no topo podem pedir o selo no mesmo tick,
  logo depois que o selo anterior falha. O servidor autoritativo processa os comandos em ordem, então o primeiro
  processado ganha. Vale escrever "o primeiro pedido processado" para o teste ser determinístico. Também não está escrito
  se um herói de outro lado parado no pedestal central impede o começo do selo.
- **Coerência com os outros GDDs tocados:** `party-and-pk.md` §3.4 passo 3 (l. 91) e passo 5 (l. 94) usam "dentro da
  Fortaleza durante a batalha". Com a Fortaleza comum fechada das 21:00 às 21:10, essa expressão agora só pode significar
  a instância. Melhorou, sem mudança de texto. `guilds-and-war.md` §3.6 (l. 125, travas até 21:10) bate com o cerco (l. 54).
  `combat-and-skills.md` (l. 107–109) não é afetado pelas mudanças. `systems-index.md` (l. 55) e `game-concept.md` seguem
  sem as linhas do sistema 20 e sem o cerco (C4-W6, D4-W4, abertos).

---

Veredito sugerido: CONCERNS
