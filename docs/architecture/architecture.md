# Kezor — Master Architecture

## Document Status
- Version: 1
- Last Updated: 2026-11-30
- Engine: Unity 6.6 (editor 6000.6.7f1), URP 17.6, C# 9 / .NET Standard 2.1 no `Kezor.Core`; servidor dedicado em .NET (`Build/Headless`)
- GDDs Covered: classes-and-attributes, combat-and-skills, progression, items-and-forge, monsters-and-drops, maps-and-events,
  inventory-and-vault (MVP); party-and-pk, guilds-and-war, social-economy, castle-siege (Vertical Slice a Full Vision)
- ADRs Referenced: ADR-0001 a ADR-0017, todos **Accepted** em 2026-11-30 por Alex Lima, menos o ADR-0005 (`Superseded by ADR-0011`). ADR-0003, 0004 e 0006 estão `Superseded in part` pelos ADR-0010 e 0014
- Architecture Review: 2026-11-30, CONCERNS (`docs/architecture/architecture-review-2026-11-30.md`); TR registry criado (`tr-registry.yaml`, 97 ids)
- Modo: workflow full, docs.density thorough, automation guided
- Decisões desta sessão: DEC-1 (um processo com todos os canais), DEC-2 (SQLite e MySQL) e DEC-3 (uma thread por canal, Realm com fila), decididas por Alex Lima em 2026-11-29
- TD-ARCHITECTURE: 2026-11-29 — REVISED after CONCERNS (threads, IUnitOfWork, IRealm como ator, login fora do tick, IClock em UTC, contagem da rastreabilidade)
- LP-FEASIBILITY: 2026-11-29 — REVISED after CONCERNS (threads, gravador fora do tick, contrato do cerco, roteamento de sessão, RealmBuilder do editor)

> Este documento descreve uma arquitetura que **já existe no código** (commit `3281ff2`) e diz o que muda na Technical Setup.
> Onde o texto diz "hoje", ele descreve o código. Onde diz "alvo", descreve o que os ADRs novos vão decidir.

---

## Engine Knowledge Gap Summary

Unity 6.6 (6000.6.7f1). O conhecimento do modelo vai até mais ou menos o Unity 2022.3, então toda a série Unity 6 é posterior.
Fontes: `docs/engine-reference/unity/VERSION.md`, `breaking-changes.md` (§6.3 → 6.6), `deprecated-apis.md` (§6.3 → 6.6).

O que reduz o risco aqui: a regra do jogo inteira está no `Kezor.Core`, sem `UnityEngine` (ADR-0001), e o servidor dedicado roda
fora do Unity. Os riscos de engine ficam só no cliente.

### HIGH RISK
| Domínio | Mudança | Onde toca o Kezor |
|---|---|---|
| Rendering | URP Compatibility Mode removido no 6.4; passes próprios só com Render Graph (`RecordRenderGraph`). Dynamic batching obsoleto no 6.6. | `KezorUrp.cs`, `KezorBloom.cs`, `LowPoly.cs`, `LocalLights.cs` (ADR-0007). Conferido em 2026-11-29: o cliente não tem `ScriptableRenderPass` nem `RecordRenderGraph`, então a remoção não quebra nada hoje; o risco volta se um pass próprio for escrito Regra: ADR-0007 revisão Decisão 2 (só `ScriptableRendererFeature` + `RecordRenderGraph`). Conferido em 2026-11-30: SRP Batcher ligado e dynamic batching desligado; `KezorBloom.OnRenderImage` não roda na URP e sai (Decisão 1). |
| UI | UI Toolkit 6.6: `UxmlFactory`/`UxmlTraits` removidos (usar `[UxmlElement]`/`[UxmlAttribute]`); `SetRuntimeInputBackend` é erro de compilação; `LegacyInputProcessor` removido. | `Client/UI/*` (ADR-0009). Conferido em 2026-11-29: nenhum uso de `UxmlFactory`, `UxmlTraits` ou `SetRuntimeInputBackend` |
| Scripting / Play Mode | O 6.6 entra no Play sem domain reload em projeto novo. Este projeto tem `m_EnterPlayModeOptionsEnabled: 1` com `m_EnterPlayModeOptions: 0`, ou seja, **com** domain reload e scene reload; os `static` só sobreviveriam se ele fosse desligado. Política: ADR-0007 revisão Decisão 4 e ADR-0017 Decisão 11; desligar é decisão de Alex Lima depois do teste de Play duplo. | `KezorUrp` (sol, luzes, `Volume`), `KezorLook`, `ModelLibrary`/`StaticBatch`, `CombatAudio.I`, caches em `Effects`, `AmbientFx`, `Gear`, `DetailTextures`, `SkillVfx`, `SkillIcons`; UI no ADR-0017 |
| Scripting | `InstanceID` → `EntityId` (8 bytes) no 6.5; acessores legados (`.renderer`, `.collider`, `AddComponent(string)`) removidos. | Cliente; o Core não usa IDs da Unity (ids de entidade são `int` do servidor) |

### MEDIUM RISK
| Domínio | Mudança | Onde toca o Kezor |
|---|---|---|
| Input | Input Manager antigo marcado como obsoleto desde o Unity 6, mas nenhum guia 6.4–6.6 o remove. | `InputK.cs` (ADR-0008) |
| Asset loading | `Resources.Load` continua; Addressables mudaram, mas o projeto não usa. | `ModelLibrary.cs` (ADR-0007). `Resources` fica enquanto couber no orçamento da revisão (Decisões 7 e 8); passar dele reabre Addressables |
| Build | Defines `UNITY_64`/`DEVELOPMENT_BUILD` com aviso no 6.6, removidos no 6.8. | Conferido em 2026-11-30: nenhum uso. Código novo usa `Debug.isDebugBuild`/`IntPtr.Size` (ADR-0007 revisão Decisão 5) |

### LOW RISK
- Networking: não usa Netcode for GameObjects nem Transport. TCP puro em `System.Net.Sockets` (ADR-0004).
- Physics: o servidor tem colisão e A* próprios (`MapDefinition`, `Pathfinder`); o cliente não depende do PhysX para regra.
- Navigation: não usa NavMesh; A* próprio no Core.
- Audio, Animation: APIs básicas (`AudioSource`, animação por código em `KezorAnim`/`SkinRig`).

### Sistemas dos GDDs que tocam domínios HIGH/MEDIUM
- HUD e janelas (23) → UI → HIGH
- Visual do herói, refino e VFX (24) → Rendering → HIGH
- Mundo visual (25) → Rendering → HIGH
- Entrada e câmera (cliente) → Input → MEDIUM
- Nenhum sistema de regra (1–19, 26–30) toca a engine: eles vivem no `Kezor.Core`.

---

## Technical Requirements Baseline

Extraído de 11 GDDs | 58 requisitos da base inicial, todos registrados com o mesmo id em 2026-11-30.
(A lista que vale é `docs/architecture/tr-registry.yaml`, com 97 ids: estes 58, alguns com texto revisado, e 39 novos. A tabela abaixo é o registro histórico da base; o "(provisional)" ficou do texto original.)

| Req ID | GDD | Sistema | Requisito | Domínio |
|---|---|---|---|---|
| TR-classes-001 (provisional) | classes-and-attributes | Classes | 7 classes com definição estática (atributos iniciais, pontos por nível, constantes de fórmula) lida por servidor e cliente | Core |
| TR-classes-002 (provisional) | classes-and-attributes | Classes | Vida, mana, AG e SD recalculados (truncados) a partir de atributos, nível, itens e Ascensão; não salvos | Core |
| TR-classes-003 (provisional) | classes-and-attributes | Classes | Classe, atributos e pontos livres persistem no personagem | Save/Load |
| TR-classes-004 (provisional) | classes-and-attributes | Classes | Distribuição de pontos só pelo servidor (comando validado) | Networking |
| TR-combat-001 (provisional) | combat-and-skills | Combate | Resolução de golpe no servidor: acerto (TA/TD), dano físico/mágico, crítico, excelente, redução, SD, com RNG só do servidor | Core |
| TR-combat-002 (provisional) | combat-and-skills | Combate | Catálogo de skills com custo de mana/AG, recarga, alcance, área, buffs, DoT, lentidão, invocação | Core |
| TR-combat-003 (provisional) | combat-and-skills | Combate | `HitType` numerado no protocolo; valores novos sempre no fim | Networking |
| TR-combat-004 (provisional) | combat-and-skills | Combate | Skills aprendidas e atalhos (1–0, QWER) persistem; buffs e vitais não | Save/Load |
| TR-combat-005 (provisional) | combat-and-skills | Combate | Permissão de ataque herói × herói vem de uma regra única (party-and-pk §3.4); skill em área passa alvo por alvo | Core |
| TR-combat-006 (provisional) | combat-and-skills | Combate | Estruturas do cerco como alvos sem esquiva | Core |
| TR-progression-001 (provisional) | progression | Progressão | Curva de experiência até 400, renascimento até 50, experiência parada no 400 antes do R = 50 | Core |
| TR-progression-002 (provisional) | progression | Progressão | Árvore da Ascensão (nós, ranks, pontos, custo de reset) com bônus aplicados no combate | Core |
| TR-progression-003 (provisional) | progression | Progressão | Nível, experiência, renascimentos e Ascensão persistem | Save/Load |
| TR-progression-004 (provisional) | progression | Progressão | Taxa de experiência configurável por servidor (`--exp`) | Core |
| TR-items-001 (provisional) | items-and-forge | Itens | Banco de itens estático (`ItemDatabase`) com tipo, slot, base, requisitos, nível de drop, tamanho, tier | Core |
| TR-items-002 (provisional) | items-and-forge | Itens | Instância de item com nível 0–15, Sorte, Skill, opção adicional, flags de Ascendente, durabilidade, quantidade | Core |
| TR-items-003 (provisional) | items-and-forge | Forja | Receitas da Forja (refino, Vórtice, asas) com chance e custo calculados e sorteio no servidor; prévia sem efeito | Core |
| TR-items-004 (provisional) | items-and-forge | Forja | Resultado da Forja e o débito de ouro e itens acontecem juntos (sem estado parcial) | Core |
| TR-items-005 (provisional) | items-and-forge | Itens | Todos os campos do item persistem na mochila, equipamento ou baú | Save/Load |
| TR-items-006 (provisional) | items-and-forge | Itens | Brilho de refino e aura de Ascendente desenhados pelo cliente a partir dos campos do item | Rendering |
| TR-monsters-001 (provisional) | monsters-and-drops | Monstros | Monstros vivos com máquina de estados (Parado, Vagando, Perseguindo, Voltando), coleira e aggro | Core |
| TR-monsters-002 (provisional) | monsters-and-drops | Monstros | A* sobre a grade de bloqueio do mapa, com área segura proibida | Navigation |
| TR-monsters-003 (provisional) | monsters-and-drops | Monstros | Dano recebido por herói guardado no monstro (`TopDamager`) para dono do drop e placares | Core |
| TR-monsters-004 (provisional) | monsters-and-drops | Drops | Tabela de drops por nível, excelentes, runas garantidas de chefe, ouro | Core |
| TR-monsters-005 (provisional) | monsters-and-drops | Drops | Item no chão reservado ao dono e ao grupo por 30 s, some aos 90 s | Core |
| TR-monsters-006 (provisional) | monsters-and-drops | Monstros | Nada de monstro ou chão persiste; tudo é recriado quando o servidor sobe | Save/Load |
| TR-maps-001 (provisional) | maps-and-events | Mapas | `MapDefinition` com obstáculos, bloqueio, área segura, portais, spawns e renascer, igual no servidor e no cliente | Core |
| TR-maps-002 (provisional) | maps-and-events | Mapas | Troca de mapa (`Transfer`) por portal e `/warp`, com nível, custo, espera após ataque e PK | Core |
| TR-maps-003 (provisional) | maps-and-events | Mapas | AOI de 60 m: o cliente só recebe o que está perto | Networking |
| TR-maps-004 (provisional) | maps-and-events | Eventos | Agenda de eventos por horário fixo do dia (fuso de Brasília), testável com relógio falso | Core |
| TR-maps-005 (provisional) | maps-and-events | Eventos | Placar de dano da Fenda e prêmio no inventário ou no chão (120/300 s) | Core |
| TR-maps-006 (provisional) | maps-and-events | Mapas | Posição salva com `LayoutVersion`; posição dentro de parede vai para o ponto livre mais próximo | Save/Load |
| TR-inventory-001 (provisional) | inventory-and-vault | Inventário | Grade 8 × 8 por herói com itens retangulares sem rotação, pilhas, mover e trocar | Core |
| TR-inventory-002 (provisional) | inventory-and-vault | Baú | Baú 8 × 15 e até 2 000 000 000 de ouro **por conta**, compartilhado pelos personagens | Core |
| TR-inventory-003 (provisional) | inventory-and-vault | Baú | Uma sessão por conta em todo o servidor (todos os canais), para o baú não ter dois donos | Networking |
| TR-inventory-004 (provisional) | inventory-and-vault | Inventário | `CanReceive` simula a entrada antes de troca e compra | Core |
| TR-inventory-005 (provisional) | inventory-and-vault | Inventário | Versão da grade; o servidor reenvia a grade quando a versão muda | Networking |
| TR-inventory-006 (provisional) | inventory-and-vault | Baú | Mochila salva com o personagem e baú salvo com a conta, sem perder item entre as duas gravações | Save/Load |
| TR-party-001 (provisional) | party-and-pk | Grupo | Grupo até 5 com divisão de experiência por nível e bônus por classes diferentes | Core |
| TR-party-002 (provisional) | party-and-pk | PK | Regra única de quem pode atacar quem (vila, grupo, guerra, cerco, graus de PK) | Core |
| TR-party-003 (provisional) | party-and-pk | PK | Grau de PK e infâmia persistem e caem com o tempo | Save/Load |
| TR-guilds-001 (provisional) | guilds-and-war | Guildas | Guilda com cargos, limite de membros pelo nível do líder, guerra com placar | Core |
| TR-guilds-002 (provisional) | guilds-and-war | Guildas | Guildas visíveis e iguais em todos os canais (membro em canal diferente) | Networking |
| TR-guilds-003 (provisional) | guilds-and-war | Aliança | Aliança de até 3 guildas e cofre da guilda | Core |
| TR-guilds-004 (provisional) | guilds-and-war | Guildas | Guildas persistem; travas semanais do cerco (LEAVE, KICK, DISBAND, aliança) | Save/Load |
| TR-economy-001 (provisional) | social-economy | Troca | Troca entre dois jogadores com confirmação dupla e troca atômica de itens e ouro | Core |
| TR-economy-002 (provisional) | social-economy | Loja pessoal | Loja pessoal na vila; compra atômica; vinculados recusados | Core |
| TR-economy-003 (provisional) | social-economy | Lojas NPC | Mercadora com catálogo, preço e revenda | Core |
| TR-economy-004 (provisional) | social-economy | Ranking | Ranking persistido e recalculado, comum a todos os canais | Save/Load |
| TR-siege-001 (provisional) | castle-siege | Cerco | Ciclo semanal por relógio (inscrição quinta 12:00 a sábado 20:59, batalha 21:00–21:10) | Core |
| TR-siege-002 (provisional) | castle-siege | Cerco | Instância única da batalha com limite de 100, juntando heróis de todos os canais, vaga guardada no canal de origem até 21:15 | Networking |
| TR-siege-003 (provisional) | castle-siege | Cerco | Estruturas (portões, estátuas, torres) com vida, cura condicional e níveis de melhoria pagos | Core |
| TR-siege-004 (provisional) | castle-siege | Cerco | Um selo por vez, selador, inversão de lados e teleporte para o respawn do lado | Core |
| TR-siege-005 (provisional) | castle-siege | Cerco | Dona da Fortaleza, imposto e cofre persistem | Save/Load |
| TR-platform-001 (provisional) | systems-index (20) | Contas e canais | Login com hash PBKDF2, bloqueio por tentativas, banimento, lista de servidores e canais | Networking |
| TR-platform-002 (provisional) | systems-index (21) | Persistência | Salvar ao sair, a cada `AutosaveSeconds` e no desligamento; backup do banco | Save/Load |
| TR-platform-003 (provisional) | systems-index (22) | Protocolo | Texto por linha, respostas na ordem, snapshot a 10 Hz, tick de ~30 Hz, meta de 100 jogadores por canal | Networking |
| TR-platform-004 (provisional) | systems-index (23) | HUD | HUD, janelas e login em UI Toolkit, só desenhando o `ClientState` | UI |

GDDs que não contribuíram com nada: nenhum.

---

## Decisões de arquitetura desta sessão

### DEC-1. Topologia dos canais — decidido por Alex Lima em 2026-11-29: um processo com todos os canais
Hoje cada canal é um processo `Kezor.Server` em uma porta, com o próprio `GameServer` e a própria memória. A checagem
"esta conta já está conectada" (`GameServer.cs`, `Auth`) só vê as sessões do processo. Com dois canais, a mesma conta entra
nos dois e abre o baú nos dois (quebra TR-inventory-003). Guildas e ranking ficam na memória de cada processo, com o banco
como "último que grava vence" (quebra TR-guilds-002 e TR-economy-004). O cerco pede uma instância única entre os canais (TR-siege-002).

- **Escolhida:** um processo hospeda todos os canais. Cada canal é um `World` (mapas, monstros, entidades, eventos)
  com a sua simulação; contas, sessões, baú, guildas, alianças, ranking e a instância do cerco ficam num `Realm` compartilhado
  na mesma memória.
- Descartada: um processo por canal, com trava de sessão no banco e mensagens entre processos.

### DEC-2. Banco de dados — decidido por Alex Lima em 2026-11-29: SQLite e MySQL, como o código
O ADR-0005 está desatualizado. O código já tem `SqlRepository` (`Build/Headless/Data/SqlRepository.cs`) com SQLite (padrão,
`<data>/kezor.db`) e MySQL (`--db mysql:...`), tabelas `accounts`, `characters`, `guilds`, `ranking` com o objeto em JSON numa
coluna `data`, importação dos JSON antigos na primeira vez e backup a cada 6 h. Não há SQL Server.

- **Escolhida:** manter SQLite (local e servidor pequeno) e MySQL (VPS); reescrever o ADR-0005 e acrescentar transação
  nas operações que mexem em duas linhas (troca, baú com mochila, compra na loja pessoal).
- Descartada: o plano de SQL Server. Sai do ADR-0005.

### DEC-3. Threads com vários canais — decidido por Alex Lima em 2026-11-29: uma thread por canal, Realm com fila
Pedido pelos dois revisores (TD-ARCHITECTURE e LP-FEASIBILITY de 2026-11-29).
- **Escolhida:** uma thread por `World` (cada canal e a instância do cerco), sem locks dentro dela. O `Realm` roda na própria
  thread, como um ator: recebe pedidos por fila (`ConcurrentQueue`) e responde por fila para a thread do `World` que pediu. Nenhum
  objeto mutável é compartilhado entre threads; o que cruza é mensagem (dados copiados).
- Descartada: uma thread para todos os `World` e o `Realm`. Mais simples, mas os 33 ms do tick são divididos por todos os jogadores
  de todos os canais; exige soak test com bots antes do 2º canal.

---

## System Layer Map

```
┌───────────────────────────────────────────────────────────────────────────────┐
│ PRESENTATION  (Kezor.Client, UnityEngine)                                     │
│  23 HUD, janelas, login (UI Toolkit) · 24 visual do herói, refino, VFX ·      │
│  25 mundo visual e áudio · câmera e entrada (InputK)                          │
├───────────────────────────────────────────────────────────────────────────────┤
│ FEATURE  (Kezor.Core/Server, sem UnityEngine)                                 │
│  4 progressão · 6/7 Forja e asas · 8 conjuntos · 9 joias, montarias ·         │
│  11 drops · 12 monstros e IA · 14 eventos · 15 grupo · 16 PK · 17 troca e     │
│  lojas · 18 guildas · 19 ranking · 29 cerco · 30 aliança                      │
├───────────────────────────────────────────────────────────────────────────────┤
│ CORE  (Kezor.Core, sem UnityEngine)                                           │
│  1 classes e atributos · 2 combate e skills · 3 vitais · 5 itens ·            │
│  10 inventário e baú · 13 mapas, portais, área segura, A*                     │
├───────────────────────────────────────────────────────────────────────────────┤
│ FOUNDATION                                                                    │
│  20 contas, realm e canais · 21 persistência (repositórios) ·                 │
│  22 protocolo, sessão, snapshot e AOI · relógio e RNG (IRandom, IClock) ·     │
│  host TCP · conexão do cliente (Loopback/Tcp) · ClientState                   │
├───────────────────────────────────────────────────────────────────────────────┤
│ PLATFORM  Unity 6.6 + URP 17.6 (só cliente) · .NET (servidor dedicado) ·      │
│           System.Net.Sockets · Microsoft.Data.Sqlite · MySqlConnector         │
└───────────────────────────────────────────────────────────────────────────────┘
```

**Por que assim:** a regra do jogo inteira (Core e Feature) compila fora do Unity (ADR-0001) e roda igual no servidor dedicado,
no servidor dentro do editor (`ServerBootstrap`) e nos testes EditMode. A Presentation só lê `ClientState` e manda intenções
(ADR-0002). A Foundation é o que liga o Core ao mundo: rede, banco, tempo e sorteio. Assim, o único lugar com risco de engine é
a Presentation, e a regra pode ser testada sem abrir o Unity.

**Regra de dependência:** cada camada só chama a de baixo. O Core não conhece `GameServer`; o `GameServer` (Feature) usa o Core
e a Foundation. A Presentation nunca referencia `Kezor.Core.Server` (só `Kezor.Core.Net`, `Characters`, `Items` para tipos de dado).

**Observação sobre a Feature hoje:** os sistemas de Feature estão como `partial class GameServer` (`GameServer.Guild.cs`,
`.Trade.cs`, `.Shop.cs`, `.War.cs`, `.Rift.cs`…). Isso é uma camada por convenção, não por assembly. O alvo (com DEC-1) é separar
o que é do canal (`World`) do que é do servidor inteiro (`Realm`), sem obrigar a quebrar o `partial` em vários assemblies.

**Checagem de engine:** nenhum sistema de Core ou Foundation usa API da Unity. O `ServerBootstrap` (cliente) é a única ponte e
só chama `GameServer.Tick` e o host TCP.

---

## Module Ownership

### Foundation

| Módulo | Owns | Exposes | Consumes | Engine APIs |
|---|---|---|---|---|
| `Realm` (alvo; hoje dentro de `GameServer`) | contas online, sessões por conta, baú da conta, guildas, alianças, ranking, estado do cerco | pedidos e respostas por fila (`RealmRequest`/`RealmReply`, ADR-0010 e ADR-0016), sem chamada direta | repositórios | nenhuma |
| Repositórios (`IAccountRepository`, `ICharacterRepository`, `IGuildRepository`, `IRankingRepository`) | formato gravado | `Load`/`Save`/`Delete` | `MiniJson` | nenhuma (`SqlRepository` usa `Microsoft.Data.Sqlite` e `MySqlConnector`, fora do Unity) |
| `Protocol` | formato das linhas, versão do jogo, `Clean` | parse e format | — | nenhuma |
| `TcpServerHost` | sockets, filas por cliente, limite de 4 000 linhas | `Start`, `Pump`, `Flush` | `GameServer` | nenhuma |
| `IClientConnection` (`LoopbackConnection`, `TcpClientConnection`) | socket do cliente, fila de entrada | `Send`, `TryReceive` | — | nenhuma |
| `ClientState` | espelho do estado recebido | entidades, eu, inventário, eventos, log, versões por área (`*Version`, ADR-0017) | linhas do servidor | nenhuma |
| `IRandom`, relógio | sementes, hora do servidor | `Next`, `Now` | — | nenhuma |

### Core

| Módulo | Owns | Exposes | Consumes | Engine APIs |
|---|---|---|---|---|
| Classes (`CharacterClass`, `ClassDefinition`) | definições de classe | `Get`, `TryParse`, `MaskOf` | — | nenhuma |
| Personagem (`Character`) | atributos, vitais, nível, experiência, renascimento, inventário, equipamento | `AddPoints`, `MaxHp`…, `GetCombatStats`, `GainExperience`, `TryRebirth` | itens, Ascensão | nenhuma |
| Combate (`CombatResolver`, `SkillCatalog`) | fórmulas de golpe e catálogo de skills | `Resolve`, `Apply`, `HitChancePerMil` | `CombatStats`, `IRandom` | nenhuma |
| Itens (`Item`, `ItemDatabase`, `ArcaneForge`, `RuneService`, `ArmorSets`) | definições e instâncias de item, receitas | `Apply`, prévia, `Execute`, `LevelBonus` | `IRandom` | nenhuma |
| Inventário e baú (`Inventory`, `Vault`) | grades e ouro do baú | `TryAdd`, `Put`, `MoveOrSwap`, `CanReceive`, `Version` | `ItemSize` | nenhuma |
| Mapas (`MapDefinition`, `Pathfinder`) | layout, bloqueio, área segura, portais, spawns | `IsBlocked`, `TryStep`, `LineClear`, `InSafeZone`, A* | — | nenhuma |

### Feature (`GameServer` e parciais)

| Módulo | Owns | Exposes | Consumes |
|---|---|---|---|
| Simulação do canal (`GameServer.Tick`; alvo `World`) | entidades, monstros vivos, itens no chão, intenções, eventos do canal | `Tick(dt)`, comandos | Core, Foundation |
| Monstros e drops (`Monster`, `Drops`) | estado da IA, dano por herói | `OnMonsterKilled`, `TopDamager`, `Roll` | combate, mapas, itens |
| Progressão e Ascensão (`Ascension`) | árvore | `ExpToNext`, `ResetCost` | personagem |
| Grupo e PK (`Party`) | grupos, graus de PK | `ExpPercent`, regra de ataque | personagem |
| Guildas, guerra, aliança (`Guilds`, `.Guild`, `.War`) | guildas e guerras | comandos `GUILD`, `WAR` | `Realm` |
| Troca e lojas (`.Trade`, `.Shop`) | trocas e lojas abertas | comandos `TRADE`, `SHOP`, `BUY` | inventário |
| Ranking (`Ranking`) | entradas | `RANKING` | `Realm` |
| Eventos (`.Rift`, Invasão) | placares e relógio dos eventos | anúncios `@EV` | relógio, monstros |
| Cerco (planejado) | instância, lados, selo, estruturas | `@SIEGE` | `Realm`, combate, mapas |

### Presentation (`Kezor.Client`)

| Módulo | Owns | Consumes | Engine APIs (risco) |
|---|---|---|---|
| `KezorGame` (+ parciais) | ciclo do cliente, envio de intenções | `IClientConnection`, `ClientState` | `MonoBehaviour.Update` (LOW) |
| UI (`Client/UI/*`, `UiRoot`, `HudView`, janelas) | elementos de tela, `UiState` | `ClientState` (versões), `EntryState`; ações só por `KezorGame` (ADR-0017) | `UIDocument`, `VisualElement` (HIGH no domínio; o código não usa as APIs removidas) |
| Render (`KezorUrp`, `KezorBloom`, `LowPoly`, `LocalLights`, `RefineNoise`) | materiais, luzes, bloom | aparência dos itens | URP 17.6, Render Graph (HIGH) |
| Mundo (`WorldBuilder*`, `GroundScatter`, `AmbientFx`, `TownAmbience`) | cena gerada | `MapDefinition` | malhas por código (LOW) |
| Heróis e VFX (`EntityView`, `Gear`, `SkinRig`, `KezorAnim`, `SkillVfx*`, `Effects`) | objetos de cena | `ClientState`, aparência | `Resources.Load` (MEDIUM), caches `static` (reset pela ADR-0007 Decisão 4; HIGH só se o domain reload for desligado) |
| Áudio (`KezorAudio`, `CombatAudio`) | fontes de som | eventos | `AudioSource` (LOW); `CombatAudio.I` estático (reset pela ADR-0007 Decisão 4; HIGH só se o domain reload for desligado) |
| Entrada (`InputK`) | leitura de teclado e mouse | — | `UnityEngine.Input` (MEDIUM, ADR-0008) |
| `ServerBootstrap` | servidor dentro do cliente | `GameServer`, `TcpServerHost` | `MonoBehaviour` (LOW) |

```
Presentation ──intenções (texto)──▶ IClientConnection ──TCP / loopback──▶ TcpServerHost
     ▲                                                                         │
     └──────── ClientState ◀── linhas @S/@ME/@INV/@EV ◀──── Session ◀── GameServer.Tick (World)
                                                                               │
                                                     Realm (contas, baú, guildas, ranking, cerco)
                                                                               │
                                                     Repositórios ──▶ SQLite / MySQL (ou JSON)
```

---

## Data Flow

### 1. Caminho do quadro (cliente) e do tick (servidor)

```
Cliente (thread principal da Unity, ~60 fps)          Servidor (uma thread de jogo por processo)
InputK ─▶ KezorGame.Update ─▶ "MOVE x z"/"SKILL…" ─▶ fila do socket (thread de rede) ─▶ _inbox
                                                      Tick(dt) a ~30 Hz:
                                                        regeneração → intenções → IA → chão → eventos → snapshots
ClientState ◀─ TryReceive (fila) ◀─ socket ◀───────── Out por cliente (@S a cada 0,1 s, só dentro do AOI de 60 m)
KezorGame.Update [-100]: DrainIncoming → ClientState.Process (sobe *Version) → ProcessEvents → SyncViews (EntityView)
UiRoot.Update [100]: HUD, placas e janelas refazem só quando *Version muda; valor contínuo por quadro, 0 B de GC (ADR-0017)
```
- Dados: intenções (texto), snapshots `@S`, deltas `@ME`/`@INV`, eventos `@EV`.
- Sincronia: o cliente nunca espera o servidor; ele desenha o último estado e interpola.
- **Cruza threads:** sim, em dois pontos, e só por filas concorrentes: socket → `_inbox` no servidor (`ConcurrentQueue`), socket → fila
  de entrada no cliente. A regra só roda numa thread (ADR-0003).

### 2. Eventos entre sistemas
- No servidor não há event bus. Os sistemas se chamam direto dentro do `GameServer` (ex.: `OnMonsterKilled` → drops, experiência,
  placar da Fenda, ranking). Isso é aceitável porque tudo roda numa thread e numa classe.
- Para o cliente, o servidor emite mensagens `@` (eventos de rede). O `ClientState.Events` é a fila que o mundo consome (`KezorGame.ProcessEvents`: som, efeito, número de dano). A interface não lê a fila; ela lê os contadores `*Version` (ADR-0017).
- Alvo com DEC-1 e DEC-3: o `World` avisa o `Realm` por mensagem na fila (ex.: `AddWarPointsRequest`), e o `Realm` empurra cópias
  (`GuildView`, `WarUpdate`, `CastleTaxUpdate`) e linhas (`SessionLines`) de volta (ADR-0016). Nada é chamado direto entre threads (ADR-0010).

### 3. Salvar e carregar
- Dono da serialização: os repositórios, com `MiniJson` (objeto inteiro em JSON; no banco, numa coluna `data`).
- Personagem: salvo ao sair, ao voltar para a seleção, a cada `AutosaveSeconds`, no desligamento e em `SaveAll` antes do backup (6 h).
- Conta (inclui o baú): salva com o personagem.
- Guildas: salvas quando mudam; ranking quando `Dirty`, no máximo a cada 60 s; os dois no desligamento (ADR-0016).
- Nada de monstros, chão e eventos é salvo (TR-monsters-006).
- **Risco de hoje:** mochila (no personagem) e baú (na conta) são duas gravações. Um desligamento entre as duas pode perder ou
  duplicar um item. Com DEC-2, as duas vão numa transação.
- **Alvo (revisão de 2026-11-29):** a thread do jogo não faz I/O de banco. Ela serializa um *snapshot* (o JSON do personagem, da
  conta, da guilda) e põe na fila de um `PersistenceWriter`, que tem a própria thread e a conexão. Cada item da fila é uma unidade
  de trabalho (`SaveBatch`): grava tudo numa transação ou nada. Falha de gravação volta para a thread do jogo como mensagem e fica no log;
  o snapshot seguinte da mesma chave substitui o pendente. No desligamento: parar de aceitar comandos → `SaveAll` → esvaziar a fila →
  fechar a conexão.
- O carregamento (login, `PLAY`) também sai da thread do jogo: o pedido vai para o `PersistenceWriter`/`Realm`, e o personagem
  carregado volta por fila.

### 4. Ordem de inicialização (servidor dedicado)
```
argumentos/variáveis → pasta de dados e logs → repositório (SQLite/MySQL/JSON; importa JSON na 1ª vez)
→ GameServer(repo, options) → TcpServerHost.Start(porta) → sinais (Ctrl+C, SIGTERM, SIGHUP) → console
→ loop: Tick → Pump → console → backup a cada 6 h → Sleep(33)
→ desligamento: SaveAll → Flush
```
Alvo com DEC-1: `PersistenceWriter` (conexão) → `Realm` (contas online, guildas, ranking, cerco) → um `World` por canal, mais
o `World` do cerco criado sob demanda no sábado → um listener por porta, cada um ligado ao seu `World`. A conexão nova entra no
`World` do canal da porta, mas o `AUTH` é resolvido pelo `Realm`.

Servidor dentro do editor (`ServerBootstrap`): o `Microsoft.Data.Sqlite` fica fora do Unity, então ele monta o mesmo `Realm` e os
mesmos `World` com os repositórios em memória (ou JSON), por uma fábrica comum (`RealmBuilder`) usada pelos dois hosts.

Cliente: `KezorGame` → lista de servidores (`servers.json`) → login (`AUTH`) → seleção (`PLAY`) → `WorldBuilder` monta o mapa →
`ClientState` recebe `@ME` e `@S`.

---

## API Boundaries

```csharp
// Foundation → todos: tempo e sorteio. Só o servidor sorteia (ADR-0002).
public interface IRandom { int Next(int maxExclusive); double NextDouble(); }
// Relógio (detalhado no ADR-0013): UTC sempre; o fuso só entra na agenda. Duração e cooldown usam o tempo de jogo do World.
public interface IClock { DateTimeOffset UtcNow { get; } }
public static class ServerZone { public static TimeZoneInfo Resolve(Action<string>? log = null); }   // IANA → Windows → −03:00 fixo
public sealed class EventSchedule      // eventos do dia, um cursor por World (TR-maps-004)
{
    public EventSchedule(IReadOnlyList<ScheduledEvent> events, TimeZoneInfo zone, SiegeCalendar siege);
    public DateTimeOffset? NextStart(string eventId, DateTimeOffset utcNow);
}
public sealed class SiegeCalendar      // fases da semana do cerco, só o Realm usa (TR-siege-001)
{
    public SiegePhase PhaseAt(DateTimeOffset utc); public bool LocksActive(DateTimeOffset utc);
}

// Foundation: persistência. Invariante: Save grava o objeto inteiro; Load devolve null se não existir.
// Os quatro repositórios atuais continuam (SQLite, MySQL, JSON, memória) e só são chamados pela thread do PersistenceWriter.
public interface ICharacterRepository { Character? Load(string name); void Save(Character c); void Delete(string name); }
public interface IAccountRepository   { Account? Load(string name); void Save(Account a); }
public interface IGuildRepository     { IEnumerable<Guild> LoadAllGuilds(); void SaveGuild(Guild g); void DeleteGuild(string name); }
public interface IRankingRepository   { IEnumerable<RankingEntry> LoadRanking(); void SaveRanking(IEnumerable<RankingEntry> e); }

// Alvo (DEC-2, detalhado no ADR-0011): uma unidade de trabalho = uma transação. SQLite e MySQL usam a transação do banco;
// JSON grava em .tmp e troca tudo no Commit; memória aplica tudo no Commit; Dispose sem Commit desfaz.
// Só JSON pronto e versionado entra; o objeto vivo e o Id de runtime ficam no World.
public interface IUnitOfWork : IDisposable
{
    void Upsert(AccountItem a); void Upsert(CharacterItem c); void Insert(AccountItem a); void Insert(CharacterItem c);
    void Upsert(GuildItem g); void Upsert(RankingItem r); void Upsert(RealmStateItem s); void Delete(DeleteItem d);
    void Commit();
}
public interface IUnitOfWorkFactory { IUnitOfWork Begin(); }        // dono da conexão: o PersistenceWriter
public abstract record SnapshotItem(string Key, long Version);       // o gravador pula Version <= última gravada da chave
public sealed record SaveBatch(string Owner, SnapshotItem[] Items, int ReplyChannel, int ReplySession);
public sealed record LoadRequest(string Key, int ReplyChannel, int ReplySession);   // responde com o pendente, se houver
public interface IPersistenceWriter { void Enqueue(SaveBatch b); void RequestLoad(LoadRequest r); bool DrainAndStop(TimeSpan timeout); int Pending { get; } }

// Foundation: rede. Invariantes: uma linha UTF-8 por mensagem; respostas OK/ERR/FAIL na ordem dos comandos;
// números em cultura invariável; texto livre passa por Protocol.Clean.
public interface IClientConnection : IDisposable { void Send(string line); bool TryReceive(out string line); bool Connected { get; } }

// Feature: simulação de um canal. Garante: só a thread deste World muda o estado dele; Tick não faz I/O de rede nem de banco.
public interface IWorld
{
    int Channel { get; }               // 0 = instância do cerco
    void Tick(float dt);
    void Admit(HeroTicket t);          // recebe um herói vindo de outro World (cerco)
    void Post(RealmReply reply);       // respostas do Realm chegam por aqui, lidas no próximo Tick
    void Attach(int sessionId, IClientSink sink); void Detach(int sessionId);   // ADR-0010
}

// Alvo (DEC-1, revisão de 2026-11-29): o Realm é um ator. Ninguém recebe objeto mutável dele; tudo é pedido com resposta,
// e todo pedido diz qual sessão pede (a dona). Resposta vem por IWorld.Post.
public interface IRealm
{
    void Post(RealmRequest request);
}
public abstract record RealmRequest(int Channel, int SessionId);
public sealed record LoginRequest(int Channel, int SessionId, string Account, string Password, string Address) : RealmRequest(Channel, SessionId);
    // hash PBKDF2 calculado fora da thread do World; recusa se a conta já tem sessão em qualquer World
public sealed record LogoutRequest(int Channel, int SessionId) : RealmRequest(Channel, SessionId);
public sealed record VaultOpenRequest(int Channel, int SessionId) : RealmRequest(Channel, SessionId);
    // devolve uma cópia do baú com um "lease"; só a sessão com o lease pode mandar VaultCommit
public sealed record VaultCommitRequest(int Channel, int SessionId, long Lease, VaultSnapshot NewVault, CharacterSnapshot Hero) : RealmRequest(Channel, SessionId);
    // baú e mochila na mesma SaveBatch (TR-inventory-006)
public sealed record AddWarPointsRequest(int Channel, int SessionId, string Victim) : RealmRequest(Channel, SessionId);   // guildas tiradas pelo Realm
public sealed record GuildCommandRequest(int Channel, int SessionId, GuildOp Op, string? Arg) : RealmRequest(Channel, SessionId);
public sealed record RankingSubmit(int Channel, int SessionId, RankingRow Row) : RealmRequest(Channel, SessionId);
// ouro do cofre (GuildGoldRequest/Commit/Cancel, GoldRescue), chat, ranking e cópias: ADR-0016
public sealed record SiegeEnterRequest(int Channel, int SessionId, CharacterSnapshot Hero) : RealmRequest(Channel, SessionId);

// Passagem de herói entre World (cerco). O HeroTicket leva o personagem serializado e a sessão.
// Invariantes: em todo instante, um só World é dono do Character e da Session; quem é dono faz o autosave.
public sealed record HeroTicket(int SessionId, CharacterSnapshot Hero, int OriginChannel, DateTimeOffset SlotHeldUntilUtc);

// Core: regras puras. Garantem: não guardam estado escondido; o sorteio vem do IRandom passado.
public static class CombatResolver { HitResult Resolve(CombatStats a, CombatStats d, SkillDefinition? s, IRandom rng); }
public sealed class Inventory { bool TryAdd(Item it, out int slot); bool CanReceive(IEnumerable<Item> inc, IEnumerable<int> outSlots); int Version { get; } }
```

**Contrato da passagem para o cerco (TR-siege-002, detalhes no ADR 6):**
1. Às 21:00, o `World` do canal manda `SiegeEnterRequest` com o snapshot do herói e para de simular esse herói (fica "em trânsito").
2. O `Realm` confere a lista de 25 e o limite de 100, guarda a vaga do canal de origem até 21:15 e manda o `HeroTicket` ao `World` do cerco.
3. O `World` do cerco faz `Admit`; a partir daí ele é o dono do `Character` e da `Session` e faz o autosave.
4. A sessão TCP continua no listener da porta de origem; o listener passa a encaminhar as linhas dessa sessão para o `World` do cerco.
5. Queda no meio do cerco: o `World` do cerco salva e solta a sessão; o login antes das 21:10 volta para a instância (regra de `maps-and-events.md` §3.4).
6. Às 21:10, o `World` do cerco devolve um `HeroTicket` para o canal de origem (ou o de mais vagas depois das 21:15). Desligamento do
   servidor no meio: o `DrainAndStop` salva todos na posição de renascer do mapa de origem.

**Checagem de engine:** nenhuma dessas interfaces usa tipo da Unity. A Presentation usa `UIDocument`, `VisualElement` e URP
(HIGH, ver o resumo de riscos); essas fronteiras ficam dentro do `Kezor.Client` e não vazam para o Core.

---

## ADR Audit

Atualizado em 2026-11-30, depois do retrofit e do aceite. Todos os ADRs têm `## Status`, `## Engine Compatibility` (com Layer),
`## ADR Dependencies` e `## GDD Requirements Addressed`; o `adr-dep-graph.sh` lê os 17 sem lacuna e sem ciclo.

| ADR | Status | Layer | Knowledge Risk | Observação |
|---|---|---|---|---|
| ADR-0001 Core sem UnityEngine | Accepted | Foundation | LOW | — |
| ADR-0002 Servidor autoritativo | Accepted | Foundation | LOW | — |
| ADR-0003 Thread única, tick fixo | Accepted; Superseded in part by ADR-0010, ADR-0014 | Foundation | LOW | vale: simulação sem locks |
| ADR-0004 Protocolo de texto | Accepted; Superseded in part by ADR-0014 | Foundation | LOW | vale: texto por linha, respostas na ordem |
| ADR-0005 Persistência SQL Server | Superseded by ADR-0011 | Foundation | LOW | DEC-2 |
| ADR-0006 Só multiplayer | Accepted; Superseded in part by ADR-0010 | Foundation | LOW | vale: sem modo solo |
| ADR-0007 URP, shader único (com a revisão) | Accepted | Presentation | HIGH | conferir o GPU Resident Drawer com malha com skin |
| ADR-0008 Input Manager antigo | Accepted | Presentation | MEDIUM | conferir a UI com `activeInputHandler: 0` no 6.6 |
| ADR-0009 UI Toolkit | Accepted | Presentation | HIGH (do ADR-0017) | — |
| ADR-0010 Realm e canais | Accepted | Foundation | LOW | — |
| ADR-0011 Persistência SQLite/MySQL | Accepted | Foundation | LOW | — |
| ADR-0012 Contas, login e TLS | Accepted | Foundation | MEDIUM | TLS 1.2 pelo UnityTLS |
| ADR-0013 Relógio e agenda | Accepted | Foundation | LOW | — |
| ADR-0014 Orçamento do tick e da banda | Accepted | Foundation | LOW | — |
| ADR-0015 Instância do cerco | Accepted | Feature | LOW | — |
| ADR-0016 Guildas compartilhadas | Accepted | Feature | LOW | — |
| ADR-0017 HUD e janelas | Accepted | Presentation | HIGH | — |

### Traceability Coverage

A matriz completa está em `docs/architecture/requirements-traceability.md`. Em 2026-11-30, depois dos aceites: 97 requisitos,
96 cobertos por ADR Accepted, 0 parciais, 1 lacuna (TR-platform-009, áudio do cliente).

---

## Required ADRs

> **2026-11-30:** os itens 1 a 9 abaixo estão escritos e aceitos. Resta um ADR novo que pode esperar a implementação:
> `/architecture-decision "Áudio do cliente: mixer, carga dos sons e licenças"` (TR-platform-009, Presentation).

### Foundation (antes de qualquer código novo)
1. `/architecture-decision "Realm e canais: um processo com todos os canais"`
   → cobre TR-inventory-002, TR-inventory-003, TR-economy-004 e o modelo de threads (DEC-3), `IWorld`, `IRealm` como ator,
   roteamento listener → `World` → `Realm`, `RealmBuilder` para o servidor do editor. Substitui partes do ADR-0003 e do ADR-0006.
2. `/architecture-decision "Persistência: SQLite e MySQL com transação"`
   → cobre TR-inventory-006, TR-platform-002 e os requisitos de Save/Load: `PersistenceWriter` fora da thread do jogo, `IUnitOfWork`
   com rollback nos quatro repositórios, ordem do desligamento. Substitui o ADR-0005.
3. `/architecture-decision "Contas, login e segurança da conexão"` → cobre TR-platform-001 (PBKDF2 fora da thread do jogo, bloqueio,
   banimento, TLS do `AUTH`, que é obrigatório antes de abrir o servidor ao público).
4. `/architecture-decision "Relógio do servidor e agenda de horários fixos"` → cobre TR-maps-004, TR-maps-005, TR-siege-001
   (`IClock` em UTC, `EventSchedule` com "America/Sao_Paulo", placar e prêmio dos eventos, teste com relógio falso).

### Core
5. `/architecture-decision "Orçamento do tick e da banda por canal"` → cobre TR-platform-003, TR-maps-003 (loop que desconta o tick,
   meta de 100 jogadores, bytes/s por cliente a 10 Hz com AOI de 60 m, soak test com bots). Revisa ADR-0003 e ADR-0004.

### Feature (antes do sistema ser construído)
6. `/architecture-decision "Instância do cerco"` → cobre TR-siege-002, TR-siege-004 (`World` do cerco, `HeroTicket`, vaga guardada,
   queda, autosave, saída às 21:10, desligamento no meio).
7. `/architecture-decision "Guildas, alianças e cofre compartilhados"` → cobre TR-guilds-002, TR-guilds-003, TR-guilds-004. **Escrito: ADR-0016 (Proposed)**, que também cobre o ranking (TR-economy-004) e troca o `GuildSnapshot` empurrado pelo `GuildView`.

### Presentation
8. `/architecture-decision "HUD e janelas: fluxo de dados do ClientState para a UI"` → cobre TR-platform-004; ponto do sistema 23.
   Acrescenta ao ADR-0009 a seção de compatibilidade com o 6.6 (o código já não usa `UxmlFactory`/`UxmlTraits`). **Escrito: ADR-0017 (Proposed).** A Engine Compatibility do ADR-0017 vale para toda a UI; o ADR-0009 aponta para ela.
9. Revisar ADR-0007: registrar que passes próprios só com Render Graph e a política de estado `static` com Play Mode sem domain reload
   (hoje só `KezorGame` usa `[RuntimeInitializeOnLoadMethod]`). **Escrito: revisão de 2026-11-30 no ADR-0007 (Proposed)**, com orçamento de quadro e política de defines (QQ-09).

### Pode esperar a implementação
- Formato do protocolo binário (só se o orçamento de banda do item 5 falhar).
- Predição de movimento do próprio herói (ADR-0002, quando a latência real for medida).

---

## Architecture Principles

1. **A regra vive no Core, longe da engine.** Todo número do MU que vira fórmula fica no `Kezor.Core`, com testes EditMode, e roda
   igual no servidor dedicado. Nada de `using UnityEngine` no Core (ADR-0001).
2. **O servidor decide tudo; o cliente só desenha.** O cliente manda intenções, nunca resultados. Todo sorteio é do servidor (ADR-0002).
   Isso serve ao pilar 3 e ao pilar 2: o risco da Forja só vale se ninguém puder trapacear.
3. **Uma thread muda o estado de cada mundo.** Cada `World` tem a sua; o `Realm` é um ator com fila. Rede e banco entram e saem
   por filas, e entre threads só passam mensagens com dados copiados. Nenhum lock na regra (ADR-0003, DEC-3).
4. **O que é da conta é único no servidor inteiro.** Conta, baú, guilda, ranking e o cerco têm um só dono na memória, nunca uma cópia
   por canal (DEC-1).
5. **Tempo e sorte são injetados.** `IRandom` e `IClock` entram por parâmetro, para cada evento e cada fórmula ter teste determinístico.

---

## Open Questions

| ID | Pergunta | Prioridade | Quem resolve |
|---|---|---|---|
| QQ-03 | Quando entra TLS no `AUTH` (senha em texto hoje) | Alta | **Decidida**: ADR-0012 (Accepted) — TLS na própria conexão (`SslStream`, pin SPKI). Falta verificar o callback TLS 1.2 no UnityTLS antes da primeira história de login |
| QQ-04 | Orçamento de banda por cliente e resultado do soak test com 100 bots | Média | **Orçamento decidido**: ADR-0014 (Accepted). Resultado no container (2026-12-02): 1×100 por 30 min e 2×100 por 10 min, 0 quedas, p99 do tick ≤ 6,4 ms, 15 a 17 KB/s por cliente em combate (`production/qa/evidence/soak-*-2026-12-02.md`). Falta a medida oficial no VPS (soak-100-bots story 003) |
| QQ-06 | Os caches `static` do cliente precisam ser limpos ao entrar no Play Mode (`[RuntimeInitializeOnLoadMethod]`)? | Média | **Respondida**: sim; ADR-0007 revisão Decisão 4 (regra geral) e ADR-0017 Decisão 11 (UI). O domain reload fica ligado até o teste de Play duplo passar; desligar é decisão de Alex Lima |
| QQ-07 | Separar `World` e `Realm`: o `partial class GameServer` não impõe a fronteira. Proposta: `Realm` como classe e pasta próprias (`Core/Server/Realm/`), com teste que falha se um `World` guardar referência a objeto do `Realm` | Média | **Decidida**: ADR-0010 (Accepted) — `Core/Server/Realm/` com `Realm`, `IRealm`, `IWorld` e `RealmBuilder`; implementação é história do épico Foundation |
| QQ-09 | Defines de build `UNITY_64`/`DEVELOPMENT_BUILD` (aviso no 6.6, removidos no 6.8): conferir no cliente | Baixa | **Fechada para o código atual** (conferido em 2026-11-30: nenhum uso em `Assets/Scripts` nem nos shaders). Regra para código novo: ADR-0007 revisão Decisão 5 (Proposed) |
| QQ-08 | HUD (23) precisa de spec de UX além do ADR (risco aceito no gate) | Baixa | **Respondida**: `design/ux/hud.md` com as perguntas abertas fechadas pelas recomendações (2026-12-02); Alex pode mudar |
