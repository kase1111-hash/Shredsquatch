using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// When the bears come in a run: rolled from the run's seed by distance down the slope, a few
    /// per run at most, never too late, Standard runs only, and put off while the Sasquatch is
    /// near or the rider is down.
    /// </summary>
    [TestFixture]
    public class BearScheduleTests
    {
        private const float Far = float.MaxValue;

        [Test]
        public void FirstBear_AndTheSpacings_AreInTheirRanges()
        {
            for (int seed = -50; seed < 450; seed += 7)
            {
                Assert.That(BearSchedule.FirstZ(seed), Is.InRange(BearSchedule.FirstMinZ, BearSchedule.FirstMaxZ), "seed " + seed);
                for (int placed = 1; placed <= BearSchedule.MaxPerRun; placed++)
                {
                    Assert.That(BearSchedule.Spacing(seed, placed), Is.InRange(BearSchedule.SpacingMin, BearSchedule.SpacingMax),
                        "seed " + seed + ", after bear " + placed);
                }
            }

            Assert.AreEqual(1500f, BearSchedule.FirstMinZ);
            Assert.AreEqual(2500f, BearSchedule.FirstMaxZ);
            Assert.AreEqual(3, BearSchedule.MaxPerRun);
            Assert.AreEqual(7400f, BearSchedule.LatestZ);
            Assert.Greater(BearSchedule.FirstMinZ, WildlifeRules.StartZ);
            Assert.Less(BearSchedule.LatestZ, BearChase.EndOfSnowZ, "room for a whole chase before the end of the snow");
        }

        [Test]
        public void SameSeed_SamePlan_OtherSeeds_OtherPlans()
        {
            List<float> a = Run(1234);
            List<float> b = Run(1234);
            CollectionAssert.AreEqual(a, b, "the same seed gives the same slope");

            int differ = 0;
            for (int seed = 1; seed <= 10; seed++)
            {
                if (BearSchedule.FirstZ(seed) != BearSchedule.FirstZ(seed + 1000)) differ++;
            }
            Assert.Greater(differ, 5, "other seeds, other slopes");
        }

        [Test]
        public void Run_PlacesAFewBears_SpacedOut_NoneLate()
        {
            for (int seed = 0; seed < 40; seed++)
            {
                List<float> placed = Run(seed);
                Assert.That(placed.Count, Is.InRange(1, BearSchedule.MaxPerRun), "seed " + seed);
                Assert.That(placed[0], Is.InRange(BearSchedule.FirstMinZ, BearSchedule.FirstMaxZ + 10f), "seed " + seed + ": the first");
                for (int i = 0; i < placed.Count; i++)
                {
                    Assert.LessOrEqual(placed[i], BearSchedule.LatestZ, "seed " + seed + ": none late");
                    if (i > 0) Assert.GreaterOrEqual(placed[i] - placed[i - 1], BearSchedule.SpacingMin, "seed " + seed + ": spaced out");
                }
            }
        }

        [Test]
        public void Check_PlacesOnlyOnceDue()
        {
            var schedule = new BearSchedule(77);
            float due = schedule.NextZ;
            Assert.AreEqual(BearSchedule.FirstZ(77), due);

            Assert.AreEqual(BearCall.Wait, schedule.Check(due - 1f, GameMode.Standard, Far, false, false));
            Assert.AreEqual(BearCall.Place, schedule.Check(due, GameMode.Standard, Far, false, false));

            schedule.Placed(due + 5f);
            Assert.AreEqual(1, schedule.Count);
            Assert.AreEqual(due + 5f + BearSchedule.Spacing(77, 1), schedule.NextZ, 1e-3f, "the next from where this one came");
        }

        [Test]
        public void AtMostThreeAPerRun()
        {
            var schedule = new BearSchedule(5);
            float z = 0f;
            int placed = 0;
            while (z < 7400f)
            {
                if (schedule.Check(z, GameMode.Standard, Far, false, false) == BearCall.Place)
                {
                    schedule.Placed(z);
                    placed++;
                }
                z += 5f;
            }
            Assert.LessOrEqual(placed, BearSchedule.MaxPerRun);

            // Forced: three placements finish it, whatever the spacing
            var forced = new BearSchedule(5);
            for (int i = 0; i < BearSchedule.MaxPerRun; i++) forced.Placed(1600f);
            Assert.IsTrue(forced.Finished);
            Assert.AreEqual(BearCall.Wait, forced.Check(forced.NextZ, GameMode.Standard, Far, false, false));
        }

        [Test]
        public void NoneStartsPastTheLatestZ()
        {
            var schedule = new BearSchedule(9);
            Assert.AreEqual(BearCall.Wait, schedule.Check(BearSchedule.LatestZ + 1f, GameMode.Standard, Far, false, false),
                "the rider arrives late (a restart far down): no bear");
            Assert.IsTrue(schedule.Finished);

            var late = new BearSchedule(9);
            late.Placed(6000f);
            Assert.Greater(late.NextZ, BearSchedule.LatestZ, "the spacing from 6 km runs past the latest start");
            Assert.IsTrue(late.Finished);
            Assert.AreEqual(BearCall.Wait, late.Check(9000f, GameMode.Standard, Far, false, false));
        }

        [Test]
        public void OnlyInStandardRuns()
        {
            var schedule = new BearSchedule(3);
            float due = schedule.NextZ;
            Assert.AreEqual(BearCall.Wait, schedule.Check(due, GameMode.Avalanche, Far, false, false));
            Assert.AreEqual(BearCall.Wait, schedule.Check(due, GameMode.Storm, Far, false, false));
            Assert.AreEqual(BearCall.Place, schedule.Check(due, GameMode.Standard, Far, false, false));
        }

        [Test]
        public void PutOff_WhileTheSasquatchIsNear_TheRiderIsDown_OrABearIsOut()
        {
            var schedule = new BearSchedule(11);
            float due = schedule.NextZ;
            Assert.AreEqual(BearCall.Postpone, schedule.Check(due, GameMode.Standard, BearSchedule.SasquatchClear - 1f, false, false));
            Assert.AreEqual(BearCall.Place, schedule.Check(due, GameMode.Standard, BearSchedule.SasquatchClear, false, false));
            Assert.AreEqual(BearCall.Postpone, schedule.Check(due, GameMode.Standard, Far, true, false), "the rider is down");
            Assert.AreEqual(BearCall.Postpone, schedule.Check(due, GameMode.Standard, Far, false, true), "a bear is still out");

            schedule.Postpone(due + 30f);
            Assert.AreEqual(due + 30f + BearSchedule.PostponeBy, schedule.NextZ, 1e-3f, "tried again 200 m on");
            Assert.AreEqual(0, schedule.Count);
            Assert.AreEqual(BearCall.Wait, schedule.Check(due + 100f, GameMode.Standard, Far, false, false));
            Assert.AreEqual(BearCall.Place, schedule.Check(schedule.NextZ, GameMode.Standard, Far, false, false));
        }

        [Test]
        public void Reset_StartsTheRunAgain()
        {
            var schedule = new BearSchedule(21);
            schedule.Placed(2000f);
            schedule.Postpone(4000f);
            schedule.Reset(22);
            Assert.AreEqual(22, schedule.Seed);
            Assert.AreEqual(0, schedule.Count);
            Assert.AreEqual(BearSchedule.FirstZ(22), schedule.NextZ);
            Assert.IsFalse(schedule.Finished);
        }

        // A clean run down the slope: where each bear is placed
        private static List<float> Run(int seed)
        {
            var schedule = new BearSchedule(seed);
            var placed = new List<float>();
            for (float z = 0f; z < 9000f; z += 2f)
            {
                if (schedule.Check(z, GameMode.Standard, Far, false, false) != BearCall.Place) continue;
                schedule.Placed(z);
                placed.Add(z);
            }
            return placed;
        }
    }
}
