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
    /// Sistema de skills como no MU: skills da classe, aprendidas com orbe/pergaminho (requisitos de nível e atributos),
    /// skill da arma com a opção Skill, custo de mana e AG por skill, atalhos 1–9/0 salvos com o herói.
    /// </summary>
    public class SkillSystemTests
    {
        private static GameServer NewServer(int seed = 3) =>
            new GameServer(new SystemRandom(seed), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999, AutosaveSeconds = 0 });

        private static Character Hero(GameServer gs, int session, string code, int level = 1)
        {
            gs.Handle(session, $"CREATE S{session}{code} {code}");
            if (level > 1) gs.Handle(session, $"GM LEVEL {level}");
            return gs.GetCharacter(session)!;
        }

        private static int Bag(Character c, Item it)
        {
            Assert.IsTrue(c.Inventory.TryAdd(it, out var slot));
            return slot;
        }

        private static ItemDefinition BookOf(int skillId) => ItemDatabase.Get(SkillCatalog.BookIdBase + skillId)!;

        [Test]
        public void EverySkillHasMuStyleSourceAndEveryBookSkillHasItsItem()
        {
            foreach (var cls in ClassDefinition.All)
            {
                var own = SkillCatalog.ForClass(cls.Class).ToList();
                Assert.IsTrue(own.Any(s => s.Source == SkillSource.Innate && s.NeedsTarget), $"{cls.Class}: precisa nascer com uma skill de dano");
                Assert.IsTrue(own.Any(s => s.Source == SkillSource.Book), $"{cls.Class}: precisa ter skills de orbe/pergaminho");
            }
            Assert.AreEqual(SkillCatalog.All.Length, SkillCatalog.All.Select(s => s.Id).Distinct().Count(), "ids únicos");
            foreach (var s in SkillCatalog.All.Where(s => s.Source == SkillSource.Book))
            {
                var book = BookOf(s.Id);
                Assert.IsNotNull(book, s.Name);
                Assert.AreEqual(ItemKind.SkillBook, book.Kind);
                Assert.AreEqual(s.Id, book.TeachesSkill);
                Assert.AreEqual(s.Classes, book.AllowedClasses);
                Assert.Greater(s.BookDropLevel, 0, s.Name + ": nível de drop");
                Assert.Less(s.BookDropLevel, 110, s.Name + ": precisa existir monstro para deixar cair");
                Assert.AreEqual(s.BookDropLevel <= SkillCatalog.ShopDropLevel, book.ShopPrice > 0, s.Name + ": só os baratos na loja");
            }
            // números do MU (conferidos no OpenMU)
            Assert.AreEqual((10, 10, 80), (SkillCatalog.Find(2)!.ManaCost, SkillCatalog.Find(2)!.AgCost, SkillCatalog.Find(2)!.ReqLevel), "Ciclone de Aço");
            Assert.AreEqual((50, 0, 160), (SkillCatalog.Find(4)!.ManaCost, SkillCatalog.Find(4)!.AgCost, SkillCatalog.Find(4)!.ReqEnergy), "Chuva de Brasas");
            Assert.AreEqual(40, SkillCatalog.Find(36)!.ReqEnergy, "Centelha Rubra");
            // armas e escudos ganham a skill do tipo; cajados e tomos não
            Assert.AreEqual(54, ItemDatabase.VortexBlade.WeaponSkill);
            Assert.AreEqual(53, ItemDatabase.BronzeShield.WeaponSkill);
            Assert.AreEqual(0, ItemDatabase.OracleStaff.WeaponSkill);
            Assert.AreEqual(6, ItemDatabase.NorthwindBow.WeaponSkill);
        }

        [Test]
        public void RangerHeal_HealsTheMostWoundedPartyMemberInRange_FiveplusEnergyOverFive()
        {
            // Arrange: Patrulheiro com a Cura e energia 100, em grupo com um Guardião ferido ao lado
            var gs = NewServer();
            var r = Hero(gs, 1, "PAT", 20);
            var w = Hero(gs, 2, "GUA", 20);
            gs.Handle(1, "GM SKILLS");
            r.Stats.Energy = 100;
            StringAssert.StartsWith("OK", gs.Handle(1, $"PARTY INVITE {w.Name}"));
            StringAssert.StartsWith("OK", gs.Handle(2, "PARTY ACCEPT"));
            w.X = r.X + 2; w.Z = r.Z;
            w.Hp = w.MaxHp / 2;
            int before = w.Hp, mine = r.Hp;

            // Act
            StringAssert.StartsWith("OK", gs.Handle(1, "SKILL 47 0"));

            // Assert: 5 + 100/5 = 25 no aliado mais ferido; o Patrulheiro (cheio) não muda
            Assert.AreEqual(before + 25, w.Hp);
            Assert.AreEqual(mine, r.Hp);
            Assert.AreEqual(SkillKind.Heal, SkillCatalog.Find(47)!.Kind);
            Assert.AreEqual(8, SkillCatalog.Find(47)!.BookDropLevel, "orbe de drop 8, como no MU");
        }

        [Test]
        public void CheapBooks_AreBoughtFromTalia_AndExpensiveOnesAreNot()
        {
            // Arrange: herói na vila com ouro; um pergaminho de drop até ShopDropLevel e um acima
            var gs = NewServer();
            var c = Hero(gs, 1, "ARC");
            c.Gold = 10_000_000;
            var cheap = SkillCatalog.All.First(s => s.BookDropLevel > 0 && s.BookDropLevel <= SkillCatalog.ShopDropLevel);
            var dear = SkillCatalog.All.First(s => s.BookDropLevel > SkillCatalog.ShopDropLevel);
            // Act / Assert
            StringAssert.StartsWith("OK", gs.Handle(1, $"BUY {BookOf(cheap.Id).Id}"));
            StringAssert.StartsWith("ERR", gs.Handle(1, $"BUY {BookOf(dear.Id).Id}"));
        }

        [Test]
        public void NewHeroOnlyKnowsTheClassSkillsAndTheyAreOnTheBar()
        {
            var gs = NewServer();
            var c = Hero(gs, 1, "ARC");
            Assert.IsTrue(c.HasSkill(SkillCatalog.Find(3)!), "Dardo Etéreo é da classe");
            Assert.IsFalse(c.HasSkill(SkillCatalog.Find(36)!), "Centelha Rubra precisa do pergaminho");
            Assert.AreEqual(3, c.SkillBar[0], "skill inicial no atalho 1");
            var slime = gs.Monsters.Values.First(m => m.Def == MonsterCatalog.MossSlime && !m.IsDead);
            StringAssert.Contains("aprendeu", gs.Handle(1, $"SKILL 36 {slime.Id}"));
            StringAssert.Contains("classe", gs.Handle(1, $"SKILL 2 {slime.Id}"));
        }

        [Test]
        public void ScrollTeachesTheSkillOnlyWithTheRequirementsAndIsConsumed()
        {
            var gs = NewServer();
            var c = Hero(gs, 1, "ARC");
            int slot = Bag(c, new Item(BookOf(36)));
            StringAssert.Contains("energia 40", gs.Handle(1, $"USE {slot}"), "Arcanista nasce com 30 de energia");
            Assert.IsNotNull(c.Inventory.Get(slot), "não gasta o pergaminho se não aprendeu");
            c.Stats.Energy = 40;
            StringAssert.StartsWith("OK aprendeu Centelha Rubra", gs.Handle(1, $"USE {slot}"));
            Assert.IsNull(c.Inventory.Get(slot), "o pergaminho some");
            Assert.IsTrue(c.HasSkill(SkillCatalog.Find(36)!));
            Assert.AreEqual(36, c.SkillBar[1], "a skill nova entra no próximo atalho livre");

            int again = Bag(c, new Item(BookOf(36)));
            StringAssert.Contains("já conhece", gs.Handle(1, $"USE {again}"));
            int other = Bag(c, new Item(BookOf(2)));
            StringAssert.Contains("classe", gs.Handle(1, $"USE {other}"), "orbe do Guardião");

            // com o nível: orbe do Ciclone de Aço pede nível 80
            var w = Hero(gs, 2, "GUA", 79);
            int orb = Bag(w, new Item(BookOf(2)));
            StringAssert.Contains("nível 80", gs.Handle(2, $"USE {orb}"));
            gs.Handle(2, "GM LEVEL 80");
            StringAssert.StartsWith("OK", gs.Handle(2, $"USE {orb}"));
        }

        [Test]
        public void LearnedSkillIsUsableAndSpendsItsManaAndAg()
        {
            var gs = NewServer();
            var w = Hero(gs, 1, "GUA", 100);
            w.LearnSkill(2);
            var slime = gs.Monsters.Values.First(m => m.Def == MonsterCatalog.MossSlime && !m.IsDead);
            w.X = slime.X + 1.5f; w.Z = slime.Z;
            w.Mp = w.MaxMp; w.Vigor = w.MaxVigor;
            int mp = w.Mp; float ag = w.Vigor;
            StringAssert.StartsWith("OK", gs.Handle(1, $"SKILL 2 {slime.Id}"));
            gs.Tick(0.05f);
            Assert.AreEqual(mp - 10, w.Mp, "mana 10");
            Assert.AreEqual(ag - 10, w.Vigor, 1f, "AG 10");
        }

        [Test]
        public void WeaponWithSkillOptionGrantsItsSkillWhileEquipped()
        {
            var gs = NewServer();
            var w = Hero(gs, 1, "GUA", 30);
            var plain = SkillCatalog.Find(50)!;
            int s1 = Bag(w, new Item(ItemDatabase.StormBlade));
            if (w.Stats.Strength < 200) w.Stats.Strength = 200;
            StringAssert.StartsWith("OK", gs.Handle(1, $"EQUIP {s1}"));
            Assert.IsFalse(w.HasSkill(plain), "espada sem a opção Skill não dá skill");
            gs.Handle(1, "UNEQUIP RightHand");

            int s2 = Bag(w, new Item(ItemDatabase.StormBlade) { Skill = true });
            StringAssert.StartsWith("OK", gs.Handle(1, $"EQUIP {s2}"));
            Assert.IsTrue(w.HasSkill(plain), "espada com Skill dá o Golpe Descendente");
            Assert.Contains(50, w.SkillBar, "a skill da arma entra num atalho livre");
            var slime = gs.Monsters.Values.First(m => m.Def == MonsterCatalog.MossSlime && !m.IsDead);
            StringAssert.StartsWith("OK", gs.Handle(1, $"SKILL 50 {slime.Id}"));

            gs.Handle(1, "UNEQUIP RightHand");
            Assert.IsFalse(w.HasSkill(plain), "tirou a arma: perdeu a skill");
            StringAssert.Contains("arma com Skill", gs.Handle(1, $"SKILL 50 {slime.Id}"));

            // a Lâmina do Vórtice da Forja Arcana sempre sai com Skill e tem a skill própria
            var vortex = new Item(ItemDatabase.VortexBlade) { Skill = true };
            w.Stats.Strength = 400;
            StringAssert.StartsWith("OK", gs.Handle(1, $"EQUIP {Bag(w, vortex)}"));
            Assert.IsTrue(w.HasSkill(SkillCatalog.Find(54)!));
        }

        [Test]
        public void SkillBarAcceptsOnlyKnownSkillsWithoutRepeats()
        {
            var gs = NewServer();
            var c = Hero(gs, 1, "ARC");
            StringAssert.StartsWith("ERR", gs.Handle(1, "SKILLBAR 4 36"), "não aprendida");
            StringAssert.StartsWith("ERR", gs.Handle(1, "SKILLBAR 10 3"), "atalho 0–9");
            StringAssert.StartsWith("OK", gs.Handle(1, "SKILLBAR 9 3"));
            Assert.AreEqual(3, c.SkillBar[9]);
            Assert.AreEqual(0, c.SkillBar[0], "sem repetir: saiu do atalho antigo");
            StringAssert.StartsWith("OK", gs.Handle(1, "SKILLBAR 9 0"));
            Assert.AreEqual(0, c.SkillBar[9]);
        }

        [Test]
        public void LearnedSkillsAndBarAreSavedAndOldSavesKeepWhatTheyCouldUse()
        {
            var c = new Character(1, "Sabio", CharacterClass.Arcanist);
            c.RestoreProgress(50, 0, 0, 0);
            c.Stats.Energy = 120;
            c.LearnSkill(36); c.LearnSkill(38);
            c.SkillBar[7] = 38; c.SkillBar[2] = 0;
            var json = SaveData.CharacterToJson(c, includeVault: false);
            var back = SaveData.CharacterFromJson((IDictionary<string, object?>)MiniJson.Read(MiniJson.Write(json))!, 2);
            CollectionAssert.AreEquivalent(new[] { 36, 38 }, back.LearnedSkills);
            Assert.AreEqual(38, back.SkillBar[7]);

            // save antigo (sem "skills"): fica com as skills de pergaminho que já pode usar
            json.Remove("skills"); json.Remove("skillbar");
            var old = SaveData.CharacterFromJson((IDictionary<string, object?>)MiniJson.Read(MiniJson.Write(json))!, 3);
            Assert.IsTrue(old.LearnedSkills.SetEquals(SkillCatalog.ForClass(CharacterClass.Arcanist)
                .Where(s => s.Source == SkillSource.Book && s.ReqEnergy <= 120 && s.ReqLevel <= 50).Select(s => s.Id)));
            Assert.IsTrue(old.SkillBar.Contains(3) && old.SkillBar.Contains(39), "e elas já vão para os atalhos");
        }

        [Test]
        public void CheapBooksAreSoldInTownAndBooksDropFromMonsters()
        {
            var gs = NewServer();
            var c = Hero(gs, 1, "ARC");
            c.Gold = 1000;
            StringAssert.StartsWith("OK", gs.Handle(1, $"BUY {BookOf(36).Id}"), "Centelha Rubra na loja (300 de ouro, como no MU)");
            Assert.AreEqual(700, c.Gold);
            StringAssert.Contains("não vendido", gs.Handle(1, $"BUY {BookOf(4).Id}"), "Chuva de Brasas só cai de monstro");

            var rng = new SystemRandom(9);
            var books = new HashSet<int>();
            for (int i = 0; i < 4000; i++)
                foreach (var it in DropSystem.Roll(MonsterCatalog.BasaltGolem, rng))
                    if (it.Def.IsSkillBook) books.Add(it.Def.TeachesSkill);
            Assert.IsNotEmpty(books, "monstros deixam cair orbes e pergaminhos");
            Assert.IsTrue(books.All(id => SkillCatalog.Find(id)!.BookDropLevel <= MonsterCatalog.BasaltGolem.Level + 5), "só os do nível do monstro");
        }

        [Test]
        public void RangerBuffReachesThePartyAndGrowsWithEnergy()
        {
            var gs = NewServer();
            var r = Hero(gs, 1, "PAT", 50);
            var ally = Hero(gs, 2, "GUA", 50);
            var stranger = Hero(gs, 3, "GUA", 50);
            gs.Handle(1, $"PARTY INVITE {ally.Name}"); gs.Handle(2, "PARTY ACCEPT");
            ally.X = r.X + 3; ally.Z = r.Z; stranger.X = r.X - 3; stranger.Z = r.Z;
            r.Stats.Energy = 160; r.Mp = r.MaxMp;
            r.LearnSkill(45);
            int before = ally.GetCombatStats().DefenseBase;
            StringAssert.StartsWith("OK", gs.Handle(1, "SKILL 45 0"));
            int value = 2 + 160 / 8;
            Assert.AreEqual(value, r.BuffDefense);
            Assert.AreEqual(value, ally.BuffDefense, "o grupo por perto também ganha");
            Assert.AreEqual(0, stranger.BuffDefense, "quem não é do grupo não ganha");
            Assert.AreEqual(before + value, ally.GetCombatStats().DefenseBase);

            // Fúria do Bosque: dano fixo a mais (3 + ENE/7)
            r.Stats.Energy = 200; r.LearnSkill(46);
            for (int i = 0; i < 20; i++) gs.Tick(0.05f);
            int min = r.GetCombatStats().MinDamage;
            r.Mp = r.MaxMp;
            StringAssert.StartsWith("OK", gs.Handle(1, "SKILL 46 0"));
            Assert.AreEqual(min + 3 + 200 / 7, r.GetCombatStats().MinDamage);
        }

        [Test]
        public void ClientGetsKnownSkillsAndTheBar()
        {
            var gs = NewServer();
            var c = Hero(gs, 1, "ARC");
            c.Stats.Energy = 40;
            c.LearnSkill(36);
            gs.Handle(1, "SKILLBAR 5 36");
            var cs = new ClientState();
            gs.Tick(0.11f);
            foreach (var l in gs.DrainOutbox(1) ?? new List<string>()) cs.Process(l);
            CollectionAssert.AreEquivalent(new[] { 3, 36 }, cs.Me.Skills);
            Assert.AreEqual(36, cs.Me.SkillBar[5]);
            Assert.IsTrue(cs.Me.HasSkill(36));
            Assert.IsFalse(cs.Me.HasSkill(4));
        }
    }
}
