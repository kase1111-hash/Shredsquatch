using NUnit.Framework;
using Shredsquatch.Modes;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>Storm Mode at a cliff's lip (CliffLull): no gust starts from above the lip until the rider has landed.</summary>
    [TestFixture]
    public class CliffLullTests
    {
        private const float Dt = 1f / 60f;

        [Test]
        public void Holds_ThroughTheAir_UntilTheLanding()
        {
            var lull = new CliffLull();
            Assert.AreEqual(1f, lull.Step(false, true, Dt));
            Assert.IsFalse(lull.Held);

            for (int i = 0; i < 90; i++) lull.Step(true, true, Dt);
            Assert.IsTrue(lull.Held);
            Assert.AreEqual(CliffLull.LeastShare, lull.Share, 1e-4f);

            // Out over the landing, past where the lip's own ground ends
            for (int i = 0; i < 60; i++) lull.Step(false, false, Dt);
            Assert.IsTrue(lull.Held, "still in the air");
            Assert.AreEqual(CliffLull.LeastShare, lull.Share, 1e-4f);

            lull.Step(false, true, Dt);
            Assert.IsFalse(lull.Held);
            Assert.Less(lull.Share, 0.3f, "the wind comes back by degrees");
            for (int i = 0; i < 90; i++) lull.Step(false, true, Dt);
            Assert.AreEqual(1f, lull.Share, 1e-4f);
        }

        [Test]
        public void AnyOtherJump_ChangesNothing_AndResetLetsGo()
        {
            var lull = new CliffLull();
            for (int i = 0; i < 60; i++) Assert.AreEqual(1f, lull.Step(false, false, Dt));
            lull.Step(true, true, Dt);
            lull.Step(true, true, 0f);
            Assert.IsTrue(lull.Held);
            lull.Reset();
            Assert.IsFalse(lull.Held);
            Assert.AreEqual(1f, lull.Share);
        }

        [Test]
        public void WhileHeld_NoGustStarts_AndOneBlowingDiesAway()
        {
            // As StormDirector steps the two
            var lull = new CliffLull();
            var wind = new WindModel(42);
            while (wind.Phase != GustPhase.Blowing || wind.Strength < 0.3f) wind.Step(Dt, 4f);

            WindRider rider = WindRider.Standing(30f);
            float before = System.Math.Abs(wind.Push());
            for (int i = 0; i < 60 * 30; i++)
            {
                float share = lull.Step(true, true, Dt);
                bool blowing = wind.Phase == GustPhase.Blowing;
                if (blowing || !lull.Held) wind.Step(Dt, 4f, rider);
                else wind.Hold(Dt, rider);
                Assert.IsFalse(wind.WarningStarted || wind.GustStarted);
                if (i == 70) Assert.LessOrEqual(System.Math.Abs(wind.Push() * share), WindTuning.Normal.GustPush * CliffLull.LeastShare + 1e-4f);
            }
            Assert.Greater(before, 0f);
            Assert.AreEqual(GustPhase.Calm, wind.Phase);
            Assert.AreEqual(0f, wind.Push(), "nor does the steady wind blow over a lip");
        }
    }
}
