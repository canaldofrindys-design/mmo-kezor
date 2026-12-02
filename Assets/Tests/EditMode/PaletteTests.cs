// Guia de arte (design/art/art-bible.md, seções 4 e 8) e paleta (design/art/paleta.json)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Kezor.Core.Visual;
using NUnit.Framework;

namespace Kezor.Tests
{
    /// <summary>
    /// A paleta é o padrão visual em números: estes testes conferem que o código gerado bate com o JSON, que as cores de
    /// cada grupo respeitam o limite de croma do guia, que as cores de runa ficam só nos itens (Princípio 2) e que o
    /// cenário do cliente não volta a usar uma cor de runa.
    /// </summary>
    public class PaletteTests
    {
        private static readonly Regex HexRx = new Regex("#[0-9a-fA-F]{6}\\b");

        private static string? RepoRoot()
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
                for (var d = new DirectoryInfo(start); d != null; d = d.Parent)
                    if (File.Exists(Path.Combine(d.FullName, "design", "art", "paleta.json"))) return d.FullName;
            return null;
        }

        /// <summary>Croma (o quanto a cor é viva, de 0 a 1) e valor (o canal mais claro), como em design/art/paleta.json.</summary>
        private static (double chroma, double v) Measure(string hex)
        {
            int r = Convert.ToInt32(hex.Substring(1, 2), 16), g = Convert.ToInt32(hex.Substring(3, 2), 16), b = Convert.ToInt32(hex.Substring(5, 2), 16);
            double mx = Math.Max(r, Math.Max(g, b)) / 255.0, mn = Math.Min(r, Math.Min(g, b)) / 255.0;
            return (mx - mn, mx);
        }

        private static readonly string[] Reserved =
        {
            KezorPalette.ReservadoItens.Runa7, KezorPalette.ReservadoItens.Runa9, KezorPalette.ReservadoItens.Runa11,
            KezorPalette.ReservadoItens.Runa13, KezorPalette.ReservadoItens.Runa15, KezorPalette.ReservadoItens.Ascendente,
            KezorPalette.ReservadoItens.Epico
        };

        private static IEnumerable<string> Flat(params string[][] ramps) => ramps.SelectMany(r => r);

        [Test]
        public void GeneratedPalette_MatchesTheJsonFile()
        {
            var root = RepoRoot();
            if (root == null) Assert.Ignore("design/art/paleta.json não encontrado a partir da pasta do teste");
            var json = File.ReadAllText(Path.Combine(root!, "design", "art", "paleta.json"));
            var inJson = new HashSet<string>(HexRx.Matches(json).Cast<Match>().Select(m => m.Value.ToLowerInvariant()));
            var inCode = new HashSet<string>(KezorPalette.All.Select(h => h.ToLowerInvariant()));
            foreach (var a in KezorPalette.Ambiences.Values) inCode.UnionWith(new[] { a.Sun, a.Sky, a.Ground, a.Fog });
            CollectionAssert.AreEquivalent(inJson, inCode, "rode python3 Tools/gerar-paleta.py depois de mudar o JSON");
        }

        [Test]
        public void WorldColors_StayDesaturatedSoHeroesStandOut()
        {
            var world = Flat(KezorPalette.Mundo.Pedra, KezorPalette.Mundo.PedraFria, KezorPalette.Mundo.Madeira, KezorPalette.Mundo.Terra,
                             KezorPalette.Mundo.Vegetacao, KezorPalette.Mundo.Telhado, KezorPalette.Mundo.Agua, KezorPalette.Mundo.TecidoMundo,
                             KezorPalette.Mundo.Osso, KezorPalette.Mundo.Gelo);
            foreach (var h in world)
            {
                var (c, v) = Measure(h);
                Assert.LessOrEqual(c, 0.3, $"{h}: cor do mundo viva demais (croma acima de 0,3)");
                Assert.LessOrEqual(v, 0.85, $"{h}: claro demais para o mundo");
            }
            foreach (var h in Flat(KezorPalette.Monstro.Carne, KezorPalette.Monstro.Quitina, KezorPalette.Monstro.Pelo, KezorPalette.Monstro.MusgoMonstro))
                Assert.LessOrEqual(Measure(h).chroma, 0.35, $"{h}: monstro vivo demais (croma acima de 0,35)");
        }

        [Test]
        public void RuneColors_AppearOnlyInTheReservedGroup()
        {
            var others = KezorPalette.All.Select(h => h.ToLowerInvariant()).ToList();
            foreach (var r in Reserved) others.Remove(r.ToLowerInvariant());   // a própria entrada reservada
            foreach (var r in Reserved)
                CollectionAssert.DoesNotContain(others, r.ToLowerInvariant(), $"{r} é cor de runa/raridade e só pode estar no grupo reservado");
        }

        [Test]
        public void EveryMapHasAnAmbienceWithFogInOrder()
        {
            foreach (var name in new[] { "vale_noite", "vale_dia", "pantano", "cripta", "escarpa", "catacumbas", "pico", "dunas", "lugubre", "cidadela", "vigilia", "arena", "fortaleza" })
            {
                Assert.IsTrue(KezorPalette.Ambiences.TryGetValue(name, out var a), name);
                Assert.Less(a!.FogStart, a.FogEnd, name);
                Assert.That(a.FogStrength, Is.InRange(0f, 1f), name);
                foreach (var h in new[] { a.Sky, a.Ground, a.Fog }) Assert.LessOrEqual(Measure(h).chroma, 0.3, $"{name} {h}: ambiente vivo demais");
            }
        }

        [Test]
        public void ClientSceneryAndEffects_DoNotUseRuneColors()
        {
            var root = RepoRoot();
            if (root == null) Assert.Ignore("repositório não encontrado a partir da pasta do teste");
            var client = Path.Combine(root!, "Assets", "Scripts", "Client");
            var files = Directory.GetFiles(client, "WorldBuilder*.cs").Concat(new[] { "AmbientFx.cs", "GroundScatter.cs", "Effects.cs", "SkillVfx.cs", "SkillVfx.Recipes.cs" }.Select(f => Path.Combine(client, f)));
            var bad = new List<string>();
            foreach (var f in files.Where(File.Exists))
            {
                var text = File.ReadAllText(f);
                foreach (var r in Reserved)
                    if (text.IndexOf(r, StringComparison.OrdinalIgnoreCase) >= 0) bad.Add($"{Path.GetFileName(f)}: {r}");
            }
            CollectionAssert.IsEmpty(bad, "cor de runa no cenário ou num efeito (guia de arte, Princípio 2): use KezorPalette");
        }
    

        /// <summary>CIE Lab (D65) de "#rrggbb", como no Tools/auditar-cores.py.</summary>
        private static (double l, double a, double b) Lab(string hex)
        {
            double Lin(int i) { double c = Convert.ToInt32(hex.Substring(i, 2), 16) / 255.0; return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4); }
            double r = Lin(1), g = Lin(3), bl = Lin(5);
            double x = (0.4124 * r + 0.3576 * g + 0.1805 * bl) / 0.95047, y = 0.2126 * r + 0.7152 * g + 0.0722 * bl, z = (0.0193 * r + 0.1192 * g + 0.9505 * bl) / 1.08883;
            double F(double t) => t > 0.008856 ? Math.Pow(t, 1.0 / 3) : 7.787 * t + 16.0 / 116;
            return (116 * F(y) - 16, 500 * (F(x) - F(y)), 200 * (F(y) - F(z)));
        }

        private static double DeltaE(string a, string b)
        {
            var (l1, a1, b1) = Lab(a); var (l2, a2, b2) = Lab(b);
            return Math.Sqrt((l1 - l2) * (l1 - l2) + (a1 - a2) * (a1 - a2) + (b1 - b2) * (b1 - b2));
        }

        [Test]
        public void ClientSceneryEffectsAndMonsters_DoNotUseColorsThatReadAsRunes()
        {
            // Arrange: cenário, efeitos, projéteis do jogo e ícones de skill; cor a ΔE até 6 de uma cor de runa lê como runa
            var root = RepoRoot();
            if (root == null) Assert.Ignore("repositório não encontrado a partir da pasta do teste");
            var client = Path.Combine(root!, "Assets", "Scripts", "Client");
            var files = Directory.GetFiles(client, "WorldBuilder*.cs")
                .Concat(new[] { "AmbientFx.cs", "GroundScatter.cs", "Effects.cs", "SkillVfx.cs", "SkillVfx.Recipes.cs", "KezorGame.cs", "SkillIcons.cs", "KezorMood.cs" }
                .Select(f => Path.Combine(client, f)));

            // Act
            var bad = new List<string>();
            foreach (var f in files.Where(File.Exists))
                foreach (Match m in HexRx.Matches(File.ReadAllText(f)))
                    foreach (var r in Reserved)
                        if (DeltaE(m.Value, r) <= 6.0) bad.Add($"{Path.GetFileName(f)}: {m.Value} parece {r}");

            // Assert
            CollectionAssert.IsEmpty(bad, "cor que se confunde com runa fora do item (Princípio 2): use KezorPalette");
        }
    }
}
