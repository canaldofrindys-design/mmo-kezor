using System.Collections.Generic;
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Server;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>PvP aberto com karma (design/gdd/pvp-e-karma.md, Direção 2.0).</summary>
    public class KarmaTests
    {
        private static GameServer NewServer() =>
            new GameServer(new SystemRandom(5), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999 });

        private static (GameServer gs, Character a, Character b) Duel()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Atacante GUA"); gs.Handle(2, "CREATE Alvo GUA");
            var a = gs.GetCharacter(1)!; var b = gs.GetCharacter(2)!;
            gs.Handle(1, "GM LEVEL 100"); gs.Handle(1, "ADD STR 490"); gs.Handle(2, "GM LEVEL 10");
            a.X = 30; a.Z = 30; b.X = 31; b.Z = 30;
            return (gs, a, b);
        }

        [Test]
        public void HittingAnInnocentRaisesTheFlagForThirtySeconds()
        {
            var (gs, a, b) = Duel();
            b.Hp = b.MaxHp * 100;   // não morre no teste
            StringAssert.StartsWith("OK", gs.Handle(1, $"ATTACK {b.Id}"));
            for (int i = 0; i < 60 && !a.IsFlagged; i++) { gs.Tick(0.05f); b.Hp = b.MaxHp; }
            Assert.IsTrue(a.IsFlagged);
            Assert.AreEqual(1, a.Infamy, "roxo");
            Assert.IsTrue(b.IsInnocent);
            gs.Handle(1, "STOP");
            for (int i = 0; i < 320; i++) gs.Tick(0.1f);
            Assert.IsFalse(a.IsFlagged, "a bandeira cai depois de 30 s");
            Assert.AreEqual(0, a.Karma);
        }

        [Test]
        public void KillingAFlaggedHeroGivesNoKarma()
        {
            var (gs, a, b) = Duel();
            b.FlagPvp();
            StringAssert.StartsWith("OK", gs.Handle(1, $"ATTACK {b.Id}"));
            for (int i = 0; i < 400 && !gs.Map.InSafeZone(b.X, b.Z); i++) { gs.Tick(0.05f); if (!gs.Map.InSafeZone(b.X, b.Z)) b.FlagPvp(); }
            Assert.IsTrue(gs.Map.InSafeZone(b.X, b.Z), "o alvo caiu");
            Assert.IsFalse(a.IsChaotic);
        }

        [Test]
        public void HuntingBurnsKarmaAndAnnouncesWhenPaid()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Caotico GUA");
            var c = gs.GetCharacter(1)!;
            gs.Handle(1, "GM LEVEL 100"); gs.Handle(1, "ADD STR 490");
            c.Karma = 1;
            var m = gs.Monsters.Values.First(x => x.MapId == c.MapId && !x.IsDead && !x.Def.Boss && !x.Def.Structure);
            c.X = m.X + 1f; c.Z = m.Z; m.Hp = 1;
            StringAssert.StartsWith("OK", gs.Handle(1, $"ATTACK {m.Id}"));
            for (int i = 0; i < 200 && !m.IsDead; i++) gs.Tick(0.05f);
            Assert.IsTrue(m.IsDead);
            Assert.AreEqual(0, c.Karma, "o abate pagou o karma");
        }

        [Test]
        public void ChaoticCannotTeleportButKeepsPortals()
        {
            var gs = NewServer();
            gs.Handle(1, "CREATE Rubro GUA"); gs.Handle(1, "GM LEVEL 46");
            var c = gs.GetCharacter(1)!; c.Gold = 1_000_000;
            c.Karma = 10;
            StringAssert.Contains("caóticos", gs.Handle(1, "WARP CRIPTA"));
        }

        [Test]
        public void OldPkGradesBecomeKarmaOnLoad()
        {
            var c = new Character(1, "Antigo", CharacterClass.Warden);
            var json = SaveData.CharacterToJson(c, includeVault: false);
            json.Remove("karma"); json.Remove("pkcount"); json["infamy"] = 2;
            var back = SaveData.CharacterFromJson((IDictionary<string, object?>)MiniJson.Read(MiniJson.Write(json))!, 2);
            Assert.AreEqual(2, back.PkCount);
            Assert.AreEqual(2 * Character.KarmaBase + Character.KarmaPerPk, back.Karma);
        }

        [Test]
        public void KarmaPerKillHasACap()
        {
            var c = new Character(1, "Muitos", CharacterClass.Warden) { PkCount = 10_000 };
            Assert.AreEqual(Character.KarmaPerKillCap, c.NextKillKarma);
            c.Karma = Character.MaxKarma;
            c.AddPlayerKill();
            Assert.AreEqual(Character.MaxKarma, c.Karma);
        }
    }
}
