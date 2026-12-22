using NUnit.Framework;
using Shredsquatch.Audio;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The frame rate limit: what the settings can pick, what the engine is told for each limit on
    /// real screens, the FPS counter's number, and the sound making's share of a short frame.
    /// </summary>
    [TestFixture]
    public class FrameRateTests
    {
        [Test]
        public void TheLimits_Are60And120And240_And60UntilPicked()
        {
            Assert.AreEqual(new[] { 60, 120, 240 }, FrameRateRules.Limits);
            Assert.AreEqual(60, FrameRateRules.Default);
            foreach (int limit in FrameRateRules.Limits) Assert.AreEqual(limit, FrameRateRules.Resolve(limit));
            foreach (int odd in new[] { 0, -1, 30, 59, 144, 100000, int.MinValue }) Assert.AreEqual(60, FrameRateRules.Resolve(odd), odd + " saved");
        }

        [Test]
        public void Next_GoesRoundBothWays()
        {
            Assert.AreEqual(120, FrameRateRules.Next(60, 1));
            Assert.AreEqual(240, FrameRateRules.Next(120, 1));
            Assert.AreEqual(60, FrameRateRules.Next(240, 1));
            Assert.AreEqual(240, FrameRateRules.Next(60, -1));
            Assert.AreEqual(60, FrameRateRules.Next(120, -1));
            Assert.AreEqual(120, FrameRateRules.Next(7, 1), "anything else counts as 60");
        }

        // The screen waits: its rate, or a whole share of it, is the limit
        [TestCase(60, 60.0, 1)]
        [TestCase(60, 59.94, 1)]
        [TestCase(60, 60.1, 1)]
        [TestCase(60, 119.88, 2)]
        [TestCase(60, 120.0, 2)]
        [TestCase(60, 180.0, 3)]
        [TestCase(60, 239.76, 4)]
        [TestCase(120, 119.88, 1)]
        [TestCase(120, 240.0, 2)]
        [TestCase(120, 360.0, 3)]
        [TestCase(240, 239.76, 1)]
        [TestCase(240, 480.0, 2)]
        public void Plan_WaitsForTheScreen_WhereItsRateFits(int limit, double screen, int vSyncs)
        {
            FramePlan plan = FrameRateRules.Plan(limit, screen, true);
            Assert.AreEqual(vSyncs, plan.VSyncCount);
            Assert.AreEqual(-1, plan.TargetFrameRate);
        }

        // It does not fit, or would take more than the four frames the engine can wait
        [TestCase(60, 75.0)]
        [TestCase(60, 143.98)]
        [TestCase(60, 165.0)]
        [TestCase(60, 360.0)]
        [TestCase(120, 60.0)]
        [TestCase(120, 143.98)]
        [TestCase(120, 165.0)]
        [TestCase(240, 60.0)]
        [TestCase(240, 143.98)]
        [TestCase(60, 0.0)]
        [TestCase(60, -1.0)]
        [TestCase(60, double.NaN)]
        [TestCase(60, double.PositiveInfinity)]
        public void Plan_KeepsTheTimeItself_Elsewhere(int limit, double screen)
        {
            FramePlan plan = FrameRateRules.Plan(limit, screen, true);
            Assert.AreEqual(0, plan.VSyncCount);
            Assert.AreEqual(limit, plan.TargetFrameRate);
        }

        [Test]
        public void Plan_NeverDrawsMoreThanTwoPercentOverTheLimit()
        {
            foreach (int limit in FrameRateRules.Limits)
            {
                for (double screen = 24.0; screen <= 600.0; screen += 0.37)
                {
                    FramePlan plan = FrameRateRules.Plan(limit, screen, true);
                    Assert.That(plan.VSyncCount, Is.InRange(0, 4), "all the engine takes");
                    double rate = plan.VSyncCount > 0 ? screen / plan.VSyncCount : plan.TargetFrameRate;
                    Assert.LessOrEqual(rate, limit * 1.0201, limit + " on a screen of " + screen);
                }
            }
        }

        [Test]
        public void Plan_OnAPhone_OnlySetsTheRate_AndInABrowserThePageKeepsTheTime()
        {
            FramePlan phone = FrameRateRules.Plan(60, 120.0, false);
            Assert.AreEqual(0, phone.VSyncCount);
            Assert.AreEqual(60, phone.TargetFrameRate);

            // One frame for each the page gives: a target would take the engine off the screen's time
            FramePlan page = FrameRateRules.PagePlan();
            Assert.AreEqual(1, page.VSyncCount);
            Assert.AreEqual(-1, page.TargetFrameRate);
        }

        [Test]
        public void TheCounter_ShowsTheRate_TwiceASecond_AndOnlySaysSoWhenItChanges()
        {
            foreach (int rate in new[] { 30, 60, 120, 240 })
            {
                var meter = new FpsMeter();
                Assert.AreEqual(-1, meter.Shown);
                int changes = 0;
                for (int i = 0; i < rate * 10; i++)
                {
                    if (meter.Add(1.0 / rate)) changes++;
                }
                Assert.AreEqual(rate, meter.Shown);
                Assert.AreEqual(1, changes, "a steady rate is written once");
            }
        }

        [Test]
        public void TheCounter_AveragesHitches_AndStartsOverAfterAPause()
        {
            var meter = new FpsMeter();
            for (int i = 0; i < 24; i++) meter.Add(1.0 / 60.0);
            Assert.IsTrue(meter.Add(0.1), "0.5 s with a hitch in it");
            Assert.AreEqual(50, meter.Shown);

            // A hidden page: a long frame that was no frame
            Assert.IsFalse(meter.Add(42.0));
            Assert.AreEqual(50, meter.Shown);
            Assert.IsFalse(meter.Add(0.0));
            Assert.IsFalse(meter.Add(double.NaN));
            Assert.IsFalse(meter.Add(-1.0));

            meter.Reset();
            Assert.AreEqual(-1, meter.Shown);
            for (int i = 0; i < 100000; i++) meter.Add(1e-5);
            Assert.AreEqual(FpsMeter.Most, meter.Shown, "never more than fits its box");
        }

        [Test]
        public void MakingSounds_TakesTheSameShareOfEverySecond_FromSixtyUp()
        {
            Assert.AreEqual(4f, SynthBudget.Milliseconds(4f, 1f / 60f), 1e-5f);
            Assert.AreEqual(4f, SynthBudget.Milliseconds(4f, 1f / 30f), 1e-5f, "never more in a frame than it was set to");
            Assert.AreEqual(2f, SynthBudget.Milliseconds(4f, 1f / 120f), 1e-5f);
            Assert.AreEqual(1f, SynthBudget.Milliseconds(4f, 1f / 240f), 1e-5f);
            Assert.AreEqual(0.8f, SynthBudget.Milliseconds(4f, 0f), 1e-5f, "always some, or the sounds never come");
            Assert.AreEqual(4f, SynthBudget.Milliseconds(4f, float.NaN), 1e-5f);
        }
    }
}
