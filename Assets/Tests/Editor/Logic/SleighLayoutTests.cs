using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Sleighs;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Where the sleighs go: rides on the groomed runs with nothing of the slope's own in their way and half the run left
    /// free, Santa's down the drive of every light show clear of its coins and walls, and the next one found from up the hill.
    /// </summary>
    [TestFixture]
    public class SleighLayoutTests
    {
        private static readonly int[] Seeds = { 1, 3, 7, 42, 2026 };
        private static readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();

        private static IEnumerable<(int seed, SleighRide ride)> Rides()
        {
            foreach (int seed in Seeds)
            {
                for (int track = -2; track <= 1; track++)
                {
                    for (int segment = 0; segment < 26; segment++)
                    {
                        if (SleighLayout.TryRide(seed, Settings, track, segment, out SleighRide ride)) yield return (seed, ride);
                    }
                }
            }
        }

        [Test]
        public void Rides_KeepToAGroomedRun_WithHalfOfItFree_AndNothingInTheWay()
        {
            int count = 0;
            var keys = new HashSet<(int, long)>();
            foreach (var (seed, ride) in Rides())
            {
                count++;
                string who = $"seed {seed} at {ride.StartZ:0}";
                Assert.IsFalse(ride.Santa, who);
                Assert.IsTrue(keys.Add((seed, ride.Key)), who + ": two rides with one key");
                Assert.AreNotEqual(0, ride.Key);
                Assert.GreaterOrEqual(ride.EndZ - ride.StartZ, SleighLayout.ShortestRide, who);
                for (double z = ride.StartZ; z <= ride.EndZ; z += 6)
                {
                    double x = ride.Way.X(z);
                    Assert.IsTrue(RunLayout.IsOnGroomedRun(seed, Settings, x - 1.5, z) && RunLayout.IsOnGroomedRun(seed, Settings, x + 1.5, z), $"{who}: off the run at {z:0}");
                    double free = RunLayout.HalfWidth + Math.Abs(x - ride.Way.Middle(z)) - 1.5;
                    Assert.Greater(free, RunLayout.HalfWidth, who + ": no way past");
                }
                for (double z = ride.StartZ; z <= ride.EndZ; z += 12) Assert.IsFalse(TerrainFeatures.IsReserved(seed, Settings, ride.Way.X(z), z), $"{who}: something stands at {z:0}");
            }
            Assert.Greater(count, 5 * Seeds.Length, "hardly anybody goes for a ride");
        }

        [Test]
        public void SomeRides_AreDogsleds_AndSomeAreNot_OnEveryMountain()
        {
            int all = 0, dogs = 0;
            for (int seed = 1; seed <= 24; seed++)
            {
                int here = 0, dogsHere = 0;
                for (int track = -2; track <= 1; track++)
                {
                    for (int segment = 0; segment < 26; segment++)
                    {
                        if (!SleighLayout.TryRide(seed, Settings, track, segment, out SleighRide ride)) continue;
                        here++;
                        if (ride.Dogs) dogsHere++;
                        Assert.AreEqual(ride.Dogs ? SleighKind.Dogs : SleighKind.Ride, ride.Kind);
                    }
                }
                Assert.That(dogsHere, Is.InRange(1, here - 1), "seed " + seed);
                all += here;
                dogs += dogsHere;
            }
            Assert.AreEqual(SleighLayout.DogShare, dogs / (double)all, 0.07);
            Assert.AreEqual(SleighKind.Santa, SleighLayout.Santa(42, 0, 0).Kind);
        }

        [Test]
        public void Santa_HasTheDrive_ClearOfItsCoinsAndEverythingSolid()
        {
            var solids = new List<LightShowSolid>();
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < 3; cycle++)
                {
                    for (int lane = -1; lane <= 1; lane++)
                    {
                        SleighRide ride = SleighLayout.Santa(seed, cycle, lane);
                        double top = CourseMap.SectionStart(CourseSection.LightShow, cycle), middle = LightShowLayout.LaneX(lane);
                        Assert.IsTrue(ride.Santa);
                        Assert.Less(ride.Key, 0);
                        Assert.Greater(ride.StartZ, top);
                        Assert.Less(ride.EndZ, top + LightShowLayout.LastArchV);
                        solids.Clear();
                        LightShowLayout.SolidsInRect(seed, middle - 128, top, middle + 128, top + CourseMap.LightShowLength, false, solids);
                        Assert.IsNotEmpty(solids);
                        for (double z = ride.StartZ; z <= ride.EndZ; z += 3)
                        {
                            double x = ride.Way.X(z), off = Math.Abs(x - LightShowLayout.DriveX(seed, middle, z));
                            Assert.LessOrEqual(off + SleighRules.PairHalfWidth, LightShowLayout.DriveHalf, "over the edge of the drive");
                            Assert.Greater(off - SleighRules.PairHalfWidth, 2.4, "over the coins");
                            foreach (LightShowSolid solid in solids) Assert.Greater(solid.Distance(x, z), 1.5, $"seed {seed} cycle {cycle} lane {lane}: into a wall at {z - top:0}");
                        }
                    }
                }
            }
        }

        [Test]
        public void TheNextRide_IsTheFirstAhead_WithinReach()
        {
            foreach (var (seed, ride) in Rides())
            {
                double x = ride.Way.X(ride.StartZ), z = ride.StartZ - 300;
                Assert.IsTrue(SleighLayout.TryNext(seed, Settings, x, z, 150, 430, 100, out SleighRide next));
                Assert.LessOrEqual(next.StartZ, ride.StartZ);
                Assert.GreaterOrEqual(next.StartZ, z + 150);
                if (Math.Abs(next.StartZ - ride.StartZ) < 1e-9) Assert.AreEqual(ride.Key, next.Key);
            }

            SleighRide santa = SleighLayout.Santa(42, 1, 0);
            Assert.IsTrue(SleighLayout.TryNext(42, Settings, 20, santa.StartZ - 350, 150, 430, 100, out SleighRide found));
            Assert.AreEqual(santa.Key, found.Key);
            Assert.IsFalse(SleighLayout.TryNext(42, Settings, 20, santa.StartZ - 100, 150, 430, 100, out _), "one does not appear before one's nose");
            Assert.IsFalse(SleighLayout.TryNext(42, null, 0, 1000, 150, 430, 100, out _));
        }

        [Test]
        public void LookedForOneStretchAtATime_TheSameRideIsFound()
        {
            foreach (int seed in Seeds)
            {
                var finder = new SleighFinder();
                for (double z = 0; z < 13000; z += 173)
                {
                    bool plain = SleighLayout.TryNext(seed, Settings, 40, z, 150, 430, 170, out SleighRide a);
                    int searches = 0;
                    bool found;
                    SleighRide b;
                    do
                    {
                        finder.Begin();
                        found = SleighLayout.TryNext(seed, Settings, 40, z, 150, 430, 170, out b, finder);
                        Assert.Less(++searches, 40, "it never gets through");
                    }
                    while (finder.Pending);
                    Assert.AreEqual(plain, found, $"seed {seed} at {z}");
                    if (plain) Assert.AreEqual(a.Key, b.Key);
                }
            }
        }

        [Test]
        public void WithoutTheLightShow_OrTheRuns_ThereAreNone()
        {
            var plain = new TerrainFeatureSettings { Runs = false, Sections = false };
            for (double z = 0; z < 26000; z += 250) Assert.IsFalse(SleighLayout.TryNext(7, plain, 0, z, 150, 430, 200, out _), z.ToString());
        }
    }
}
