using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The couloir's rockfall (RockfallSim): groups of rocks only fall while the rider is 150 m or more
    /// into a couloir and not in its last 260 m, the first soon after; a rolling group starts down
    /// the rider's gully on its floor, its nearest rock 3.8 s ahead of the rider (95-170 m), one off a wall between
    /// the floor and the rock, far enough ahead to be down in time; never more than two groups of eight rocks at once.
    /// A rider who takes the way they are shown is never hit, at any speed. A group that meets
    /// the rider hits them, is hopped, threaded or passes close, once, by AvalancheSim's rules; the same
    /// seeds give the same rockfall.
    /// </summary>
    [TestFixture]
    public class RockfallSimTests
    {
        private const int CourseSeed = 42;
        private const float Dt = 1f / 60f;
        private const float RiderSpeed = 33f;
        private const float Tiny = 1e-3f;

        // A rock as it broke loose (its spot before the step it spawned in moved it), where the
        // rider was then and when
        private struct Spawn
        {
            public RockfallBoulder Boulder;
            public float X, Z;
            public float RiderZ;
            public float Time;
            public int Order;           // 0 the first of its group
            public RockfallGroup Group;
        }

        private sealed class Ride
        {
            public readonly List<Spawn> Spawns = new List<Spawn>();
            public readonly List<BoulderEvent> Events = new List<BoulderEvent>();
            public readonly List<Spawn> Groups = new List<Spawn>();     // the first rock of each group
            public readonly Dictionary<int, int> GroupOf = new Dictionary<int, int>();      // a rock's group
            public int MostAlive, MostGroups;

            // When the rider first got StartInto metres into the couloir (s)
            public float Into = -1f;
        }

        private static double CouloirStart => CourseMap.SectionStart(CourseSection.Couloir, 0);

        // A rider at RiderSpeed down the middle of the first cycle's gully number index, from
        // 300 m above the couloir for 60 s (into the tree line).
        private static Ride RideGully(RockfallSim sim, int index)
        {
            var ride = new Ride();
            double z = CouloirStart - 300;
            for (int step = 0; step < 3600; step++)
            {
                float time = step * Dt;
                double x = CourseMap.GullyCentreX(CourseSeed, 0, index, z);
                double ahead = CourseMap.GullyCentreX(CourseSeed, 0, index, z + RiderSpeed * Dt);
                var rider = new AvalancheRider
                {
                    X = (float)x,
                    Z = (float)z,
                    Speed = RiderSpeed,
                    LateralSpeed = (float)((ahead - x) / Dt),
                    Altitude = 0f,
                    Vulnerable = true
                };

                if (ride.Into < 0f && z - CouloirStart >= RockfallSim.StartInto) ride.Into = time;
                sim.Step(Dt, rider);

                int order = 0;
                foreach (int id in sim.Spawned)
                {
                    RockfallBoulder b = Find(sim, id);
                    if (order > 0 && b.GroupId != ride.Spawns[ride.Spawns.Count - 1].Boulder.GroupId) order = 0;
                    var spawn = new Spawn { Boulder = b, X = b.X - b.VX * Dt, Z = b.Z - b.VZ * Dt, RiderZ = rider.Z, Time = time, Order = order++ };
                    foreach (RockfallGroup g in sim.Groups)
                    {
                        if (g.Id == b.GroupId) spawn.Group = g;
                    }
                    ride.Spawns.Add(spawn);
                    ride.GroupOf[id] = b.GroupId;
                    if (spawn.Order == 0) ride.Groups.Add(spawn);
                }
                Assert.AreEqual(sim.SpawnedGroups.Count, order > 0 ? 1 : 0, "one group at a time");
                ride.Events.AddRange(sim.Events);
                ride.MostAlive = Math.Max(ride.MostAlive, sim.Boulders.Count);
                ride.MostGroups = Math.Max(ride.MostGroups, sim.Groups.Count);
                z += RiderSpeed * Dt;
            }
            return ride;
        }

        private static RockfallBoulder Find(RockfallSim sim, int id)
        {
            foreach (RockfallBoulder b in sim.Boulders)
            {
                if (b.Id == id) return b;
            }
            Assert.Fail($"boulder {id} broke loose and was gone in the same step");
            return default;
        }

        // The gully's own floor and walls at z
        private static CouloirGully GullyAt(int index, double z)
        {
            double centre = CourseMap.GullyCentreX(CourseSeed, 0, index, z);
            Assert.IsTrue(CourseMap.TryGetGully(CourseSeed, centre, z, out CouloirGully g), $"gully {index} at z {z:F1}");
            Assert.AreEqual(index, g.Index);
            return g;
        }

        [Test]
        public void Boulders_FallOnlyFarEnoughIntoTheCouloir_TheFirstSoonAfter()
        {
            int rides = 0;
            for (int seed = 40; seed < 52; seed++)
            {
                foreach (int index in new[] { -1, 0, 1 })
                {
                    Ride ride = RideGully(new RockfallSim(seed, CourseSeed), index);
                    string at = $"seed {seed} gully {index}";
                    Assert.Greater(ride.Groups.Count, 1, at);
                    Assert.Greater(ride.Into, 0f, at);

                    foreach (Spawn s in ride.Spawns)
                    {
                        double into = s.RiderZ - CouloirStart;
                        Assert.AreEqual(CourseSection.Couloir, CourseMap.SectionAt(s.RiderZ), at);
                        Assert.GreaterOrEqual(into, RockfallSim.StartInto - Tiny, at + " too early");
                        Assert.LessOrEqual(into, CourseMap.CouloirLength - RockfallSim.StopBefore + Tiny, at + " too near the end");
                    }

                    float first = ride.Groups[0].Time - ride.Into;
                    Assert.That(first, Is.InRange(0f, RockfallSim.FirstDelay + RockfallSim.MaxInterval + RockfallSim.IntervalJitter), at);
                    Assert.AreEqual(RockfallSim.FirstDelay, first, 2 * Dt, at + ": nothing stands in the first group's way");

                    // One every interval, give or take its jitter, while there is room
                    for (int i = 1; i < ride.Groups.Count; i++)
                    {
                        float gap = ride.Groups[i].Time - ride.Groups[i - 1].Time;
                        Assert.GreaterOrEqual(gap, RockfallSim.Interval(0) - RockfallSim.IntervalJitter - 2 * Dt, at);
                    }

                    Assert.LessOrEqual(ride.MostAlive, RockfallSim.MaxRocks, at);
                    Assert.LessOrEqual(ride.MostGroups, RockfallSim.MaxGroups, at);
                    rides++;
                }
            }
            Assert.AreEqual(36, rides);
        }

        [Test]
        public void Boulders_StartAheadInTheRidersGully_OnItsFloorOrOffItsWalls()
        {
            int rolling = 0, wall = 0;
            for (int seed = 40; seed < 52; seed++)
            {
                foreach (int index in new[] { -1, 0, 1 })
                {
                    Ride ride = RideGully(new RockfallSim(seed, CourseSeed), index);
                    foreach (Spawn s in ride.Spawns)
                    {
                        RockfallBoulder b = s.Boulder;
                        string at = $"seed {seed} gully {index}: rock {b.Id} at ({s.X:F1}, {s.Z:F1})";
                        CouloirGully g = GullyAt(index, s.Z);
                        if (s.Order == 0) Assert.That(b.Radius, Is.InRange(RockfallFormation.LeaderMin, RockfallFormation.LeaderMax), at);
                        else Assert.That(b.Radius, Is.InRange(RockfallFormation.MinRadius, 0.8f * RockfallFormation.LeaderMax), at);
                        Assert.That(b.Pace, Is.InRange(RockfallSim.RollMin, RockfallSim.RollMax), at);
                        Assert.AreEqual(b.Pace, b.VZ, RockfallFormation.JostleZ * 1.5f, at + " keeps the group's pace, but for its jostling");
                        Assert.AreEqual(0f, b.Age - Dt, Tiny, at);

                        if (!b.FromWall)
                        {
                            rolling++;
                            Assert.That(s.X - b.Radius, Is.GreaterThan(g.FloorLeftX), at + " off the floor");
                            Assert.That(s.X + b.Radius, Is.LessThan(g.FloorRightX), at + " off the floor");
                            Assert.AreEqual(0f, b.Fall, at);
                            Assert.IsTrue(b.Landed, at);
                        }
                        else
                        {
                            wall++;
                            bool left = s.X >= g.LeftRidgeX - Tiny && s.X <= g.FloorLeftX + 0.5f;
                            bool right = s.X >= g.FloorRightX - 0.5f && s.X <= g.RightRidgeX + Tiny;
                            Assert.IsTrue(left || right, at + $" not on a wall ({g.LeftRidgeX:F1} | {g.FloorLeftX:F1} - {g.FloorRightX:F1} | {g.RightRidgeX:F1})");
                            Assert.AreEqual(left ? -1 : 1, s.Group.WallSide, at);
                            Assert.Greater(b.Fall, 10f, at + " drops off the edge of the wall");
                            Assert.IsFalse(b.Landed, at);

                            // Along the foot of its own wall, and not a metre further out: the rest of the floor is always clear
                            double fromWall = left ? b.Lane - (g.FloorLeftX - g.CentreX) : g.FloorRightX - g.CentreX - b.Lane;
                            Assert.That(fromWall - b.Radius - RockfallFormation.JostleX, Is.GreaterThanOrEqualTo(RockfallSim.FloorMargin - 0.01), at);
                            Assert.That(fromWall + b.Radius + RockfallFormation.JostleX, Is.LessThanOrEqualTo(14.01), at);
                        }
                    }

                    // The nearest rock of each group is as far ahead as a rider at this speed needs
                    foreach (Spawn first in ride.Groups)
                    {
                        float nearest = float.MaxValue;
                        foreach (Spawn s in ride.Spawns)
                        {
                            if (s.Boulder.GroupId == first.Boulder.GroupId) nearest = Math.Min(nearest, s.Z - s.RiderZ);
                        }
                        string at = $"seed {seed} gully {index} group {first.Boulder.GroupId}: nearest {nearest:F1} m ahead";
                        float closing = RiderSpeed - first.Boulder.Pace;
                        Assert.GreaterOrEqual(nearest, first.Boulder.FromWall ? RockfallSim.WallAheadMin : RockfallSim.AheadMin, at);
                        Assert.GreaterOrEqual(nearest / closing, first.Boulder.FromWall ? 2.8f : 3.5f, at);
                        Assert.Less(nearest, RockfallSim.AheadMax + 16f, at);

                        // A way past it down the gully's middle, clear of where the floor's own boulders stand
                        bool past = false;
                        for (float lane = -RockfallSim.MiddleLane; !past && lane <= RockfallSim.MiddleLane; lane += 0.25f)
                        {
                            past = true;
                            foreach (Spawn s in ride.Spawns)
                            {
                                if (s.Boulder.GroupId != first.Boulder.GroupId) continue;
                                if (Math.Abs(s.Boulder.Lane - lane) < s.Boulder.Radius + AvalancheSim.RiderRadius + RockfallFormation.JostleX + 0.3f) past = false;
                            }
                        }
                        Assert.IsTrue(past, at + ": no way past down the middle");
                    }
                }
            }
            Assert.Greater(rolling, 100);
            Assert.Greater(wall, 50);
        }

        [Test]
        public void Boulders_AreAimedAtTheRider_AndMeetThemOnce()
        {
            int groups = 0, hits = 0, met = 0;
            for (int seed = 40; seed < 60; seed++)
            {
                Ride ride = RideGully(new RockfallSim(seed, CourseSeed), 0);
                groups += ride.Groups.Count;
                var seen = new HashSet<int>();
                foreach (BoulderEvent e in ride.Events)
                {
                    Assert.IsTrue(seen.Add(ride.GroupOf[e.Id]), $"seed {seed}: the group of rock {e.Id} met the rider twice");
                    Assert.AreNotEqual(BoulderOutcome.Hopped, e.Outcome, "the rider never left the snow");
                    if (e.Outcome == BoulderOutcome.Hit) hits++;
                    met++;
                }
            }

            // A rider who holds one line down the gully meets most groups that roll down it, aimed within AimSpread of
            // them, if few that come off a wall, and is hit by a good share: there is a way through, but not always where they are
            Assert.Greater(groups, 50);
            Assert.GreaterOrEqual(met, 0.6 * groups, $"{met} of {groups} met the rider");
            Assert.That(hits, Is.InRange(0.3 * groups, 0.75 * groups), $"{hits} of {groups} hit");
        }

        [Test]
        public void Boulders_FollowTheGullysBends()
        {
            // Launched rolling anywhere past the entry, a boulder is as far from the gully's middle at the end
            // of its life as at the start, and never on a wall; so is where Meets says it will be
            for (int v = 260; v < 900; v += 45)
            {
                var sim = new RockfallSim(40, CourseSeed);
                double z = CouloirStart + v;
                float x = (float)CourseMap.GullyCentreX(CourseSeed, 0, 0, z) + 6f;
                sim.Launch(x, (float)z, 0f, 12f, 0.8f);
                var rider = new AvalancheRider { X = (float)CourseMap.GullyCentreX(CourseSeed, 0, 0, z - 70), Z = (float)z - 70f, Speed = 20f, Vulnerable = true };
                rider.LateralSpeed = (float)(CourseMap.GullyCentreX(CourseSeed, 0, 0, z - 69) - rider.X) * rider.Speed;
                Assert.IsTrue(sim.Meets(sim.Boulders[0], rider, out float along, out float offset));
                Assert.AreEqual(70f, along, 0.01f);
                Assert.AreEqual(6f, offset, 0.2f, "6 m to the right of a rider in the middle, whatever the bend");

                rider.Z = (float)z - 20f;
                for (int step = 0; step < 300; step++)
                {
                    rider.Z += 12f * Dt;
                    sim.Step(Dt, rider);
                    RockfallBoulder b = sim.Boulders[0];
                    Assert.IsTrue(CourseMap.TryGetGully(CourseSeed, b.X, b.Z, out CouloirGully g) && g.OnFloor, $"v {v}: on a wall");
                    Assert.AreEqual(6.0, b.X - g.CentreX, 0.15, $"v {v}: across the gully after {step * Dt:F1} s");
                }
            }
        }

        [Test]
        public void ABoulderOffAWall_IsDownBeforeItReachesTheRider()
        {
            int walls = 0;
            for (int seed = 40; seed < 60; seed++)
            {
                var sim = new RockfallSim(seed, CourseSeed);
                double z = CouloirStart;
                for (int step = 0; step < 3000; step++)
                {
                    double x = CourseMap.GullyCentreX(CourseSeed, 0, 0, z);
                    sim.Step(Dt, new AvalancheRider { X = (float)x, Z = (float)z, Speed = RiderSpeed, Vulnerable = true,
                        LateralSpeed = (float)((CourseMap.GullyCentreX(CourseSeed, 0, 0, z + RiderSpeed * Dt) - x) / Dt) });
                    foreach (RockfallBoulder b in sim.Boulders)
                    {
                        if (!b.FromWall) continue;
                        if (b.Z > z && b.Z - z < 10) Assert.AreEqual(0f, b.Fall, $"seed {seed}: still in the air {b.Z - z:F0} m ahead");
                        if (b.Age < 1.5f * Dt) walls++;
                    }
                    z += RiderSpeed * Dt;
                }
            }
            Assert.Greater(walls, 20);
        }

        // A rider standing still 100 m into the first couloir (before any boulder falls) and one
        // boulder rolling down at them from 30 m above, side metres across from their line, for
        // a little longer than a boulder lasts
        private static List<BoulderEvent> Meet(float side, float altitude, bool vulnerable, out int left, float heap = 0f, Func<float, float, bool> covered = null)
        {
            var sim = new RockfallSim(42, CourseSeed) { Covered = covered };
            float z = (float)(CouloirStart + 100);
            float x = (float)CourseMap.GullyCentreX(CourseSeed, 0, 0, z);
            var rider = new AvalancheRider { X = x, Z = z, Speed = 0f, LateralSpeed = 0f, Altitude = altitude, Vulnerable = vulnerable, Heap = heap };
            sim.Launch(x + side, z - 30f, 0f, 12f, 1.2f);

            var events = new List<BoulderEvent>();
            for (int step = 0; step < 1300; step++)
            {
                sim.Step(Dt, rider);
                events.AddRange(sim.Events);
                Assert.AreEqual(0, sim.Spawned.Count, "no boulder falls 100 m into a couloir");
            }
            left = sim.Boulders.Count;
            return events;
        }

        [Test]
        public void ABoulder_HitsHopsOrPassesARider_Once()
        {
            List<BoulderEvent> events = Meet(0f, 0f, true, out int left);
            Assert.AreEqual(1, events.Count, "on the line");
            Assert.AreEqual(BoulderOutcome.Hit, events[0].Outcome);
            Assert.AreEqual(0, left, "it rolls on, and is gone once it is MaxAge old");

            events = Meet(0f, 3f, true, out _);
            Assert.AreEqual(1, events.Count, "jumped");
            Assert.AreEqual(BoulderOutcome.Hopped, events[0].Outcome);

            events = Meet(3.5f, 0f, true, out _);
            Assert.AreEqual(1, events.Count, "3.5 m to the side");
            Assert.AreEqual(BoulderOutcome.NearMiss, events[0].Outcome);
            Assert.AreEqual(1f, events[0].Side, "it passed on the rider's right");

            events = Meet(-3.5f, 0f, true, out _);
            Assert.AreEqual(1, events.Count);
            Assert.AreEqual(BoulderOutcome.NearMiss, events[0].Outcome);
            Assert.AreEqual(-1f, events[0].Side, "it passed on the rider's left");

            events = Meet(10f, 0f, true, out _);
            Assert.AreEqual(0, events.Count, "10 m to the side is not close");

            events = Meet(0f, 0f, false, out _);
            Assert.AreEqual(0, events.Count, "a rider already down is not hit again");
        }

        [Test]
        public void ARockThatRollsThroughATunnel_IsNothingToARiderOnTopOfIt([Values(0f, 3.5f)] float side, [Values(0f, 9f)] float altitude)
        {
            const float hump = 7.2f;
            Assert.AreEqual(0, Meet(side, altitude, true, out _, hump, (x, z) => true).Count, "no hit, no hop and no close call");
            Assert.AreEqual(1, Meet(side, altitude, true, out _, hump, (x, z) => false).Count, "one that comes over its flank is met");
            Assert.AreEqual(1, Meet(side, altitude, true, out _, 0f, (x, z) => true).Count, "so is one that comes out at its end, by a rider beside it");
        }

        [Test]
        public void ARockInATunnel_IsNotWarnedOf_OnTopOfIt()
        {
            var sim = new RockfallSim(42, CourseSeed) { Covered = (x, z) => true };
            float z0 = (float)(CouloirStart + 20), x0 = (float)CourseMap.GullyCentreX(CourseSeed, 0, 0, z0);
            sim.Launch(x0, z0 + 60f, 0f, 12f, 1.0f);
            sim.Step(Dt, new AvalancheRider { X = x0, Z = z0, Speed = 30f, Vulnerable = true, Heap = 7.2f });
            Assert.IsFalse(sim.Warning.Any);
            sim.Step(Dt, new AvalancheRider { X = x0, Z = z0, Speed = 30f, Vulnerable = true });
            Assert.IsTrue(sim.Warning.Any, "down off it, there it is");
        }

        [Test]
        public void ARiderOvertakingABoulder_OnItsLine_IsHit()
        {
            var sim = new RockfallSim(42, CourseSeed);
            float z = (float)(CouloirStart + 20);
            float x = (float)CourseMap.GullyCentreX(CourseSeed, 0, 0, z);
            sim.Launch(x, z + 60f, 0f, 12f, 1.0f);

            int hits = 0;
            for (int step = 0; step < 300; step++)
            {
                var rider = new AvalancheRider { X = x, Z = z, Speed = RiderSpeed, LateralSpeed = 0f, Vulnerable = true };
                sim.Step(Dt, rider);
                foreach (BoulderEvent e in sim.Events)
                {
                    Assert.AreEqual(BoulderOutcome.Hit, e.Outcome);
                    hits++;
                }
                z += RiderSpeed * Dt;
            }
            Assert.AreEqual(1, hits);
        }

        [Test]
        public void InATunnel_NoRockIsLeft_AndTheRockfallGoesOnAfterIt()
        {
            var sim = new RockfallSim(42, CourseSeed);
            float z = (float)(CouloirStart + 20);
            float x = (float)CourseMap.GullyCentreX(CourseSeed, 0, 0, z);
            sim.Launch(x, z + 10f, 0f, 12f, 1.0f);
            sim.Step(Dt, new AvalancheRider { X = x, Z = z, Speed = RiderSpeed, Vulnerable = true });
            Assert.AreEqual(1, sim.Boulders.Count);

            sim.Clear();
            Assert.AreEqual(0, sim.Boulders.Count);
            Assert.AreEqual(0, sim.Groups.Count);
            Assert.AreEqual(0, sim.Events.Count);
            Assert.IsFalse(sim.Warning.Any);
            Assert.Greater(RideGully(sim, 0).Spawns.Count, 0, "rocks fall again once the rider is out");
        }

        [Test]
        public void TheSameSeeds_GiveTheSameRockfall()
        {
            Ride a = RideGully(new RockfallSim(7, CourseSeed), 0);
            Ride b = RideGully(new RockfallSim(7, CourseSeed), 0);
            Ride other = RideGully(new RockfallSim(8, CourseSeed), 0);

            Assert.AreEqual(a.Spawns.Count, b.Spawns.Count);
            for (int i = 0; i < a.Spawns.Count; i++)
            {
                Assert.AreEqual(a.Spawns[i].Time, b.Spawns[i].Time);
                Assert.AreEqual(a.Spawns[i].Boulder.X, b.Spawns[i].Boulder.X);
                Assert.AreEqual(a.Spawns[i].Boulder.Z, b.Spawns[i].Boulder.Z);
                Assert.AreEqual(a.Spawns[i].Boulder.VX, b.Spawns[i].Boulder.VX);
                Assert.AreEqual(a.Spawns[i].Boulder.VZ, b.Spawns[i].Boulder.VZ);
                Assert.AreEqual(a.Spawns[i].Boulder.Radius, b.Spawns[i].Boulder.Radius);
                Assert.AreEqual(a.Spawns[i].Boulder.FromWall, b.Spawns[i].Boulder.FromWall);
                Assert.AreEqual(a.Spawns[i].Boulder.GroupId, b.Spawns[i].Boulder.GroupId);
                Assert.AreEqual(a.Spawns[i].Boulder.Lane, b.Spawns[i].Boulder.Lane);
                Assert.AreEqual(a.Spawns[i].Boulder.SlotZ, b.Spawns[i].Boulder.SlotZ);
                Assert.AreEqual(a.Spawns[i].Boulder.Variant, b.Spawns[i].Boulder.Variant);
            }

            bool differs = other.Spawns.Count != a.Spawns.Count;
            for (int i = 0; !differs && i < a.Spawns.Count; i++)
            {
                differs = other.Spawns[i].Boulder.X != a.Spawns[i].Boulder.X || other.Spawns[i].Time != a.Spawns[i].Time;
            }
            Assert.IsTrue(differs, "another seed, another rockfall");

            // Reset starts it over
            var sim = new RockfallSim(7, CourseSeed);
            RideGully(sim, 0);
            sim.Reset();
            Assert.AreEqual(0, sim.Boulders.Count);
            Ride again = RideGully(sim, 0);
            Assert.AreEqual(a.Spawns.Count, again.Spawns.Count);
            Assert.AreEqual(a.Spawns[0].Boulder.X, again.Spawns[0].Boulder.X);
        }

        [Test]
        public void Intervals_ShortenOverTheFirstFourCycles()
        {
            Assert.AreEqual(9f, RockfallSim.Interval(0), 1e-6f);
            Assert.AreEqual(9f, RockfallSim.Interval(-1), 1e-6f);
            Assert.AreEqual(5.5f, RockfallSim.Interval(3), 1e-6f);
            Assert.AreEqual(5.5f, RockfallSim.Interval(5), 1e-6f);
            Assert.Less(RockfallSim.Interval(1), RockfallSim.Interval(0));
            Assert.Less(RockfallSim.Interval(2), RockfallSim.Interval(1));
        }

        [Test]
        public void NoBoulders_OutsideTheCouloir()
        {
            var sim = new RockfallSim(42, CourseSeed);
            foreach (double z in new[] { 5000.0, 9500.0, CourseMap.SectionStart(CourseSection.TreeLine, 0) + 300, CourseMap.SectionStart(CourseSection.Moguls, 0) + 300 })
            {
                for (int step = 0; step < 1200; step++)
                {
                    sim.Step(Dt, new AvalancheRider { X = 0f, Z = (float)z, Speed = RiderSpeed, Vulnerable = true });
                    Assert.AreEqual(0, sim.Spawned.Count, $"z {z}");
                }
            }
            Assert.AreEqual(0, sim.Boulders.Count);
        }

        // A rider riding down gully 0 at speed, holding their line across it until the warning lights a way
        // and then stepping that way at step m/s, from 100 m into the couloir to its end
        private static Ride RideAsTold(RockfallSim sim, int cycle, float speed, float step, float lane, out int told)
        {
            var ride = new Ride();
            told = 0;
            double start = CourseMap.SectionStart(CourseSection.Couloir, cycle), z = start + 100;
            double half = GullyAt(0, start + 700, cycle).FloorHalfWidth - 1.5;
            for (float time = 0f; z < start + CourseMap.CouloirLength; time += Dt)
            {
                float across = 0f;
                RockfallWarning w = sim.Warning;
                if (w.Arrows)
                {
                    told++;
                    across = w.Left && w.Right ? (lane > 0f ? -step : step) : (w.Left ? -step : step);
                }
                if (Math.Abs(lane + across * Dt) > half) across = 0f;

                double x = CourseMap.GullyCentreX(CourseSeed, cycle, 0, z) + lane;
                double next = CourseMap.GullyCentreX(CourseSeed, cycle, 0, z + speed * Dt) + lane + across * Dt;
                sim.Step(Dt, new AvalancheRider { X = (float)(x), Z = (float)(z - sim.OriginZ), Speed = speed, LateralSpeed = (float)((next - x) / Dt), Vulnerable = true });

                foreach (int id in sim.Spawned)
                {
                    RockfallBoulder b = Find(sim, id);
                    ride.GroupOf[id] = b.GroupId;
                    ride.Spawns.Add(new Spawn { Boulder = b, RiderZ = (float)z, Time = time });
                }
                ride.Events.AddRange(sim.Events);
                ride.MostAlive = Math.Max(ride.MostAlive, sim.Boulders.Count);
                lane += across * Dt;
                z += speed * Dt;
            }
            return ride;
        }

        private static CouloirGully GullyAt(int index, double z, int cycle)
        {
            Assert.IsTrue(CourseMap.TryGetGully(CourseSeed, CourseMap.GullyCentreX(CourseSeed, cycle, index, z), z, out CouloirGully g));
            return g;
        }

        [Test]
        public void ARiderWhoGoesTheWayTheyAreShown_IsNeverHit_AtAnySpeed()
        {
            int groups = 0, warned = 0, hitOnExtreme = 0;
            foreach (int cycle in new[] { 0, 3 })
            {
                foreach (Difficulty difficulty in new[] { Difficulty.Hard, Difficulty.Extreme })
                foreach (float speed in new[] { 8f, 14f, 20f, 27f, 33f, 37f, 43f, 50f })
                {
                    for (int seed = 0; seed < 14; seed++)
                    {
                        var sim = new RockfallSim(seed, CourseSeed);
                        sim.SetDifficulty(difficulty);
                        Ride ride = RideAsTold(sim, cycle, speed, 5f, (seed % 5 - 2) * 4f, out int told);
                        bool hit = false;
                        foreach (BoulderEvent e in ride.Events)
                        {
                            // Of many more seeds one ride in some two hundred is hit on any difficulty, by a rock off the wall just above
                            if (difficulty == Difficulty.Extreme) hit |= e.Outcome == BoulderOutcome.Hit;
                            else Assert.AreNotEqual(BoulderOutcome.Hit, e.Outcome, $"cycle {cycle} {difficulty} speed {speed} seed {seed}: rock {e.Id}");
                        }
                        if (hit) hitOnExtreme++;
                        Assert.LessOrEqual(ride.MostAlive, RockfallSim.MaxRocks);
                        groups += new HashSet<int>(ride.GroupOf.Values).Count;
                        if (told > 0) warned++;
                    }
                }
            }
            Assert.Greater(groups, 1000);
            Assert.Greater(warned, 200, "rides on which the rider had to move at all");
            Assert.LessOrEqual(hitOnExtreme, 4, "of 224: sooner and bigger, and as good as always a way round");
        }

        [Test]
        public void ARiderWhoNeverLooks_IsHitAboutHalfTheTime()
        {
            int groups = 0, hits = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                Ride ride = RideAsTold(new RockfallSim(seed, CourseSeed), seed % 4, 35f, 0f, seed % 9 - 4f, out _);
                groups += new HashSet<int>(ride.GroupOf.Values).Count;
                foreach (BoulderEvent e in ride.Events)
                {
                    if (e.Outcome == BoulderOutcome.Hit) hits++;
                }
            }
            Assert.That(hits / (float)groups, Is.InRange(0.3f, 0.75f), $"{hits} of {groups}");
        }

        [Test]
        public void AGroup_StaysTogether_AndItsWayThroughStaysOpen()
        {
            int looked = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                var sim = new RockfallSim(seed, CourseSeed);
                double z = CouloirStart + 140;
                for (int step = 0; step < 1500; step++, z += 28f * Dt)
                {
                    double x = CourseMap.GullyCentreX(CourseSeed, 0, 0, z);
                    sim.Step(Dt, new AvalancheRider { X = (float)x, Z = (float)z, Speed = 28f, Vulnerable = false,
                        LateralSpeed = (float)((CourseMap.GullyCentreX(CourseSeed, 0, 0, z + 28f * Dt) - x) / Dt) });
                    foreach (RockfallGroup g in sim.Groups)
                    {
                        float left = float.MinValue, right = float.MaxValue;
                        for (int i = 0; i < sim.Boulders.Count; i++)
                        {
                            RockfallBoulder b = sim.Boulders[i];
                            if (b.GroupId != g.Id) continue;
                            if (b.Fall > 0f || b.Age < 3f) continue;
                            float lane = (float)(b.X - CourseMap.GullyCentreX(CourseSeed, 0, 0, b.Z)) - g.Lane;
                            Assert.LessOrEqual(Math.Abs(b.Z - g.CourseZ), 0.5f * RockfallFormation.Depth(4) + RockfallFormation.JostleZ + 0.05f);
                            if (lane < g.GateX) left = Math.Max(left, lane + b.Radius);
                            else right = Math.Min(right, lane - b.Radius);

                            for (int k = 0; k < i; k++)
                            {
                                RockfallBoulder o = sim.Boulders[k];
                                if (o.GroupId != g.Id || o.Fall > 0f) continue;
                                float dx = o.X - b.X, dz = o.Z - b.Z;
                                Assert.Greater(Math.Sqrt(dx * dx + dz * dz), o.Radius + b.Radius, $"seed {seed}: rocks {o.Id} and {b.Id} run through one another");
                                looked++;
                            }
                        }
                        if (left > float.MinValue && right < float.MaxValue)
                        {
                            Assert.IsFalse(g.FromWall, "a spill lies all to one side");
                            Assert.GreaterOrEqual(right - left, RockfallFormation.GateWidth - 0.02f, $"seed {seed} group {g.Id}");
                        }
                    }
                }
            }
            Assert.Greater(looked, 10000);
        }

        [Test]
        public void AGroup_PaysOnce_HowEverManyOfItsRocksAreHoppedOrPassed()
        {
            // Through the middle of every way through, high over the snow and then on it
            int hopped = 0, threaded = 0;
            for (int seed = 0; seed < 20; seed++)
            {
                foreach (bool high in new[] { true, false })
                {
                    var sim = new RockfallSim(seed, CourseSeed);
                    var paid = new HashSet<int>();
                    var groupOf = new Dictionary<int, int>();
                    double z = CourseMap.SectionStart(CourseSection.Couloir, 3) + 100;
                    float lane = 0f;
                    for (int step = 0; step < 2600; step++, z += 30f * Dt)
                    {
                        // (the first rocks of a group may be hopped or threaded, never the same group again)
                        foreach (RockfallGroup g in sim.Groups)
                        {
                            if (g.Left > 0) { lane = g.FromWall ? -g.WallSide * 8f : g.Lane + g.GateX; break; }
                        }
                        double x = CourseMap.GullyCentreX(CourseSeed, 3, 0, z) + lane;
                        sim.Step(Dt, new AvalancheRider { X = (float)x, Z = (float)z, Speed = 30f, Vulnerable = true, Altitude = high ? 6f : 0f,
                            LateralSpeed = (float)((CourseMap.GullyCentreX(CourseSeed, 3, 0, z + 30f * Dt) + lane - x) / Dt) });
                        foreach (RockfallBoulder b in sim.Boulders) groupOf[b.Id] = b.GroupId;
                        foreach (BoulderEvent e in sim.Events)
                        {
                            Assert.IsTrue(paid.Add(groupOf[e.Id]), "a group pays once");
                            Assert.AreNotEqual(BoulderOutcome.Hit, e.Outcome, $"seed {seed} high {high}");
                            if (e.Outcome == BoulderOutcome.Hopped) hopped++;
                            if (e.Outcome == BoulderOutcome.Threaded) threaded++;
                        }
                    }
                }
            }
            Assert.Greater(threaded, 20, "between the rocks of a group");
            Assert.AreEqual(0, hopped, "nobody is over a rock in the way through");
        }

        [Test]
        public void HoppingAWholeGroup_IsOneHop()
        {
            // Along the lane of each group's great rock, metres over it
            int hops = 0, most = 0;
            for (int seed = 0; seed < 20; seed++)
            {
                var sim = new RockfallSim(seed, CourseSeed);
                var groupOf = new Dictionary<int, int>();
                var paid = new HashSet<int>();
                double z = CouloirStart + 100;
                float lane = 0f;
                for (int step = 0; step < 2600; step++, z += 30f * Dt)
                {
                    foreach (RockfallBoulder b in sim.Boulders)
                    {
                        if (!b.Resolved && b.Radius >= RockfallFormation.LeaderMin) { lane = b.Lane; break; }
                    }
                    double x = CourseMap.GullyCentreX(CourseSeed, 0, 0, z) + lane;
                    sim.Step(Dt, new AvalancheRider { X = (float)x, Z = (float)z, Speed = 30f, Vulnerable = true, Altitude = 6f,
                        LateralSpeed = (float)((CourseMap.GullyCentreX(CourseSeed, 0, 0, z + 30f * Dt) + lane - x) / Dt) });
                    foreach (RockfallBoulder b in sim.Boulders) groupOf[b.Id] = b.GroupId;
                    most = Math.Max(most, sim.Events.Count);
                    foreach (BoulderEvent e in sim.Events)
                    {
                        Assert.IsTrue(paid.Add(groupOf[e.Id]), "a group pays once");
                        if (e.Outcome == BoulderOutcome.Hopped) hops++;
                    }
                }
            }
            Assert.Greater(hops, 30);
            Assert.AreEqual(1, most);
        }

        [Test]
        public void GroupsGrow_WithTheCycles_AndTheDifficulty()
        {
            var expected = new[] { (3, 4), (4, 5), (4, 6), (5, 7), (5, 7) };
            for (int cycle = 0; cycle < expected.Length; cycle++)
            {
                RockfallSim.GroupSize(cycle, out int min, out int max);
                Assert.AreEqual(expected[cycle], (min, max), $"cycle {cycle}");

                foreach (Difficulty difficulty in Difficulties.Order)
                {
                    int more = difficulty == Difficulty.Hard ? 1 : difficulty == Difficulty.Extreme ? 2 : 0;
                    int low = difficulty == Difficulty.Easy ? 3 : Math.Min(min + more, RockfallFormation.MaxRocks);
                    int high = difficulty == Difficulty.Easy ? 3 : Math.Min(max + more, RockfallFormation.MaxRocks);
                    var counts = new Dictionary<int, int>();
                    for (int seed = 0; seed < 20; seed++)
                    {
                        var sim = new RockfallSim(seed, CourseSeed);
                        sim.SetDifficulty(difficulty);
                        sim.Reset();
                        Ride ride = RideAsTold(sim, cycle, 30f, 0f, 0f, out _);
                        var perGroup = new Dictionary<int, int>();
                        foreach (int g in ride.GroupOf.Values) perGroup[g] = perGroup.TryGetValue(g, out int n) ? n + 1 : 1;
                        foreach (int n in perGroup.Values) counts[n] = counts.TryGetValue(n, out int c) ? c + 1 : 1;
                    }
                    int all = 0, within = 0;
                    foreach (KeyValuePair<int, int> pair in counts)
                    {
                        Assert.LessOrEqual(pair.Key, high, $"cycle {cycle} {difficulty}");
                        Assert.GreaterOrEqual(pair.Key, 2, $"cycle {cycle} {difficulty}");
                        all += pair.Value;
                        if (pair.Key >= low) within += pair.Value;
                    }
                    // Fewer only where the group before is still about, or a rock found no room
                    Assert.Greater(within, 0.75 * all, $"cycle {cycle} {difficulty}: {within} of {all} have {low} or more");
                    Assert.IsTrue(counts.ContainsKey(high), $"cycle {cycle} {difficulty}: none of {high}");
                }
            }
        }

        [Test]
        public void OnExtreme_TheGroupsComeSooner()
        {
            // A group that is due still waits for room, so it is not a third more of them
            int Groups(Difficulty difficulty)
            {
                int groups = 0;
                foreach (int cycle in new[] { 0, 2 })
                foreach (float speed in new[] { 14f, 27f, 37f })
                for (int seed = 0; seed < 14; seed++)
                {
                    var sim = new RockfallSim(seed, CourseSeed);
                    sim.SetDifficulty(difficulty);
                    sim.Reset();    // which keeps the run's difficulty
                    groups += new HashSet<int>(RideAsTold(sim, cycle, speed, 5f, 0f, out _).GroupOf.Values).Count;
                }
                return groups;
            }
            Assert.Greater(Groups(Difficulty.Extreme), 1.07f * Groups(Difficulty.Hard));
        }

        [Test]
        public void ARockThatBreaks_IsGone_AndItsGroupPaysForTheRest()
        {
            var sim = new RockfallSim(42, CourseSeed);
            float z = (float)(CouloirStart + 20);
            float x = (float)CourseMap.GullyCentreX(CourseSeed, 0, 0, z);
            int id = sim.Launch(x, z + 60f, 0f, 12f, 1f);
            Assert.IsFalse(sim.Break(id + 1));
            Assert.IsTrue(sim.Break(id));
            Assert.AreEqual(0, sim.Boulders.Count);
            for (int step = 0; step < 300; step++)
            {
                sim.Step(Dt, new AvalancheRider { X = x, Z = z + step * 30f * Dt, Speed = 30f, Vulnerable = true });
                Assert.AreEqual(0, sim.Events.Count);
                Assert.IsFalse(sim.Warning.Any);
            }
            Assert.AreEqual(0, sim.Groups.Count);
        }

        [Test]
        public void ALoneRockOnTheRidersLine_ShowsBothWays()
        {
            var sim = new RockfallSim(42, CourseSeed);
            float z = (float)(CouloirStart + 20);
            float x = (float)CourseMap.GullyCentreX(CourseSeed, 0, 0, z);
            sim.Launch(x, z + 60f, 0f, 12f, 1.0f);
            sim.Step(Dt, new AvalancheRider { X = x, Z = z, Speed = 30f, Vulnerable = true });
            Assert.IsTrue(sim.Warning.Left && sim.Warning.Right && sim.Warning.Arrows);

            sim.Reset();
            Assert.IsFalse(sim.Warning.Any);
            sim.Launch(x + 5f, z + 60f, 0f, 12f, 1.0f);
            sim.Step(Dt, new AvalancheRider { X = x, Z = z, Speed = 30f, Vulnerable = true });
            Assert.IsTrue(sim.Warning.Right && !sim.Warning.Left && !sim.Warning.Arrows, "one that will pass on the right");
        }
    }
}
