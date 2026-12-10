// Pendência do PROGRESSO: teclas reconfiguráveis na janela de Opções (Direção 2.0).
using System.Linq;
using Kezor.Core;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class KeyMapTests
    {
        [Test]
        public void Defaults_HaveNoKeyRepeated_AndNoReservedKey()
        {
            var keys = KeyMap.Actions.Select(a => a.Default).ToList();
            Assert.That(keys, Is.Unique);
            Assert.That(keys.Any(k => KeyMap.IsReserved(k)), Is.False);
            Assert.That(new KeyMap().Get("skill9"), Is.EqualTo("Alpha0"));
        }

        [Test]
        public void Assign_FreeKey_MovesOnlyThatAction()
        {
            var m = new KeyMap();
            Assert.That(m.Assign("mount", "Z", out var swapped), Is.True);
            Assert.That(swapped, Is.Null);
            Assert.That(m.Get("mount"), Is.EqualTo("Z"));
            Assert.That(m.ActionOf("X"), Is.Null);
        }

        [Test]
        public void Assign_KeyInUse_SwapsTheTwoActions()
        {
            var m = new KeyMap();
            Assert.That(m.Assign("mount", "Q", out var swapped), Is.True);
            Assert.That(swapped, Is.EqualTo("quick0"));
            Assert.That(m.Get("mount"), Is.EqualTo("Q"));
            Assert.That(m.Get("quick0"), Is.EqualTo("X"));
        }

        [TestCase("Escape")]
        [TestCase("Return")]
        [TestCase("Mouse0")]
        [TestCase("")]
        public void Assign_ReservedOrEmpty_IsRefusedAndChangesNothing(string key)
        {
            var m = new KeyMap();
            Assert.That(m.Assign("pick", key, out _), Is.False);
            Assert.That(m.Get("pick"), Is.EqualTo("Space"));
        }

        [Test]
        public void Assign_UnknownAction_IsRefused()
        {
            Assert.That(new KeyMap().Assign("voar", "Z", out _), Is.False);
        }

        [Test]
        public void Serialize_KeepsOnlyChanges_AndParseRestoresThem()
        {
            var m = new KeyMap();
            Assert.That(m.Serialize(), Is.EqualTo(""));
            m.Assign("mount", "Q", out _);
            m.Assign("help", "F1", out _);
            var text = m.Serialize();
            Assert.That(text, Is.EqualTo("quick0=X;mount=Q;help=F1"));
            var back = KeyMap.Parse(text);
            foreach (var a in KeyMap.Actions) Assert.That(back.Get(a.Id), Is.EqualTo(m.Get(a.Id)), a.Id);
        }

        [Test]
        public void Parse_IgnoresBrokenPairs_UnknownIds_AndKeysTheClientRejects()
        {
            var m = KeyMap.Parse("lixo;=Q;mount=;voar=Z;map=Escape;craft=Banana;guild=J", k => k != "Banana");
            Assert.That(m.Get("mount"), Is.EqualTo("X"));
            Assert.That(m.Get("map"), Is.EqualTo("M"));
            Assert.That(m.Get("craft"), Is.EqualTo("N"));
            Assert.That(m.Get("guild"), Is.EqualTo("J"));
        }

        [Test]
        public void Display_ShortensDigitsAndSpace()
        {
            Assert.That(KeyMap.Display("Alpha7"), Is.EqualTo("7"));
            Assert.That(KeyMap.Display("Space"), Is.EqualTo("Espaço"));
            Assert.That(KeyMap.Display("Keypad3"), Is.EqualTo("Num 3"));
            Assert.That(KeyMap.Display("F5"), Is.EqualTo("F5"));
        }
    }
}
