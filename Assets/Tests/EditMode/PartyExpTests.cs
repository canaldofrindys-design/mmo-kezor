using System;
using System.Linq;
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Server;
using Kezor.Core.World;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>Divisão de experiência do grupo (party-and-pk.md §3.3): bônus pela tabela do MU e parte de cada um pelo nível.</summary>
    public class PartyExpTests
    {
        private const float Rate = 1000f;   // números grandes: o arredondamento não atrapalha a proporção

        /// <summary>Grupo de 3 nos níveis 2, 4 e 6 mata uma Lesma do Musgo; devolve a experiência que cada um recebeu.</summary>
        private static long[] KillWithParty(string c1, string c2, string c3)
        {
            var gs = new GameServer(new SystemRandom(11), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999, AutosaveSeconds = 0, ExperienceRate = Rate });
            string[] codes = { c1, c2, c3 };
            var heroes = new Character[3];
            for (int i = 0; i < 3; i++)
            {
                gs.Handle(i + 1, $"CREATE Membro{i} {codes[i]}");
                heroes[i] = gs.GetCharacter(i + 1)!;
                gs.Handle(i + 1, $"GM LEVEL {2 * (i + 1)}");
            }
            gs.Handle(1, $"PARTY INVITE {heroes[1].Name}"); gs.Handle(2, "PARTY ACCEPT");
            gs.Handle(1, $"PARTY INVITE {heroes[2].Name}"); gs.Handle(3, "PARTY ACCEPT");
            var slime = gs.Monsters.Values.First(m => m.Def == MonsterCatalog.MossSlime);
            for (int i = 0; i < 3; i++) { heroes[i].X = slime.X + 1f + i; heroes[i].Z = slime.Z; }
            heroes[0].Stats.Strength = 500; heroes[0].Stats.Agility = 500;
            slime.Hp = 1;
            var before = Enumerable.Range(1, 3).Select(s => gs.GetSession(s)!.Outbox.Count).ToArray();

            gs.Handle(1, $"ATTACK {slime.Id}");
            for (int i = 0; i < 100 && !slime.IsDead; i++) gs.Tick(0.05f);
            Assert.IsTrue(slime.IsDead, "a lesma caiu");

            return Enumerable.Range(1, 3).Select(s => gs.GetSession(s)!.Outbox.Skip(before[s - 1])
                .Where(l => l.StartsWith("@EV EXP;")).Sum(l => long.Parse(l.Substring(8)))).ToArray();
        }

        private static void AssertShare(long[] exp, int percent)
        {
            double basePool = GameServer.BaseExpFor(4, MonsterCatalog.MossSlime.Level) * percent / 100.0 * Rate;   // média de nível 4
            long total = exp.Sum();
            Assert.That(total, Is.InRange((long)(basePool) - 3, (long)(basePool * 1.5) + 3), $"bônus de {percent}% e sorteio de 100% a 150%");
            // parte pelo nível: 2/12, 4/12 e 6/12 do total (±1 do arredondamento)
            Assert.That(exp[1], Is.InRange(exp[0] * 2 - 2, exp[0] * 2 + 2), "o de nível 4 recebe o dobro do de nível 2");
            Assert.That(exp[2], Is.InRange(exp[0] * 3 - 3, exp[0] * 3 + 3), "o de nível 6 recebe o triplo do de nível 2");
        }

        [Test]
        public void ThreeDifferentClasses_Get230Percent_SplitByLevel()
        {
            var exp = KillWithParty("GUA", "ARC", "PAT");
            AssertShare(exp, 230);
            // mesmo sorteio do servidor (mesma semente) com classes iguais: a razão é exatamente 230/180
            var same = KillWithParty("GUA", "GUA", "GUA");
            AssertShare(same, 180);
            Assert.AreEqual(230.0 / 180.0, exp.Sum() / (double)same.Sum(), 0.01, "classes diferentes rendem 230% contra 180%");
        }
    }
}
