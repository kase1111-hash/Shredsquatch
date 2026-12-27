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
    /// From Hard on there are more and greater rocks, sooner, and some off both walls together (RockfallLevel), but one warning is over
    /// before the next, and a way stays open. Easy and Normal are as they always were, rock for rock.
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
        // and then stepping that way at step m/s, from 100 m into the couloir to its end. late: they act on the warning of
        // so long ago (s). gully: another one than the middle one
        private static Ride RideAsTold(RockfallSim sim, int cycle, float speed, float step, float lane, out int told, float late = 0f, int gully = 0)
        {
            var ride = new Ride();
            var seen = new Queue<RockfallWarning>();
            told = 0;
            double start = CourseMap.SectionStart(CourseSection.Couloir, cycle), z = start + 100;
            double half = GullyAt(gully, start + 700, cycle).FloorHalfWidth - 1.5;
            for (float time = 0f; z < start + CourseMap.CouloirLength; time += Dt)
            {
                float across = 0f;
                seen.Enqueue(sim.Warning);
                RockfallWarning w = seen.Count > (int)(late / Dt) ? seen.Dequeue() : default;
                if (w.Arrows)
                {
                    told++;
                    across = w.Left && w.Right ? (lane > 0f ? -step : step) : (w.Left ? -step : step);
                }
                if (Math.Abs(lane + across * Dt) > half) across = 0f;

                double x = CourseMap.GullyCentreX(CourseSeed, cycle, gully, z) + lane;
                double next = CourseMap.GullyCentreX(CourseSeed, cycle, gully, z + speed * Dt) + lane + across * Dt;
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
            int groups = 0, warned = 0, rides = 0, hitOnExtreme = 0;
            foreach (int cycle in new[] { 0, 1, 3 })
            {
                foreach (Difficulty difficulty in new[] { Difficulty.Hard, Difficulty.Extreme })
                foreach (float speed in new[] { 8f, 14f, 20f, 27f, 33f, 37f, 43f, 50f })
                {
                    for (int seed = 0; seed < 14; seed++)
                    {
                        Ride ride = RideAsTold(Sim(seed, difficulty), cycle, speed, 5f, (seed % 5 - 2) * 4f, out int told, 0f, seed % 3 - 1);
                        bool hit = false;
                        foreach (BoulderEvent e in ride.Events)
                        {
                            // Off the middle gully too: a ride in several hundred may be hit where the groups come soonest
                            if (difficulty == Difficulty.Extreme) hit |= e.Outcome == BoulderOutcome.Hit;
                            else Assert.AreNotEqual(BoulderOutcome.Hit, e.Outcome, $"cycle {cycle} {difficulty} speed {speed} seed {seed}: rock {e.Id}");
                        }
                        if (hit) hitOnExtreme++;
                        if (difficulty == Difficulty.Extreme) rides++;
                        Assert.LessOrEqual(ride.MostAlive, RockfallSim.HardRocks);
                        groups += CountOf(ride, false);
                        if (told > 0) warned++;
                    }
                }
            }
            Assert.Greater(groups, 1000);
            Assert.Greater(warned, 200, "rides on which the rider had to move at all");
            Assert.LessOrEqual(hitOnExtreme, 4, "of " + rides + ": sooner and bigger, and as good as always a way round");
        }

        private static RockfallSim Sim(int seed, Difficulty difficulty)
        {
            var sim = new RockfallSim(seed, CourseSeed);
            sim.SetDifficulty(difficulty);
            sim.Reset();    // which keeps the run's difficulty
            return sim;
        }

        // A ride's groups, or only those off a wall
        private static int CountOf(Ride ride, bool offAWall)
        {
            var groups = new HashSet<int>();
            foreach (Spawn s in ride.Spawns)
            {
                if (s.Boulder.FromWall || !offAWall) groups.Add(s.Boulder.GroupId);
            }
            return groups.Count;
        }

        // Twenty rides down the middle gully by a rider who holds their line
        private static (int Groups, int Rocks, int OffAWall) TwentyRides(Difficulty difficulty, int cycle)
        {
            (int Groups, int Rocks, int OffAWall) sum = default;
            for (int seed = 0; seed < 20; seed++)
            {
                Ride ride = RideAsTold(Sim(seed, difficulty), cycle, RiderSpeed, 0f, 0f, out _);
                sum.Groups += CountOf(ride, false);
                sum.Rocks += ride.Spawns.Count;
                sum.OffAWall += CountOf(ride, true);
            }
            return sum;
        }

        [Test]
        public void EasyAndNormal_AreAsTheyWere()
        {
            Assert.AreEqual((77, 231, 28), TwentyRides(Difficulty.Easy, 0));
            Assert.AreEqual((80, 240, 30), TwentyRides(Difficulty.Easy, 1));
            Assert.AreEqual((116, 348, 46), TwentyRides(Difficulty.Easy, 3));
            Assert.AreEqual((77, 264, 32), TwentyRides(Difficulty.Normal, 0));
            Assert.AreEqual((80, 365, 28), TwentyRides(Difficulty.Normal, 1));
            Assert.AreEqual((115, 705, 41), TwentyRides(Difficulty.Normal, 3));
        }

        [Test]
        public void OnHard_ClearlyMoreRockComesDown()
        {
            foreach ((int cycle, float rocks, float groups) in new[] { (0, 2f, 1.4f), (1, 1.7f, 1.4f), (3, 1.2f, 1f) })
            {
                var normal = TwentyRides(Difficulty.Normal, cycle);
                var hard = TwentyRides(Difficulty.Hard, cycle);
                Assert.GreaterOrEqual(hard.Rocks, rocks * normal.Rocks, $"cycle {cycle}: rocks");
                Assert.GreaterOrEqual(hard.Groups, groups * normal.Groups, $"cycle {cycle}: groups");
            }
        }

        [Test]
        public void OnHard_ARiderWhoIsAThirdOfASecondLate_IsAsGoodAsNeverHit()
        {
            int rides = 0, hit = 0;
            foreach (int cycle in new[] { 0, 1, 3 })
            foreach (float speed in new[] { 14f, 20f, 27f, 33f, 37f, 43f, 50f })
            for (int seed = 0; seed < 14; seed++)
            {
                Ride ride = RideAsTold(Sim(seed, Difficulty.Hard), cycle, speed, 5f, (seed % 5 - 2) * 4f, out _, 0.3f, seed % 3 - 1);
                rides++;
                if (ride.Events.Exists(e => e.Outcome == BoulderOutcome.Hit)) hit++;
            }
            Assert.LessOrEqual(hit, 0.01f * rides, $"{hit} of {rides}");
        }

        [Test]
        public void OnlyFromHardOn_RocksComeOffBothWalls()
        {
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                int both = 0, groups = 0;
                for (int seed = 0; seed < 12; seed++)
                {
                    RockfallSim sim = Sim(seed, difficulty);
                    RideInTheMiddle(sim, seed % 4, 0, 0f, RiderSpeed, z =>
                    {
                        foreach (RockfallGroup g in sim.Groups)
                        {
                            if (!IsNew(sim, g)) continue;
                            groups++;
                            if (OffBothWalls(g)) both++;
                        }
                    });
                }
                if (Difficulties.IsHardOrMore(difficulty)) Assert.That(both, Is.InRange(0.12f * groups, 0.4f * groups), $"{difficulty}: {both} of {groups}");
                else Assert.AreEqual(0, both, difficulty.ToString());
            }
        }

        private static bool OffBothWalls(in RockfallGroup g) => g.FromWall && g.WallSide == 0;

        private static bool IsNew(RockfallSim sim, in RockfallGroup g)
        {
            foreach (int id in sim.SpawnedGroups)
            {
                if (id == g.Id) return true;
            }
            return false;
        }

        // A rider nothing touches, lane metres right of a gully's middle, through a cycle's whole couloir; look gets their z after every step
        private static void RideInTheMiddle(RockfallSim sim, int cycle, int gully, float lane, float speed, Action<double> look)
        {
            double start = CourseMap.SectionStart(CourseSection.Couloir, cycle);
            for (double z = start + 100; z < start + CourseMap.CouloirLength; z += speed * Dt)
            {
                double x = CourseMap.GullyCentreX(CourseSeed, cycle, gully, z) + lane;
                double next = CourseMap.GullyCentreX(CourseSeed, cycle, gully, z + speed * Dt) + lane;
                sim.Step(Dt, new AvalancheRider { X = (float)x, Z = (float)(z - sim.OriginZ), Speed = speed, LateralSpeed = (float)((next - x) / Dt), Vulnerable = false });
                look(z);
            }
        }

        [Test]
        public void OffBothWalls_AWayStaysOpenBetweenThem()
        {
            int seen = 0;
            for (int cycle = 0; cycle < 4; cycle++)
            for (int gully = -1; gully <= 1; gully++)
            for (int seed = 0; seed < 30; seed++)
            {
                RockfallSim sim = Sim(seed, Difficulty.Hard);
                string at = $"cycle {cycle} gully {gully} seed {seed}";
                int inCycle = cycle, inGully = gully;
                RideInTheMiddle(sim, cycle, gully, (seed % 5 - 2) * 4f, 30f, z =>
                {
                    foreach (RockfallGroup g in sim.Groups)
                    {
                        if (!OffBothWalls(g)) continue;
                        if (IsNew(sim, g))
                        {
                            seen++;
                            Assert.LessOrEqual(Math.Abs(g.GateX), RockfallSim.MiddleLane + Tiny, at);
                            int left = 0, right = 0;
                            foreach (RockfallBoulder b in sim.Boulders)
                            {
                                if (b.GroupId != g.Id) continue;
                                if (b.Lane < g.GateX) left++;
                                else right++;
                                Assert.GreaterOrEqual(b.Z + sim.OriginZ - z, RockfallSim.WallAheadMin - 1f, at + ": how far ahead");
                            }
                            Assert.GreaterOrEqual(Math.Min(left, right), RockfallSim.MinGroup, at + ": rocks off each wall");
                            Assert.AreEqual(g.Count, left + right, at);
                            Assert.LessOrEqual(g.Count, RockfallFormation.MaxRocks, at);
                        }
                        for (int i = 0; i < sim.Boulders.Count; i++)
                        {
                            RockfallBoulder b = sim.Boulders[i];
                            if (b.GroupId != g.Id) continue;
                            double ahead = b.Z + sim.OriginZ - z;
                            if (ahead > 0 && ahead < 10) Assert.AreEqual(0f, b.Fall, at + ": still in the air");
                            if (b.Fall > 0f || b.Age < 3f) continue;

                            CouloirGully floor = GullyAt(inGully, b.Z + sim.OriginZ, inCycle);
                            double lane = b.X - floor.CentreX;
                            Assert.GreaterOrEqual(Math.Abs(lane - g.GateX) - b.Radius, 0.5 * RockfallSim.BothGate - 0.02, at + ": the way between them");
                            Assert.GreaterOrEqual(Math.Min(b.X - floor.FloorLeftX, floor.FloorRightX - b.X) - b.Radius, RockfallSim.FloorMargin - 0.02, at + ": clear of the walls");
                            for (int k = 0; k < i; k++)
                            {
                                RockfallBoulder o = sim.Boulders[k];
                                if (o.GroupId != g.Id || o.Fall > 0f) continue;
                                float dx = o.X - b.X, dz = o.Z - b.Z;
                                Assert.Greater(Math.Sqrt(dx * dx + dz * dz), o.Radius + b.Radius, at + $": rocks {o.Id} and {b.Id} touch");
                            }
                        }
                    }
                });
            }
            Assert.Greater(seen, 200);
        }

        // When a rider at speed comes to a group's first rock and is past its last one, in s from now
        private static void Meeting(RockfallSim sim, in RockfallGroup g, double riderZ, float speed, out double from, out double to)
        {
            from = double.MaxValue;
            to = double.MinValue;
            foreach (RockfallBoulder b in sim.Boulders)
            {
                if (b.GroupId != g.Id || b.Resolved) continue;
                double time = (b.Z + sim.OriginZ - riderZ) / (speed - g.VZ);
                from = Math.Min(from, time);
                to = Math.Max(to, time);
            }
        }

        [Test]
        public void OnHard_OneWarningIsOverBeforeTheNext()
        {
            int pairs = 0;
            for (int cycle = 0; cycle < 4; cycle++)
            for (int seed = 0; seed < 45; seed++)
            {
                RockfallSim sim = Sim(seed, Difficulty.Hard);
                string at = $"cycle {cycle} seed {seed}";
                RideInTheMiddle(sim, cycle, seed % 3 - 1, seed % 9 - 4f, RiderSpeed, z =>
                {
                    foreach (RockfallGroup fresh in sim.Groups)
                    {
                        if (!IsNew(sim, fresh)) continue;
                        Meeting(sim, fresh, z, RiderSpeed, out double from, out double to);
                        foreach (RockfallGroup other in sim.Groups)
                        {
                            if (other.Id == fresh.Id || other.Left <= 0) continue;
                            Meeting(sim, other, z, RiderSpeed, out double from2, out double to2);
                            if (from2 == double.MaxValue) continue;
                            Assert.GreaterOrEqual(Math.Max(from - to2, from2 - to), RockfallSim.WarnSeconds - 0.05, at);
                            pairs++;
                        }
                    }
                });
            }
            Assert.Greater(pairs, 50, "groups that break loose while another is on its way");
        }

        // One who dawdles and then speeds up, and one who falls every ten seconds: no group ever breaks loose on top of another, and they are never in two at once
        [Test]
        public void ForASlowRider_NoGroupBreaksLooseOnAnother([Values(Difficulty.Hard, Difficulty.Extreme)] Difficulty difficulty, [Values(0, 3)] int cycle, [Values(true, false)] bool falls)
        {
            int groups = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                RockfallSim sim = Sim(seed, difficulty);
                string at = $"seed {seed}";
                double start = CourseMap.SectionStart(CourseSection.Couloir, cycle), z = start + 100;
                float speed = 14f, down = 0f;
                for (float time = 0f; z < start + CourseMap.CouloirLength; time += Dt)
                {
                    if (!falls) speed = z < start + 700 ? 14f : 28f;
                    else if (down > 0f) speed = (down -= Dt) > 0f ? 0f : 9.7f;
                    else if (time % 10f < Dt && time > 1f) down = 2f;
                    else speed = Math.Min(30f, speed + 4f * Dt);

                    double x = CourseMap.GullyCentreX(CourseSeed, cycle, 0, z), next = CourseMap.GullyCentreX(CourseSeed, cycle, 0, z + speed * Dt);
                    sim.Step(Dt, new AvalancheRider { X = (float)x, Z = (float)(z - sim.OriginZ), Speed = speed, LateralSpeed = (float)((next - x) / Dt), Vulnerable = false });
                    int about = 0;
                    foreach (RockfallGroup g in sim.Groups)
                    {
                        double half = 0.5 * RockfallFormation.Depth(g.Count) + RockfallFormation.JostleZ;
                        if (Math.Abs(g.CourseZ - z) < half) about++;
                        if (!IsNew(sim, g)) continue;
                        groups++;
                        foreach (RockfallGroup o in sim.Groups)
                        {
                            if (o.Id == g.Id) continue;
                            Assert.Greater(Math.Abs(o.CourseZ - g.CourseZ), half + 0.5 * RockfallFormation.Depth(o.Count) + RockfallFormation.JostleZ, at + ": on top of one another");
                        }
                    }
                    Assert.LessOrEqual(about, 1, at + ": in two at once");
                    z += speed * Dt;
                }
            }
            Assert.Greater(groups, 100);
        }

        // From Hard on the couloir is no easier for one who dawdles: they catch up with the rocks too, with time to see them, and before the rocks are gone
        [Test]
        public void FromHardOn_ASlowRiderMeetsTheRocksToo([Values(Difficulty.Hard, Difficulty.Extreme)] Difficulty difficulty, [Values(9f, 14f, 20f, 25f, 35f)] float speed)
        {
            int groups = 0, met = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                RockfallSim sim = Sim(seed, difficulty);
                var born = new Dictionary<int, float>();
                var over = new HashSet<int>();
                double start = CourseMap.SectionStart(CourseSection.Couloir, 0), z = start + 100;
                for (float time = 0f; z < start + CourseMap.CouloirLength - RockfallSim.StopBefore; time += Dt, z += speed * Dt)
                {
                    double x = CourseMap.GullyCentreX(CourseSeed, 0, 0, z), next = CourseMap.GullyCentreX(CourseSeed, 0, 0, z + speed * Dt);
                    sim.Step(Dt, new AvalancheRider { X = (float)x, Z = (float)(z - sim.OriginZ), Speed = speed, LateralSpeed = (float)((next - x) / Dt), Vulnerable = false });
                    foreach (int id in sim.SpawnedGroups) born[id] = time;
                    foreach (RockfallBoulder b in sim.Boulders)
                    {
                        if (!b.Resolved || !over.Add(b.GroupId)) continue;
                        Assert.GreaterOrEqual(time - born[b.GroupId], 3f, $"seed {seed}: seen in time");
                    }
                }
                groups += born.Count;
                met += over.Count;
            }
            Assert.Greater(met, 0.7 * groups, "the most of them");
            Assert.GreaterOrEqual(met, 4 * 30, "four in a couloir");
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
                    int more = difficulty == Difficulty.Hard ? 2 : difficulty == Difficulty.Extreme ? 3 : 0;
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
