using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Terrain;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// When and where the snow foxes come: by distance down the slope, from the run's seed, so a
    /// seed gives the same foxes every run; the first 1.2-1.8 km down, then one every 0.7-1.3 km,
    /// one in five with a partner, each 90-160 m ahead and 8-28 m to one side, never before the
    /// start or past the end of the snow.
    /// </summary>
    [TestFixture]
    public class FoxScheduleTests
    {
        // The foxes a rider going straight down would meet, every one placed where it was first tried
        private static List<string> Plan(int seed)
        {
            var plan = new List<string>();
            var schedule = new FoxSchedule();
            schedule.Start(seed);
            for (float z = 0f; z <= WildlifeRules.LimitZ; z += 5f)
            {
                if (!schedule.IsDue(z)) continue;

                int serial = schedule.Serial;
                plan.Add(serial + ": " + schedule.NextZ.ToString("R")
                    + (FoxSchedule.IsPair(seed, serial) ? " pair" : " single")
                    + " ahead " + FoxSchedule.Ahead(seed, serial, 0).ToString("R")
                    + " side " + FoxSchedule.Side(seed, serial, 0).ToString("R")
                    + " facing " + FoxSchedule.Facing(seed, serial, 0).ToString("R")
                    + " brain " + FoxSchedule.BrainSeed(seed, serial, 0));
                schedule.Advance();
            }
            return plan;
        }

        [Test]
        public void TheSameSeed_GivesTheSameFoxes()
        {
            foreach (int seed in new[] { 1, 42, 2026353, -7 })
            {
                List<string> first = Plan(seed);
                CollectionAssert.AreEqual(first, Plan(seed), "seed " + seed);
                Assert.Greater(first.Count, 4, "seed " + seed + ": a handful of foxes down the mountain");
            }

            CollectionAssert.AreNotEqual(Plan(42), Plan(43), "another seed, other foxes");
        }

        [Test]
        public void TheFirstFox_Comes1200To1800Down_ThenOneEvery700To1300()
        {
            float soonest = float.MaxValue;
            float latest = float.MinValue;
            for (int seed = 1; seed <= 400; seed++)
            {
                float first = FoxSchedule.FirstZ(seed);
                Assert.That(first, Is.InRange(FoxRules.FirstMinZ, FoxRules.FirstMaxZ), "seed " + seed);
                soonest = Math.Min(soonest, first);
                latest = Math.Max(latest, first);

                for (int serial = 1; serial <= 30; serial++)
                {
                    Assert.That(FoxSchedule.Gap(seed, serial), Is.InRange(FoxRules.GapMin, FoxRules.GapMax));
                }
            }
            Assert.Less(soonest, 1300f, "the whole window is used");
            Assert.Greater(latest, 1700f, "the whole window is used");

            var schedule = new FoxSchedule();
            schedule.Start(77);
            Assert.AreEqual(0, schedule.Serial);
            Assert.AreEqual(FoxSchedule.FirstZ(77), schedule.NextZ);
            Assert.IsFalse(schedule.IsDue(schedule.NextZ - 0.1f));
            Assert.IsTrue(schedule.IsDue(schedule.NextZ));

            float before = schedule.NextZ;
            schedule.Advance();
            Assert.AreEqual(1, schedule.Serial);
            Assert.AreEqual(before + FoxSchedule.Gap(77, 1), schedule.NextZ, 1e-3f);
        }

        [Test]
        public void OneFoxInFive_HasAPartnerAFewMetresOff()
        {
            int pairs = 0;
            int total = 0;
            for (int seed = 1; seed <= 50; seed++)
            {
                for (int serial = 0; serial < 100; serial++)
                {
                    total++;
                    if (!FoxSchedule.IsPair(seed, serial)) continue;
                    pairs++;

                    FoxSchedule.PairOffset(seed, serial, out float dx, out float dz);
                    float gap = MathF.Sqrt(dx * dx + dz * dz);
                    Assert.That(gap, Is.InRange(FoxRules.PairMinGap - 1e-3f, FoxRules.PairMaxGap + 1e-3f));
                }
            }

            float share = pairs / (float)total;
            Assert.That(share, Is.InRange(0.17f, 0.23f), "about one in five: " + share);
        }

        [Test]
        public void AFox_IsPlacedAheadOfTheRider_AndToOneSideOfItsLine()
        {
            int left = 0;
            int right = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                for (int serial = 0; serial < 20; serial++)
                {
                    for (int attempt = 0; attempt < 6; attempt++)
                    {
                        float ahead = FoxSchedule.Ahead(seed, serial, attempt);
                        float side = FoxSchedule.Side(seed, serial, attempt);
                        Assert.That(ahead, Is.InRange(FoxRules.AheadMin, FoxRules.AheadMax));
                        Assert.That(MathF.Abs(side), Is.InRange(FoxRules.SideMin, FoxRules.SideMax));
                        if (side < 0f) left++;
                        else right++;

                        Assert.Greater(ahead, FoxRules.AlertRange, "it does not see the rider the moment it is placed");
                    }

                    // Across the slope one way or the other, never straight up or down it
                    for (int index = 0; index < 2; index++)
                    {
                        float facing = MathF.Abs(FoxSchedule.Facing(seed, serial, index));
                        Assert.That(facing, Is.InRange(50f, 130f));
                    }
                }
            }

            float share = left / (float)(left + right);
            Assert.That(share, Is.InRange(0.4f, 0.6f), "either side of the line");
        }

        [Test]
        public void AFoxThatCannotBePlaced_IsTriedFurtherOn_AtFreshSpots()
        {
            var schedule = new FoxSchedule();
            schedule.Start(9);
            float due = schedule.NextZ;

            schedule.Retry();
            Assert.AreEqual(0, schedule.Serial, "still the same fox");
            Assert.AreEqual(1, schedule.Attempt);
            Assert.AreEqual(due + FoxRules.RetryStep, schedule.NextZ, 1e-3f);
            Assert.AreNotEqual(FoxSchedule.Ahead(9, 0, 0), FoxSchedule.Ahead(9, 0, FoxRules.PlaceAttempts),
                "the next try rolls other spots");

            schedule.Advance();
            Assert.AreEqual(1, schedule.Serial);
            Assert.AreEqual(0, schedule.Attempt);
            Assert.AreEqual(due + FoxRules.RetryStep + FoxSchedule.Gap(9, 1), schedule.NextZ, 1e-3f);
        }

        [Test]
        public void ARiderMovedFarDownTheSlope_IsNotGivenEveryFoxAtOnce()
        {
            var schedule = new FoxSchedule();
            schedule.Start(5);
            Assert.AreEqual(0, schedule.CatchUp(schedule.NextZ + 10f), "riding: nothing is passed over");

            int skipped = schedule.CatchUp(6000f);
            Assert.Greater(skipped, 0);
            Assert.GreaterOrEqual(schedule.NextZ, 6000f - FoxRules.MissedBy);
            Assert.AreEqual(0, schedule.CatchUp(6000f), "caught up");
        }

        [Test]
        public void NoFox_IsPlacedBeforeTheStart_OrPastTheEndOfTheSnow()
        {
            Assert.IsFalse(FoxRules.MayPlaceAt(WildlifeRules.StartZ - 1f));
            Assert.IsTrue(FoxRules.MayPlaceAt(WildlifeRules.StartZ));
            Assert.IsTrue(FoxRules.MayPlaceAt(4000f));
            Assert.IsTrue(FoxRules.MayPlaceAt(FoxRules.LastZ));
            Assert.IsFalse(FoxRules.MayPlaceAt(FoxRules.LastZ + 1f));
            Assert.IsFalse(FoxRules.MayPlaceAt(WildlifeRules.LimitZ));
            Assert.IsFalse(FoxRules.MayPlaceAt((float)GlacierLayout.StartZ));
            Assert.IsFalse(FoxRules.MayPlaceAt(float.NaN));
            Assert.AreEqual(WildlifeRules.LimitZ - 100f, FoxRules.LastZ, "runners leave 100 m before the limit");

            Assert.Greater(FoxRules.FirstMinZ + FoxRules.AheadMin, WildlifeRules.StartZ, "the first fox is past the start");
        }

        [Test]
        public void EachFox_HasItsOwnSeed_TheSameEveryRun()
        {
            var seeds = new HashSet<uint>();
            for (int serial = 0; serial < 200; serial++)
            {
                for (int index = 0; index < 2; index++)
                {
                    uint seed = FoxSchedule.BrainSeed(31, serial, index);
                    Assert.AreNotEqual(0u, seed);
                    Assert.AreEqual(seed, FoxSchedule.BrainSeed(31, serial, index));
                    seeds.Add(seed);
                }
            }
            Assert.Greater(seeds.Count, 395, "every fox its own");
        }
    }
}
