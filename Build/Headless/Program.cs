using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Kezor.Core.Server;
using Kezor.Core.Server.Persistence;
using Kezor.Server.Data;

// Servidor dedicado de Kezor sem Unity (mesmo Core). Feito para ficar ligado 24h num VPS (Linux ou Windows).
// Uso: Kezor.Server [porta] [--data <pasta>] [--db <banco>] [--gm-account <conta>] [--gm] [--name <nome>] [--channel <n>] [--max <jogadores>] [--exp <taxa>]
//   --data        pasta do servidor. Padrão: ./data
//   --db          banco de dados: sqlite:<arquivo> (padrão: <data>/kezor.db), mysql:<conexão> (ex.: mysql:Server=localhost;Database=kezor;User ID=kezor;Password=...)
//                 ou json (arquivos .json na pasta data, como o servidor do PC). Na primeira vez num banco vazio, os saves
//                 .json da pasta data são copiados para o banco automaticamente (nada é apagado).
//   --gen-cert    <arquivo.pfx> [--force]: gera o certificado do TLS e imprime o pin SPKI (ADR-0012), depois sai.
//   --channels    55901,55902: um canal por porta no mesmo processo (experimental; padrão: só a porta).
//   --siege-world off: não sobe o World da batalha do cerco (canal 0, sem porta; padrão: ligado).
//   --max-per-ip  conexões do mesmo IP (padrão 10; 0 = sem limite). Para o soak de bots.
//   --cert        <arquivo.pfx>: liga o TLS (ou KEZOR_CERT). --allow-plaintext: texto puro só para teste local.
//   --gm-account  conta com comandos GM (pode repetir). --gm libera GM para todo mundo (só para teste).
//   --relogio     "AAAA-MM-DD HH:MM" (hora de Brasília): relógio de TESTE que começa nessa hora (ver o cerco ou um evento sem esperar).
//   Também lê variáveis de ambiente: KEZOR_PORT, KEZOR_DATA, KEZOR_DB, KEZOR_NAME, KEZOR_GM_ACCOUNTS (separadas por vírgula).
//   Todo jogador entra com conta (REGISTER/AUTH), escolhe o herói (CHARS/PLAY) e joga no mesmo mundo.
// No console: ajuda | online | status | salvar | backup | aviso <texto> | info <nome> | expulsar <nome> [motivo] | banir <conta> <dias|perm> [motivo]
//             | desbanir <conta> | resetpass <conta> | silenciar <nome> [minutos] | liberar <nome> | evento | fenda | sair
//   (num serviço do Linux o console não é usado; os mesmos comandos existem no jogo como /gm para as contas GM).
// Registro em <data>/logs/kezor-AAAA-MM-DD.log: entradas e saídas, trocas, compras em lojas, itens raros, ações de GM e banimentos.

string Arg(string flag, string def) { int i = Array.IndexOf(args, flag); return i >= 0 && i + 1 < args.Length ? args[i + 1] : def; }
string Env(string key, string def) { var v = Environment.GetEnvironmentVariable(key); return string.IsNullOrWhiteSpace(v) ? def : v.Trim(); }
// --gen-cert <arquivo.pfx> [--force]: gera o certificado do TLS (ECDSA P-256) e imprime o pin para o servers.json (ADR-0012).
// Guarde o PFX fora do repositório e faça backup dele junto com o do banco. Senha do PFX opcional em KEZOR_CERT_PASSWORD.
if (Array.IndexOf(args, "--gen-cert") >= 0)
{
    var certPath = Arg("--gen-cert", "");
    if (certPath.Length == 0 || certPath.StartsWith("--")) { Console.Error.WriteLine("uso: Kezor.Server --gen-cert <arquivo.pfx> [--force]"); return 2; }
    var pin = Kezor.Server.Security.CertTool.Generate(certPath, Array.IndexOf(args, "--force") >= 0, Env("KEZOR_CERT_PASSWORD", "") is var pw && pw.Length > 0 ? pw : null, out var certError);
    if (pin == null) { Console.Error.WriteLine(certError); return 1; }
    Console.WriteLine($"Certificado gravado em {Path.GetFullPath(certPath)}");
    Console.WriteLine($"Pin SPKI (vai em \"pins\" no servers.json do cliente): {pin}");
    return 0;
}
// Registro: na tela (no Linux vai para o journal do systemd) e em <data>/logs/kezor-AAAA-MM-DD.log (um arquivo por dia).
string? logDir = null;
void Log(string text)
{
    var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {text}";
    Console.WriteLine(line);
    if (logDir == null) return;
    try { File.AppendAllText(Path.Combine(logDir, $"kezor-{DateTime.Now:yyyy-MM-dd}.log"), line + Environment.NewLine); } catch { }
}

int port = args.Length > 0 && int.TryParse(args[0], out var p) ? p : int.TryParse(Env("KEZOR_PORT", ""), out var ep) ? ep : Protocol.DefaultPort;
bool gm = Array.IndexOf(args, "--gm") >= 0;
string data = Arg("--data", Env("KEZOR_DATA", Path.Combine(AppContext.BaseDirectory, "data")));
string name = Arg("--name", Env("KEZOR_NAME", "Kezor"));
int channel = int.TryParse(Arg("--channel", "1"), out var ch) ? ch : 1;
int max = int.TryParse(Arg("--max", "500"), out var mx) ? mx : 500;
// taxa de experiência (MU oficial = 1x): --exp 10 ou KEZOR_EXP=10
float expRate = float.TryParse(Arg("--exp", Env("KEZOR_EXP", "0.5")), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var er) && er > 0 ? er : 1f;

// VERTICAL SLICE - NOT FOR PRODUCTION: --slice ou KEZOR_SLICE=1 (runa x5, herói novo nível 15 com arma +6)
bool slice = Array.IndexOf(args, "--slice") >= 0 || Env("KEZOR_SLICE", "0") == "1";
var options = new ServerOptions { AllowGm = gm, RequireAccounts = true, ServerName = name, Channel = channel, MaxPlayers = max, Log = Log, ExperienceRate = expRate,
    RuneDropRate = slice ? ServerOptions.SliceRuneDropRate : 1, SliceStart = slice };
if (slice) Log("MODO FATIA (Vertical Slice) ligado");
// --autosave <segundos> (ou KEZOR_AUTOSAVE): intervalo do salvamento automático (padrão 60). Menor = menos progresso perdido numa
// queda; o teste de conservação (Persistência 009) usa 2 s para pegar quedas no meio do salvamento.
if (float.TryParse(Arg("--autosave", Env("KEZOR_AUTOSAVE", "")), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var autosave) && autosave > 0)
{ options.AutosaveSeconds = autosave; Log($"Salvamento automático a cada {autosave:0.#} s"); }
// --relogio "AAAA-MM-DD HH:MM" (hora de Brasília): relógio de TESTE que começa nessa hora e anda junto com o real, para ver o cerco
// ou um evento sem esperar (ex.: --relogio "2026-12-05 20:58" = sábado 2 min antes da batalha). Nunca num servidor aberto.
Kezor.Core.Time.IClock clock = new Kezor.Core.Time.SystemClock();
var relogio = Arg("--relogio", Env("KEZOR_RELOGIO", ""));
if (relogio != "")
{
    if (!DateTime.TryParseExact(relogio, new[] { "yyyy-MM-dd HH:mm", "yyyy-MM-ddTHH:mm", "yyyy-MM-dd HH:mm:ss" }, System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var start))
    { Console.Error.WriteLine("--relogio: use \"AAAA-MM-DD HH:MM\" (hora de Brasília)"); return 1; }
    clock = Kezor.Core.Time.OffsetClock.StartingAt(start, Kezor.Core.Time.ServerZone.Resolve(), clock);
    options.Clock = clock;
    Log($"AVISO: relógio de TESTE ligado: agora é {start:yyyy-MM-dd HH:mm} em Brasília (--relogio). Não use num servidor aberto.");
}
for (int i = 0; i + 1 < args.Length; i++) if (args[i] == "--gm-account") options.GmAccounts.Add(args[i + 1]);
foreach (var a in Env("KEZOR_GM_ACCOUNTS", "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) options.GmAccounts.Add(a);
// ADR-0012 (Login seguro 007): o servidor dedicado escuta em todos os endereços, então --gm (GM para todo mundo) só liga junto com
// pelo menos uma --gm-account; sozinho, qualquer jogador da internet viraria GM.
if (gm && options.GmAccounts.Count == 0)
{
    Log("AVISO: --gm ignorado: GM para todos só liga com pelo menos uma --gm-account (porta pública).");
    gm = false; options.AllowGm = false;
}

Directory.CreateDirectory(data);
logDir = Path.Combine(data, "logs");
try { Directory.CreateDirectory(logDir); } catch { logDir = null; }
string dbSpec = Arg("--db", Env("KEZOR_DB", "sqlite:" + Path.Combine(data, "kezor.db")));
ICharacterRepository repo;
if (dbSpec.Trim().Equals("json", StringComparison.OrdinalIgnoreCase))
{
    repo = new JsonFileRepository(data);
    Log($"Banco: arquivos JSON em {data}");
}
else
{
    SqlRepository sql;
    try { sql = SqlRepository.Open(dbSpec); }
    catch (Exception e) { Log($"ERRO: não foi possível abrir o banco de dados ({e.Message})."); return 1; }
    int accounts = sql.CountAccounts();
    if (accounts == 0 && Directory.Exists(Path.Combine(data, "accounts")) && Directory.GetFiles(Path.Combine(data, "accounts"), "*.json").Length > 0)
    {   // primeira vez com banco: traz os saves em arquivo
        // numa transação e antes de o jogo começar (persistencia story 006): se um arquivo não abre, nada é gravado e o servidor não sobe
        try
        {
            var (na, nc, ng) = sql.ImportJson(data, Log);
            Log($"Saves em arquivo copiados para o banco: {na} conta(s), {nc} personagem(ns), {ng} guilda(s). Os arquivos continuam na pasta.");
            accounts = na;
        }
        catch (ImportFailedException e)
        {
            Log($"ERRO: a cópia dos saves em arquivo para o banco parou e nada foi gravado ({e.Message}). Conserte ou tire esse arquivo da pasta {data} e inicie de novo.");
            return 1;
        }
    }
    repo = sql;
    Log($"Banco: {sql.Describe()} · {accounts} conta(s), {sql.CountCharacters()} personagem(ns)");
}
// --audit: soma ouro e itens de todas as contas e heróis do banco e sai (Persistência 009; conferência antes/depois de manutenção).
if (Array.IndexOf(args, "--audit") >= 0)
{
    var accountRepo = (IAccountRepository)repo;
    IEnumerable<string> names = repo is SqlRepository sqlNames ? sqlNames.AccountNames()
        : Directory.Exists(Path.Combine(data, "accounts")) ? Directory.GetFiles(Path.Combine(data, "accounts"), "*.json").Select(f => Path.GetFileNameWithoutExtension(f)).OrderBy(n => n, StringComparer.Ordinal).ToList()
        : new System.Collections.Generic.List<string>();
    var accountsAudit = names.Select(n => accountRepo.Load(n)).Where(a => a != null).Select(a => a!).ToList();
    var totals = EconomyAudit.Of(accountsAudit, repo.Load);
    Log("Conferência do banco: " + totals.Describe());
    return 0;
}
// Canais (realm-e-canais story 005): --channels 55901,55902 (ou KEZOR_CHANNELS) sobe um World por porta no mesmo Realm.
// Sem a flag, só a porta de sempre. Guildas, ranking, baú e cerco são do Realm (ADR-0016), então valem para todos os canais.
// O Canal 2 está no StreamingAssets/servers.json; com o servidor de um canal só, ele aparece desligado na lista.
var ports = new System.Collections.Generic.List<int>();
foreach (var part in Arg("--channels", Env("KEZOR_CHANNELS", "")).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
    if (int.TryParse(part, out var cp) && cp > 0 && cp < 65536 && !ports.Contains(cp)) ports.Add(cp);
if (ports.Count == 0) ports.Add(port);
port = ports[0];
// Gravador (ADR-0011, Persistência 007 parte 2): só a thread dele lê e grava no banco. Os canais mandam snapshots em lotes
// (gravar não espera o banco) e as leituras vão pela fila dele, enxergando o que ainda não foi gravado. O que o banco não
// aceitar no prazo vai para data/pending/ e entra no próximo início, antes de abrir as portas.
// --writer off (ou KEZOR_WRITER=off) volta ao caminho antigo (canal chama o banco direto), só para comparar ou se der problema.
PersistenceWriter? writer = null;
WriterRepository? writerRepo = null;
if (!Arg("--writer", Env("KEZOR_WRITER", "on")).Equals("off", StringComparison.OrdinalIgnoreCase) && repo is IRepositorySet set)
{
    var pendingDir = Path.Combine(data, "pending");
    writer = new PersistenceWriter(set, new LogSink(Log), new PersistenceOptions { PendingStore = new PendingFileStore(pendingDir) });
    if (!writer.ImportPending())
    {
        Log($"ERRO: há gravações guardadas em {pendingDir} e o banco ainda não as aceita. Confira o banco e inicie de novo (os arquivos continuam lá).");
        return 1;
    }
    writer.Start();
    writerRepo = new WriterRepository(writer);
    Log("Gravador do banco ligado (as gravações saem da thread do jogo).");
}
else if (writer == null) Log("AVISO: gravador desligado (--writer off): os canais gravam direto no banco.");
bool siegeWorld = !Arg("--siege-world", Env("KEZOR_SIEGE_WORLD", "on")).Equals("off", StringComparison.OrdinalIgnoreCase);
// sem o gravador e com vários canais (o World do cerco conta): o repositório atende um de cada vez
ICharacterRepository sharedRepo = writerRepo != null ? writerRepo : ports.Count > 1 || siegeWorld ? new SynchronizedRepository(repo) : repo;
ServerOptions OptionsFor(int ch)
{
    var o = new ServerOptions { AllowGm = options.AllowGm, RequireAccounts = true, ServerName = name, Channel = ch, MaxPlayers = max, Log = ports.Count > 1 ? (t => Log($"[canal {ch}] {t}")) : Log,
        ExperienceRate = expRate, RuneDropRate = options.RuneDropRate, SliceStart = options.SliceStart, AutosaveSeconds = options.AutosaveSeconds, Clock = clock };
    foreach (var g in options.GmAccounts) o.GmAccounts.Add(g);
    return o;
}
var games = new System.Collections.Generic.List<GameServer>();
for (int i = 0; i < ports.Count; i++) games.Add(new GameServer(repo: sharedRepo, options: i == 0 ? options : OptionsFor(channel + i)));
if (ports.Count > 1) options.Log = t => Log($"[canal {channel}] {t}");
var game = games[0];   // o console fala com o primeiro canal; aviso vai para todos pelo Realm
void Backup()
{
    if (!(repo is SqlRepository sq)) return;
    if (writerRepo != null && sq.Provider == SqlRepository.Kind.Sqlite)
    {   // com o gravador: a cópia entra na fila depois dos lotes que já estão nela (ADR-0011, Decisão 9)
        var folder = Path.Combine(data, "backups");
        var file = Path.Combine(folder, $"kezor-{DateTime.Now:yyyyMMdd-HHmm}.db");
        try
        {
            Directory.CreateDirectory(folder);
            foreach (var old in Directory.GetFiles(folder, "kezor-*.db").Where(f => !string.Equals(f, file, StringComparison.OrdinalIgnoreCase)).OrderByDescending(f => f).Skip(13)) File.Delete(old);
        }
        catch (Exception e) { Log("Falha ao limpar backups antigos: " + e.Message); }
        writerRepo.Backup(file);
        Log("Backup do banco pedido ao gravador: " + file);
        return;
    }
    try { var f = sq.Backup(Path.Combine(data, "backups")); if (f != null) Log("Backup do banco: " + f); }
    catch (Exception e) { Log("Falha no backup do banco: " + e.Message); }
}
// TLS (ADR-0012): --cert <arquivo.pfx> ou KEZOR_CERT (senha opcional em KEZOR_CERT_PASSWORD). Gere com --gen-cert.
// Sem certificado o servidor ainda fala texto puro, com aviso, até o cliente ganhar TLS (story 003 do épico Login seguro
// e TLS). Quando o cliente tiver TLS, RefusePlaintext passa a true e só --allow-plaintext (teste local) liga o texto puro.
const bool RefusePlaintext = false;
bool allowPlaintext = Array.IndexOf(args, "--allow-plaintext") >= 0;
string certPathArg = Arg("--cert", Env("KEZOR_CERT", ""));
IStreamWrapper? tls = null;
if (certPathArg.Length > 0)
{
    try
    {
        var pwd = Env("KEZOR_CERT_PASSWORD", "");
        var tlsWrapper = new Kezor.Server.Security.TlsStreamWrapper(Kezor.Server.Security.CertTool.Load(certPathArg, pwd.Length > 0 ? pwd : null));
        tls = tlsWrapper;
        Log($"TLS ligado ({Path.GetFullPath(certPathArg)}). Pin SPKI: {tlsWrapper.Pin}");
    }
    catch (Exception e) { Log($"ERRO: não foi possível carregar o certificado {certPathArg}: {e.Message}"); return 1; }
}
else if (RefusePlaintext && !allowPlaintext)
{
    Log("ERRO: sem certificado (--cert ou KEZOR_CERT). Gere um com --gen-cert, ou use --allow-plaintext só para teste local.");
    return 1;
}
else
    Log("AVISO: servidor em TEXTO PURO: senhas e códigos de volta passam legíveis na rede. Gere o certificado com --gen-cert e inicie com --cert." +
        (allowPlaintext ? " (--allow-plaintext)" : ""));
var nets = new System.Collections.Generic.List<TcpServerHost>();
for (int i = 0; i < ports.Count; i++) nets.Add(new TcpServerHost(games[i], ports[i], tls));
var host = nets[0];
// --max-per-ip <n> (ou KEZOR_MAX_PER_IP): conexões do mesmo IP (padrão 10). O soak de bots roda de uma máquina só e precisa de mais.
if (int.TryParse(Arg("--max-per-ip", Env("KEZOR_MAX_PER_IP", "")), out var perIp) && perIp >= 0) { foreach (var n in nets) n.MaxConnectionsPerAddress = perIp; Log($"Limite por IP: {(perIp == 0 ? "sem limite" : perIp.ToString())}"); }

// Desligar com segurança: Ctrl+C, "sair" no console ou o sistema parando o serviço (SIGTERM) salvam todo mundo antes.
var stopRequested = new ManualResetEventSlim(false);
var stop = new ManualResetEventSlim(false);
bool windowClosing = false;   // fechar a janela no Windows dá só uns 5 s: o gravador tem menos prazo
void RequestStop(string why) { if (stopRequested.IsSet) return; Log($"Desligando ({why})..."); stopRequested.Set(); }
Console.CancelKeyPress += (_, e) => { e.Cancel = true; RequestStop("Ctrl+C"); };
using var sigterm = PosixSignalRegistration.Create(PosixSignal.SIGTERM, ctx => { ctx.Cancel = true; RequestStop("serviço parado"); stop.Wait(15000); });
// Windows: fechar a janela do servidor (X) também salva todo mundo antes (o Windows dá alguns segundos).
using var sighup = PosixSignalRegistration.Create(PosixSignal.SIGHUP, ctx => { ctx.Cancel = true; windowClosing = true; RequestStop("janela fechada"); stop.Wait(4500); });

// Comandos digitados no console (lidos numa thread; executados na thread do canal, dona do World).
var console = new ConcurrentQueue<string>();
if (!Console.IsInputRedirected)
    new Thread(() => { string? l; while ((l = Console.ReadLine()) != null) console.Enqueue(l.Trim()); }) { IsBackground = true, Name = "Kezor-Console" }.Start();

// Realm e canais (ADR-0010, story realm-e-canais 002): o Realm na thread dele e o canal na sua, com prazo fixo de 33,3 ms
// (ADR-0014: Sleep até 2 ms antes e SpinWait no fim, dt real com teto de 0,1 s). Depois do Tick e da rede, ainda na thread
// do canal: comandos do console, backup, e a cada minuto o p99 do tick (a cada 5 min no log).
using var winTimer = new Kezor.Server.WinTimer();
TickLoop? loop = null;
var sw = Stopwatch.StartNew(); double nextStatus = 300, nextBackup = 60, nextStats = 60;
TickStats? lastMinute = null;
void OnTick(TickLoop l)
{
    loop = l;
    while (console.TryDequeue(out var cmd)) if (cmd.Length > 0) Log(ConsoleCommand(cmd));
    double now = sw.Elapsed.TotalSeconds;
    if (now >= nextBackup) { nextBackup = now + 6 * 3600; game.SaveAll(); Backup(); }   // cópia do banco a cada 6 h
    if (now >= nextStats)
    {
        nextStats = now + 60;
        lastMinute = l.TakeStats();
        if (lastMinute.P99Ms[(int)TickPart.Total] > 25) Log($"AVISO: tick lento no último minuto: {lastMinute.Describe()}");
    }
    if (now >= nextStatus)
    {
        nextStatus = now + 300;
        Log($"{OnlineAll()} jogador(es) online, {ConnectionsAll()} conexão(ões)." + (lastMinute != null ? $" Último minuto: {lastMinute.Describe()}." : "") +
            $" Rede (5 min): {host.TakeTraffic().Describe()}");
    }
}
int OnlineAll() { int n = 0; foreach (var g in games) n += g.OnlineCount; return n; }
int ConnectionsAll() { int n = 0; foreach (var h in nets) n += h.ConnectionCount; return n; }
// Hash de senha em threads próprias (ADR-0012, Login seguro 005): o tick não para quando muita gente entra junto.
var channelList = new System.Collections.Generic.List<Kezor.Core.Server.Realm.RealmChannel>();
for (int i = 0; i < games.Count; i++) channelList.Add(new Kezor.Core.Server.Realm.RealmChannel(games[i], nets[i]) { OnTick = i == 0 ? OnTick : null });
// World da batalha do cerco (ADR-0015, cerco story 007): canal 0, só o mapa 105, sem porta. Os heróis chegam pelo portal do Vale
// de qualquer canal e a conexão continua lá; sábado 21:00 o Realm manda os lados. --siege-world off desliga (sem batalha).
if (siegeWorld)
{
    var so = OptionsFor(GameServer.SiegeWorldId);
    so.Log = t => Log($"[cerco] {t}");
    so.World = new WorldOptions { MapIds = new[] { Kezor.Core.World.MapDefinition.FortressBattleId }, Events = false };
    channelList.Add(new Kezor.Core.Server.Realm.RealmChannel(new GameServer(repo: sharedRepo, options: so)));
}
var realmHost = new Kezor.Core.Server.Realm.RealmHost(channelList, new Kezor.Core.Server.Security.PasswordWorker(options.PasswordIterations), clock) { Log = Log };
int exitCode = 0;
realmHost.RealmCrashed = e => { exitCode = 1; RequestStop("erro no Realm"); };   // ADR-0010: sem o Realm ninguém entra; desliga salvando
try { realmHost.Start(); }
catch (Exception e) { Log($"ERRO: não foi possível abrir a porta {string.Join(", ", ports)}: {e.Message}"); return 1; }
if (ports.Count > 1) Log($"{ports.Count} canais (portas {string.Join(", ", ports)}) no mesmo Realm: contas, guildas, ranking, baú e cerco valem para todos (ADR-0010, ADR-0016).");
Log($"Kezor {Protocol.GameVersion}: servidor \"{name}\" canal {channel} ouvindo na porta {port}" +
    (gm ? " (comandos GM para todos)" : options.GmAccounts.Count > 0 ? " (GM: " + string.Join(", ", options.GmAccounts) + ")" : "") + $". Saves em {data}.");

stopRequested.Wait();
// Desligamento na ordem da Decisão 9 do ADR-0011: param os comandos → cada canal gera o lote de todos → backup → o gravador esvazia.
realmHost.Stop();   // o canal salva todo mundo e manda o que falta; depois o Realm e a rede param (Join de até 5 s cada)
if (writer != null)
{
    Backup();
    var drainFor = windowClosing ? TimeSpan.FromSeconds(3) : TimeSpan.FromSeconds(10);
    Log($"Gravando no banco o que falta ({writer.Pending} lote(s))...");
    if (writer.DrainAndStop(drainFor)) Log("Todos os personagens salvos. Até mais!");
    else { Log($"AVISO: o banco não gravou tudo em {drainFor.TotalSeconds:0} s; o restante ficou em {Path.Combine(data, "pending")} e entra no próximo início."); }
}
else Log("Todos os personagens salvos. Até mais!");
stop.Set();
return exitCode;

string ConsoleCommand(string line)
{
    var sp = line.IndexOf(' ');
    var cmd = (sp < 0 ? line : line.Substring(0, sp)).ToLowerInvariant();
    var rest = sp < 0 ? "" : line.Substring(sp + 1).Trim();
    var words = rest.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    string Word(int i) => i < words.Length ? words[i] : "";
    string After(int i) => i < words.Length ? string.Join(" ", words, i, words.Length - i) : "";
    switch (cmd)
    {
        case "ajuda": case "help": return "Comandos: online | status | salvar | backup | aviso <texto> | info <nome> | expulsar <nome> [motivo] | banir <conta> <dias|perm> [motivo] | desbanir <conta> | resetpass <conta> | silenciar <nome> [minutos] | liberar <nome> | evento | fenda | sair";
        case "online": return game.AdminOnline();
        case "status": { if (loop == null) return "Ainda iniciando."; var st = loop.TakeStats(); lastMinute = st; return $"{OnlineAll()} jogador(es) online, {ConnectionsAll()} conexão(ões). Desde a última medição: {st.Describe()}" + (winTimer.Active ? " (timer do Windows em 1 ms)" : "") + $". Rede: {host.TakeTraffic().Describe()}"; }
        case "salvar": case "save": game.SaveAll(); return "Tudo salvo.";
        case "backup": game.SaveAll(); Backup(); return "Backup feito.";
        case "aviso": case "announce": return rest.Length == 0 ? "Use: aviso <texto>" : game.Announce(rest);
        case "info": return rest.Length == 0 ? "Use: info <nome>" : game.AdminInfo(Word(0));
        case "expulsar": case "kick": return rest.Length == 0 ? "Use: expulsar <nome> [motivo]" : game.AdminKick(Word(0), After(1), "console");
        case "banir": case "ban":
        {
            if (Word(1) == "") return "Use: banir <conta> <dias|perm> [motivo]";
            int days = Word(1).Equals("perm", StringComparison.OrdinalIgnoreCase) ? 0 : int.TryParse(Word(1), out var d) && d > 0 ? d : -1;
            return days < 0 ? "Dias inválidos (use um número ou perm)" : game.AdminBan(Word(0), days, After(2), "console");
        }
        case "resetpass":
        {
            if (rest.Length == 0) return "Use: resetpass <conta>";
            var r = game.AdminResetPassword(Word(0), "console", out var temp);
            // a senha temporária só aparece na tela, nunca no arquivo de registro (ADR-0012)
            if (r.StartsWith("OK")) Console.WriteLine($"  Senha temporária de {Word(0)}: {temp}  (passe para o jogador; ele troca com PASS <temporária> <nova>)");
            return r;
        }
        case "desbanir": case "unban": return rest.Length == 0 ? "Use: desbanir <conta>" : game.AdminUnban(Word(0), "console");
        case "silenciar": case "mute": return rest.Length == 0 ? "Use: silenciar <nome> [minutos]" : game.AdminMute(Word(0), int.TryParse(Word(1), out var m) ? m : 30, "console");
        case "liberar": case "unmute": return rest.Length == 0 ? "Use: liberar <nome>" : game.AdminUnmute(Word(0), "console");
        case "evento": return game.StartInvasionNow();
        case "fenda": if (game.RiftActive) return "A fenda já está aberta."; game.StartRift(); return "Fenda aberta na Escarpa.";
        case "sair": case "exit": case "quit": RequestStop("console"); return "Saindo...";
        default: return "Comando desconhecido. Digite ajuda.";
    }
}

/// <summary>Resposta do gravador no servidor dedicado: o canal não espera o resultado; só a falha vai para o log.</summary>
sealed class LogSink : IPersistenceReplySink
{
    private readonly Action<string> _log;
    public LogSink(Action<string> log) { _log = log; }
    public void Deliver(int channel, SaveResult result) { if (!result.Ok) _log($"AVISO: falha ao gravar {result.Owner}: {result.Error}"); }
    public void Deliver(int channel, LoadResult result) { }
}
