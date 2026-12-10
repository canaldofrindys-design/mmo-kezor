// GDD: design/gdd/movimento-e-camera.md (arrancada, freio e virada com peso do herói; o servidor decide tudo).
using Kezor.Core;
using Kezor.Core.Characters;
using Kezor.Core.Net;
using Kezor.Core.Server;
using NUnit.Framework;

namespace Kezor.Tests
{
    public class HeroMovementTests
    {
        private const float Dt = 0.05f;

        private static (GameServer gs, Character c) OutsideTown()
        {
            var gs = new GameServer(new SystemRandom(42), options: new ServerOptions { AllowGm = true, EventFirstDelay = 99999 });
            gs.Handle(1, "CREATE Corredor GUA");
            var c = gs.GetCharacter(1)!;
            c.X = gs.Map.SafeX + gs.Map.SafeRadius + 4f; c.Z = gs.Map.SafeZ;   // fora da área segura, estrada do portão leste
            return (gs, c);
        }

        private static float Ticks(GameServer gs, Character c, int n)
        {
            float x0 = c.X;
            for (int i = 0; i < n; i++) gs.Tick(Dt);
            return c.X - x0;
        }

        [Test]
        public void StartsSlow_ReachesFullSpeedInAboutAThirdOfASecond()
        {
            var (gs, c) = OutsideTown();
            gs.Handle(1, $"MOVE {Protocol.F(c.X + 40)} {Protocol.F(c.Z)}");
            float first = Ticks(gs, c, 1);
            Assert.That(first, Is.LessThan(c.MoveSpeed * Dt * 0.25f), "primeiro tick: arrancada");
            Ticks(gs, c, 8);                                     // 0,45 s no total
            float cruise = Ticks(gs, c, 1);
            Assert.AreEqual(c.MoveSpeed * Dt, cruise, 0.002f, "depois de ~0,31 s corre na velocidade cheia");
        }

        [Test]
        public void BrakesNearTheDestination_AndStopsOnIt()
        {
            var (gs, c) = OutsideTown();
            float tx = c.X + 12f;
            gs.Handle(1, $"MOVE {Protocol.F(tx)} {Protocol.F(c.Z)}");
            while (tx - c.X > 0.3f) gs.Tick(Dt);
            float near = Ticks(gs, c, 1);
            Assert.That(near, Is.LessThan(c.MoveSpeed * Dt * 0.6f), "a 0,3 m do fim já freou");
            Ticks(gs, c, 20);
            Assert.AreEqual(tx, c.X, 0.06f);
        }

        [Test]
        public void SharpTurn_LosesSpeed_ButAGentleOneDoesNot()
        {
            var (gs, c) = OutsideTown();
            gs.Handle(1, $"MOVE {Protocol.F(c.X + 40)} {Protocol.F(c.Z)}");
            Ticks(gs, c, 12);                                    // correndo cheio para +X
            gs.Handle(1, $"MOVE {Protocol.F(c.X - 40)} {Protocol.F(c.Z)}");   // meia-volta
            float back = -Ticks(gs, c, 1);
            Assert.That(back, Is.LessThan((c.MoveSpeed * GameServer.HeroTurnKeep + GameServer.HeroAccel * Dt) * Dt + 0.005f));   // freou na virada
            Assert.That(back, Is.LessThan(c.MoveSpeed * Dt * 0.8f));   // 55% + um tick de arrancada (a 5 m/s, ~77%)

            var (gs2, c2) = OutsideTown();
            gs2.Handle(1, $"MOVE {Protocol.F(c2.X + 40)} {Protocol.F(c2.Z)}");
            Ticks(gs2, c2, 12);
            float z0 = c2.Z, x0 = c2.X;
            gs2.Handle(1, $"MOVE {Protocol.F(c2.X + 30)} {Protocol.F(c2.Z + 10)}");   // curva leve (~18°)
            gs2.Tick(Dt);
            float step = MathK.Dist(x0, z0, c2.X, c2.Z);
            Assert.AreEqual(c2.MoveSpeed * Dt, step, 0.002f);
        }

        [Test]
        public void StoppingForATick_RestartsFromRest()
        {
            var (gs, c) = OutsideTown();
            gs.Handle(1, $"MOVE {Protocol.F(c.X + 3)} {Protocol.F(c.Z)}");
            Ticks(gs, c, 40);                                    // chegou e ficou parado
            gs.Handle(1, $"MOVE {Protocol.F(c.X + 20)} {Protocol.F(c.Z)}");
            float first = Ticks(gs, c, 1);
            Assert.That(first, Is.LessThan(c.MoveSpeed * Dt * 0.25f));
        }

        [Test]
        public void DistanceFromRest_MatchesTheFormula()
        {
            float top = ClassDefinition.BaseRunSpeed;
            Assert.AreEqual(top - top * top / (2f * GameServer.HeroAccel), GameServer.DistanceFromRest(top, 1f), 1e-4f);
            Assert.AreEqual(0.5f * GameServer.HeroAccel * 0.01f, GameServer.DistanceFromRest(top, 0.1f), 1e-4f);
        }
    }
}
