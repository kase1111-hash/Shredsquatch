using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Terrain;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// When rabbits come: the first at 650-900 m, then one meeting every 600-1000 m where animals
    /// live, about ten on the mountain; how many, where and which way they sit; and the same
    /// every time for a seed.
    /// </summary>
    [TestFixture]
    public class RabbitScheduleTests
    {
        private const float MountainEnd = 9000f;

        private static List<float> Meetings(int seed, float until)
        {
            var schedule = new RabbitSchedule();
            schedule.Start(seed);
            var at = new List<float>();
            while (schedule.NextZ < until)
            {
                at.Add(schedule.NextZ);
                schedule.Advance();
            }
            return at;
        }

        [Test]
        public void TheFirstRabbits_Come650To900Down_ThenOneMeetingEvery600To1000()
        {
            float least = float.MaxValue, most = 0f;
            for (int seed = 1; seed <= 200; seed++)
            {
                List<float> at = Meetings(seed, 8000f);
                Assert.That(at[0], Is.InRange(RabbitRules.FirstMinZ, RabbitRules.FirstMaxZ));
                for (int i = 1; i < at.Count; i++)
                {
                    float gap = at[i] - at[i - 1];
                    Assert.GreaterOrEqual(gap, RabbitRules.GapMin - 0.01f, "seed " + seed);
                    least = Math.Min(least, gap);
                    most = Math.Max(most, gap);
                }
            }
            Assert.Less(least, 650f);
            Assert.Greater(most, 950f);
        }

        [Test]
        public void ThereAreAboutTenMeetingsOnTheMountain()
        {
            int total = 0;
            for (int seed = 1; seed <= 200; seed++)
            {
                int count = Meetings(seed, MountainEnd).Count;
                Assert.That(count, Is.InRange(7, 14), "seed " + seed);
                total += count;
            }
            Assert.That(total / 200f, Is.InRange(9f, 11.5f));
        }

        [Test]
        public void EveryMeeting_HasSnowOfItsOwnAhead_ForTheSpotAndTheRunOut()
        {
            for (int seed = 1; seed <= 60; seed++)
            {
                foreach (float z in Meetings(seed, 40000f))
                {
                    double near = z + RabbitRules.AheadMin;
                    Assert.IsTrue(WildlifeRange.Contains(near), "seed " + seed + " at " + z);
                    Assert.GreaterOrEqual(WildlifeRange.End(near), z + RabbitRules.AheadMax + RabbitRules.RunOut - 1.0, "seed " + seed + " at " + z);
                }
            }
        }

        [Test]
        public void TheHighCountry_HasRabbitsTooEveryTimeRound()
        {
            for (int seed = 1; seed <= 30; seed++)
            {
                List<float> at = Meetings(seed, 45000f);
                float lap = (float)CourseMap.CycleLength;
                for (float z = (float)CourseMap.HighCountryZ; z + lap <= 45000f; z += lap)
                {
                    // On the tree line and on the moguls: two stretches a lap
                    Assert.GreaterOrEqual(at.FindAll(m => m >= z && m < z + lap).Count, 2, "seed " + seed + ": the lap from " + z);
                }
            }
        }

        [Test]
        public void MostRabbitsAreAlone_SomeInTwos_AFewInThrees()
        {
            var counts = new int[RabbitRules.MaxAlive + 1];
            const int rolls = 6000;
            for (int i = 0; i < rolls; i++) counts[RabbitSchedule.Count(i % 50 + 1, i / 50)]++;
            Assert.AreEqual(0, counts[0]);
            Assert.AreEqual(0.55f, counts[1] / (float)rolls, 0.03f);
            Assert.AreEqual(0.30f, counts[2] / (float)rolls, 0.03f);
            Assert.AreEqual(0.15f, counts[3] / (float)rolls, 0.03f);
        }

        [Test]
        public void TheySitCloseTogether_ButNotOnOneSpot_AndRunOneAfterAnother()
        {
            for (int serial = 0; serial < 400; serial++)
            {
                float x = 0f, z = 0f;
                for (int i = 1; i < RabbitRules.MaxAlive; i++)
                {
                    RabbitSchedule.Offset(3, serial, i, out float dx, out float dz);
                    float gap = MathF.Sqrt(dx * dx + dz * dz);
                    Assert.That(gap, Is.InRange(RabbitRules.GroupMinGap - 0.001f, RabbitRules.GroupMaxGap + 0.001f));
                    x += dx;
                    z += dz;
                    Assert.Greater(MathF.Sqrt(x * x + z * z), 0.5f, "not on the first one's spot");

                    float wait = RabbitSchedule.Delay(3, serial, i) - RabbitSchedule.Delay(3, serial, i - 1);
                    Assert.That(wait, Is.InRange(RabbitRules.FollowMin - 0.001f, RabbitRules.FollowMax + 0.001f));
                }
                Assert.AreEqual(0f, RabbitSchedule.Delay(3, serial, 0));
            }
        }

        [Test]
        public void TheySitAheadOfTheRider_ToEitherSideOfItsLine()
        {
            int left = 0;
            for (int serial = 0; serial < 1000; serial++)
            {
                Assert.That(RabbitSchedule.Ahead(5, serial, 0), Is.InRange(RabbitRules.AheadMin, RabbitRules.AheadMax));
                float side = RabbitSchedule.Side(5, serial, 0);
                Assert.That(MathF.Abs(side), Is.InRange(RabbitRules.SideMin, RabbitRules.SideMax));
                if (side < 0f) left++;
                Assert.That(MathF.Abs(RabbitSchedule.Facing(5, serial, 0)), Is.InRange(75f, 135f), "across the slope");
            }
            Assert.That(left, Is.InRange(420, 580));
            Assert.AreNotEqual(RabbitSchedule.Ahead(5, 0, 0), RabbitSchedule.Ahead(5, 0, 1), "a second try is a fresh spot");
        }

        [Test]
        public void TheyRunAheadForAboutThreeSeconds_AndShorterWithASledInTow()
        {
            for (int serial = 0; serial < 400; serial++)
            {
                Assert.That(RabbitSchedule.LeadSeconds(5, serial, 0, false), Is.InRange(RabbitRules.LeadMin, RabbitRules.LeadMax));
                Assert.That(RabbitSchedule.LeadSeconds(5, serial, 0, true), Is.InRange(RabbitRules.ShortLeadMin, RabbitRules.ShortLeadMax));
                float differ = RabbitSchedule.LeadSeconds(5, serial, 2, false) - RabbitSchedule.LeadSeconds(5, serial, 0, false);
                Assert.LessOrEqual(MathF.Abs(differ), RabbitRules.LeadJitter + 0.001f, "a group goes off nearly together");
            }
        }

        [Test]
        public void ASpotThatWillNotDo_IsTriedFurtherOn_AndLetGoInTheEnd()
        {
            var schedule = new RabbitSchedule();
            schedule.Start(8);
            float first = schedule.NextZ;
            Assert.IsFalse(schedule.IsDue(first - 1f));
            Assert.IsTrue(schedule.IsDue(first));

            for (int i = 1; i < RabbitRules.MaxTries; i++)
            {
                schedule.Retry();
                Assert.AreEqual(i, schedule.Tries);
                Assert.AreEqual(0, schedule.Serial);
                Assert.AreEqual(first + i * RabbitRules.RetryStep, schedule.NextZ, 0.01f);
            }
            schedule.Retry();
            Assert.AreEqual(1, schedule.Serial, "let go");
            Assert.AreEqual(0, schedule.Tries);
            Assert.Greater(schedule.NextZ, first + RabbitRules.GapMin);
        }

        [Test]
        public void ARiderMovedFarDown_IsNotMetByEveryRabbitAtOnce()
        {
            var schedule = new RabbitSchedule();
            schedule.Start(8);
            Assert.AreEqual(0, schedule.CatchUp(schedule.NextZ + 100f), "a little late is only late");
            Assert.Greater(schedule.CatchUp(6000f), 3);
            Assert.GreaterOrEqual(schedule.NextZ, 6000f - RabbitRules.MissedBy);
        }

        [Test]
        public void TheSameSeed_GivesTheSameRabbits()
        {
            CollectionAssert.AreEqual(Meetings(42, 20000f), Meetings(42, 20000f));
            CollectionAssert.AreNotEqual(Meetings(42, 20000f), Meetings(43, 20000f));
            var seen = new HashSet<uint>();
            for (int serial = 0; serial < 50; serial++)
            {
                for (int i = 0; i < 3; i++)
                {
                    uint seed = RabbitSchedule.BrainSeed(42, serial, i);
                    Assert.AreNotEqual(0u, seed);
                    Assert.IsTrue(seen.Add(seed), "each its own");
                }
            }
        }
    }
}
