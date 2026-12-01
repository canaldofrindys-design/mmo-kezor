# Cross-GDD Review Report

Date: 2026-11-29
GDDs Reviewed: 10 of 10 present (mais `game-concept.md` e `systems-index.md`)
Not read: none
Focus: full (consistência, design como um todo e cenários entre sistemas)
Systems Covered: classes e atributos, combate e skills, progressão, itens e forja, monstros e drops, mapas e eventos, grupo e PK, guildas e guerra, economia social, cerco ao castelo
Registry: `design/registry/entities.yaml` não existe. A consistência foi checada só pela leitura completa dos GDDs. Rodar `/consistency-check` depois para criar o registro.

Pilares usados: P1 "Progressão longa e grind recompensador", P2 "Risco na Forja", P3 "MMO social com servidor autoritativo".
Anti-pilares: não é single-player, não copia conteúdo, "Não é um MU 'facilitado'". Princípios visuais: "O equipamento é o placar", "A runa conta o risco", "Cem heróis, uma leitura".

---

## Consistency Issues

### Blocking

🔴 **C-B1. Quem pode atacar quem no cerco**
- `castle-siege.md` §3.4: "Atacar o próprio lado exige segurar Ctrl".
- `castle-siege.md` §3.9: "não há fogo amigo entre guildas aliadas".
- `guilds-and-war.md` §3.5: o servidor recusa ataque entre membros da mesma guilda.
- `party-and-pk.md` §3.4 lista as recusas de `CanAttackPlayer` sem guilda, aliança nem lado do cerco.
- A checagem por alvo nas skills em área foi mandada para o GDD de skills, que não a define (`combat-and-skills.md`).

Precisa de uma regra única de permissão de ataque (grupo, guilda, aliança, lado do cerco, neutro), com um GDD dono.

🔴 **C-B2. Regras de fundar guilda em conflito e referência a regra que não existe**
- `guilds-and-war.md` §3.1, Formulas e Tuning dizem nível 50, 500 000 e 30 membros. A §3.5 decidiu nível 100 e membros = nível do líder ÷ 10.
- `game-concept.md` diz "guilda até 30". `social-economy.md` §3.5 diz "500 k".
- `guilds-and-war.md` §3.5 cita um bônus de Comando "(§3.4 de classes-and-attributes.md)" que não existe lá.

🔴 **C-B3. O cerco usa recursos de guilda que não existem**
- "Vice" (`castle-siege.md` §3.6): a guilda só tem líder, oficial e membro.
- Aliança: aprovada, mas sem seção em `guilds-and-war.md`.
- Cofre da guilda (`castle-siege.md` §3.7): não existe em `guilds-and-war.md`.
- Líder que sai da guilda: o cerco diz que o castelo fica sem dono. `guilds-and-war.md` §3.2 diz que um oficial assume e a guilda continua.

🔴 **C-B4. O cerco não cabe no canal de 100 jogadores**
- `castle-siege.md` diz que "o cerco inteiro cabe em um canal".
- As regras pedem até 4 alianças com guildas de 20 ou mais membros: no mínimo cerca de 160 pessoas e até cerca de 360.
- Isso afeta a arquitetura de canais.

🔴 **C-B5. Conteúdo do cerco sem dono nos outros GDDs**
- A receita da Pedra da Vida não está em `items-and-forge.md`.
- A Runa da Muralha não tem fonte de drop em lugar nenhum. A Insígnia também não está em `monsters-and-drops.md`.
- O mapa 5 e o portal não estão em `maps-and-events.md`.

### Warnings

⚠️ **C-W1.** `party-and-pk.md` não tem as exceções do cerco (sem PK entre lados, PK sem perda de item na Fortaleza) e não lista `castle-siege` nas dependências.

⚠️ **C-W2.** `maps-and-events.md` §3.6 diz que a morte leva "sempre" à Fonte. O cerco renasce no ponto do lado e na Pedra da Vida.

⚠️ **C-W3.** As regras de `/warp` estão espalhadas.
- O bloqueio para PK (`party-and-pk.md` §3.7) e o bloqueio da Fortaleza (`castle-siege.md` §3.6) não estão em `maps-and-events.md` §3.4.
- O anúncio da Fenda sugere `/warp ESCARPA`, que o PK não pode usar.

⚠️ **C-W4.** `items-and-forge.md` §5 diz que a queda de item do PK "fica para depois". `party-and-pk.md` §3.7 já decidiu 10/25/50%.

⚠️ **C-W5.** `game-concept.md` está desatualizado.
- Diz "Invasão a cada 15 min"; o decidido é toda hora cheia.
- Ainda pergunta pelas faixas do roteiro, que já foram decididas (120–400).

⚠️ **C-W6.** Choque de horário: o cerco começa no sábado às 21:00, e a Invasão também começa às 21:00 (toda hora cheia).

⚠️ **C-W7.** Os nomes e níveis dos monstros diferem entre `maps-and-events.md` §3.1 e `monsters-and-drops.md` §3.1 (Vale 1–20 contra Ossada 22 e Golem 35; nomes da Escarpa).

⚠️ **C-W8.** Referências velhas:
- `monsters-and-drops.md` diz "eventos ainda sem GDD";
- `guilds-and-war.md` cita "GDD de Ranking", que está em `social-economy.md` §3.4;
- o cabeçalho do cerco diz "substitui o objetivo da guerra", mas a guerra por abates continua.

⚠️ **C-W9.** As chances de drop aparecem em três GDDs (`items-and-forge`, `monsters-and-drops`, `combat-and-skills`), e só um tem a decisão "seguir o MU". O dono deve ser `monsters-and-drops.md`.

⚠️ **C-W10.** O peso da Ascensão no ranking foi decidido em `progression.md` §5 ("deve contar"), mas `social-economy.md` ainda dá `400 × renascimentos + nível` como regra.

⚠️ **C-W11.** O quadro de ouro em `social-economy.md` §3.5 não tem estas saídas:
- o custo do renascimento `1 M × (R+1)`;
- o reset da Ascensão;
- as melhorias do castelo;
- a Pedra da Vida.

⚠️ **C-W12.** As tabelas de dependência não batem com o `systems-index.md`.
- As dependências 18↔16, 2↔4, 12↔13 e 4↔15 discordam do índice.
- "Skills (3)" em `party-and-pk.md` deveria ser o sistema 2.
- O cerco e a aliança não têm linha própria no índice.

⚠️ **C-W13.** `combat-and-skills.md` diz que os orbes de drop até o nível 20 são vendidos na loja, mas o catálogo da Tália em `social-economy.md` §3.3 não tem orbes.

⚠️ **C-W14.** As estruturas do cerco só têm vida e defesa. Faltam os dados que a fórmula de combate usa (taxa de defesa). A estátua melhorada regenera 75 000 de vida por segundo.

⚠️ **C-W15.** O nível do líder (100 para fundar, 200 para o cerco) contra o renascimento, que volta ao nível 1. Não está definido o que acontece com o líder que renasce.

---

## Game Design Issues

### Blocking

🔴 **D-B1. Renascimento e Ascensão disputam o fim do jogo** (`progression.md`)
- A Ascensão só ganha experiência no nível 400, e o renascimento volta ao 1.
- Ascensão até o 200 custa cerca de 109 bilhões de experiência, umas 29 vidas inteiras (estimativa).
- O ranking não conta a Ascensão.
- Falta dizer qual dos dois é "o objetivo".

🔴 **D-B2. A progressão não tem conteúdo depois do 120**
- O monstro normal mais alto é 106, e os itens que caem param perto do nível de drop 120.
- Ir do 120 ao 400 contra monstros 106 levaria cerca de 1,1 milhão de abates, umas 900 h, só na primeira vida (estimativa).
- As faixas 120–400 são só nomes.
- As asas (150/220) e o líder 200 do cerco dependem desse conteúdo.

🔴 **D-B3. O ouro de entrada cresce com a curva de experiência; as saídas são fixas**
- **Entrada:** ouro = experiência do dono + 7, com +40% por opção de zen. Uma vida até o 400 rende cerca de 1,9 a 5,7 bilhões (estimativa). A Fenda dá 7,4 M por vitória, 12 vezes por dia. O NPC compra runas por 50 000 sem limite.
- **Saída:** custos fixos e únicos, de 30 mil a 50 milhões.
- **Efeito:** "refinar alto é caro" (P2) deixa de valer em ouro, e o imposto e os custos do cerco perdem peso.

🔴 **D-B4. O cerco não cabe nos 10 minutos nem no canal**
- **Canal:** mesma causa de C-B4.
- **Tempo:** 3 portões de até 3 M de vida e 4 estátuas de até 2,5 M que regeneram 3% por segundo. Depois de um selo, as estátuas voltam cheias. Na prática, o primeiro selo, ou nenhum, decide.

### Warnings

⚠️ **D-W1. Carga de atenção na caça:** cerca de 7 sistemas ativos ao mesmo tempo.
- combate com 10 atalhos e combos;
- poções e mana/vigor;
- loot com 30/90 s e a grade;
- durabilidade;
- ameaça de PvP;
- alcance e buffs do grupo;
- avisos de evento.

O limite confortável é 4. A guerra de guildas "vale em todos os mapas" e pode somar um oitavo.

⚠️ **D-W2. Estratégias dominantes:**
- (a) **Grupo:** o dono sempre recebe a experiência, mesmo longe ou morto, o que abre espaço para leech.
- (b) **Invasão sem nível máximo:** heróis 400 levam o drop garantido do Arauto toda hora.
- (c) **Soberano:** volta a cada 240 s com 20% de Ascendente. Isso dá cerca de 3 Ascendentes por hora contra 0,1% no papel.
- (d) **Guerra combinada:** dá +1 000 no ranking sem limite.
- (e) **Escarpa:** é o único mapa do 80 ao 400.
- (f) **Insígnias:** contam × 5 sem teto, e a inscrição vira corrida de farm ou compra.

⚠️ **D-W3. Morte sem custo contra o anti-pilar "não é um MU facilitado".**
- Morrer não custa nada.
- O PK de nível 400 mata um de nível 20 sem custo, porque a única proteção é o nível 6.
- A decisão "igual ao MU" precisa ser conferida: no MU clássico a morte custa experiência e zen.

⚠️ **D-W4. Penas sem saída:** a pena cai 4% a partir do nível 14. A corrente de asas usa 65 penas e depois não há destino além do NPC.

⚠️ **D-W5. Renascimento do líder:** com membros = nível ÷ 10, o líder que renasce deixa a guilda acima do limite. Isso não está definido.

⚠️ **D-W6. Bola de neve do defensor:** o imposto paga as melhorias, o defensor renasce dentro da muralha e fica com o castelo se ninguém selar. Não há recuperação para quem perde.

⚠️ **D-W7. Fantasia:** cinco "Player Fantasy" ainda estão como `[inferred]`. Também há duas tensões:
- o ranking cita "O equipamento é o placar", mas ignora o equipamento;
- a guilda "não dá bônus", mas o cerco dá poder sobre o servidor.

⚠️ **D-W8. Princípio visual 2:** o cerco tem pedestais e um raio de cura no chão. A art bible reserva os anéis no chão para o refino. Isso precisa de uma regra visual.

---

## Cross-System Scenario Issues

Scenarios walked: 5
1. PK morre na Invasão com a mochila cheia
2. Grupo misto mata o Soberano e cai um Ascendente
3. Selo nos últimos segundos com guerra ativa entre as mesmas guildas
4. Runa ou forja muda um item anunciado na loja ou oferecido na troca
5. PK no top 5 da Fenda com a mochila cheia

### Blockers

🔴 **S3. Selo, inversão de lados e guerra ativa** (cerco, guildas, PK)
- Não está definido o que mais se inverte além das estátuas: pontos de renascer, portões, Pedra da Vida, melhorias e cofre.
- Não está definida a ordem quando o selo conclui no mesmo tick das 21:10:00.

🔴 **S4. Item anunciado que muda no mesmo espaço** (loja pessoal, forja, runas)
- **Problema:** a loja só olhava se o item saiu do lugar. Uma runa que falha transforma o +8 em +0 no mesmo espaço, e o comprador pagava o preço do +8.
- **Corrigido no código em 2026-11-29:** o anúncio guarda como o item estava e sai se ele mudar.
- **Teste:** `ShopTests.ListedItemThatChangesIsUnlisted`.

### Warnings

⚠️ **S1. Queda de item do PK** (PK, mapas, drops). Falta definir:
- onde o item cai (no lugar da morte ou na Fonte);
- se a morte para monstro também sorteia a queda;
- quais itens são "vinculados".

Há também um problema de tempo: o dono de um drop que morreu leva cerca de 35 s para voltar da Fonte, mais que os 30 s de reserva.

⚠️ **S2. Loot do grupo** (grupo, drops)
- Não há regra de loot: qualquer membro pega o Ascendente.
- Não está definido o que acontece quando alguém sai do grupo depois do drop.
- A morte de um membro baixa o bônus sem aviso.

⚠️ **S3b. Pontos em dobro** (cerco, guildas)
- Abates na Fortaleza também contam na guerra por abates.
- O defensor que sai da guilda vira neutro, e não está definido se ele pode ficar num pedestal.
- O cerco e a Invasão começam no mesmo horário.

⚠️ **S5. Prêmio da Fenda para PK** (Fenda, PK, mapas)
- Não está definido onde cai o prêmio de quem já morreu, nem como fica o prêmio que cabe só em parte na mochila.
- Pode surgir um ciclo de "matar o vencedor PK": sem `/warp`, ele demora para voltar, e matá-lo não dá PK e tem 50% de queda.

### Info

ℹ️ S1. Uma guerra combinada pode livrar o PK da queda de item.
ℹ️ S2. No grupo, só o dono ganha ouro.
ℹ️ S4. O imposto do castelo sobre a forja é cobrado mesmo quando a tentativa falha.

---

## GDDs Flagged for Revision

| GDD | Motivo | Tipo | Prioridade |
|-----|--------|------|----------|
| castle-siege.md | permissão de ataque, capacidade, tempo, itens sem dono, inversão indefinida (C-B1, C-B3–B5, D-B4, S3) | Consistência + Design | Blocking |
| guilds-and-war.md | valores velhos, aliança, cofre, vice, bônus de Comando inexistente (C-B2, C-B3) | Consistência | Blocking |
| party-and-pk.md | permissão de ataque, exceções do cerco, morte sem custo (C-B1, C-W1, D-W3) | Consistência + Design | Blocking |
| progression.md | Renascimento × Ascensão, conteúdo depois do 120 (D-B1, D-B2) | Design | Blocking |
| social-economy.md | ouro sem saída que escale, ranking, quadro de ouro (D-B3, C-W10, C-W11) | Design | Blocking |
| combat-and-skills.md | checagem por alvo em área (C-B1) | Consistência | Blocking |
| classes-and-attributes.md | bônus de Comando na guilda (C-B2) | Consistência | Warning |
| maps-and-events.md | renascer por mapa, `/warp`, choque de horário, mapa 5, monstros (C-W2, C-W3, C-W6, C-W7) | Consistência | Warning |
| monsters-and-drops.md | dono das chances de drop, Insígnia e Runa da Muralha (C-W9, C-B5) | Consistência | Warning |
| items-and-forge.md | Pedra da Vida, nota velha do PK (C-B5, C-W4) | Consistência | Warning |
| game-concept.md | Invasão de 15 min, guilda 30, roteiro (C-W5) | Consistência | Warning |

---

## Verdict: FAIL

### If FAIL — required actions before re-running

**Decisões do autor:**
1. Permissão de ataque no cerco (C-B1).
2. Capacidade do cerco: limitar participantes ou criar uma instância especial (C-B4, D-B4).
3. Qual é o objetivo do fim de jogo, Renascimento ou Ascensão, e o peso no ranking (D-B1).
4. Plano de conteúdo depois do 120 antes de ajustar números acima disso (D-B2).
5. Saídas de ouro que escalem, ou runas como moeda principal (D-B3).

**Trabalho mecânico (sem decisão):**
- Atualizar `guilds-and-war.md` com a aliança, o cofre e o vice. O vice pode ser o oficial.
- Pôr os itens do cerco nos GDDs donos.
- Atualizar `game-concept.md`.
- Corrigir as referências velhas e as dependências.

---

## Version History

| Date | Author | Changes |
|------|--------|---------|
| 2026-11-29 | Claude (`/review-all-gdds`) | Primeira revisão cruzada dos 10 GDDs de sistema |
