#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Items;
using Kezor.Core.Server;
using Kezor.Core.World;

// Simulação dos eventos no próprio processo (design/gdd/event-vigil.md, event-arena.md). Uso:
//   dotnet run -c Release --project Build/Sim -- vigil [--heroes 12] [--level 170] [--gear 4|5] [--skills]
//   dotnet run -c Release --project Build/Sim -- arena [--fighters 60] [--level 200]
//   dotnet run -c Release --project Build/Sim -- boss [--heroes 5] [--skills]   (os 5 chefes do roteiro, grupo do nível de cada um)
//   dotnet run -c Release --project Build/Sim -- novato [--minutes 90] [--exp 10]   (primeira hora: herói novo de cada classe até o nível 20)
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

if (mode == "novato")
{   // Primeira hora (design/gdd/first-hour-guide.md): herói novo com o kit inicial, sem pegar drops. Caça o monstro mais forte do
    // Vale que não passa do nível dele (+1), distribui os pontos a cada nível, usa a skill de dano e bebe poção (Q) abaixo de 40%
    // da vida enquanto tiver. Sem poção, espera a vida voltar (conta como tempo parado). Teleporta para perto do monstro: o tempo
    // de caminhada não entra, então o resultado é o tempo mínimo.
    double limit = double.Parse(Arg("--minutes", "90")) * 60;
    float rate = float.Parse(Arg("--exp", "1"), System.Globalization.CultureInfo.InvariantCulture);
    bool pack = Array.IndexOf(args, "--pack") >= 0, noBooks = Array.IndexOf(args, "--no-books") >= 0;   // --no-books: não compra livros
    Console.WriteLine($"Primeira hora, taxa {rate}×{(pack ? ", no meio do grupo" : ", puxando um por vez")}:");
    foreach (var code in Arg("--classes", "GUA,ARC,PAT,LAM,COM,INV,PUN").Split(','))
    {
        var gs = new GameServer(new SystemRandom(7), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999, ExperienceRate = rate });
        gs.Handle(1, $"CREATE Novo {code}");
        var c = gs.GetCharacter(1)!;
        var marks = new Dictionary<int, double>();
        double t = 0, idle = 0; int deaths = 0, potions = 0, target = 0, lastLevel = c.Level;
        void Spend() { if (c.FreePoints > 0) { gs.Handle(1, "ADD VIT 1"); GameServer.SpendKitPoints(c, 0); } }   // ADD pela tela (C, +)
        int bought = 0, equipped = 0, kills = 0;
        int Score(Item it) => it.Def.IsWeapon ? it.MaxDamage + it.MagicPowerPercent : it.Defense;
        void Loot()
        {   // pega o que caiu perto (só o que é dele ou livre) e veste o que for melhor, como um jogador
            foreach (var g in gs.GroundItems.Values.Where(g => g.MapId == c.MapId && (g.OwnerId == 0 || g.OwnerId == c.Id)
                         && (g.X - c.X) * (g.X - c.X) + (g.Z - c.Z) * (g.Z - c.Z) < 100).ToList())
            {
                c.X = g.X; c.Z = g.Z;
                if (!gs.Handle(1, $"PICK {g.Id}").StartsWith("OK")) continue;
                for (int i = 0; i < 6 && gs.GroundItems.ContainsKey(g.Id); i++) { Step(gs); t += Dt; }
            }
            foreach (var (slot, it) in c.Inventory.Items().ToList())
            {
                if (it.Def.Slot == EquipSlot.None || it.Def.IsWings || !c.CanEquip(it, out _)) continue;
                var eqSlot = it.Def.Slot;
                c.Equipment.TryGetValue(eqSlot, out var cur);
                if (cur != null && Score(cur) >= Score(it)) continue;
                if (cur != null && it.Def.IsWeapon != cur.Def.IsWeapon) continue;
                if (gs.Handle(1, $"EQUIP {slot}").StartsWith("OK")) equipped++;
            }
        }
        int books = 0; double nextSummon = 0;
        void Books()
        {   // compra e lê os livros de skill da classe que a loja vende, quando cumpre os requisitos e o livro custa até metade do ouro
            float hx = c.X, hz = c.Z; var town = gs.Maps[1]; c.X = town.RespawnX; c.Z = town.RespawnZ;
            if (c.Inventory.FreeSlots < 8)   // mochila quase cheia: vende o equipamento que não usa, como um jogador
                foreach (var (slot, it) in c.Inventory.Items().Where(x => x.item.Def.Slot != EquipSlot.None).ToList())
                    gs.Handle(1, $"SELL {slot} SIM");
            // passo 6 do guia sem item da classe: compra as Luvas de Couro, como o texto do passo sugere
            if (c.Guide.Current?.Signal == GuideSignal.Equipped && !c.Equipment.ContainsKey(EquipSlot.Gloves)
                && gs.Handle(1, $"BUY {ItemDatabase.LeatherGloves.Id} 1").StartsWith("OK"))
            {
                var gl = c.Inventory.Items().First(x => x.item.Def == ItemDatabase.LeatherGloves).slot;
                if (gs.Handle(1, $"EQUIP {gl}").StartsWith("OK")) equipped++;
            }
            foreach (var d in ItemDatabase.All.Where(d => d.IsSkillBook && d.ShopPrice > 0 && (d.AllowedClasses & ClassDefinition.MaskOf(c.Class)) != 0))
            {
                var sk = Kezor.Core.Combat.SkillCatalog.Find(d.TeachesSkill);
                if (sk == null || c.HasSkill(sk) || c.CanLearn(sk) != "" || d.ShopPrice * 2 > c.Gold) continue;
                var br = gs.Handle(1, $"BUY {d.Id} 1"); if (!br.StartsWith("OK")) { if (Environment.GetEnvironmentVariable("DBG") == "1") Console.WriteLine($"  {d.Name}: {br}"); continue; }
                var slot = c.Inventory.Items().FirstOrDefault(x => x.item.Def == d).slot;
                if (gs.Handle(1, $"USE {slot}").StartsWith("OK")) { books++; t += 30; }   // ida e volta à vila
            }
            c.X = hx; c.Z = hz;
        }
        Spend();
        if (!noBooks) Books();
        while (t < limit && c.Level < 20)
        {
            if (c.IsDead || c.MapId != 1) { deaths++; gs.Handle(1, "RESPAWN"); for (int i = 0; i < 300; i++) Step(gs); t += 10; target = 0; continue; }
            if (c.Level != lastLevel) { lastLevel = c.Level; Spend(); marks[c.Level] = t; if (!noBooks) Books(); if (Environment.GetEnvironmentVariable("DBG") == "1") Console.WriteLine($"  {code} {c.Level}: ENE {c.Stats.Energy} ouro {c.Gold} livros {books}"); }
            var skill = Kezor.Core.Combat.SkillCatalog.ForClass(c.Class)
                .Where(k => k.NeedsTarget && c.HasSkill(k) && k.MissingRequirement(c.Level, c.Stats) == "" && k.ManaCost <= c.Mp)
                .OrderByDescending(k => k.DamagePercent + k.FlatDamage).FirstOrDefault();
            if (target != 0 && (!gs.Monsters.TryGetValue(target, out var tm) || tm.IsDead)) { target = 0; kills++; Loot(); }
            if (target == 0)
            {
                var live = gs.Monsters.Values.Where(m => m.MapId == 1 && !m.IsDead).ToList();
                float reach = Math.Clamp(ClassDefinition.Get(c.Class).BasicRange - 0.5f, 1.5f, 6f);   // magos e arqueiros atacam de longe
                // Puxa um por vez, como um jogador: entre os do nível mais alto que ele caça, o que tem menos vizinhos por perto, e
                // chega pelo lado de fora do grupo (oposto ao centro dos vizinhos). Com --pack, para no meio do grupo (modo antigo).
                int Crowd(Monster m) => live.Count(o => o != m && MathK.Dist(o.X, o.Z, m.X, m.Z) < o.Def.AggroRange + reach);
                var prey = live.Where(m => !m.Def.Boss && m.OwnerId == 0 && m.Level <= c.Level + 1)
                    .OrderByDescending(m => m.Level).ThenBy(m => pack ? 0 : Crowd(m))
                    .ThenBy(m => (m.X - c.X) * (m.X - c.X) + (m.Z - c.Z) * (m.Z - c.Z)).FirstOrDefault();
                if (prey == null) { Step(gs); t += Dt; continue; }
                float dx = 1, dz = 0;
                var near = live.Where(o => o != prey && MathK.Dist(o.X, o.Z, prey.X, prey.Z) < 15).ToList();
                if (!pack && near.Count > 0)
                {
                    dx = prey.X - near.Average(o => o.X); dz = prey.Z - near.Average(o => o.Z);
                    float len = MathF.Sqrt(dx * dx + dz * dz);
                    if (len < 0.01f) { dx = 1; dz = 0; } else { dx /= len; dz /= len; }
                }
                c.X = prey.X + dx * reach; c.Z = prey.Z + dz * reach;
                if (gs.Handle(1, "ATTACK " + prey.Id).StartsWith("OK")) target = prey.Id;
            }
            if (c.Hp < c.MaxHp * 2 / 5)
            {
                if (gs.Handle(1, "USEQ 0").StartsWith("OK")) potions++;
                else
                {   // sem poção: volta à vila, compra poções com a Mercadora (se tiver ouro) e espera a vida voltar
                    var town = gs.Maps[1]; c.X = town.RespawnX; c.Z = town.RespawnZ; target = 0;
                    int q = (int)Math.Min(30, c.Gold / Math.Max(1, ItemDatabase.HealthPotion.ShopPrice + 1));
                    if (q > 0 && gs.Handle(1, $"BUY {ItemDatabase.HealthPotion.Id} {q}").StartsWith("OK")) { bought += q; c.QuickSlots[0] = ItemDatabase.HealthPotion.Id; t += 20; }
                    while (c.Hp < c.MaxHp * 9 / 10 && !c.IsDead) { Step(gs); t += Dt; idle += Dt; }
                    continue;
                }
            }
            // Invocadora: mantém os ecos (a invocação mais forte que já tem), como no Ritmo
            var summon = Kezor.Core.Combat.SkillCatalog.ForClass(c.Class)
                .Where(k => k.Kind == Kezor.Core.Combat.SkillKind.Summon && c.HasSkill(k) && k.MissingRequirement(c.Level, c.Stats) == "" && k.ManaCost <= c.Mp)
                .OrderByDescending(k => k.ReqEnergy).FirstOrDefault();
            if (summon != null && target != 0 && t >= nextSummon && gs.Monsters.Values.Count(m => m.OwnerId == c.Id && !m.IsDead) < summon.MaxSummons
                && gs.Handle(1, $"SKILL {summon.Id} {target}").StartsWith("OK")) nextSummon = t + summon.Cooldown;
            if (skill != null && target != 0) gs.Handle(1, $"SKILL {skill.Id} {target}");
            for (int i = 0; i < 3; i++) Step(gs);
            t += 3 * Dt;
        }
        if (c.Level != lastLevel) marks[c.Level] = t;
        if (Environment.GetEnvironmentVariable("DBG") == "2")
        {
            Console.WriteLine($"  {code} veste: {string.Join(", ", c.Equipment.Select(e => $"{e.Key}={e.Value.Def.Name}"))}");
            foreach (var (slot, it) in c.Inventory.Items().Where(x => x.item.Def.Slot != EquipSlot.None))
                Console.WriteLine($"  {code} mochila: {it.Def.Name} ({it.Def.Slot}) {(c.CanEquip(it, out var why) ? "pode" : why)}");
        }
        string Mark(int lv) => marks.TryGetValue(lv, out var m) ? $"{m / 60:0} min" : "—";
        Console.WriteLine($"{code}: nível {c.Level} em {t / 60:0} min (nível 6: {Mark(6)}, 12: {Mark(12)}, 20: {Mark(20)}); passo do guia {c.Guide.Number}/10, " +
                          $"{books} livros, {kills} abates ({kills / Math.Max(1, (t - idle) / 60):0.0}/min caçando), {deaths} mortes, {potions} poções ({bought} compradas), {equipped} itens vestidos, {idle / 60:0.0} min esperando a vida, ouro {c.Gold:N0}");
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
