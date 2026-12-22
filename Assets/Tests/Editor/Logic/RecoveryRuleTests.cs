using NUnit.Framework;
using Shredsquatch.Core;

namespace Shredsquatch.Tests
{
    /// <summary>A recovery ends the run, so it takes a fault that goes on.</summary>
    public class RecoveryRuleTests
    {
        // Exceptions at an even pace. The time of the first recovery, or -1
        private static double FirstRecovery(RecoveryRule rule, double from, double to, double every)
        {
            for (double now = from; now <= to; now += every)
            {
                if (rule.Add(now)) return now;
            }
            return -1.0;
        }

        [Test]
        public void ABurstAtOneMoment_IsLetBe()
        {
            var rule = new RecoveryRule();
            for (int i = 0; i < 200; i++) Assert.IsFalse(rule.Add(5.0 + i * 0.001), "exception " + i);
            Assert.AreEqual(0, rule.Recoveries);
        }

        [Test]
        public void AFaultOnEveryFrame_RecoversAfterTwoSeconds()
        {
            double at = FirstRecovery(new RecoveryRule(), 100.0, 110.0, 1.0 / 60.0);
            Assert.That(at, Is.InRange(102.0, 102.1));
        }

        [Test]
        public void NowAndThen_IsLetBe()
        {
            Assert.AreEqual(-1.0, FirstRecovery(new RecoveryRule(), 0.0, 600.0, 3.0));
        }

        [Test]
        public void AFaultThatComesBack_RecoversOnceAMinuteAtMost_AndThreeTimesInAll()
        {
            var rule = new RecoveryRule();
            double last = double.NegativeInfinity;
            for (double now = 0.0; now < 900.0; now += 0.05)
            {
                if (!rule.Add(now)) continue;
                Assert.GreaterOrEqual(now - last, RecoveryRule.Rest);
                last = now;
            }
            Assert.AreEqual(RecoveryRule.Most, rule.Recoveries);
        }

        [Test]
        public void OneThatWasForgotten_DoesNotCount()
        {
            var rule = new RecoveryRule();
            for (int i = 0; i < 4; i++) Assert.IsFalse(rule.Add(i));
            rule.Forget();
            Assert.AreEqual(0, rule.Recent);
            Assert.IsFalse(rule.Add(4.0));
        }
    }
}
