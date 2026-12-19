using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Where the elk herds stand down a run: the same seed gives the same herds in the same
    /// places, and none stands before the start or past the end of the snow above the glacier.
    /// </summary>
    [TestFixture]
    public class ElkScheduleTests
    {
        private struct Placed
        {
            public float RiderZ;
            public ElkSpot Spot;
        }

        [Test]
        public void TheFirstHerd_ComesSevenHundredToElevenHundredMetresDown()
        {
            float lowest = float.MaxValue;
            float highest = float.MinValue;
            for (int seed = 1; seed <= 500; seed++)
            {
                float first = ElkSchedule.FirstZ(seed * 7919);
                Assert.That(first, Is.InRange(700f, 1100f));
                lowest = Math.Min(lowest, first);
                highest = Math.Max(highest, first);
            }
            Assert.Less(lowest, 760f, "seeds spread over the whole range");
            Assert.Greater(highest, 1040f, "seeds spread over the whole range");
        }

        [Test]
        public void HerdsAfterThat_ComeEveryNineHundredToSixteenHundredMetres()
        {
            for (int seed = 1; seed <= 50; seed++)
            {
                for (int z = 700; z < 9000; z += 137)
                {
                    Assert.That(ElkSchedule.Gap(seed, z), Is.InRange(900f, 1600f));
                }
            }
        }

        [Test]
        public void TheSameSeed_GivesTheSameHerds()
        {
            List<Placed> first = Ride(424242, 0);
            List<Placed> second = Ride(424242, 0);
            Assert.Greater(first.Count, 3, "a whole run has several herds");
            Assert.AreEqual(first.Count, second.Count);
            for (int i = 0; i < first.Count; i++)
            {
                Assert.AreEqual(first[i].RiderZ, second[i].RiderZ);
                Assert.AreEqual(first[i].Spot.X, second[i].Spot.X);
                Assert.AreEqual(first[i].Spot.Z, second[i].Spot.Z);
                Assert.AreEqual(first[i].Spot.Count, second[i].Spot.Count);
                Assert.AreEqual(first[i].Spot.Yaw, second[i].Spot.Yaw);
                Assert.AreEqual(first[i].Spot.Key, second[i].Spot.Key);
            }

            List<Placed> other = Ride(31337, 0);
            bool differs = other.Count != first.Count;
            for (int i = 0; !differs && i < first.Count; i++) differs = other[i].Spot.Z != first[i].Spot.Z;
            Assert.IsTrue(differs, "another seed, another slope");
        }

        [Test]
        public void Herds_StandBetweenTheStartAndTheGlacier()
        {
            for (int seed = 1; seed <= 60; seed++)
            {
                foreach (Placed placed in Ride(seed * 104729, seed % 3))
                {
                    ElkSpot spot = placed.Spot;
                    Assert.GreaterOrEqual(spot.Z, WildlifeRules.StartZ, "seed " + seed);
                    Assert.LessOrEqual(spot.Z, WildlifeRules.LimitZ, "seed " + seed);
                    Assert.GreaterOrEqual(placed.RiderZ, ElkSchedule.FirstMin, "seed " + seed);
                }
            }
        }

        [Test]
        public void AHerd_StandsAheadOfTheRider_ToOneSide()
        {
            var sides = new HashSet<float>();
            for (int key = 600; key < 9000; key += 53)
            {
                float riderX = (key % 7) * 30f - 90f;
                float riderZ = Math.Min(key, WildlifeRules.LimitZ - ElkSchedule.AheadMax);
                ElkSpot spot = ElkSchedule.SpotAt(99, key, riderX, riderZ);

                Assert.That(spot.Z - riderZ, Is.InRange(ElkSchedule.AheadMin - 0.01f, ElkSchedule.AheadMax + 0.01f));
                float side = spot.X - riderX;
                Assert.That(Math.Abs(side), Is.InRange(ElkSchedule.SideMin - 0.01f, ElkSchedule.SideMax + 0.01f));
                Assert.That(spot.Count, Is.InRange(ElkRules.MinHerd, ElkRules.MaxHerd));
                sides.Add(Math.Sign(side));

                // Facing the rider's line, give or take
                float facing = side > 0f ? -90f : 90f;
                Assert.LessOrEqual(Math.Abs(ElkRules.DeltaAngle(facing, spot.Yaw)), ElkSchedule.FacingJitter + 1e-3f);
            }
            Assert.AreEqual(2, sides.Count, "herds stand on both sides");
        }

        [Test]
        public void NearTheGlacier_AHerdIsDrawnInToTheLimit()
        {
            for (int key = 0; key < 200; key++)
            {
                float riderZ = WildlifeRules.LimitZ - ElkSchedule.AheadMin - key * 0.5f;
                ElkSpot spot = ElkSchedule.SpotAt(7, key, 0f, riderZ);
                Assert.LessOrEqual(spot.Z, WildlifeRules.LimitZ);
                Assert.GreaterOrEqual(spot.Z - riderZ, ElkSchedule.AheadMin - 0.01f);
            }
        }

        [Test]
        public void NothingIsDue_WithNoRoomLeftBeforeTheGlacier()
        {
            var schedule = new ElkSchedule();
            schedule.Reset(5);
            Assert.IsFalse(schedule.IsDue(schedule.NextZ - 1f), "not yet");
            Assert.IsTrue(schedule.IsDue(schedule.NextZ), "now");

            while (schedule.NextZ < WildlifeRules.LimitZ) schedule.Miss();
            Assert.IsFalse(schedule.IsDue(schedule.NextZ), "past the end of the snow");
            Assert.IsFalse(schedule.IsDue(WildlifeRules.LimitZ - ElkSchedule.AheadMin + 1f));
        }

        [Test]
        public void ASpotThatWillNotDo_IsTriedAgainFiftyMetresOn()
        {
            var schedule = new ElkSchedule();
            schedule.Reset(11);
            float before = schedule.NextZ;
            ElkSpot first = schedule.Spot(11, 0f, before);

            schedule.Miss();
            Assert.AreEqual(before + ElkSchedule.RetryStep, schedule.NextZ, 1e-3f);
            Assert.AreEqual(50f, ElkSchedule.RetryStep);

            ElkSpot second = schedule.Spot(11, 0f, schedule.NextZ);
            Assert.AreNotEqual(first.Key, second.Key, "fresh rolls for the new try");
        }

        [Test]
        public void APlacedHerd_PutsTheNextOneAGapFurtherOn()
        {
            var schedule = new ElkSchedule();
            schedule.Reset(19);
            float tried = schedule.NextZ;
            schedule.Place(19, tried + 12f);
            Assert.AreEqual(1, schedule.Placed);
            Assert.AreEqual(tried + 12f + ElkSchedule.Gap(19, tried), schedule.NextZ, 1e-3f);

            schedule.Reset(19);
            Assert.AreEqual(0, schedule.Placed);
            Assert.AreEqual(ElkSchedule.FirstZ(19), schedule.NextZ);
        }

        // A rider coming straight down the slope from the top in 5 m steps; misses every
        // (missEvery)th try when not zero, as trees and runs would
        private static List<Placed> Ride(int seed, int missEvery)
        {
            var placed = new List<Placed>();
            var schedule = new ElkSchedule();
            schedule.Reset(seed);
            int tries = 0;
            for (float z = 0f; z <= 9200f; z += 5f)
            {
                if (!schedule.IsDue(z)) continue;

                ElkSpot spot = schedule.Spot(seed, 12f, z);
                tries++;
                if (missEvery > 0 && tries % (missEvery + 1) == 0)
                {
                    schedule.Miss();
                    continue;
                }

                placed.Add(new Placed { RiderZ = z, Spot = spot });
                schedule.Place(seed, z);
            }
            return placed;
        }
    }
}
