#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Kezor.Bots;
using Kezor.Core.Server;

// Bots de carga (épico soak-100-bots, story 001). Uso:
//   Kezor.Bots [--host 127.0.0.1] [--port 55901] [--count 100] [--scenario praca|combate|bau|troca|loja] [--seconds 120] [--pins <pin>[,<pin>]]
//              [--prefix bot] [--ramp 20]
// Cria as contas botNNNN na primeira vez (senha "bot" + conta) e depois só entra. Imprime a cada 10 s e no fim: quantos estão
// no mundo, quantos caíram (e por quê), banda recebida por cliente (média e p99, @S e @EV separados) e o PING (p50, p99, máx).
// Mede o desenho atual do servidor; o soak de verdade (story 003) roda depois do snapshot novo e dos 2 canais.

string Arg(string flag, string def) { int i = Array.IndexOf(args, flag); return i >= 0 && i + 1 < args.Length ? args[i + 1] : def; }
string host = Arg("--host", "127.0.0.1");
int port = int.Parse(Arg("--port", Protocol.DefaultPort.ToString()));
int count = int.Parse(Arg("--count", "100"));
int seconds = int.Parse(Arg("--seconds", "120"));
int rampPerSecond = Math.Max(1, int.Parse(Arg("--ramp", "20")));
string prefix = Arg("--prefix", "bot").ToLowerInvariant();
var scenarioArg = Arg("--scenario", "praca").ToLowerInvariant();
var scenario = scenarioArg switch { "combate" => Scenario.Combate, "bau" => Scenario.Bau, "troca" => Scenario.Troca, "loja" => Scenario.Loja, _ => Scenario.Praca };
var pinsArg = Arg("--pins", "");
string[]? pins = pinsArg.Length > 0 ? pinsArg.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) : null;

Console.WriteLine($"Kezor.Bots {Protocol.GameVersion}: {count} bots, cenário {scenario}, {seconds} s, {host}:{port}{(pins != null ? " (TLS)" : "")}");
var bots = new List<Bot>();
var sw = Stopwatch.StartNew();
double measureFrom = -1;
double nextReport = 10;
while (sw.Elapsed.TotalSeconds < seconds + 60)   // até 60 s para todos entrarem, depois a janela medida
{
    double now = sw.Elapsed.TotalSeconds;
    while (bots.Count < count && bots.Count < (int)(now * rampPerSecond) + 1)
        bots.Add(new Bot(bots.Count + 1, prefix, host, port, pins, scenario, seed: 1000 + bots.Count));
    foreach (var b in bots) b.Update(now);
    int inWorld = bots.Count(b => b.InWorld);
    if (measureFrom < 0 && bots.Count == count && (inWorld == count || now > 60))
    {
        measureFrom = now;
        foreach (var b in bots) { b.PingMs.Clear(); b.BytesSnapshot = 0; b.BytesEvents = 0; b.BytesOther = 0; }
        Console.WriteLine($"[{now:0}s] {inWorld} no mundo; medindo {seconds} s");
    }
    if (measureFrom >= 0 && now - measureFrom >= seconds) break;
    if (now >= nextReport) { nextReport += 10; Console.WriteLine($"[{now:0}s] {inWorld}/{bots.Count} no mundo, {bots.Count(b => b.Failed)} caídos{(scenario == Scenario.Troca ? $", {bots.Sum(b => b.TradesDone)} trocas" : scenario == Scenario.Loja ? $", {bots.Sum(b => b.ShopBuys)} compras" : "")}"); }
    Thread.Sleep(10);
}

double window = measureFrom >= 0 ? sw.Elapsed.TotalSeconds - measureFrom : sw.Elapsed.TotalSeconds;
static double Pct(List<double> v, double q) { if (v.Count == 0) return 0; v.Sort(); return v[Math.Min(v.Count - 1, Math.Max(0, (int)Math.Ceiling(q * v.Count) - 1))]; }
var alive = bots.Where(b => b.InWorld).ToList();
var kbps = alive.Select(b => b.TotalBytes / 1024.0 / window).ToList();
var pings = bots.SelectMany(b => b.PingMs).ToList();
Console.WriteLine();
Console.WriteLine($"Resultado ({scenario}, {window:0} s medidos): {alive.Count}/{count} no mundo, {bots.Count(b => b.Failed)} caídos");
if (alive.Count > 0)
{
    Console.WriteLine($"  banda por cliente: média {kbps.Average():0.0} KB/s, p99 {Pct(kbps, 0.99):0.0} KB/s, máx {kbps.Max():0.0} KB/s (meta ≤ 32 KB/s de média)");
    Console.WriteLine($"  @S {alive.Average(b => b.BytesSnapshot) / 1024.0 / window:0.0} KB/s · @EV {alive.Average(b => b.BytesEvents) / 1024.0 / window:0.0} KB/s · resto {alive.Average(b => b.BytesOther) / 1024.0 / window:0.0} KB/s (média por cliente)");
}
if (scenario == Scenario.Loja) Console.WriteLine($"  compras na loja de jogador: {bots.Sum(b => b.ShopBuys)}");
if (scenario == Scenario.Troca) Console.WriteLine($"  trocas concluídas: {bots.Sum(b => b.TradesDone)} (contadas por quem confirmou por último)");
Console.WriteLine($"  servidor ocupado no login (worker de senha): {bots.Sum(b => b.BusyRetries)} nova(s) tentativa(s) em {bots.Count(b => b.BusyRetries > 0)} bot(s)");
Console.WriteLine($"  @S fora de sincronia: {bots.Sum(b => b.UnknownIds)} id(s) desconhecido(s) em {bots.Count} clientes (esperado 0)");
Console.WriteLine($"  PING: p50 {Pct(pings, 0.5):0.0} ms, p99 {Pct(pings, 0.99):0.0} ms, máx {(pings.Count > 0 ? pings.Max() : 0):0.0} ms ({pings.Count} medidas)");
foreach (var g in bots.Where(b => b.Failed).GroupBy(b => b.Failure).OrderByDescending(g => g.Count()).Take(5))
    Console.WriteLine($"  caídos: {g.Count()} × {g.Key}");
foreach (var b in bots) b.Dispose();
return bots.Count(b => b.Failed) == 0 ? 0 : 1;
