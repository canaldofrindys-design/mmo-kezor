// Ritmo de abates por faixa (design/balance/ritmo-de-abates.md). Um herói sozinho num GameServer de verdade, sem rede:
// pontos distribuídos (física 55% FOR, 25% AGI; arqueiro 55% AGI, 25% FOR; Lâmina 40% FOR, 35% ENE; mágica até 30 de FOR para o cajado, 55% ENE, 20% AGI; resto VIT), o melhor equipamento que a classe e os
// atributos aceitam em cada slot, entre os que caem até o nível + 10 (DropLevel), (refino REFINE, padrão +0; asas e joias sem refino), todas as skills, e a skill de alvo mais forte
// em cada monstro. Caça o comum de nível mais alto que não passe do nível + 5 (a regra de horas-por-faixa.md). Poções sem limite e
// sem custo de tempo, então o número é um teto do que o herói consegue sozinho com esse equipamento.
// Uso: dotnet run -c Release -- <GUA|ARC|PAT|LAM|COM|INV|PUN> <minutos> <skill|basico> [níveis separados por vírgula]
using System; using System.Linq; using System.Collections.Generic; using Kezor.Core; using Kezor.Core.Server; using Kezor.Core.Items; using Kezor.Core.Characters;

int refine = int.Parse(Environment.GetEnvironmentVariable("REFINE") ?? "0");
int offset = int.Parse(Environment.GetEnvironmentVariable("OFFSET") ?? "5");   // caça o comum de nível mais alto até nível + OFFSET
string cls = args.Length > 0 ? args[0] : "GUA";
int minutes = args.Length > 1 ? int.Parse(args[1]) : 10;
bool useSkill = args.Length <= 2 || args[2] == "skill";
int[] levels = args.Length > 3 ? args[3].Split(',').Select(int.Parse).ToArray() : new[] { 15, 35, 60, 100, 140, 180, 225, 275, 350 };
var levelProp = typeof(Item).GetProperty("Level")!;   // o refino só muda pela Forja; aqui a medição põe direto

foreach (var L in levels)
{
    var gs = new GameServer(new SystemRandom(L), options: new ServerOptions { AllowGm = true, EventFirstDelay = 999999, AutosaveSeconds = 0 });
    gs.Handle(1, $"CREATE Teste {cls}");
    gs.Handle(1, $"GM LEVEL {L}");
    gs.Handle(1, "GM SKILLS");
    var c = gs.GetCharacter(1)!;
    bool magic = c.Class == CharacterClass.Arcanist || c.Class == CharacterClass.Invoker;
    GameServer.SpendKitPoints(c, refine);   // a mesma distribuição do GM KIT

    c.Equipment.Clear();   // tira o equipamento inicial
    foreach (var def in ItemDatabase.All.Where(d => d.Slot != EquipSlot.None && d.Slot != EquipSlot.Mount && d.Slot != EquipSlot.Pet && d.DropLevel <= L + 10)
                 .OrderBy(d => d.Slot == EquipSlot.RightHand ? 0 : 1).ThenByDescending(d => d.DropLevel).ThenByDescending(d => d.MaxDamage + d.MagicPowerPercent + d.Defense + d.ReqLevel))
    {
        var slotWanted = def.Slot == EquipSlot.Ring1 && c.Equipment.ContainsKey(EquipSlot.Ring1) ? EquipSlot.Ring2 : def.Slot;
        if (c.Equipment.ContainsKey(slotWanted)) continue;
        var it = new Item(def);
        if (refine > 0 && def.Slot is not (EquipSlot.Wings or EquipSlot.Amulet or EquipSlot.Ring1 or EquipSlot.Ring2)) levelProp.SetValue(it, refine);
        if (!c.CanEquip(it, out _) || !c.Inventory.TryAdd(it, out var slot)) continue;
        if (!c.Equip(slot, out _)) c.Inventory.Remove(slot);
    }
    c.Hp = c.MaxHp; c.Mp = c.MaxMp;

    if (Environment.GetEnvironmentVariable("DUMP") == "1")
    {
        var cs = c.GetCombatStats();
        Console.WriteLine($"  herói {cls} {L}: vida {c.MaxHp}, dano {cs.MinDamage}-{cs.MaxDamage}, magia {cs.MinMagic}-{cs.MaxMagic}, defesa {cs.Defense}, taxa ataque {cs.AttackRate}, taxa defesa {cs.DefenseRate}, redução {cs.DamageReductionPercent}%, bônus {cs.DamageBonusPercent}%");
        Console.WriteLine("  equipamento: " + string.Join(", ", c.Equipment.Select(e => $"{e.Key}:{e.Value.Def.Name}(nv {e.Value.Def.DropLevel}, def {e.Value.Def.Defense})")));
    }
    var commons = gs.Monsters.Values.Where(m => !m.Def.Boss && !gs.Maps[m.MapId].EventOnly && m.Level <= L + offset).ToList();
    int M = commons.Max(m => m.Level);
    int map = commons.First(m => m.Level == M).MapId;
    void Place() { var m0 = gs.Monsters.Values.Where(m => m.MapId == map && m.Level == M && !m.IsDead).OrderBy(m => m.Id).First(); c.MapId = map; c.X = m0.X + 3; c.Z = m0.Z; }
    Place();
    var skill = useSkill ? Kezor.Core.Combat.SkillCatalog.ForClass(c.Class)
        .Where(s => s.NeedsTarget && c.HasSkill(s) && s.MissingRequirement(c.Level, c.Stats) == "")
        .OrderByDescending(s => s.DamagePercent + s.FlatDamage).FirstOrDefault() : null;

    // Invocador: mantém os ecos (as skills de invocação, a mais forte primeiro) como um jogador faria
    var summons = useSkill ? Kezor.Core.Combat.SkillCatalog.ForClass(c.Class)
        .Where(s => s.Kind == Kezor.Core.Combat.SkillKind.Summon && c.HasSkill(s) && s.MissingRequirement(c.Level, c.Stats) == "")
        .OrderByDescending(s => s.ReqEnergy).ToList() : new List<Kezor.Core.Combat.SkillDefinition>();
    double nextSummon = 0;
    // buffs próprios (Casca do Bosque, Fúria etc.): renovados quando acabam, como um jogador faria
    var buffs = useSkill ? Kezor.Core.Combat.SkillCatalog.ForClass(c.Class)
        .Where(s => s.Kind == Kezor.Core.Combat.SkillKind.SelfBuff && c.HasSkill(s) && s.MissingRequirement(c.Level, c.Stats) == "").ToList()
        : new List<Kezor.Core.Combat.SkillDefinition>();
    var buffUntil = buffs.ToDictionary(b => b.Id, _ => 0.0);
    int kills = 0, deaths = 0, target = 0;
    var dead = new HashSet<int>();
    for (double t = 0; t < minutes * 60;)
    {
        if (c.IsDead || c.MapId != map)   // morreu (o servidor pode já ter mandado de volta à vila): 10 s perdidos e volta ao lugar
        { deaths++; gs.Tick(10f); t += 10; if (c.IsDead) gs.Handle(1, "RESPAWN"); c.Hp = c.MaxHp; c.Mp = c.MaxMp; Place(); target = 0; continue; }
        foreach (var m in gs.Monsters.Values)   // conta toda morte do monstro caçado (a skill de área derruba mais de um)
            if (m.MapId == map && m.Level == M) { if (m.IsDead) { if (dead.Add(m.Id)) kills++; } else dead.Remove(m.Id); }
        if (target != 0 && (!gs.Monsters.TryGetValue(target, out var tm) || tm.IsDead)) target = 0;
        if (target == 0)
        {
            var n = gs.Monsters.Values.Where(m => m.MapId == map && m.Level == M && !m.IsDead)
                .OrderBy(m => (m.X - c.X) * (m.X - c.X) + (m.Z - c.Z) * (m.Z - c.Z)).FirstOrDefault();
            if (n != null && gs.Handle(1, "ATTACK " + n.Id).StartsWith("OK")) target = n.Id;
        }
        foreach (var b in buffs)
            if (t >= buffUntil[b.Id] && gs.Handle(1, $"SKILL {b.Id} 0").StartsWith("OK")) buffUntil[b.Id] = t + Math.Max(b.Duration - 1, 1);
        if (summons.Count > 0 && t >= nextSummon)
        {
            int mine = gs.Monsters.Values.Count(m => m.OwnerId == c.Id && !m.IsDead);
            if (mine < summons[0].MaxSummons && gs.Handle(1, $"SKILL {summons[0].Id} {target}").StartsWith("OK")) nextSummon = t + summons[0].Cooldown;
        }
        if (skill != null && target != 0) gs.Handle(1, $"SKILL {skill.Id} {target}");
        if (c.Mp < c.MaxMp / 4) c.Mp = c.MaxMp;
        if (c.Hp < c.MaxHp / 3) c.Hp = Math.Min(c.MaxHp, c.Hp + c.MaxHp / 2);
        gs.Tick(0.1f); t += 0.1;
        gs.DrainOutbox(1);
    }
    var weapon = c.Equipment.TryGetValue(EquipSlot.RightHand, out var w) ? w.Def.Name : "-";
    Console.WriteLine($"+{refine} {cls} nível {L}: monstro {M} ({gs.Maps[map].Name}) {kills / (double)minutes:F1} abates/min, {deaths} mortes, skill {skill?.Name ?? "ataque"}, arma {weapon}");
}
