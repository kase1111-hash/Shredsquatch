using System;
using NUnit.Framework;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// A flushed bird's flight: it climbs hard out of the tree, flies off away from whatever
    /// startled it on its own heading in a fan, beats its wings no faster than the eye can
    /// follow, glides now and then, and is well away within the flock's few seconds.
    /// </summary>
    [TestFixture]
    public class BirdFlightTests
    {
        private static readonly int[] Seeds = { 0, 7, 1234567, -99, 2147480000 };

        private static BirdFlightPlan PlanFor(int seed, int index, int count, float awayX, float awayZ)
        {
            return BirdFlight.Plan(seed, index, count, awayX, awayZ);
        }

        [Test]
        public void ABird_ClimbsSixToTenMetresASecondAsItLeaves_ThenKeepsClimbing()
        {
            foreach (int seed in Seeds)
            {
                for (int i = 0; i < BirdRules.MaxFlock; i++)
                {
                    BirdFlightPlan plan = PlanFor(seed, i, BirdRules.MaxFlock, 0f, 1f);
                    Assert.That(BirdFlight.ClimbRate(plan, 0f), Is.InRange(6f, 10f), "seed " + seed + " bird " + i);

                    float last = 0f;
                    for (float t = 0.05f; t <= BirdRules.FlightSeconds; t += 0.05f)
                    {
                        float height = BirdFlight.Height(plan, t);
                        Assert.Greater(height, last, "rising at " + t);
                        last = height;
                    }
                    Assert.Greater(BirdFlight.Height(plan, 1f), 3f, "well up within a second");
                    Assert.That(BirdFlight.Height(plan, BirdRules.FlightSeconds), Is.InRange(6f, 20f));
                }
            }
        }

        [Test]
        public void ABird_LeavesUpAndAway_FromWhatStartledIt()
        {
            float[][] aways = { new[] { 0f, 1f }, new[] { 1f, 0f }, new[] { -0.6f, -0.8f }, new[] { 3f, 4f } };
            foreach (int seed in Seeds)
            {
                foreach (float[] away in aways)
                {
                    float length = MathF.Sqrt(away[0] * away[0] + away[1] * away[1]);
                    float ax = away[0] / length;
                    float az = away[1] / length;

                    for (int i = 0; i < BirdRules.MaxFlock; i++)
                    {
                        BirdFlightPlan plan = PlanFor(seed, i, BirdRules.MaxFlock, away[0], away[1]);
                        for (float since = plan.Delay + 0.5f; since <= BirdRules.FlightSeconds; since += 0.25f)
                        {
                            BirdFlight.Sample(plan, since, out BirdFlightPose pose);
                            Assert.IsTrue(pose.Flying);
                            Assert.Greater(pose.X * ax + pose.Z * az, 0f, "away at " + since);
                            Assert.Greater(pose.Y, 0f, "up at " + since);
                        }

                        BirdFlight.Sample(plan, BirdRules.FlightSeconds, out BirdFlightPose end);
                        float gone = MathF.Sqrt(end.X * end.X + end.Z * end.Z);
                        Assert.Greater(gone, 30f, "well away by the end of the flight");
                    }
                }
            }
        }

        [Test]
        public void TheFlock_FansOut()
        {
            foreach (int seed in Seeds)
            {
                float min = float.MaxValue;
                float max = float.MinValue;
                for (int i = 0; i < BirdRules.MaxFlock; i++)
                {
                    BirdFlightPlan plan = PlanFor(seed, i, BirdRules.MaxFlock, 0f, 1f);
                    float heading = MathF.Atan2(plan.HeadingX, plan.HeadingZ);
                    Assert.LessOrEqual(MathF.Abs(heading), BirdFlight.Spread + BirdFlight.HeadingJitter + 1e-4f);
                    Assert.AreEqual(1f, plan.HeadingX * plan.HeadingX + plan.HeadingZ * plan.HeadingZ, 1e-4f);
                    min = MathF.Min(min, heading);
                    max = MathF.Max(max, heading);
                }
                Assert.Greater(max - min, 1.2f, "seed " + seed + ": spread headings, not a column");
            }
        }

        [Test]
        public void TheBirdsGo_InARipple_NotAllAtOnce()
        {
            float first = float.MaxValue;
            float last = float.MinValue;
            for (int i = 0; i < BirdRules.MaxFlock; i++)
            {
                BirdFlightPlan plan = PlanFor(42, i, BirdRules.MaxFlock, 0f, 1f);
                Assert.That(plan.Delay, Is.InRange(0f, BirdFlight.MaxDelay));
                first = MathF.Min(first, plan.Delay);
                last = MathF.Max(last, plan.Delay);

                // Still on its perch until its turn comes
                BirdFlight.Sample(plan, plan.Delay - 0.01f, out BirdFlightPose waiting);
                Assert.IsFalse(waiting.Flying);
            }
            Assert.Greater(last - first, 0.05f);
        }

        [Test]
        public void TheWings_BeatNoFasterThanEightTimesASecond()
        {
            foreach (int seed in Seeds)
            {
                for (int i = 0; i < 4; i++)
                {
                    BirdFlightPlan plan = PlanFor(seed, i, 4, 1f, 0f);
                    Assert.That(plan.BeatHz, Is.InRange(5f, 6f));

                    // Count the times the wings cross level on their way up, second by second
                    const float step = 1f / 240f;
                    for (float start = 0f; start < BirdRules.FlightSeconds - 1f; start += 1f)
                    {
                        int beats = 0;
                        float previous = BirdFlight.Wing(plan, start);
                        for (float t = start + step; t <= start + 1f; t += step)
                        {
                            float wing = BirdFlight.Wing(plan, t);
                            if (previous < 0f && wing >= 0f) beats++;
                            previous = wing;
                        }
                        Assert.LessOrEqual(beats, 8, "seed " + seed + " from " + start + " s");
                    }
                }
            }
            Assert.LessOrEqual(BirdFlight.TakeOffHz, 8f);
        }

        [Test]
        public void ABird_GlidesNowAndThen_OnHeldWings()
        {
            foreach (int seed in Seeds)
            {
                BirdFlightPlan plan = PlanFor(seed, 3, BirdRules.MaxFlock, 0f, 1f);
                Assert.That(plan.GlideFor, Is.InRange(0.3f, 0.6f));

                bool glided = false;
                for (float t = 0f; t <= BirdRules.FlightSeconds; t += 0.01f)
                {
                    float weight = BirdFlight.GlideWeight(plan, t);
                    Assert.That(weight, Is.InRange(0f, 1f));
                    if (t < BirdFlight.FirstGlide) Assert.AreEqual(0f, weight, "no glide in the burst");
                    if (weight >= 1f)
                    {
                        glided = true;
                        Assert.AreEqual(BirdFlight.GlideWing, BirdFlight.Wing(plan, t), 1e-5f);
                    }
                }
                Assert.IsTrue(glided, "seed " + seed);
            }
        }

        [Test]
        public void AFlight_HasNoJumps()
        {
            const float step = 1f / 120f;
            foreach (int seed in Seeds)
            {
                BirdFlightPlan plan = PlanFor(seed, 5, BirdRules.MaxFlock, 0.3f, 1f);
                BirdFlight.Sample(plan, plan.Delay, out BirdFlightPose previous);
                Assert.AreEqual(0f, previous.X, 1e-4f, "it leaves from its perch");
                Assert.AreEqual(0f, previous.Y, 1e-4f);
                Assert.AreEqual(0f, previous.Z, 1e-4f);

                for (float since = plan.Delay + step; since <= BirdRules.FlightSeconds; since += step)
                {
                    BirdFlight.Sample(plan, since, out BirdFlightPose pose);
                    float dx = pose.X - previous.X;
                    float dy = pose.Y - previous.Y;
                    float dz = pose.Z - previous.Z;
                    float moved = MathF.Sqrt(dx * dx + dy * dy + dz * dz);
                    Assert.Less(moved, 16f * step, "position at " + since);
                    Assert.Less(MathF.Abs(pose.Wing - previous.Wing), 0.6f, "wings at " + since);
                    Assert.Less(MathF.Abs(pose.Pitch - previous.Pitch), 0.2f, "pitch at " + since);
                    Assert.That(pose.Pitch, Is.InRange(BirdFlight.MinPitch, BirdFlight.MaxPitch));
                    Assert.That(pose.Wing, Is.InRange(-BirdFlight.TakeOffBeat - 1e-4f, BirdFlight.TakeOffBeat + 1e-4f));
                    previous = pose;
                }
            }
        }

        [Test]
        public void ItLeavesNoseUp_AndLevelsOut()
        {
            BirdFlightPlan plan = PlanFor(9, 0, 1, 0f, 1f);
            BirdFlight.Sample(plan, plan.Delay + 0.05f, out BirdFlightPose leaving);
            BirdFlight.Sample(plan, plan.Delay + 4f, out BirdFlightPose away);
            Assert.Greater(leaving.Pitch, 35f * MathF.PI / 180f);
            Assert.Less(away.Pitch, 15f * MathF.PI / 180f);
            Assert.Greater(BirdFlight.Speed(plan, 4f), BirdFlight.Speed(plan, 0f));
            Assert.That(BirdFlight.Speed(plan, 4f), Is.InRange(8f, 12f));
        }

        [Test]
        public void AFlight_IsTheSameEveryTime()
        {
            BirdFlightPlan a = PlanFor(77, 2, 6, -1f, 0.5f);
            BirdFlightPlan b = PlanFor(77, 2, 6, -1f, 0.5f);
            for (float t = 0f; t < 5f; t += 0.37f)
            {
                BirdFlight.Sample(a, t, out BirdFlightPose pa);
                BirdFlight.Sample(b, t, out BirdFlightPose pb);
                Assert.AreEqual(pa.X, pb.X);
                Assert.AreEqual(pa.Y, pb.Y);
                Assert.AreEqual(pa.Z, pb.Z);
                Assert.AreEqual(pa.Wing, pb.Wing);
            }

            BirdFlightPlan other = PlanFor(78, 2, 6, -1f, 0.5f);
            Assert.AreNotEqual(a.Climb, other.Climb);
        }

        [Test]
        public void TheWingRig_SpreadsAndFolds()
        {
            // Level, the wings reach straight out to either side; beating up, they rise
            var left = BirdRig.WingSpan(true, 0f);
            var right = BirdRig.WingSpan(false, 0f);
            Assert.AreEqual(-1f, left.X, 1e-5f);
            Assert.AreEqual(1f, right.X, 1e-5f);
            Assert.Greater(BirdRig.WingSpan(true, 0.5f).Y, 0f);
            Assert.Less(BirdRig.WingSpan(false, -0.5f).Y, 0f);

            // Folded, they lie back along the flanks, a little out, leading edge up
            BirdRig.FoldedWing(true, out var span, out var front);
            Assert.Less(span.Z, -0.9f);
            Assert.Less(span.X, 0f);
            Assert.Greater(front.Y, 0.9f);
            Assert.AreEqual(0f, span.X * front.X + span.Y * front.Y + span.Z * front.Z, 1e-5f, "square to each other");
            BirdRig.FoldedWing(false, out var otherSpan, out _);
            Assert.Greater(otherSpan.X, 0f);
        }
    }
}
