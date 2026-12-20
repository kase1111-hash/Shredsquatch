using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Npc;
using Shredsquatch.Rendering;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Where the elk herds stand down a run: the same seed gives the same herds in the same
    /// places whatever the speed or frame rate, a herd the fog would show stands just past it,
    /// and none stands before the start or past the end of the snow above the glacier.
    /// </summary>
    [TestFixture]
    public class ElkScheduleTests
    {
        /// <summary>Where across the slope the riders in these tests come down.</summary>
        private const float RiderX = 12f;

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
        public void TheSameSeed_GivesTheSameHerds_WhateverTheSpeedOrFrameRate()
        {
            // A herd is tried on the first frame the rider is past the z it is due at, so how far
            // past depends on the speed, the frame rate and where the ride began: none of that may
            // change which herds come, or where to the side of the rider's line, or how they stand
            foreach (int seed in new[] { 42, 424242, 31337, 7 })
            {
                for (int missEvery = 0; missEvery <= 2; missEvery++)
                {
                    List<Placed> reference = RideFrames(seed, 0f, 30f, 1f / 60f, missEvery);
                    Assert.Greater(reference.Count, 3, "a whole run has several herds");

                    foreach (float speed in new[] { 21f, 27f, 33f })
                    {
                        foreach (float fps in new[] { 30f, 60f, 144f })
                        {
                            foreach (float start in new[] { 0f, 0.25f, 3.7f })
                            {
                                List<Placed> ride = RideFrames(seed, start, speed, 1f / fps, missEvery);
                                string label = "seed " + seed + ", missing every " + missEvery + ", " + speed + " m/s at "
                                    + fps + " fps from " + start + " m";

                                // Only the last herd may come or not: the rider reaches the end of the
                                // snow above the glacier a frame sooner or later
                                Assert.LessOrEqual(Math.Abs(ride.Count - reference.Count), 1, label);
                                int common = Math.Min(ride.Count, reference.Count);
                                for (int i = 0; i < common; i++)
                                {
                                    ElkSpot expected = reference[i].Spot;
                                    ElkSpot actual = ride[i].Spot;
                                    string herd = label + ", herd " + (i + 1);
                                    Assert.AreEqual(expected.Key, actual.Key, herd);
                                    Assert.AreEqual(expected.Count, actual.Count, herd);
                                    Assert.AreEqual(expected.Yaw, actual.Yaw, herd);
                                    Assert.AreEqual(Math.Sign(expected.X - RiderX), Math.Sign(actual.X - RiderX), herd + ": the same side");
                                }
                            }
                        }
                    }
                }
            }
        }

        [Test]
        public void TheSameSeed_GivesTheSameHerds_WhileTheCapHoldsTheSchedule()
        {
            // While two herds are out no new one is tried (ElkSpecies.TrySpawn), so a herd can come
            // hundreds of metres past the z it was due at: fewer herds may fit in the run, but it
            // must not change which herds come, or where to the side, or how they stand
            foreach (int seed in new[] { 42, 424242, 31337, 7 })
            {
                for (int missEvery = 0; missEvery <= 2; missEvery++)
                {
                    List<Placed> reference = RideFrames(seed, 0f, 30f, 1f / 60f, missEvery);
                    foreach (float hold in new[] { 1200f, 2000f, 3000f })
                    {
                        List<Placed> ride = RideFrames(seed, 0.25f, 27f, 1f / 30f, missEvery, hold);
                        string label = "seed " + seed + ", missing every " + missEvery + ", held " + hold + " m";
                        Assert.Greater(ride.Count, 1, label);
                        Assert.LessOrEqual(ride.Count, reference.Count, label);

                        bool late = false;
                        for (int i = 0; i < ride.Count; i++)
                        {
                            ElkSpot expected = reference[i].Spot;
                            ElkSpot actual = ride[i].Spot;
                            string herd = label + ", herd " + (i + 1);
                            Assert.AreEqual(expected.Key, actual.Key, herd);
                            Assert.AreEqual(expected.Count, actual.Count, herd);
                            Assert.AreEqual(expected.Yaw, actual.Yaw, herd);
                            Assert.AreEqual(Math.Sign(expected.X - RiderX), Math.Sign(actual.X - RiderX), herd + ": the same side");
                            late |= ride[i].RiderZ > reference[i].RiderZ + 100f;
                        }
                        // A hold longer than the longest gap always puts the next herd well past its due point
                        if (hold > ElkSchedule.GapMax) Assert.IsTrue(late, label + ": the hold put a herd well past where it was due");
                    }
                }
            }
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
        public void AHerdTheFogWouldShow_StandsJustPastTheFogLine()
        {
            // The fog of three times of day, as the game sets it
            float dawn = FogHidden(SkyModel.DawnVisibility);
            float midday = FogHidden(SkyModel.MiddayVisibility);
            float storm = FogHidden(SkyModel.StormVisibility);
            const float riderZ = 3700f;

            for (float ahead = ElkSchedule.AheadMin; ahead <= ElkSchedule.AheadMax; ahead += 5f)
            {
                float rolled = riderZ + ahead;
                string label = "rolled " + ahead + " m ahead";

                // The clear midday air hides no spot the rolls can reach: every herd moves out past the fog
                Assert.AreEqual(riderZ + midday + ElkSchedule.FogMargin, ElkSchedule.PastFog(rolled, riderZ, midday), 1e-3f,
                    "midday, " + label);

                // In a storm every spot is deep in the fog already
                Assert.AreEqual(rolled, ElkSchedule.PastFog(rolled, riderZ, storm), "storm, " + label);

                // At dawn the nearer spots move out and the further ones stay where they were rolled
                float atDawn = ElkSchedule.PastFog(rolled, riderZ, dawn);
                if (ahead >= dawn + ElkSchedule.FogMargin) Assert.AreEqual(rolled, atDawn, "dawn, " + label);
                else Assert.AreEqual(riderZ + dawn + ElkSchedule.FogMargin, atDawn, 1e-3f, "dawn, " + label);
            }
        }

        [Test]
        public void WithNoFog_AHerdStandsAsFarOutAsItMay_AndStaysCloseEnoughToKeep()
        {
            const float riderZ = 1500f;
            float furthest = riderZ + ElkSchedule.FogReach + ElkSchedule.FogMargin;
            Assert.AreEqual(furthest, ElkSchedule.PastFog(riderZ + ElkSchedule.AheadMin, riderZ, float.MaxValue), 1e-3f);
            Assert.AreEqual(furthest, ElkSchedule.PastFog(riderZ + ElkSchedule.AheadMax, riderZ, float.MaxValue), 1e-3f);
            Assert.AreEqual(furthest, ElkSchedule.PastFog(riderZ + ElkSchedule.AheadMin, riderZ, float.NaN), 1e-3f,
                "no reading of the fog");

            // Out to the side, and spread round its middle, every elk is still well short of being cleared away
            double reach = Math.Sqrt(Math.Pow(ElkSchedule.FogReach + ElkSchedule.FogMargin, 2) + Math.Pow(ElkSchedule.SideMax, 2));
            Assert.Less(reach + 2f * ElkRules.SpacingMax, WildlifeRules.DespawnDistance);
        }

        [Test]
        public void NearTheGlacier_AHerdMovedPastTheFog_StaysOnTheSnow()
        {
            float midday = FogHidden(SkyModel.MiddayVisibility);
            for (float riderZ = WildlifeRules.LimitZ - 600f; riderZ <= WildlifeRules.LimitZ - ElkSchedule.AheadMin; riderZ += 10f)
            {
                float z = ElkSchedule.PastFog(riderZ + ElkSchedule.AheadMin, riderZ, midday);
                Assert.LessOrEqual(z, WildlifeRules.LimitZ, "rider at " + riderZ);
                Assert.GreaterOrEqual(z, riderZ + ElkSchedule.AheadMin, "rider at " + riderZ + ": never nearer than it was rolled");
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

        // How far off the fog of a time of day hides a new thing, worked out as the game does it
        private static float FogHidden(float visibility)
        {
            return NpcSpawnRules.FogHiddenDistance(SkyModel.FogDensity(visibility));
        }

        // A rider coming straight down the slope from the top in 5 m steps; misses every
        // (missEvery)th try when not zero, as trees and runs would
        private static List<Placed> Ride(int seed, int missEvery)
        {
            return RideFrames(seed, 0f, 5f, 1f, missEvery);
        }

        // A rider coming straight down from startZ at speed metres a second, seen once a frame of
        // dt seconds, a herd tried on the first frame it is due; misses every (missEvery)th try
        // when not zero, as trees and runs would; and after each herd, when holdMetres is above 0,
        // nothing tried for that far, as the cap on herds out at once would
        private static List<Placed> RideFrames(int seed, float startZ, float speed, float dt, int missEvery,
            float holdMetres = 0f)
        {
            var placed = new List<Placed>();
            var schedule = new ElkSchedule();
            schedule.Reset(seed);
            int tries = 0;
            float heldTo = float.MinValue;
            for (int frame = 0; ; frame++)
            {
                float z = startZ + speed * dt * frame;
                if (z > 9200f) break;
                if (z < heldTo) continue;
                if (!schedule.IsDue(z)) continue;

                ElkSpot spot = schedule.Spot(seed, RiderX, z);
                tries++;
                if (missEvery > 0 && tries % (missEvery + 1) == 0)
                {
                    schedule.Miss();
                    continue;
                }

                placed.Add(new Placed { RiderZ = z, Spot = spot });
                schedule.Place(seed, z);
                heldTo = z + holdMetres;
            }
            return placed;
        }
    }
}
