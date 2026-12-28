using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The mountain over a mine shaft (MineMountain, MineMountainArt): high, with many tops, whole over the tunnel and open over its
    /// gorges, within its triangles, solid where it is seen, and nothing that a rider is held by.
    /// </summary>
    [TestFixture]
    public class MineMountainTests
    {
        private static readonly int[] Seeds = { 1, 7, 42, 777, 2026, 31337 };

        private static readonly (double grade, double wave, double cross)[] Slopes =
        {
            (0.12, 0.0, 0.0), (0.18, 0.9, 0.06), (0.24, 0.7, -0.1), (0.3, 1.0, 0.1), (0.36, 0.6, -0.05)
        };

        private static List<MineShaft> s_shafts;

        /// <summary>The mines of six mountains, each on its own snow, in the frame of its strip (u, v), and five on even and wavy slopes.</summary>
        internal static List<MineShaft> Shafts()
        {
            if (s_shafts != null) return s_shafts;
            var all = new List<MineShaft>();
            foreach (int seed in Seeds)
            {
                var scene = new CliffScene(seed);
                var rides = new List<BigRide>();
                BigRideLayout.InRect(seed, scene.Settings, -900, 0, 900, 9000, rides);
                foreach (BigRide found in rides.Where(r => r.Kind == BigRideKind.MineShaft).Take(3))
                {
                    BigRide ride = found;
                    double lift = scene.Snow(ride.X, ride.Z);
                    all.Add(new MineShaft(in ride, (x, z) => scene.Snow(x, z) - lift, ride.X, ride.Z));
                }
            }
            for (int i = 0; i < Slopes.Length; i++)
            {
                var ride = new BigRide { X = 12, Z = 3116, Kind = BigRideKind.MineShaft, Side = i % 2 == 0 ? 1 : -1, Id = 77 + i };
                all.Add(new MineShaft(in ride, TwinRailRulesTests.Slope(Slopes[i].grade, Slopes[i].wave, Slopes[i].cross), ride.X, ride.Z));
            }
            return s_shafts = all;
        }

        private static RockFaceArt.Built Built(MineShaft shaft, bool light)
        {
            RockFaceArt.Built built = MineMountainArt.Body("mountain", in shaft.Ride, shaft);
            MineMountainArt.Look(built, in shaft.Ride, shaft, light);
            return built;
        }

        private static List<Vec3> Drawn(ArtModel model, params string[] names) => model.Parts.Where(p => names.Length == 0 || names.Contains(p.Name)).SelectMany(p => p.Vertices).ToList();

        /// <summary>The lowest of these triangles over (x, z) that is higher than over; infinite where there is none.</summary>
        internal static double Lowest(List<Vec3> t, double x, double z, double over)
        {
            double best = double.PositiveInfinity;
            for (int i = 0; i + 2 < t.Count; i += 3)
            {
                Vec3 a = t[i], b = t[i + 1], c = t[i + 2];
                double area = (b.X - a.X) * (double)(c.Z - a.Z) - (b.Z - a.Z) * (double)(c.X - a.X);
                if (Math.Abs(area) < 1e-9) continue;
                double p = ((x - a.X) * (c.Z - a.Z) - (z - a.Z) * (c.X - a.X)) / area, q = ((b.X - a.X) * (z - a.Z) - (b.Z - a.Z) * (x - a.X)) / area;
                if (p < 0 || q < 0 || p + q > 1) continue;
                double y = a.Y + p * (b.Y - a.Y) + q * (c.Y - a.Y);
                if (y > over && y < best) best = y;
            }
            return best;
        }

        // How far out from the middle these triangles reach on one side at v, this high over the snow at their outline; -1: not at all
        private static double Reach(List<Vec3> t, MineShaft shaft, double v, int side, double over)
        {
            double y = shaft.Snow(side * MineMountain.HalfAt(v), v) + over, best = -1;
            for (int i = 0; i + 2 < t.Count; i += 3)
            {
                Vec3 a = t[i], b = t[i + 1], c = t[i + 2];
                double area = (b.Y - a.Y) * (double)(c.Z - a.Z) - (b.Z - a.Z) * (double)(c.Y - a.Y);
                if (Math.Abs(area) < 1e-9) continue;
                double p = ((y - a.Y) * (c.Z - a.Z) - (v - a.Z) * (c.Y - a.Y)) / area, q = ((b.Y - a.Y) * (v - a.Z) - (b.Z - a.Z) * (y - a.Y)) / area;
                if (p >= 0 && q >= 0 && p + q <= 1) best = Math.Max(best, side * (a.X + p * (b.X - a.X) + q * (c.X - a.X)));
            }
            return best;
        }

        #region Its shape

        [Test]
        public void ItIsHigh_AndStandsWithinItsStrip()
        {
            foreach (MineShaft shaft in Shafts())
            {
                Crag rock = MineMountain.Of(in shaft.Ride);
                Assert.That(rock.Height, Is.InRange(MineMountain.Least, MineMountain.Most));
                Assert.AreEqual(shaft.Ride.Z + MineMountain.From, rock.Z);
                for (double v = MineMountain.From; v <= MineMountain.To; v += 0.5) Assert.AreEqual(rock.HalfWidthAt(v - MineMountain.From), MineMountain.HalfAt(v), 1e-9, $"two outlines at {v}");
                Assert.AreEqual(rock.Height, MineMountain.Crest(172, rock.Height), 1e-9, "the summit");
            }
            Assert.AreEqual(0, MineMountain.HalfAt(MineMountain.From - 0.1));
            Assert.AreEqual(0, MineMountain.HalfAt(MineMountain.To + 0.1));
            Assert.Less(MineMountain.HalfWidth, BigRideLayout.ShaftStripHalf);
            Assert.Less(MineMountain.HalfAt(MineMountain.From), MineShaftShape.HalfMouth + 2.5, "hardly wider than the way in where a rider meets it");
        }

        [Test]
        public void ItsRidge_HasManyTops_WithNotchesBetweenThem()
        {
            foreach (double height in new[] { MineMountain.Least, MineMountain.Most })
            {
                int tops = 0;
                double low = 0, last = 0, deepest = 0;
                for (double v = MineMountain.LedgeTo; v < MineShaftShape.Exit; v += 1)
                {
                    double here = MineMountain.Crest(v, height), up = here - MineMountain.Crest(v - 1, height), down = MineMountain.Crest(v + 1, height) - here;
                    if (up < 0 && down >= 0) low = here;
                    if (up <= 0 || down > 0) continue;
                    tops++;
                    if (last > 0)
                    {
                        Assert.Greater(Math.Min(last, here) - low, 4, $"a notch above {v}");
                        deepest = Math.Max(deepest, Math.Min(last, here) - low);
                    }
                    last = here;
                }
                Assert.GreaterOrEqual(tops, 6);
                Assert.Greater(deepest, 20, "and one of them is a real saddle");
            }
            Assert.GreaterOrEqual(MineMountain.Spurs.Length, 5);
            foreach (int side in new[] { -1, 1 }) Assert.GreaterOrEqual(MineMountain.Spurs.Count(s => s.Side == side), 2, "tops on both flanks");
        }

        [Test]
        public void FromUpTheHill_ItIsNoMound([Values(false, true)] bool light)
        {
            foreach (MineShaft shaft in Shafts())
            {
                // The outline against the sky for somebody 200 m above its first metre: tops and dips between them, on light settings too
                double eyeV = MineMountain.From - 200, eye = shaft.Snow(0, eyeV) + 2;
                List<Vec3> t = Drawn(Built(shaft, light).Model, MineMountainArt.RockPart, MineMountainArt.DarkPart, GroundScatter.SnowPart);
                var sky = new double[121];
                for (int i = 0; i < sky.Length; i++) sky[i] = -1;
                for (int i = 0; i + 2 < t.Count; i += 3)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        Vec3 a = t[i + k], b = t[i + (k + 1) % 3];
                        for (int n = 0; n <= 8; n++)
                        {
                            Vec3 p = a + (b - a) * (n / 8f);
                            double far = p.Z - eyeV, across = p.X / far, up = (p.Y - eye) / far;
                            int at = (int)Math.Round((across + 0.15) * 400);
                            if (at >= 0 && at < sky.Length) sky[at] = Math.Max(sky[at], up);
                        }
                    }
                }

                // A top: with a dip of half a degree at least before anything higher
                int tops = 0;
                const double dip = 0.008;
                double low = -1, high = -1;
                bool climbing = true;
                foreach (double y in sky)
                {
                    if (climbing)
                    {
                        high = Math.Max(high, y);
                        if (y >= high - dip) continue;
                        tops++;
                        climbing = false;
                        low = y;
                    }
                    else
                    {
                        low = Math.Min(low, y);
                        if (y <= low + dip) continue;
                        climbing = true;
                        high = y;
                    }
                }
                Assert.GreaterOrEqual(tops, 3, "tops against the sky");
            }
        }

        [Test]
        public void TheSame_ForTheSameMine_AndNothingBroken()
        {
            foreach (MineShaft shaft in Shafts().Take(4))
            {
                List<Vec3> a = Drawn(Built(shaft, false).Model), b = Drawn(Built(shaft, false).Model);
                Assert.AreEqual(a.Count, b.Count);
                Assert.IsTrue(a.Zip(b, (p, q) => p.X == q.X && p.Y == q.Y && p.Z == q.Z).All(same => same));
            }
            foreach (MineShaft shaft in Shafts())
            {
                foreach (bool light in new[] { false, true })
                {
                    RockFaceArt.Built built = Built(shaft, light);
                    Assert.IsTrue(Drawn(built.Model).Concat(built.Solid).Concat(built.Cap).All(p => !float.IsNaN(p.X + p.Y + p.Z) && !float.IsInfinity(p.X + p.Y + p.Z)));
                }
            }
        }

        [Test]
        public void ItIsWithinItsTriangles_AndLighterOnAPhone()
        {
            int most = 0, mostLight = 0, mostSolid = 0;
            foreach (MineShaft shaft in Shafts())
            {
                RockFaceArt.Built full = Built(shaft, false), light = Built(shaft, true);
                most = Math.Max(most, full.Model.TriangleCount);
                mostLight = Math.Max(mostLight, light.Model.TriangleCount);
                mostSolid = Math.Max(mostSolid, full.Solid.Count / 3);
                Assert.LessOrEqual(full.Model.Parts.Count, 4, "a draw call each");
                Assert.LessOrEqual(light.Model.Parts.Count, 4);
                Assert.AreEqual(full.Solid.Count, light.Solid.Count, "ridden against the same");
                foreach (ArtPart part in full.Model.Parts) Assert.AreEqual(part.Vertices.Count, part.Normals.Count, part.Name);
            }
            TestContext.WriteLine($"{most} triangles, {mostLight} on light settings, {mostSolid} solid");
            Assert.LessOrEqual(most, MineMountainArt.Most);
            Assert.LessOrEqual(mostLight, MineMountainArt.MostLight);
            Assert.LessOrEqual(mostSolid, MineMountainArt.MostSolid);
        }

        [Test]
        public void OnceDrawn_ItsListsGoBack()
        {
            RockFaceArt.Built built = Built(Shafts()[0], false);
            List<Vec3> list = built.Model.Parts[0].Vertices;
            built.Model.Release();
            Assert.AreEqual(0, list.Count, "handed back empty");
            Assert.AreEqual(0, built.Model.TriangleCount);
            Assert.Greater(built.Solid.Count, 0, "what is ridden against is its own");
        }

        #endregion

        #region The tunnel and its gorges

        [Test]
        public void OverTheTunnel_ThereIsRockEverywhere_AndPlentyOfIt()
        {
            foreach (MineShaft shaft in Shafts())
            {
                RockFaceArt.Built built = Built(shaft, false), light = Built(shaft, true);
                foreach (List<Vec3> t in new[] { Drawn(built.Model), Drawn(light.Model), built.Solid })
                {
                    for (double v = MineShaftShape.Portal + 0.8; v < MineShaftShape.Exit - 0.6; v += 6.1)
                    {
                        for (double u = -5.6; u <= 5.6; u += 1.4)
                        {
                            double over = Lowest(t, u, v, shaft.Snow(u, v) + 0.3) - shaft.Roof(v);
                            Assert.That(over, Is.InRange(10.0, 100.0), $"over the tunnel at {u}, {v}");
                        }
                    }
                }
            }
        }

        [Test]
        public void OverTheWayInAndOut_ThereIsOnlySky_AtARidersHeight()
        {
            foreach (MineShaft shaft in Shafts())
            {
                RockFaceArt.Built built = Built(shaft, false), light = Built(shaft, true);
                foreach (List<Vec3> t in new[] { Drawn(built.Model), Drawn(light.Model), built.Solid })
                {
                    foreach ((double from, double to) in new[] { (MineShaftShape.From, MineShaftShape.Portal), (MineShaftShape.Exit, MineShaftShape.To) })
                    {
                        for (double v = from + 0.3; v < to - 0.2; v += 0.9)
                        {
                            for (double share = -1; share <= 1; share += 0.25)
                            {
                                double u = share * (MineShaftShape.Inner(v) + 0.1), snow = shaft.Snow(u, v);
                                Assert.Greater(Lowest(t, u, v, snow - 0.2) - snow, 4.5, $"in the way at {u}, {v}");
                            }
                        }
                    }
                }
            }
        }

        [Test]
        public void TheWindingTower_StandsOnTheLedge_OutOfAnybodysWay()
        {
            foreach (MineShaft shaft in Shafts())
            {
                List<Vec3> rock = Drawn(Built(shaft, false).Model), tower = Drawn(MineShaftArt.Outer(shaft, 1, false)).Where(p => p.Y > shaft.Roof(p.Z) + 5).ToList();
                Assert.Greater(tower.Count, 100);
                foreach (Vec3 p in tower)
                {
                    Assert.Greater(p.Y - shaft.Snow(p.X, p.Z), 15, "over anybody's head");
                    Assert.That((double)p.Z, Is.InRange(MineShaftShape.Portal, MineMountain.LedgeTo + 2));
                }

                // Its four feet, where it is lowest
                foreach (int side in new[] { -1, 1 })
                {
                    foreach (int end in new[] { -1, 1 })
                    {
                        Vec3 foot = tower.Where(p => p.X * side > 0 && (p.Z - MineMountain.TowerAt) * end > 0).OrderBy(p => p.Y).First();
                        double ledge = Lowest(rock, foot.X, foot.Z, shaft.Roof(foot.Z) + 5);
                        Assert.That(foot.Y - ledge, Is.InRange(-1.3, 0.1), $"a foot in the air or buried at {foot.X}, {foot.Z}");
                    }
                }
            }
        }

        #endregion

        #region Riding against it

        [Test]
        public void WhatIsSeen_IsWhereItIsSolid()
        {
            foreach (MineShaft shaft in Shafts())
            {
                RockFaceArt.Built built = Built(shaft, false);
                List<Vec3> rock = Drawn(built.Model, MineMountainArt.RockPart, MineMountainArt.DarkPart);
                foreach (Vec3 p in rock)
                {
                    double over = p.Y - shaft.Snow(p.X, p.Z);
                    if (over < 0 || over > 3.5 || Math.Abs(p.X) < MineShaftShape.HalfInside) continue;
                    if (p.Z > WindSlabArt.V - WindSlabArt.HalfLong && p.X * shaft.Ride.Side > WindSlabArt.U - WindSlabArt.HalfWide) continue;     // the crack in the slab
                    Assert.LessOrEqual(Math.Abs(p.X), MineMountain.HalfAt(p.Z) + 0.1, $"rock to ride through at {p.X}, {p.Z}, {over:F1} up");
                }

                // Seen from the side at a rider's height
                for (double v = 40.3; v < 296; v += 7.4)
                {
                    foreach (int side in new[] { -1, 1 })
                    {
                        double solid = Reach(built.Solid, shaft, v, side, 1), seen = Reach(rock, shaft, v, side, 1);
                        Assert.LessOrEqual(solid - seen, 3, $"stopped by nothing at {v}, side {side}");
                    }
                }
            }
        }

        [Test]
        public void ItsFoot_IsShutAllTheWayRound()
        {
            foreach (MineShaft shaft in Shafts())
            {
                List<Vec3> solid = MineMountainArt.Body("mountain", in shaft.Ride, shaft).Solid;
                for (double v = 32.1; v <= 304; v += 1.3)
                {
                    foreach (int side in new[] { -1, 1 }) Assert.Greater(Reach(solid, shaft, v, side, 1), MineMountain.HalfAt(v) - 0.6, $"a hole at {v}, side {side}");
                }
            }
        }

        // The solid with the timbers of the shaft in it, as the rider meets them
        private static List<Vec3> Everything(MineShaft shaft, out List<Vec3> cap)
        {
            RockFaceArt.Built built = MineMountainArt.Body("mountain", in shaft.Ride, shaft);
            cap = built.Cap;
            var all = new List<Vec3>(built.Solid);
            var boxes = new List<MineBox>();
            for (int part = 0; part < MineShaft.Parts; part++) shaft.AddSolids(part, boxes);
            int[] faces = { 0, 1, 3, 0, 3, 2, 4, 5, 7, 4, 7, 6, 0, 1, 5, 0, 5, 4, 2, 3, 7, 2, 7, 6, 0, 2, 6, 0, 6, 4, 1, 3, 7, 1, 7, 5 };
            var corner = new Vec3[8];
            foreach (MineBox box in boxes)
            {
                if (box.Overhead) continue;
                double yaw = box.Yaw * Math.PI / 180, lean = box.Lean * Math.PI / 180;
                for (int i = 0; i < 8; i++)
                {
                    double x = ((i & 1) - 0.5) * box.Size.X, y = ((i >> 1 & 1) - 0.5) * box.Size.Y, along = ((i >> 2 & 1) - 0.5) * box.Size.Z;
                    double z = y * Math.Sin(lean) + along * Math.Cos(lean);
                    corner[i] = box.Middle + new Vec3((float)(x * Math.Cos(yaw) + z * Math.Sin(yaw)), (float)(y * Math.Cos(lean) - along * Math.Sin(lean)), (float)(z * Math.Cos(yaw) - x * Math.Sin(yaw)));
                }
                foreach (int i in faces) all.Add(corner[i]);
            }
            return all;
        }

        [Test]
        public void StraightDownTheHill_NothingOfItStopsARider()
        {
            // As CragRideTests has it of a crag: every upright face that looks up the hill, all but the ones over the way in
            foreach (MineShaft shaft in Shafts())
            {
                List<Vec3> solid = MineMountainArt.Body("mountain", in shaft.Ride, shaft).Solid;
                double steepest = 0;
                for (int i = 0; i < solid.Count; i += 3)
                {
                    Vec3 n = Vec3.Cross(solid[i + 1] - solid[i], solid[i + 2] - solid[i]).Normalized();
                    if (n.Z >= 0 || Math.Abs(n.Y) > WallRules.FaceUp) continue;
                    double low = Enumerable.Range(i, 3).Min(k => solid[k].Y - shaft.Snow(solid[k].X, solid[k].Z));
                    if (low > 3) continue;
                    steepest = Math.Max(steepest, -n.Z / Math.Sqrt(n.X * n.X + n.Z * n.Z));
                }
                Assert.That(100 * steepest, Is.LessThan(WallRules.CrashKmh), "straight down the hill at 100 km/h");
                Assert.That(steepest, Is.GreaterThan(0.15), "found the slanting flanks");
            }
        }

        [Test]
        public void ARiderWhoMeetsIt_ComesOutBelowIt()
        {
            var held = new List<string>();
            int rides = 0;
            foreach (MineShaft shaft in Shafts().Where((s, i) => i % 3 == 0))
            {
                // By itself it is also slid along as any wall is. In at its mouth that would not do: there the game swings the board
                // out of the corner between the wall and the cart (CornerSwing), which these wall rules alone do not
                List<Vec3> everything = Everything(shaft, out List<Vec3> cap), alone = MineMountainArt.Body("mountain", in shaft.Ride, shaft).Solid;
                foreach (bool building in new[] { false, true })
                {
                    var rider = new CliffRider(building ? alone : everything, cap, (x, z) => shaft.Snow(x, z)) { Building = building };
                    foreach (float speed in new[] { 12f, 48f })
                    {
                        foreach (float heading in new[] { 0f, 8f, -8f, 30f, -30f })
                        {
                            // Where they would be level with its first metre: past it, on the tips of its arms, and in at its mouth
                            foreach (double at in new[] { -40.0, -25, -14, -10.5, -9.4, -8.8, -7, -3, 0, 3, 7, 8.8, 9.4, 10.5, 14, 25, 40 })
                            {
                                if (building && (Math.Abs(at) < 9 || Math.Abs(at) < 20 && at * heading < 0)) continue;
                                rides++;
                                if (!rider.GoesOver(at - Math.Sin(heading * Math.PI / 180) * 25, MineMountain.From - 25, heading, speed, MineMountain.To + 4, t => 0f, 150))
                                    held.Add($"{shaft.Ride.Id} from {at} heading {heading} at {speed}, building {building}: held at {rider.X:F1}, {rider.Z:F1}");
                            }
                        }
                    }
                }
            }
            TestContext.WriteLine(rides + " rides");
            Assert.That(held, Is.Empty, held.Count + " of " + rides + "\n" + string.Join("\n", held.Take(20)));
        }

        #endregion
    }
}
