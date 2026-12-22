using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Modes;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The couloir's rockfall (RockfallSim): boulders only fall while the rider is 150 m or more
    /// into a couloir and not in its last 200 m, the first soon after; rolling ones start down
    /// the rider's gully 95-115 m ahead on its floor, wall ones 55-70 m ahead between the floor
    /// and a ridge, moving onto the floor; never more than four at once. A boulder that meets
    /// the rider hits them, is hopped or passes close, once, by AvalancheSim's rules; the same
    /// seeds give the same rockfall.
    /// </summary>
    [TestFixture]
    public class RockfallSimTests
    {
        private const int CourseSeed = 42;
        private const float Dt = 1f / 60f;
        private const float RiderSpeed = 33f;
        private const float Tiny = 1e-3f;

        // A boulder as it broke loose (its spot before the step it spawned in moved it), where the
        // rider was then and when
        private struct Spawn
        {
            public RockfallBoulder Boulder;
            public float X, Z;
            public float RiderZ;
            public float Time;
        }

        private sealed class Ride
        {
            public readonly List<Spawn> Spawns = new List<Spawn>();
            public readonly List<BoulderEvent> Events = new List<BoulderEvent>();
            public int MostAlive;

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

                foreach (int id in sim.Spawned)
                {
                    RockfallBoulder b = Find(sim, id);
                    ride.Spawns.Add(new Spawn { Boulder = b, X = b.X - b.VX * Dt, Z = b.Z - b.VZ * Dt, RiderZ = rider.Z, Time = time });
                }
                ride.Events.AddRange(sim.Events);
                ride.MostAlive = Math.Max(ride.MostAlive, sim.Boulders.Count);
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
                    Assert.Greater(ride.Spawns.Count, 1, at);
                    Assert.Greater(ride.Into, 0f, at);

                    foreach (Spawn s in ride.Spawns)
                    {
                        double into = s.RiderZ - CouloirStart;
                        Assert.AreEqual(CourseSection.Couloir, CourseMap.SectionAt(s.RiderZ), at);
                        Assert.GreaterOrEqual(into, RockfallSim.StartInto - Tiny, at + " too early");
                        Assert.LessOrEqual(into, CourseMap.CouloirLength - RockfallSim.StopBefore + Tiny, at + " too near the end");
                    }

                    float first = ride.Spawns[0].Time - ride.Into;
                    Assert.That(first, Is.InRange(0f, RockfallSim.FirstDelay + RockfallSim.MaxInterval + RockfallSim.IntervalJitter), at);
                    Assert.AreEqual(RockfallSim.FirstDelay, first, 2 * Dt, at + ": nothing stands in the first boulder's way");

                    // One every interval, give or take its jitter, while there is room
                    for (int i = 1; i < ride.Spawns.Count; i++)
                    {
                        float gap = ride.Spawns[i].Time - ride.Spawns[i - 1].Time;
                        Assert.GreaterOrEqual(gap, RockfallSim.Interval(0) - RockfallSim.IntervalJitter - 2 * Dt, at);
                    }

                    Assert.LessOrEqual(ride.MostAlive, RockfallSim.MaxActive, at);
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
                        string at = $"seed {seed} gully {index}: boulder {b.Id} at ({s.X:F1}, {s.Z:F1})";
                        double ahead = s.Z - s.RiderZ;
                        CouloirGully g = GullyAt(index, s.Z);
                        Assert.That(b.Radius, Is.InRange(RockfallSim.MinRadius, RockfallSim.MaxRadius), at);
                        Assert.That(b.VZ, Is.InRange(RockfallSim.RollMin, RockfallSim.RollMax), at);
                        Assert.AreEqual(0f, b.Age - Dt, Tiny, at);

                        if (!b.FromWall)
                        {
                            rolling++;
                            Assert.That(ahead, Is.InRange(RockfallSim.AheadMin - Tiny, RockfallSim.AheadMax + Tiny), at);
                            Assert.That(s.X, Is.InRange(g.FloorLeftX, g.FloorRightX), at + " off the floor");
                            Assert.AreEqual(0f, b.Across, at);
                            Assert.AreEqual(0f, b.Fall, at);
                        }
                        else
                        {
                            wall++;
                            Assert.That(ahead, Is.InRange(RockfallSim.WallAheadMin - Tiny, RockfallSim.WallAheadMax + Tiny), at);
                            bool left = s.X >= g.LeftRidgeX - Tiny && s.X <= g.FloorLeftX + Tiny;
                            bool right = s.X >= g.FloorRightX - Tiny && s.X <= g.RightRidgeX + Tiny;
                            Assert.IsTrue(left || right, at + $" not on a wall ({g.LeftRidgeX:F1} | {g.FloorLeftX:F1} - {g.FloorRightX:F1} | {g.RightRidgeX:F1})");
                            Assert.IsTrue(s.X > g.RockLeftX && s.X < g.RockRightX, at + " in the rock");
                            Assert.Greater(b.Fall, 10f, at + " drops off the edge of the wall");
                            Assert.AreEqual(left ? 1 : -1, Math.Sign(b.Across), at + " not moving onto the floor");
                            Assert.LessOrEqual(Math.Abs(b.Across), RockfallSim.MaxAcross + Tiny, at);
                        }
                    }
                }
            }
            Assert.Greater(rolling, 30);
            Assert.Greater(wall, 15);
        }

        [Test]
        public void Boulders_AreAimedAtTheRider_AndMeetThemOnce()
        {
            int spawns = 0, hits = 0, met = 0;
            for (int seed = 40; seed < 52; seed++)
            {
                Ride ride = RideGully(new RockfallSim(seed, CourseSeed), 0);
                spawns += ride.Spawns.Count;
                var seen = new HashSet<int>();
                foreach (BoulderEvent e in ride.Events)
                {
                    Assert.IsTrue(seen.Add(e.Id), $"seed {seed}: boulder {e.Id} met the rider twice");
                    Assert.AreNotEqual(BoulderOutcome.Hopped, e.Outcome, "the rider never left the snow");
                    if (e.Outcome == BoulderOutcome.Hit) hits++;
                    met++;
                }
            }

            // A rider who holds one line down the gully meets nearly every boulder, aimed within AimSpread of
            // them, and a good share of them square on (a rider who drifts is led by only part of it)
            Assert.Greater(spawns, 30);
            Assert.GreaterOrEqual(met, 0.8 * spawns, $"{met} of {spawns} met the rider");
            Assert.GreaterOrEqual(hits, 0.25 * spawns, $"{hits} of {spawns} hit");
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
        private static List<BoulderEvent> Meet(float side, float altitude, bool vulnerable, out int left)
        {
            var sim = new RockfallSim(42, CourseSeed);
            float z = (float)(CouloirStart + 100);
            float x = (float)CourseMap.GullyCentreX(CourseSeed, 0, 0, z);
            var rider = new AvalancheRider { X = x, Z = z, Speed = 0f, LateralSpeed = 0f, Altitude = altitude, Vulnerable = vulnerable };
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
    }
}
