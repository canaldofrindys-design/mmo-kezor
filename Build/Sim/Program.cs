#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Kezor.Core;
using Kezor.Core.Server;
using Kezor.Core.World;

// Simulação dos eventos no próprio processo (design/gdd/event-vigil.md, event-arena.md). Uso:
//   dotnet run -c Release --project Build/Sim -- vigil [--heroes 12] [--level 170] [--gear 4|5] [--skills]
//   dotnet run -c Release --project Build/Sim -- arena [--fighters 60] [--level 200]
//   dotnet run -c Release --project Build/Sim -- boss [--heroes 5] [--skills]   (os 5 chefes do roteiro, grupo do nível de cada um)
// Os heróis são bots simples: na Vigília cada um guarda um portão (um terço em cada) e ataca o monstro mais perto do seu posto
// ou o Devorador quando ele aparece; na Arena cada um ataca o lutador de pé mais perto. Só golpe básico, vida cheia a cada
// 0,5 s (mede o dano e o tempo do grupo, não a sobrevivência). Mede também o tempo de tick do servidor (30 Hz).

string Arg(string flag, string def) { int i = Array.IndexOf(args, flag); return i >= 0 && i + 1 < args.Length ? args[i + 1] : def; }
string mode = args.Length > 0 ? args[0].ToLowerInvariant() : "vigil";
const float Dt = 1f / 30f;

GameServer NewServer() => new GameServer(new SystemRandom(7), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999 });

List<double> tickMs = new List<double>();
void Step(GameServer gs)
{
    long t0 = Stopwatch.GetTimestamp();
    gs.Tick(Dt);
    tickMs.Add((Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency);
    foreach (var id in gs.SessionIds.ToList()) gs.DrainOutbox(id);
}
string TickReport()
{
    var v = tickMs.OrderBy(x => x).ToList();
    double late = tickMs.Count > 60 ? tickMs.Skip(60).Max() : 0;
    return v.Count == 0 ? "" : $"tick médio {v.Average():0.00} ms, p99 {v[(int)(v.Count * 0.99)]:0.00} ms, máx {v[^1]:0.00} ms (máx depois dos 2 s iniciais {late:0.00} ms)";
}

// Herói equipado como um jogador da faixa: arma e escudo do roteiro, conjunto do Soberano e asas, tudo refinado.
void Gear(GameServer gs, int s, int level, int tier)
{
    gs.Handle(s, $"GM LEVEL {level}");
    int points = (level - 1) * 5;
    gs.Handle(s, $"ADD VIT {points * 35 / 100}");
    gs.Handle(s, $"ADD STR {points * 63 / 100}");
    var (weapon, shield, wings, refine) = tier >= 6 ? (91, 124, 303, 11) : tier >= 5 ? (84, 123, 303, 9) : (77, 122, 302, 7);
    foreach (var id in new[] { weapon, shield, 720, 721, 722, 723, 724, wings }) gs.Handle(s, $"GM ITEM {id} {refine}");
    for (int slot = 0; slot < 120; slot++) gs.Handle(s, $"EQUIP {slot}");
}

if (mode == "boss")
{   // chefe do roteiro: N heróis do nível da faixa batem até ele cair (vida cheia a cada 0,5 s; mede o tempo do grupo)
    int n = int.Parse(Arg("--heroes", "5"));
    bool skills = Array.IndexOf(args, "--skills") >= 0;   // Estocada Mortal (skill 34) em vez do golpe básico
    var bosses = new[] { (55, "CATACUMBAS"), (56, "PICO"), (57, "DUNAS"), (58, "LUGUBRE"), (59, "CIDADELA") };
    foreach (var (id, warp) in bosses)
    {
        var def = MonsterCatalog.Get(id)!;
        int level = Math.Min(400, def.Level + 2), tier = def.Level >= 300 ? 6 : def.Level >= 210 ? 5 : 4;
        var gs = NewServer(); tickMs.Clear();
        for (int i = 1; i <= n; i++) { gs.Handle(i, $"CREATE Bs{i:D3} GUA"); Gear(gs, i, level, tier); gs.Handle(i, "GM GOLD 99999999"); gs.Handle(i, "GM SKILLS"); gs.Handle(i, $"WARP {warp}"); }
        var boss = gs.Monsters.Values.First(m => m.Def.Id == id);
        var cs = Enumerable.Range(1, n).Select(i => gs.GetCharacter(i)!).ToList();
        for (int i = 0; i < n; i++) { double a = 2 * Math.PI * i / n; cs[i].X = boss.X + (float)Math.Cos(a) * 2.5f; cs[i].Z = boss.Z + (float)Math.Sin(a) * 2.5f; }
        int ticks = 0, deaths = 0;
        while (!boss.IsDead && ticks < 30 * 900)
        {
            if (ticks % 15 == 0)
                for (int i = 0; i < n; i++)
                {
                    if (cs[i].IsDead || cs[i].MapId != boss.MapId) { deaths++; continue; }
                    cs[i].Hp = cs[i].MaxHp; cs[i].Mp = cs[i].MaxMp; cs[i].Vigor = cs[i].MaxVigor;
                    if (!skills || !gs.Handle(i + 1, $"SKILL 34 {boss.Id}").StartsWith("OK")) gs.Handle(i + 1, $"ATTACK {boss.Id}");
                }
            Step(gs); ticks++;
        }
        Console.WriteLine($"{def.Name} ({def.Level}, {def.Hp:N0} de vida): {n} heróis nível {level} (armas tier {tier}) " +
                          (boss.IsDead ? $"derrubam em {ticks / 30.0:0} s" : $"não derrubam em 900 s (vida {boss.Hp:N0})") + (deaths > 0 ? $", {deaths} quedas" : "") + $"; {TickReport()}");
    }
    return;
}

if (mode == "arena")
{
    int n = int.Parse(Arg("--fighters", "60")), level = int.Parse(Arg("--level", "200"));
    var gs = NewServer();
    for (int i = 1; i <= n; i++) { gs.Handle(i, $"CREATE Ar{i:D3} GUA"); Gear(gs, i, level, 4); }
    gs.Handle(1, "GM ARENA");
    for (int i = 1; i <= n; i++) gs.Handle(i, "WARP ARENA");
    gs.Handle(1, "GM ARENA");
    var cs = Enumerable.Range(1, n).Select(i => gs.GetCharacter(i)!).ToList();
    int ticks = 0;
    while (gs.ArenaActive && ticks < 30 * 60 * 10)
    {
        if (ticks % 15 == 0)
            for (int i = 0; i < n; i++)
            {
                var me = cs[i];
                if (gs.ArenaScore(me.Id) is not { Alive: true }) continue;
                var t = cs.Where(o => o != me && gs.ArenaScore(o.Id) is { Alive: true }).OrderBy(o => MathK.Dist(o.X, o.Z, me.X, me.Z)).FirstOrDefault();
                if (t != null) gs.Handle(i + 1, $"ATTACK {t.Id}");
            }
        Step(gs); ticks++;
    }
    var top = cs.OrderByDescending(c => gs.ArenaScore(c.Id)?.Points ?? 0).Take(3).Select(c => $"{c.Name} {gs.ArenaScore(c.Id)?.Points}");
    Console.WriteLine($"Arena, {n} lutadores nível {level}: {ticks / 30.0:0} s de jogo; pódio {string.Join(", ", top)}; {TickReport()}");
    return;
}

{
    int n = int.Parse(Arg("--heroes", "12")), level = int.Parse(Arg("--level", "170")), tier = int.Parse(Arg("--gear", level >= 220 ? "5" : "4"));
    bool skills = Array.IndexOf(args, "--skills") >= 0;
    var gs = NewServer();
    for (int i = 1; i <= n; i++) { gs.Handle(i, $"CREATE Vg{i:D3} GUA"); Gear(gs, i, level, tier); gs.Handle(i, "GM SKILLS"); }
    gs.Handle(1, "GM VIGIL");
    for (int i = 1; i <= n; i++) gs.Handle(i, "WARP VIGILIA");
    var cs = Enumerable.Range(1, n).Select(i => gs.GetCharacter(i)!).ToList();
    var posts = new (float x, float z)[] { (40, 54), (54, 40), (40, 26) };   // dentro dos portões norte, leste e sul
    int ticks = 0, bossAt = -1;
    while (ticks < 30 * (GameServer.VigilDuration + 60))
    {
        if (ticks % 15 == 0)
        {
            var mons = gs.Monsters.Values.Where(m => m.MapId == MapDefinition.VigilId && !m.IsDead).ToList();
            var boss = mons.FirstOrDefault(m => m.Def.Id == MonsterCatalog.EmberDevourer.Id);
            if (boss != null && bossAt < 0) bossAt = ticks;
            for (int i = 0; i < n; i++)
            {
                cs[i].Hp = cs[i].MaxHp;
                if (skills) { cs[i].Mp = cs[i].MaxMp; cs[i].Vigor = cs[i].MaxVigor; }
                var post = posts[i % 3];
                var t = boss ?? mons.Where(m => MathK.Dist(m.X, m.Z, post.x, post.z) < 14).OrderBy(m => MathK.Dist(m.X, m.Z, cs[i].X, cs[i].Z)).FirstOrDefault();
                // com --skills: Estocada Mortal (34) no Devorador, Ciclone de Aço (2, em área) nas ondas
                if (t != null && (!skills || !gs.Handle(i + 1, $"SKILL {(t == boss ? 34 : 2)} {t.Id}").StartsWith("OK"))) gs.Handle(i + 1, $"ATTACK {t.Id}");
                else if (MathK.Dist(cs[i].X, cs[i].Z, post.x, post.z) > 3) gs.Handle(i + 1, $"MOVE {Protocol.F(post.x)} {Protocol.F(post.z)}");
            }
        }
        Step(gs); ticks++;
        if (!gs.VigilActive && ticks > 30) break;
    }
    bool won = gs.VigilFlame > 0 && ticks / 30.0 < GameServer.VigilDuration;
    Console.WriteLine($"Vigília, {n} heróis nível {level} (armas tier {tier}{(skills ? ", skills" : "")}): {(won ? "vitória" : "derrota")} em {ticks / 30.0:0} s, chama {gs.VigilFlame}, " +
                      $"Devorador apareceu aos {(bossAt < 0 ? "-" : (bossAt / 30).ToString())} s; {TickReport()}");
}
