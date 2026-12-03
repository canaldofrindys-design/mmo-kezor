# Arquitetura de Kezor

## Visão geral
```
 ┌──────────────── Cliente Unity (Kezor.Client) ────────────────┐        ┌──────── Servidor (Kezor.Core) ────────┐
 │ KezorGame: entrada do jogador → comandos de texto            │  TCP   │ TcpServerHost (threads só enfileiram) │
 │ ClientState: espelho do mundo montado a partir do servidor   │◄──────►│ GameServer (1 thread, tick fixo)      │
 │ EntityView/Models/WorldBuilder/Effects: só visual            │ linhas │  · sessões, movimento, IA, combate    │
 │ HUD UI Toolkit: orbes, skills, chat, inventário, forja, loja  │ UTF-8  │  · drops, grupo, PvP, evento          │
 └───────────────────────────────────────────────────────────────┘        └────────────────────────────────────────┘
          ▲ só multiplayer: até no "Servidor deste PC" o cliente abre um TcpServerHost local e entra nele por TCP como os outros
```
- **Kezor.Core** (`noEngineReferences`): personagens, combate, itens, runas, forja, monstros, mapa, servidor, protocolo e
  o lado cliente da rede (`ClientState`, conexões). Compila em netstandard2.1, então roda no Unity, num `dotnet` headless e nos testes.
- **Kezor.Client**: tudo que é Unity. Não contém regra de jogo; só lê `ClientState` e envia intenções.

## Servidor autoritativo
O cliente **nunca** decide resultado. Ele manda intenções e o servidor valida tudo:
- `MOVE x z`: o servidor move o personagem na velocidade da classe a cada tick (não existe teleporte; NaN/∞ rejeitados; posição limitada ao mapa).
- `ATTACK id` / `SKILL s id`: o servidor anda até o alcance da arma/skill, checa classe, nível, energia, mana, cooldown global (0,6 s),
  regras de PvP (fora da vila, nível 6+, não atacar o próprio grupo) e rola **todos** os números aleatórios.
- `PICK id`: anda até o item; itens ficam reservados ao dono (e ao grupo dele) por 15 s e somem em 90 s.
- Loja, venda, forja e reparo só funcionam dentro da área segura da vila. Comandos GM só com `ServerOptions.AllowGm`.
- Rede: linha máx. 512 bytes, máx. 60 mensagens/s por conexão (excesso descartado).

### Loop
`GameServer.Tick(dt)`: regeneração (1 s) → intenções dos jogadores → IA dos monstros (Idle → Wander → Chase → Return, com leash de 16 u
e proibição de entrar na vila) → expiração de itens → agendador de evento → snapshots a 10 Hz.
Hosts chamam `Tick` e depois `Pump/Flush` na mesma thread: a lógica não tem locks.

## Protocolo (texto, uma mensagem por linha)
Cliente → servidor: `REGISTER conta senha · AUTH conta senha · CHARS · PLAY nome · CREATE nome GUA|ARC|PAT|LAM|COM|INV|PUN · LOGIN nome (só com RequireAccounts desligado, usado nos testes) · WARP [destino] · MOUNT · VAULT · VPUT slot [qtd] · VTAKE slot [qtd] · VGOLDIN n · VGOLDOUT n · VCLOSE · TRADE nome|ACCEPT|DECLINE|ADD slot|REMOVE slot|GOLD n|LOCK|CONFIRM|CANCEL · GUILD CREATE|INVITE|ACCEPT|LEAVE|KICK|PROMOTE|DEMOTE|DISBAND|INFO|WAR guilda|WARACCEPT|WARDECLINE|WARINFO|VAULT|DEPOSIT n|WITHDRAW n|ALLY INVITE guilda|ALLY ACCEPT|ALLY DECLINE|ALLY LEAVE|ALLY KICK guilda · GSAY texto · ASAY texto · SHOP OPEN nome|ADD slot preço|REMOVE slot|CLOSE|VIEW jogador|BUY jogador slot preço · RANKING GERAL|GUA|ARC|PAT|GUILDAS · EVENTOS (ou AGENDA: próximo horário de cada evento e do cerco, hora de Brasília; funciona sem herói) · SIEGE INFO|REGISTER|INSIGNIA n|LIST [ADD|REMOVE herói]|SEALER herói|UPGRADE PORTAO|ESTATUA VIDA|DEFESA|TAX 0–10|SEAL|STONE · MOVE x z · STOP · ATTACK id · SKILL skill id · PICK id · ADD STR|AGI|VIT|ENE n ·
EQUIP slot · UNEQUIP RightHand|LeftHand|Helm|Armor|Pants|Gloves|Boots · USE slot · RUNE runa alvo · FORGEPREVIEW a,b,c · FORGE a,b,c ·
BUY itemId [qtd] · SELL slot · REPAIR · REBIRTH · SAY texto · PARTY INVITE nome|ACCEPT|LEAVE · STATS · LOOK · INV · HELP · GM ...`

Servidor → cliente:
| Mensagem | Conteúdo |
|---|---|
| `OK …` / `ERR …` / `FAIL …` | resposta a cada comando, na mesma ordem (o cliente casa com uma fila de callbacks) |
| `@TRADE parceiro\|ouro\|travas\|…\|M;…\|T;…` / `@TRADE CLOSE` | estado da troca (os dois lados) |
| `@GUILD nome\|cargo\|membro;cargo;online;canal…` / `@GUILD NONE` | guilda do personagem (canal 0 = fora do jogo; ADR-0016) |
| `@SIEGE SIDES id:cor:principal\|…` / `@SIEGE STATE defensor;escudo;ladoDoSelo;sSelo;sFaltam;lado:abates,…` | batalha do cerco: cores dos lados (ao começar) e estado a cada segundo, só no mapa 105; o lado de cada herói e se ele é o líder do lado (coroa) vão no fim da ficha `P` (`;lado;líder`). `@EV TRANSIT;cerco\|volta` = tela de trânsito até o próximo `@WELCOME` |
| `@EV CHAMP;nome` | campeão da Arena desta semana (o 1º da semana anterior; vazio = nenhum): vai a todos quando muda e a quem entra, logo depois do `@WELCOME`; o cliente mostra "Campeão da Arena" sobre o nome dele (`event-arena.md` §3.8) |
| `@EV NEXT;nome;segundos;HH:mm` | o evento da agenda que começa primeiro, quantos segundos faltam e a hora de Brasília (vazio = nenhum): vai a quem entra no mundo e a todos quando um evento começa; o cliente só conta para baixo e mostra a contagem embaixo do minimapa nos últimos 10 min (ADR-0013 Decisão 9, `hud.md` item 19) |
| `@EV RIFT;onda;lugar;dano;segundos;noPlacar` | placar da Fenda, uma vez por segundo, só para quem está na Escarpa (lugar 0 = ainda sem dano; onda 0 = a fenda fechou); a faixa do evento no HUD mostra a onda, o lugar e o tempo (`maps-and-events.md`) |
| `@ALLY principal\|g1,g2,g3` / `@ALLY NONE` | aliança da guilda, logo depois do `@GUILD` (ADR-0016, Decisão 18) |
| `@PSHOP dono\|título\|aberta\|slot;preço;item…` | vitrine de uma loja pessoal |
| `@RANK tipo\|pos;nome;…` | top 10 do ranking pedido |
| `@WELCOME id mapa` | entrou no mundo ou trocou de mapa (o cliente refaz o cenário) |
| `@VAULT ouro\|I;slot;item…` / `@VAULT CLOSE` | conteúdo do baú enquanto está aberto (perto da guardiã) |
| `@S t\|P;…\|M;…\|D;…` | snapshot 10 Hz das entidades **do mesmo mapa** num raio de 60 m (AOI, `ViewRange`). P = jogador (com o campo de aparência), M = monstro, D = item no chão, B = estandarte, S = estrutura do cerco (`S;id;tipo;lado;nível`, tipo 0 portão, 1 estátua, 2 torre) |
| `@ME …` | status do próprio personagem (só quando muda) |
| `@INV ouro\|I;slot;item…\|E;slot;item…` | inventário/equipamento (quando a versão muda) |
| `@EV TIPO;…` | eventos: `HIT`, `FX` (área), `DIE`, `LVL`, `EXP`, `GOLD`, `CHAT`, `SYS`, `PARTY`, `INVITE`, `EVENT` |

Números sempre em **cultura invariante** (ponto decimal), testado com `pt-BR`. Textos livres passam por `Protocol.Clean` (remove `;` `|` quebras).

## Cliente
- `KezorGame` se cria sozinho no Play (`RuntimeInitializeOnLoadMethod`), constrói o mundo, mostra a tela de entrada e conecta.
- `ClientState.Process(linha)` atualiza entidades/inventário/log; `SyncViews` cria/destrói `EntityView` e interpola posições.
- Clique no chão é resolvido com *ray marching* sobre a mesma função de altura do terreno (`WorldBuilder.Height`), sem colliders.
- Visual: um único material/shader (`Kezor/LowPoly`), malhas flat-shaded com cor por vértice; alfa < 0,5 = emissivo.
  Luz e névoa são globais de shader, então funciona igual no Built-in e no URP.

## Mapas, rotas e persistência
- `MapDefinition.CreateAll()` cria os mapas (Vale, Pântano, Cripta, Escarpa, Fortaleza comum 5 e Fortaleza de batalha 105). Os canais
  montam 1–5; o 105 (`ArtMapId = 5`) só no `World` do cerco (`WorldOptions.MapIds`). Personagens, monstros e itens no chão têm `MapId`; `GameServer.MapOf(id)`.
  Colisão: muralha, obstáculos circulares e, nas masmorras, retângulos de chão (`Floors`), mais o bloqueio da instância
  (`ExtraBlocked`: portões vivos do cerco, `SiegeField`). O cliente desenha a partir dos mesmos dados (cena por `ArtId`).
- `Pathfinder`: A* numa grade de 1 m por mapa (calculada uma vez), 8 vizinhos sem cortar quina e caminho suavizado; usado quando a
  linha reta do jogador bate em algo. Portais e `WARP` chamam `Transfer`, que manda `@WELCOME` com o mapa novo.
- Contas: `Account` (hash PBKDF2-SHA256, até 5 personagens, baú). `IAccountRepository` + `ICharacterRepository`:
  em memória (local/testes) ou `JsonFileRepository` (pastas `accounts/` e `characters/`, escrita atômica via `.tmp`). JSON próprio
  (`MiniJson`), porque o Core não usa pacotes. Salva ao desconectar, a cada `AutosaveSeconds` e em `SaveAll()` no desligamento.

## Batalha do cerco (World 0)
- O servidor dedicado sobe, além dos canais, o `World` 0 da batalha (só o mapa 105, sem porta). Sábado 21:00 o Realm monta os lados e
  manda o `SiegeSetup`; a Fortaleza comum (mapa 5) de cada canal esvazia para a Fonte de Brasas até 21:10.
- Portal do Vale na batalha: o canal grava o herói na chegada do portal, tira do mundo e pede `SiegeEnterRequest`. O Realm aceita
  (lista de 25 por aliança, até 100) e manda o `HeroTicket` ao `World` 0, ou devolve ao canal com o motivo.
- A conexão nunca sai do canal: `SessionRouter` (filas concorrentes) leva as linhas ao `World` 0 e traz as respostas. O convidado lá
  tem o id `canal × 1 000 000 + sessão`. Cada `World` só lê a própria caixa no próprio tick.
- O `World` 0 grava sempre na Fonte de Brasas. Quem cai pode voltar até 21:10 (o `PLAY` vira `Rejoin`); às 21:10 todos voltam ao canal
  da conexão: aliança da dona na Fortaleza comum, os outros na Fonte. Reinício com a batalha em andamento a cancela (a dona fica).

## Troca e guildas
- Troca: estado por par de sessões (`Trade`), oferta guarda a referência do item e o espaço; antes de trocar, `ReferenceEquals` em cada
  espaço garante que ninguém duplica itens movendo-os no meio. `TickTrades` destrava quando um item oferecido muda e cancela por distância.
- Guildas: `Guild` (membros por nome de personagem e cargo) em `IGuildRepository` (memória ou `guilds/*.json`), carregadas ao iniciar.
  O snapshot leva o nome da guilda de cada jogador.
- IA: monstros usam `StepMonster` (A* + `TryStep`) para perseguir e voltar.

## Loja, ranking e guerra
- Loja pessoal por sessão (`PersonalShop`), anúncios com a referência do item e o espaço; `TickShops` derruba anúncios de itens que mudaram.
- `Ranking`: tabela em memória por nome de personagem, salva em `IRankingRepository` (`ranking.json`) junto com o autosave.
- `GuildWar`: placar por guerra; `OnPlayerKilled` chama `CountWarKill` (ponto em vez de infâmia); `TickWars` encerra e grava o resultado.

## Próximos passos (atualizado em 2026-12-02)
Feitos desde o vertical slice: persistência em SQLite ou MySQL com gravação em lote (ADR-0011), login seguro e TLS com pin (ADR-0012),
Realm com canais e guildas compartilhadas (ADR-0010 e ADR-0016), relógio e agenda dos eventos (ADR-0013), cerco ao castelo numa
instância própria (ADR-0015), inventário em grade, conjuntos, as sete classes, os mapas 6 a 10, a Vigília, a Arena e a Maestria.
O que falta:
1. **Medir no hardware de verdade**: soak de 2 canais × 100 bots no VPS de referência (épico `soak-100-bots`, story 003) e o TLS no
   player Mono e IL2CPP (`seguranca-login-tls`, story 003).
2. **Protocolo binário** com opcodes e delta de snapshots e *client-side prediction* do próprio movimento: só se o soak mostrar que o
   texto (ADR-0004) estoura o orçamento de banda do ADR-0014.
3. **Um processo por mapa atrás de um gateway**: só se um canal não couber num processo; hoje o canal é a unidade de escala (ADR-0010).
4. Trocar os modelos procedurais por modelos feitos no Blender (via MCP quando disponível), mantendo os `Rig`: monstros das faixas
   120–400 (hoje com tinta sobre modelos antigos), armaduras do 120+ e as estruturas do cerco.
