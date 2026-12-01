## Cross-GDD Review Report — 3ª rodada

Data: 2026-11-29 (depois das 6 revisões do cerco aprovadas por Alex Lima; base: `gdd-cross-review-2026-11-29b.md`)
GDDs revisados: 10 de 10 presentes
Não lidos: nenhum
Foco: completo (consistência, design como um todo e cenários)
Registro de entidades: não existe. Rodar `/consistency-check` depois para criar.

---

### Verdict: FAIL

Os 6 bloqueios da 2ª rodada caíram (4 resolvidos, 2 parciais). As próprias correções abriram 2 bloqueios novos, os
dois no cerco. Não há bloqueio de design. O resto são avisos.

### Status dos bloqueios da 2ª rodada

| # | Tema | Status |
|---|---|---|
| B1 | dano × 0,2 no próprio lado | Resolvido |
| B2 | "lado" indefinido | Resolvido (sobra texto de dois lados: ícones, "2 por lado", "os dois lados podem destruir a pedra") |
| B3 | dono do cofre | Resolvido |
| B4 | canal 1 cheio | Parcial: a instância abriu o bloqueio N1 |
| B5 | castelo com melhorias não cai | Parcial no design: a meta do playtest não fecha (3 portões × 2 min + 3 min + 30 s ≈ 9,5 min sem defesa) e a cura "após 10 s sem dano" é fácil de impedir. Aviso, não bloqueio. |
| B6 | líder ou guilda sai na batalha | Resolvido (efeitos colaterais nos avisos de listas e de líder offline) |

### Bloqueios novos

| # | Bloqueio | GDDs | Origem |
|---|---|---|---|
| N1 | **Topologia da instância da Fortaleza.** A instância tem "vaga só para os até 100 da lista", mas o mapa fica aberto a semana toda para a dona e as aliadas. Não está definido de quais canais sai o portal, para qual canal o herói volta às 21:00 e às 21:10 (o de origem pode ter enchido), onde entra quem reconecta salvo no mapa 5, nem o que um reinício cancela. O sistema 20 (canais) não tem GDD. | castle-siege, maps-and-events | C3-B1, S3-B2 |
| N2 | **Selo em ping-pong.** O texto não exige o escudo desligado para começar o selo, nem diz o que acontece com quem está dentro do escudo quando ele religa na inversão. A dona anterior, já no topo, sela de novo em 30 s sem quebrar estátua. | castle-siege | S3-B1 |

### Recomendações para os bloqueios

1. **N1:** duas formas do mapa 5. Fora da batalha, um mapa comum em cada canal (só a dona e as aliadas entram). Na
   batalha, uma instância só de 21:00 a 21:10. Ao sair, o herói volta ao canal de origem, com a vaga guardada; se não
   der, vai para o canal com mais vagas. No login, quem está salvo no mapa 5 sem acesso naquela hora vai para a Fonte.
   As regras ficam em `maps-and-events.md` §3.4 (dono das regras de viagem). Um reinício cancela a batalha como hoje.
2. **N2:** o selo só começa com o escudo desligado. Na inversão, quem não é do novo lado defensor e está dentro do
   escudo vai para o ponto de renascer do próprio lado.

### Avisos principais (não bloqueiam)

- Meta do playtest que não fecha e cura da estátua fácil de impedir (B5 residual; C3-W5, D3-W1, D3-W7).
- Texto que ainda supõe dois lados: ícones, armas de cerco "2 por lado", Pedra (C3-W2, D3-W4, S3-W1).
- Listas de 25 marcadas na segunda e travas só na quinta: um herói pode estar em duas listas; a reserva da dona usa
  "ordem de entrada", que o código não guarda (C3-W3, C3-W4, S3-W3, S3-W4).
- Grupo: a regra de PK §3.4 ainda diz "o cerco não abre exceção nenhuma", e os buffs de grupo passam entre lados (C3-W1, S3-W1).
- Líder da principal offline prende a aliança por 57 h, sem comando para passar a liderança (S3-W2).
- Três atacantes: quem espera ganha, porque quem quebra as estátuas abre o escudo para os outros (D3-W2).
- Aliança-fantoche com Insígnias compradas (D3-W3). Imposto parado no cofre (D3-W6). Imposto na troca de dono e na falha da forja (S3-W7).
- Cancelar a Invasão de sábado 21:00 perdeu o motivo com a instância (D3-W5).
- Pendências antigas fora do cerco seguem abertas: inflação de ouro, carga de atenção, Ascensão quase inalcançável, tabelas de dependência, chances de drop repetidas nos Tuning Knobs.

### GDDs marcados para revisão

| GDD | Motivo | Tipo | Prioridade |
|---|---|---|---|
| castle-siege.md | N1, N2; textos de dois lados; listas; meta do playtest | Consistência e cenário | Bloqueio |
| maps-and-events.md | N1 (volta da instância, login no mapa 5) | Consistência | Bloqueio |
| party-and-pk.md | Exceção de grupo no cerco ("não abre exceção nenhuma") | Consistência | Aviso |
| guilds-and-war.md | Ordem de entrada na guilda; passar a liderança | Consistência | Aviso |
| social-economy.md, progression.md, items-and-forge.md, combat-and-skills.md, monsters-and-drops.md | Pendências antigas (ouro, Ascensão, drops, dependências) | Design e consistência | Aviso |

---

Detalhes completos, com o texto citado dos dois lados: Parte A (consistência) e Parte B (design e cenários).

---

# Parte A


Data: 2026-11-29
Base: o texto atual dos 10 GDDs de sistema, `game-concept.md` e `systems-index.md`. Linha de base: `gdd-cross-review-2026-11-29b.md` (2ª rodada).
Não existe registro de entidades. A checagem foi feita só lendo os textos. Nenhum arquivo foi editado.
Os números de linha são os do `Read` (contagem `cat -n`) de cada arquivo.

**Resumo:** 1 bloqueio, 6 avisos novos e 8 infos novas.
Dos 6 bloqueios consolidados da 2ª rodada: 4 RESOLVIDOS, 1 RESOLVIDO com aviso novo (B6) e 1 PARCIAL (B4, que vira o C3-B1).
Da Parte A da 2ª rodada (4 C-B, 16 C-W): 9 RESOLVIDOS, 5 PARCIAIS e 6 AINDA ABERTOS.
Quase todas as correções do cerco fecharam o problema que atacavam. Três delas criaram contradições novas: a instância
própria (C3-B1), o grupo que não protege na Fortaleza (C3-W1) e as travas da semana, que deixam a lista dos atacantes
sem trava de segunda a quinta (C3-W3).

---

## Status dos achados anteriores

### Bloqueios consolidados B1–B6

| # | Bloqueio (2ª rodada) | Status | Evidência agora |
|---|---|---|---|
| B1 | Fórmula `dano × 0,2` no próprio lado | **RESOLVIDO** | `castle-siege.md` Formulas (l. 191): "Dano em área em outro lado \| `dano × 0,4` (o próprio lado nunca é atingido)". §3.4 (l. 126–127): "Contra outro lado, o dano em área é reduzido em 60% (MU). O próprio lado nunca leva dano." Os dois batem (−60% = ×0,4) e batem com `party-and-pk.md` §3.4. |
| B2 | "Lado" indefinido com 3 alianças atacantes | **RESOLVIDO** (com resíduos C3-W1 e C3-W2) | `castle-siege.md` §3.4 (l. 118–120): "**Lado = aliança** [...] Com 3 alianças atacantes, há 4 lados, e os atacantes também podem se atacar." `party-and-pk.md` §3.5 (l. 113): "entre lados diferentes (cada aliança é um lado, `castle-siege.md` §3.4)". Renascer: "1 por aliança atacante fora, em pontos separados" (§3.3, l. 88) e §3.6 (l. 152). Pedestal: "do mesmo lado (aliança)" (Edge Cases, l. 211). Inversão: "a aliança da dona anterior vira um lado atacante. As outras alianças atacantes continuam atacantes" (§3.5, l. 137–138). Sobram a marcação visual de dois lados (C3-W2) e uma frase velha em `party-and-pk.md` (C3-W1). |
| B3 | Cofre da guilda ou do castelo | **RESOLVIDO** (com resíduo C3-W6) | `castle-siege.md` §3.5 (l. 143): "O cofre nunca muda de mãos"; l. 146–147: "**O cofre é da guilda** [...] a dona anterior não perde o ouro que juntou". `guilds-and-war.md` §3.7 (l. 131–132): "**O cofre é sempre da guilda** [...] perder o castelo não passa o ouro para a nova dona". As frases antigas "recebe o cofre" e "o cofre não muda de mãos até o fim da batalha" sumiram. Sobram o botão de saque e a persistência do cofre repetidos no cerco (C3-W6). |
| B4 | Canal 1 cheio; lista da dona; quem está dentro às 21:00 e 21:10 | **PARCIAL** → **C3-B1** | Resolvidos: a lista da dona (`castle-siege.md` §3.2, l. 70–72: "A dona marca os 25 dela com o Capitão da Fortaleza de quinta 12:00 até sábado 20:59") e a virada (§3.6, l. 163–164). A instância própria está escrita (§3.2, l. 73–74; `maps-and-events.md` §3.9, l. 194–195), mas contradiz o acesso fora da batalha e não diz como os canais chegam a ela nem para onde se volta (C3-B1). |
| B5 | Com melhorias, o castelo não cai | **RESOLVIDO no texto** (com resíduo C3-W5) | `castle-siege.md` §3.3 (l. 100–101): "a estátua só recupera vida depois de 10 s sem levar dano". A meta do playtest (l. 102–104) agora vale para a "**melhoria 3**". A conta da meta ficou inconsistente por dentro (C3-W5). |
| B6 | Líder que sai ou guilda que se dissolve no meio da batalha | **RESOLVIDO** (com aviso novo C3-W3) | Travas em `castle-siege.md` §3.1 (l. 54–56) e espelhadas em `guilds-and-war.md` §3.6 (l. 125–126). Edge Cases (l. 198–200): "Líder sai ou guilda se dissolve na semana do cerco: não acontece"; "Líder da guilda principal offline na batalha: [...] não sela até ele voltar. Ninguém herda o selo." §3.5 item 2 (l. 133–134): "Líderes das guildas aliadas não selam". As falhas 1 a 5 do S-B3 estão fechadas para a janela de quinta a sábado. A janela de segunda a quinta ficou aberta para as listas (C3-W3). |

### Parte A da 2ª rodada

| Anterior | Tema | Status | Evidência agora |
|---|---|---|---|
| C-B1 | Fórmula do próprio lado | **RESOLVIDO** | Ver B1. |
| C-B2 | Definição de "lado" | **RESOLVIDO** | Ver B2. |
| C-B3 | Dono do cofre | **RESOLVIDO** | Ver B3. |
| C-B4 | 100 participantes no canal 1 | **PARCIAL** | Ver B4 e C3-B1. |
| C-W1 | Summary de guildas com regras antigas | **RESOLVIDO** | `guilds-and-war.md` Summary (l. 19–20): "Um herói de nível 100 funda [...] (o código ainda usa nível 50 e 500 000 de ouro). O limite de membros é o nível do líder ÷ 10". Sobra a §3.2 (l. 54, "guilda com menos de 30"), que descreve o código sem nota. É aceitável num GDD de engenharia reversa. |
| C-W2 | progression.md contra a própria decisão | **RESOLVIDO** (sobra texto do código) | Summary (l. 19–20): "no nível 400 depois do último renascimento (R = 50) [...] o código ainda libera no primeiro 400". §4 (l. 113): "Ranking \| `400 × R + nível + 100 × nível de Ascensão` (dono: `social-economy.md` §3.4)". A §3.1 (l. 66–67, "Libera ao chegar ao 400 pela primeira vez") e a §5 (l. 123) ainda descrevem o código sem marcação, mas o Summary já avisa. |
| C-W3 | Referências internas do cerco | **PARCIAL** | Corrigido: Dependencies (l. 217), "aliança (`guilds-and-war.md` §3.6)". Ainda abertos: §3.6 (l. 158–159), "o PK não perde item na Fortaleza durante a batalha (`party-and-pk.md` §3.5)", mas a queda de item está na §3.7 de `party-and-pk.md` (l. 157). E Open Questions, item 3 (l. 267): "Aprovada (§3.9)", com a §3.9 dizendo "Movida para `guilds-and-war.md` §3.6" (l. 183). |
| C-W4 | "sistema 27" em guildas | **RESOLVIDO** | `guilds-and-war.md` l. 204: "(sistema 29)". |
| C-W5 | Texto velho em maps-and-events | **RESOLVIDO** | Overview (l. 29–31): "monstros de nível 2 a 35", "Morrer leva de volta à vila, exceto nos mapas com renascer próprio (§3.6)". Terreno (l. 56): "Tecelã e Ossada". O Acceptance (l. 265) ainda descreve o código (I-9 anterior). |
| C-W6 | Mapa 5 fora das tabelas do dono de viagem | **PARCIAL** | Feito: o mapa 5 está na tabela §3.1 (l. 50), e o bloqueio de `/warp` está na §3.4 (l. 100). Faltam: (1) a linha Vale → Fortaleza na tabela de portais da §3.3 (l. 77–84); (2) o Capitão da Fortaleza na lista de NPCs (l. 62–63, "NPCs (só no Vale): Mercadora Tália [...] Hadrik"), que `castle-siege.md` §3.1 (l. 46) cria; (3) a regra de viagem forçada "às 21:00 [...] vai para a vila" e "às 21:10, todos os participantes voltam para a vila" (`castle-siege.md` §3.6, l. 163–164), que não está em `maps-and-events.md` §3.4 nem §3.5 ("Vale para portal, `/warp` e morte", l. 106). Pela §3.4 (l. 102), "Os outros GDDs só pedem bloqueios". |
| C-W7 | Exceção de pontos da guerra na Fortaleza | **RESOLVIDO** | `guilds-and-war.md` §3.6 (l. 127): "abates dentro da Fortaleza durante a batalha não contam ponto na guerra por abates". A §3.3.4 (l. 75) não cita a exceção, mas o GDD já a tem. |
| C-W8 | Acesso fora da batalha e listas de 25 | **RESOLVIDO** | `castle-siege.md` §3.1 (l. 52), §3.3 (l. 78–79) e `maps-and-events.md` §3.9 (l. 193–194) dizem os três "a dona e as aliadas". As listas estão na §3.2 (l. 70–72). A instância nova criou outro conflito no acesso (C3-B1). |
| C-W9 | Estruturas sem dados | **PARCIAL** | Feito: a meta do playtest vale para a melhoria 3 (l. 102–104), e as torres usam "a vida e a defesa da estátua base" (l. 105–106). Ainda faltam: o dano, o alcance e o intervalo das torres e das armas de cerco; se a torre é um monstro (`monsters-and-drops.md`) ou uma entidade nova; o custo da recuperação da estátua (a lista de melhorias, l. 109–111, só tem "estátua: 3/5/7 runas + 1 000 000 (vida) ou + 3 000 000 (defesa)"); e de quem passam a ser as torres e as armas na inversão (§3.5, l. 139–143). |
| C-W10 | Prêmio da Fenda com tempos próprios | **AINDA ABERTO** | `maps-and-events.md` §3.8 (l. 152): "reservado por 120 s, e some aos 300 s". `monsters-and-drops.md` §7 (l. 192): "`ReservedSeconds` / `GroundItemSeconds` \| 30 / 90 s \| decidido". Nada mudou. |
| C-W11 | Chances de drop repetidas nos Tuning | **AINDA ABERTO** | `items-and-forge.md` §7 (l. 194–202: `ItemChancePerMil`, `AscendedChancePerMil`, `SecondExcellentPercent`, `RuneChancePerMil`, `FeatherChancePerMil`, `JewelChancePerMil`); `combat-and-skills.md` §7 (l. 181): "Chance de orbe/pergaminho \| 1,5% (chefe 30%)"; `castle-siege.md` Tuning (l. 243): "Drop da Insígnia \| 3‰, monstros 80+". O dono continua sendo `monsters-and-drops.md` §3.1 (l. 110). |
| C-W12 | Dependências que não se espelham | **AINDA ABERTO** (e maior) | Os 10 pares da tabela C-W12 continuam com o mesmo texto. Exemplos conferidos: `progression.md` §3.3 (l. 95), "Dependencies: combate, classes, grupo", contra `party-and-pk.md` (l. 196), "Progressão e experiência (4) \| este depende". `castle-siege.md` (l. 222), "Economia social (17) \| este fornece \| imposto", contra `social-economy.md` (l. 167), "Cerco ao castelo \| depende deste \| imposto". `systems-index.md` l. 55, linha 29 "13, 16, 18, 30", sem 2, 6, 11/12 e 17. Novo: o cerco agora depende de uma instância fora dos canais e não tem linha para Contas, servidores e canais (20) nem para Protocolo (22) (ver C3-B1). |
| C-W13 | Grupo entre lados no cerco | **PARCIAL** → C3-W1 | O autor escolheu "o grupo não protege" (`castle-siege.md` Edge Cases, l. 206–207), e `party-and-pk.md` §3.4 (l. 91–92) cita isso. A frase "O cerco não abre exceção nenhuma" ficou no mesmo parágrafo, e os buffs de grupo continuam passando entre lados. |
| C-W14 | Critério de aceite com neutro | **RESOLVIDO** | `castle-siege.md` Acceptance (l. 253): "Matar alguém de outro lado na Fortaleza durante a batalha não dá PK; o mesmo abate fora da Fortaleza dá." |
| C-W15 | Vitais com dois donos | **AINDA ABERTO** | `systems-index.md` l. 29, "— (dentro de combat-and-skills)", contra l. 93, "~~Vitais~~ (em classes-and-attributes)". A mana é "⚠️ intervalo de 3 s a confirmar" em `classes-and-attributes.md` §4 (l. 149) e "✅ MU" em `combat-and-skills.md` §4 (l. 133). O "descanso" continua em `combat-and-skills.md` l. 134. |
| C-W16 | Base do fator na Arma do Vórtice | **AINDA ABERTO** | `items-and-forge.md` §3.1 (l. 109–112): "`fator = 1 + nível de drop do item ÷ 50`" multiplica "o custo da Arma do Vórtice", e a receita usa vários itens (l. 84). Continua sem dizer de qual item vem o nível. |

Infos da 2ª rodada:

| Anterior | Status | Nota |
|---|---|---|
| I-1 (orbes fora do catálogo da Tália) | **ABERTO** | `combat-and-skills.md` §3.1 (l. 63) continua com o "⚠️"; `social-economy.md` §3.3 (l. 76–82) continua sem orbes. |
| I-2 ("sem esquiva" e TD = defesa) | **ABERTO** | `castle-siege.md` §3.3 (l. 98–99), sem mudança. |
| I-3 (16,6 ms de cliente contra servidor de 10 Hz) | **ABERTO** | `castle-siege.md` Acceptance (l. 260). Com a instância, o teste de carga também precisa dizer qual processo é medido. |
| I-4 (líder de aliada pode selar?) | **RESOLVIDO** | `castle-siege.md` §3.5 item 2 (l. 133–134). |
| I-5 (Pedra vinculada; imposto do Bram) | **ABERTO** | Sem mudança. |
| I-6 (Summary e Overview de party-and-pk) | **ABERTO** | `party-and-pk.md` l. 20: "pode ser atacado por outro que não seja do seu grupo"; l. 28: "O PvP é livre fora da vila". |
| I-7 (redutor de área fora do cerco) | **ABERTO** | `combat-and-skills.md` §3.3 (l. 107–108): "o dano em área contra heróis segue o redutor do cerco". Não diz se o redutor vale no PvP fora da Fortaleza. |
| I-8 (§3.6 e refino sem fator em items) | **ABERTO** | `items-and-forge.md` Version History (l. 235): "itens do cerco (§3.6)", mas a seção é a §3.4. A §4 (l. 154): "Custo de refino superior \| `2 kk × (alvo − 9)`", sem o fator. |
| I-9 (Acceptance que descrevem o código) | **ABERTO** | Sem mudança. |
| I-10 (contagem de mapas do concept) | **ABERTO** | `game-concept.md` l. 33: "4 mapas jogáveis, 5 mapas no roteiro". A Fortaleza (id 5) fica fora da conta. |

---

## Bloqueios

### C3-B1. A instância própria da Fortaleza contradiz o acesso fora da batalha e não tem regra de canal

**Texto:**
- `castle-siege.md` §3.2 (l. 73–74): "a Fortaleza é uma instância separada dos canais normais, **com vaga só para os até 100 da lista**. Ela não ocupa vaga do canal 1 nem de outro canal."
- `castle-siege.md` §3.1 (l. 52): "Fora da batalha, o mapa da Fortaleza fica aberto só para a guilda dona e as aliadas." §3.6 (l. 161–162): "Fora dela, a dona e as aliadas entram pelo portal do Vale." `maps-and-events.md` §3.9 (l. 193–194): o portal abre "para a guilda dona e as aliadas fora dela".
- `castle-siege.md` §3.6 (l. 163): "às 21:00, quem está na Fortaleza e não está numa lista de 25 vai para a vila". Isso supõe que a instância da batalha já tem gente antes das 21:00.
- `castle-siege.md` §3.6 (l. 164): "Às 21:10, todos os participantes voltam para a vila, exceto a nova dona e as aliadas, que podem ficar."
- `maps-and-events.md` §3.9 (l. 192–193): "Portal no Vale, ao lado dos outros dois portais do portão leste". O texto não diz em quais canais.
- `guilds-and-war.md` Overview (l. 28): "até 100 pessoas por canal". `game-concept.md` (l. 30): "todos do canal dividem o mundo".
- `systems-index.md` l. 46: "Contas, servidores e canais (login, STATUS, servers.json) \| [...] \| — (`docs/SERVIDOR-*.md`)". Nenhum GDD define instância. `castle-siege.md` Dependencies (l. 213–224) não tem linha para os sistemas 20 nem 22.

**Problema:**
1. **Capacidade e ciclo de vida (2b).** "Vaga só para os até 100 da lista" contradiz a Fortaleza aberta a semana toda para a dona e as aliadas. Uma aliança de 3 guildas pode ter até 3 × 80 membros, e eles não estão numa lista. O texto também não diz se a Fortaleza fora da batalha é a mesma instância da batalha (permanente) ou um mapa comum em cada canal. A virada das 21:00 só faz sentido se for a mesma.
2. **Entre canais (2c, alvo inexistente).** Os inscritos estão em canais diferentes. Não está escrito se existe um portal em cada canal, se todos chegam à mesma instância, nem para qual canal o herói "volta para a vila" às 21:00 e às 21:10. O canal de origem pode estar cheio (100). A regra de que o cerco depende não tem dono: o sistema 20 não tem GDD, e o cerco não lista os sistemas 20 e 22.
3. **Reinício.** "Servidor reinicia na batalha: a batalha é cancelada" (Edge Cases, l. 204) não diz se isso é o processo da instância ou o de um canal.

**Por que bloqueia:** isso decide a topologia do servidor autoritativo. A dúvida é se um mapa é compartilhado por jogadores de vários canais (processo ou sala própria, troca de canal com vaga reservada) e se esse mapa existe a semana toda. Isso precisa estar resolvido antes da arquitetura de canais e de persistência.

**Opções:**
- (a) **Duas formas do mapa 5:** fora da batalha, a Fortaleza é um mapa comum em cada canal, para a dona e as aliadas, e ocupa vaga do canal. A instância de batalha nasce às 20:59 e fecha às 21:10. Às 20:59, quem está na Fortaleza de qualquer canal vai para a vila do mesmo canal. Às 21:10, cada herói volta ao canal de origem, com a vaga guardada desde a entrada.
- (b) **Uma instância permanente entre canais:** um teto fora da batalha (por exemplo 100, com prioridade para quem está na lista a partir das 20:30) e a mesma regra de volta ao canal de origem.
- (c) **A Fortaleza só abre na batalha:** apagar o acesso fora da batalha em `castle-siege.md` §3.1, §3.3 e §3.6 e em `maps-and-events.md` §3.1 e §3.9. Isso também resolve o S-I4 da 2ª rodada.
- Em qualquer opção: dar um dono à regra de instância e troca de canal (seção própria no cerco, ou um GDD do sistema 20) e acrescentar as linhas 20 e 22 no Dependencies do cerco e no `systems-index.md`.

**Recomendação:** (a). Ela mantém o acesso da dona, que já está decidido, e deixa a instância com uma vida curta e um teto claro (os 100 da lista). Também mostra que a volta ao canal de origem precisa de vaga reservada.

---

## Avisos

### C3-W1. Grupo na Fortaleza: o dono da regra se contradiz, e os buffs de grupo passam entre lados
- `party-and-pk.md` §3.4, passo 3 (l. 91–92): "Mesmo grupo: recusa, exceto dentro da Fortaleza durante a batalha, onde só guilda e aliança protegem (`castle-siege.md`, Edge Cases)".
- O mesmo parágrafo, passo 5 (l. 94): "o resto é permitido. **O cerco não abre exceção nenhuma**; ele só tira o PK do abate (§3.5)".
- `party-and-pk.md` §3.2 (l. 59): "Proteção \| membros não podem atacar uns aos outros", sem exceção. Acceptance (l. 225): "PvP recusado [...] no mesmo grupo".
- `castle-siege.md` Edge Cases (l. 206–207): "o grupo não protege [...] O grupo também não divide experiência lá."
- `party-and-pk.md` §3.2 (l. 58): "Buffs de grupo \| skills com `PartyBuff` atingem membros vivos no mesmo mapa". O cerco não tira esse benefício.
- **Problema:** o passo 5 nega a exceção que o passo 3 acabou de abrir. O cerco tira a proteção e a experiência do grupo, mas não tira os buffs: um defensor no grupo de um atacante recebe a Casca do Bosque e a Fúria do Bosque dele e pode bater nele. A regra de "não divide experiência" não tem efeito, porque a Fortaleza não tem monstros (`maps-and-events.md` §3.1, l. 50: "nenhum; estruturas do cerco"). Ela também não está em `party-and-pk.md` §3.2 e §3.3.
- **Opções:** (a) trocar o passo 5 por "O cerco só abre a exceção do grupo (passo 3) e tira o PK do abate (§3.5)" e acrescentar em §3.2 "na Fortaleza durante a batalha, o grupo não protege nem passa buffs para outro lado"; (b) desfazer, às 21:00, os grupos que juntam lados diferentes (a recomendação S-W5 da 2ª rodada). Com isso, só sobra a mudança de texto.
- **Recomendação:** (a) e escrever que os buffs `PartyBuff` só atingem membros do mesmo lado na Fortaleza.

### C3-W2. A marcação visual e as armas de cerco ainda supõem dois lados
- `castle-siege.md` §3.4 (l. 117): "atacantes levam o ícone de espada e defensores o de escudo. Os líderes levam a coroa, vermelha nos atacantes e azul nos defensores."
- O mesmo arquivo, §3.4 (l. 118–119): "Com 3 alianças atacantes, há 4 lados, e os atacantes também podem se atacar."
- §3.3 (l. 87): "Armas de cerco \| 2 por lado, fixas". Com 4 lados, isso pode querer dizer 8 armas, ou 2 do defensor e 2 dos atacantes.
- `castle-siege.md` Dependencies (l. 223): "HUD (23) \| depende deste \| ícones de lado".
- **Problema:** com lado = aliança, o jogador da aliança A não distingue um aliado de A de um inimigo de B pelo ícone, porque os dois levam a espada. O pedido para o HUD fica errado. As armas "por lado" ficam sem número definido.
- **Opções:** o ícone mostra o papel (espada ou escudo) e a cor mostra a aliança (o nome da aliança ou um brasão); ou um ícone por aliança. As armas: "2 do defensor, dentro da muralha; 2 dos atacantes, livres para qualquer aliança atacante".
- **Recomendação:** papel no ícone e aliança na cor; armas "2 de defesa e 2 de ataque", com a regra de quem pode usar.

### C3-W3. As listas de 25 dos atacantes ficam sem trava de segunda a quinta
- `castle-siege.md` §3.2 (l. 70): "o líder da guilda principal de cada aliança atacante marca os 25 **na inscrição**" (domingo 00:00 a segunda 23:59, §3.1 l. 46). A l. 72: "A lista fica travada a partir das 21:00".
- §3.1 (l. 54–56): as travas valem "de quinta 12:00 até sábado 21:10". Antes disso, `LEAVE`, `KICK` e as mudanças de aliança são livres (`guilds-and-war.md` §3.2, l. 56–57; §3.6, l. 119).
- Edge Cases (l. 205): "Herói em dois lados: impossível, porque o lado vem da aliança e as travas impedem trocar de guilda na semana."
- §3.2 (l. 60): requisito "pelo menos uma guilda aliada". l. 64: "membros da guilda" entram na classificação.
- **Problema (2b):**
  1. Um herói da lista de A (marcada na segunda) sai de A na terça, entra na guilda da dona na quarta e é marcado na lista da dona na quinta. Ele fica em duas listas, e o Edge Case "impossível" está errado.
  2. Um herói marcado que sai da guilda antes de quinta continua numa lista de uma aliança da qual não faz parte. O texto não diz se ele entra.
  3. Uma guilda aliada pode sair da aliança inscrita na terça. A aliança perde o requisito "pelo menos uma guilda aliada" e muda os "membros" da classificação. O texto não diz quando a classificação e os requisitos são conferidos de novo.
  4. Não está escrito se o líder atacante pode mudar a lista depois da inscrição. "Travada a partir das 21:00" sugere que pode.
- **Opções:** (a) começar as travas na inscrição (domingo 00:00) para as guildas inscritas; (b) manter quinta 12:00 e escrever: "quem sai da guilda sai da lista", "o líder atacante pode editar a lista até sábado 20:59", "requisitos e classificação são conferidos de novo na quinta 12:00", e "um herói só pode estar numa lista".
- **Recomendação:** (b). Ela não tranca as guildas inscritas por uma semana inteira, e "um herói, uma lista" fecha o caso 1 sozinho.

### C3-W4. A lista de reserva usa "ordem de entrada na guilda", e esse dado não existe
- `castle-siege.md` §3.2 (l. 71–72): "Sem lista marcada, entram os 25 primeiros membros da aliança pela ordem de entrada na guilda, como reserva."
- `guilds-and-war.md` Edge Cases (l. 151): "a ordem do 'primeiro oficial' é a ordem interna do dicionário, **não a antiguidade real**". A §3.2 e o estado da guilda não guardam a data de entrada.
- **Problema (2c/2d):** o cerco depende de um campo que o dono dos dados da guilda não tem. O texto também não diz como ordenar uma aliança de 3 guildas: a principal primeiro, ou a ordem de entrada de todos juntos.
- **Opções:** acrescentar "data de entrada" ao membro em `guilds-and-war.md` §3.2, com a ordem da aliança definida (por exemplo: a principal primeiro e depois as aliadas, cada uma pela data); ou trocar a reserva por "os 25 de maior nível online às 20:59".
- **Recomendação:** guardar a data de entrada. Ela também resolve o "herdeiro do líder" pela ordem do dicionário.

### C3-W5. A meta do playtest da melhoria 3 é inconsistente por dentro (2e)
- `castle-siege.md` §3.3 (l. 102–104): "25 atacantes bem equipados quebram um portão na **melhoria 3** em cerca de 2 minutos e as 4 estátuas na **melhoria 3** em cerca de 3 minutos, para que um selo caiba nos 10 minutos".
- Tabela (l. 94–95): portão na melhoria 3 = 3 000 000 / 520; estátua na melhoria 3 = 2 500 000 / 550. Há "3 (externo, do meio e interno), em sequência" (l. 83).
- **Conta:**
  - Portão: `3 000 000 / 120 s ≈ 25 000` de dano por segundo.
  - Estátuas: `4 × 2 500 000 / 180 s ≈ 55 600` por segundo.
  - Com defesas quase iguais (520 e 550), o mesmo grupo precisaria causar 2,2 vezes mais dano nas estátuas.
  - Os 3 portões em sequência (6 min), mais as estátuas (3 min) e o selo (30 s), dão 9,5 min sem contar a caminhada, a defesa e as torres. As torres somam `4 × 400 000` de vida (l. 105–106), e elas atacam.
  - Isso deixa cerca de 30 s de folga num cerco de 10 min.
- **Problema:** as duas metas não podem ser verdade ao mesmo tempo com uma vida "ajustada no playtest" para o mesmo grupo. Mesmo se forem, "um selo cabe nos 10 minutos" só vale sem nenhuma defesa.
- **Opções:** escrever a meta como um DPS de referência único (por exemplo "25 atacantes = X de dano por segundo") e derivar a vida de cada estrutura dele; dizer se a meta é "um portão" ou "os 3 portões"; pôr uma meta total, por exemplo "primeiro selo possível aos 6 min contra o castelo no máximo, sem defesa".
- **Recomendação:** um DPS de referência e uma meta total do primeiro selo, com folga para a defesa.

### C3-W6. O cofre agora é da guilda, mas o cerco ainda guarda o botão de saque e a persistência do cofre (2d)
- `castle-siege.md` §3.7 (l. 172): "Saque: só o líder saca do cofre, até 50 000 000 por saque (MU)". Tuning (l. 242): "Saque máximo \| 50 000 000 \| MU".
- `guilds-and-war.md` §3.7 (l. 134): "Só o líder saca, até 50 000 000 por saque". Tuning (l. 182): "Saque máximo do cofre \| 50 000 000 \| MU".
- `castle-siege.md` Dependencies (l. 224): "Persistência (21) \| depende deste \| dono, níveis das estruturas, **cofre** e imposto salvos". `guilds-and-war.md` §3.7 (l. 131): "um cofre de ouro, salvo junto com a guilda".
- **Problema:** depois do B3, o cofre é só da guilda. Mesmo assim, há dois botões para o mesmo limite, e dois donos para salvar o cofre.
- **Opção:** tirar o "Saque máximo" das Tuning do cerco e trocar a §3.7 por "regras do cofre em `guilds-and-war.md` §3.7"; tirar "cofre" da linha de Persistência do cerco.

---

## Info

- **C3-I1:** `castle-siege.md` Tuning (l. 231): "Heróis por aliança no cerco \| 25 \| Kezor (decidido: cabe no canal de 100)". A justificativa ficou velha, porque agora a Fortaleza é uma instância e "não ocupa vaga do canal" (l. 74). Basta trocar por "cabe na instância de 100".
- **C3-I2:** `guilds-and-war.md` §3.2 (l. 59): "`DISBAND` [...] apaga a guilda e o arquivo dela". O cofre é "salvo junto com a guilda" (§3.7). O texto não diz o que acontece com o ouro do cofre quando a guilda é dissolvida fora da semana do cerco (se some ou vai para o líder). Isso afeta o quadro de ouro de `social-economy.md` §3.5.
- **C3-I3:** as travas (`castle-siege.md` §3.1, l. 54–55) valem para "as guildas da dona e das alianças atacantes", que "não podem [...] entrar, sair ou expulsar da aliança". O texto não diz se uma guilda de fora pode entrar como 3ª guilda numa aliança atacante de 2 durante a trava. A guilda de fora não está travada, mas a aliança está.
- **C3-I4:** durante a trava, o membro comum ainda pode apagar o personagem (`guilds-and-war.md` §3.2, l. 64: só o líder é bloqueado). Na prática, é uma saída da guilda e da lista. Vale escrever se apagar o personagem também é bloqueado na semana para quem está numa lista.
- **C3-I5:** `castle-siege.md` §3.6 (l. 154): "Só o líder atacante ou um oficial da guilda dele coloca a pedra". Depois do I-4 (só o líder da guilda principal sela), "líder atacante" ficou ambíguo: o líder de uma guilda aliada, ou o oficial dela, pode colocar a Pedra? Vale trocar por "o líder da guilda principal ou um oficial da guilda principal", se for essa a intenção.
- **C3-I6:** `castle-siege.md` Open Questions, item 3 (l. 267): "Aprovada (§3.9)". A §3.9 só diz "Movida para `guilds-and-war.md` §3.6". É resíduo do C-W3.
- **C3-I7:** `systems-index.md` l. 39, linha 13: "Mapas e portais (Vale, Pântano, Cripta, Escarpa)". `game-concept.md` l. 30: "todos do canal dividem o mundo". Nenhum dos dois cita a Fortaleza (mapa 5) nem a instância fora do canal. É só texto, e depende da opção escolhida no C3-B1.
- **C3-I8:** `party-and-pk.md` Version History (l. 259) e `castle-siege.md` (l. 278) registram a 2ª revisão. `combat-and-skills.md` (l. 235), `items-and-forge.md` (l. 235) e `monsters-and-drops.md` (l. 227) não tiveram mudança nesta rodada, e por isso continuam abertos os C-W11, C-W15, C-W16, I-1, I-7 e I-8. Fica a nota de que os avisos fora do cerco não foram tocados.

---

# Parte B


Data: 2026-11-29
Base: o texto atual dos 10 GDDs de sistema, `game-concept.md` e `systems-index.md`, em `design/gdd/`. O ponto de partida é
`gdd-cross-review-2026-11-29b.md` (2ª rodada): bloqueios consolidados B1–B6 e a Parte B (D-*, S-*).
Nenhum arquivo foi editado. Os números de linha são do `cat -n` de cada arquivo.
Os tempos e o dano são estimativas feitas com as fórmulas e as metas dos GDDs. Nada aqui foi medido.
A regra do autor foi respeitada: punir como o MU faz é intencional e só conta como defeito quando quebra algo.

IDs novos desta rodada: D3-B.., D3-W.., S3-B.., S3-W.., S3-I..

**Resumo:** 0 bloqueios de design, 2 bloqueios de cenário, 8 avisos de design, 7 avisos de cenário e 6 infos.
Dos 6 bloqueios consolidados da 2ª rodada: 4 RESOLVIDOS (B1, B2, B3, B6) e 2 PARCIAIS (B4, B5). Os dois bloqueios novos
vieram das próprias correções: a inversão com o escudo religando (S3-B1) e a volta da instância para os canais (S3-B2).

---

## Status dos achados anteriores

### Bloqueios consolidados da 2ª rodada (B1–B6)

| # | Tema | Status | Evidência agora | O que sobra |
|---|---|---|---|---|
| B1 | Fórmula `dano × 0,2` no próprio lado | **RESOLVIDO** | `castle-siege.md` Formulas (l. 191): "Dano em área em outro lado \| `dano × 0,4` (o próprio lado nunca é atingido)". §3.4 (l. 127): "Contra outro lado, o dano em área é reduzido em 60% (MU). O próprio lado nunca leva dano." | Nada. |
| B2 | "Lado" com até 3 alianças atacantes | **RESOLVIDO** (sobra texto binário) | §3.4 (l. 118–120): "cada aliança é um lado [...] Com 3 alianças atacantes, há 4 lados, e os atacantes também podem se atacar." `party-and-pk.md` §3.5 (l. 113): "entre lados diferentes (cada aliança é um lado...)". §3.3 (l. 88): "1 por aliança atacante fora, em pontos separados". | Ainda há texto que supõe 2 lados: "Os dois lados podem destruir a pedra" (§3.6, l. 157), "Armas de cerco \| 2 por lado" (§3.3, l. 87), só dois ícones (espada/escudo, l. 117). Ver S3-W1 e D3-W4. `party-and-pk.md` §3.4 diz no passo 3 "Mesmo grupo: recusa, exceto dentro da Fortaleza" e no passo 5 "O cerco não abre exceção nenhuma" (S3-I1). |
| B3 | Cofre da guilda ou do castelo | **RESOLVIDO** | `castle-siege.md` §3.5.5 (l. 143): "O cofre nunca muda de mãos"; §3.5.6 (l. 146): "**O cofre é da guilda** [...] a dona anterior não perde o ouro". `guilds-and-war.md` §3.7 (l. 131–132): "perder o castelo não passa o ouro para a nova dona". | Efeito econômico em D3-W6. |
| B4 | Canal 1 lotado, lista da dona, quem está dentro às 21:00 e 21:10 | **PARCIAL** | Instância: §3.2 (l. 73–74) "a Fortaleza é uma instância separada dos canais normais, com vaga só para os até 100 da lista". Lista da dona: l. 70–72 "A dona marca os 25 dela [...] de quinta 12:00 até sábado 20:59. Sem lista marcada, entram os 25 primeiros membros [...]". Virada: §3.6 (l. 163–164). `maps-and-events.md` §3.9 (l. 194) igual. | A volta para "a vila" não diz para qual canal, nem o que acontece com canal cheio ou com quem cai e reconecta (S3-B2). A instância fora da batalha não tem vaga definida (S3-W5). A lista dos atacantes é marcada no domingo/segunda, mas as travas só começam na quinta (S3-W3). A reserva por "ordem de entrada na guilda" usa um dado que o código não guarda (S3-W4). |
| B5 | Com melhorias o castelo não cai | **PARCIAL** | §3.3 (l. 100–101): "a estátua só recupera vida depois de 10 s sem levar dano". Meta (l. 102–104): "25 atacantes [...] quebram um portão na **melhoria 3** em cerca de 2 minutos e as 4 estátuas na **melhoria 3** em cerca de 3 minutos, para que um selo caiba nos 10 minutos mesmo contra o castelo no máximo". | Somando a própria meta, o caminho todo leva cerca de 9,5 min sem nenhum defensor: são 3 portões em sequência, mais as estátuas e o selo. As duas metas também pedem DPS diferentes do mesmo grupo. Ver D3-W1. |
| B6 | Líder que sai ou guilda que se dissolve no meio | **RESOLVIDO** (com efeitos colaterais) | §3.1 (l. 54–56): travas de `LEAVE`, `KICK`, `DISBAND` e aliança "de quinta 12:00 até sábado 21:10". §3.5.2 (l. 133–134): "Líderes das guildas aliadas não selam". Edge Cases (l. 200): "Líder da guilda principal offline na batalha: a aliança dele luta, mas não sela até ele voltar. Ninguém herda o selo." | O líder vira ponto único de falha, sem como passar a liderança (S3-W2). Nada garante que o líder esteja na própria lista de 25 (S3-W2). Antes da quinta, ainda dá para mudar de guilda e de aliança (S3-W3). |

### Design da 2ª rodada (D-*)

| ID | Achado | Status | Evidência |
|---|---|---|---|
| D-B1 | Castelo melhorado não cai | **PARCIAL** | O mesmo que o B5. A cura fora de combate resolve a estátua imortal. A meta de tempo ainda não fecha: D3-W1. |
| D-W1 | Ascensão só no R = 50 | **AINDA ABERTO** | `progression.md` §3.1 (l. 76–77), sem mudança: "libera só no nível 400 **depois do último renascimento** (R = 50)". |
| D-W2 | Poder no mesmo nível varia até 10× (R 0 contra R 50) | **AINDA ABERTO** | `progression.md` §3.1 (l. 62–63): "`500 × renascimentos` pontos livres". Não há meta por faixa de R. A Invasão de nível 20+ continua sem nível máximo (`maps-and-events.md` §3.9, l. 173). |
| D-W3 | Inflação de ouro | **AINDA ABERTO** (agravado) | `social-economy.md` §3.5 (l. 115): "imposto do castelo (planejado, vai para o dono, não sai do jogo)". Agora o cofre nunca muda de mãos, e o ouro fica preso na guilda que já foi dona: D3-W6. |
| D-W4 | Inscrição dominada por Insígnia e pelo Comandante | **AINDA ABERTO** (agravado) | `castle-siege.md` §3.2 (l. 63–64): "Insígnia [...] empilhável e trocável"; "`pontos = insígnias × 5 + membros da guilda + nível do líder ÷ 4`". Não há teto, e o texto não diz se a Insígnia é consumida. Com 4 lados, isso abre a aliança-fantoche: D3-W3. |
| D-W5 | Sábado 21:00 deixa o servidor sem nada | **AINDA ABERTO** (perdeu o motivo) | `maps-and-events.md` §3.9 (l. 171): "no sábado, a Invasão das 21:00 não acontece". Com o cerco em instância própria, o choque de canal sumiu. D3-W5. |
| D-W6 | Carga de atenção na caça | **AINDA ABERTO** | Nenhuma mudança no loop de caça. Não existe GDD de HUD (`systems-index.md` l. 49: "— (`docs/UI_GUIDE.md`)"). O cerco somou carga própria: D3-W8. |
| D-W7 | Prêmios positivos demais (Fenda, Soberano, Arauto) | **AINDA ABERTO** | `maps-and-events.md` §3.7 (l. 135): "Não há prêmio por contribuição." `monsters-and-drops.md` §3.1: Soberano "240 s", Ascendente "chefe 20%". |
| D-W8 | O concept não registra o cerco nem os desvios | **AINDA ABERTO** | `game-concept.md` Core Loop, Session-Level (l. 97): só Invasão e Fenda. Retention Hooks (l. 104): "guilda e guerra", sem o cerco. Os anti-pilares não registram a morte sem custo nem o cerco de 10 min. |

### Cenários da 2ª rodada (S-*)

| ID | Achado | Status | Evidência |
|---|---|---|---|
| S-B1 | "Lado" com dois sentidos | **RESOLVIDO** | Ver B2. Há um ponto de renascer por aliança (l. 88, 152), e o pedestal vale "desde que seja do mesmo lado (aliança)" (l. 211). |
| S-B2 | Canal 1, lista do defensor, virada | **PARCIAL** | Ver B4. Achado novo: S3-B2. |
| S-B3 | Líder sai, guilda se dissolve | **RESOLVIDO** | Ver B6. Efeitos colaterais em S3-W2 e S3-W3. |
| S-W1 | Loot do grupo, reserva depois de sair do grupo | **AINDA ABERTO** | `party-and-pk.md` §3.2 (l. 57), sem mudança. |
| S-W2 | Reserva de 30 s do PK que morre e volta | **AINDA ABERTO** (intencional, falta escrever) | `party-and-pk.md` §3.7 (l. 156, 159), sem mudança. Ver o cenário 4 e o S3-W6. |
| S-W3 | O PK vence a Fenda: prêmio "aos pés" do morto e prêmio que cabe só em parte | **AINDA ABERTO** | `maps-and-events.md` §3.8 (l. 151–152), sem mudança. S3-W6. |
| S-W4 | Imposto entre prévia e execução, na falha e na troca de dono | **AINDA ABERTO** | `castle-siege.md` §3.7 (l. 168–171) só mudou o destino (cofre da guilda). S3-W7. |
| S-W5 | Grupo misto entre lados | **PARCIAL** | Edge Cases (l. 206–207): "o grupo não protege [...] O grupo também não divide experiência lá." Os buffs de grupo continuam passando para o outro lado: S3-W1. |
| S-W6 | Guerra combinada livra o PK e infla o ranking | **AINDA ABERTO** | `guilds-and-war.md` Edge Cases (l. 157): "Não há limite de guerras por dia." |
| S-I1 | Ranking e Ascensão | **PARCIAL** | `progression.md` §4 (l. 113) foi corrigida. A §3.1 (l. 66, 73) ainda diz "Libera ao chegar ao 400 pela primeira vez" e "Ranking: pontuação = `400 × renascimentos + nível`", sem a marca de código atual. |
| S-I2 | Líder que renasce na semana do cerco | **AINDA ABERTO** (aceitável, é o MU) | `guilds-and-war.md` §3.5 (l. 114): "conferido só na inscrição". |
| S-I3 | Melhorias protegem quem está com o selo | **ABERTO** (aceitável) | §3.5.5 (l. 143), sem mudança. Com a cura fora de combate, ficou menos grave. |
| S-I4 | Fortaleza fora da batalha: tem monstros? | **RESOLVIDO** (sobra uma pergunta) | `maps-and-events.md` §3.1 (l. 50): "Monstros: nenhum; estruturas do cerco". Falta dizer para que o mapa serve fora do sábado e quantos cabem nele (S3-W5). |
| S-I5 | Runa da Muralha rara | **ABERTO** (info) | `monsters-and-drops.md` §3.1 (l. 117): "1‰ (chefe 10%)", sem mudança. |

**Resíduos da 1ª rodada** que a 2ª deixou abertos e que não mudaram: R1 D-W2a (o dono da morte sempre leva experiência),
R1 D-W2b/c (Invasão e Soberano), R1 D-W2d (guerras combinadas), R1 D-W4 (penas sem destino), R1 D-W7 (as cinco Player
Fantasy `[inferred — confirm]` continuam: `classes-and-attributes.md` l. 43, `combat-and-skills.md` l. 44,
`items-and-forge.md` l. 40, `monsters-and-drops.md` l. 38, `progression.md` l. 41), R1 D-W8 (anéis de chão contra os
pedestais) e R1 S4 info (imposto na falha da forja).

---

## Design — Bloqueios

Nenhum bloqueio novo de design. As decisões da 2ª rodada fecharam as contradições de regra. O que sobrou no design é
tuning e incentivo (avisos abaixo). Os dois bloqueios novos são de estado e aparecem nos cenários.

---

## Design — Avisos

### D3-W1. A meta do playtest contra o castelo no máximo não fecha nos 10 minutos (resto do B5/D-B1). Prioridade alta.
- **Texto:** `castle-siege.md` §3.3 (l. 102–104): "quebram um portão na **melhoria 3** em cerca de 2 minutos e as 4 estátuas na **melhoria 3** em cerca de 3 minutos, para que um selo caiba nos 10 minutos mesmo contra o castelo no máximo". Tabela (l. 83): "Portões \| 3 (externo, do meio e interno), em sequência".
- **Conta (estimativa):**
  - Os 3 portões são em sequência: 3 × 2 min = 6 min. As estátuas levam 3 min, e o selo 30 s. Dá cerca de **9,5 min**, sem deslocamento num mapa de 200 m, sem defensor, sem as outras 2 alianças atacantes e sem firmar a Pedra (60 s).
  - As duas metas também pedem DPS diferentes do mesmo grupo de 25. Contra um portão: `3 000 000 / 120 s ≈ 25 000/s` (defesa 520). Contra as estátuas: `4 × 2 500 000 / 180 s ≈ 55 600/s` (defesa 550, quase a mesma). A meta da 2ª rodada já tinha essa diferença de 2× (4 200/s contra 8 900/s).
- **Efeito:** contra 25 defensores ativos, o castelo no máximo continua sem cair. A bola de neve só mudou de causa: era a cura da estátua, agora é o tempo do caminho. Isso pesa contra o pilar 3 e contra a decisão de que "a batalha fica em 10 minutos".
- **Opções:**
  1. A meta passa a valer para o **caminho inteiro**: por exemplo, "3 portões + 4 estátuas + selo em ≤ 5 min sem oposição, contra a melhoria 3". Isso deixa uns 5 min para a luta e para a inversão.
  2. Quebrar só o portão externo abre o pátio, e os portões do meio e o interno passam a ser atalhos.
  3. Limitar a melhoria a um nível por semana e perder um nível a cada cerco perdido (decaimento).
  4. Aceitar que o castelo no máximo só cai quando o defensor não aparece (estilo MU de 2 h, mas em 10 min). Isso vai contra a decisão do autor.
- **Recomendação:** 1, com uma única referência de DPS por grupo. Assim o playtest confere uma conta só.

### D3-W2. Quatro lados e 10 minutos favorecem quem espera e quem defende
- **Texto:** §3.4 (l. 119): "os atacantes também podem se atacar". §3.5.3: só um líder sela por vez, no pedestal central. Regra da estátua (l. 100): "só recupera vida depois de 10 s sem levar dano".
- **Problema:**
  - A meta de D3-W1 supõe 25 atacantes batendo nas estruturas sem ninguém atrapalhar. Com 3 alianças que se atacam, quem quebra as estátuas abre o escudo para as outras duas. A estratégia dominante para B e C é esperar A gastar tempo e vida nas estátuas e depois matar os pedestais de A.
  - Cada vez que A se vira para lutar contra B, as estátuas ganham uma janela de 10 s e começam a se curar.
  - Juntando isso ao tempo de D3-W1, a saída mais provável é "ninguém sela, a dona continua" (l. 144). É coerente com o MU, mas lá a batalha tem 2 h para a disputa se resolver.
- **Opções:** (a) aceitar como emergente e medir no playtest a taxa de cercos "sem selo"; (b) a vida das estruturas cai com o número de alianças atacantes, ou a meta passa a ser "com 2 alianças disputando"; (c) a estátua se cura menos, em vez de não se curar (por exemplo, metade da taxa em combate e a taxa cheia fora dele).
- **Recomendação:** (a) + registrar no Tuning uma métrica "% de cercos com pelo menos um selo" com um alvo (ex.: ≥ 50%), para o autor decidir com dados.

### D3-W3. Aliança-fantoche: a dona pode ocupar vagas de atacante (D-W4 agravado)
- **Texto:** §3.2 (l. 60, 63–64): requisitos "líder com nível 200 ou mais, guilda com pelo menos 20 membros e pelo menos uma guilda aliada"; a Insígnia é "trocável", vale "× 5" e não tem teto. `items-and-forge.md` §3.4: "empilhável, trocável".
- **Problema:**
  - A dona recebe o imposto e pode comprar Insígnias no mercado para uma aliança amiga ou de personagens alternativos. Com isso, essa aliança entra entre as 3 atacantes.
  - Com 4 lados e ataque livre entre atacantes, o fantoche ocupa uma das 3 vagas, nunca sela e ainda bate nas alianças atacantes de verdade. O conluio "não ataco a dona" não pode ser proibido por regra.
  - O texto também não diz se a Insígnia é consumida na entrega, nem se volta para quem não foi escolhido.
- **Opções:** teto de Insígnias por guilda (ex.: as Insígnias contam no máximo tanto quanto os membros); Insígnia vinculada depois do drop (não trocável), para pesar a caça e não o ouro; Insígnia sempre consumida; a classificação conta só membros com nível ≥ N.
- **Recomendação:** teto + consumo sempre, escrito na §3.2. Vincular a Insígnia muda a economia, então é decisão do autor. O conluio fica como risco aceito (é o MU).

### D3-W4. Leitura: 4 lados com 2 ícones
- **Texto:** §3.4 (l. 117): "atacantes levam o ícone de espada e defensores o de escudo. Os líderes levam a coroa, vermelha nos atacantes e azul nos defensores." §3.4 (l. 122): "ataca-se qualquer outro lado sem tecla extra." Art bible, pilar visual 3 (`game-concept.md` l. 140): "Cem heróis, uma leitura". `guilds-and-war.md` Edge Cases (l. 158): o código não tem brasão.
- **Problema:** os três lados atacantes usam a mesma espada e a mesma coroa vermelha. A regra de ataque protege o aliado, mas o jogador não consegue ver à distância quem é da sua aliança e quem é inimigo. Também não consegue ver qual coroa vermelha está selando. Isso quebra o pilar visual 3 e cria cliques "recusados" sem explicação.
- **Opções:** uma cor por lado (4 cores) no nome e no ícone; o nome da aliança acima da cabeça; marcar o próprio lado de um jeito e "todos os outros" de outro (amigo e inimigo, em vez de atacante e defensor).
- **Recomendação:** amigo e inimigo relativos a quem olha, mais uma cor por aliança no placar e na coroa. Registrar no GDD de HUD (sistema 23).

### D3-W5. O motivo de cancelar a Invasão de sábado sumiu (D-W5)
- **Texto:** `maps-and-events.md` §3.9 (l. 171): "no sábado, a Invasão das 21:00 não acontece, porque é a hora da batalha do cerco". §3.9 (l. 194–195): os do cerco "não ocupam vaga do canal 1".
- **Problema:** o cerco leva no máximo 100 heróis. Os outros canais e o resto do canal 1 ficam sem evento no pico da semana. Com a instância, a Invasão não disputa mais o espaço nem o canal. Ela só disputa a atenção dos 100 inscritos.
- **Opções:** rodar a Invasão das 21:00 normalmente; ou passá-la para 21:15, para os inscritos voltarem a tempo (a Fenda já está às 21:30).
- **Recomendação:** passar para 21:15 no sábado. O texto do Edge Case de `castle-siege.md` (l. 210) muda junto.

### D3-W6. O ouro do imposto fica preso nos cofres de guilda (D-W3)
- **Texto:** `castle-siege.md` §3.7 (l. 169): "O imposto cai no cofre da guilda". `guilds-and-war.md` §3.7 (l. 131): "O cofre é sempre da guilda". `social-economy.md` §3.5 (l. 115): "não sai do jogo".
- **Problema:** antes o imposto, pelo menos, pagava as melhorias de quem herdava o castelo. Agora o ouro fica para sempre com quem já foi dona. A única saída dele são as melhorias (de 1 a 3 M por nível), que somam pouco perto de um imposto de 10% sobre forjas de até `12 kk × 3,5 ≈ 42 M`. O cofre vira um tesouro que cresce e pode pagar Insígnias (D3-W3) e fantoches.
  - Ponto positivo: a ex-dona fica com dinheiro para tentar de novo. Isso funciona como recuperação.
- **Opções:** (a) parte do imposto (ex.: 50%) some do jogo, como saída de ouro; (b) uma taxa semanal de "manutenção do castelo" sai do cofre da dona; (c) aceitar e medir no relatório de ouro (`social-economy.md` Definition of Done).
- **Recomendação:** (a). É um botão simples no Tuning e fecha a saída de ouro que falta no D-W3.

### D3-W7. A cura da estátua virou um enfeite
- **Texto:** §3.3 (l. 96): "Estátua: recuperação de vida \| 0% \| 1% \| 2% \| 3%"; (l. 100): "só recupera vida depois de 10 s sem levar dano". `combat-and-skills.md` §3.1: a chaga dá "dano por segundo".
- **Problema:**
  - Basta um herói acertar cada estátua a cada 9 s, ou deixar uma chaga nela, para nenhuma estátua se curar. A cura só volta quando os atacantes saem do pátio, e aí ela já não decide a batalha.
  - A melhoria de recuperação não tem custo próprio na lista (l. 108–111). Não está dito se vem junto com a melhoria de vida (R2 C-W9).
  - O texto também não diz se a chaga pega em estrutura, nem se o tique de chaga conta como "dano" para a regra dos 10 s.
- **Opções:** tirar a recuperação da tabela; ou manter e dizer que ela vem junto com a melhoria de vida; definir que a chaga e as armas de cerco contam como dano.
- **Recomendação:** manter, mas escrever que a recuperação vem com a melhoria de vida e que qualquer dano, inclusive a chaga, reinicia os 10 s. É o fim pretendido (o cerco continua possível) com custo zero de regra.

### D3-W8. Carga de atenção no cerco (soma ao D-W6)
- **Sistemas ativos ao mesmo tempo, para um atacante:** combate e poções; 3 lados inimigos com o mesmo ícone (D3-W4); estruturas (portões, estátuas, torres); armas de cerco; selo e pedestais; Pedra da Vida (firmar, defender, curar a 3 m); placar e tempo; e o escudo da Torre. São 7 ou mais, acima do limite de 4.
- Num evento de raide isso é aceitável, mas só com uma HUD que dê prioridade: o estado do selo e dos pedestais sempre visível, e o resto no log.
- **Recomendação:** o GDD de HUD (sistema 23) precisa existir antes da implementação do cerco, com a barra do selo, quem está nos pedestais e as cores de lado (D3-W4). `castle-siege.md` Dependencies (l. 223) já pede "ícones de lado, barra do selo, placar e tempo", mas o índice não tem GDD de HUD.

---

## Cenários (lista)

1. **Sábado 21:00–21:10 com 4 lados: A sela, os lados se invertem, D tenta retomar, e B e C estão na Torre** (cerco, PK, combate, grupo). Bloqueio S3-B1; avisos S3-W1 e S3-W5; info S3-I1.
2. **Abertura e fechamento da instância: entrada pelos Vales de vários canais, expulsão às 21:00, volta às 21:10 e herói que cai** (cerco, mapas, canais, persistência). Bloqueio S3-B2; aviso S3-W5.
3. **Líder da principal offline ou tentando sair na semana do cerco; listas marcadas na segunda; aliança que muda antes da quinta** (cerco, guildas, aliança). Avisos S3-W2, S3-W3 e S3-W4.
4. **O PK morre na Invasão da hora cheia e depois vence a Fenda; o mesmo PK no cerco** (PK, eventos, drops, cerco). Aviso S3-W6; info S3-I2.
5. **Venda de item alto: +13 Ascendente na loja pessoal com preço em runas, forja no Bram com imposto, Pedra da Vida forjada pelo atacante, troca de dono às 21:10** (loja, troca, forja, cerco, cofre). Aviso S3-W7; infos S3-I3 a S3-I6.

---

## Cenários — Bloqueios

### S3-B1. Inversão: o escudo religa com atacantes dentro da Torre, e o texto não exige o escudo desligado para começar o selo (cenário 1)

**Gatilho:** 21:06. O líder de A conclui o selo. Os pedestais laterais têm 2 membros de A. Em volta, ainda vivos dentro da
área do escudo, estão o líder de D (a dona anterior, que defendia o topo) e 5 membros de B, que tinham subido com o escudo
desligado.

**Texto:**
- §3.5.1 (l. 132): "As 4 estátuas caem, e o escudo da Torre do Selo desliga. Enquanto o escudo está ligado, só defensores passam."
- §3.5.2 (l. 133): "O líder da **guilda principal** de uma aliança atacante sobe ao topo e começa o selo no pedestal central."
- §3.5.5 (l. 137–138): "Os lados se **invertem**: [...] a aliança da dona anterior vira um lado atacante. [...] As estátuas voltam com vida cheia e o escudo religa. A batalha continua."
- Acceptance (l. 249): "Na batalha, o escudo da Torre só desliga com as 4 estátuas destruídas." Nenhum critério nem passo diz que o selo **exige** o escudo desligado.

**Falhas:**
1. **Re-selo sem passar pelas estruturas:** o líder de D já está no topo e agora é atacante. Pelo texto, nada o impede de começar o selo assim que A deixar o pedestal central (ou de matar os pedestais de A e começar). O mesmo vale para o líder de B. O passo "estátuas voltam com vida cheia e o escudo religa", que deveria dar fôlego à nova dona, não tem efeito para quem já está dentro. A batalha vira um ping-pong de selos de 30 s no topo.
2. **Estado sem definição:** heróis que não são defensores ficam **dentro** de um escudo que "só deixa defensores passar". O texto não diz se eles são empurrados para fora, levados ao ponto de renascer ou podem ficar, nem se podem sair pelo escudo.
3. **Pedestal central ocupado:** o líder de A (agora defensor) continua parado no pedestal. O texto não diz se o pedestal "pertence" a alguém depois do selo, nem se um atacante pode começar o selo com um defensor em cima.

**Opções:**
- (a) **O selo exige o escudo desligado** (pré-condição do passo 2, checada a cada tick). Na inversão, todo herói que não é do novo lado defensor e está dentro da área do escudo vai para o ponto de renascer do próprio lado, sem morrer. Os pedestais ficam livres.
- (b) Só a pré-condição de (a), deixando os atacantes presos lá dentro. É mais simples, mas o pedestal vira um ponto de luta permanente, sem a camada das estátuas.
- (c) Inversão "dura": todos os heróis do mapa voltam ao ponto de renascer do próprio lado, como no começo da batalha.

**Recomendação:** (a). Mantém o desenho de três camadas (portões, estátuas, Torre) depois de cada selo e não pune o resto
do mapa. Entra em `castle-siege.md` §3.5 (passos 2 e 5) e num critério de aceite ("ninguém começa o selo com o escudo ligado").

### S3-B2. A volta da instância para os canais não está definida: qual canal, canal cheio e quem reconecta (cenário 2)

**Gatilho:** sábado 21:10:00. Ninguém da aliança C selou. Os 25 de C vieram de três canais diferentes. Entre 21:00 e 21:10,
o canal 2 encheu (100 de 100), porque os inscritos liberaram as vagas ao entrar na instância. Outro herói de C caiu às 21:08
e reconecta às 21:15.

**Texto:**
- `castle-siege.md` §3.2 (l. 73–74): "a Fortaleza é uma instância separada dos canais normais [...]. Ela não ocupa vaga do canal 1 nem de outro canal."
- §3.6 (l. 163–164): "às 21:00, quem está na Fortaleza e não está numa lista de 25 vai para a vila. Às 21:10, todos os participantes voltam para a vila, exceto a nova dona e as aliadas".
- `maps-and-events.md` §3.9 (l. 192–194): "Portal no Vale [...] Ele só abre para os 25 inscritos [...]". §3.4 (l. 102): "Este GDD é o dono das regras de viagem", mas a lista dele não tem as levadas das 21:00 e das 21:10.
- `systems-index.md` (l. 46): "Contas, servidores e canais" não tem GDD ("— (`docs/SERVIDOR-*.md`)"). `castle-siege.md` Dependencies não tem linha para Canais (20).

**Falhas:**
1. **Qual vila:** a de qualquer canal, a do canal de onde o herói veio, ou a do canal 1? Nenhum texto diz.
2. **Canal cheio:** se a vaga de origem foi ocupada, a volta forçada para um canal cheio não tem resultado definido. As saídas possíveis (passar do limite, mandar para outro canal, ficar na instância) mudam a arquitetura de canais.
3. **Queda e reconexão:** um herói que cai dentro da Fortaleza fica salvo com a posição no mapa 5. Se ele entra de novo durante a batalha, o texto não diz se volta para a instância (e se a vaga dele na lista continua). Se entra depois das 21:10, e não é da dona, fica salvo num mapa onde não pode estar.
4. **Mesmo problema às 21:00:** os membros da dona que estavam na Fortaleza fora da lista são mandados "para a vila" de um canal que não está definido.

**Opções:**
- (a) **Reserva de vaga:** a vaga do canal de origem fica guardada enquanto o herói está na instância, e ele sempre volta para ela, na Fonte (o servidor pode passar do limite em até 100 só nesse caso).
- (b) Volta para o canal de origem e, se ele estiver cheio, para o canal com mais vagas, com uma mensagem.
- (c) A instância é "do canal 1": todos voltam ao canal 1, que tem 100 vagas reservadas no sábado das 20:30 às 21:20.
- Em todos os casos: no login, um herói salvo no mapa 5 que não tem acesso a ele naquela hora vai para a Fonte. Quem cai durante a batalha pode voltar à instância até 21:10, se estiver na lista.

**Recomendação:** (b) + a regra de login. Não exige mudar o limite do canal e pode ser escrita em `maps-and-events.md`
§3.4 (dono da viagem), com uma linha "Canais (20) \| este depende" em `castle-siege.md`. Quando houver um GDD do sistema 20,
a regra passa para ele.

---

## Cenários — Avisos

### S3-W1. Texto que ainda supõe dois lados: armas de cerco, torres, Pedra e buffs de grupo (cenário 1)
- **Texto:**
  - §3.3 (l. 87): "Armas de cerco \| 2 por lado, fixas". Com 4 lados, isso pode querer dizer 8 armas, ou 2 do defensor e 2 divididas entre as 3 atacantes.
  - §3.3 (l. 85): "Torres de guarda \| [...] atacam invasores por perto". Não diz de quem são as torres nem quem elas atacam depois da inversão (o R2 C-W9 apontava isso, e continua sem resposta).
  - §3.6 (l. 156–157): a Pedra "recupera vida, mana e vigor de quem está a até 3 m"; "Os dois lados podem destruir a pedra". A cura não se limita ao lado dono, então um herói de B que encosta na Pedra de A se cura.
  - Edge Cases (l. 206–207): o grupo "não protege" e "não divide experiência" na Fortaleza. Mas `party-and-pk.md` §3.2 (l. 58): os buffs de grupo "atingem membros vivos no mesmo mapa". Um grupo com gente de D e de B se buffa durante a luta, e isso dá aos dois um conluio com vantagem mecânica.
  - Também não está escrito se os defensores podem bater nos próprios portões e estátuas.
- **Opções e recomendação:** uma frase de regra geral: "As estruturas (portões, estátuas, torres, armas de cerco) são sempre do lado defensor atual e trocam de dono na inversão. Só outros lados causam dano nelas. A Pedra cura só o lado dono. Na Fortaleza, os buffs de grupo só pegam em quem é do mesmo lado." As armas de cerco ficam "2 do lado defensor e 1 por aliança atacante", ou saem da 1ª versão.

### S3-W2. O líder da principal é ponto único de falha, e as travas tiram a saída (cenário 3)
- **Texto:**
  - Edge Cases (l. 200): "a aliança dele luta, mas não sela até ele voltar. Ninguém herda o selo."
  - `guilds-and-war.md` §3.2 (l. 58): "Não existe passar a liderança por comando."
  - §3.1 (l. 54–56): as travas bloqueiam `LEAVE` e `DISBAND` de quinta 12:00 até sábado 21:10.
  - §3.2 (l. 70): "o líder da guilda principal [...] marca os 25 na inscrição". Nada obriga o líder a estar na própria lista.
- **Problemas:**
  1. Se o líder some na quinta (sem internet, para de jogar, conta banida), a aliança fica 57 h presa, sem poder selar, sair ou se reorganizar. Fora da semana, a única troca de líder é ele sair da guilda (`LEAVE`). Um líder que larga o jogo sem sair prende a guilda para sempre, inclusive a dona.
  2. O líder que esquece de se marcar entre os 25 não entra na Fortaleza, e a aliança não sela no cerco inteiro. O sistema deixa marcar uma lista que já não pode vencer.
  3. Abuso possível: uma aliança-fantoche (D3-W3) inscreve um líder que nunca entra. Isso é de propósito, mas o servidor não distingue esse caso do caso honesto.
- **Opções:** (a) o líder da principal entra na lista de 25 automaticamente; (b) comando de passar a liderança (`GUILD LEADER <nome>`), bloqueado só durante as travas; (c) um oficial marcado como "porta-selo" na inscrição, que sela se o líder estiver offline às 21:00 (o autor decidiu "ninguém herda", então isso muda uma decisão).
- **Recomendação:** (a) + (b). Os dois mantêm a decisão "só o líder sela" e tiram o estado preso. O (b) também resolve a dona com líder sumido.

### S3-W3. Entre a inscrição (segunda) e as travas (quinta), as listas ficam velhas (cenário 3)
- **Texto:**
  - §3.1 (l. 46): inscrição de "domingo 00:00 até segunda 23:59"; travas (l. 54) só "de quinta 12:00".
  - §3.2 (l. 70): os atacantes marcam os 25 "na inscrição". A dona marca até "sábado 20:59".
  - Edge Cases (l. 205): "**Herói em dois lados:** impossível, porque o lado vem da aliança e as travas impedem trocar de guilda na semana."
- **Problemas:**
  1. Na terça, um herói marcado na lista de A sai da guilda e entra numa guilda da aliança B. No sábado, ele está numa lista de A, mas o lado dele vem da aliança (B). O Edge Case diz que isso é "impossível", mas as travas só começam depois. A frase está errada para o intervalo de segunda a quinta.
  2. Uma guilda sai da aliança A na quarta: os membros dela continuam na lista de A? A aliança A ainda cumpre "pelo menos uma guilda aliada" e "20 membros", que só foram conferidos na inscrição?
  3. Assimetria: o atacante não pode corrigir a lista depois da segunda, e a dona pode até sábado 20:59. Isso favorece o defensor (soma ao D3-W1).
  4. Não está dito em que momento os "membros da guilda" da fórmula de classificação são contados (na inscrição ou no anúncio de quinta). Convites em massa na quarta à noite inflam a conta.
- **Opções:** (a) as listas dos atacantes também podem ser editadas de quinta 12:00 até sábado 20:59, igual à da dona; (b) na hora de entrar, o servidor confere que o herói ainda é da aliança da lista (senão a vaga fica vazia); (c) adiantar as travas para segunda 23:59.
- **Recomendação:** (a) + (b), e a classificação usa os números do fim da janela de Insígnias (quarta 00:00). Corrigir o Edge Case "Herói em dois lados" para "impossível a partir de quinta 12:00".

### S3-W4. A lista de reserva usa um dado que o código não tem (cenário 3)
- **Texto:** §3.2 (l. 71–72): "Sem lista marcada, entram os 25 primeiros membros da aliança pela ordem de entrada na guilda". `guilds-and-war.md` Edge Cases (l. 151): "a ordem do 'primeiro oficial' é a ordem interna do dicionário, não a antiguidade real."
- **Problema:** a "ordem de entrada" não é guardada. Numa aliança de 3 guildas, ela também tem de comparar as datas de entrada de guildas diferentes. Sem uma data salva, a reserva fica à mercê da ordem interna do dicionário.
- **Opção e recomendação:** salvar `JoinedAt` por membro (persistência de guilda, `guilds-and-war.md` §3.2) e usar a mesma data para o herdeiro do líder. Escrever a regra de desempate entre as guildas (ex.: a principal primeiro, depois a data).

### S3-W5. A Fortaleza fora da batalha: quantos cabem, de que canal, para quê (cenários 1 e 2)
- **Texto:** §3.1 (l. 52): "Fora da batalha, o mapa da Fortaleza fica aberto só para a guilda dona e as aliadas." §3.2 (l. 73): "com vaga só para os até 100 da lista". `maps-and-events.md` §3.1 (l. 50): "Monstros: nenhum".
- **Problema:** uma aliança de 3 guildas pode ter até 240 membros (80 por guilda). A instância "só para 100" não diz quantos cabem fora da batalha, nem se há uma instância por canal ou uma só para o servidor. Às 21:10, "a nova dona e as aliadas [...] podem ficar". O mapa não tem monstros nem serviços, então não está dito para que ele serve fora do sábado.
- **Recomendação:** uma linha: "Fora da batalha: uma instância, com o mesmo limite do canal (100), só para a dona e as aliadas, sem combate." Ou fechar o mapa fora da batalha e deixar o prestígio para o título e o estandarte (§3.7).

### S3-W6. O PK num evento (resto de S-W2 e S-W3) (cenário 4)
- **Gatilho:** 14:00, Invasão. Um PK de grau 2 com a mochila cheia morre a 10 m da área segura para outro herói. Às 15:30, ele fica em 1º na Fenda, mas está morto no momento em que o Colosso morre.
- **Texto:**
  - `party-and-pk.md` §3.7 (l. 153, 156, 159): "grau 2: 25%"; "O item cai sem dono, sem a reserva de 30 s"; "O item cai no lugar onde o herói morreu". Os drops **dele** de monstros do evento continuam reservados por 30 s (`monsters-and-drops.md` §3.1), e a Fonte fica a cerca de 80 m.
  - `maps-and-events.md` §3.8 (l. 151–152): "Os 5 primeiros [...] que ainda estão online recebem o prêmio direto no inventário. Com o inventário cheio, o prêmio fica no chão aos pés do herói".
- **O que funciona:** a queda e o lugar da queda estão definidos, e o PK não usa `/warp` (`maps-and-events.md` §3.4, l. 99), então vai a pé até a Escarpa. Isso é MU, e é intencional.
- **O que falta (igual à 2ª rodada):** "aos pés" de um herói morto é a Fonte, na área segura, ou o ponto da morte? Um prêmio de 3 runas que cabe só em parte não tem regra. Não está escrito se a reserva de 30 s do drop dele continua correndo enquanto ele está morto.
- **Recomendação:** o prêmio da Fenda vai para a mochila e o que não cabe vai para o baú da conta (Ilsa), nunca para o chão. Escrever que a reserva corre normalmente durante a morte.

### S3-W7. O imposto entre a prévia e a execução, na falha e na troca de dono às 21:10 (S-W4) (cenário 5)
- **Gatilho:** sábado 21:12. A aliança A acabou de virar dona. Um herói pede a prévia de um refino +13 no Bram (`8 kk × fator 3,5 ≈ 28 M`). Às 21:13, ele executa.
- **Texto:**
  - `castle-siege.md` §3.7 (l. 168–171): "de 0% a 10%"; "O imposto cai no cofre da guilda"; "Ele só pode ser mudado de 2 h depois do cerco até o próximo"; "Durante a batalha, não há imposto."
  - Formulas (l. 192): "`preço × (1 + taxa)` [...] a diferença vai para o cofre".
  - `items-and-forge.md` §3.3: "prévia e execução de receita".
- **Problemas:**
  1. Das 21:10 às 23:10, a taxa é a que a dona **anterior** escolheu, mas o dinheiro vai para o cofre da **nova** dona. Ninguém escolheu essa combinação.
  2. Entre a prévia e a execução, a taxa pode mudar (ela pode ser mudada a semana toda até o próximo cerco).
  3. Não está dito se a falha da forja (que destrói o item) também paga imposto, nem se o `REPAIR` da Tália paga (a isenção, l. 173, só lista "baú (Ilsa), guilda (Hadrik) e o Capitão").
- **Recomendação:** na troca de dono, a taxa volta a 0% até a nova dona escolher; a execução confere o preço da prévia (como em "Preço mudado na última hora" da loja pessoal); o imposto vale para toda tentativa; o `REPAIR` entra ou sai da lista de isentos de forma explícita.

---

## Cenários — Info

### S3-I1. party-and-pk §3.4 contradiz a si mesmo sobre "exceção do cerco" (cenário 1)
- Passo 3 (l. 91): "Mesmo grupo: recusa, exceto dentro da Fortaleza durante a batalha". Passo 5 (l. 94): "O cerco não abre exceção nenhuma; ele só tira o PK do abate".
- Basta trocar o passo 5 por "O cerco só abre a exceção do grupo (passo 3) e tira o PK do abate (§3.5)". O Summary e o Overview ainda dizem "por outro que não seja do seu grupo" e "O PvP é livre fora da vila" (R2 I-6).

### S3-I2. O PK no cerco (cenário 4)
- Um PK de grau 3 inscrito na lista entra pelo portal (não usa `/warp`), luta e morre sem perder item (`party-and-pk.md` §3.7, l. 157) e sem subir de grau (§3.5). Às 21:10 ele volta para a vila e o tempo de PK continua. Está coerente.
- Detalhe: o abate de um PK dentro da Fortaleza não dá PK de qualquer jeito, então a regra "a vítima já era assassina" não muda nada lá. Não precisa de texto.

### S3-I3. O atacante paga imposto à dona para forjar a Pedra da Vida (R2 I-5) (cenário 5)
- A Pedra é forjada no Bram (`items-and-forge.md` §3.4: "Forja: [...] 5 000 000 de ouro"), e o imposto vale na "forja do Bram" (§3.7). Com 10%, cada Pedra de um atacante paga 500 000 ao cofre da dona.
- A Pedra é "vinculada", então só o líder ou um oficial pode forjá-la para colocá-la. É coerente com o MU (o imposto vale para todos), mas vale uma linha que diga isso, ou o Capitão da Fortaleza forja a Pedra (ele já é isento).

### S3-I4. Venda de item alto: o caminho está fechado (cenário 5)
- Um +13 Ascendente anunciado por "2 Aurora + 1 Eclipse + 500 000" (`social-economy.md` §3.6). A compra é atômica e confere o item ("o anúncio guarda como o item estava", Edge Cases). Se o vendedor tentar refinar o item anunciado, a compra falha. A loja pessoal não paga imposto (l. 158). A troca direta (`TRADE`) aceita até 12 itens e revalida tudo.
- Sem falha nova. A única tensão é de design: todo o mercado de alto valor fica fora do imposto, e a fantasia "cada compra na vila paga imposto para nós" (`castle-siege.md` Player Fantasy, l. 36) vale de fato só para a Tália e o Bram. É coerente com o MU. Vale ajustar a frase da fantasia para "cada compra na loja e cada forja".

### S3-I5. O Tuning do cerco ainda justifica o 25 pelo canal
- Tuning Knobs (l. 231): "Heróis por aliança no cerco \| 25 \| Kezor (decidido: cabe no canal de 100)". Com a instância, a razão passa a ser a meta de carga (Acceptance, l. 260: "16,6 ms por quadro com 100 jogadores", que é orçamento de cliente; R2 I-3 continua aberto).

### S3-I6. As travas pegam até 12 guildas que não têm ninguém na lista
- As travas valem para "as guildas da dona e das alianças atacantes" (l. 54), ou seja, até 4 alianças × 3 guildas. Um membro que não está na lista e quer sair (assédio, briga) fica preso 57 h. É escolha do MU. Vale a mensagem "bloqueado na semana do cerco" dizer até quando ("até sábado 21:10").

---

## Recomendações em ordem

1. S3-B1: o selo exige o escudo desligado; na inversão, quem não é do novo lado defensor e está dentro do escudo vai para o próprio ponto de renascer.
2. S3-B2: a volta da instância vai para o canal de origem (ou o de mais vagas, se estiver cheio); no login, o herói sem acesso ao mapa 5 vai para a Fonte; escrever isso no dono das regras de viagem.
3. D3-W1: a meta do playtest cobre o caminho inteiro (3 portões + 4 estátuas + selo ≤ ~5 min sem oposição na melhoria 3), com uma referência única de DPS.
4. S3-W2 e S3-W3: o líder entra na lista sozinho; comando de passar a liderança fora das travas; os atacantes editam a lista até sábado 20:59; conferir a aliança na entrada.
5. D3-W3 e D3-W6: teto e consumo de Insígnias; parte do imposto sai do jogo.
6. D3-W4 e D3-W8: cores amigo/inimigo e por aliança no GDD de HUD, que passa a ser pré-requisito do cerco.
7. Avisos mecânicos: S3-W1 (estruturas, Pedra e buffs com 4 lados), S3-W4 (`JoinedAt`), S3-W7 (imposto), D3-W5 (Invasão de sábado às 21:15).
