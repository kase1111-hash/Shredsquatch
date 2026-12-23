using NUnit.Framework;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The rabbits' distances against the rider's speed: they hear the board, take off and run
    /// ahead further out the faster it comes, in that order, and nothing breaks on a number that
    /// is none.
    /// </summary>
    [TestFixture]
    public class RabbitRulesTests
    {
        private static readonly float[] Odd = { -5f, float.NaN, float.PositiveInfinity, float.NegativeInfinity, 1e9f };

        [Test]
        public void TheFasterTheRider_TheFurtherAheadItRuns_TakesOff_AndSitsUp()
        {
            for (float v = 0f; v < 80f; v += 0.5f)
            {
                Assert.GreaterOrEqual(RabbitRules.Gap(v + 0.5f), RabbitRules.Gap(v), "gap at " + v);
                Assert.GreaterOrEqual(RabbitRules.Trigger(v + 0.5f), RabbitRules.Trigger(v), "trigger at " + v);
                Assert.GreaterOrEqual(RabbitRules.AlertAt(v + 0.5f), RabbitRules.AlertAt(v), "alert at " + v);
            }
        }

        [Test]
        public void ItSitsUpBeforeItTakesOff_AndTakesOffFurtherOutThanItRuns()
        {
            for (float v = 0f; v < 80f; v += 0.5f)
            {
                Assert.Greater(RabbitRules.Trigger(v), RabbitRules.Gap(v) + 2f, "at " + v);
                Assert.Greater(RabbitRules.AlertAt(v), RabbitRules.Trigger(v), "at " + v);
                Assert.That(RabbitRules.Gap(v), Is.InRange(8.5f, 14f), "seen, and never under the board, at " + v);
            }
        }

        [Test]
        public void TheTakeOffLeavesRoomToGetUpToTheRidersSpeed()
        {
            // By the time it runs as fast as the board, the board must not have reached it
            for (float v = 5f; v <= 58f; v += 1f)
            {
                float closed = RabbitRules.ReactSeconds * v + v * v / (2f * RabbitRules.LeadAccel);
                Assert.Greater(RabbitRules.Trigger(v) - closed, RabbitRules.TooClose + 2f, "at " + v);
            }
        }

        [Test]
        public void ItCanAlwaysOutrunTheRider_AndHopsQuickerAndHigherAtSpeed()
        {
            // The board's own top speed is well under it (a boosted dive is about 53 m/s)
            Assert.Greater(RabbitRules.TopSpeed, 55f);
            Assert.Greater(RabbitRules.HopRate(25f), RabbitRules.HopRate(5f));
            Assert.Greater(RabbitRules.HopHeight(25f), RabbitRules.HopHeight(5f));
            Assert.LessOrEqual(RabbitRules.HopHeight(100f), 0.7f, "always between the rider's knee and the snow");
        }

        [Test]
        public void ASpeedThatIsNoNumber_GivesUsableDistances()
        {
            foreach (float v in Odd)
            {
                foreach (float value in new[]
                {
                    RabbitRules.Gap(v), RabbitRules.Trigger(v), RabbitRules.AlertAt(v), RabbitRules.HopRate(v),
                    RabbitRules.HopHeight(v), RabbitRules.LookAhead(v), RabbitRules.SnowAhead(v)
                })
                {
                    Assert.That(value, Is.InRange(0.1f, 100f), "speed " + v);
                }
            }
        }

        [Test]
        public void AThrowLandingWithinFourMetres_IsANearMiss()
        {
            Assert.IsTrue(RabbitRules.IsNearMiss(3f, 0f, 2f));
            Assert.IsTrue(RabbitRules.IsNearMiss(0f, 0f, -3.9f));
            Assert.IsFalse(RabbitRules.IsNearMiss(3f, 0f, 3f));
            Assert.IsFalse(RabbitRules.IsNearMiss(0f, 5f, 0f));
            Assert.IsFalse(RabbitRules.IsNearMiss(float.NaN, 0f, 0f));
        }

        [Test]
        public void FromBoltToGone_IsUnderTwoSeconds()
        {
            Assert.LessOrEqual(RabbitRules.BoltSeconds + RabbitRules.DiveSeconds, 1.8f);
            Assert.Less(RabbitRules.BoltUnseenSeconds, RabbitRules.BoltSeconds);
        }
    }
}
