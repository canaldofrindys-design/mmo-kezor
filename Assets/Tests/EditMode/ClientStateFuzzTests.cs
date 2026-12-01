// Cliente robusto (ADR-0004): uma linha do servidor truncada, de versão diferente ou corrompida não pode lançar exceção no
// ClientState (no Unity isso pararia o laço que lê a rede e o jogo congelaria).
using System;
using System.Linq;
using System.Text;
using Kezor.Core.Net;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class ClientStateFuzzTests
    {
        private static readonly string[] Heads = { "@ASC", "@EV", "@GUILD", "@INV", "@ME", "@PSHOP", "@RANK", "@S", "@TRADE", "@VAULT", "@WELCOME", "@BYE", "@X" };
        private static readonly string[] Pieces =
            { "", ";", "|", ",", ":", "~", "-", "+", "=", "0", "1", "-1", "999999999999", "abc", "NaN", "1.5", "1,5", "M", "T", "CLOSE",
              "TRADEREQ", "DMG", "KILL", "LEVEL", "DROP", "Ana", "@", " ", "\t", "é" };

        [Test]
        public void GarbageServerLines_NeverThrow()
        {
            // Arrange: sequência fixa de linhas montadas com pedaços de protocolo
            var rng = new Random(77);
            var state = new ClientState();

            // Act + Assert
            for (int i = 0; i < 50000; i++)
            {
                var sb = new StringBuilder(Heads[rng.Next(Heads.Length)]);
                if (rng.Next(4) != 0) sb.Append(' ');
                int n = rng.Next(12);
                for (int k = 0; k < n; k++) sb.Append(Pieces[rng.Next(Pieces.Length)]);
                var line = sb.ToString();
                try { state.Process(line); }
                catch (Exception e) { Assert.Fail($"{e.GetType().Name} em '{line}': {e.Message}\n{e.StackTrace}"); }
            }
        }
        [Test]
        public void BrokenSnapshot_IsCountedAndAsksForTheWorldAgain()
        {
            // Arrange
            var state = new ClientState();

            // Act: @S truncado no meio de um número, depois uma resposta normal
            state.Process("@S +12;abc");
            state.Process("OK pong");

            // Assert
            Assert.AreEqual(1, state.BadLines);
            Assert.AreEqual("@S +12;abc", state.LastBadLine);
            Assert.IsTrue(state.RefreshWanted, "pede REFRESH para ressincronizar");
            Assert.AreEqual(0, state.UnknownIds, "linha quebrada não conta como id desconhecido");
            Assert.AreEqual("OK pong", state.LastReply);
        }
    }
}
