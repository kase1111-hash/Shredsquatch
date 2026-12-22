using System;
using NUnit.Framework;
using Shredsquatch.Tracks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>How much dust a board raises, by speed, by what it does and by the snow, and how much of the picture it may take.</summary>
    [TestFixture]
    public class SnowDustRulesTests
    {
        private const float Lean = 45f;

        [TestCase(DustSurface.None)]
        [TestCase(DustSurface.Ice)]
        public void NothingOffTheLooseSnow(DustSurface surface)
        {
            Assert.AreEqual(0f, SnowDustRules.Rate(120f, Lean, 1f, false, surface));
            Assert.AreEqual(0f, SnowDustRules.Rate(120f, 0f, 0f, true, surface));
            Assert.AreEqual(0f, SnowDustRules.SlideRate(20f, surface));
            Assert.AreEqual(0, SnowDustRules.LandingPuffs(2f, surface, false));
        }

        [Test]
        public void ASlowBoardRaisesNone_AndABrokenSpeedNeither()
        {
            Assert.AreEqual(0f, SnowDustRules.Rate(0f, Lean, 1f, true, DustSurface.Powder));
            Assert.AreEqual(0f, SnowDustRules.Rate(SnowDustRules.CarveFromKmh, Lean, 1f, true, DustSurface.Powder));
            Assert.AreEqual(0f, SnowDustRules.Rate(SnowDustRules.FlatFromKmh, 0f, 0f, false, DustSurface.Powder), 1e-4f);
            Assert.AreEqual(0f, SnowDustRules.Rate(float.NaN, 0f, 0f, false, DustSurface.Powder));
        }

        [TestCase(40f)]
        [TestCase(80f)]
        [TestCase(140f)]
        public void ACarveRaisesMoreThanRunningFlat_ADeepOneMore_AndPowderMoreThanAGroomedRun(float kmh)
        {
            float flat = SnowDustRules.Rate(kmh, 0f, 0f, false, DustSurface.Powder);
            float carve = SnowDustRules.Rate(kmh, Lean, 0f, false, DustSurface.Powder);
            float deep = SnowDustRules.Rate(kmh, Lean, 1f, false, DustSurface.Powder);
            Assert.Greater(flat, 0f);
            Assert.Greater(carve, flat * 1.1f);
            Assert.Greater(deep, carve * 1.05f);
            Assert.AreEqual(carve, SnowDustRules.Rate(kmh, -Lean, 0f, false, DustSurface.Powder), 1e-4f, "either way");
            Assert.AreEqual(deep * SnowDustRules.GroomedShare, SnowDustRules.Rate(kmh, Lean, 1f, false, DustSurface.Groomed), 1e-3f);
            Assert.Greater(SnowDustRules.Rate(kmh, 0f, 0f, true, DustSurface.Powder), flat, "a brake skids");
        }

        [Test]
        public void ItIsThrownToTheOutsideOfTheTurn()
        {
            Assert.AreEqual(0f, SnowDustRules.Side(0f));
            Assert.AreEqual(CarveSprayRules.Side(Lean), SnowDustRules.Side(Lean));
            Assert.AreEqual(-SnowDustRules.Side(Lean), SnowDustRules.Side(-Lean));
        }

        // A second is a second at any frame rate
        [Test]
        public void TheFrameRateDoesNotChangeHowMuch()
        {
            float rate = SnowDustRules.Rate(80f, Lean, 0f, false, DustSurface.Powder);
            int at60 = Count(rate, 60);
            Assert.AreEqual(rate * 5f, at60, 1.5f);
            Assert.AreEqual(at60, Count(rate, 30), 1);
            Assert.AreEqual(at60, Count(rate, 240), 1);
        }

        private static int Count(float rate, int fps)
        {
            float due = 0f;
            int count = 0;
            for (int i = 0; i < fps * 5; i++) count += CarveSprayRules.Due(ref due, rate, 1f / fps);
            return count;
        }

        // A plume as long as its puffs live fits the pool, so none is cut off while it is still thick
        [Test]
        public void ThePoolHoldsTheThickestPlume()
        {
            float most = SnowDustRules.Rate(200f, Lean, 1f, false, DustSurface.Powder);
            float life = 0.5f * (SnowDustRules.LifeMin + SnowDustRules.LifeMax);
            Assert.LessOrEqual(most * life, SnowDustRules.Capacity * 1.02f);
            Assert.LessOrEqual(most * SnowDustRules.LightRate * life, SnowDustRules.LightCapacity * 1.02f);
        }

        [Test]
        public void APuffComesInSoftlyAndGoesOutToNothing()
        {
            Assert.AreEqual(0f, SnowDustRules.AlphaAt(0f, 1f));
            Assert.AreEqual(1f, SnowDustRules.AlphaAt(0.2f, 1f), 1e-4f);
            Assert.AreEqual(0f, SnowDustRules.AlphaAt(1f, 1f));
            Assert.Less(SnowDustRules.AlphaAt(0.98f, 1f), 0.02f);
            Assert.AreEqual(0f, SnowDustRules.AlphaAt(0.1f, 0f));

            float last = 0f;
            for (int i = 0; i <= 20; i++)
            {
                float size = SnowDustRules.SizeAt(0.3f, 1.3f, i / 20f);
                Assert.GreaterOrEqual(size, last);
                last = size;
            }
            Assert.AreEqual(1.3f, last, 1e-4f);
        }

        [Test]
        public void ALongerAirLandsInMoreDust_FewerOnAPhone_AndAHopInNone()
        {
            Assert.AreEqual(0, SnowDustRules.LandingPuffs(0.2f, DustSurface.Powder, false));
            Assert.AreEqual(6, SnowDustRules.LandingPuffs(0.25f, DustSurface.Powder, false));
            Assert.AreEqual(20, SnowDustRules.LandingPuffs(3f, DustSurface.Powder, false));
            Assert.LessOrEqual(SnowDustRules.LandingPuffs(3f, DustSurface.Powder, true), 12);
            Assert.Greater(SnowDustRules.CrashPuffs(100f, false), SnowDustRules.CrashPuffs(20f, false));
            Assert.Greater(SnowDustRules.CrashPuffs(60f, false), SnowDustRules.CrashPuffs(60f, true));
        }

        [Test]
        public void OnlyWhatIsInThePictureCounts()
        {
            float tan = 0.767f, aspect = 16f / 9f;
            float ahead = SnowDustRules.ScreenShare(1f, 5f, 0f, 0f, tan, aspect);
            Assert.AreEqual(1f / (4f * 25f * tan * tan * aspect), ahead, 1e-4f);
            Assert.AreEqual(0f, SnowDustRules.ScreenShare(1f, -5f, 0f, 0f, tan, aspect), "behind the lens");
            Assert.AreEqual(0f, SnowDustRules.ScreenShare(1f, 5f, 20f, 0f, tan, aspect), "out to the side");
            Assert.AreEqual(ahead * 0.5f, SnowDustRules.ScreenShare(1f, 5f, 0f, 5f * tan, tan, aspect), 1e-4f, "half over the top");
            Assert.AreEqual(1f, SnowDustRules.ScreenShare(100f, 2f, 0f, 0f, tan, aspect), 1e-4f, "never more than the whole");
            Assert.Less(SnowDustRules.FillLimit(true), SnowDustRules.FillLimit(false));
        }
    }
}
