using NUnit.Framework;
using Shredsquatch.Rendering;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>How finely a browser draws (ViewPlan), and when a slow phone steps down (ViewGuard).</summary>
    [TestFixture]
    public class ViewPlanTests
    {
        private const double Most = ViewPlan.MostRatio;

        [TestCase(3, 844, 390, 2.0)]        // phones held sideways
        [TestCase(2.625, 915, 412, 1.9)]
        [TestCase(3, 390, 844, 2.0)]        // and upright
        [TestCase(2, 1180, 820, 1.2)]       // a tablet
        [TestCase(1.5, 844, 390, 1.5)]      // a screen of one and a half
        [TestCase(1, 1280, 800, 1.0)]
        public void OnAPhoneOrTablet_TheRatioIsAsSharpAsItsPixelsAllow(double device, double width, double height, double ratio)
        {
            double got = ViewPlan.Ratio(device, width, height, true, Most, true);
            Assert.AreEqual(ratio, got, 1e-9);
            Assert.LessOrEqual(got * got * width * height, ViewPlan.TouchPixels * 1.0001);
        }

        [TestCase(1, 1920, 1080, 1.0)]
        [TestCase(2, 1280, 720, 2.0)]
        [TestCase(2, 1728, 1117, 1.35)]     // a laptop's fine screen, filled
        [TestCase(2, 2560, 1440, 1.0)]
        public void OnAComputer_ThereIsMoreToSpend(double device, double width, double height, double ratio)
        {
            Assert.AreEqual(ratio, ViewPlan.Ratio(device, width, height, false, Most, true), 1e-9);
        }

        [Test]
        public void TheRatio_IsOneWhereverSomethingIsNotKnown_AndWithSmoothEdgesOff()
        {
            Assert.AreEqual(1, ViewPlan.Ratio(3, 844, 390, true, Most, false));
            foreach (double odd in new[] { 0, -2, double.NaN })
            {
                Assert.AreEqual(1, ViewPlan.Ratio(odd, 844, 390, true, Most, true), "device " + odd);
                Assert.AreEqual(1, ViewPlan.Ratio(3, odd, 390, true, Most, true), "width " + odd);
                Assert.AreEqual(1, ViewPlan.Ratio(3, 844, odd, true, Most, true), "height " + odd);
                Assert.AreEqual(1, ViewPlan.Ratio(3, 844, 390, true, odd, true), "cap " + odd);
            }
            Assert.AreEqual(1, ViewPlan.Ratio(double.PositiveInfinity, double.PositiveInfinity, 390, true, Most, true));
        }

        [Test]
        public void TheRatio_StaysPutWhileThePageMovesAFewPixels()
        {
            // The address bar slides away and back: the same step, so the picture is not made anew
            double at = ViewPlan.Ratio(3, 1024, 700, true, Most, true);
            Assert.AreEqual(at, ViewPlan.Ratio(3, 1024, 702, true, Most, true));
            for (double cap = 1; cap <= 2; cap += 0.125)
            {
                double ratio = ViewPlan.Ratio(3, 400, 300, true, cap, true);
                Assert.LessOrEqual(ratio, cap + 1e-9);
                Assert.AreEqual(0, System.Math.Abs(ratio / ViewPlan.RatioStep - System.Math.Round(ratio / ViewPlan.RatioStep)), 1e-6, "whole steps");
            }
        }

        [Test]
        public void ThePicture_IsMadeForTheSettingAndTheSize()
        {
            Assert.IsTrue(ViewPlan.Wanted(1688, 780, true));
            Assert.IsFalse(ViewPlan.Wanted(1688, 780, false));
            Assert.IsTrue(ViewPlan.Wanted(2560, 1440, true));
            Assert.IsFalse(ViewPlan.Wanted(3840, 2160, true), "a screen that fine needs none");
            Assert.IsFalse(ViewPlan.Wanted(100000, 100000, true), "no overflow");
            Assert.IsFalse(ViewPlan.Wanted(0, 780, true));

            Assert.IsFalse(ViewPlan.MustRemake(800, 600, 800, 600));
            Assert.IsTrue(ViewPlan.MustRemake(800, 600, 600, 800));
            Assert.IsFalse(ViewPlan.MustRemake(800, 600, 0, 0), "a window that is minimised");

            // A phone's picture at its finest: under 50 MB
            Assert.AreEqual(1688L * 780 * 36, ViewPlan.Bytes(1688, 780, ViewPlan.Samples));
            Assert.Less(ViewPlan.Bytes(1688, 780, ViewPlan.Samples), 50L << 20);
        }

        private static void Play(ViewGuard guard, double seconds, int frames, double ratio, bool samples)
        {
            for (int i = 0; i < frames; i++) guard.Frame(seconds, true, ratio, samples);
        }

        private static void Settle(ViewGuard guard) => Play(guard, 0.24, 13, Most, true);

        [Test]
        public void ASlowPhone_StepsDownOneAtATime_AndNeverBackUp()
        {
            var guard = new ViewGuard();
            Assert.AreEqual(Most, guard.Cap);
            Assert.IsTrue(guard.Samples);

            foreach (double cap in new[] { 1.5, 1.0 })
            {
                double had = guard.Cap;
                Settle(guard);
                Play(guard, 0.045, ViewGuard.Frames - 1, had, true);
                Assert.IsFalse(guard.Pending, "one frame short");
                Play(guard, 0.045, 1, had, true);
                Assert.IsTrue(guard.Pending);
                Assert.AreEqual(had, guard.Cap, "it waits to be applied");
                guard.Apply();
                Assert.AreEqual(cap, guard.Cap);
                Assert.IsTrue(guard.Samples);
            }

            Settle(guard);
            Play(guard, 0.045, ViewGuard.Frames, 1, true);
            guard.Apply();
            Assert.AreEqual(1, guard.Cap);
            Assert.IsFalse(guard.Samples, "the last thing to go");

            // Nothing is left to take away, and fast frames give nothing back
            Play(guard, 0.045, 2000, 1, false);
            Assert.IsFalse(guard.Pending);
            Play(guard, 0.016, 2000, 1, false);
            Assert.IsFalse(guard.Pending);
        }

        [Test]
        public void AStep_AlwaysChangesThePicture()
        {
            // A tablet that draws 1.2 has nothing to gain from a cap of 1.5
            var guard = new ViewGuard();
            Settle(guard);
            Play(guard, 0.045, ViewGuard.Frames, 1.2, true);
            guard.Apply();
            Assert.AreEqual(1, guard.Cap);

            // One that draws 1 loses the samples straight away
            guard = new ViewGuard();
            Settle(guard);
            Play(guard, 0.045, ViewGuard.Frames, 1, true);
            guard.Apply();
            Assert.IsFalse(guard.Samples);
        }

        [Test]
        public void ThirtyFramesASecond_IsNotSlow()
        {
            // A phone saving its battery
            var guard = new ViewGuard();
            Play(guard, 1.0 / 30, 5000, Most, true);
            Assert.IsFalse(guard.Pending);
        }

        [Test]
        public void Loading_Menus_AndHitches_AreNotJudged()
        {
            var guard = new ViewGuard();
            for (int i = 0; i < 2000; i++) guard.Frame(0.1, false, Most, true);
            Assert.IsFalse(guard.Pending, "menus");

            // Never long enough at a stretch
            for (int run = 0; run < 20; run++)
            {
                Settle(guard);
                Play(guard, 0.045, ViewGuard.Frames - 1, Most, true);
                if (run % 2 == 0) guard.Frame(0.045, false, Most, true);
                else guard.Restart();
            }
            Assert.IsFalse(guard.Pending, "broken off");

            Settle(guard);
            for (int i = 0; i < 1000; i++) guard.Frame(i % 2 == 0 ? 0.016 : 1.5, true, Most, true);
            Assert.IsFalse(guard.Pending, "hitches");
            foreach (double odd in new[] { 0, -1, double.NaN }) guard.Frame(odd, true, Most, true);
            Assert.IsFalse(guard.Pending);
        }

        [TestCase(false, 0, true)]
        [TestCase(false, 1, false)]
        [TestCase(true, 0, false)]
        [TestCase(true, 2, false)]
        public void AStep_WaitsForTheRunAndTheFingers(bool riding, int fingers, bool may)
        {
            Assert.AreEqual(may, ViewGuard.MayApply(riding, fingers));
        }
    }
}
