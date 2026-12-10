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
            // armas e escudos ganham a skill do tipo
            Assert.AreEqual(54, ItemDatabase.VortexBlade.WeaponSkill);
            Assert.AreEqual(53, ItemDatabase.BronzeShield.WeaponSkill);
        }

        [Test]
        public void NewHeroOnlyKnowsTheClassSkillsAndTheyAreOnTheBar()
        {
            var gs = NewServer();
            var c = Hero(gs, 1, "GUA");
            Assert.IsTrue(c.HasSkill(SkillCatalog.Find(1)!), "Corte Rúnico é da classe");
            Assert.IsFalse(c.HasSkill(SkillCatalog.Find(2)!), "Ciclone de Aço precisa do orbe");
            Assert.AreEqual(1, c.SkillBar[0], "skill inicial no atalho 1");
            var slime = gs.Monsters.Values.First(m => m.Def == MonsterCatalog.MossSlime && !m.IsDead);
            StringAssert.Contains("aprendeu", gs.Handle(1, $"SKILL 2 {slime.Id}"));
        }

        [Test]
        public void ScrollTeachesTheSkillOnlyWithTheRequirementsAndIsConsumed()
        {
            // o orbe do Ciclone de Aço pede nível 80
            var gs = NewServer();
            var w = Hero(gs, 1, "GUA", 79);
            int orb = Bag(w, new Item(BookOf(2)));
            StringAssert.Contains("nível 80", gs.Handle(1, $"USE {orb}"));
            Assert.IsNotNull(w.Inventory.Get(orb), "não gasta o orbe se não aprendeu");
            gs.Handle(1, "GM LEVEL 80");
            StringAssert.StartsWith("OK aprendeu Ciclone de Aço", gs.Handle(1, $"USE {orb}"));
            Assert.IsNull(w.Inventory.Get(orb), "o orbe some");
            Assert.IsTrue(w.HasSkill(SkillCatalog.Find(2)!));
            Assert.Contains(2, w.SkillBar, "a skill nova entra num atalho livre");

            int again = Bag(w, new Item(BookOf(2)));
            StringAssert.Contains("já conhece", gs.Handle(1, $"USE {again}"));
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
            var c = Hero(gs, 1, "GUA");
            StringAssert.StartsWith("ERR", gs.Handle(1, "SKILLBAR 4 2"), "não aprendida");
            StringAssert.StartsWith("ERR", gs.Handle(1, "SKILLBAR 10 1"), "atalho 0–9");
            StringAssert.StartsWith("OK", gs.Handle(1, "SKILLBAR 9 1"));
            Assert.AreEqual(1, c.SkillBar[9]);
            Assert.AreEqual(0, c.SkillBar[0], "sem repetir: saiu do atalho antigo");
            StringAssert.StartsWith("OK", gs.Handle(1, "SKILLBAR 9 0"));
            Assert.AreEqual(0, c.SkillBar[9]);
        }

        [Test]
        public void LearnedSkillsAndBarAreSavedAndOldSavesKeepWhatTheyCouldUse()
        {
            var c = new Character(1, "Sabio", CharacterClass.Warden);
            c.RestoreProgress(160, 0, 0, 0);
            c.LearnSkill(2); c.LearnSkill(34);
            c.SkillBar[7] = 34; c.SkillBar[2] = 0;
            var json = SaveData.CharacterToJson(c, includeVault: false);
            var back = SaveData.CharacterFromJson((IDictionary<string, object?>)MiniJson.Read(MiniJson.Write(json))!, 2);
            CollectionAssert.AreEquivalent(new[] { 2, 34 }, back.LearnedSkills);
            Assert.AreEqual(34, back.SkillBar[7]);

            // save antigo (sem "skills"): fica com as skills de orbe que já pode usar
            json.Remove("skills"); json.Remove("skillbar");
            var old = SaveData.CharacterFromJson((IDictionary<string, object?>)MiniJson.Read(MiniJson.Write(json))!, 3);
            Assert.IsTrue(old.LearnedSkills.SetEquals(SkillCatalog.ForClass(CharacterClass.Warden)
                .Where(s => s.Source == SkillSource.Book && s.ReqEnergy <= c.Stats.Energy && s.ReqLevel <= 160).Select(s => s.Id)));
            Assert.IsTrue(old.SkillBar.Contains(1) && old.SkillBar.Contains(2), "e elas já vão para os atalhos");
        }

        [Test]
        public void ExpensiveOrbsAreNotSoldAndOrbsDropFromMonsters()
        {
            var gs = NewServer();
            var c = Hero(gs, 1, "GUA");
            c.Gold = 10_000_000;
            StringAssert.Contains("não vendido", gs.Handle(1, $"BUY {BookOf(2).Id}"), "Ciclone de Aço só cai de monstro");

            var strong = MonsterCatalog.All.Where(m => m.Level >= SkillCatalog.Find(2)!.BookDropLevel - 5).OrderBy(m => m.Level).First();
            var rng = new SystemRandom(9);
            var books = new HashSet<int>();
            for (int i = 0; i < 8000; i++)
                foreach (var it in DropSystem.Roll(strong, rng))
                    if (it.Def.IsSkillBook) books.Add(it.Def.TeachesSkill);
            Assert.IsNotEmpty(books, "monstros deixam cair orbes");
            Assert.IsTrue(books.All(id => SkillCatalog.Find(id)!.BookDropLevel <= strong.Level + 5), "só os do nível do monstro");
        }

        [Test]
        public void ClientGetsKnownSkillsAndTheBar()
        {
            var gs = NewServer();
            var c = Hero(gs, 1, "GUA", 80);
            c.LearnSkill(2);
            gs.Handle(1, "SKILLBAR 5 2");
            var cs = new ClientState();
            gs.Tick(0.11f);
            foreach (var l in gs.DrainOutbox(1) ?? new List<string>()) cs.Process(l);
            CollectionAssert.AreEquivalent(new[] { 1, 2 }, cs.Me.Skills);
            Assert.AreEqual(2, cs.Me.SkillBar[5]);
            Assert.IsTrue(cs.Me.HasSkill(2));
            Assert.IsFalse(cs.Me.HasSkill(34));
        }
    }
}
