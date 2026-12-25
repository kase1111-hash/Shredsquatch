using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The boulder field (BoulderFieldLayout, BoulderCreeks): creeks of whole ice cells that wind down the
    /// fall line without a jump, dead ends that rise into ramps with rocks to clear and a clear landing in
    /// line with the lip, boulders everywhere else and nowhere on what is ridden, logs often enough, every slope
    /// rideable, and all of it the same from any chunk and gone when the sections are off.
    /// </summary>
    [TestFixture]
    public class BoulderFieldLayoutTests
    {
        private static readonly int[] Seeds = { 1, 42, 2026, 777 };
        private const double Length = CourseMap.BouldersLength;

        private static TerrainFeatureSettings Settings() => new TerrainFeatureSettings();
        private static double Start(int cycle) => CourseMap.SectionStart(CourseSection.Boulders, cycle);

        private static List<BoulderRock> Rocks(int seed, double minX, double maxX, int cycle = 0)
        {
            var rocks = new List<BoulderRock>();
            BoulderFieldLayout.RocksInRect(seed, Settings(), minX, Start(cycle), maxX, Start(cycle) + Length, rocks);
            return rocks;
        }

        private static List<BoulderRamp> Ramps(int seed, double minX, double maxX, int cycle = 0)
        {
            var ramps = new List<BoulderRamp>();
            BoulderFieldLayout.RampsInRect(seed, Settings(), minX, Start(cycle), maxX, Start(cycle) + Length, ramps);
            return ramps;
        }

        private static IEnumerable<BoulderCrossing> Crossings(int seed, int cycle, BoulderCrossingKind kind)
        {
            for (int gap = -5; gap <= 5; gap++)
            {
                for (int place = 0; place < BoulderCreeks.CrossingsPerGap; place++)
                {
                    BoulderCrossing c = BoulderCreeks.Crossing(seed, cycle, gap, place);
                    if (c.Kind == kind) yield return c;
                }
            }
        }

        /// <summary>The course's own ground: the base slope and every feature on it.</summary>
        private static double Ground(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return TerrainFeatures.HeightOffset(seed, s, x, z) - CourseMap.Drop(z);
        }

        [Test]
        public void ThroughCreeks_RunTheWholeSection_OnOneOrTwoCellsOfIceInEveryRow()
        {
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < 2; cycle++)
                {
                    for (int creek = -4; creek <= 4; creek++)
                    {
                        for (double v = BoulderCreeks.IceFrom + 2; v < BoulderCreeks.IceTo; v += 4)
                        {
                            // The middle of a row of cells
                            double z = (Math.Floor((Start(cycle) + v) / 4) + 0.5) * 4, u = z - Start(cycle);
                            if (u < BoulderCreeks.IceFrom || u >= BoulderCreeks.IceTo) continue;

                            double x = BoulderCreeks.CreekX(seed, cycle, creek, u), width = BoulderCreeks.CreekWidth(seed, cycle, creek, u);
                            Assert.That(width, Is.InRange(5.0, 8.0));
                            Assert.AreEqual(1.0, BoulderFieldLayout.IceAt(seed, x, z), "ice under the middle of the creek");
                            int cells = 0;
                            for (double q = Math.Floor((x - 10) / 4) * 4 + 2; q < x + 10; q += 4)
                            {
                                if (q - x >= -0.5 * width && q - x < 0.5 * width)
                                {
                                    cells++;
                                    Assert.AreEqual(1.0, BoulderFieldLayout.IceAt(seed, q, z));
                                }
                            }
                            Assert.That(cells, Is.InRange(1, 2), $"seed {seed} creek {creek} v {u}");
                        }
                    }
                }
            }
        }

        [Test]
        public void ARider_HoldsTheBends_OnTheNarrowIce([Values(50f, 60f, 70f)] float kmh)
        {
            // The board as the game turns it (CarveRules' plain steer, IceGrip's drift on the ice), a rider who looks
            // most of a second ahead and answers a quarter of a second late, and no help from the banks
            const float dt = 1f / 60f;
            const int late = 15;
            double furthest = double.MinValue;
            int onIce = 0, frames = 0;
            foreach (int seed in Seeds)
            {
                for (int creek = -3; creek <= 3; creek++)
                {
                    double v = 80, x = BoulderCreeks.CreekX(seed, 0, creek, v);
                    float heading = 0, travelX = 0, travelZ = 1, speed = kmh / 3.6f;
                    var carve = default(CarveState);
                    var steers = new Queue<float>();
                    while (v < 850)
                    {
                        // Point the way the creek goes where the board will be when it answers, and a little back to its middle
                        double aim = v + 0.9 * speed, middle = BoulderCreeks.CreekX(seed, 0, creek, v);
                        double way = Math.Atan((BoulderCreeks.CreekX(seed, 0, creek, aim + 2) - BoulderCreeks.CreekX(seed, 0, creek, aim - 2)) / 4) * 180 / Math.PI;
                        steers.Enqueue((float)Math.Max(-1, Math.Min(1, (way + 3 * (middle - x) - heading) / 12)));
                        float steer = steers.Count > late ? steers.Dequeue() : 0f;

                        bool ice = BoulderFieldLayout.IceAt(seed, x, Start(0) + v) > 0;
                        float grip = IceGrip.Grip(ice ? 1f : 0f);
                        var frame = new CarveInput { Steer = steer, SpeedKmh = kmh, Grip = grip, Heading = heading, MaxHeading = 80f, TurnSpeed = 100f, Dt = dt };
                        heading += CarveRules.Step(ref carve, in frame).Yaw;
                        double yaw = heading * Math.PI / 180;
                        IceGrip.Swing(ref travelX, ref travelZ, (float)Math.Sin(yaw), (float)Math.Cos(yaw), grip, dt);
                        x += travelX * speed * dt;
                        v += travelZ * speed * dt;

                        double off = Math.Abs(x - BoulderCreeks.CreekX(seed, 0, creek, v)), half = BoulderCreeks.CreekWidth(seed, 0, creek, v) * 0.5;
                        furthest = Math.Max(furthest, off - half);
                        Assert.Less(off, half, $"seed {seed} creek {creek} v {v:F0}: off the bed at {kmh} km/h");
                        frames++;
                        if (ice) onIce++;
                    }
                }
            }
            TestContext.WriteLine($"{kmh} km/h: never nearer than {-furthest:F2} m to the bed's edge, {100.0 * onIce / frames:F0}% of the time on ice");
            Assert.Greater(onIce, frames * 0.8, "on the ice nearly all the way");
        }

        [Test]
        public void ThroughCreeks_StayNearTheFallLine_InLongBends()
        {
            double most = Math.Tan(15 * Math.PI / 180);
            foreach (int seed in Seeds)
            {
                for (int creek = -3; creek <= 3; creek++)
                {
                    double least = double.MaxValue, last = double.NaN, turned = double.NaN;
                    double lowest = double.MaxValue, highest = double.MinValue;
                    for (double v = 0; v < Length; v += 2)
                    {
                        double x = BoulderCreeks.CreekX(seed, 0, creek, v), slant = (BoulderCreeks.CreekX(seed, 0, creek, v + 1) - x);
                        Assert.LessOrEqual(Math.Abs(slant), most, $"seed {seed} creek {creek} v {v}");
                        lowest = Math.Min(lowest, x);
                        highest = Math.Max(highest, x);

                        // A bend: from where it swings one way hardest to where it swings the other way hardest
                        if (!double.IsNaN(last) && last < 0 != slant < 0)
                        {
                            if (!double.IsNaN(turned)) least = Math.Min(least, v - turned);
                            turned = v;
                        }
                        last = slant;
                    }
                    Assert.GreaterOrEqual(least, 160, "bends no tighter than 160 m");
                    Assert.Greater(highest - lowest, 20, "it twists");
                }
            }
        }

        [Test]
        public void ThroughCreeks_AreNeverBlocked_NoRockRampOrLogsOnThem()
        {
            foreach (int seed in Seeds)
            {
                foreach (BoulderRock rock in Rocks(seed, -400, 400))
                {
                    double v = rock.Z - Start(0);
                    int creek = BoulderCreeks.NearestCreek(seed, 0, rock.X, v);
                    double d = rock.X - BoulderCreeks.CreekX(seed, 0, creek, v);
                    double bank = BoulderCreeks.CreekWidth(seed, 0, creek, v) * 0.5 + BoulderCreeks.Bank;
                    Assert.GreaterOrEqual(Math.Abs(d) - rock.Radius, bank, $"seed {seed}: a boulder on the bank at v {v}");
                    if (rock.Solid && Math.Sign(d) == BoulderCreeks.OutsideOf(seed, 0, v))
                    {
                        Assert.GreaterOrEqual(Math.Abs(d) - rock.Radius, bank + 4 - 1e-9, $"seed {seed}: a boulder close outside a bend at v {v}");
                    }
                }

                foreach (BoulderRamp ramp in Ramps(seed, -400, 400))
                {
                    foreach (double z in new[] { ramp.FootZ, ramp.LipZ })
                    {
                        double x = z == ramp.FootZ ? ramp.FootX : ramp.LipX;
                        double creek = BoulderFieldLayout.NearestCreekX(seed, x, z);
                        Assert.Greater(Math.Abs(x - creek), ramp.Width * 0.5 + BoulderCreeks.MaxWidth * 0.5 + 4, "a ramp stands clear of the creek beside it");
                    }
                }
            }
        }

        [Test]
        public void OutsideOf_IsWhereTheRiderIsCarried()
        {
            // On the outside of a bend the creek turns away from the bank: its line curves to the other side
            foreach (int seed in Seeds)
            {
                for (double v = 60; v < 900; v += 11)
                {
                    double a = BoulderCreeks.CreekX(seed, 0, 0, v - 8), b = BoulderCreeks.CreekX(seed, 0, 0, v), c = BoulderCreeks.CreekX(seed, 0, 0, v + 8);
                    double curve = a + c - 2 * b;
                    if (Math.Abs(curve) < 0.05) continue;
                    Assert.AreEqual(-Math.Sign(curve), BoulderCreeks.OutsideOf(seed, 0, v), $"seed {seed} v {v}");
                }
            }
        }

        [Test]
        public void EveryGap_HasTwoRampsAndOneLineOfLogs_LeadingBothWays()
        {
            foreach (int seed in Seeds)
            {
                int right = 0, left = 0;
                for (int gap = -20; gap < 20; gap++)
                {
                    int ramps = 0, logs = 0;
                    for (int place = 0; place < BoulderCreeks.CrossingsPerGap; place++)
                    {
                        BoulderCrossing c = BoulderCreeks.Crossing(seed, 0, gap, place);
                        if (c.Kind == BoulderCrossingKind.Ramp)
                        {
                            ramps++;
                            if (c.Way > 0) right++; else left++;
                        }
                        if (c.Kind == BoulderCrossingKind.Logs) logs++;
                        Assert.AreEqual(c.From + c.Way, c.To);

                        // It leaves its creek along it and joins the other along it
                        foreach (double u in new[] { 0.0, BoulderCreeks.Bend })
                        {
                            int creek = u == 0 ? c.From : c.To;
                            double v = c.Start + u;
                            Assert.AreEqual(BoulderCreeks.CreekX(seed, 0, creek, v), BoulderCreeks.CrossingX(seed, 0, in c, v), 0.01);
                            double slant = BoulderCreeks.CreekX(seed, 0, creek, v + 1) - BoulderCreeks.CreekX(seed, 0, creek, v - 1);
                            double line = BoulderCreeks.CrossingX(seed, 0, in c, v + 1) - BoulderCreeks.CrossingX(seed, 0, in c, v - 1);
                            Assert.AreEqual(slant, line, 0.06, "in line with the creek");
                        }
                    }
                    Assert.AreEqual(2, ramps);
                    Assert.AreEqual(1, logs);
                }
                Assert.Greater(right, 10);
                Assert.Greater(left, 10);
            }
        }

        [Test]
        public void DeadEnds_RiseIntoTheirRamp_AndTheNextCreekStartsInLine()
        {
            var s = Settings();
            foreach (int seed in Seeds)
            {
                foreach (BoulderCrossing c in Crossings(seed, 0, BoulderCrossingKind.Ramp))
                {
                    double X(double u) => BoulderCreeks.CrossingX(seed, 0, in c, c.Start + u);
                    double Depth(double u) => BoulderCreeks.Depth(seed, 0, X(u), c.Start + u);

                    Assert.GreaterOrEqual(BoulderCreeks.RampFoot - BoulderCreeks.RiseFrom, 20, "at least 20 m to rise over");
                    Assert.Greater(Depth(100), 1.0, "sunk before the dead end");
                    Assert.AreEqual(0, Depth(BoulderCreeks.RampFoot), 1e-9, "level with the bank at the ramp");
                    Assert.AreEqual(0, Depth(BoulderCreeks.RampLip + 6), 1e-9, "no creek under the jump");
                    if (c.Start + BoulderCreeks.HeadTo < BoulderCreeks.CloseFrom) Assert.Greater(Depth(BoulderCreeks.HeadTo), 1.4, "the next creek is sunk");

                    // Ice up to the ramp, none under the jump, ice again from the head: row by row, 2 cells or more
                    for (double u = 30; u < 300; u += 4)
                    {
                        double z = (Math.Floor((Start(0) + c.Start + u) / 4) + 0.5) * 4, at = z - Start(0) - c.Start;
                        if (at + c.Start > BoulderCreeks.IceTo) break;
                        int cells = 0;
                        for (int k = -3; k <= 3; k++) if (BoulderFieldLayout.IceAt(seed, X(at) + k * 4, z) > 0) cells++;
                        double middle = BoulderFieldLayout.IceAt(seed, X(at), z);
                        if (at < BoulderCreeks.RampFoot || at > BoulderCreeks.HeadFrom + 2) Assert.GreaterOrEqual(cells, 2, $"seed {seed} u {at}");
                        else if (at > BoulderCreeks.RampFoot + 3 && at < BoulderCreeks.HeadFrom - 1) Assert.AreEqual(0.0, middle, $"seed {seed} u {at}");
                    }
                }

                foreach (BoulderRamp ramp in Ramps(seed, -400, 400))
                {
                    Assert.AreEqual(BoulderCreeks.CrossingWidth, ramp.Width);
                    Assert.That(ramp.Length, Is.InRange(8.0, 12.0));
                    Assert.LessOrEqual(Math.Abs(ramp.DirX), Math.Sin(15 * Math.PI / 180), "it throws nearly down the fall line");
                    Assert.AreEqual(ramp.Way, Math.Sign(ramp.DirX));
                    Assert.IsFalse(TerrainFeatures.IsReservedByTerrain(seed, s, ramp.LipX, ramp.LipZ), "nothing else of the terrain's stands there");
                }
            }
        }

        [Test]
        public void EveryLanding_IsClearFrom15To60Metres_AndTheJumpHasRocksUnderIt()
        {
            foreach (int seed in Seeds)
            {
                List<BoulderRock> rocks = Rocks(seed, -500, 500);
                foreach (BoulderRamp ramp in Ramps(seed, -400, 400))
                {
                    int under = 0;
                    foreach (BoulderRock rock in rocks)
                    {
                        double dx = rock.X - ramp.LipX, dz = rock.Z - ramp.LipZ;
                        double along = dx * ramp.DirX + dz * ramp.DirZ, across = Math.Abs(dx * ramp.DirZ - dz * ramp.DirX);
                        if (along + rock.Radius > 15 && along - rock.Radius < 62)
                        {
                            Assert.GreaterOrEqual(across - rock.Radius, ramp.Width * 0.5 + 4 - 0.45, $"seed {seed}: a boulder on the landing, {along:F1} m past the lip");
                        }

                        // On the run-up and the ramp itself, nothing either
                        if (along < 0 && along + rock.Radius > -60)
                        {
                            Assert.Greater(across - rock.Radius, ramp.Width * 0.5 + 1, $"seed {seed}: a boulder on the run-up at {along:F1}");
                        }

                        if (along > 0 && along < 13 && across < ramp.Width * 0.5 + 4)
                        {
                            under++;
                            Assert.LessOrEqual(rock.Height, BoulderFieldLayout.BeltHeight);
                            Assert.IsTrue(rock.Solid);
                        }
                    }
                    Assert.GreaterOrEqual(under, 6, $"seed {seed}: rocks to jump across");
                }
            }
        }

        [Test]
        public void AJumpAtAnyRidingSpeed_ClearsTheRocks_AndComesDownOnTheLanding()
        {
            // Rolled off the lip without a button at the game's gravity on the way up and down (20 m/s2), over
            // the section's own slope: past the rocks from 55 km/h, still on the clear strip at 120
            double slope = (BoulderRamp.HeightAt(1) - BoulderRamp.HeightAt(0.9)) / 0.977 - CourseMap.BouldersGrade;
            Assert.That(Math.Atan(slope) * 180 / Math.PI, Is.InRange(10.0, 18.0), "a throw, not a wall");
            foreach (double kmh in new[] { 55.0, 70, 90, 120 })
            {
                double speed = kmh / 3.6, across = speed * Math.Cos(Math.Atan(slope)), up = speed * Math.Sin(Math.Atan(slope));
                double t = 0;
                while (BoulderRamp.Rise + up * t - 10 * t * t + CourseMap.BouldersGrade * across * t > 0) t += 0.01;
                Assert.That(across * t, Is.InRange(BoulderCreeks.RocksTo - BoulderCreeks.RampLip, BoulderCreeks.LandingTo - BoulderCreeks.RampLip), $"{kmh} km/h");
            }
        }

        [Test]
        public void AJumpAtAnyRidingSpeed_LandsInTheNextCreeksLine()
        {
            double slope = (BoulderRamp.HeightAt(1) - BoulderRamp.HeightAt(0.9)) / 0.977 - CourseMap.BouldersGrade;
            foreach (int seed in Seeds)
            {
                foreach (BoulderCrossing c in Crossings(seed, 0, BoulderCrossingKind.Ramp))
                {
                    double lip = c.Start + BoulderCreeks.RampLip, x0 = BoulderCreeks.CrossingX(seed, 0, in c, lip);
                    foreach (double kmh in new[] { 55.0, 70, 90, 120 })
                    {
                        double speed = kmh / 3.6, flat = speed * Math.Cos(Math.Atan(slope)), up = speed * Math.Sin(Math.Atan(slope)), t = 0;
                        while (BoulderRamp.Rise + up * t - 10 * t * t + CourseMap.BouldersGrade * flat * t > 0) t += 0.01;

                        // Along the ramp's own way from the middle of its lip, and 3 degrees off it either way
                        foreach (double error in new[] { -3.0, 0, 3 })
                        {
                            double way = Math.Atan(c.Way * BoulderCreeks.Slant) + error * Math.PI / 180;
                            double x = x0 + Math.Sin(way) * flat * t, v = lip + Math.Cos(way) * flat * t;
                            double width = BoulderCreeks.WidthOf(seed, 0, in c, v);
                            Assert.LessOrEqual(Math.Abs(x - BoulderCreeks.CrossingX(seed, 0, in c, v)), width * 0.5, $"seed {seed} {kmh} km/h {error} degrees off");
                            if (v < BoulderCreeks.IceTo && v > c.Start + BoulderCreeks.HeadFrom + 1)
                                Assert.IsTrue(BoulderCreeks.InBed(seed, 0, x, v), $"seed {seed} {kmh} km/h: down beside the next creek's ice");
                        }
                    }
                }
            }
        }

        [Test]
        public void Boulders_AreManySizes_NeverTouchAndFillTheGround()
        {
            foreach (int seed in Seeds)
            {
                // Whole chunks inside the section's thick of it
                for (int cz = CourseRows.First(CourseSection.Boulders) + 1; cz <= CourseRows.First(CourseSection.Boulders) + 2; cz++)
                {
                    for (int cx = -2; cx <= 2; cx++)
                    {
                        var rocks = new List<BoulderRock>();
                        BoulderFieldLayout.RocksInRect(seed, Settings(), cx * 256 - 128, cz * 256 - 128, cx * 256 + 128, cz * 256 + 128, rocks);
                        int solid = 0, great = 0, small = 0;
                        foreach (BoulderRock rock in rocks)
                        {
                            Assert.That(rock.Radius, Is.InRange(0.3, BoulderFieldLayout.BiggestRadius));
                            Assert.That(rock.Height, Is.InRange(0.2, 4.5));
                            Assert.That(rock.Variant, Is.InRange(0, BoulderFieldLayout.Variants - 1));
                            if (rock.Solid) solid++; else small++;
                            if (rock.Radius > 1.8) great++;
                        }
                        Assert.GreaterOrEqual(rocks.Count, 350, $"seed {seed} chunk ({cx},{cz})");
                        Assert.LessOrEqual(solid, 350, $"seed {seed} chunk ({cx},{cz}): colliders");
                        Assert.Greater(great, 30);
                        Assert.Greater(small, 80);
                    }
                }

                List<BoulderRock> all = Rocks(seed, -150, 150);
                for (int i = 0; i < all.Count; i++)
                {
                    for (int j = i + 1; j < all.Count; j++)
                    {
                        double dx = all[i].X - all[j].X, dz = all[i].Z - all[j].Z;
                        if (Math.Abs(dz) > 7) continue;
                        if (all[i].Height <= BoulderFieldLayout.BeltHeight && all[j].Height <= BoulderFieldLayout.BeltHeight) continue;
                        Assert.GreaterOrEqual(Math.Sqrt(dx * dx + dz * dz), Math.Max(all[i].Radius, all[j].Radius), $"seed {seed}: one inside another");
                    }
                }
            }
        }

        [Test]
        public void Boulders_LeaveBothEndsOfTheSectionOpen()
        {
            foreach (int seed in Seeds)
            {
                int early = 0, later = 0;
                foreach (BoulderRock rock in Rocks(seed, -400, 400))
                {
                    double v = rock.Z - Start(0);
                    Assert.GreaterOrEqual(v, BoulderFieldLayout.RocksFrom);
                    Assert.LessOrEqual(v + rock.Radius, BoulderFieldLayout.RocksTo + 1e-9);
                    if (v < 110) early++;
                    if (v >= 300 && v < 350) later++;
                }
                Assert.Less(early, later, "they thicken from the first ones on");
            }
        }

        [Test]
        public void Everything_IsTheSameFromAnyRectangle_AndHeldByOne()
        {
            var s = Settings();
            foreach (int seed in Seeds)
            {
                double z0 = Start(0) - 100, z1 = Start(0) + Length + 100;
                var whole = new List<BoulderRock>();
                BoulderFieldLayout.RocksInRect(seed, s, -300, z0, 300, z1, whole);
                var pieces = new List<BoulderRock>();
                var wholeRamps = Ramps(seed, -300, 300);
                var ramps = new List<BoulderRamp>();
                var wholeCoins = new List<double>();
                var coins = new List<double>();
                var wholeLogs = new List<RailLineSpec>();
                var logs = new List<RailLineSpec>();
                BoulderFieldLayout.CoinsInRect(seed, s, -300, z0, 300, z1, wholeCoins);
                BoulderFieldLayout.RailLines(seed, s, -300, z0, 300, z1, wholeLogs);
                for (double x = -300; x < 300; x += 75)
                {
                    for (double z = z0; z < z1; z += 100)
                    {
                        BoulderFieldLayout.RocksInRect(seed, s, x, z, x + 75, z + 100, pieces);
                        BoulderFieldLayout.RampsInRect(seed, s, x, z, x + 75, z + 100, ramps);
                        BoulderFieldLayout.CoinsInRect(seed, s, x, z, x + 75, z + 100, coins);
                        BoulderFieldLayout.RailLines(seed, s, x, z, x + 75, z + 100, logs);
                    }
                }
                Assert.AreEqual(whole.Count, pieces.Count, "every boulder in one rectangle and no other");
                Assert.AreEqual(wholeRamps.Count, ramps.Count);
                Assert.AreEqual(wholeCoins.Count, coins.Count);
                Assert.AreEqual(wholeLogs.Count, logs.Count);
                Assert.Greater(ramps.Count, 6);
                Assert.Greater(coins.Count, 40);

                int Order(BoulderRock a, BoulderRock b) => a.Z != b.Z ? a.Z.CompareTo(b.Z) : a.X.CompareTo(b.X);
                whole.Sort(Order);
                pieces.Sort(Order);
                for (int i = 0; i < whole.Count; i++)
                {
                    Assert.AreEqual(whole[i].X, pieces[i].X);
                    Assert.AreEqual(whole[i].Radius, pieces[i].Radius);
                    Assert.AreEqual(whole[i].Variant, pieces[i].Variant);
                }
            }
        }

        [Test]
        public void Logs_CrossTheBoulders_OftenEnoughAndClear()
        {
            var s = Settings();
            foreach (int seed in Seeds)
            {
                var lines = new List<RailLineSpec>();
                BoulderFieldLayout.RailLines(seed, s, -2000, Start(0), 2000, Start(0) + Length, lines);
                // 4000 m across and two stretches of 500 m: about one to every 192 m
                Assert.That(lines.Count, Is.InRange(4000 / 220 * 2, 4000 / 160 * 2));

                List<BoulderRock> rocks = Rocks(seed, -500, 500);
                foreach (RailLineSpec line in lines)
                {
                    Assert.AreEqual(RailLineLook.BoulderLogs, line.Look);
                    Assert.That(line.PlanLength, Is.InRange(80.0, 118.0));
                    if (Math.Abs(line.X[0]) > 400) continue;

                    double ux = (line.X[1] - line.X[0]) / line.PlanLength, uz = (line.Z[1] - line.Z[0]) / line.PlanLength;
                    foreach (BoulderRock rock in rocks)
                    {
                        double dx = rock.X - line.X[0], dz = rock.Z - line.Z[0];
                        double along = dx * ux + dz * uz, across = Math.Abs(dx * uz - dz * ux);
                        if (along < -60 || along > line.PlanLength + 40) continue;
                        Assert.Greater(across - rock.Radius, 2.5, $"seed {seed}: a boulder on a line of logs at {along:F0} m");
                    }

                    // Its ends stand in the open, off the ice of the creeks it lies between
                    double creek = BoulderFieldLayout.NearestCreekX(seed, line.X[0], line.Z[0]);
                    Assert.Greater(Math.Abs(line.X[0] - creek), 10);
                    creek = BoulderFieldLayout.NearestCreekX(seed, line.X[1], line.Z[1]);
                    Assert.Greater(Math.Abs(line.X[1] - creek), 10);
                }
            }
        }

        [Test]
        public void TheGround_IsRideable_AndNeverLevelForLong()
        {
            var s = Settings();
            foreach (int seed in Seeds)
            {
                for (double x = -180; x <= 180; x += 2.6)
                {
                    double level = 0;
                    for (double v = 0; v < Length; v += 1)
                    {
                        double z = Start(0) + v, here = Ground(seed, s, x, z);
                        double down = here - Ground(seed, s, x, z + 1), across = Ground(seed, s, x + 1, z) - here;
                        Assert.Less(Math.Sqrt(down * down + across * across), 0.82, $"seed {seed} x {x} v {v}");
                        level = Math.Abs(down) < 0.04 ? level + 1 : 0;
                        Assert.LessOrEqual(level, 8, $"seed {seed} x {x} v {v}: level ground");
                    }
                }

                // Down the ice itself it always runs downhill: down every creek and every dead end
                foreach (BoulderCrossing c in Crossings(seed, 0, BoulderCrossingKind.Ramp))
                {
                    for (double u = 0; u < BoulderCreeks.Bend; u += 1)
                    {
                        double a = Ground(seed, s, BoulderCreeks.CrossingX(seed, 0, in c, c.Start + u), Start(0) + c.Start + u);
                        double b = Ground(seed, s, BoulderCreeks.CrossingX(seed, 0, in c, c.Start + u + 1), Start(0) + c.Start + u + 1);
                        Assert.Greater(a - b, 0.06, $"seed {seed} u {u}");
                    }
                }
            }
        }

        [Test]
        public void TheSection_MeetsItsNeighboursWithoutAStep()
        {
            foreach (int seed in Seeds)
            {
                for (double x = -200; x <= 200; x += 3.7)
                {
                    for (int cycle = 0; cycle < 2; cycle++)
                    {
                        Assert.AreEqual(0.0, CourseMap.BoulderHeight(seed, cycle, x, 0));
                        Assert.AreEqual(0.0, CourseMap.BoulderHeight(seed, cycle, x, Length));
                        Assert.AreEqual(0.0, BoulderFieldLayout.IceAt(seed, x, Start(cycle) - 1));
                        Assert.AreEqual(0.0, BoulderFieldLayout.IceAt(seed, x, Start(cycle) + Length + 1));
                    }
                }
                for (double x = -120; x <= 120; x += 0.9)
                {
                    for (double v = 0; v < Length; v += 7.3)
                    {
                        double depth = BoulderCreeks.Depth(seed, 0, x, v);
                        Assert.That(depth, Is.InRange(0.0, BoulderCreeks.MaxDepth + 1e-9));
                    }
                }
            }
        }

        [Test]
        public void IceIsOnlyInTheCreeks_AndTheDrawnEdgeRunsThroughItsOutermostCells()
        {
            foreach (int seed in Seeds)
            {
                for (double z = Start(0) + 2 - (Start(0) % 4); z < Start(0) + Length; z += 12)
                {
                    double v = z - Start(0);
                    for (double x = -198; x < 200; x += 4)
                    {
                        double edge = BoulderCreeks.EdgeAt(seed, 0, x, v);
                        if (BoulderFieldLayout.IceAt(seed, x, z) > 0)
                        {
                            Assert.LessOrEqual(edge, 1e-9, $"seed {seed} x {x} v {v}: ice out of its creek");
                            Assert.Greater(BoulderCreeks.Depth(seed, 0, x, v) + (Rising(seed, x, v) ? 1 : 0), 0.2, $"seed {seed} x {x} v {v}: ice that is not sunk");
                        }
                        else Assert.GreaterOrEqual(edge, -1e-9, $"seed {seed} x {x} v {v}: a creek without ice");
                    }
                }
            }
        }

        // On a dead end's rise, at a head, or at either end of the section, where the bed comes up level
        private static bool Rising(int seed, double x, double v)
        {
            if (v < BoulderCreeks.OpenTo || v > BoulderCreeks.CloseFrom) return true;
            foreach (BoulderCrossing c in Crossings(seed, 0, BoulderCrossingKind.Ramp))
            {
                double u = v - c.Start;
                if (u > BoulderCreeks.RiseFrom && u < BoulderCreeks.HeadTo && Math.Abs(x - BoulderCreeks.CrossingX(seed, 0, in c, v)) < 8) return true;
            }
            return false;
        }

        [Test]
        public void Blocks_BouldersAndRamps_ButNeverACreek()
        {
            var s = Settings();
            foreach (int seed in Seeds)
            {
                foreach (BoulderRock rock in Rocks(seed, -200, 200))
                {
                    Assert.IsTrue(BoulderFieldLayout.Blocks(seed, s, rock.X, rock.Z));
                    Assert.IsTrue(BoulderFieldLayout.Blocks(seed, s, rock.X + rock.Radius * 0.9, rock.Z));
                }
                foreach (BoulderRamp ramp in Ramps(seed, -200, 200))
                {
                    Assert.IsTrue(BoulderFieldLayout.Blocks(seed, s, ramp.LipX, ramp.LipZ - 1));
                    Assert.IsTrue(BoulderFieldLayout.Blocks(seed, s, ramp.LipX, ramp.LipZ + 5));
                }
                for (int creek = -3; creek <= 3; creek++)
                {
                    for (double v = 0; v < Length; v += 3)
                    {
                        double x = BoulderCreeks.CreekX(seed, 0, creek, v);
                        for (double d = -4; d <= 4; d += 2) Assert.IsFalse(BoulderFieldLayout.Blocks(seed, s, x + d, Start(0) + v), $"seed {seed} creek {creek} v {v}");
                        Assert.AreEqual(x, BoulderFieldLayout.NearestCreekX(seed, x + 30, Start(0) + v), 1e-9, "a rider put back goes to the nearest creek");
                    }
                }

                // No coin where nothing may be picked up
                var coins = new List<double>();
                BoulderFieldLayout.CoinsInRect(seed, s, -300, Start(0), 300, Start(0) + Length, coins);
                for (int i = 0; i < coins.Count; i += 2) Assert.IsFalse(BoulderFieldLayout.Blocks(seed, s, coins[i], coins[i + 1]), $"seed {seed}: a coin at ({coins[i]},{coins[i + 1] - Start(0)})");
            }
        }

        [Test]
        public void ScatteredThings_KeepOffWhatIsRidden_AndOffTheBoulders()
        {
            var s = Settings();
            foreach (int seed in Seeds)
            {
                for (int creek = -3; creek <= 3; creek++)
                {
                    for (double v = 20; v < 925; v += 4)
                    {
                        double x = BoulderCreeks.CreekX(seed, 0, creek, v);
                        for (double d = -3.5; d <= 3.5; d += 1.75) Assert.IsTrue(BoulderFieldLayout.IsReserved(seed, s, x + d, Start(0) + v), $"seed {seed} creek {creek} v {v}");
                    }
                }
                foreach (BoulderRamp ramp in Ramps(seed, -300, 300))
                {
                    for (double u = -40; u < 62; u += 2) Assert.IsTrue(BoulderFieldLayout.IsReserved(seed, s, ramp.LipX + ramp.DirX * u, ramp.LipZ + ramp.DirZ * u));
                }
                foreach (BoulderRock rock in Rocks(seed, -200, 200)) Assert.IsTrue(BoulderFieldLayout.IsReserved(seed, s, rock.X, rock.Z));

                // Some of the ground between is free, and all of it where the next section's signs stand
                int free = 0, signs = 0, asked = 0;
                for (double x = -400; x < 400; x += 3)
                {
                    asked++;
                    if (!BoulderFieldLayout.IsReserved(seed, s, x, Start(0) + 500)) free++;
                    if (!BoulderFieldLayout.IsReserved(seed, s, x, Start(0) + 940)) signs++;
                }
                Assert.Greater(free, asked * 0.1);
                Assert.AreEqual(asked, signs);
            }
            Assert.IsFalse(BoulderFieldLayout.IsReserved(42, s, 0, Start(0) - 1));
            Assert.IsFalse(BoulderFieldLayout.IsReserved(42, s, 0, 5000));
            Assert.IsTrue(BoulderFieldLayout.BlocksPark(42, s, 0, Start(0) + 500));
        }

        [Test]
        public void NothingIsLaidOut_WithTheSectionsOff()
        {
            double z = Start(0) + 400;
            foreach (TerrainFeatureSettings off in new[] { null, new TerrainFeatureSettings { Sections = false }, new TerrainFeatureSettings { Enabled = false } })
            {
                var rocks = new List<BoulderRock>();
                var ramps = new List<BoulderRamp>();
                var lines = new List<RailLineSpec>();
                var coins = new List<double>();
                BoulderFieldLayout.RocksInRect(42, off, -300, z - 300, 300, z + 300, rocks);
                BoulderFieldLayout.RampsInRect(42, off, -300, z - 300, 300, z + 300, ramps);
                BoulderFieldLayout.RailLines(42, off, -300, z - 300, 300, z + 300, lines);
                BoulderFieldLayout.CoinsInRect(42, off, -300, z - 300, 300, z + 300, coins);
                Assert.AreEqual(0, rocks.Count + ramps.Count + lines.Count + coins.Count);
                for (double x = -100; x < 100; x += 2)
                {
                    Assert.IsFalse(BoulderFieldLayout.IsReserved(42, off, x, z));
                    Assert.IsFalse(BoulderFieldLayout.BlocksPark(42, off, x, z));
                    Assert.IsFalse(BoulderFieldLayout.Blocks(42, off, x, z));
                    Assert.AreEqual(0.0, GlacierLayout.IceAmount(42, off, x, z));
                }
            }
        }
    }
}
