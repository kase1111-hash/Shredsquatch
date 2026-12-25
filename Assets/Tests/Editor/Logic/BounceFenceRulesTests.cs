using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>What a solid fence does to a rider (BounceFenceRules): which angles bounce and which wreck, and where a bounce goes.</summary>
    [TestFixture]
    public class BounceFenceRulesTests
    {
        // A fence straight down the hill at x = 0, met from its +x side at this angle and speed
        private static FenceMeeting Meet(Difficulty difficulty, float kmh, float angle, bool canWreck = true, bool bike = false, float slant = 0f)
        {
            double r = (slant - angle) * Math.PI / 180, a = slant * Math.PI / 180;
            float v = kmh / 3.6f;
            float ax = (float)Math.Sin(a), az = (float)Math.Cos(a);
            return BounceFenceRules.Meet(difficulty, canWreck, bike, v * (float)Math.Sin(r), v * (float)Math.Cos(r), kmh,
                az, 0f, -ax, ax, az, az * 0.6f, -ax * 0.6f);
        }

        [TestCase(Difficulty.Easy, 60f, 66f)]
        [TestCase(Difficulty.Easy, 100f, 33f)]
        [TestCase(Difficulty.Normal, 60f, 42f)]
        [TestCase(Difficulty.Normal, 80f, 30f)]
        [TestCase(Difficulty.Normal, 120f, 19f)]
        [TestCase(Difficulty.Hard, 60f, 36f)]
        [TestCase(Difficulty.Hard, 80f, 26f)]
        [TestCase(Difficulty.Hard, 120f, 17f)]
        [TestCase(Difficulty.Extreme, 60f, 28f)]
        [TestCase(Difficulty.Extreme, 80f, 20f)]
        [TestCase(Difficulty.Extreme, 120f, 13f)]
        public void TheAngleThatWrecks(Difficulty difficulty, float kmh, float angle)
        {
            Assert.AreEqual(angle, BounceFenceRules.WreckAngle(difficulty, kmh), 1f);
            Assert.AreEqual(FenceHit.Bounce, Meet(difficulty, kmh, angle - 2f).Hit);
            Assert.AreEqual(FenceHit.Wreck, Meet(difficulty, kmh, angle + 2f).Hit);
            Assert.AreEqual(FenceHit.Bounce, Meet(difficulty, kmh, angle + 2f, canWreck: false).Hit, "while they flash after a fall");
        }

        [Test]
        public void SlowlyNothingWrecks()
        {
            foreach (Difficulty difficulty in new[] { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard })
            {
                Assert.AreEqual(90f, BounceFenceRules.WreckAngle(difficulty, 30f));
                Assert.AreEqual(FenceHit.Bounce, Meet(difficulty, 34f, 89f).Hit);
            }
            Assert.AreEqual(90f, BounceFenceRules.WreckAngle(Difficulty.Extreme, 25f), "nor on Extreme, more slowly");
            Assert.AreEqual(FenceHit.Bounce, Meet(Difficulty.Extreme, 27f, 89f).Hit);
        }

        [Test]
        public void ABounce_LeavesTheFence_StillGoingDown_AndNeverFaster()
        {
            foreach (float slant in new[] { -30f, 0f, 30f })
            {
                for (float kmh = 15f; kmh <= 120f; kmh += 15f)
                {
                    for (float angle = 2f; angle < BounceFenceRules.WreckAngle(Difficulty.Normal, kmh); angle += 4f)
                    {
                        FenceMeeting met = Meet(Difficulty.Normal, kmh, angle, slant: slant);
                        string at = $"{kmh} km/h at {angle} degrees, fence {slant}";
                        Assert.Greater(met.AwayX, 0.8f, at + ": off to its own side");
                        if (met.Hit == FenceHit.Slide)
                        {
                            Assert.Less(met.IntoKmh, BounceFenceRules.SlideKmh, at);
                            continue;
                        }
                        Assert.AreEqual(FenceHit.Bounce, met.Hit, at);
                        Assert.That(met.Heading - slant, Is.InRange(BounceFenceRules.OutLeast - 0.01f, BounceFenceRules.OutMost + 0.01f), at);
                        Assert.That(met.Push, Is.InRange(BounceFenceRules.PushLeast, BounceFenceRules.PushMost), at);
                        Assert.LessOrEqual(met.SpeedKmh, kmh, at);
                        Assert.Greater(met.SpeedKmh, Math.Min(kmh, 13f), at + ": and not stopped");
                    }
                }
            }
        }

        [Test]
        public void ABike_IsPushedOffLess()
        {
            Assert.Less(Meet(Difficulty.Normal, 80f, 25f, bike: true).Push, Meet(Difficulty.Normal, 80f, 25f).Push);
        }

        [Test]
        public void MetFromAbove_ItIsClippedAndCrossed()
        {
            // Coming down onto the top at 60 km/h, going across to -x with the body still a little on the +x side
            FenceMeeting met = BounceFenceRules.Meet(Difficulty.Hard, true, false, -8f, 14f, 60f, 0.1f, 0.99f, 0f, 0f, 1f, 0.05f, 0f);
            Assert.AreEqual(FenceHit.Clip, met.Hit);
            Assert.Less(met.AwayX, -0.9f, "on over to the side they were going to");
            Assert.AreEqual(50f, met.SpeedKmh, 0.01f);
        }

        [Test]
        public void MetEndOn_TheRiderGoesPast()
        {
            foreach (float side in new[] { -0.2f, 0.2f })
            {
                FenceMeeting met = BounceFenceRules.Meet(Difficulty.Normal, true, false, 0f, 9f, 32.4f, 0f, 0f, -1f, 0f, 1f, side, -4f);
                Assert.AreEqual(FenceHit.Bounce, met.Hit);
                Assert.AreEqual(Math.Sign(side) * BounceFenceRules.EndOut, met.Heading, 0.1f, "round it on the nearer side");
            }
        }

        [Test]
        public void InTheAir_TheyComeBackOffIt()
        {
            float vx = -10f, vz = 12f;
            BounceFenceRules.AirBounce(ref vx, ref vz, 1f, 0f);
            Assert.AreEqual(3f, vx, 1e-4f);
            Assert.AreEqual(12f, vz, 1e-4f);
            vx = -1f;
            BounceFenceRules.AirBounce(ref vx, ref vz, 1f, 0f);
            Assert.AreEqual(BounceFenceRules.AirLeast, vx, 1e-4f);
        }

        [Test]
        public void AHopThatWillClearIt_IsLetUp()
        {
            Assert.IsTrue(BounceFenceRules.RisesPast(0.7f, 6f, 20f));
            Assert.IsFalse(BounceFenceRules.RisesPast(0.7f, 5f, 20f));
            Assert.IsFalse(BounceFenceRules.RisesPast(0.7f, -1f, 20f), "coming down");
            Assert.AreEqual(1f, BounceFenceRules.PushLeft(0f));
            Assert.AreEqual(0f, BounceFenceRules.PushLeft(1f));
        }
    }
}
