using System;
using System.Collections.Generic;
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Combat;
using Kezor.Core.Items;
using Kezor.Core.Net;
using Kezor.Core.Server;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>
    /// Classe única: desde 2026-12-10 o jogo tem só o Guardião Rúnico (guerreiro). As outras 6 classes, com
    /// sets, skills e árvores, saíram do projeto; saves antigos de outras classes carregam como Guardião.
    /// </summary>
    public class ClassTests
    {
        private static GameServer NewServer(int seed = 11) =>
            new GameServer(new SystemRandom(seed), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999 });

        private static Character Hero(GameServer gs, int session, CharacterClass cls, int level = 100)
        {
            gs.Handle(session, $"CREATE H{session}x{(int)cls} {ClassDefinition.Get(cls).Code}");
            gs.Handle(session, $"GM LEVEL {level}");
            gs.Handle(session, "GM SKILLS");   // aprende todas as skills da classe (orbes/pergaminhos)
            return gs.GetCharacter(session)!;
        }

        [Test]
        public void OnlyTheRunicWardenIsPlayable()
        {
            Assert.AreEqual(1, ClassDefinition.All.Length);
            Assert.AreEqual(CharacterClass.Warden, ClassDefinition.All[0].Class);
            Assert.IsTrue(SkillCatalog.ForClass(CharacterClass.Warden).Any(s => s.ReqLevel == 1 && s.NeedsTarget), "precisa de skill de dano no nível 1");
            Assert.IsTrue(SkillCatalog.All.All(s => s.Classes == ClassMask.Warden || s.Classes == ClassMask.All || s.Id == 0), "não sobra skill de classe removida");
            Assert.IsTrue(ItemDatabase.All.All(d => (d.AllowedClasses & ClassMask.Warden) != 0), "todo item pode ser usado pelo Guardião");
        }

        [TestCase(0, CharacterClass.Warden)]
        [TestCase(3, CharacterClass.Warden)]    // antiga Lâmina Arcana
        [TestCase(-1, CharacterClass.Warden)]
        public void SavedClassOfARemovedClassLoadsAsWarden(int saved, CharacterClass expected)
        {
            Assert.AreEqual(expected, ClassDefinition.FromSaved(saved));
        }

        [Test]
        public void CreateEquipsTheClassStarterWeapon()
        {
            var gs = NewServer();
            gs.Handle(1, $"CREATE Novo1 {ClassDefinition.Get(CharacterClass.Warden).Code}");
            var c = gs.GetCharacter(1)!;
            Assert.AreEqual(CharacterClass.Warden, c.Class);
            Assert.AreEqual(ItemDatabase.IronBlade, c.Equipment[EquipSlot.RightHand].Def);
        }

        // ---------------------------------------------------------------- balanceamento
        /// <summary>
        /// DPS sustentado no nível 100 contra um Golem de Basalto que nunca morre: usa buffs/estandartes/ecos quando podem,
        /// e a skill de dano mais forte que a mana permite (ou o ataque básico). Conta tudo o que foi creditado ao herói.
        /// </summary>
        private static double SimulateDps(CharacterClass cls, int seed)
        {
            var gs = NewServer(seed);
            var c = Hero(gs, 1, cls);
            var b = (str: 0.6, agi: 0.2, vit: 0.2, ene: 0.0, weapon: ItemDatabase.StormBlade, utility: new int[0]);
            int pts = c.FreePoints;
            c.Stats = new Attributes(c.Stats.Strength + (int)(pts * b.str), c.Stats.Agility + (int)(pts * b.agi), c.Stats.Vitality + (int)(pts * b.vit), c.Stats.Energy + (int)(pts * b.ene));
            c.Equipment[EquipSlot.RightHand] = new Item(b.weapon);
            c.Mp = c.MaxMp;
            var golem = gs.Monsters.Values.First(m => m.Def == MonsterCatalog.BasaltGolem && !m.IsDead);
            c.X = golem.X + 1.6f; c.Z = golem.Z;
            var dmgSkills = SkillCatalog.All.Where(s => s.Id != 0 && s.NeedsTarget && c.HasSkill(s) && s.MissingRequirement(c.Level, c.Stats) == "")
                                            .OrderByDescending(s => s.DamagePercent * Math.Max(1, s.Hits) + s.FlatDamage).ToList();
            const float seconds = 60f;
            for (float t = 0; t < seconds; t += 0.05f)
            {
                golem.Hp = golem.MaxHp; golem.X = c.X - 1.6f; golem.Z = c.Z;
                c.Hp = c.MaxHp;
                foreach (var u in b.utility)
                {
                    var us = SkillCatalog.Find(u)!;
                    if (c.Mp >= us.ManaCost && c.Vigor >= us.VigorCost && us.MissingRequirement(c.Level, c.Stats) == "" && gs.Handle(1, $"SKILL {u} 0").StartsWith("OK")) break;
                }
                var best = dmgSkills.FirstOrDefault(s => s.ManaCost <= c.Mp && s.VigorCost <= c.Vigor);   // sem vigor: ataque básico
                if (best != null) gs.Handle(1, $"SKILL {best.Id} {golem.Id}"); else gs.Handle(1, $"ATTACK {golem.Id}");
                gs.Tick(0.05f);
            }
            return golem.DamageBy.TryGetValue(c.Id, out var total) ? total / seconds : 0;
        }

        [Test]
        public void WardenDealsDamageAtLevel100()
        {
            double dps = (SimulateDps(CharacterClass.Warden, 21) + SimulateDps(CharacterClass.Warden, 22)) / 2;
            TestContext.WriteLine($"DPS nível 100: {dps:0}");
            Assert.Greater(dps, 0);
        }
    }
}
