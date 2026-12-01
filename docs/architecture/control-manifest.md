# Control Manifest

> **Engine**: Unity 6.6 (6000.6.7f1), URP 17.6; servidor dedicado em .NET 8
> **Last Updated**: 2026-11-30
> **Manifest Version**: 2026-11-30
> **ADRs Covered**: ADR-0001, ADR-0002, ADR-0003, ADR-0004, ADR-0006, ADR-0007, ADR-0008, ADR-0009, ADR-0010, ADR-0011, ADR-0012, ADR-0013, ADR-0014, ADR-0015, ADR-0016, ADR-0017
> **ADRs Left Out**: ADR-0005 (Superseded by ADR-0011)
> **Technical Review**: TD-MANIFEST CONCERNS em 2026-11-30; as 15 correções e as 2 menores foram aplicadas antes de gravar
> **Status**: Active — regenerate with `/create-control-manifest update` when ADRs change

`Manifest Version` é a data em que este manifesto foi gerado. As stories levam essa data quando são escritas, e o
`/story-readiness` compara a versão da story com esta para achar stories escritas com regras velhas. É sempre igual a
`Last Updated`.

Folha de regras para programar, tirada dos ADRs aceitos, das preferências técnicas e da referência da engine. O motivo de
cada regra está no ADR citado. Onde um ADR antigo foi substituído em parte (ADR-0003 e ADR-0004 por ADR-0010/0014, ADR-0006 por
ADR-0010), vale a regra do mais novo.

---

## Foundation Layer Rules

*Applies to: core sem Unity, servidor autoritativo, threads, protocolo, realm e canais, persistência, contas e login, relógio e agenda, tick e banda*

### Required Patterns

**Core e montagem**
- **Toda regra de jogo fica em `Kezor.Core`, com `noEngineReferences: true`, compilada também por `Build/Core/Kezor.Core.csproj` (netstandard2.1, C# 9, nullable)** — source: ADR-0001
- **`Kezor.Client` depende de `Kezor.Core`; nunca o contrário** — source: ADR-0001
- **Sem pacote externo no Core: JSON por `MiniJson`, aleatoriedade por `IRandom`** — source: ADR-0001, ADR-0011
- **Records do Core precisam do polyfill `internal static class IsExternalInit` em `Core/Common/IsExternalInit.cs`; arquivos novos com `#nullable enable` se o asmdef não ligar o nullable** — source: ADR-0010, ADR-0016
- **Nada de API do .NET 5+ nem recurso de C# 10+ no Core (o Unity compila C# 9)** — source: ADR-0001

**Servidor autoritativo**
- **O cliente manda só intenções em texto; o servidor confere classe, nível, atributos, mana, AG, área segura e PvP e sorteia todo número aleatório** — source: ADR-0002
- **`MOVE`: rejeitar NaN/∞, limitar ao mapa, sem teleporte; a velocidade (inclusive montaria) é do servidor** — source: ADR-0002
- **Loja, venda, forja e reparo só na área segura da vila** — source: ADR-0002
- **Troca confere `ReferenceEquals` em cada espaço antes de trocar** — source: ADR-0002

**Realm, World e threads**
- **Um processo `Kezor.Server` hospeda todos os canais: um `World` por canal (e o `World` 0 do cerco), cada um na sua thread; um `Realm` ator na própria thread; um `PersistenceWriter` na própria thread** — source: ADR-0010
- **O `World` é o único a ler ou escrever o estado dele (`Character`, `Session`, `Monster`, `Inventory`)** — source: ADR-0010
- **Entre threads passam só records imutáveis por `ConcurrentQueue`; cada thread lê a caixa no começo do próprio tick** — source: ADR-0010
- **A lógica do tick não tem locks** — source: ADR-0003, ADR-0010
- **O `Realm` confere que `SessionId` é a dona da conta antes de atender baú ou guilda; sessão que não é dona recebe `ERR`** — source: ADR-0010
- **Baú com um dono por vez (`Lease`); o lease vence em 120 s sem `VPUT`/`VTAKE`/`VMOVE`/`VGOLD*`, ao fechar, sair dos 6,5 m, deslogar ou trocar de `World`** — source: ADR-0010
- **`Auth` vira `LoginRequest` ao `Realm`; enquanto espera, a sessão só aceita `PING`** — source: ADR-0010
- **Rota da sessão por `ISessionRouter`; só o `Realm` muda a rota** — source: ADR-0010
- **Exceção no `Tick` de um `World`: pegar no laço, logar, gerar `SaveBatch` de todos os heróis (pendentes de ouro por `GoldRescue`), mandar `WorldStopped(N)`, desconectar só aquele canal** — source: ADR-0010, ADR-0016
- **O `World` nunca pede ao `Realm` dentro de um cálculo de combate; lê o `IGuildDirectory` (defasagem até 1 tick)** — source: ADR-0010
- **Exceção no `Realm` derruba o processo depois do `DrainAndStop`** — source: ADR-0010
- **Código novo do realm em `Assets/Scripts/Core/Server/Realm/`; `GameServer` implementa `IWorld`** — source: ADR-0010
- **`ServerBootstrap` usa `RealmBuilder` com repositório JSON e para o `RealmHost` em `OnDisable`, `OnApplicationQuit` e `AssemblyReloadEvents.beforeAssemblyReload`; `Stop()` idempotente com `Join` de 5 s** — source: ADR-0010
- **`RealmBuilder.Build()` zera o estado `static` do Core; testes EditMode param o `RealmHost` no `TearDown`** — source: ADR-0010
- **Um teste EditMode falha se um campo de `GameServer` tiver tipo do namespace `Realm` que não seja record, `IRealm` ou fila** — source: ADR-0010
- **Respostas na ordem por sessão: enquanto há pedido esperando o `Realm`, o `World` guarda as linhas seguintes da sessão (inclusive `PING`) e só trata depois de mandar a resposta** — source: ADR-0016 (Decisão 17), ADR-0017 (Decisão 9)

**Protocolo**
- **TCP, uma mensagem UTF-8 por linha; respostas `OK/ERR/FAIL` na ordem dos comandos; mensagens `@` do servidor; números em cultura invariável; texto livre por `Protocol.Clean`** — source: ADR-0004
- **Linha de no máximo 512 bytes; no máximo 60 mensagens/s por conexão** — source: ADR-0004, ADR-0012
- **Enum que vai no protocolo só ganha valor novo no fim** — source: ADR-0004
- **Snapshot em delta: `@S <t>[|!]` com itens `+` (ficha), `~` (movimento), `-` (saiu); `-` por `Known − V`; `+` e `~` montados no máximo uma vez por entidade por snapshot** — source: ADR-0014
- **Recomeço `!` no `PLAY`, troca de mapa, `RESUME` e `Admit`; `@ME` sai antes do `@S !`** — source: ADR-0014
- **O cliente apaga entidade só com `-` ou `!` e nunca cria entidade a partir de `~`; id desconhecido → log e `REFRESH` (no máximo 1 a cada 10 s)** — source: ADR-0014
- **`@ME` sem X e Z; a posição do próprio herói vem do `~`** — source: ADR-0014
- **`@EV` sai na fila no tick em que acontece e vai para a rede no `Flush` do mesmo tick** — source: ADR-0014 (Decisão 12)
- **`GameVersion` sobe quando o formato do snapshot muda** — source: ADR-0014
- **Um teste EditMode muda cada campo de `P`, `M`, `B`, `D` e confere que muda `InfoSig` ou `MoveSig`; campo novo sem passar nele não entra** — source: ADR-0014
- **Depois de mandar `SiegeEnterRequest`/`HeroTicket`, o `World` de origem não escreve mais na sessão** — source: ADR-0014, ADR-0015

**Tick**
- **Laço com prazo fixo de 33,3 ms por `Stopwatch` (`Sleep(restante − 2 ms)` + `SpinWait`); atrasou > 100 ms, o prazo recomeça; nunca ticks colados** — source: ADR-0014
- **`dt` com teto de 0,1 s** — source: ADR-0014
- **Snapshot por contador (`tick % 3 == 0`), não por acumulador de `dt`** — source: ADR-0014
- **Ids só do `EntityIds` do `World`, que nunca volta nem reusa; o `World` que admite um herói dá id novo** — source: ADR-0014, ADR-0011
- **`ClientView` descartado quando a sessão sai do `World`** — source: ADR-0014
- **Snapshot e tick reaproveitam listas e `StringBuilder`** — source: ADR-0014
- **`timeBeginPeriod(1)`/`timeEndPeriod(1)` só no `Kezor.Server`, atrás de `OperatingSystem.IsWindows()`** — source: ADR-0014

**Persistência**
- **Bancos: SQLite (local) e MySQL/MariaDB (VPS); JSON no editor; memória nos testes** — source: ADR-0011
- **Só a thread do `PersistenceWriter` chama repositório, para gravar e ler** — source: ADR-0011
- **Toda operação que move item ou ouro entre dois donos vai num único `SaveBatch`** (baú `{conta, herói}`, troca e loja `{herói, herói}`, imposto, depósito e saque `{guilda, herói}`, melhoria do castelo `{guilda, realm:cerco}`, criar e apagar personagem, fundar e dissolver guilda, aliança, fim de guerra) — source: ADR-0011, ADR-0016
- **Snapshot serializado na thread dona, no mesmo tick da mudança, com `Version` = contador + 1; `Items` é array novo que o produtor não toca depois** — source: ADR-0011
- **O gravador pula item com `Version` ≤ última gravada e responde `LoadRequest` com o snapshot pendente quando houver** — source: ADR-0011
- **Criar conta e personagem pelo `Realm`, com nome reservado e `Insert`; `REGISTER`, `AUTH`, `CHARLIST`, `PLAY`, `LOGIN`, `DELCHAR` por `LoadRequest`/`SaveBatch`** — source: ADR-0011, ADR-0012
- **Lista de personagens só pelas colunas (`LoadCharacterList`)** — source: ADR-0011
- **Erro passageiro: o gravador repete com espera crescente (1, 2, 4 … 30 s); erro permanente vai ao log e a `data/pending/`** — source: ADR-0011
- **Autosave espalhado: no máximo `ceil(online / (AutosaveSeconds × 30))` heróis por tick** — source: ADR-0011
- **Backup como `BackupItem` na fila, fora de transação, para arquivo novo com data e hora; MySQL por `mysqldump` fora do jogo** — source: ADR-0011
- **SQLite com cache privado, `Default Timeout=5`, `journal_mode=WAL; synchronous=NORMAL; busy_timeout=5000`, uma conexão aberta** — source: ADR-0011
- **Todo comando dentro de transação recebe a transação (`cmd.Transaction = tx`)** — source: ADR-0011
- **MySQL 1213, 1205 e conexão perdida repetem o lote inteiro** — source: ADR-0011
- **Mudança de esquema idempotente, sobe `schema_version`; o servidor recusa iniciar com versão maior que a que conhece** — source: ADR-0011
- **JSON com `"v"`: mudança de significado de campo sobe o `"v"` e ganha migração na leitura; o servidor recusa `"v"` maior que o que conhece** — source: ADR-0011 (Decisão 10)
- **Troca e loja pessoal gravam `EconomyLogItem` em `economy_log` (só inserção) no mesmo lote** — source: ADR-0011 (Decisão 11)
- **Senha do MySQL por `KEZOR_DB` ou arquivo fora do repositório** — source: ADR-0011
- **No repositório JSON, `File.Replace` tenta 3 vezes com 100 ms** — source: ADR-0011
- **`ImportJson` numa só transação, antes de o gravador começar; resposta para um `World` que já parou é descartada; `PersistenceWriter` com `IsBackground = true`** — source: ADR-0011
- **Desligamento: parar comandos → `SaveBatch` de todos → backup → `DrainAndStop` (10 s SIGTERM/Ctrl+C, 3 s janela) → resto em `data/pending/`; ao ligar, importar `data/pending/` antes de abrir portas** — source: ADR-0011
- **Desligamento com guildas: listeners param → cada `World` para de criar operações → o `Realm` esvazia a fila e responde → os `World` soltam os pendentes → save final dos `World` → o `Realm` grava guildas e ranking → `DrainAndStop`** — source: ADR-0016 (Decisão 6)

**Contas e segurança**
- **Servidor dedicado envolve cada socket em `SslStream` (TLS 1.2 e 1.3) antes da primeira linha; certificado próprio fora do repositório (`--cert`/`KEZOR_CERT`)** — source: ADR-0012
- **Cliente valida só pelo pin SPKI da lista embutida no build (até dois pins); pede `SslProtocols.Tls12`** — source: ADR-0012
- **Texto puro só em loopback: `ServerBootstrap` escuta só em `127.0.0.1`; `--allow-plaintext` aparece no log de início** — source: ADR-0012
- **Certificado em PFX, recarregado com `EphemeralKeySet` (Linux) / `MachineKeySet` (Windows), validade começando um dia antes; `--gen-cert` imprime o pin (`ExportSubjectPublicKeyInfo`)** — source: ADR-0012
- **Handshake na tarefa da conexão, 5 s de prazo, no máximo 64 ao mesmo tempo, contando no limite por IP** — source: ADR-0012
- **`ServerStatusProbe` usa o mesmo TLS com pin dentro dos 1 500 ms** — source: ADR-0012
- **Hash de senha só no `PasswordWorker` (2 threads); limites 1 por sessão, 2 por IP, 32 no total** — source: ADR-0012
- **Bloqueio: por IP 5 erros em 60 s → 30 s; por conta 5 erros em 15 min → 60 s; mensagem única `ERR conta ou senha incorretas`; no máximo 3 contas novas por IP por hora** — source: ADR-0012
- **O bloqueio por conta conta para qualquer nome, exista ou não; nunca bloqueia a conta de vez; o `Realm` confere o bloqueio antes de pedir hash** — source: ADR-0012 (Decisões 6–7)
- **Conta inexistente chama `TryVerify` uma vez com o hash falso fixo** — source: ADR-0012
- **O `Realm` é o único que decide "conta já conectada", código de `RESUME` e GM** — source: ADR-0012
- **Código de `RESUME`: uso único, 128 bits, comparação em tempo constante, 10 min; ban e troca de senha apagam; `ResumeRequest` confere `BannedUntil`** — source: ADR-0012
- **Banimento derruba a sessão em qualquer canal no mesmo tick do `Realm`** — source: ADR-0012

**Relógio e agenda**
- **Dois tempos, nunca misturados: tempo de jogo (cooldown, buff, drop, duração) e relógio de parede `IClock.UtcNow` (quando começa, datas no banco)** — source: ADR-0013
- **Rede (ocioso, mensagens/s) por `Stopwatch`** — source: ADR-0013
- **`GM EVENT` chama `StartInvasionNow()` e `GM RIFT` `StartRift()`, sem mexer na agenda; `EventSchedule`, `SiegeCalendar` e `TimeZoneInfo` imutáveis; nenhum outro código converte para hora local** — source: ADR-0013
- **Quando um evento ou fase começa sai só de `EventSchedule`/`SiegeCalendar`; `ScheduleCursor` um por `World`** — source: ADR-0013
- **Fuso só dentro da agenda: `ServerZone.Resolve()` (IANA → Windows → −03:00 fixo, com log)** — source: ADR-0013
- **Horário local → UTC: `IsInvalidTime` pula; `IsAmbiguousTime` usa o maior offset** — source: ADR-0013
- **Datas no banco (`BannedUntil`, `MutedUntil`, `Created`) de `IClock.UtcNow`, em UTC** — source: ADR-0013
- **No editor, relógio e cursores nunca `static`; cada `RealmBuilder.Build()` cria cursores começando em "agora"** — source: ADR-0013

### Forbidden Approaches
- **Never pôr regra de jogo em `MonoBehaviour`** — não roda no servidor dedicado nem nos testes — source: ADR-0001
- **Never duplicar regra entre cliente e servidor** — divergência — source: ADR-0001
- **Never modo solo, offline ou convidado; o "Servidor deste PC" é um `TcpServerHost` de verdade e o cliente conecta por TCP como qualquer outro** — duplicaria a lógica ou daria brechas — source: ADR-0006
- **Never dar autoridade ao cliente (P2P/relay)** — trapaça trivial com PvP e economia — source: ADR-0002
- **Never fazer predição de movimento no cliente por enquanto** — adiada até medir latência — source: ADR-0002
- **Never trocar o protocolo por binário ou UDP sem novo ADR** — o delta em texto chega à meta; TCP basta — source: ADR-0004, ADR-0014
- **Never passar `Character`, `Vault`, `Guild` ou lista mutável entre threads, nem tocar no estado de outro `World`** — corrida — source: ADR-0010
- **Never usar `lock` para compartilhar estado do `Realm` com os `World`** — deadlock e contradiz ADR-0003 — source: ADR-0010
- **Never um processo por canal com trava no banco** — trava distribuída e transferência por rede — source: ADR-0010
- **Never todos os canais numa thread** — um canal cheio atrasa todos — source: ADR-0010
- **Never I/O de banco nem hash de senha na thread do `Realm` ou de um `World`** — trava o tick — source: ADR-0010, ADR-0011, ADR-0012
- **Never `Thread.Abort`; `PersistenceWriter` e `PasswordWorker` nunca `static`** — Play Mode e reload — source: ADR-0010, ADR-0011, ADR-0012
- **Never o dono reenviar lote nem marcar "sujo" para repetir; never desfazer o estado na memória por falha de gravação** — o gravador repete — source: ADR-0011
- **Never contador de Id no repositório** — o `World` dá o id — source: ADR-0011
- **Never o Core referenciar pacote de banco (`Microsoft.Data.Sqlite`, `MySqlConnector`)** — ficam em `Build/Headless/Data` — source: ADR-0011
- **Never `Cache=Shared` no SQLite** — devolve `SQLITE_LOCKED` sem esperar — source: ADR-0011
- **Never gravações síncronas na thread do jogo** — o autosave passa dos 33 ms — source: ADR-0011
- **Never SQL Server nem tabelas normalizadas sem novo ADR** — source: ADR-0011
- **Never mandar texto puro para endereço que não é loopback num build de release; never servidor público aceitar texto** — source: ADR-0012
- **Never aceitar certificado porque a CA confia nele nem por clique do jogador; pin errado = `ERR conexão não segura`, nenhuma linha enviada** — source: ADR-0012
- **Never senha em log, snapshot ou campo do `Realm`** — source: ADR-0012
- **Never certificado ou chave privada no repositório ou no Core** — source: ADR-0012
- **Never o `World` guardar token de `RESUME` ou lista de GM** — source: ADR-0012
- **Never proxy TLS na frente, CA pública ou criptografia só da senha** — rejeitados — source: ADR-0012
- **Never `DateTime.Now`, `DateTime.UtcNow`, `DateTime.Today`, `DateTimeOffset.Now`, `DateTimeOffset.UtcNow` ou `TimeZoneInfo.Local` no Core fora de `SystemClock`** (teste EditMode confere) — source: ADR-0013
- **Never relógio de parede para cooldown, buff, drop ou duração** — source: ADR-0013
- **Never `utc.AddHours(-3)` fora do fallback** — horário de verão — source: ADR-0013
- **Never o cliente calcular agenda** — o servidor manda `@EV NEXT` — source: ADR-0013
- **Never `Thread.Sleep` fixo depois do trabalho; never `.ToList()` por tick** — source: ADR-0014
- **Never teto de banda que corte `~`** — posições velhas — source: ADR-0014
- **Never baixar o snapshot para 5 Hz nem limitar a 40 entidades** — piora o combate e esconde heróis — source: ADR-0014

### Performance Guardrails
- **Tick do `World` (100 jogadores, VPS de referência, p99)**: jogo 12 ms, snapshot 6 ms, pump 4 ms, folga 11 ms, total 33 ms; aviso com p99 total > 25 ms por 1 min — source: ADR-0014
- **Banda**: ≤ 32 KB/s médio por cliente com 100 heróis à vista — source: ADR-0014
- **Fila por conexão**: 4 000 linhas (derruba quem não recebe) — source: ADR-0014
- **Snapshot**: 10 Hz, raio de 60 m — source: ADR-0004, ADR-0014
- **Login**: PBKDF2 120 000 iterações, ≈ 30–80 ms numa vCPU, fora do tick — source: ADR-0012
- **Meta**: 100 jogadores por canal — source: ADR-0003

---

## Core Layer Rules

*Applies to: core gameplay loop, main player systems, physics, collision*

Nenhum ADR aceito tem Layer = Core. As regras de jogo do servidor estão na Foundation (ADR-0001, ADR-0002) e na Feature
(ADR-0015, ADR-0016).

### Required Patterns
- Nenhuma regra própria desta camada.

### Forbidden Approaches
- Nenhuma regra própria desta camada.

---

## Feature Layer Rules

*Applies to: cerco ao castelo, guildas, alianças, guerra, ranking*

### Required Patterns

**Cerco (ADR-0015)**
- **`GameServer` recebe `WorldOptions`; o `World` 0 monta só o mapa 105 (`ArtMapId = 5`), sem eventos** — source: ADR-0015
- **Estado de estrutura, casas bloqueadas pelos portões e `Pathfinder` do mapa 105 são da instância; portão que cai ou volta refaz o `Pathfinder` no mesmo tick** — source: ADR-0015
- **Ataque, área, PK, renascer e portal passam por `IPvpRules`; estruturas e Pedra da Vida são `ICombatant`** — source: ADR-0015
- **Vida do `World` 0: cria 20:59, `SiegeSetup` às 21:00 com listas travadas, resultado às 21:10 (selo antes do fim do tempo no mesmo tick), descarta às 21:15** — source: ADR-0015
- **Toda entrada e saída do cerco passa pelo `Realm`; o `World` de origem grava o herói (posição do portal) antes do `SiegeEnterRequest`** — source: ADR-0015
- **O `Realm` recusa login de conta em trânsito e nunca edita o JSON do herói (destino em `Spawn`)** — source: ADR-0015
- **O `World` 0 grava heróis sempre na Fonte de Brasas (queda, falha, desligamento)** — source: ADR-0015
- **`realm:siege:<semana>` vai a `Running` às 21:00 e a `Done`/`Cancelled` no lote do resultado** — source: ADR-0015
- **Buffs e recargas viajam como segundos restantes** — source: ADR-0015
- **Falha do `World` 0 não desconecta: `WorldStopped(0)`, `Cancelled` e volta de todos à Fonte de Brasas** — source: ADR-0015

**Guildas (ADR-0016)**
- **O `Realm` é o único dono de guildas, alianças, cofres, convites, guerras e ranking; o `World` só lê o `IGuildDirectory` (montado com `GuildView`)** — source: ADR-0016
- **O `World` checa só o que depende do mapa e do herói (Hadrik a 6,5 m, nível, ouro, área segura, chat); cargo, limite, aliança, trava e guerra rodam no `Realm`** — source: ADR-0016
- **Guildas comparadas por `Name` (OrdinalIgnoreCase)** — source: ADR-0016
- **O `Realm` manda `GuildView`/`GuildRemoved`/`WarUpdate`/`CastleTaxUpdate` antes das `SessionLines` do mesmo passo** — source: ADR-0016
- **Ouro com o cofre: `OpId` e `GoldPending`; herói pendente não entra em save periódico, portal, troca de canal, `SELECT`, troca, loja, baú nem outra operação de ouro, nem save final; a desconexão espera a resposta sem prazo** — source: ADR-0016
- **Saque só pelo líder, até 50 000 000 por saque e até o saldo** — source: ADR-0016
- **Saque: reserva no `Realm`, `GoldGranted`, commit ou cancel pelo `OpId`; a reserva nunca vence por tempo** — source: ADR-0016
- **Laço de falha manda `GoldRescue` para cada pendente antes de `WorldStopped`** — source: ADR-0016
- **Imposto (`TaxCreditRequest`) sempre aceito; dona sumida ou fase `Battle` = dreno com log, sem devolver** — source: ADR-0016, ADR-0010
- **Cofre com saldo > 0 impede dissolver** — source: ADR-0016
- **Conjunto travado gravado no mesmo lote do `Announced = true`; com travas ativas, `LEAVE`, `KICK`, `DISBAND`, aliança e `DELETE` de membro dão `ERR bloqueado na semana do cerco`** — source: ADR-0016
- **`AddWarPointsRequest` conferido no `Realm` contra o `WarState`; o `World` 0 nunca manda** — source: ADR-0016
- **O `Realm` guarda a última versão de `guild:<nome>` depois da dissolução** — source: ADR-0016
- **`GuildSave` lê a versão 1 e grava a versão 2 (com `JoinedUtc`, aliança, cofre)** — source: ADR-0016
- **Ranking: `RankingSubmit` por nível, renascimento, Comando, Ascensão, save e antes de consulta; gravado quando `Dirty`, no máximo a cada 60 s** — source: ADR-0016
- **Teste de concorrência com dois `World` em threads de verdade, sem `lock` no `Realm`** — source: ADR-0016

### Forbidden Approaches
- **Never `if (cerco)` no combate** — use `IPvpRules` — source: ADR-0015
- **Never batalha dentro de um canal, processo separado ou passagem direta entre `World`** — source: ADR-0015
- **Never o `World` 0 mandar `HeroTicket`** — source: ADR-0015
- **Never o `World` guardar ou mudar `Guild`** — source: ADR-0016
- **Never igualdade de record em `GuildView`** — compara listas por referência — source: ADR-0016
- **Never mandar o `GuildSnapshot` (JSON com cofre) aos `World`** — source: ADR-0016
- **Never o `World` gravar direto herói com ouro pendente** — source: ADR-0016
- **Never banco como dono da guilda com trava de linha** — source: ADR-0016

### Performance Guardrails
- **Cerco**: um `World` a mais de 20:59 a 21:15, até 100 heróis, cenário (b) do soak do ADR-0014 — source: ADR-0015
- **Guildas**: `GuildDirectory` ≈ 100 bytes por membro; `GuildView` só quando muda — source: ADR-0016

---

## Presentation Layer Rules

*Applies to: rendering, input, UI, VFX, shaders*

### Required Patterns

**Render (ADR-0007)**
- **Um pipeline só: URP 17.6, Forward+, Gamma, sem tonemapping; `KezorUrp.Active` vira `Debug.Assert`** — source: ADR-0007
- **Shader principal `Kezor/LowPoly`; terreno `Kezor/Terrain`; VFX `Kezor/Fx`; shaders em `Assets/Resources/Shaders`** — source: ADR-0007
- **Passe próprio só como `ScriptableRendererFeature` com `ScriptableRenderPass.RecordRenderGraph`, registrado no `Kezor_Renderer`** — source: ADR-0007
- **SRP Batcher ligado e dynamic batching desligado nos três níveis; shader novo com todas as propriedades em `CBUFFER_START(UnityPerMaterial)`** — source: ADR-0007
- **Cenário e mundo nos lotes do SRP Batcher; heróis e efeitos com `MaterialPropertyBlock` contam no orçamento** — source: ADR-0007
- **Opções de brilho em `BloomOptions` (chaves `kz.bloomOn`, `kz.bloom`), lidas por `KezorUrp.RefreshPost`; chamadores usam `KezorUrp.EnsurePost(cam)`** — source: ADR-0007
- **Estado `static` com objeto da Unity é zerado num `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` da própria classe; estado `static` mutável que não é objeto volta ao valor inicial no mesmo método; tabelas `static readonly` de dados puros ficam como estão; a limpeza roda também ao sair do Play** — source: ADR-0007, ADR-0017
- **Cache de `Texture2D` criado em código: `Object.Destroy` em cada textura antes de limpar; `PanelSettings` criado em código é destruído no `OnDestroy` do `UiRoot`** — source: ADR-0017
- **Objeto criado em código é destruído por `KezorObjects.Release(obj)`; `VolumeProfile` criado em código: destruir cada `VolumeComponent` e depois o perfil** — source: ADR-0007
- **Ferramenta de editor que cria objeto fora do Play destrói o que criou** — source: ADR-0007
- **`Resources` fica enquanto couber no orçamento; sem Addressables** — source: ADR-0007
- **Nível padrão `m_PerPlatformDefaultQuality.Standalone = 1` (Médio)** — source: ADR-0007

**Input (ADR-0008)**
- **Input Manager antigo (`activeInputHandler: 0`); todo teclado e mouse do jogo passa por `InputK`; o Input System só com o define `KEZOR_INPUTSYSTEM`** — source: ADR-0008, ADR-0017
- **Clique no chão por ray marching na função de altura do terreno, sem colliders** — source: ADR-0008

**UI (ADR-0009, ADR-0017)**
- **UI Toolkit em `Assets/Scripts/Client/UI`; fontes OFL (Cinzel, Inter)** — source: ADR-0009
- **`ClientState` e `EntryState` lidos e escritos só na thread principal; ordem `KezorGame` `[DefaultExecutionOrder(-100)]` → `UiRoot` `[DefaultExecutionOrder(100)]`** — source: ADR-0017
- **Versão por área que só sobe quando o valor muda; teste EditMode por linha da tabela da Decisão 12** — source: ADR-0017
- **Estrutura refaz só quando a versão muda; valor contínuo lido por quadro, número só formata quando muda (`Kz.SetInt`, `Kz.SetTime`)** — source: ADR-0017
- **Placas com `style.translate` e `UsageHints.DynamicTransform`, em pool por id** — source: ADR-0017
- **Janela nova herda `GameWindow` (Decisão 4) e entra no `WindowManager`** — source: ADR-0017
- **Toda ação da view é um método do `KezorGame`** — source: ADR-0017
- **Avisos da interface (toast, faixa de evento) são estado com `EventVersion`; a fila `ClientState.Events` é só do mundo** — source: ADR-0017
- **Texto de outro jogador passa por `Kz.Plain` antes de entrar em `Label` com rich text** — source: ADR-0017
- **Sondagens de servidor entregam por `ConcurrentQueue` lida no `Update`** — source: ADR-0017
- **O HUD conta para baixo pelos segundos que o servidor mandou** — source: ADR-0013
- **`@EV TRANSIT` mostra a tela de carregamento e bloqueia comandos até `@S !`; no `!`, destruir todas as `EntityView`; tipo de entidade desconhecido é ignorado (sem placa)** — source: ADR-0015, ADR-0017

### Forbidden Approaches
- **Never Built-in Render Pipeline, `OnRenderImage`, `Graphics.Blit` em câmera, `CommandBuffer` em câmera, `OnPreRender`/`OnPostRender` nem Render Graph legado** — source: ADR-0007, `deprecated-apis.md`
- **Never os globais `_KezorPoint*`** — código morto — source: ADR-0007
- **Never destruir asset persistente** (`EditorUtility.IsPersistent`); o que veio de `Resources.Load` só é esquecido — source: ADR-0007
- **Never materiais PBR por modelo** — mais draw calls e produção — source: ADR-0007
- **Never ler teclado fora do `InputK`** — source: ADR-0008, ADR-0017
- **Never trocar para o Input System sem perguntar; se um guia de upgrade anunciar remoção do Input Manager, migrar o `InputK` (o define `KEZOR_INPUTSYSTEM` já existe)** — source: `technical-preferences.md`, ADR-0008 (Verification Required)
- **Never IMGUI (`OnGUI`) nem uGUI (Canvas, `Text`, `Image`) na interface** — source: ADR-0009, `deprecated-apis.md`
- **Never `UxmlFactory`, `UxmlTraits` nem `SetRuntimeInputBackend`** — removidos no 6.6 — source: ADR-0017, `deprecated-apis.md`
- **Never a view chamar `Send` ou escrever no `ClientState`/`EntryState`** — source: ADR-0017
- **Never assinatura em texto, `string.Join`, LINQ, lambda ou lista nova por quadro para descobrir mudança** — source: ADR-0017
- **Never data binding de runtime nem eventos C# no `ClientState` para atualizar a UI existente; data binding só numa janela nova isolada, com revisão do ADR-0017** — source: ADR-0017
- **Never `@REPLY <id>` no protocolo** — a ordem é garantida pelo servidor — source: ADR-0017

### Performance Guardrails
- **Quadro (CPU, 16,6 ms, PC de referência, Médio, 1080p, 100 heróis na vila à noite)**: render ≤ 5,0 ms; interface ≤ 2,5 ms; jogo, rede, animação e luzes ≤ 7,0 ms; folga ≥ 2,1 ms; GPU ≤ 12 ms; mediana e p95 de 300 quadros — source: ADR-0007 (Decisão 8)
- **UI**: `ProfilerMarker("Kezor.UI")` ≤ 1,0 ms de mediana; layout e repaint ≤ 1,5 ms com 100 placas e 4 janelas; refazer uma janela ≤ 2 ms; 0 B de GC por quadro em regime parado — source: ADR-0017
- **Memória e abertura**: `resources.assets` + `.resS` ≤ 1,5 GB; "Total Committed" ≤ 3 GB depois de 5 min na vila; `.exe` até o login ≤ 10 s na segunda execução — source: ADR-0007
- **Luzes**: até 8 de cenário (de 16 no pool) mais até 8 passageiras de skill — source: ADR-0007

---

## Global Rules (All Layers)

### Naming Conventions
| Element | Convention | Example | Source |
|---------|-----------|---------|--------|
| Classes | PascalCase | `PersistenceWriter` | `naming.classes` in project.yaml |
| Variables | camelCase; público PascalCase, privado `_camelCase` | `MoveSpeed`, `_moveSpeed` | `naming.variables` in project.yaml; technical-preferences.md |
| Signals/Events | PascalCase `On<Event>` | `OnPlayerKilled` | `naming.signals` in project.yaml |
| Files | PascalCase, igual à classe | `TickLoop.cs` | `naming.files` in project.yaml |
| Constants | PascalCase | `DefaultDistance` | `naming.constants` in project.yaml |
| Scenes/Prefabs | PascalCase | — | `naming.scenes` in project.yaml |

### Performance Budgets
| Target | Value | Source |
|--------|-------|--------|
| Framerate | 60 fps em 1080p | `performance.target_fps` in project.yaml |
| Frame budget | 16,6 ms | `performance.frame_budget_ms` in project.yaml |
| Draw calls | 2 000 | `performance.draw_calls` in project.yaml |
| Memory ceiling | 8 GB de RAM no sistema mínimo | `performance.memory_ceiling` in project.yaml |

### Approved Libraries / Addons
- `Microsoft.Data.Sqlite` 8.0.11 e `MySqlConnector` 2.4.0 — só no host .NET (`Build/Headless`) — source: ADR-0011
- Nenhuma outra: `technical-preferences.md` ainda não lista bibliotecas aprovadas.

### Forbidden APIs (Unity 6.6)
Aplicáveis ao que o Kezor usa (fonte: `docs/engine-reference/unity/deprecated-apis.md`):
- `UNITY_64`, `DEVELOPMENT_BUILD` → `Debug.isDebugBuild`, `IntPtr.Size`, `UNITY_ENABLE_CHECKS`, `UNITY_INCLUDE_INSTRUMENTATION` (aviso no 6.6, removidos no 6.8; também ADR-0007 Decisão 5)
- `UxmlFactory` / `UxmlTraits` → `[UxmlElement]`, `[UxmlAttribute]` (removidos no 6.6)
- `UIToolkitInputConfiguration.SetRuntimeInputBackend` → apagar a chamada
- Dynamic batching (obsoleto no 6.6)
- Built-In Render Pipeline (obsoleto no 6.5)
- `gameObject.rigidbody` / `.renderer` / `.collider` / `.camera`, `AddComponent(string)` → `GetComponent<T>()`, `AddComponent<T>()` (removidos no 6.5)
- `GetInstanceID()` / `InstanceID` → `EntityId` (6.5)
- `BuildOptions.ForceEnableAssertions`, `CoreBuildData.developmentBuild` → `ManagedCodeVariant.Checked`, `useDiagnosticChecks` (6.6)
- `OnPreRender()` / `OnPostRender()`, `CommandBuffer.DrawMesh()`, `Camera.SetReplacementShader()` → Render Graph
- UGUI `Canvas`, `Text`, `Image` → UI Toolkit
- `WWW` → `UnityWebRequest`; `Application.LoadLevel()` → `SceneManager.LoadScene()`
- Quando usar física: `Physics.RaycastAll()` → `Physics.RaycastNonAlloc()`
- APIs de reflexão do .NET marcadas pelos avisos UAC do 6.6 → APIs da Unity da página "incompatible .NET API"; nenhum aviso UAC no Core (ADR-0001, Verification Required)

**Exceções aceitas por ADR** (estão na tabela de obsoletos, mas o projeto decidiu manter):
- `Input.GetKey`, `Input.GetKeyDown`, `Input.mousePosition` e afins: ficam, só dentro do `InputK` (ADR-0008)
- `Resources.Load`: fica enquanto couber no orçamento (ADR-0007 Decisão 7)

### Cross-Cutting Constraints
- **Play Mode hoje com domain reload; todo estado `static` mutável precisa de reset; desligar o domain reload é decisão de Alex Lima** — source: ADR-0007 (Decisão 4), ADR-0010, ADR-0017
- **Todo host com thread (`RealmHost`, `PersistenceWriter`, `PasswordWorker`) para com `Stop()`/`Dispose` idempotente em `OnDisable`, `OnApplicationQuit` e `beforeAssemblyReload`** — source: ADR-0010, ADR-0011, ADR-0012
- **Testes rodam por `dotnet test Build/Tests/Kezor.Tests.csproj` e pelo Unity Test Framework (EditMode e PlayMode)** — source: `technical-preferences.md`, ADR-0017 (Validation)

### Unresolved
Itens da tabela de obsoletos deixados de fora porque não se sabe se o projeto usa:
- DOTS/Entities (`ComponentSystem`, `ComponentDataFromEntity` etc.): nenhum ADR fala de ECS.
- Componente `Animation` legado e `Animation.Play()`: o `KezorAnim` não foi conferido.
- Legacy Particle System: os VFX usam o shader `Kezor/Fx`; não foi conferido se há `ParticleSystem`.
- Progressive CPU Lightmapper: não se sabe se o projeto assa luz.
