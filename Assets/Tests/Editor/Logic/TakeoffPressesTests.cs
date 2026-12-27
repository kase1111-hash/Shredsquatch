using System;
using NUnit.Framework;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// A flip, spin or rodeo key pushed together with the jump's release turns the rider at once; one held for
    /// longer was tucking, braking or carving and waits to be let go.
    /// </summary>
    [TestFixture]
    public class TakeoffPressesTests
    {
        private const float Dt = 1f / 60f;

        // Which way is held: forward, back, left bumper, right bumper, steer left, steer right
        private enum Way { Forward, Back, Left, Right, SteerLeft, SteerRight }

        /// <summary>
        /// A ride of two seconds: the way pushed at pressAt, the jump let go at letGoAt and the air at airAt (s), the clocks last fed
        /// lag frames before it. Whether it turns the rider as the air begins.
        /// </summary>
        private static bool Turns(Way way, float pressAt, float letGoAt, float airAt, int lag = 0)
        {
            var presses = new TakeoffPresses();
            int air = (int)Math.Round(airAt / Dt);
            for (int i = 0; i <= air - lag; i++)
            {
                bool on = i >= (int)Math.Round(pressAt / Dt);
                presses.Feed(Axis(way, on), on && way == Way.Left, on && way == Way.Right, Steer(way, on), 100f + i * Dt);
            }

            var guard = new FlipGuard();
            guard.Arm(Axis(way, true), way == Way.Left, way == Way.Right);
            presses.Free(ref guard, 100f + airAt, 100f + letGoAt);
            switch (way)
            {
                case Way.Forward: return guard.Push(1f) == 1;
                case Way.Back: return guard.Push(-1f) == -1;
                case Way.Left: return guard.Rodeo(true, false) == -1;
                case Way.Right: return guard.Rodeo(false, true) == 1;
                default: return presses.SteerFresh(Steer(way, true), 100f + airAt, 100f + letGoAt);
            }
        }

        private static float Axis(Way way, bool on) => !on ? 0f : way == Way.Forward ? 1f : way == Way.Back ? -1f : 0f;
        private static float Steer(Way way, bool on) => !on ? 0f : way == Way.SteerLeft ? -1f : way == Way.SteerRight ? 1f : 0f;

        [Test]
        public void PushedWithTheJumpsRelease_ItTurnsTheRider_EveryWay()
        {
            foreach (Way way in Enum.GetValues(typeof(Way)))
            {
                Assert.IsTrue(Turns(way, 1.5f, 1.5f, 1.5f), way + " in the same frame");
                Assert.IsTrue(Turns(way, 1.5f, 1.5f, 1.5f, 1), way + " in the same frame, not seen by the clocks yet");
                Assert.IsTrue(Turns(way, 1.3f, 1.5f, 1.5f), way + " 0.2 s before");
                Assert.IsTrue(Turns(way, 1.3f, 1.5f, 1.5f, 1), way + " 0.2 s before, a frame behind");
                Assert.IsFalse(Turns(way, 1.1f, 1.5f, 1.5f), way + " held for 0.4 s was no trick");
                Assert.IsFalse(Turns(way, 0f, 1.5f, 1.5f), way + " held all the way");
            }
        }

        [Test]
        public void WhileTheJumpWaitsForTheLip_APushStillCounts()
        {
            foreach (Way way in Enum.GetValues(typeof(Way)))
            {
                Assert.IsTrue(Turns(way, 1.05f, 1f, 1.5f), way + " just after letting go, 0.45 s before the lip");
                Assert.IsFalse(Turns(way, 0.95f, 1f, 1.5f), way + " just before letting go, over 0.3 s from the lip");
                Assert.IsTrue(Turns(way, 1.25f, 1f, 1.5f), way + " on the way up");
            }
        }

        [Test]
        public void OffARail_ABalanceCorrection_IsNoSpin()
        {
            var presses = new TakeoffPresses();
            for (int i = 0; i <= 60; i++) presses.Feed(0f, false, false, i >= 48 ? 1f : 0f, i * Dt);   // 0.2 s before
            Assert.IsTrue(presses.SteerFresh(1f, 1f, 1f), "off the snow it was pushed for the jump");
            Assert.IsFalse(presses.SteerFresh(1f, 1f, 1f, true), "off a rail it was the balance");

            presses = new TakeoffPresses();
            for (int i = 0; i <= 60; i++) presses.Feed(0f, false, false, i >= 57 ? 1f : 0f, i * Dt);   // with the release
            Assert.IsTrue(presses.SteerFresh(1f, 1f, 1f, true));
            Assert.IsTrue(presses.SteerFresh(1f, 1.4f, 0.9f, true), "or after it, while the jump waited");
        }

        [Test]
        public void OnlyThePushedWay_IsLetThrough()
        {
            // Tucking for a second and a rodeo pushed for the jump: the rodeo goes, the flip waits
            var presses = new TakeoffPresses();
            for (int i = 0; i <= 60; i++) presses.Feed(1f, false, i >= 55, 0.9f, i * Dt);
            var guard = new FlipGuard();
            guard.Arm(1f, false, true);
            presses.Free(ref guard, 1f, 1f);
            Assert.AreEqual(1, guard.Rodeo(false, true));
            Assert.AreEqual(0, guard.Push(1f));
            Assert.IsFalse(presses.SteerFresh(0.9f, 1f, 1f), "nor does the carve spin");
            Assert.IsTrue(presses.SteerFresh(-0.9f, 1f, 1f), "thrown over to the other side this frame");
        }

        [Test]
        public void AStickThatTremblesOnTheLine_IsOnePush()
        {
            var clock = new PressClock();
            for (int i = 0; i < 60; i++) clock.Feed(i % 2 == 0 ? 0.31f : 0.27f, i * Dt);
            Assert.IsTrue(clock.Down);
            Assert.AreEqual(0f, clock.Since);
            Assert.IsFalse(clock.Fresh(1f, 1f));
            clock.Feed(0.2f, 1f);
            Assert.IsFalse(clock.Down);
            clock.Feed(float.NaN, 1.1f);
            Assert.IsFalse(clock.Down);
            clock.Feed(1f, 1.2f);
            Assert.AreEqual(1.2f, clock.Since);
        }
    }
}
