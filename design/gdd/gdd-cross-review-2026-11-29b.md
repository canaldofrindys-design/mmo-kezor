## Cross-GDD Review Report — 2ª rodada

Data: 2026-11-29 (depois de aplicar as recomendações da 1ª rodada, `gdd-cross-review-2026-11-29.md`)
GDDs revisados: 10 de 10 presentes
Não lidos: nenhum
Foco: completo (consistência, design como um todo e cenários)
Sistemas: classes e atributos, combate e skills, progressão, itens e forja, monstros e drops, mapas e eventos, grupo e PK, guildas e guerra, social e economia, cerco ao castelo
Registro de entidades: não existe. A consistência foi checada só lendo os GDDs. Rodar `/consistency-check` depois para criar o registro.

---

### Verdict: FAIL

Ainda há bloqueios, e quase todos estão no cerco ao castelo (`castle-siege.md`). Fora o cerco, a 1ª rodada foi
resolvida em grande parte: 18 dos 46 achados anteriores estão resolvidos, 12 estão parciais e 16 seguem abertos (quase
todos avisos).

### Bloqueios consolidados (a resolver antes da arquitetura)

Achados que os dois revisores encontraram foram unidos aqui.

| # | Bloqueio | GDDs | Origem |
|---|---|---|---|
| B1 | A fórmula "Dano em área no próprio lado `dano × 0,2`" (Formulas) contradiz "ninguém ataca o próprio lado" (§3.4) e a regra única de `party-and-pk.md` §3.4 | castle-siege | C-B1 |
| B2 | "Lado" não está definido com até 3 alianças atacantes: permissão de ataque, isenção de PK "entre lados opostos", selo do "mesmo lado" e ponto de renascer dependem disso | castle-siege, party-and-pk | C-B2, S-B1 |
| B3 | O cofre é da guilda (`guilds-and-war.md` §3.7) ou do castelo ("A nova dona recebe o cofre", `castle-siege.md` §3.5)? | castle-siege, guilds-and-war | C-B3 |
| B4 | 100 participantes já enchem o canal 1, onde fica a Fortaleza; a lista de 25 da dona nunca é marcada; não está definido o que acontece com quem está dentro às 21:00 e às 21:10 | castle-siege, maps-and-events | C-B4, S-B2 |
| B5 | Com melhorias, o castelo não cai: a estátua na melhoria 3 recupera 75 000 de vida/s, acima do dano estimado de 25 atacantes (~8 900/s); a meta de playtest só cobre as estruturas base | castle-siege | D-B1, C-W9 |
| B6 | Líder que sai ou guilda que se dissolve no meio da batalha: herdeiro indefinido (pode estar fora dos 25 ou offline), aliadas da dona dissolvida, aliada expulsa no meio, quem pode selar | castle-siege, guilds-and-war | S-B3 |

### Ações para a próxima rodada

1. Remover a linha `dano × 0,2` e definir **lado = aliança** (cada aliança atacante é um lado; dono e aliadas são o
   lado defensor), com a isenção de PK valendo entre quaisquer lados diferentes. (B1, B2)
2. Decidir o dono do cofre. Recomendado: cofre da guilda fica com a guilda; o castelo tem só os níveis de melhoria. (B3)
3. Fortaleza numa instância só do cerco (ou vagas reservadas no canal 1); a dona marca os 25 dela na quinta; às 21:00 e
   às 21:10 quem não está na lista vai para a vila. (B4)
4. Meta de playtest para a melhoria máxima, e a estátua só recupera vida fora de combate (ou teto menor). (B5)
5. Travar sair, expulsar, dissolver e mudar de aliança de quinta 12:00 até sábado 21:10; só o líder da guilda principal
   da aliança sela. (B6)
6. Avisos de edição rápida: Summary de guildas (nível 50 / 500 000 / 30), `progression.md` §4 com o ranking antigo,
   "sistema 27" em guildas, Overview de mapas ("nível 1 a 20", "Andarilho"), mapa 5 nas tabelas de viagem.

### GDDs marcados para revisão

| GDD | Motivo | Tipo | Prioridade |
|---|---|---|---|
| castle-siege.md | B1–B6 | Consistência e cenário | Bloqueio |
| guilds-and-war.md | B3, B6; Summary e "sistema 27" velhos | Consistência | Bloqueio |
| party-and-pk.md | B2 (isenção de PK "entre lados opostos") | Consistência | Bloqueio |
| maps-and-events.md | B4; Overview velho, mapa 5 fora das tabelas de viagem | Consistência | Bloqueio |
| progression.md | Ranking antigo na §4; Ascensão quase inalcançável (D-W1) | Consistência e design | Aviso |
| social-economy.md | Inflação de ouro (D-W3); orbes fora do catálogo | Design | Aviso |
| items-and-forge.md, combat-and-skills.md, monsters-and-drops.md | Chances de drop repetidas nos Tuning Knobs; vitais com dois donos | Consistência | Aviso |

---

Os detalhes completos de cada achado, com o texto citado dos dois lados, vêm abaixo: Parte A (consistência) e
Parte B (design como um todo e cenários).

---

# Parte A


Data: 2026-11-29
Lidos por inteiro: os 10 GDDs de sistema, `game-concept.md`, `systems-index.md` e `gdd-cross-review-2026-11-29.md`.
Não há registro de entidades. A checagem foi feita só lendo os textos. Nenhum arquivo foi editado.
Números de linha: valem para o arquivo citado (contagem do `cat -n`). Quando o arquivo começa com cabeçalho, a seção é a referência principal.

Resumo: **4 bloqueios, 16 avisos, 10 infos**. Dos 20 achados de consistência anteriores: 13 RESOLVIDOS, 6 PARCIAIS e 1 AINDA ABERTO.

---

## Status dos achados anteriores

| Anterior | Tema | Status | Evidência agora |
|---|---|---|---|
| C-B1 | Quem pode atacar quem no cerco | **PARCIAL** | `party-and-pk.md` §3.4 virou o dono da "Regra única de permissão de ataque", e `castle-siege.md` §3.4 e `combat-and-skills.md` §3.3 apontam para ela. Ficaram dois buracos: a fórmula "Dano em área no próprio lado `dano × 0,2`" em `castle-siege.md` (Formulas) e a definição de "lado" quando há várias alianças atacantes. Ver C-B1 e C-B2. |
| C-B2 | Fundar guilda: valores em conflito, §3.4 de classes inexistente | **RESOLVIDO** (sobra um aviso) | `classes-and-attributes.md` §3.4 existe e traz o bullet "Guilda". As tabelas Formulas e Tuning de `guilds-and-war.md` mostram "50 → 100" e "30 → nível ÷ 10". `game-concept.md` e `social-economy.md` §3.5 foram atualizados. Sobra o Summary de `guilds-and-war.md` (C-W1). |
| C-B3 | Vice, aliança, cofre, líder que sai | **RESOLVIDO** (com achado novo) | `guilds-and-war.md` §3.6 (aliança), §3.7 (cofre, vice = oficial). `castle-siege.md` Edge Cases: "um oficial assume (`guilds-and-war.md` §3.2)". O cofre ganhou outra contradição, de dono: ver C-B3. |
| C-B4 | O cerco não cabe no canal de 100 | **PARCIAL** | `castle-siege.md` §3.2 limita a 25 por aliança, "no máximo 100, o limite do canal". Só que 100 participantes já enchem o canal 1 inteiro. Ver C-B4. |
| C-B5 | Itens e mapa do cerco sem dono | **RESOLVIDO** (sobram avisos) | Pedra da Vida, Insígnia e Runa da Muralha estão em `items-and-forge.md` §3.4. Os drops estão em `monsters-and-drops.md` §3.1 ("Drops do cerco"). O mapa 5 está em `maps-and-events.md` §3.9. Faltam o mapa 5 nas tabelas de mapas, portais e `/warp` (C-W6) e os dados das torres (C-W9). |
| C-W1 | Exceções do cerco em party-and-pk | **RESOLVIDO** | `party-and-pk.md` §3.5: "a morte foi no cerco, entre lados opostos, dentro da Fortaleza"; §3.7: "nem a morte no cerco dentro da Fortaleza"; o Cerco (29) está na tabela de dependências. |
| C-W2 | A morte "sempre" leva à Fonte | **RESOLVIDO** (sobra texto velho) | `maps-and-events.md` §3.6 ganhou a "Exceção (revisão cruzada...)". O Overview ainda diz "Morrer em qualquer mapa leva de volta à vila" (C-W5). |
| C-W3 | Regras de `/warp` espalhadas | **RESOLVIDO** | `maps-and-events.md` §3.4 lista os bloqueios do PK e da Fortaleza e diz "Este GDD é o dono das regras de viagem". O anúncio da Fenda diz "(quem tem PK vai pelos portais)". Sobra o "atalho do dono" (C-W6). |
| C-W4 | items-and-forge §5: a queda do PK "fica para depois" | **RESOLVIDO** | §5: "**decidido** (10/25/50% por grau, `party-and-pk.md` §3.7)". |
| C-W5 | game-concept desatualizado | **RESOLVIDO** | "toda hora cheia, nível 20+", "guilda com limite pelo nível do líder", roteiro marcado como decidido. |
| C-W6 | Cerco e Invasão às 21:00 | **RESOLVIDO** | `maps-and-events.md` §3.9 ("no sábado, a Invasão das 21:00 não acontece") e `castle-siege.md` Edge Cases batem. |
| C-W7 | Nomes e níveis dos monstros diferentes | **PARCIAL** | A tabela de `maps-and-events.md` §3.1 agora segue o bestiário. O Overview e o "Terreno" ainda trazem "nível 1 a 20" e "Andarilho" (C-W5). |
| C-W8 | Referências velhas (eventos sem GDD, "GDD de Ranking", cabeçalho do cerco) | **RESOLVIDO** (com achado novo) | As três foram corrigidas. Apareceu uma nova: `guilds-and-war.md` cita "sistema 27" para o cerco (C-W4). |
| C-W9 | Chances de drop em três GDDs | **PARCIAL** | `monsters-and-drops.md` §3.1 declara: "Este GDD é o dono das chances de drop". Mas os botões de ajuste continuam repetidos em `items-and-forge.md` §7, `combat-and-skills.md` §7 e `castle-siege.md` Tuning (C-W11). |
| C-W10 | Peso da Ascensão no ranking | **RESOLVIDO** (sobra uma linha) | `social-economy.md` §3.4 traz a fórmula decidida e diz "Este GDD é o dono da fórmula". `progression.md` §4 ainda lista "Ranking `400 × R + nível`" (C-W2). |
| C-W11 | Quadro de ouro incompleto | **RESOLVIDO** | `social-economy.md` §3.5 agora tem o renascimento, o reset da Ascensão, a Pedra da Vida e as melhorias do castelo. |
| C-W12 | Tabelas de dependência contra o índice | **PARCIAL** | 18↔16 resolvido; "Skills (3)" virou "Combate e skills (2)"; o índice ganhou as linhas 29 e 30. Continuam abertos 4↔15 e 12↔13, e há divergências novas (C-W12). |
| C-W13 | Orbes de drop ≤ 20 sem lugar no catálogo da Tália | **AINDA ABERTO** | `combat-and-skills.md` §3.1 agora admite: "⚠️ Hoje o catálogo da Tália (`social-economy.md` §3.3) não tem orbes nem pergaminhos". O catálogo continua sem eles. Ver Info I-1. |
| C-W14 | Estruturas sem dados de combate; estátua regenera 75 000/s | **PARCIAL** | Agora existe "taxa de defesa = defesa" (`castle-siege.md` §3.3, `combat-and-skills.md` §3.3). Ainda dá 3% de 2 500 000 = 75 000/s, e a meta do playtest só cobre as estruturas base. Torres e armas de cerco continuam sem dados (C-W9). |
| C-W15 | Líder que renasce | **RESOLVIDO** | `guilds-and-war.md` §3.5 "Líder que renasce": os membros ficam e o nível 200 é "conferido só na inscrição". |

Cenários anteriores que tocam a consistência:
- **S3 (inversão):** PARCIAL. Agora estão definidos os pontos de renascer, os portões, a Pedra, as melhorias, o cofre e a ordem do tick. Ainda faltam as torres de guarda e as armas de cerco (C-W9), e o cofre virou uma contradição (C-B3).
- **S3b:** PARCIAL. O cerco tira os pontos de guerra, mas `guilds-and-war.md` não registra isso (C-W7).
- **S1 (queda do PK):** RESOLVIDO. O item cai no lugar da morte, também na morte para monstro, e "vinculado" foi definido.
- **S5 (prêmio da Fenda):** PARCIAL. Ver C-W10.

---

## Bloqueios

### C-B1. A fórmula de dano no "próprio lado" contradiz a regra única de ataque
- `castle-siege.md`, Formulas (linha 169): "Dano em área no próprio lado | `dano × 0,2`".
- `castle-siege.md` §3.4 (linhas 107–109): "ninguém ataca o próprio lado, nem com Ctrl. A mesma guilda e as guildas aliadas ficam protegidas em qualquer mapa, inclusive no cerco."
- `party-and-pk.md` §3.4 (linha 90): "mesmo grupo, mesma guilda ou guildas aliadas (...): recusa, **sem exceção** (nem com Ctrl, nem no cerco)".
- **Problema:** a fórmula sobrou da versão antiga (C-B1 anterior). Quem implementa pela tabela de fórmulas vai aplicar dano ao próprio lado, e isso o dono da regra proíbe.
- **Opções:** (a) apagar a linha; (b) trocar para "próprio lado: 0 (recusado pela regra de `party-and-pk.md` §3.4)".

### C-B2. "Lado" não está definido quando há mais de uma aliança atacante, e a permissão de ataque, o PK e o selo dependem disso
- `castle-siege.md` §3.2 (linha 60): "As 3 maiores viram atacantes, junto com as aliadas delas"; linha 62: "no primeiro cerco, todas as atacantes lutam entre si".
- `castle-siege.md` §3.4 (linha 106): "ataca-se o outro lado sem tecla extra"; linha 107: "ninguém ataca o próprio lado".
- `castle-siege.md` §3.5.5 (linha 121): "ela e as aliadas viram defensoras, e as outras viram atacantes".
- `party-and-pk.md` §3.4 (linhas 91–92): as únicas recusas são grupo, guilda, aliança e nível 6; "o resto é permitido. O cerco não abre exceção nenhuma".
- `party-and-pk.md` §3.5 (linha 111): o PK não sobe quando "a morte foi no cerco, entre lados opostos".
- **Problema:** se "lado" quer dizer "todos os atacantes", o cerco cria uma recusa (atacante A contra atacante B, de alianças diferentes) que o dono da regra diz não existir. Também não fica claro se essa morte é "entre lados opostos", ou seja, se dá PK. Se "lado" quer dizer "aliança", então "o outro lado" e a inversão ("as outras viram atacantes") têm de ser reescritos, porque passam a existir até 4 lados. O selo depende da mesma definição ("dois membros do mesmo lado", §3.5.3).
- **Opções:** (a) lado = aliança: alianças atacantes podem se atacar entre si, a morte entre alianças diferentes não dá PK, e `castle-siege.md` §3.4 troca "outro lado" por "outra aliança"; (b) lado = papel (atacante ou defensor): então `party-and-pk.md` §3.4 precisa de uma 6ª recusa, "mesmo lado no cerco", e deixa de dizer "não abre exceção nenhuma". Em qualquer opção, o dono da definição é um só (sugestão: `party-and-pk.md` §3.4, com `castle-siege.md` só citando).

### C-B3. O cofre é da guilda ou do castelo?
- `guilds-and-war.md` §3.7 (linha 128): "Cada guilda tem um cofre de ouro, salvo junto com a guilda". Na linha 129: "Qualquer membro pode depositar ouro".
- `castle-siege.md` §3.5.5 (linha 126): "as melhorias e o cofre não mudam de mãos até o fim da batalha"; §3.5.6 (linha 129): "A nova dona recebe o cofre e os níveis de melhoria do castelo".
- `social-economy.md` §3.5 (linha 115): "imposto do castelo (planejado, vai para o dono, não sai do jogo)".
- **Problema:** pelo texto do cerco, o ouro que os membros da guilda antiga depositaram no cofre dela passa para a guilda vencedora. Isso contradiz o cofre ser da guilda e salvo com ela, e muda quem é dono de um recurso persistente (`Persistência (21)` em `castle-siege.md` Dependencies: "cofre e imposto salvos").
- **Opções:** (a) separar um "tesouro do castelo", que recebe o imposto, paga as melhorias e passa com o castelo, do cofre da guilda, que fica com a guilda (com isso mudam `guilds-and-war.md` §3.7 e `castle-siege.md` §3.7); (b) o cofre é só da guilda e nada passa: apagar "recebe o cofre" e "o cofre não muda de mãos" no cerco; (c) passa só o saldo que veio do imposto, o que exige contabilidade separada no cofre.

### C-B4. 100 participantes já enchem o canal 1, onde fica a Fortaleza
- `castle-siege.md` §3.2 (linhas 64–65): "cada aliança no cerco leva no máximo **25 heróis**. Com a defensora e 3 atacantes, são no máximo 100, o limite do canal".
- `castle-siege.md` Edge Cases (linha 183): "25 por aliança, no máximo 100, cabe num canal. A Fortaleza só existe no canal 1".
- `guilds-and-war.md` Overview (linha 28): "servidor de até 100 pessoas por canal". `game-concept.md`: "todos do canal dividem o mundo".
- `systems-index.md`, linha 20: "Contas, servidores e canais" não tem GDD ("— (`docs/SERVIDOR-*.md`)").
- **Problema:** o limite de 100 vale para o canal, não para o mapa. Com 100 inscritos, qualquer outro herói no canal 1 (no Vale, na Fenda, com loja aberta) passa do limite, ou impede um inscrito de entrar. Os inscritos que estiverem em outros canais precisam trocar para o canal 1, e não existe regra de vaga reservada. A regra de que o cerco depende (capacidade e troca de canal) não tem GDD dono. A meta de 100 no mapa (critério de aceite "16,6 ms ... com 100 jogadores no mapa") também não deixa folga.
- **Opções:** (a) reservar vagas no canal 1 para os inscritos a partir da preparação, ou levá-los para lá na hora; (b) baixar para 20 por aliança (80) e deixar 20 vagas livres; (c) rodar a Fortaleza como instância própria, fora do limite do canal. Em todos os casos, a regra de canal precisa de um dono: um GDD do sistema 20 ou uma seção no cerco que diga o limite e a prioridade.

---

## Avisos

### C-W1. O Summary de guilds-and-war ainda dá as regras antigas de fundar
- `guilds-and-war.md` Summary (linhas 19–20): "Um herói de nível 50 com 500 000 de ouro funda uma guilda (...). A guilda tem até 30 membros".
- O mesmo arquivo, na §3.5 (linhas 95–98) e em Formulas e Tuning: "nível 100 para fundar", "nível do líder ÷ 10 (...) até 80", custo "valor do MU". O mesmo vale para `game-concept.md` ("guilda com limite pelo nível do líder").
- A §3.1 e a §3.2 ("guilda com menos de 30") descrevem o código, mas não dizem isso, ao contrário das tabelas.
- **Opções:** marcar o Summary, a §3.1 e a §3.2 como "código atual", com a regra decidida ao lado, como nas tabelas; ou reescrever o Summary com a regra decidida.

### C-W2. progression.md contradiz a própria decisão sobre a Ascensão e o ranking
- `progression.md` Summary (linha 19): "a partir do primeiro 400, ganha a Árvore da Ascensão". Na §3.1 (linhas 65–66): "Libera ao chegar ao 400 pela primeira vez" e "No 400, toda a experiência de abates vira Ascensão". Na §4 (linha 112): "Ranking | `400 × R + nível`". Na §5: "✅ No 400 a experiência zera e vai toda para a Ascensão".
- O mesmo arquivo, nas Decisões da §3.1 (linhas 75–77): "libera só no nível 400 **depois do último renascimento** (R = 50), não mais no primeiro 400". `game-concept.md`: "Nível 400 → renascimento (até 50) → Árvore da Ascensão".
- O bloco de Decisões diz "ainda não estão no código", mas o Summary e a §4 não avisam que descrevem o código. A §4 também repete uma fórmula cujo dono é `social-economy.md` §3.4 (2d).
- **Opções:** marcar o Summary, a §3.1 e a §4 como "código atual"; ou reescrevê-los com a regra decidida e, na §4, só citar `social-economy.md` §3.4.

### C-W3. Referências internas do cerco que mudaram de lugar
- `castle-siege.md` Dependencies (linha 191): "aliança (nova, §3.9)". Open Questions, item 3: "Aprovada (§3.9)".
- `castle-siege.md` §3.9 (linha 161): "Movida para `guilds-and-war.md` §3.6".
- `castle-siege.md` §3.6 (linha 140): "o PK não perde item na Fortaleza (...) (`party-and-pk.md` §3.5)". A regra da queda de item fica em `party-and-pk.md` §3.7; a §3.5 só tem a exceção do grau de PK.
- **Opção:** trocar por `guilds-and-war.md` §3.6 e por `party-and-pk.md` §3.5 e §3.7.

### C-W4. guilds-and-war.md chama o cerco de sistema 27
- `guilds-and-war.md` Acceptance Criteria, Unclear (linha 200): "⚠️ O cerco entre guildas está no roteiro (sistema 27) e não existe no código".
- `systems-index.md`: 27 é "Mapas e eventos do roteiro"; 29 é "Cerco ao castelo (...) Designed". A §3.5 do próprio arquivo (linha 107) diz "sistema 29".
- **Opção:** trocar por "sistema 29, `castle-siege.md` (Designed)", ou apagar o item, que repete o que a linha 198 já diz.

### C-W5. Texto velho em maps-and-events.md (monstros e morte)
- Overview (linhas 29 e 31): "o Vale, com monstros de nível 1 a 20"; "Morrer em qualquer mapa leva de volta à vila".
- Terreno do Vale (linha 55): "o anel médio (Tecelã e Andarilho a ~120–150 m)". Não existe "Andarilho" no bestiário de `monsters-and-drops.md` §3.1 (lá estão "Ossada Errante (22)" e "Golem de Basalto (35)"), e a Ossada não aparece em nenhum anel.
- Na §3.1 do mesmo arquivo: "Ossada (22), Golem (35)". Na §3.6: "Exceção (...) só o cerco".
- **Opção:** ajustar o Overview e o Terreno para "1 a 35" e "Ossada"; ou dizer em qual anel fica a Ossada.

### C-W6. O mapa 5 e as regras de viagem do cerco ficaram fora das tabelas do dono de viagem
- `maps-and-events.md` §3.4 (linha 101): "**Este GDD é o dono das regras de viagem.** Os outros GDDs só pedem bloqueios".
- `castle-siege.md` §3.6 (linha 142): "O dono tem um atalho a partir do Vale". Edge Cases (linha 181): "Quem sai da guilda durante a batalha é levado para a vila". São regras de viagem novas, que não aparecem em `maps-and-events.md`.
- A tabela de `maps-and-events.md` §3.1 (mapas 1 a 4) não tem o mapa 5: faltam o código de `/warp`, o custo, o nível mínimo, a chegada e a área segura. A tabela de portais (§3.3) não tem a linha Vale → Fortaleza. A lista de NPCs (§3.1) não tem o "Capitão da Fortaleza (NPC novo, na vila)" de `castle-siege.md` §3.1.
- **Opções:** pôr o mapa 5 nas três tabelas de `maps-and-events.md`, com o atalho e o "levado para a vila" na §3.4; ou mudar o texto do cerco para pedir isso explicitamente ao dono.

### C-W7. A exceção de pontos da guerra na Fortaleza não está no GDD da guerra
- `castle-siege.md` §3.6 (linha 141): "abates na Fortaleza durante o cerco não contam pontos numa guerra por abates entre as mesmas guildas".
- `guilds-and-war.md` §3.3.4 (linha 75): "a guerra vale em todos os mapas, menos na área segura da vila"; §3.3.3: "um abate de um membro da guilda inimiga vale 1 ponto".
- **Problema:** o dono da guerra diz que o abate conta, e o cerco diz que não conta.
- **Opção:** pôr a exceção em `guilds-and-war.md` §3.3.4 ("menos na área segura e na Fortaleza durante a batalha").

### C-W8. Quem pode entrar na Fortaleza fora da batalha, e como se montam as listas de 25
- `castle-siege.md` §3.1 (linha 52): "Fora da batalha, o mapa da Fortaleza fica aberto só para a guilda dona **e as aliadas**".
- `castle-siege.md` §3.3 (linhas 70–71): "portal no Vale que só abre para os participantes na hora da batalha e **para a dona** fora dela". `maps-and-events.md` §3.9 (linha 192): "para a guilda dona fora dela".
- A lista de 25 é marcada "Na inscrição, o líder da aliança marca os 25 participantes" (`castle-siege.md` §3.2). Mas a dona "não se inscreve" (mesma seção). Nenhum texto diz quando nem quem marca os 25 da defesa.
- **Opções:** decidir se as aliadas entram fora da batalha e igualar os três textos; definir uma janela (por exemplo, a preparação) em que o líder da dona marca os 25 da defesa.

### C-W9. Estruturas do cerco ainda sem dados para as fórmulas (C-W14 parcial)
- `castle-siege.md` §3.3, tabela de estruturas: "Torres de guarda | 4 | atacam invasores (...); podem ser destruídas" e "Armas de cerco | 2 por lado | (...) dano em área". Nenhuma tem vida, defesa, dano, alcance ou intervalo. `combat-and-skills.md` §3.3 já trata "torres" como alvo, e nenhum GDD diz o que é uma torre que ataca: um monstro (`monsters-and-drops.md`) ou uma entidade nova.
- "Estátua: recuperação de vida | 0% | 1% | 2% | 3%", mas a lista de melhorias só tem custo para "estátua (...) (vida) ou (defesa)". A recuperação não tem custo, ou vem junto sem que o texto diga.
- 2e: na melhoria 3, 3% de 2 500 000 = 75 000 de vida por segundo por estátua. A "Meta do playtest" só fala das estruturas "base". Na inversão, "as estátuas voltam com vida cheia" e as melhorias continuam. Não dá para conferir se 25 heróis passam da recuperação, porque nenhum GDD dá um DPS de referência.
- A inversão (§3.5.5) não diz de quem passam a ser as torres e as armas de cerco.
- **Opções:** dar os números das torres e das armas (ou marcá-las como "fora da 1ª versão"); dizer se a recuperação é uma melhoria própria; pôr a melhoria 3 na meta do playtest.

### C-W10. O prêmio da Fenda no chão usa tempos que o dono dos itens no chão não conhece
- `maps-and-events.md` §3.8 (linha 151): "o prêmio fica no chão aos pés do herói, reservado por 120 s, e some aos 300 s".
- `monsters-and-drops.md` §3.1: "ficam reservados ao dono e ao grupo dele por 30 s e somem após 90 s"; Tuning: "`ReservedSeconds` / `GroundItemSeconds` | 30 / 90 s | decidido". `party-and-pk.md` §3.7: "some aos 90 s como qualquer item no chão".
- **Problema:** é uma exceção de tempo para o mesmo `GroundItem`, sem um dono (2d). Também não está definido o que acontece com o herói que morreu (os pés dele estão na Fonte) nem com o prêmio que cabe só em parte (S5).
- **Opção:** registrar em `monsters-and-drops.md` que os itens de prêmio de evento têm tempos próprios, ou levar esse valor para Tuning, com um dono só.

### C-W11. Os valores de drop continuam repetidos em vários Tuning Knobs (C-W9 parcial)
- `monsters-and-drops.md` §3.1: "**Este GDD é o dono das chances de drop.**"
- Continuam repetidos: `items-and-forge.md` §7 (`ItemChancePerMil`, `AscendedChancePerMil`, `RuneChancePerMil`, `FeatherChancePerMil`, `JewelChancePerMil`, `SecondExcellentPercent`); `combat-and-skills.md` §7 ("Chance de orbe/pergaminho | 1,5% (chefe 30%) | ⚠️ a confirmar com o MU"), sem nota de dono; `castle-siege.md` Tuning ("Drop da Insígnia | 3‰, monstros 80+ | Kezor (proposta)").
- Os valores de hoje são iguais, mas cada um é um botão de ajuste que pode mudar sem o dono.
- **Opção:** tirar esses botões das tabelas de Tuning dos três GDDs e deixar só "ver `monsters-and-drops.md` §7".

### C-W12. Dependências: as tabelas dos GDDs e o índice ainda divergem (C-W12 parcial)
2a, pares que não se espelham:

| Par | Lado A | Lado B | Índice |
|---|---|---|---|
| 4 ↔ 15 | `progression.md` §3.3: "**Dependencies**: combate, classes, grupo" | `party-and-pk.md`: "Progressão e experiência (4) \| este depende" | 15 depende de 4; 4 depende só de 1, 2 |
| 12 ↔ 13 | `monsters-and-drops.md` §3.3: depende de "mapas" | `maps-and-events.md`: "Monstros e drops (11, 12) \| este depende" | 12 depende de 13 **e** 13 depende de 12 (ciclo) |
| 2 ↔ 16 | `party-and-pk.md`: "Combate e skills (2) \| **este fornece**" | `combat-and-skills.md` §6: party-and-pk em "Design" **e** em "Depended on by" | 16 depende de 2 |
| 2 ↔ 18 | `guilds-and-war.md`: "Combate e skills (2) \| depende deste" | `combat-and-skills.md` §6: guilds-and-war só em "Depended on by" | 2 não depende de 18 |
| 18 ↔ 19 | `guilds-and-war.md`: "Ranking (19) \| depende deste" | `social-economy.md`: "Guildas (18) \| **este fornece** \| ranking de guildas" | 19 depende de 18 |
| 4 → 19 | `social-economy.md` Dependencies não tem Progressão (4) | o ranking usa renascimentos, nível e Ascensão | 19 depende de 4 |
| 17 ↔ 29 | `castle-siege.md`: "Economia social (17) \| este fornece \| imposto" | `social-economy.md`: "Cerco ao castelo \| depende deste \| imposto" | 29 não lista 17 |
| 29 ↔ 2, 11/12, 6 | `castle-siege.md` depende de Monstros e drops e da Forja, e não lista Combate | `combat-and-skills.md` §6: castle-siege em "Depended on by"; `monsters-and-drops.md` §3.3 não lista o cerco como dependente | 29 depende de 13, 16, 18, 30 (sem 2, 6, 11, 12) |
| 1 ↔ 18 | `guilds-and-war.md`: "Classes e atributos (1) \| este depende \| Comando" | `classes-and-attributes.md` §3.3 Dependents não lista guildas | 18 depende só de 13 |
| 12 → 16 | `party-and-pk.md`: "Monstros e drops (11, 12) \| este depende" | `monsters-and-drops.md` §3.3 Dependents não lista grupo/PK | 15/16 não listam 12 |

Também: `progression.md` §6 lista `items-and-forge.md` como dependência, mas a §3.3 do próprio arquivo não lista. `castle-siege.md` não tem linha para a Aliança (30), que está na linha 18 do índice, e não tem linha para Canais (20), de que o C-B4 depende.
**Opção:** escolher um sentido por par (dica: quem chama a API depende de quem a fornece) e corrigir as três fontes de uma vez.

### C-W13. Cerco e grupo entre lados
- `party-and-pk.md` §3.4 (linha 90): "mesmo grupo (...): recusa, **sem exceção** (...) nem no cerco". `party-and-pk.md` §3.2: o grupo divide experiência, loot e buffs. `party-and-pk.md` §3.1: o convite "não exige distância nem o mesmo mapa".
- `castle-siege.md` §3.4: "ataca-se o outro lado sem tecla extra". Nenhum texto do cerco fala de grupo.
- **Problema:** dois heróis de lados opostos no mesmo grupo ficam imunes um ao outro e dividem os buffs de grupo na Fortaleza. Os dois GDDs concordam que o ataque é recusado, mas o cerco não prevê esse caso.
- **Opções:** desfazer, no início da batalha, os grupos que juntam lados diferentes; ou recusar, no cerco, o convite entre lados.

### C-W14. Um critério de aceite do cerco não pode ser testado no cenário dele
- `castle-siege.md` Acceptance Criteria: "Matar entre lados não dá PK; matar neutro dá".
- `castle-siege.md` §3.4 (linha 112): "não há neutros lá dentro". O Edge Case "Herói em dois lados" diz que quem sai da guilda "é levado para a vila". Fora da batalha, a Fortaleza só tem a dona (e as aliadas, C-W8), que não podem se atacar.
- **Problema (2f):** não existe neutro na Fortaleza, então a segunda metade do critério nunca acontece ali. Fora dela, ela só repete a regra comum do PK.
- **Opção:** trocar por "Matar entre lados não dá PK; matar o mesmo herói fora da Fortaleza dá PK".

### C-W15. Os vitais têm dois donos, e o índice se contradiz
- `systems-index.md`, linha 3: "Vitais (...) | — (dentro de combat-and-skills)". Em "Next Systems to Document" (linha 93): "~~Vitais~~ (em classes-and-attributes)".
- `classes-and-attributes.md` §1 Scope e §4 têm vida, mana, AG e SD. `combat-and-skills.md` §4 repete as mesmas fórmulas.
- Diferenças: a recuperação de mana é "⚠️ intervalo de 3 s a confirmar" em `classes-and-attributes.md` §4 e "✅ MU" em `combat-and-skills.md` §4. Para a vida, classes diz "(poção, opção de item ou bônus)" e combat diz "(poções, opções, descanso)". O "descanso" não existe em nenhuma regra.
- **Opção:** escolher um dono para os vitais (o índice aponta para combat), deixar o outro só citando e igualar o status de verificação.

### C-W16. Base do fator de custo da Arma do Vórtice
- `items-and-forge.md` §3.1, "Custo que escala": "`fator = 1 + nível de drop do item ÷ 50`" multiplica "o custo da Arma do Vórtice".
- A receita do Vórtice (mesma seção) usa vários itens: "equipamentos +4~+8 + 1 Cristal". Não está definido de qual item vem o "nível de drop", nem o do item que resulta.
- 2e: o fator do refino e do conserto tem um item só, então fecha. No Vórtice, não.
- **Opções:** usar o maior nível de drop entre os itens usados, a média deles, ou o nível do item que resulta.

---

## Info

- **I-1 (C-W13 anterior, aberto):** `combat-and-skills.md` §3.1 e §7 (`ShopDropLevel` 20) contra o catálogo da Tália em `social-economy.md` §3.3, que não tem orbes nem pergaminhos. O próprio combat já marca o problema. Falta decidir: pôr os orbes e pergaminhos no catálogo, ou mudar o valor.
- **I-2:** `castle-siege.md` §3.3 diz "alvos sem esquiva" e também "A taxa de defesa é igual à defesa". Na fórmula de `combat-and-skills.md` §3.1, a taxa de defesa só serve para o acerto (`1 − TD/TA`) e para o redutor PvM ×0,3. "Sem esquiva" e TD = defesa se contradizem no primeiro uso. Com TD de 100 a 550 e a TA de heróis acima do nível 200, o efeito prático é nenhum. Vale escrever "acerto sempre; a TD só entra no redutor PvM".
- **I-3:** o critério de aceite "16,6 ms por quadro com 100 jogadores no mapa" (`castle-siege.md`) usa um orçamento de cliente a 60 fps. O servidor roda a 10 Hz (`systems-index.md`, linha 22). Vale dizer se o teste é do servidor ou do cliente.
- **I-4:** `castle-siege.md` §3.5.2 diz "O líder de uma guilda atacante" e a §3.5.5 diz "a guilda do líder vira a dona provisória". Não está dito se o líder de uma guilda aliada, que não é a principal, pode selar e virar dona. `guilds-and-war.md` §3.6 diz "A guilda que cria a aliança é a principal".
- **I-5:** a Pedra da Vida é "vinculado" (`items-and-forge.md` §3.4) e só "o líder atacante ou um oficial" a coloca (`castle-siege.md` §3.6). Quem forja tem de ser o líder ou um oficial, porque a pedra não se troca. Além disso, ela é forjada no Bram, que cobra o imposto do castelo (§3.7): o atacante paga imposto ao defensor.
- **I-6:** `party-and-pk.md` Summary e Overview: "pode ser atacado por outro que não seja do seu grupo" e "O PvP é livre fora da vila". Os dois estão desatualizados, porque guilda e aliança agora também protegem (§3.4).
- **I-7:** `combat-and-skills.md` §3.3: o dano em área contra heróis "segue o redutor do cerco". Não há redutor definido para o PvP fora do cerco. Vale registrar se fica ×1.
- **I-8:** `items-and-forge.md` Version History cita "itens do cerco (§3.6)", mas a seção é a §3.4. A §4 ainda dá o custo do refino superior sem o fator (`2 kk × (alvo − 9)`), e a §3.1 tem a versão com o fator.
- **I-9:** `maps-and-events.md` Acceptance "✅ Morrer em qualquer mapa leva à Fonte do Vale" e `social-economy.md` Acceptance "✅ O ranking ordena por `400 × renascimentos + nível`" descrevem o código. Os itens de Definition of Done de cada um não incluem a regra nova (renascer próprio do cerco, peso da Ascensão).
- **I-10:** `game-concept.md`: "4 mapas jogáveis, 5 mapas no roteiro". A Fortaleza (mapa 5, Designed) e os eventos Vigília e Arena (`systems-index.md`, linha 27) ficam fora dessa contagem.

---

# Parte B


Data: 2026-11-29
Base: o texto atual dos 10 GDDs de sistema, `game-concept.md` e `systems-index.md`. A 1ª rodada está em `gdd-cross-review-2026-11-29.md`.
Os números de horas e de dano são estimativas feitas com as fórmulas dos GDDs. Não vêm de medição.
A regra do autor foi respeitada: ser punitivo como o MU não conta como defeito, a não ser que quebre algo.

Os IDs da 1ª rodada aparecem com o prefixo "R1" (ex.: R1 D-B1). Os achados novos usam D-B1.., D-W1.., S-B1.., S-W1.., S-I1..

---

## Status dos achados anteriores

### Design: bloqueios da 1ª rodada

| ID | Achado | Status | Evidência e o que falta |
|---|---|---|---|
| R1 D-B1 | Renascimento e Ascensão disputam o fim do jogo | **RESOLVIDO** (gerou o D-W1 novo) | `progression.md` §3.1, "Decisões da revisão cruzada": "A Ascensão é a etapa seguinte: libera só no nível 400 **depois do último renascimento** (R = 50)". O ranking passa a ser `400 × R + nível + 100 × nível de Ascensão`. Os dois sistemas não disputam mais a mesma experiência. Efeito colateral: ver D-W1 (a Ascensão fica fora do alcance). Resta texto velho no mesmo GDD: §3.1 "Libera ao chegar ao 400 pela primeira vez" e §4 "Ranking `400 × R + nível`" (é o código atual, mas pode confundir). |
| R1 D-B2 | Sem conteúdo depois do 120 | **PARCIAL** | Decidido congelar: "curva de experiência, taxa do servidor e drops acima do nível 120 ficam congelados até os mapas do roteiro [...] terem GDD" (`progression.md` §3.1; `maps-and-events.md` §3.9). As faixas 120–400 têm nomes e ids (6 a 10). Faltam monstros, drops e a meta de horas. Sistemas já desenhados ainda dependem desse conteúdo: asas 150/220 (`items-and-forge.md` §3.1), Insígnia e Runa da Muralha só de "monstros de nível 80 ou mais" (`monsters-and-drops.md` §3.1). Hoje isso quer dizer só a Escarpa e a Fenda. Nova preocupação de curva: ver D-W2. |
| R1 D-B3 | O ouro que entra cresce com a curva; as saídas são fixas | **PARCIAL** (rebaixado a aviso, ver D-W3) | Entrou o fator `1 + nível de drop ÷ 50` na forja, na Arma do Vórtice e no conserto (`items-and-forge.md` §3.1). O quadro de ouro ficou completo (`social-economy.md` §3.5). As runas viraram preço na loja pessoal (§3.6). Mas o fator para em cerca de 3,5, porque o nível de drop está congelado perto de 125. Um +15 custa `12 kk × 3,5 ≈ 42 M`. Os 50 renascimentos somam 1,275 bilhão. Uma vida até o 400 rende cerca de 1,9 a 5,7 bilhões (estimativa da R1, conferida). As saídas de ouro continuam perto de 1% da entrada. O ouro do NPC por runa (50 000, sem limite) continua. |
| R1 D-B4 | O cerco não cabe nos 10 minutos nem no canal | **PARCIAL** | Canal: "cada aliança no cerco leva no máximo **25 heróis** [...] no máximo 100, o limite do canal" (`castle-siege.md` §3.2). Mas a Fortaleza "só existe no canal 1", que também tem os jogadores comuns (ver S-B2). Tempo: há meta de playtest só para as estruturas **base** (§3.3: "25 atacantes [...] quebram um portão base em cerca de 2 minutos e as 4 estátuas base em cerca de 3 minutos"). Com melhorias, o castelo não cai (ver D-B1). |

### Design: avisos da 1ª rodada

| ID | Achado | Status | Evidência |
|---|---|---|---|
| R1 D-W1 | Carga de atenção na caça (~7 sistemas) | **ABERTO** | Nada mudou no loop de caça. Agora há 24 Invasões e 12 Fendas por dia (`maps-and-events.md` §3.9), um aviso a cada 40 min em média, e o PK perde item (`party-and-pk.md` §3.7). Ver D-W6. |
| R1 D-W2a | Grupo: o dono sempre recebe a experiência, mesmo longe ou morto (leech) | **ABERTO** | `party-and-pk.md` §3.3: "Ele sempre entra na divisão, mesmo longe ou morto." |
| R1 D-W2b | Invasão sem nível máximo | **ABERTO** | Entrou só o nível mínimo 20 (`maps-and-events.md` §3.9). O Arauto continua com "item garantido com 20% de Ascendente" (§3.7), 24 vezes por dia. |
| R1 D-W2c | Soberano a cada 240 s com 20% de Ascendente | **ABERTO** | `monsters-and-drops.md` §3.1: Soberano "240 s"; "Ascendente [...] chefe 20%". Isso dá cerca de 3 Ascendentes por hora, 72 por dia num só ponto, contra 0,012% por abate comum. |
| R1 D-W2d | Guerras combinadas dão +1 000 no ranking sem limite | **ABERTO** | `guilds-and-war.md`, Edge Cases: "Não há limite de guerras por dia." |
| R1 D-W2e | A Escarpa é o único mapa do 80 ao 400 | **PARCIAL** | O roteiro foi definido e congelado. Mas os itens do cerco também saem só de monstros 80+, o que piora a concentração na Escarpa. |
| R1 D-W2f | Insígnias contam × 5 sem teto | **ABERTO** | `castle-siege.md` §3.2: `insígnias × 5 + membros + nível do líder ÷ 4`. A Insígnia é "trocável". Não está escrito se ela é consumida na entrega. |
| R1 D-W3 | Morte sem custo contra o anti-pilar "não é um MU facilitado" | **PARCIAL** (decisão do autor) | `party-and-pk.md` §3.7: "Morte comum não custa nada. Fica como está." O PK ganhou custo (queda de item, sem `/warp`). O desvio do MU clássico (perda de experiência e zen) está decidido, mas não está registrado como exceção ao anti-pilar no `game-concept.md`. |
| R1 D-W4 | Penas sem destino depois da corrente de asas | **ABERTO** | `items-and-forge.md` §3.1: a pena cai a 4% do nível 14 em diante, e a corrente usa 65. Não apareceu outro uso. |
| R1 D-W5 | Líder que renasce deixa a guilda acima do limite | **RESOLVIDO** | `guilds-and-war.md` §3.5: "Os membros que já estão na guilda ficam. A guilda só aceita novos convites quando couber no limite novo." |
| R1 D-W6 | Bola de neve do defensor | **ABERTO, e pior** | Ficou mais grave com os números da §3.3. Promovido a bloqueio: D-B1. |
| R1 D-W7 | Fantasia `[inferred]` e tensões | **ABERTO** | Cinco Player Fantasy continuam `[inferred — confirm]`: `progression.md` §2, `items-and-forge.md` §2, `monsters-and-drops.md` §2, `combat-and-skills.md` §2 e `classes-and-attributes.md` §2. O ranking ainda cita "pilar 'O equipamento é o placar'" (`social-economy.md` Player Fantasy) e ignora o equipamento. |
| R1 D-W8 | Anéis de chão reservados ao refino contra a Pedra da Vida e os pedestais | **ABERTO** | `castle-siege.md` não traz regra visual para os pedestais nem para a área de cura de 3 m. Só cita o título e o estandarte (§3.7). |

### Cenários da 1ª rodada

| ID | Achado | Status | Evidência |
|---|---|---|---|
| R1 S3 (bloqueio) | Selo, inversão e tick das 21:10 | **RESOLVIDO** | `castle-siege.md` §3.5, itens 5 e 6: os pontos de renascer trocam, os portões ficam como estão, a Pedra da nova defensora some, e as melhorias e o cofre não mudam até o fim. "No mesmo tick, o servidor processa primeiro o selo e depois o fim do tempo." Problemas novos com 3 alianças atacantes: ver S-B1. |
| R1 S4 (bloqueio) | Item anunciado que muda no mesmo espaço | **RESOLVIDO** | `social-economy.md` Edge Cases: "o anúncio guarda como o item estava e sai se ele mudar. A compra também confere." |
| R1 S1 | Queda de item do PK | **PARCIAL** | Definido: o item cai onde o herói morreu, a morte para monstro também sorteia, e "vinculado" quer dizer `Bound` (`party-and-pk.md` §3.7). Falta o tempo: a reserva de 30 s contra a volta da Fonte (vale para qualquer drop do dono que morre). |
| R1 S2 | Loot do grupo | **ABERTO** | `party-and-pk.md` §3.2: "todo item que cai fica reservado ao dono e ao grupo dele". Continua sem regra de loot e sem regra para quem sai do grupo depois do drop. A morte de um membro baixa o bônus sem aviso. |
| R1 S3b | Pontos em dobro e choque de horário | **RESOLVIDO** | Abates na Fortaleza não contam na guerra (`castle-siege.md` §3.6). Quem sai da guilda é levado à vila (Edge Cases). A Invasão das 21:00 de sábado não acontece (`maps-and-events.md` §3.9). |
| R1 S5 | Prêmio da Fenda para PK | **ABERTO** | O anúncio agora diz "(quem tem PK vai pelos portais)" (`maps-and-events.md` §3.8). Continua sem regra: o prêmio de quem está morto, o prêmio que cabe só em parte na mochila e o ciclo de "matar o vencedor PK". |
| R1 S1 info | A guerra combinada livra o PK da queda | **ABERTO** | `party-and-pk.md` §3.7: "A morte por guerra de guildas não faz o PK perder item". As guerras não têm limite. |
| R1 S2 info | No grupo, só o dono ganha ouro | **ABERTO** | Sem mudança. |
| R1 S4 info | Imposto da forja cobrado na falha | **ABERTO** | `castle-siege.md` §3.7 e Formulas não falam da falha. |

**Resumo:** 26 itens: 5 resolvidos, 6 parciais e 15 abertos. Um dos abertos, R1 D-W6, foi promovido a bloqueio (D-B1).

---

## Design — Bloqueios

### D-B1. Com melhorias, o castelo não pode ser tomado (bola de neve que fecha o loop do cerco)

- **Sistemas:** cerco, guildas (cofre), economia.
- **Texto:**
  - `castle-siege.md` §3.3, estátua: "2 500 000 / 550" com "Estátua: recuperação de vida | 0% | 1% | 2% | 3%", e "A recuperação da estátua é % da vida máxima por segundo".
  - Meta do playtest só para a base: "25 atacantes bem equipados quebram um portão base em cerca de 2 minutos e as 4 estátuas base em cerca de 3 minutos".
  - "Durante a batalha: não há melhoria nem conserto". Depois de cada selo, "As estátuas voltam com vida cheia".
- **Conta (estimativa):**
  - Pela meta, o dano total dos 25 atacantes contra as estátuas é cerca de `4 × 400 000 / 180 s ≈ 8 900 por segundo`.
  - Estátua com melhoria 1: recupera `1% × 750 000 = 7 500 por segundo`. Sobra um dano líquido de cerca de 1 400 por segundo, e as 4 estátuas levam cerca de 36 min.
  - Melhoria 2: recupera `26 000 por segundo`. Melhoria 3: recupera `75 000 por segundo`. As duas são imortais para o grupo da meta.
  - Portão com melhoria 3 (3 M de vida): pela meta (cerca de 4 200 de dano por segundo), leva cerca de 12 min, e são 3 portões em sequência.
  - Custo para travar as 4 estátuas na melhoria 1: 12 Runas da Muralha e 4 M de ouro, que saem do cofre que o próprio imposto enche.
- **Efeito:**
  - Na 1ª ou 2ª semana, o dono fica com o castelo para sempre.
  - A inscrição, as Insígnias e a Pedra da Vida perdem sentido para os atacantes.
  - Vai contra o pilar 3 (MMO social) e contra a decisão do autor de que "a batalha fica em 10 minutos".
  - No MU são 2 h de batalha, e por isso os números do MU funcionam lá. Com 10 min, eles quebram.
- **Opções:**
  1. Ajustar a recuperação e a vida das melhorias **à janela de 10 min**, e não só a base. Exemplo: a recuperação nunca passa de cerca de 25% do dano previsto dos atacantes.
  2. Ligar a recuperação só fora de combate (por exemplo, depois de 10 s sem levar dano).
  3. Limitar a melhoria por semana (um nível por cerco) e gastar um nível a cada derrota.
  4. Manter a regra do MU e aumentar a batalha (decisão contrária à do autor).
- **Recomendação:** 1 + 2. A meta de playtest da §3.3 passa a valer para a melhoria máxima. Assim fica igual ao MU na forma e cabe em 10 min.

---

## Design — Avisos

### D-W1. Ascensão só depois de R = 50: conteúdo que quase ninguém alcança
- `progression.md` §3.1: "libera só no nível 400 **depois do último renascimento** (R = 50)".
- **Conta (estimativa):** cada vida do 120 ao 400 contra monstros 106 leva cerca de 1,1 milhão de abates (R1). São 50 vidas.
  O bônus de 500 × R pontos acelera, mas não muda a ordem de grandeza.
- **Efeito:** 45 nós, 207 ranks e o ramo de classe (`progression.md` §3.1) ficam fora do alcance de quase todos.
  O peso `100 × Ascensão` no ranking só conta para esses poucos.
  Os heróis que já tinham Ascensão "mantêm o que já ganharam" e ficam com uma vantagem que um jogador novo não consegue ter por anos.
- **Opções:** (a) liberar a Ascensão em R = N configurável (ex.: 10 ou 20); (b) manter 50 e aceitar a Ascensão como meta de prestígio; (c) resetar a Ascensão antiga.
- **Recomendação:** (a). Ela mantém a ordem "Renascimento primeiro" e deixa a meta de horas por faixa decidir o N.

### D-W2. Curva de dificuldade acima do 120: o poder no mesmo nível varia até 10 vezes
- `progression.md` §3.1: o herói volta ao nível 1 "com os atributos base da classe e `500 × renascimentos` pontos livres".
- No nível 150, um herói tem cerca de 700 a 1 000 pontos com R = 0 e mais de 25 000 com R = 50.
- Os mapas 120–400 estão congelados até ter "uma meta de horas por faixa", mas uma faixa de nível não define o poder.
  Um mesmo monstro não pode ser ajustado para R 0 e R 50 ao mesmo tempo.
- O mesmo vale hoje para a Invasão (nível 20+): um herói de nível 20 com muitos renascimentos mata o Arauto (6 000 de vida) na hora e leva o drop garantido.
- **Opções:** (a) a meta de horas por faixa também por grupo de R (0–9, 10–29, 30–50); (b) mapas ou eventos com exigência de R (no estilo MU de servidor privado); (c) limitar os pontos do renascimento.
- **Recomendação:** (a) + (b). Entram no GDD de cada mapa do roteiro antes do degelo da tuning.

### D-W3. Inflação de ouro (resto da R1 D-B3)
- O fator de nível ajuda, mas fica preso perto de 3,5 enquanto o conteúdo acima do 120 está congelado.
- As saídas listadas em `social-economy.md` §3.5 (renascimento, Pedra da Vida 5 M, melhorias de 1 a 3 M, reset da Ascensão) ficam perto de 1% da entrada.
- O imposto "vai para o dono, não sai do jogo" e concentra o ouro na guilda do castelo.
- O efeito é parecido com o MU (o zen infla e a joia vira moeda). Com as runas como preço (§3.6), o pilar 2 continua valendo **em runas**.
- **Opções:** (a) aceitar de forma explícita que as runas são a moeda principal e o ouro é secundário (registrar no `game-concept.md`); (b) saída proporcional, como uma taxa na loja pessoal ou um custo de `/warp` por nível; (c) limite diário de runas vendidas ao NPC.
- **Recomendação:** (a) + medir no playtest (o relatório de ouro já está no Definition of Done de `social-economy.md`).

### D-W4. Inscrição no cerco: dominada por Insígnia comprada e pelo Comandante
- A Insígnia vale × 5, é trocável e não tem teto (R1 D-W2f, aberto).
- O termo "membros da guilda" favorece o Comandante líder: "`Comando ÷ 10` vagas além de `nível ÷ 10`, até 80" (`classes-and-attributes.md` §3.4). Os outros líderes chegam a 40 no 400.
- Só 25 por aliança entram na batalha, então o tamanho acima de 25 serve só para pontuar.
- **Opções:** teto de Insígnias por guilda; contar os membros só até 25; usar a Insígnia como desempate.
- **Recomendação:** teto de Insígnias e escrever que a Insígnia é consumida na entrega, com ou sem vitória.

### D-W5. Sábado 21:00 deixa a maior parte do servidor sem nada
- No máximo 100 heróis entram no cerco (25 por aliança), e a Invasão das 21:00 de sábado foi cancelada (`maps-and-events.md` §3.9).
- Numa guilda de até 80 membros, mais de 55 ficam de fora. Os jogadores sem guilda também.
- O pico social da semana exclui a maioria. Isso pesa no pilar 3.
- **Opções:** mover a Invasão para 21:10 ou 21:15 no sábado (em vez de cancelar); um evento de "espectador" ou de apoio no Vale; passar o cerco para outro canal (ver S-B2).
- **Recomendação:** remarcar a Invasão de sábado para 21:15 nos outros canais e no canal 1.

### D-W6. Carga de atenção (resto da R1 D-W1)
- Na caça estão ativos, ao mesmo tempo:
  - combate com 10 atalhos, combo ou fluxo;
  - poções Q W E R, mana e AG;
  - loot com 30/90 s e a grade;
  - durabilidade;
  - ameaça de PvP livre, agora com queda de item para o PK;
  - alcance de 25 m e buffs do grupo;
  - 36 avisos de evento por dia;
  - guerra por abates "em todos os mapas".
- São de 7 a 8 sistemas, acima do limite de 4.
- É fiel ao MU, mas a HUD (sistema 23, sem GDD) precisa de prioridade.
- **Recomendação:** GDD de HUD com uma hierarquia de alertas (ex.: só os eventos da faixa do herói pedem atenção, e os outros vão para o log) e o loot do grupo automático (S-W1).

### D-W7. Positivo demais sem recuperação: Fenda, Soberano e Arauto
- A Fenda premia "os 5 primeiros do placar" de dano (`maps-and-events.md` §3.8), e o Soberano e o Arauto dão 20% de Ascendente a quem causa mais dano.
- O mais forte sempre leva. Não há prêmio por participação nem ajuda para quem chega atrasado.
- Isso soma com R1 D-W2b e D-W2c (ainda abertos).
- **Opções:** sorteio ponderado por contribuição; teto de prêmios por herói por dia; Invasão com nível máximo (ex.: R = 0 e nível até 120).
- **Recomendação:** nível ou R máximo na Invasão, e um teto diário de drops de chefe com Ascendente por herói.

### D-W8. Fantasia e pilares: falta registrar os desvios
- O `game-concept.md` §Core Loop e §Retention Hooks não citam o cerco nem a aliança, que viraram o ápice social (`castle-siege.md` Overview: "o ápice do PvP organizado").
- A guilda "não dá bônus de atributo" (`guilds-and-war.md` Overview). O cerco dá poder econômico sobre o servidor inteiro (imposto). Isso é coerente com o MU, mas a fantasia da guilda precisa dizer isso.
- A morte sem custo (R1 D-W3) é uma exceção decidida ao anti-pilar "não é um MU facilitado" e não está escrita no concept.
- **Recomendação:** trabalho mecânico. Atualizar o concept com o cerco no loop semanal e uma linha de "exceções decididas ao anti-pilar".

---

## Cenários (lista)

1. **Selo final com 3 alianças atacantes, AoE, PK e o líder que sai da guilda** (cerco, PK, guildas, combate). Bloqueios S-B1 e S-B3.
2. **Abertura e fim da batalha no canal 1, sábado 21:00 a 21:10** (cerco, mapas, canais, eventos). Bloqueio S-B2.
3. **PK com a mochila cheia morre na Invasão e depois vence a Fenda** (PK, mapas, drops, eventos). Avisos S-W2 e S-W3.
4. **Venda de item alto: +13 Ascendente na loja com preço em runas, e forja com imposto** (loja, forja, cerco). Avisos S-W4 e S-W5.
5. **Ascensão, ranking e o líder que renasce na semana do cerco** (progressão, ranking, guildas, cerco). Info S-I1 e S-I2.

---

## Cenários — Bloqueios

### S-B1. "Lado" tem dois sentidos quando há mais de uma aliança atacante (cenário 1)

**Gatilho:** sábado 21:07. As alianças A, B e C atacam a dona D. As estátuas caíram. O líder de A sela, e B e C ficam perto dos pedestais.

**Texto em conflito:**
- `castle-siege.md` §3.4: "ataca-se o outro lado". O texto supõe **dois** lados (espada e escudo).
- Mas §3.2: "Castelo sem dono: no primeiro cerco, todas as atacantes lutam entre si". Aqui o lado é a aliança.
- §Edge Cases: "Pedestal com aliado de outra guilda: vale, desde que seja do mesmo lado (aliança)". De novo, lado = aliança?
- `party-and-pk.md` §3.4: o ataque só é recusado para "mesmo grupo, mesma guilda ou guildas aliadas". Então A pode atacar B (as duas são atacantes).
- `party-and-pk.md` §3.5: só não sobe PK "no cerco, entre lados opostos". Se lado = atacante/defensor, **matar alguém de B sendo de A dá PK**.
  No primeiro cerco (sem dono), todas as mortes são entre atacantes, e todas dariam PK.
- `castle-siege.md` Formulas: "Dano em área no próprio lado | `dano × 0,2`". Isso contradiz a §3.4 "ninguém ataca o próprio lado, nem com Ctrl" e a regra única "sem exceção".
- §3.5 item 5: na inversão, "as outras viram atacantes". A antiga dona entra no mesmo lado que B e C?
- "Pontos de renascer: [...] 1 dos atacantes fora": A, B e C (que se atacam) renascem no mesmo ponto. O renascer vira armadilha de morte certa.

**Falhas:**
- PK dado (ou não) contra a intenção. Mensagens de "ataque recusado" diferentes conforme o GDD.
- O pedestal de A pode (ou não) ser segurado por alguém de B, que é inimigo de A.
- Renascer no meio do inimigo. Comportamento indefinido no primeiro cerco.

**Opções:**
1. Lado = aliança. Cada aliança é um lado. A isenção de PK vale para "qualquer morte entre alianças diferentes inscritas, dentro da Fortaleza, durante a batalha". O pedestal exige a mesma aliança do líder. Cada aliança atacante tem seu ponto de renascer.
2. Dois lados de verdade: todos os atacantes são um lado só e não se atacam, como uma aliança temporária. O pedestal aceita qualquer atacante. Exige uma exceção na regra única de `party-and-pk.md` §3.4.

**Recomendação:** opção 1. É a leitura do MU (cada guilda atacante luta pelo próprio selo) e combina com "todas as atacantes lutam entre si". Também:
- apagar a linha "Dano em área no próprio lado `× 0,2`";
- trocar "lados opostos" por "alianças diferentes inscritas" em `party-and-pk.md` §3.5;
- dar 3 pontos de renascer de atacante, um por aliança.

### S-B2. Canal 1, lista do defensor e quem está dentro às 21:00 e às 21:10 (cenário 2)

**Gatilho:** sábado 20:59. O canal 1 tem 70 heróis caçando e com lojas abertas. A guilda dona tem 12 membros caçando dentro da Fortaleza (o mapa "fica aberto só para a guilda dona e as aliadas" fora da batalha).

**Texto:**
- `castle-siege.md` §3.2: "são no máximo 100, o limite do canal".
- §Edge Cases: "A Fortaleza só existe no canal 1".
- `guilds-and-war.md` Overview: "até 100 pessoas por canal".
- §3.2: "Na inscrição, o líder da aliança marca os 25 participantes". Mas "Dona do castelo: ela não se inscreve".

**Falhas:**
1. **Lotação:** os 100 do cerco mais os jogadores comuns do canal 1 passam do limite de 100 do canal. Não está definido se o servidor reserva vagas, expulsa jogadores, recusa os inscritos ou abre outro canal.
2. **A lista da defensora não existe:** ela não se inscreve, então não há momento para marcar os 25 dela. Pela regra, "Só eles entram", e nenhum defensor entraria.
3. **Quem está dentro na virada:** os membros da dona que caçam na Fortaleza e não estão na lista às 21:00. E, às 21:10, os atacantes que perderam e a antiga dona que perdeu continuam dentro de um mapa que agora "fica aberto só para a guilda dona". Isso não está definido.
4. **Lista velha:** um herói marcado na segunda que troca de guilda ou de aliança até sábado. "Herói em dois lados: impossível, porque o lado vem da guilda" conta só a guilda, não a lista. Também não está definido se dá para trocar um inscrito que está offline.

**Opções:**
- (a) Uma instância ou canal dedicado do cerco ("canal do cerco"), com 100 vagas só para os inscritos, e o portal do Vale de qualquer canal leva até lá.
- (b) Reservar 100 vagas no canal 1 do sábado 20:30 às 21:10 e não deixar ninguém novo entrar.
- Nos dois casos:
  - a dona marca a lista dela na quinta, no anúncio;
  - às 21:00 e às 21:10, quem não é da lista ou não é da dona é levado para a vila;
  - a lista fica travada na quinta 12:00, e quem sai da guilda sai da lista.

**Recomendação:** (a). Ela tira o cerco do orçamento do canal comum, que já está cheio no horário de pico.

### S-B3. Líder que sai da guilda ou guilda que se dissolve no meio da batalha (cenário 1)

**Gatilho:** 21:08. O líder da guilda principal da aliança A (atacante) briga e usa `GUILD LEAVE`. Ou o líder da dona usa `DISBAND`.

**Texto:**
- `guilds-and-war.md` §3.2: "Se o líder sai, o primeiro oficial da lista vira líder (ou o primeiro membro)".
- Edge Cases: "a ordem do 'primeiro oficial' é a ordem interna do dicionário".
- `castle-siege.md` Edge Cases: "Quem sai da guilda durante a batalha é levado para a vila".
- "A guilda dona se dissolve durante a batalha: o castelo fica sem dono. A batalha segue, e quem selar por último vence."

**Falhas:**
1. O novo líder escolhido pela ordem do dicionário pode estar **fora da lista de 25** ou offline. A aliança A perde a única pessoa que pode selar e não tem como corrigir.
   Também não está definido se o novo líder precisa ser da lista ou ter nível 200.
2. Se a dona provisória (que selou) perde o líder depois do selo, não está definido se ela ainda conta como "a guilda com o selo" às 21:10.
3. Com a dona dissolvida, as **aliadas dela** continuam na Fortaleza. `guilds-and-war.md` §3.6 não diz o que acontece com uma aliança cuja principal some. Elas viram defensoras sem dono, atacantes, ou saem? E o ponto de renascer dos defensores e a lista delas?
4. Um líder da principal que expulsa uma aliada no meio da batalha (`GUILD ALLY` expulsa) cria o mesmo estado sem definição.
5. "O líder de uma guilda atacante sobe ao topo" não diz se o líder de uma **aliada** (não principal) pode selar. Se puder, "a guilda do líder vira a dona provisória". Uma aliada vira dona, e a principal vira aliada dela.

**Opções:**
- (a) Travar `LEAVE`, `KICK`, `DISBAND` e as mudanças de aliança para as guildas inscritas e para a dona, de quinta 12:00 até sábado 21:10. É a solução mais simples e fecha as falhas 1 a 4.
- (b) Escrever regras de herança no cerco: o herdeiro é o oficial da lista com mais tempo na guilda, e a aliança sem principal é eliminada do cerco.
- Para a falha 5, escrever "só o líder da guilda principal sela" ou "qualquer líder da aliança sela, e a dona passa a ser a principal".

**Recomendação:** (a) + "só o líder da guilda principal sela; se ele sair do jogo, o oficial da lista sela". O texto atual de "Líder da dona sai da guilda" passa a valer só para a desconexão.

---

## Cenários — Avisos

### S-W1. Loot do grupo e o Ascendente (resto da R1 S2, cenário 3 e caça)
- O drop do Soberano ou do Arauto com Ascendente fica reservado "ao dono e ao grupo dele" (`party-and-pk.md` §3.2). Qualquer membro pega.
- Não está definido o que acontece com a reserva quando alguém sai ou entra no grupo depois do drop (o `OwnerPartyId` fica no item).
- **Recomendação:** regra de loot no grupo (livre, rodízio ou "o dono primeiro por 10 s"). A reserva segue o `OwnerPartyId` do momento do drop, e um membro que sai perde a reserva.

### S-W2. PK morre na Invasão: o item cai no meio de 100 heróis (cenário 3)
- O item cai "no lugar onde o herói morreu", "sem dono, sem a reserva de 30 s" (`party-and-pk.md` §3.7). Na Invasão, o lugar fica a 10 m da área segura, com o servidor inteiro por perto.
- Isso é coerente com o MU. Há só uma falha: na mesma morte, o PK pode ter um drop **dele** de um monstro do evento reservado por 30 s. Ele volta da Fonte (a cerca de 10 m de distância, porque a Invasão fica do lado da vila) e talvez pegue de volta.
- Na Fenda (Escarpa), a volta sem `/warp` leva vários minutos. Cai a reserva e o item do PK.
- **Recomendação:** INFO de design (é intencional). Só escrever no GDD de mapas que a reserva não é congelada durante a morte do dono.

### S-W3. O PK vence a Fenda (resto da R1 S5, cenário 3)
- "Os 5 primeiros do placar que ainda estão online recebem o prêmio direto no inventário. Com o inventário cheio, o prêmio fica no chão aos pés do herói" (`maps-and-events.md` §3.8).
- Se o vencedor está morto no momento (renasce na Fonte), "aos pés do herói" vira a Fonte, dentro da área segura. Isso não está escrito.
- O prêmio é de 3 runas e ouro. Se metade cabe na mochila, não está definido o que acontece com o resto.
- O ciclo continua: o PK vencedor (grau 2+) pode ser morto sem custo de PK, com 50% de chance de queda, e sem `/warp` para fugir.
- **Recomendação:**
  - o prêmio vai para a mochila ou para o baú da conta (Ilsa), nunca para o chão;
  - as runas empilham;
  - a parte que não cabe vai para o baú.
  Isso fecha as três falhas.

### S-W4. Imposto da forja: muda entre a prévia e a execução e é cobrado na falha (cenário 4)
- `castle-siege.md` §3.7: o imposto vale na "forja do Bram" e "só pode ser mudado de 2 h depois do cerco até o próximo". A forja tem prévia e execução (`items-and-forge.md` §3.3, "prévia e execução de receita").
- Se o Senhor muda a taxa entre as duas, o jogador paga um valor que não viu.
- Não está definido se o imposto incide no custo da tentativa que falha (resto da R1 S4 info).
- Na troca de dono às 21:10, não está definido se a taxa antiga continua (e para o cofre de quem) até a nova dona poder mudar.
- **Recomendação:**
  - a execução confere o preço da prévia, igual à regra "Preço mudado na última hora" da loja pessoal;
  - o imposto incide em toda tentativa;
  - na troca de dono, a taxa volta a 0% até a nova dona escolher.

### S-W5. Grupo misto entre lados no cerco (cenário 1)
- O grupo "não exige distância nem o mesmo mapa" (`party-and-pk.md` §3.1), e "mesmo grupo [...] recusa, **sem exceção** (nem com Ctrl, nem no cerco)" (§3.4).
- Um atacante pode pôr até 4 defensores no grupo do líder dele. Esses defensores não conseguem bater no líder que está selando, e ele não consegue bater neles. Os dois lados podem combinar isso.
- O mesmo truque vale na guerra por abates.
- **Recomendação:** ao entrar na Fortaleza durante a batalha, o servidor desfaz os grupos entre alianças diferentes e recusa novos convites entre elas até 21:10.

### S-W6. A guerra por abates combinada livra o PK da queda e infla o ranking (R1 S1 info e R1 D-W2d)
- Duas guildas amigas mantêm uma guerra combinada aberta o tempo todo. Os PKs de uma morrem para a outra "em guerra" e não perdem item, e cada vitória soma 1 000 no ranking.
- **Recomendação:** limite de guerras por dia entre o mesmo par de guildas, e a vitória só conta com um mínimo de abates.

---

## Cenários — Info

### S-I1. Ascensão e ranking (cenário 5)
- A pontuação `400 × R + nível + 100 × Ascensão` nunca cai ao renascer. Com R e nível 400, ela vale `400R + 400`. Depois de renascer, vale `400(R+1) + 1`, que é maior.
- A decisão está coerente. Só falta tirar de `progression.md` §4 a linha velha "Ranking `400 × R + nível`" ou marcar que é o código atual.
- O ranking de guildas (`Σ membros + 1 000 × vitórias`) não conta a posse do castelo. Pode ser de propósito, mas o "placar coletivo" do cerco (`castle-siege.md` Player Fantasy) não aparece no ranking.

### S-I2. Líder que renasce na semana do cerco (cenário 5)
- O nível 200 do líder "é conferido só na inscrição" (`guilds-and-war.md` §3.5). O líder pode renascer na terça e selar no sábado com nível baixo.
- O líder é desestimulado a renascer: o limite de membros cai para `nível ÷ 10`, e ele não convida ninguém até subir de novo. Isso puxa contra o pilar 1 e contra o ranking de guildas (que soma renascimentos).
- É uma escolha aceitável (é o MU). Vale uma linha no GDD de guildas.

### S-I3. Upgrades do castelo protegem quem estiver com o selo
- "As melhorias e o cofre não mudam de mãos até o fim da batalha", e as estátuas "voltam com vida cheia" na inversão (`castle-siege.md` §3.5).
- A dona original paga as melhorias e, depois de perder o selo, precisa quebrar as próprias estátuas melhoradas. Isso é coerente com o MU, mas soma com o D-B1.

### S-I4. A Fortaleza fora da batalha
- Fora da batalha, o mapa "fica aberto só para a guilda dona e as aliadas" (`castle-siege.md` §3.1). Não está definido se ele tem monstros.
- Se tiver, é uma área de caça exclusiva, e a bola de neve do dono cresce. Se não tiver, falta dizer para que ele serve fora do sábado.

### S-I5. Runa da Muralha: oferta muito baixa
- A Runa da Muralha cai a 1‰ em monstros 80+, e a 10% em chefes 80+. Hoje o único chefe 80+ é o Colosso, cerca de 12 por dia, o que dá cerca de 1,2 runa por dia.
- Isso abastece mal as melhorias, que somam até 174 runas, e a Pedra da Vida.
- Hoje isso freia o D-B1. Quando o conteúdo do 120+ chegar, o freio some.
- Fica a nota para não usar a raridade da runa como solução do D-B1.
