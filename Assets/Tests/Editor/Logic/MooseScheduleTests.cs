using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Where the moose stand down a run: about one in two kilometres, the same for the same seed, close beside the
    /// rider's line and never on it, past the fog when no place near by would do, and in the high country's stretches too.
    /// </summary>
    [TestFixture]
    public class MooseScheduleTests
    {
        // Every place takes the first one tried
        private static List<float> Down(int seed, float to)
        {
            var schedule = new MooseSchedule();
            schedule.Reset(seed);
            var at = new List<float>();
            for (float z = 0f; z < to; z += 5f)
            {
                schedule.Reach(seed, z);
                if (!schedule.IsDue(z)) continue;
                at.Add(z);
                schedule.Place(seed, z);
            }
            return at;
        }

        [Test]
        public void AboutOneEveryTwoKilometres_TheFirstNotBeforeTheRunHasSettled()
        {
            float gaps = 0f;
            int count = 0;
            for (int seed = 1; seed <= 60; seed++)
            {
                List<float> at = Down(seed * 7919, WildlifeRules.LimitZ);
                Assert.IsNotEmpty(at, "seed " + seed);
                Assert.That(at[0], Is.InRange(MooseSchedule.FirstMin, MooseSchedule.FirstMax + 5f), "seed " + seed);
                for (int i = 1; i < at.Count; i++)
                {
                    float gap = at[i] - at[i - 1];
                    Assert.That(gap, Is.InRange(MooseSchedule.GapMin - 5f, MooseSchedule.GapMax + 5f), "seed " + seed);
                    gaps += gap;
                    count++;
                }
            }
            if (count > 0) Assert.AreEqual(2000f, gaps / count, 150f);
        }

        [Test]
        public void TheSameSeed_HasTheSameMoose()
        {
            CollectionAssert.AreEqual(Down(4711, 9000f), Down(4711, 9000f));
            MooseSpot a = MooseSchedule.SpotAt(4711, 1500, 3f, 1500f, 0.2f), b = MooseSchedule.SpotAt(4711, 1500, 3f, 1500f, 0.2f);
            Assert.AreEqual(a.X, b.X);
            Assert.AreEqual(a.Z, b.Z);
            Assert.AreEqual(a.Yaw, b.Yaw);
            Assert.AreEqual(a.Look, b.Look);
        }

        [Test]
        public void ItStandsBesideTheLine_BroadsideToWhoeverComes()
        {
            int left = 0;
            var looks = new int[3];
            for (int key = 0; key < 600; key++)
            {
                const float RiderX = 12f, RiderZ = 1600f, Drift = 0.3f;
                MooseSpot spot = MooseSchedule.SpotAt(99, key, RiderX, RiderZ, Drift);
                float ahead = spot.Z - RiderZ;
                Assert.That(ahead, Is.InRange(MooseSchedule.AheadMin, MooseSchedule.AheadMax));
                float aside = spot.X - (RiderX + Drift * Math.Min(ahead, MooseSchedule.FollowLine));
                Assert.That(Math.Abs(aside), Is.InRange(MooseSchedule.StandMin - 1e-2f, MooseSchedule.StandMax + 1e-2f));
                Assert.That(Math.Abs(spot.Yaw), Is.InRange(90f - MooseSchedule.FacingJitter, 90f + MooseSchedule.FacingJitter));
                if (aside < 0f) left++;
                looks[spot.Look]++;
            }
            Assert.That(left, Is.InRange(240, 360), "either side");
            foreach (int count in looks) Assert.Greater(count, 90, "bulls, young bulls and cows");
        }

        [Test]
        public void WhenNoPlaceNearByWillDo_ItGoesPastTheFog()
        {
            var schedule = new MooseSchedule();
            schedule.Reset(5);
            float z = schedule.NextZ;
            for (int i = 0; i < MooseSchedule.NearTries; i++)
            {
                Assert.IsTrue(schedule.IsDue(z));
                Assert.IsFalse(schedule.Far);
                Assert.LessOrEqual(schedule.Spot(5, 0f, z, 0f, 260f).Z, z + MooseSchedule.AheadMax + 1e-2f);
                schedule.Miss();
                Assert.IsFalse(schedule.IsDue(z), "not twice on the same spot");
                z += MooseSchedule.RetryStep;
            }
            Assert.IsTrue(schedule.Far);
            Assert.GreaterOrEqual(schedule.Spot(5, 0f, z, 0f, 260f).Z, z + 200f);

            schedule.Place(5, z);
            Assert.IsFalse(schedule.Far, "the next starts near again");
            Assert.AreEqual(1, schedule.Placed);
            Assert.GreaterOrEqual(schedule.NextZ, z + MooseSchedule.GapMin - 1e-2f);
        }

        [Test]
        public void TheHighCountry_HasItsMooseToo_InItsWildStretches()
        {
            float to = WildlifeRules.LimitZ + 60000f;
            List<float> at = Down(31337, to);
            foreach (float z in at)
            {
                if (z <= WildlifeRules.LimitZ) continue;
                Assert.IsTrue(WildlifeRange.TryGetStretch(z, out double start, out _), "at " + z + " there is no wild stretch");
                Assert.GreaterOrEqual(z, (float)start);
            }

            // Every stretch with room for it has one
            int stretches = 0;
            double seen = -1.0;
            for (float z = WildlifeRules.LimitZ; z < to - 5000f; z += 50f)
            {
                if (!WildlifeRange.TryGetStretch(z, out double start, out double end) || start == seen) continue;
                seen = start;
                if (end - start < MooseSchedule.FirstInStretch + MooseSchedule.AheadMin + 10f) continue;
                stretches++;
                Assert.IsTrue(at.Exists(m => m >= start && m <= end), "none from " + start + " to " + end);
            }
            Assert.Greater(stretches, 2);
        }
    }
}
